using TMPro;
using UnityEngine;
using System.Collections;

public class GameManager : MonoBehaviour
{
    public SpawnManager spawnManager;
    public GameUIController gameUI;

    public TextMeshProUGUI ScoreText;
    public TextMeshProUGUI LivesText;
    public TextMeshProUGUI AmmoText;
    public TextMeshProUGUI CheckpointText;

    public int playerLives = 1;
    public int playerScore = 0;
    public int remainingLives = 0;
    public int checkpoint = 15;
    private int checkpointPassed = 0;

    public float minSpawnInterval = 1.5f;
    public float maxSpawnInterval = 2f;
    private float spawnTimer;
    private float nextSpawnTime;

    //public bool isPlaying = true;

    public int startingAmmo = 10;
    private int ammo;

    public bool shieldIsActive = false;
    public float shieldTime = 5f;
    public GameObject shieldVisual;
    private Coroutine shieldRoutine;

    public enum GameState
    {
        Playing,
        Won,
        Lost
    }
    public GameState state = GameState.Playing;
    public static GameManager Instance { get; private set; }

    void Start()
    {
        ammo = startingAmmo;
        remainingLives = playerLives;
        UpdateUI();
        nextSpawnTime = Random.Range(minSpawnInterval, maxSpawnInterval);
    }


    // HANDLES NATURAL SPAWN TIMING
    // HERE IS WHERE TO ADD COLLECTIBLE SPAWNING TOO
    void Update()
    {
        if (state != GameState.Playing) return;

        spawnTimer += Time.deltaTime;

        if (spawnTimer >= nextSpawnTime)
        {
            spawnTimer = 0f;
            nextSpawnTime = Random.Range(minSpawnInterval, maxSpawnInterval);

            // Randomly chooses 1-2 lanes to spawn in
            int spawnCount = Random.Range(1, 3);
            for (int i = 0; i < spawnCount; i++)
            {
                spawnManager.SpawnObject();
            }
        }
    }

    void UpdateUI()
    {
        if (ScoreText != null)
            ScoreText.text = "Obstacles Avoided: <color=#00ffff>" + playerScore + "</color>";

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

        Debug.Log("Obstacles avoided: " +  playerScore);

        // Increase speed of game as score increases
        Time.timeScale *= 1.01f;

        if(playerScore >= checkpoint)
        {
            checkpointPassed++;
            checkpoint += (int) ((float)checkpoint * (float)checkpointPassed * Mathf.Pow(0.8f, checkpointPassed));
            UpdateUI();
        }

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
    }

    IEnumerator ShieldCountdown()
    {
        shieldIsActive = true;
        if (shieldVisual != null) shieldVisual.SetActive(true);

        yield return new WaitForSeconds(shieldTime);

        shieldIsActive = false;
        if (shieldVisual != null) shieldVisual.SetActive(false);
        shieldRoutine = null;
    }
}
