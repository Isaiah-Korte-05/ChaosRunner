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
    public float rotationOffset = 0f;      // rotates the obstacle around the Y-axis
}

public class SpawnManager : MonoBehaviour
{
    public ObstacleType[] obstacleTypes;
    [Range(0f, 1f)] public float twoObstacleChance = 0.4f;


    [Header("Shield Settings")]
    public GameObject shieldPrefab;
    [Range(0f, 1f)] public float baseShieldChance = 0.03f;         // Starting chance (e.g., 3% - fairly rare)
    public float shieldChanceIncreasePerScore = 0.001f;   // How much the chance increases per point scored
    [Range(0f, 1f)] public float maxShieldChance = 0.20f;         // Cap so it doesn't become too common later on
    public float shieldYOffset = 0f;

    [Header("Coin Settings")]
    public GameObject coinPrefab;
    [Range(0f, 1f)] public float coinSpawnChance = 0.6f;
    public float coinYOffset = 0f;

    [Header("Ammo Settings")]
    public GameObject ammoPrefab;
    [Range(0f, 1f)] public float baseAmmoChance = 0.05f;
    public float ammoChanceIncreasePerCoin = 0.001f;
    [Range(0f, 1f)] public float maxAmmoChance = 0.25f;
    public float ammoYOffset = 0f;

    public Transform[] spawnPoints;

    private GameManager gameManager;
    private List<GameObject> spawnedObjects = new();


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

        List<Transform> availablePoints = new(spawnPoints);
        int spawnCount = (Random.value < twoObstacleChance && spawnPoints.Length >= 2) ? 2 : 1;
        
        if(spawnCount == 1)
        {
            int pointIndex = Random.Range(0, availablePoints.Count);
            Transform randomPoint = availablePoints[pointIndex];
            availablePoints.RemoveAt(pointIndex);
            SpawnAtPoint(randomPoint, excludeSway: false);
        }
        // if two obstacles are to be spawned, don't spawn the sway obstacle
        else
        {
            for (int i = 0; i < 2; i++)
            {
                if (availablePoints.Count == 0) break;

                int pointIndex = Random.Range(0, availablePoints.Count);
                Transform chosenPoint = availablePoints[pointIndex];
                availablePoints.RemoveAt(pointIndex); // Remove so the second obstacle uses a different point

                SpawnAtPoint(chosenPoint, excludeSway: true);
            }
        }

        // Fill remaining empty spawn points with coins based on coinSpawnChance
        if (coinPrefab != null)
        {
            foreach (Transform emptyPoint in availablePoints)
            {
                if (Random.value < coinSpawnChance)
                {
                    SpawnCoinAtPoint(emptyPoint);
                }
            }
        }
    }

    private void SpawnAtPoint(Transform targetPoint, bool excludeSway)
    {
        GameObject prefabToSpawn;
        float rotationOffset = 0f;
        float yOffset;
        // Check if we should spawn a shield instead of an obstacle
        if (shieldPrefab != null && Random.value < GetCurrentShieldChance())
        {
            prefabToSpawn = shieldPrefab;
            yOffset = shieldYOffset;
        }
        // Check if we should spawn ammo instead of an obstacle
        else if (ammoPrefab != null && Random.value < GetCurrentAmmoChance())
        {
            prefabToSpawn = ammoPrefab;
            yOffset = ammoYOffset;
        }
        else
        {
            ObstacleType type = PickObstacleType(excludeSway);
            if (type == null)
            {
                Debug.Log("No obstacle types available.");
                return;
            }
            prefabToSpawn = type.prefab;
            yOffset = type.yOffset;
            rotationOffset = type.rotationOffset;
        }
        spawnedObjects.Add(Instantiate(
            prefabToSpawn,
            targetPoint.position + Vector3.up * yOffset,
            targetPoint.rotation * Quaternion.Euler(rotationOffset, 180, 0)
        ));
    }

    private void SpawnCoinAtPoint(Transform targetPoint)
    {
        if (coinPrefab != null)
        {
            spawnedObjects.Add(Instantiate(
                coinPrefab,
                targetPoint.position + Vector3.up * coinYOffset,
                targetPoint.rotation * Quaternion.Euler(0, 180, 0)
            ));
        }
    }

    // Calculates shield probability dynamically using the player's score
    float GetCurrentShieldChance()
    {
        int score = gameManager != null ? gameManager.playerScore : 0;

        // Base chance + incremental boost based on score
        float calculatedChance = baseShieldChance + (score * shieldChanceIncreasePerScore);

        // Clamp the value so it never exceeds maximum chance or drops below 0
        return Mathf.Clamp(calculatedChance, 0f, maxShieldChance);
    }

    // Calculates ammo probability dynamically using the player's score
    float GetCurrentAmmoChance()
    {
        int coins = gameManager != null ? gameManager.GetCoinCount() : 0;

        // Base chance + incremental boost based on score
        float calculatedChance = baseAmmoChance + (coins * ammoChanceIncreasePerCoin);

        // Clamp the value so it never exceeds maximum chance or drops below 0
        return Mathf.Clamp(calculatedChance, 0f, maxAmmoChance);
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

    public void DestroyAllSpawnedObjects()
    {
        foreach (GameObject obj in spawnedObjects)
        {
            if (obj != null)
            {
                Destroy(obj);
            }
        }
        spawnedObjects.Clear(); // Clear the list after destroying
    }
}