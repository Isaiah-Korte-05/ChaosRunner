using UnityEngine;

public class DespawnManager : MonoBehaviour
{
    public GameManager GameManager;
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
        }

        if (other.CompareTag("Player"))
        {
            Destroy(gameObject);

            // ONLY DECREASE LIFE IF SHIELD INACTIVE
            if (!GameManager.shieldIsActive)
            {
                GameManager.TriggerDamageFeedback();
                // GAME MANAGER DECREASE LIFE HERE
                GameManager.LoseAttempt();
            }
            else
            {
                GameManager.TriggerShieldHitFeedback();
                GameManager.DeactivateShield();
            }
        }
    }
}
