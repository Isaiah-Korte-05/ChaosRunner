using UnityEngine;

public class GameManager : MonoBehaviour
{
    [Header("Game Sub-Managers")]
    public SpawnManager spawnManager;
    public GameUIController gameUI;

    [Header("Initial Game Values")]
    public int playerLives = 5;
    public int playerScore = 0;
    public int remainingLives = 0;
    public int checkpoint = 15;
    public int maxAmmo = 5;
    private int ammo = 0;
    private int checkpointPassed = 0;
    private int coinsCollected = 0;
    public int obstaclesAvoided = 0;

    [Header("Spawn Settings")]
    public float gameSpeedupFactor = 1.01f; // how much the game speeds up each time the player scores
    private float maxSpeedupFactor = 3.0f; // maximum speedup factor to prevent the game from becoming too fast
    public float minSpawnInterval = 1.5f;
    public float maxSpawnInterval = 2f;
    private float spawnTimer;
    private float nextSpawnTime;
    public float checkpointPauseDuration = 4f; // Duration of pause when reaching a checkpoint
    private Coroutine checkpointPauseRoutine;

    [Header("Shield Settings")]
    public bool shieldIsActive = false;
    public float shieldTime = 5f;
    private Coroutine shieldRoutine;

    [Header("Sounds")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioClip gameplayMusicClip;
    [SerializeField] private AudioClip gameOverClip;
    [SerializeField] private AudioClip checkpointClip;

    public enum GameState
    {
        Menu,
        Playing,
        Paused,
        GameOver
    }

    [Header("Game State")]
    public GameState state = GameState.Menu;
    public static GameManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (musicSource != null)
        {
            musicSource.clip = gameplayMusicClip;
            musicSource.loop = true;
            musicSource.playOnAwake = false;
        }
    }

    void Start()
    {
        ResetGameValues();
        DeactivateShield(); // Ensure shield is not active at the start
    }

    public void ResetGameValues()
    {
        playerScore = 0;
        remainingLives = playerLives;
        checkpoint = 15;
        checkpointPassed = 0;
        coinsCollected = 0;
        obstaclesAvoided = 0;
        ammo = maxAmmo; // Reset ammo to max at the start of the game
        spawnTimer = 0f;
        nextSpawnTime = Random.Range(minSpawnInterval, maxSpawnInterval);
        UpdateUI();
    }

    void Update()
    {
        if (state != GameState.Playing) return;

        spawnTimer += Time.deltaTime;

        if (spawnTimer >= nextSpawnTime)
        {
            spawnTimer = 0f;
            nextSpawnTime = Random.Range(minSpawnInterval, maxSpawnInterval);

            if (spawnManager == null)
            {
                Debug.LogWarning("SpawnManager not assigned in GameManager.");
                return;
            }
            spawnManager.SpawnWave(checkpointPassed);
        }
    }

    void UpdateUI()
    {
        if (gameUI != null)
        {
            if (gameUI.ScoreText != null)
                gameUI.ScoreText.text = "[ " + playerScore + " <color=#ffffff>/</color> " + checkpoint + " ]";

            if (gameUI.LivesText != null)
                gameUI.LivesText.text = "[ " + remainingLives + " <color=#ffffff>/</color> " + playerLives + " ]";

            // --- AMMO BAR FILL (fills up to max ammo) ---
            if (gameUI.ammoBar != null)
            {
                gameUI.ammoBar.fillAmount = (float)ammo / maxAmmo;
            }

            // --- HEALTH BAR FILL (Counts down as lives are lost) ---
            if (gameUI.healthBar != null && playerLives > 0)
            {
                gameUI.healthBar.fillAmount = (float)remainingLives / playerLives;
            }

            // --- CHECKPOINT PROGRESS BAR FILL (Counts up towards next checkpoint) ---
            if (gameUI.scoreBar != null)
            {
                if (checkpoint > 0)
                {
                    gameUI.scoreBar.fillAmount = Mathf.Clamp01((float)playerScore / checkpoint);
                }
                else
                {
                    gameUI.scoreBar.fillAmount = 1f;
                }
            }
        }
    }

