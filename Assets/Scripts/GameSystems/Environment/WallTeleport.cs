using System.Collections.Generic;
using UnityEngine;

public class WallTeleport : MonoBehaviour
{
    public float wallLength = 40f;

    public static readonly List<WallTeleport> AllPairs = new List<WallTeleport>();

    private float fixedX;
    private float fixedY;
    private float lastTeleportTime = -10f;

    void Awake()
    {
        fixedX = transform.position.x;
        fixedY = transform.position.y;
    }

    void OnEnable()
    {
        if (!AllPairs.Contains(this))
            AllPairs.Add(this);
    }

    void OnDisable()
    {
        AllPairs.Remove(this);
    }

    public void TeleportTo(Transform spawnPoint)
    {
        if (spawnPoint == null) return;

        if (Time.time - lastTeleportTime < 0.05f) return;
        lastTeleportTime = Time.time;

        float targetZ = spawnPoint.position.z;

        for (int i = 0; i < AllPairs.Count; i++)
        {
            WallTeleport other = AllPairs[i];
            if (other == this) continue;

            float nextSlotZ = other.transform.position.z + wallLength;
            if (nextSlotZ > targetZ)
                targetZ = nextSlotZ;
        }

        transform.position = new Vector3(fixedX, fixedY, targetZ);
    }
}