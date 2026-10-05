using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections;

public class FancyButton : MonoBehaviour, 
    IPointerEnterHandler, IPointerExitHandler, 
    IPointerDownHandler, IPointerUpHandler, 
    ISelectHandler, IDeselectHandler, ISubmitHandler
{
    [Header("Hover Settings")]
    public float hoverScale = 1.1f;    
    public float clickScale = 0.95f;   
    public float animationSpeed = 15f; 

    [Header("Audio Settings (Optional)")]
    public AudioSource uiAudioSource;  // The speaker that plays the sound
    public AudioClip hoverSound;       // The "tick" sound when hovering
    public AudioClip clickSound;       // The "clack" sound when pressed

    private Vector3 originalScale;
    private Vector3 targetScale;

    private void Start()
    {
        originalScale = transform.localScale;
        targetScale = originalScale;
    }

    private void Update()
    {
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.deltaTime * animationSpeed);
    }

    // ─────────────────────────────────────────────
    // Helper Method to Play Sound
    // ─────────────────────────────────────────────
    private void PlaySound(AudioClip clip)
    {
        if (uiAudioSource != null && clip != null)
        {
            // PlayOneShot lets multiple sounds overlap without cutting each other off!
            uiAudioSource.PlayOneShot(clip);
        }
    }

    // ─────────────────────────────────────────────
    // MOUSE INPUTS
    // ─────────────────────────────────────────────
    
    public void OnPointerEnter(PointerEventData eventData) 
    {
        targetScale = originalScale * hoverScale;
        PlaySound(hoverSound);
        VRHapticFeedback.TriggerBoth(0.1f, 0.04f);
    }
    
    public void OnPointerExit(PointerEventData eventData) => targetScale = originalScale;
    
    public void OnPointerDown(PointerEventData eventData) 
    {
        targetScale = originalScale * clickScale;
        PlaySound(clickSound);
        VRHapticFeedback.Click();
    }
    
    public void OnPointerUp(PointerEventData eventData) => targetScale = originalScale * hoverScale;

    // ─────────────────────────────────────────────
    // CONTROLLER / KEYBOARD INPUTS
    // ─────────────────────────────────────────────

    public void OnSelect(BaseEventData eventData) 
    {
        targetScale = originalScale * hoverScale;
        PlaySound(hoverSound);
        VRHapticFeedback.TriggerBoth(0.1f, 0.04f);
    }
    
    public void OnDeselect(BaseEventData eventData) => targetScale = originalScale;

    public void OnSubmit(BaseEventData eventData)
    {
        PlaySound(clickSound);
        VRHapticFeedback.Click();
        StartCoroutine(ControllerClickPunch());
    }

    private IEnumerator ControllerClickPunch()
    {
        targetScale = originalScale * clickScale;
        yield return new WaitForSeconds(0.1f);
        targetScale = originalScale * hoverScale;
    }
}