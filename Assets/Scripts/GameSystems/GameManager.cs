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
    public TextMeshProUGUI AmmoText;
    public TextMeshProUGUI CheckpointText;

    [Header("Initial Game Values")]
    public int playerLives = 1;
    public int playerScore = 0;
    public int remainingLives = 0;
    public int checkpoint = 15;
    public int startingAmmo = 10;
    private int ammo;
    private int checkpointPassed = 0;

    [Header("Spawn Settings")]
    public float gameSpeedupFactor = 1.01f; // how much the game speeds up each time the player scores
    public float minSpawnInterval = 1.5f;
    public float maxSpawnInterval = 2f;
    private float spawnTimer;
    private float nextSpawnTime;

    [Header("Shield Settings")]
    public bool shieldIsActive = false;
    public float shieldTime = 5f;
    public GameObject shieldVisual;
    public Image shieldFillImage;
    private Coroutine shieldRoutine;

    [Header("Visual Feedback References")]
    public GameObject damageFlashUI;         // Optional: Full-screen red flash image for losing a life
    public GameObject shieldFlashUI;         // Optional: Full-screen flash image for shield activation
    public GameObject checkpointFlashUI;     // Optional: Full-screen flash image for reaching a checkpoint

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
        ammo = startingAmmo;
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
            ScoreText.text = "Score: <color=#00ffff>" + playerScore + "</color>";

        if(CheckpointText != null)
            CheckpointText.text = "Next Checkpoint: <color=#00ffff>" + checkpoint + "</color>";

        if (LivesText != null)
            LivesText.text = "Lives Left: <color=#00ffff>" + remainingLives + " / " + playerLives + "</color>";

        if (AmmoText != null)
            AmmoText.text = "Ammo: <color=#00ffff>" + ammo + "</color>";
    }

    //called when triggered to add point to score
    public void AddScore()
    {
        if (state != GameState.Playing) return;

        playerScore++;
        UpdateUI();

        // Increase speed of game as score increases
        Time.timeScale *= gameSpeedupFactor;

        if(playerScore >= checkpoint)
        {
            checkpointPassed++;
            remainingLives++;
            checkpoint += (int) ((float)checkpoint * 1+((float)checkpointPassed * Mathf.Pow(0.8f, checkpointPassed)));
            CheckpointPause();
            if(checkpointFlashUI != null)
            {
                StartCoroutine(FlashScreen(checkpointFlashUI));
            }
            UpdateUI();
        }

    }

    public void CheckpointPause()
    {
        spawnManager.DestroyAllSpawnedObjects();
        nextSpawnTime = 4f;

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
