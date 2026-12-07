using UnityEngine;

public class CoinPickup : MonoBehaviour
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
            // RIGHT NOW: just add score for every coin collected, same as if player avoided an obstacle. 
            // In the future, we can make coins worth more points or be used to buy special effects.
            gameManager.AddScore();
            gameManager.AddCoin(); // Increment the coin count in GameManager
            Destroy(gameObject);
        }
        else if (other.CompareTag("Despawn"))
        {
            // if missed clear without affecting score
            Destroy(gameObject);
        }
    }
}