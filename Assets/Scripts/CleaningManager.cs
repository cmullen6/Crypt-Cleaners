using System.Collections.Generic;
using UnityEngine;

public class CleaningManager : MonoBehaviour
{
    public static CleaningManager Instance { get; private set; }

    // The next room receives its reward selection from the door entered.
    private static bool hasPendingReward;
    private static ResourceType pendingResource;
    private static int pendingAmount;

    [Header("Room Requirement")]
    [SerializeField, Range(0f, 1f)]
    private float requiredCleanPercentage = 1f;

    [Header("Room Reward")]
    [SerializeField] private GameObject rewardPrefab;

    [SerializeField]
    private ResourceType[] possibleRewards =
    {
        ResourceType.Gold,
        ResourceType.Wood,
        ResourceType.Stone,
        ResourceType.Iron,
        ResourceType.LichGem
    };

    [SerializeField, Min(1)] private int minimumRewardAmount = 1;
    [SerializeField, Min(1)] private int maximumRewardAmount = 5;

    [SerializeField]
    private ResourcePickup.RewardDestination rewardDestination =
        ResourcePickup.RewardDestination.CurrentRun;

    [Tooltip("Offset relative to the ExitDoor position where the completion reward spawns.")]
    [SerializeField]
    private Vector2 doorRewardOffset =
        new Vector2(0f, -1.5f);

    [SerializeField] private string playerTag = "Player";

    private readonly List<CleaningSpot> cleaningSpots = new();
    private readonly HashSet<CleaningSpot> cleanedSpots = new();

    private int totalSpots;
    private int cleanedSpotsCount;
    private int initialTileCount;

    private bool roomComplete;
    private bool rewardSpawned;

    private ResourceType roomRewardResource;
    private int roomRewardAmount;

    public float CleaningPercentage =>
        totalSpots <= 0
            ? 0f
            : Mathf.Clamp01((float)cleanedSpotsCount / totalSpots);

    public bool RoomComplete => roomComplete;
    public ResourceType RoomRewardResource => roomRewardResource;
    public int RoomRewardAmount => roomRewardAmount;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        SelectRoomReward();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void SelectRoomReward()
    {
        if (hasPendingReward)
        {
            roomRewardResource = pendingResource;
            roomRewardAmount = pendingAmount;
            hasPendingReward = false;
            return;
        }

        RollRandomReward(out roomRewardResource, out roomRewardAmount);
    }

    public static void PrepareNextRoomReward(
        ResourceType resource, int amount)
    {
        pendingResource = resource;
        pendingAmount = Mathf.Max(1, amount);
        hasPendingReward = true;
    }

    public static void RollRandomReward(
        out ResourceType resource, out int amount)
    {
        ResourceType[] available =
        {
            ResourceType.Gold,
            ResourceType.Wood,
            ResourceType.Stone,
            ResourceType.Iron,
            ResourceType.LichGem
        };

        resource = available[Random.Range(0, available.Length)];
        amount = Random.Range(1, 6);
    }

    public void RegisterCleaningSpot(CleaningSpot spot)
    {
        if (spot == null || cleaningSpots.Contains(spot))
            return;

        cleaningSpots.Add(spot);
        totalSpots++;

        CheckRoomCompletion();
    }

    public void RegisterTileCount(int count)
    {
        if (count <= 0)
            return;

        initialTileCount += count;
        totalSpots += count;

        CheckRoomCompletion();
    }

    public void SpotCleaned(CleaningSpot spot)
    {
        if (spot == null || !cleaningSpots.Contains(spot))
            return;

        if (!cleanedSpots.Add(spot))
            return;

        cleanedSpotsCount++;
        CheckRoomCompletion();
    }

    public void TileCleaned()
    {
        int cleanedTiles = cleanedSpotsCount - cleanedSpots.Count;

        if (cleanedTiles >= initialTileCount)
            return;

        cleanedSpotsCount++;
        CheckRoomCompletion();
    }

    private void CheckRoomCompletion()
    {
        if (roomComplete || totalSpots <= 0)
            return;

        if (CleaningPercentage < requiredCleanPercentage)
            return;

        roomComplete = true;

        Debug.Log(
            "Room complete! Reward: " +
            roomRewardResource + " x" + roomRewardAmount);

        SpawnRoomReward();
    }

    private void SpawnRoomReward()
    {
        if (rewardSpawned)
            return;

        if (rewardPrefab == null)
        {
            Debug.LogError(
                "CleaningManager: Assign a Reward Prefab.", this);
            return;
        }

        Vector3 spawnPosition;
        ExitDoor exitDoor = FindFirstObjectByType<ExitDoor>();

        if (exitDoor != null)
        {
            spawnPosition = exitDoor.transform.position +
                new Vector3(doorRewardOffset.x, doorRewardOffset.y, 0f);
        }
        else
        {
            GameObject player = GameObject.FindGameObjectWithTag(playerTag);
            if (player != null)
            {
                Debug.LogWarning(
                    "CleaningManager: No ExitDoor found in scene; falling back to Player position.",
                    this);
                spawnPosition = player.transform.position +
                    new Vector3(doorRewardOffset.x, doorRewardOffset.y, 0f);
            }
            else
            {
                Debug.LogWarning(
                    "CleaningManager: No ExitDoor or Player found in scene; using manager position.",
                    this);
                spawnPosition = transform.position +
                    new Vector3(doorRewardOffset.x, doorRewardOffset.y, 0f);
            }
        }

        GameObject reward = Instantiate(
            rewardPrefab, spawnPosition, Quaternion.identity);

        ResourcePickup pickup = reward.GetComponent<ResourcePickup>();

        if (pickup == null)
        {
            Debug.LogError(
                "Reward Prefab needs a ResourcePickup component.", reward);
            Destroy(reward);
            return;
        }

        pickup.ConfigurePickup(
            roomRewardResource,
            roomRewardAmount,
            rewardDestination
        );
        pickup.playerTag = playerTag;

        // Uncomment if you want the pickup to pop outward on spawn:
        // pickup.LaunchPickup();

        rewardSpawned = true;
    }

    public int GetCleanedCount() => cleanedSpotsCount;
    public int GetTotalCount() => totalSpots;
}
