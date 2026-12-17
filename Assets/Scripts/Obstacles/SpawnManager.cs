using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

[System.Serializable]
public class ObstacleType
{
    public string name = "Obstacle";
    public GameObject prefab;
    [Min(0f)] public float weight = 1f;  // 0 = never spawns
    public int minScore = 0;        // unlocks once checkpointsPassed reaches this
    public float yOffset = 0f;           // raises tall obstacles so they sit on the ground
    public float rotationOffset = 0f;    // rotates the obstacle around the Y-axis
    public ObstacleTypeEnum obstacleType = ObstacleTypeEnum.None;  // Enum to specify the type of obstacle
}

public enum ObstacleTypeEnum
{
    None,
    Sway,
    Tall,
    Short
}

public class SpawnManager : MonoBehaviour
{
    public ObstacleType[] obstacleTypes;
    [Range(0f, 1f)] public float twoObstacleChance = 0.4f;
    private int checkpointPassed = 0;

    [Header("Checkpoint Unlock Tiers")]
    public int shieldUnlockCheckpoint = 1; // Checkpoint at which shields become available
    public int ammoUnlockCheckpoint = 2;   // Checkpoint at which ammo becomes available
    public int fullUnlockCheckpoint = 3;   // Checkpoint at which all obstacles become available


    [Header("Full Difficulty Settings")]
    [Range(0f, 1f)] public float threeObstacleChance = 0.25f; // Chance to spawn three obstacles at once
    [Range(0f, 1f)] public float zeroYOffsetChance = 0.35f;

    [Header("Shield Settings")]
    public GameObject shieldPrefab;
    [Range(0f, 1f)] public float baseShieldChance = 0.03f;  // Starting chance
    public float shieldChanceIncreasePerScore = 0.001f;     // How much the chance increases per point scored
    [Range(0f, 1f)] public float maxShieldChance = 0.20f;   // Cap so it doesn't become too common later on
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

    public void SpawnWave(int checkpointPassed)
    {
        if (spawnPoints.Length == 0)
        {
            Debug.Log("No spawn points assigned.");
            return;
        }

        this.checkpointPassed = checkpointPassed; // Update the checkpointPassed value for this wave

        List<Transform> availablePoints = new(spawnPoints);

        TrySpawnPickup(availablePoints);

        int spawnCount = ChooseObstacleCount(availablePoints.Count);
        bool excludeSway = spawnCount >= 2; // Exclude sway obstacles if we're spawning two

        for (int i = 0; i < spawnCount && availablePoints.Count > 0; i++)
        {
            int pointIndex = Random.Range(0, availablePoints.Count);
            Transform randomPoint = availablePoints[pointIndex];
            availablePoints.RemoveAt(pointIndex);

            SpawnObstacleAtPoint(randomPoint, excludeSway);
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

    private int ChooseObstacleCount(int remainingPoints)
    {
        if (remainingPoints <= 0) return 0;
        
        bool isFullDifficulty = checkpointPassed >= fullUnlockCheckpoint;

        if (isFullDifficulty && remainingPoints >= 3 && Random.value < threeObstacleChance)
        {
            return 3;
        }
        if (remainingPoints >= 2 && Random.value < twoObstacleChance)
        {
            return 2;
        }

        return 1;
    }

    private void TrySpawnPickup(List<Transform> availablePoints)
    {
        if (availablePoints.Count == 0) return;

        bool canSpawnShield = shieldPrefab != null && checkpointPassed >= shieldUnlockCheckpoint;
        bool canSpawnAmmo = ammoPrefab != null && checkpointPassed >= ammoUnlockCheckpoint;

        if (!canSpawnShield && !canSpawnAmmo) return; // No pickups available to spawn

        float shieldChance = canSpawnShield ? GetCurrentShieldChance() : 0f;
        float ammoChance = canSpawnAmmo ? GetCurrentAmmoChance() : 0f;

        bool spawnShield = canSpawnShield && Random.value < shieldChance;
        bool spawnAmmo = !spawnShield && canSpawnAmmo && Random.value < ammoChance;

        if (!spawnShield && !spawnAmmo) return; // No pickup will be spawned

        int pointIndex = Random.Range(0, availablePoints.Count);
        Transform pickupPoint = availablePoints[pointIndex];
        availablePoints.RemoveAt(pointIndex); // Remove the point so it won't be used for another spawn

        if (spawnShield)
        {
            spawnedObjects.Add(Instantiate(
                shieldPrefab,
                pickupPoint.position + Vector3.up * shieldYOffset,
                pickupPoint.rotation * Quaternion.Euler(0f, 0f, 0f)
            ));
        }
        else if (spawnAmmo)
        {
            spawnedObjects.Add(Instantiate(
                ammoPrefab,
                pickupPoint.position + Vector3.up * ammoYOffset,
                pickupPoint.rotation * Quaternion.Euler(0f, 180f, 0f)
            ));
        }
    }

    private void SpawnObstacleAtPoint(Transform targetPoint, bool excludeSway)
    {
        ObstacleType type = PickObstacleType(excludeSway);
        if (type == null)
        {
            Debug.Log("No obstacle types available.");
            return;
        }

        float finalYOffset = type.yOffset;
        if (checkpointPassed >= fullUnlockCheckpoint && type.obstacleType == ObstacleTypeEnum.Tall && Random.value < zeroYOffsetChance)
        {
            finalYOffset = 1.5f; // lower tall obstacles to ground level for variety
        }

        GameObject spawned = Instantiate(
            type.prefab,
            targetPoint.position + Vector3.up * finalYOffset,
            targetPoint.rotation * Quaternion.Euler(type.rotationOffset, 180, 0)
        );
        spawnedObjects.Add(spawned);

        if (checkpointPassed >= fullUnlockCheckpoint && type.obstacleType == ObstacleTypeEnum.Sway)
        {
            SineSway swayComponent = spawned.GetComponent<SineSway>();
            if (swayComponent != null)
                swayComponent.IncreaseSway();
        }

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
        float totalWeight = 0f;
        for (int i = 0; i < obstacleTypes.Length; i++)
        {
            ObstacleType t = obstacleTypes[i];
            if (t == null || t.prefab == null || t.weight <= 0f) continue;
            if (checkpointPassed < t.minScore) continue;                            // Skip if the player's checkpoint score is below the minimum required for this obstacle
            if (excludeSway && t.obstacleType == ObstacleTypeEnum.Sway) continue;   // Skip sway obstacles if we're excluding them
            
            totalWeight += t.weight;
        }

        if (totalWeight <= 0f) return null;

        float roll = Random.value * totalWeight;
        for (int i = 0; i < obstacleTypes.Length; i++)
        {
            ObstacleType t = obstacleTypes[i];
            if (t == null || t.prefab == null || t.weight <= 0f) continue;
            if (checkpointPassed < t.minScore) continue;                            // Skip if the player's checkpoint score is below the minimum required for this obstacle
            if (excludeSway && t.obstacleType == ObstacleTypeEnum.Sway) continue;   // Skip sway obstacles if we're excluding them
            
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