    //called when triggered to add point to score
    public void AddScore()
    {
        if (state != GameState.Playing) return;

        playerScore++;

        // Increase speed of game as score increases
        Time.timeScale = Mathf.Min(Time.timeScale * gameSpeedupFactor, maxSpeedupFactor);
        Time.fixedDeltaTime = 0.02f * Time.timeScale; // Adjust fixedDeltaTime to match new timeScale

        if (playerScore >= checkpoint)
        {
            checkpointPassed++;
            //remainingLives++;
            //playerLives++;
            remainingLives = Mathf.Min(remainingLives + 1, playerLives); // Maxes out possible lives, can swap back to previous system
            checkpoint += (int)((float)checkpoint * 1 + ((float)checkpointPassed * Mathf.Pow(0.8f, checkpointPassed)));
            CheckpointPause();
            gameUI.TriggerCheckpointFeedback();
        }

        UpdateUI();
    }

    public void AddCoin()
    {
        coinsCollected++;
    }

    public void AddAmmo()
    {
        if (ammo < maxAmmo)
        {
            ammo++;
            UpdateUI();
        }
    }

    public int GetCoinCount()
    {
        return coinsCollected;
    }

    public void CheckpointPause()
    {
        PlayClip(checkpointClip);
        if (spawnManager != null) spawnManager.DestroyAllSpawnedObjects();
        DeactivateShield(); // Deactivate shield when reaching a checkpoint

        spawnTimer = 0f;
        nextSpawnTime = checkpointPauseDuration;

        if (gameUI != null && gameUI.checkpointCountdown != null)
        {
            if (checkpointPauseRoutine != null) StopCoroutine(checkpointPauseRoutine);
            checkpointPauseRoutine = StartCoroutine(gameUI.CheckpointCountdown(checkpointPassed));
        }
    }

    public void ResumeFromCheckpoint()
    {
        checkpointPauseRoutine = null;
    }

    public void LoseAttempt()
    {
        if (state != GameState.Playing) return;

        remainingLives--;
        UpdateUI();

        if (remainingLives <= 0) { LoseGame(); }
    }

    void LoseGame()
    {
        Time.timeScale = 0f;
        StopGameplayMusic();
        if (gameUI != null) gameUI.TriggerGameOver();
        else Debug.LogWarning("Assign Game UI on PlayerLose.");
        PlayClip(gameOverClip);
    }

    public bool CanShoot()
    {
        return state == GameState.Playing && ammo > 0;
    }

    public void ShotFired()
    {
        if (!CanShoot()) return;
        ammo--;
        UpdateUI();
    }

    public void ActivateShield()
    {
        // picking up another shield will reset the timer
        if (shieldRoutine != null) StopCoroutine(shieldRoutine);
        shieldIsActive = true;
        if (gameUI != null)
            shieldRoutine = StartCoroutine(gameUI.ShieldCountdown());
    }

    public void DeactivateShield()
    {
        if (shieldRoutine != null)
        {
            StopCoroutine(shieldRoutine);
            shieldRoutine = null;
        }

        shieldIsActive = false;
        if (gameUI != null) gameUI.DisableShieldVisual();
    }

    public void TriggerShieldHitFeedback(){ if(gameUI != null) gameUI.TriggerShieldHitFeedback(); }
    public void TriggerDamageFeedback() { if (gameUI != null) gameUI.TriggerDamageFeedback(); }
    public void PlayClip(AudioClip clip)
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (audioSource != null && clip != null)
        {
            audioSource.PlayOneShot(clip);
        }
    }

    public void StartNewGameplayMusic()
    {
        if (musicSource == null) return;

        if (gameplayMusicClip != null)
            musicSource.clip = gameplayMusicClip;

        if (musicSource.clip == null) return;

        musicSource.Stop();
        musicSource.time = 0f;
        musicSource.Play();
    }

    public void PauseGameplayMusic()
    {
        if (musicSource != null && musicSource.isPlaying)
        {
            musicSource.Pause();
        }
    }
    public void ResumeGameplayMusic()
    {
        if (musicSource == null) return;

        if (gameplayMusicClip != null && musicSource.clip != gameplayMusicClip)
            musicSource.clip = gameplayMusicClip;

        if (!musicSource.isPlaying && musicSource.time > 0f)
            musicSource.UnPause();
        else if (!musicSource.isPlaying)
            musicSource.Play();
    }

    public void StopGameplayMusic()
    {
        if (musicSource != null)
        {
            musicSource.Stop();
            musicSource.time = 0f;
        }
    }
}
