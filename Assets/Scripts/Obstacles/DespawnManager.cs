using UnityEngine;

public class DespawnManager : MonoBehaviour
{
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip damageClip;
    [SerializeField] private AudioClip shieldDamageClip;
    public GameManager GameManager;

    private void Awake()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
    }
    void Start()
    {
        // Automatically find the GameManager in the scene at runtime
        GameManager = FindAnyObjectByType<GameManager>();
    }
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Despawn"))
        {
            Destroy(gameObject);

            // GAME MANAGER INCREASE SCORE HERE
            GameManager.AddScore();
            GameManager.obstaclesAvoided++; // Increment the obstacles avoided counter
        }

        if (other.CompareTag("Player"))
        {
            if (GameManager == null)
            {
                Destroy(gameObject);
                return;
            }

            // ONLY DECREASE LIFE IF SHIELD INACTIVE
            if (!GameManager.shieldIsActive)
            {
                GameManager.TriggerDamageFeedback();
                // GAME MANAGER DECREASE LIFE HERE
                GameManager.LoseAttempt();
                PlayClip(damageClip);
            }
            else
            {
                GameManager.TriggerShieldHitFeedback();
                GameManager.DeactivateShield();
                PlayClip(shieldDamageClip);
            }

            Destroy(gameObject);
        }
    }
    public void PlayClip(AudioClip clip)
    {
        if (clip != null)
        {
            AudioSource.PlayClipAtPoint(clip, transform.position);
        }
    }
}
