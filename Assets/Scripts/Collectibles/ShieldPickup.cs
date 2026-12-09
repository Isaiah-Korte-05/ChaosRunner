using UnityEngine;

public class ShieldPickup : MonoBehaviour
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
            gameManager.ActivateShield();
            Destroy(gameObject);
            PlayClip(itemPickupClip);
        }
        else if (other.CompareTag("Despawn"))
        {
            // if missed clear without affecting score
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