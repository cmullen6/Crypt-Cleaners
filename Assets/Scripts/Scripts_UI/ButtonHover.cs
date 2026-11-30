using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;

public class ButtonHover : MonoBehaviour, IPointerEnterHandler
{

    [Header("Audio")]
    [SerializeField] private AudioClip buttonHoverAudioClip;

    void IPointerEnterHandler.OnPointerEnter(PointerEventData eventData)
    {
        ButtonHoverNoise(eventData);
    }

    private void ButtonHoverNoise(PointerEventData eventData)
    {

        AudioManager.instance.SoundFXPlay(buttonHoverAudioClip, transform, 1f);

    }
   
}