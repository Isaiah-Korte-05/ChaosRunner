using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class GameManager : MonoBehaviour
{
    public SpawnManager spawnManager;

    [Header("UI Objects")]
    public GameUIController gameUI;

    public TextMeshProUGUI ScoreText;
    public TextMeshProUGUI LivesText;

    [Header("Initial Game Values")]
    public int playerLives = 1;
    public int playerScore = 0;
    public int remainingLives = 0;
    public int checkpoint = 15;
    public int maxAmmo = 5;
    private int ammo = 0;
    private int checkpointPassed = 0;
    private int coinsCollected = 0;

    [Header("Spawn Settings")]
    public float gameSpeedupFactor = 1.01f; // how much the game speeds up each time the player scores
    private float maxSpeedupFactor = 5.0f; // maximum speedup factor to prevent the game from becoming too fast
    public float minSpawnInterval = 1.5f;
    public float maxSpawnInterval = 2f;
    private float spawnTimer;
    private float nextSpawnTime;
    public float checkpointPauseDuration = 4f; // Duration of pause when reaching a checkpoint
    private Coroutine checkpointPauseRoutine;

    [Header("Shield Settings")]
    public bool shieldIsActive = false;
    public float shieldTime = 5f;
    public GameObject shieldVisual;
    private Coroutine shieldRoutine;

    [Header("Bar UI References")]
    public Image shieldFillImage;    
    public Image scoreBar;
    public Image healthBar;
    public Image ammoBar;
    public Image checkpointCountdown;

    [Header("Visual Feedback References")]
    public GameObject damageFlashUI;         // Optional: Full-screen red flash image for losing a life
    public GameObject shieldFlashUI;         // Optional: Full-screen flash image for shield activation
    public GameObject checkpointFlashUI;     // Optional: Full-screen flash image for reaching a checkpoint
    public GameObject checkpointCompleteVisual;

    public enum GameState
    {
        Playing,
        Won,
        Lost
    }

    [Header("Misc. Settings")]
    public GameState state = GameState.Playing;
    public static GameManager Instance { get; private set; }

    void Start()
    {
        ammo = maxAmmo;
        remainingLives = playerLives;
        UpdateUI();
        nextSpawnTime = Random.Range(minSpawnInterval, maxSpawnInterval);
        DeactivateShield(); // Ensure shield is not active at the start
    }

    void Update()
    {
        if (state != GameState.Playing) return;

        spawnTimer += Time.deltaTime;

        if (spawnTimer >= nextSpawnTime)
        {
            spawnTimer = 0f;
            nextSpawnTime = Random.Range(minSpawnInterval, maxSpawnInterval);

            if(spawnManager == null)
            {
                Debug.LogWarning("SpawnManager not assigned in GameManager.");
                return;
            }
            spawnManager.SpawnWave();
        }
    }

    void UpdateUI()
    {
        if (ScoreText != null)
            ScoreText.text = "[ " + playerScore + " <color=#ffffff>/</color> " + checkpoint + " ]";

        if (LivesText != null)
            LivesText.text = "[ " + remainingLives + " <color=#ffffff>/</color> " + playerLives + " ]";

        // --- AMMO BAR FILL (fills up to max ammo) ---
        if(ammoBar != null)
        {
            ammoBar.fillAmount = (float)ammo / maxAmmo;
        }

        // --- HEALTH BAR FILL (Counts down as lives are lost) ---
        if (healthBar != null && playerLives > 0)
        {
            healthBar.fillAmount = (float)remainingLives / playerLives;
        }

        // --- CHECKPOINT PROGRESS BAR FILL (Counts up towards next checkpoint) ---
        if (scoreBar != null)
        {
            if (checkpoint > 0)
            {
                scoreBar.fillAmount = Mathf.Clamp01((float)playerScore / checkpoint);
            }
            else
            {
                scoreBar.fillAmount = 1f;
            }
        }
    }

    //called when triggered to add point to score
    public void AddScore()
    {
        if (state != GameState.Playing) return;

        playerScore++;
        UpdateUI();

        // Increase speed of game as score increases
        Time.timeScale = Mathf.Min(Time.timeScale * gameSpeedupFactor, maxSpeedupFactor);
        Time.fixedDeltaTime = 0.02f * Time.timeScale; // Adjust fixedDeltaTime to match new timeScale

        if (playerScore >= checkpoint)
        {
            checkpointPassed++;
            remainingLives++;
            playerLives++;
            checkpoint += (int) ((float)checkpoint * 1+((float)checkpointPassed * Mathf.Pow(0.8f, checkpointPassed)));
            CheckpointPause();
            if(checkpointFlashUI != null)
            {
                StartCoroutine(FlashScreen(checkpointFlashUI));
            }
            UpdateUI();
        }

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
        spawnManager.DestroyAllSpawnedObjects();
        DeactivateShield(); // Deactivate shield when reaching a checkpoint
        nextSpawnTime = checkpointPauseDuration;

        if (checkpointCountdown != null)
        {
            if (checkpointPauseRoutine != null) StopCoroutine(checkpointPauseRoutine);
            checkpointPauseRoutine = StartCoroutine(CheckpointCountdown());
        }
    }

    IEnumerator CheckpointCountdown()
    {
        checkpointCountdown.gameObject.SetActive(true);
        checkpointCompleteVisual.SetActive(true);
        checkpointCountdown.fillAmount = 1f; // Start full
        float elapsedTime = 0f;

        while (elapsedTime < checkpointPauseDuration)
        {
            elapsedTime += Time.deltaTime;
            float remainingTime = Mathf.Clamp(checkpointPauseDuration - elapsedTime, 0f, checkpointPauseDuration);

            checkpointCountdown.fillAmount = remainingTime / checkpointPauseDuration;

            yield return null;
        }

        checkpointCountdown.gameObject.SetActive(false);
        checkpointCompleteVisual.SetActive(false);
        checkpointPauseRoutine = null;
    }
    public void LoseAttempt()
    {
        if (state != GameState.Playing) return;

        remainingLives--;
        UpdateUI();

        if(remainingLives <= 0) { LoseGame(); }
    }

    void LoseGame()
    {
        state = GameState.Lost;
        Time.timeScale = 0f;

        if (gameUI != null) gameUI.TriggerGameOver();
        else Debug.LogWarning("Assign Game UI on PlayerLose.");
    }

    public bool CanShoot()
    {
        return state == GameState.Playing && ammo > 0;
    }

    public void shotFired()
    {
        if (!CanShoot()) return;
        ammo--;
        UpdateUI();
    }

    public void ActivateShield()
    {
        // picking up another shield will reset the timer
        if(shieldRoutine != null) StopCoroutine(shieldRoutine);
        shieldRoutine = StartCoroutine(ShieldCountdown());
    }

    public void DeactivateShield()
    {
        if (shieldRoutine != null)
        {
            StopCoroutine(shieldRoutine);
            shieldRoutine = null;
        }

        shieldIsActive = false;
        if (shieldVisual != null) shieldVisual.SetActive(false);

        if (shieldFillImage != null) shieldFillImage.gameObject.SetActive(false);
    }

    IEnumerator ShieldCountdown()
    {
        shieldIsActive = true;
        if (shieldVisual != null) shieldVisual.SetActive(true);

        if (shieldFillImage != null)
        {
            shieldFillImage.gameObject.SetActive(true);
            shieldFillImage.fillAmount = 1f; // Start full
        }

        float elapsedTime = 0f;

        while (elapsedTime < shieldTime)
        {
            // Account for timeScale if your game speeds up or pauses
            elapsedTime += Time.unscaledDeltaTime;
            float remainingTime = Mathf.Clamp(shieldTime - elapsedTime, 0f, shieldTime);

            // Update the UI fill amount from 1 down to 0
            if (shieldFillImage != null)
            {
                shieldFillImage.fillAmount = remainingTime / shieldTime;
            }

            yield return null;
        }

        shieldIsActive = false;
        if (shieldVisual != null) shieldVisual.SetActive(false);
        if (shieldFillImage != null) shieldFillImage.gameObject.SetActive(false);
        shieldRoutine = null;
    }

    public void TriggerShieldHitFeedback()
    {
        if (shieldFlashUI != null)
            StartCoroutine(FlashScreen(shieldFlashUI));
    }

    public void TriggerDamageFeedback()
    {
        if (damageFlashUI != null)
            StartCoroutine(FlashScreen(damageFlashUI));
    }

    IEnumerator FlashScreen(GameObject flashUI)
    {
        flashUI.SetActive(true);
        yield return new WaitForSeconds(0.25f);
        flashUI.SetActive(false);
    }
}
