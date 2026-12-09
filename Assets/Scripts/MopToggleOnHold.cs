using UnityEngine;

public class MopToggleOnHold : MonoBehaviour
{
    [Header("Components to Hide")]
    [SerializeField] private SpriteRenderer mopRenderer;
    [SerializeField] private Collider2D mopCollider;

    [Header("Optional Behavior")]
    [Tooltip("If true, only hides when clicking directly on this mop's 2D collider.")]
    [SerializeField] private bool requireClickOnMop = false;

    [Tooltip("Optional child objects (like highlights or particles) to hide with the mop.")]
    [SerializeField] private GameObject[] childObjectsToToggle;

    private Camera mainCamera;
    private bool isHoldingForThisMop = false;

    private void Awake()
    {
        mainCamera = Camera.main;

        if (mopRenderer == null)
        {
            mopRenderer = GetComponent<SpriteRenderer>();
        }

        if (mopCollider == null)
        {
            mopCollider = GetComponent<Collider2D>();
        }
    }

    private void Update()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        if (Input.GetMouseButtonDown(0))
        {
            if (!requireClickOnMop || IsPointerOverMop())
            {
                isHoldingForThisMop = true;
                SetMopVisible(false);
            }
        }
        else if (Input.GetMouseButtonUp(0))
        {
            if (isHoldingForThisMop)
            {
                isHoldingForThisMop = false;
                SetMopVisible(true);
            }
        }
        else if (!Input.GetMouseButton(0) && isHoldingForThisMop)
        {
            // Safety fallback in case mouse-up happened outside the game window
            isHoldingForThisMop = false;
            SetMopVisible(true);
        }
    }

    private bool IsPointerOverMop()
    {
        if (mainCamera == null || mopCollider == null) return true;

        Vector3 mouseWorldPos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        Vector2 point2D = new Vector2(mouseWorldPos.x, mouseWorldPos.y);
        return mopCollider.OverlapPoint(point2D);
    }

    private void SetMopVisible(bool visible)
    {
        if (mopRenderer != null)
        {
            mopRenderer.enabled = visible;
        }

        if (mopCollider != null)
        {
            mopCollider.enabled = visible;
        }

        if (childObjectsToToggle != null)
        {
            for (int i = 0; i < childObjectsToToggle.Length; i++)
            {
                if (childObjectsToToggle[i] != null)
                {
                    childObjectsToToggle[i].SetActive(visible);
                }
            }
        }
    }
}