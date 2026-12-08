using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ExitDoor : MonoBehaviour
{
    private const string Level2HubDoorTag = "Level2HubDoor";

    [Header("Next Room")]
    [SerializeField] private string nextSceneName;

    [Tooltip("Optional root object to enable/disable for the Level 2 hub door. Defaults to this GameObject.")]
    [SerializeField] private GameObject doorRootOverride;

    [Tooltip("Scene loaded when this door leads to Level 2.")]
    [SerializeField] private string level2SceneName = "L2_R1";

    [Header("Reward Preview")]
    [SerializeField] private TMP_Text rewardPreviewText;

    [SerializeField] private ResourceType rewardResource;
    [SerializeField, Min(1)] private int rewardAmount = 1;

    [Tooltip("Roll a new reward when this door initializes.")]
    [SerializeField] private bool randomizeReward = true;

    [Header("Door Visuals (Optional)")]
    [SerializeField] private GameObject lockedVisual;
    [SerializeField] private GameObject unlockedVisual;

    [Header("Audio")]
    [SerializeField] private AudioClip doorOpenAudioClip;
    [SerializeField] private AudioClip doorCloseAudioClip;
    [SerializeField] private AudioClip enterDoorAudioClip;

    private bool hasExited;
    private bool subscribedToProgression;

    private GameObject DoorRoot => doorRootOverride != null ? doorRootOverride : gameObject;

    private bool IsLevel2HubDoor()
    {
        if (CompareTag(Level2HubDoorTag))
            return true;

        string activeScene = SceneManager.GetActiveScene().name;
        string target = !string.IsNullOrWhiteSpace(level2SceneName) ? level2SceneName : nextSceneName;

        return (activeScene == "HUB" || activeScene.EndsWith("/HUB"))
            && !string.IsNullOrWhiteSpace(target)
            && (target == "L2_R1" || target.StartsWith("L2_"));
    }

    private string ResolveTargetSceneName()
    {
        if (IsLevel2HubDoor())
        {
            if (!string.IsNullOrWhiteSpace(level2SceneName))
                return level2SceneName;

            if (!string.IsNullOrWhiteSpace(nextSceneName))
                return nextSceneName;

            return "L2_R1";
        }

        return nextSceneName;
    }

    private bool IsLevel2GateLocked()
    {
        if (!IsLevel2HubDoor())
            return false;

        return GameProgression.Instance == null || !GameProgression.Instance.IsLevel2Unlocked;
    }

    private void Awake()
    {
        SubscribeToProgression();

        if (IsLevel2HubDoor())
        {
            bool unlocked = GameProgression.Instance != null && GameProgression.Instance.IsLevel2Unlocked;
            if (!unlocked && DoorRoot != null)
            {
                DoorRoot.SetActive(false);
            }
        }
    }

    private void OnEnable()
    {
        hasExited = false;
        SubscribeToProgression();
        RefreshLevel2GateState();
    }

    private void OnDestroy()
    {
        UnsubscribeFromProgression();
    }

    private void Start()
    {
        SubscribeToProgression();

        if (randomizeReward)
        {
            CleaningManager.RollRandomReward(
                out rewardResource, out rewardAmount);
        }

        UpdateRewardPreview();
        RefreshLevel2GateState();
        UpdateDoorVisuals();
    }

    private void Update()
    {
        SubscribeToProgression();
        RefreshLevel2GateState();
        UpdateDoorVisuals();
    }

    private void SubscribeToProgression()
    {
        if (subscribedToProgression || GameProgression.Instance == null)
            return;

        GameProgression.Instance.OnProgressionChanged += HandleProgressionChanged;
        subscribedToProgression = true;
    }

    private void UnsubscribeFromProgression()
    {
        if (!subscribedToProgression)
            return;

        if (GameProgression.Instance != null)
        {
            GameProgression.Instance.OnProgressionChanged -= HandleProgressionChanged;
        }

        subscribedToProgression = false;
    }

    private void HandleProgressionChanged()
    {
        RefreshLevel2GateState();
        UpdateDoorVisuals();
    }

    public void RefreshLevel2GateState()
    {
        if (!IsLevel2HubDoor())
            return;

        bool shouldBeVisible =
            GameProgression.Instance != null &&
            GameProgression.Instance.IsLevel2Unlocked;

        GameObject root = DoorRoot;
        if (root != null && root.activeSelf != shouldBeVisible)
        {
            root.SetActive(shouldBeVisible);
        }
    }

    private void UpdateRewardPreview()
    {
        if (rewardPreviewText != null)
        {
            rewardPreviewText.text =
                rewardResource + " x" + rewardAmount;
        }
    }

    private void UpdateDoorVisuals()
    {
        bool unlocked =
            (CleaningManager.Instance == null || CleaningManager.Instance.RoomComplete) &&
            !IsLevel2GateLocked();

        if (lockedVisual != null)
        {
            lockedVisual.SetActive(!unlocked);
        }

        if (unlockedVisual != null)
        {
            unlockedVisual.SetActive(unlocked);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hasExited || !other.CompareTag("Player"))
            return;

        if (CleaningManager.Instance != null && !CleaningManager.Instance.RoomComplete)
        {
            Debug.Log("Clean the entire room before leaving!");
            return;
        }

        if (IsLevel2GateLocked())
        {
            Debug.Log("Complete Level 1 to unlock Level 2!");
            return;
        }

        string targetScene = ResolveTargetSceneName();

        if (string.IsNullOrWhiteSpace(targetScene))
        {
            Debug.LogWarning(
                "ExitDoor: Next Scene Name is not assigned.", this);
            return;
        }

        string currentScene = SceneManager.GetActiveScene().name;
        if (currentScene == "Boss_Room" || currentScene.EndsWith("/Boss_Room"))
        {
            if (GameProgression.Instance != null)
            {
                GameProgression.Instance.UnlockLevel2();
            }
        }

        CleaningManager.PrepareNextRoomReward(
            rewardResource, rewardAmount);

        hasExited = true;

        if (RunManager.Instance != null)
        {
            if (!RunManager.Instance.RunActive)
            {
                RunManager.Instance.StartNewRun();
            }

            RunManager.Instance.CommitCurrentRoomResources();
        }

        Debug.Log("ExitDoor: Loading scene '" + targetScene + "'", this);
        SceneManager.LoadScene(targetScene);
    }
}