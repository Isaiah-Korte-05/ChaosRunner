using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class GameUIController : MonoBehaviour
{
    [Header("Game Management")]
    public GameManager gameManager;

    [Header("Main Panel Screens")]
    public GameObject mainMenuPanel;
    public GameObject pausePanel;
    public GameObject gameOverPanel;
    public GameObject howToPlayPanel;
    public GameObject gameInfoText;

    [Header("Text Details")]
    public TMP_Text gameOverDetailText;
    public TextMeshProUGUI ScoreText;
    public TextMeshProUGUI LivesText;

    [Header("Game Object Visuals")]
    public GameObject shieldVisual;

    [Header("Bar UI References")]
    public Image shieldFillImage;
    public Image scoreBar;
    public Image healthBar;
    public Image ammoBar;
    public Image checkpointCountdown;

    [Header("Visual Feedback References")]
    public GameObject damageFlashUI;
    public GameObject shieldFlashUI;
    public GameObject checkpointFlashUI;
    public GameObject checkpointCompleteVisual;


    private static bool playImmediatelyAfterReload = false;
    private bool showingInstructions;
    private float timeScaleBeforePause = 1f;

    void Awake()
    {
        // Pause before the first physics update in this scene.
        bool startPlaying = playImmediatelyAfterReload;
        playImmediatelyAfterReload = false;
        SetState(startPlaying ? GameManager.GameState.Playing : GameManager.GameState.Menu);
    }
    void Update()
    {
        if (Keyboard.current == null ||
        !Keyboard.current.escapeKey.wasPressedThisFrame)
            return;
        if (showingInstructions) CloseHowToPlay();
        else if (gameManager.state == GameManager.GameState.Playing) PauseGame();
        else if (gameManager.state == GameManager.GameState.Paused) ResumeGame();
    }
    void SetState(GameManager.GameState next)
    {
        gameManager.state = next;
        showingInstructions = false;
        Time.timeScale = next == GameManager.GameState.Playing ? timeScaleBeforePause : 0f;
        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(next == GameManager.GameState.Menu);
        if (pausePanel != null)
            pausePanel.SetActive(next == GameManager.GameState.Paused);
        if (gameOverPanel != null)
            gameOverPanel.SetActive(next == GameManager.GameState.GameOver);
        if (howToPlayPanel != null)
            howToPlayPanel.SetActive(false);
        if (gameInfoText != null)
            gameInfoText.SetActive(next == GameManager.GameState.Playing);
    }
    public void PlayGame() { SetState(GameManager.GameState.Playing); }
    public void PauseGame()
    {
        if (gameManager.state == GameManager.GameState.Playing) {
            timeScaleBeforePause = Time.timeScale;
            SetState(GameManager.GameState.Paused);
        }
    }
    public void ResumeGame()
    {
        if (gameManager.state == GameManager.GameState.Paused) SetState(GameManager.GameState.Playing);
    }
    public void ShowHowToPlay()
    {
        if (gameManager.state != GameManager.GameState.Menu || howToPlayPanel == null) return;
        showingInstructions = true;
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        howToPlayPanel.SetActive(true);
    }
    public void CloseHowToPlay()
    {
        showingInstructions = false;
        if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
        if (mainMenuPanel != null && gameManager.state == GameManager.GameState.Menu)
            mainMenuPanel.SetActive(true);
    }
    public void RestartGame()
    {
        Time.timeScale = 1f;
        playImmediatelyAfterReload = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        playImmediatelyAfterReload = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
    public void TriggerGameOver()
    {
        if (gameManager.state != GameManager.GameState.Playing) return;
        if (gameOverDetailText != null && gameManager != null)
        {
            if (gameManager.playerScore == 1)
                gameOverDetailText.text =
                    "You avoided <color=#00ffff>" + gameManager.playerScore + "</color> obstacle!";
            else
                gameOverDetailText.text =
                    "You avoided <color=#00ffff>" + gameManager.playerScore + "</color> obstacles!";
        }
        else
        {
            gameOverDetailText.text = "Try again!";
        }
        SetState(GameManager.GameState.GameOver);
        damageFlashUI.SetActive(false);
    }
    public void QuitGame()
    {
#if UNITY_EDITOR
        Debug.Log("Quit selected. Test quitting in a built game.");
#else
Application.Quit();
#endif
    }

    public void TriggerCheckpointFeedback()
    {
        if (checkpointFlashUI != null)
            StartCoroutine(FlashScreen(checkpointFlashUI));
    }

    public void TriggerShieldHitFeedback()
    {
        if (shieldFlashUI != null)
            StartCoroutine(FlashScreen(shieldFlashUI));
    }

    public void DisableShieldVisual()
    {
        if (shieldVisual != null) shieldVisual.SetActive(false);
        if (shieldFillImage != null) shieldFillImage.gameObject.SetActive(false);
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

    public IEnumerator CheckpointCountdown()
    {
        float checkpointPauseDuration = gameManager.checkpointPauseDuration;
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
        gameManager.ResumeFromCheckpoint(); // Resume the game after the countdown
    }

    public IEnumerator ShieldCountdown()
    {
        gameManager.shieldIsActive = true;
        if (shieldVisual != null) shieldVisual.SetActive(true);

        if (shieldFillImage != null)
        {
            shieldFillImage.gameObject.SetActive(true);
            shieldFillImage.fillAmount = 1f; // Start full
        }

        float elapsedTime = 0f;

        while (elapsedTime < gameManager.shieldTime)
        {
            // Account for timeScale if your game speeds up or pauses
            elapsedTime += Time.unscaledDeltaTime;
            float remainingTime = Mathf.Clamp(gameManager.shieldTime - elapsedTime, 0f, gameManager.shieldTime);

            // Update the UI fill amount from 1 down to 0
            if (shieldFillImage != null)
            {
                shieldFillImage.fillAmount = remainingTime / gameManager.shieldTime;
            }

            yield return null;
        }

        gameManager.DeactivateShield(); // Deactivate shield when the timer runs out
    }
}