using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ExitDoor : MonoBehaviour
{
    [Header("Next Room")]
    [SerializeField] private string nextSceneName;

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
            CleaningManager.Instance != null &&
            CleaningManager.Instance.RoomComplete;

        if (lockedVisual != null)
        {

            lockedVisual.SetActive(!unlocked);

            // Plays door close audio
            if (doorCloseAudioClip != null)
            {

                AudioManager.instance.SoundFXPlay(doorCloseAudioClip, transform, 1f);

            }

        }

        if (unlockedVisual != null)
        {

            unlockedVisual.SetActive(unlocked);

            // Plays door open audio
            if (doorOpenAudioClip != null)
            {

                AudioManager.instance.SoundFXPlay(doorOpenAudioClip, transform, 1f);

            }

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

        if (string.IsNullOrWhiteSpace(nextSceneName))
        {
            Debug.LogWarning(
                "ExitDoor: Next Scene Name is not assigned.", this);
            return;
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

        SceneManager.LoadScene(nextSceneName);


        // Plays door enter audio
        if (enterDoorAudioClip != null)
        {

            AudioManager.instance.SoundFXPlay(enterDoorAudioClip, transform, 1f);

        }

    }
}