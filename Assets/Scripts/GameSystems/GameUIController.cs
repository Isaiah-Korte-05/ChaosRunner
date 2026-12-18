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
    public TextMeshProUGUI CheckpointText;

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

    [Header("Button Sounds")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip buttonClip;

    private readonly string[] checkpointTip = new string[]
    {
        "TIP: Use SHIFT to crouch!",
        "TIP: Use W to shoot ammo!",
        "TIP: Good luck!"
    };


    private static bool playImmediatelyAfterReload = false;
    private bool showingInstructions;
    private float timeScaleBeforePause = 1f;

    void Awake()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
        // Pause before the first physics update in this scene.
        bool startPlaying = playImmediatelyAfterReload;
        playImmediatelyAfterReload = false;
        SetState(startPlaying ? GameManager.GameState.Playing : GameManager.GameState.Menu);

        if (startPlaying && gameManager != null)
        {
            gameManager.StartNewGameplayMusic();
        }
        else if (gameManager != null)
        {
            gameManager.StopGameplayMusic();
        }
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
    public void PlayGame() {
        PlayClip(buttonClip);
        SetState(GameManager.GameState.Playing);
        if (gameManager != null)
            gameManager.StartNewGameplayMusic();
    }
    public void PauseGame()
    {
        PlayClip(buttonClip);
        if (gameManager.state == GameManager.GameState.Playing) {
            timeScaleBeforePause = Time.timeScale;
            SetState(GameManager.GameState.Paused);
            if (gameManager != null)
                gameManager.PauseGameplayMusic();
        }
    }
    public void ResumeGame()
    {
        PlayClip(buttonClip);
        if (gameManager.state == GameManager.GameState.Paused)
        {
            SetState(GameManager.GameState.Playing);
            if (gameManager != null)
                gameManager.ResumeGameplayMusic();
        }
    }
    public void ShowHowToPlay()
    {
        PlayClip(buttonClip);
        if (gameManager.state != GameManager.GameState.Menu || howToPlayPanel == null) return;
        showingInstructions = true;
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        howToPlayPanel.SetActive(true);
    }
    public void CloseHowToPlay()
    {
        PlayClip(buttonClip);
        showingInstructions = false;
        if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
        if (mainMenuPanel != null && gameManager.state == GameManager.GameState.Menu)
            mainMenuPanel.SetActive(true);
    }
    public void RestartGame()
    {
        StartCoroutine(PlayClipAndReloadScene(true));
    }

    public void ReturnToMainMenu()
    {
        StartCoroutine(PlayClipAndReloadScene(false));
    }

    private IEnumerator PlayClipAndReloadScene(bool immediatePlay)
    {
        PlayClip(buttonClip);

        float delay = buttonClip != null ? buttonClip.length : 0f;
        if (delay > 0f)
        {
            yield return new WaitForSecondsRealtime(delay);
        }

        if (gameManager != null)
            gameManager.StopGameplayMusic();

        Time.timeScale = 1f;
        playImmediatelyAfterReload = immediatePlay;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
    public void TriggerGameOver()
    {
        if (gameManager.state != GameManager.GameState.Playing) return;
        if (gameOverDetailText != null && gameManager != null)
        {
            if (gameManager.playerScore == 1)
                gameOverDetailText.text =
                    "Final Score: <color=#00ffff> " + 1  + "</color> /n You avoided <color=#00ffff>" + gameManager.obstaclesAvoided + "</color> obstacle!";
            else
                gameOverDetailText.text =
                     "Final Score: <color=#00ffff> " + gameManager.playerScore + "</color> \n You avoided <color=#00ffff>" + gameManager.obstaclesAvoided + "</color> obstacles!";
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
        PlayClip(buttonClip);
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

    public IEnumerator CheckpointCountdown(int checkpointPassed)
    {
        if (gameManager == null) yield break;

        const float steps = 6f; // Number of steps for the countdown fill effect
        float checkpointPauseDuration = gameManager.checkpointPauseDuration;
        float halfDuration = checkpointPauseDuration * 0.5f;
        bool shownSecondHalf = false;

        if (checkpointCountdown != null)
        {
            checkpointCountdown.gameObject.SetActive(true);
            checkpointCountdown.fillAmount = 1f; // Start full
        }
        if(checkpointCompleteVisual != null)
            checkpointCompleteVisual.SetActive(true);

        if (CheckpointText != null && gameManager != null)
        {
            CheckpointText.gameObject.SetActive(true);
            CheckpointText.text = $"Checkpoint #{checkpointPassed} Passed!";
        }

        float elapsedTime = 0f;

        while (elapsedTime < checkpointPauseDuration)
        {
            if(gameManager.state == GameManager.GameState.Playing)
            {
                elapsedTime += Time.unscaledDeltaTime;

                if (!shownSecondHalf && elapsedTime >= halfDuration)
                {
                    shownSecondHalf = true;
                    if (CheckpointText != null && checkpointPassed <= 3)
                    {
                        CheckpointText.text = checkpointTip[checkpointPassed - 1]; ;
                    }
                }

                float remainingFraction = Mathf.Clamp01((checkpointPauseDuration - elapsedTime) / checkpointPauseDuration);

                if(checkpointCountdown != null)
                {
                    float steppedFraction = Mathf.Ceil(remainingFraction * steps) / steps;
                    checkpointCountdown.fillAmount = steppedFraction;
                }
            }

            yield return null;
        }

        if(checkpointCountdown != null) checkpointCountdown.gameObject.SetActive(false);
        if(checkpointCompleteVisual != null) checkpointCompleteVisual.SetActive(false);
        if (CheckpointText != null) CheckpointText.gameObject.SetActive(false);
        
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

    public void PlayClip(AudioClip clip)
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (audioSource != null && clip != null)
        {
            audioSource.PlayOneShot(clip);
        }
    }
}