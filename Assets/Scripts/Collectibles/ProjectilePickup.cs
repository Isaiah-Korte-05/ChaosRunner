using UnityEngine;

public class ProjectilePickup : MonoBehaviour
{
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip itemPickupClip;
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
            PlayClip(itemPickupClip);
        }
        else if (other.CompareTag("Despawn"))
        {
            // if missed clear without affecting anything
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