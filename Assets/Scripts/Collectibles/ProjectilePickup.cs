using UnityEngine;

public class ProjectilePickup : MonoBehaviour
{
    private GameManager gameManager;

    void Start()
    {
        gameManager = FindAnyObjectByType<GameManager>();
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            gameManager.AddAmmo(); // Increment the projectile count in GameManager
            Destroy(gameObject);
        }
        else if (other.CompareTag("Despawn"))
        {
            // if missed clear without affecting anything
            Destroy(gameObject);
        }
    }
}