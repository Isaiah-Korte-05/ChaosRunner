using UnityEngine;

public class ProjectileImpact : MonoBehaviour
{
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip damageClip;
    public string targetTag = "Obstacle";
    private void Awake()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
    }
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(targetTag))
        {
            Destroy(other.gameObject);
            PlayClip(damageClip);
            Destroy(gameObject);
        }
        else if (other.CompareTag("AmmoDespawn"))
        {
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
