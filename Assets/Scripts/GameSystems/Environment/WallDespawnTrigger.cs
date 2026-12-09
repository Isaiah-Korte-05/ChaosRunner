using UnityEngine;

[RequireComponent(typeof(Collider))]
public class WallDespawnTrigger : MonoBehaviour
{
    public Transform spawnPoint;

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        WallTeleport pair = other.GetComponentInParent<WallTeleport>();
        if (pair != null)
        {
            pair.TeleportTo(spawnPoint);
        }
    }
}