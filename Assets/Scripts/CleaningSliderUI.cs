using UnityEngine;
using UnityEngine.UI;

public class CleaningSliderUI : MonoBehaviour
{
    [Header("Slider References")]
    [SerializeField] private Slider cleaningSlider;
    [SerializeField] private Image fillImage;
    [SerializeField] private Image handleImage;

    [Header("Progress Smoothing")]
    [SerializeField, Min(0.1f)] private float fillSpeed = 8f;
    [SerializeField] private bool fillToFullOnRoomComplete = false;

    [Header("Fill & Handle Colors")]
    [SerializeField] private Color cleaningPurple = new Color(0.62f, 0.12f, 0.85f, 1f);
    [SerializeField] private Color cleanedGold = new Color(1f, 0.82f, 0.12f, 1f);
    [SerializeField, Min(0.01f)] private float colorTransitionSpeed = 3f;
    [SerializeField] private bool instantGoldOnRoomComplete = false;
    [SerializeField] private bool tintHandleColor = true;

    [Header("Optional Border / Glow")]
    [Tooltip("Dedicated border/glow Image behind the slider (not the inner Background track).")]
    [SerializeField] private Graphic borderGraphic;
    [SerializeField] private Color normalBorderColor = new Color(0.2f, 0.2f, 0.25f, 1f);
    [SerializeField] private Color glowBorderColor = new Color(1f, 0.85f, 0.2f, 1f);
    [SerializeField] private bool pulseFillWhenNoBorder = true;
    [SerializeField, Min(0.1f)] private float pulseSpeed = 4f;
    [SerializeField, Range(0f, 0.6f)] private float pulseAmount = 0.25f;

    private Color currentColor;
    private Color currentBorderColor;
    private float displayedValue;

    private void Awake()
    {
        if (cleaningSlider == null)
            cleaningSlider = GetComponent<Slider>();

        if (fillImage == null && cleaningSlider != null && cleaningSlider.fillRect != null)
            fillImage = cleaningSlider.fillRect.GetComponent<Image>();

        if (handleImage == null && cleaningSlider != null && cleaningSlider.handleRect != null)
            handleImage = cleaningSlider.handleRect.GetComponent<Image>();

        currentColor = cleaningPurple;
        currentBorderColor = normalBorderColor;
        displayedValue = 0f;

        if (cleaningSlider != null)
        {
            cleaningSlider.minValue = 0f;
            cleaningSlider.maxValue = 1f;
            cleaningSlider.value = 0f;
        }

        ApplyMainColor(currentColor);

        if (borderGraphic != null)
            borderGraphic.color = currentBorderColor;
    }

    private void Update()
    {
        float rawProgress = 0f;
        bool roomComplete = false;

        if (CleaningManager.Instance != null)
        {
            rawProgress = CleaningManager.Instance.CleaningPercentage;
            roomComplete = CleaningManager.Instance.RoomComplete;
        }

        float targetSliderValue = (roomComplete && fillToFullOnRoomComplete)
            ? 1f
            : Mathf.Clamp01(rawProgress);

        displayedValue = Mathf.MoveTowards(
            displayedValue,
            targetSliderValue,
            Time.deltaTime * fillSpeed
        );

        if (cleaningSlider != null)
            cleaningSlider.value = displayedValue;

        UpdateMainColors(displayedValue, roomComplete);
        UpdateBorderAndGlow(roomComplete);
    }

    private void UpdateMainColors(float progress, bool roomComplete)
    {
        Color targetColor = roomComplete
            ? cleanedGold
            : Color.Lerp(cleaningPurple, cleanedGold, progress);

        if (roomComplete && instantGoldOnRoomComplete)
        {
            currentColor = cleanedGold;
        }
        else
        {
            currentColor = Color.Lerp(
                currentColor,
                targetColor,
                Time.deltaTime * colorTransitionSpeed
            );
        }

        Color displayColor = currentColor;

        if (roomComplete && borderGraphic == null && pulseFillWhenNoBorder)
        {
            displayColor = ApplyPulse(cleanedGold);
        }

        ApplyMainColor(displayColor);
    }

    private void ApplyMainColor(Color color)
    {
        if (fillImage != null)
            fillImage.color = color;

        if (handleImage != null && tintHandleColor)
            handleImage.color = color;
    }

    private void UpdateBorderAndGlow(bool roomComplete)
    {
        if (borderGraphic == null)
            return;

        if (!roomComplete)
        {
            currentBorderColor = Color.Lerp(
                currentBorderColor,
                normalBorderColor,
                Time.deltaTime * colorTransitionSpeed
            );
            borderGraphic.color = currentBorderColor;
            return;
        }

        Color pulsedGold = ApplyPulse(glowBorderColor);
        currentBorderColor = Color.Lerp(
            currentBorderColor,
            pulsedGold,
            Time.deltaTime * (colorTransitionSpeed * 2f)
        );
        borderGraphic.color = currentBorderColor;
    }

    private Color ApplyPulse(Color baseColor)
    {
        float wave = (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f;
        float brightnessBoost = 1f + (wave * pulseAmount);

        return new Color(
            Mathf.Clamp01(baseColor.r * brightnessBoost),
            Mathf.Clamp01(baseColor.g * brightnessBoost),
            Mathf.Clamp01(baseColor.b * brightnessBoost),
            baseColor.a
        );
    }
}
