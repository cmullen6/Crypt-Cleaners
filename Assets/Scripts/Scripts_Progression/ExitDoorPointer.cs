using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;


public class ExitDoorPointer : MonoBehaviour
{
    [SerializeField] private Camera uiCamera;
    [SerializeField] private float borderSize = 100f;

    [Header("Room Cleaned Flashing Popup")]
    [SerializeField] private TMP_Text roomCleanedText;
    [SerializeField] private string roomCleanedMessage = "Room Cleaned!";
    [SerializeField, Min(0.05f)] private float flashInterval = 0.5f;

    private RectTransform parentRectTransform;
    private RectTransform pointerRectTransform;
    private ExitDoor exitDoor;
    private bool isShowing;
    private float flashTimer;
    private bool flashState = true;
    private bool loggedMissingDoor;
    private int currentScene;

    private void Awake()
    {
        parentRectTransform = GetComponent<RectTransform>();

        Transform pointerChild = transform.Find("Pointer");
        if (pointerChild != null)
        {
            pointerRectTransform = pointerChild.GetComponent<RectTransform>();
        }
        else
        {
            Debug.LogWarning("ExitDoorPointer: Child named 'Pointer' was not found under " + name, this);
        }

        if (roomCleanedText != null)
        {
            roomCleanedText.text = roomCleanedMessage;
            roomCleanedText.gameObject.SetActive(false);
        }

        exitDoor = FindAnyObjectByType<ExitDoor>(FindObjectsInactive.Include);
        SetPointerVisible(false);
    }

    private void SetPointerVisible(bool visible)
    {
        isShowing = visible;

        if (pointerRectTransform != null && pointerRectTransform.gameObject.activeSelf != visible)
        {
            pointerRectTransform.gameObject.SetActive(visible);
        }
    }

    private void UpdateRoomCleanedFlash(bool roomComplete)
    {
        if (roomCleanedText == null || currentScene == 1)
            return;

        if (!roomComplete)
        {
            flashTimer = 0f;
            flashState = true;
            if (roomCleanedText.gameObject.activeSelf)
                roomCleanedText.gameObject.SetActive(false);
            return;
        }

        if (roomCleanedText.text != roomCleanedMessage)
            roomCleanedText.text = roomCleanedMessage;

        flashTimer += Time.deltaTime;
        if (flashTimer >= flashInterval)
        {
            flashTimer -= flashInterval;
            flashState = !flashState;
        }

        if (roomCleanedText.gameObject.activeSelf != flashState)
            roomCleanedText.gameObject.SetActive(flashState);
    }

    private void Update()
    {

        currentScene = SceneManager.GetActiveScene().buildIndex;

        bool roomComplete =
            CleaningManager.Instance != null &&
            CleaningManager.Instance.RoomComplete;

        if (exitDoor == null)
        {
            exitDoor = FindAnyObjectByType<ExitDoor>(FindObjectsInactive.Include);
        }

        UpdateRoomCleanedFlash(roomComplete);

        if (!roomComplete)
        {
            if (isShowing)
                SetPointerVisible(false);
            return;
        }

        if (exitDoor == null)
        {
            if (!loggedMissingDoor)
            {
                Debug.LogWarning("ExitDoorPointer: Room is complete, but no ExitDoor was found in the scene.", this);
                loggedMissingDoor = true;
            }
            return;
        }

        if (!isShowing)
        {
            SetPointerVisible(true);
        }

        if (pointerRectTransform == null || parentRectTransform == null)
            return;

        Camera mainCam = Camera.main;
        if (mainCam == null)
            return;

        Vector3 targetPos = exitDoor.transform.position;
        targetPos.z = 0f;

        Vector3 fromPosition = mainCam.transform.position;
        fromPosition.z = 0f;
        Vector3 dir = (targetPos - fromPosition).normalized;

        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        if (angle < 0) angle += 360;

        pointerRectTransform.localEulerAngles = new Vector3(0, 0, angle);

        Vector3 targetPositionScreenPoint = mainCam.WorldToScreenPoint(targetPos);
        bool isOffScreen =
            targetPositionScreenPoint.x <= borderSize ||
            targetPositionScreenPoint.x >= Screen.width - borderSize ||
            targetPositionScreenPoint.y <= borderSize ||
            targetPositionScreenPoint.y >= Screen.height - borderSize;

        if (isOffScreen)
        {
            Vector3 cappedTargetScreenPosition = targetPositionScreenPoint;
            if (cappedTargetScreenPosition.x <= borderSize) cappedTargetScreenPosition.x = borderSize;
            if (cappedTargetScreenPosition.x >= Screen.width - borderSize) cappedTargetScreenPosition.x = Screen.width - borderSize;
            if (cappedTargetScreenPosition.y <= borderSize) cappedTargetScreenPosition.y = borderSize;
            if (cappedTargetScreenPosition.y >= Screen.height - borderSize) cappedTargetScreenPosition.y = Screen.height - borderSize;

            SetPointerScreenPosition(cappedTargetScreenPosition);
        }
        else
        {
            SetPointerScreenPosition(targetPositionScreenPoint);
        }
    }

    private void SetPointerScreenPosition(Vector3 screenPos)
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        Camera camForCanvas = null;

        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            camForCanvas = uiCamera != null ? uiCamera : canvas.worldCamera;
        }

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parentRectTransform,
                screenPos,
                camForCanvas,
                out Vector2 localPoint))
        {
            pointerRectTransform.localPosition = new Vector3(localPoint.x, localPoint.y, 0f);
        }
    }
}