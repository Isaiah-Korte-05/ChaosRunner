using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class ObstacleType
{
    public string name = "Obstacle";
    public GameObject prefab;
    [Min(0f)] public float weight = 1f;  // 0 = never spawns
    public int minScore = 0;             // unlocks once playerScore reaches this
    public float yOffset = 0f;           // raises tall obstacles so they sit on the ground
}

public class SpawnManager : MonoBehaviour
{
    public ObstacleType[] obstacleTypes;
    public GameObject shieldPrefab;
    [Range(0f, 1f)] public float shieldChance = 0.08f;

    [Range(0f, 1f)] public float twoObstacleChance = 0.4f;

    public Transform[] spawnPoints;

    private GameManager gameManager;

    void Start()
    {
        gameManager = FindAnyObjectByType<GameManager>();
    }

    public void SpawnWave()
    {
        if (spawnPoints.Length == 0)
        {
            Debug.Log("No spawn points assigned.");
            return;
        }

        int spawnCount = (Random.value < twoObstacleChance && spawnPoints.Length >= 2) ? 2 : 1;
        
        if(spawnCount == 1)
        {
            Transform randomPoint = spawnPoints[Random.Range(0, spawnPoints.Length)];
            SpawnAtPoint(randomPoint, excludeSway: false);
        }
        // if two obstacles are to be spawned, don't spawn the sway obstacle
        else
        {
            List<Transform> availablePoints = new List<Transform>(spawnPoints);

            for (int i = 0; i < 2; i++)
            {
                if (availablePoints.Count == 0) break;

                int pointIndex = Random.Range(0, availablePoints.Count);
                Transform chosenPoint = availablePoints[pointIndex];
                availablePoints.RemoveAt(pointIndex); // Remove so the second obstacle uses a different point

                SpawnAtPoint(chosenPoint, excludeSway: true);
            }
        }
    }

    private void SpawnAtPoint(Transform targetPoint, bool excludeSway)
    {
        GameObject prefabToSpawn;
        float yOffset = 0f;
        //if (!excludeSway && shieldPrefab != null && Random.value < shieldChance)
        //{
        //    prefabToSpawn = shieldPrefab;
        //}
        //else
        {
            ObstacleType type = PickObstacleType(excludeSway);
            if (type == null)
            {
                Debug.Log("No obstacle types available.");
                return;
            }
            prefabToSpawn = type.prefab;
            yOffset = type.yOffset;
        }
        Instantiate(
            prefabToSpawn,
            targetPoint.position + Vector3.up * yOffset,
            targetPoint.rotation * Quaternion.Euler(0, 180, 0)
        );
    }

    ObstacleType PickObstacleType(bool excludeSway)
    {
        int score = gameManager != null ? gameManager.playerScore : 0;

        float totalWeight = 0f;
        for (int i = 0; i < obstacleTypes.Length; i++)
        {
            if (excludeSway && i == 2) continue; // Skip the sway obstacle
            ObstacleType t = obstacleTypes[i];
            if (t.prefab != null && score >= t.minScore) totalWeight += t.weight;
        }

        if (totalWeight <= 0f) return null;

        float roll = Random.value * totalWeight;
        for (int i = 0; i < obstacleTypes.Length; i++)
        {
            if (excludeSway && i == 2) continue;
            ObstacleType t = obstacleTypes[i];
            if (t.prefab == null || score < t.minScore || t.weight <= 0f) continue;

            roll -= t.weight;
            if (roll <= 0f) return t;
        }
        return null;
    }
}