using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ExitDoor : MonoBehaviour
{
    [Header("Next Room")]
    [SerializeField] private string nextSceneName;

    [Tooltip("If enabled, requires Level 1 to be completed (Level 2 unlocked) before entering.")]
    [SerializeField] private bool requiresLevel2Unlocked = false;

    [Tooltip("Scene loaded when this door is a Level 2 door and Level 2 is unlocked.")]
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

    private string ResolveTargetSceneName()
    {
        if (requiresLevel2Unlocked)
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
        string targetScene = ResolveTargetSceneName();
        bool isLevel2Door = requiresLevel2Unlocked || targetScene == "L2_R1" || targetScene.EndsWith("/L2_R1");
        if (!isLevel2Door)
            return false;

        return GameProgression.Instance == null || !GameProgression.Instance.IsLevel2Unlocked;
    }

    private void Start()
    {
        if (randomizeReward)
        {
            CleaningManager.RollRandomReward(
                out rewardResource, out rewardAmount);
        }

        UpdateRewardPreview();
        UpdateDoorVisuals();
    }

    private void Update()
    {
        UpdateDoorVisuals();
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
            /*
            // Plays door close audio
            if (doorCloseAudioClip != null)
            {

                AudioManager.instance.SoundFXPlay(doorCloseAudioClip, transform, 1f);

            }

            */

        }

        if (unlockedVisual != null)
        {

            unlockedVisual.SetActive(unlocked);
            /*
            // Plays door open audio
            if (doorOpenAudioClip != null)
            {

                AudioManager.instance.SoundFXPlay(doorOpenAudioClip, transform, 1f);

            }
            */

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

        // The next room will award the resource shown on this door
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

        /*
        // Plays door enter audio
        if (enterDoorAudioClip != null)
        {

            AudioManager.instance.SoundFXPlay(enterDoorAudioClip, transform, 1f);

        }
        */

    }
}