using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Provides animated scale transitions, audio cues, and VR controller haptic pulses
/// for standard Unity UI buttons upon pointer hover, laser click, and submit events.
/// </summary>
public class FancyButton : MonoBehaviour, 
    IPointerEnterHandler, IPointerExitHandler, 
    IPointerDownHandler, IPointerUpHandler, 
    ISelectHandler, IDeselectHandler, ISubmitHandler
{
    [Header("Hover Settings")]
    /// <summary>
    /// Scale multiplier applied when the button is hovered or selected.
    /// </summary>
    [Tooltip("Scale multiplier applied when the button is hovered or selected.")]
    [Range(1.0f, 1.4f)]
    public float hoverScale = 1.1f;    

    /// <summary>
    /// Scale multiplier applied when the button is pressed down.
    /// </summary>
    [Tooltip("Scale multiplier applied when the button is pressed down.")]
    [Range(0.7f, 1.0f)]
    public float clickScale = 0.95f;   

    /// <summary>
    /// Interpolation rate for smooth scale animation transitions.
    /// </summary>
    [Tooltip("Speed of the smooth UI scale interpolation.")]
    [Range(5f, 30f)]
    public float animationSpeed = 15f; 

    [Header("Audio Settings (Optional)")]
    /// <summary>
    /// Optional AudioSource used to play hover and click sounds.
    /// </summary>
    [Tooltip("Optional AudioSource component for UI click and hover sounds.")]
    public AudioSource uiAudioSource;

    /// <summary>
    /// Audio clip played when hovering or selecting this button.
    /// </summary>
    [Tooltip("Audio clip played upon pointer hover or laser pointer focus.")]
    public AudioClip hoverSound;

    /// <summary>
    /// Audio clip played when pressing or submitting this button.
    /// </summary>
    [Tooltip("Audio clip played upon pointer click or controller trigger submit.")]
    public AudioClip clickSound;

    private Vector3 originalScale;
    private Vector3 targetScale;

    /// <summary>
    /// Unity Start callback. Caches initial transform scale.
    /// </summary>
    private void Start()
    {
        originalScale = transform.localScale;
        targetScale = originalScale;
    }

    /// <summary>
    /// Unity Update callback. Smoothly interpolates transform scale toward target scale.
    /// </summary>
    private void Update()
    {
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.deltaTime * animationSpeed);
    }

    /// <summary>
    /// Plays an audio clip as a one-shot sound effect on the UI audio source.
    /// </summary>
    /// <param name="clip">The audio clip to play.</param>
    private void PlaySound(AudioClip clip)
    {
        if (uiAudioSource != null && clip != null)
        {
            uiAudioSource.PlayOneShot(clip);
        }
    }

    /// <summary>
    /// Invoked when the pointer cursor enters the button bounds. Triggers hover scale, sound, and haptic buzz.
    /// </summary>
    /// <param name="eventData">Pointer event data.</param>
    public void OnPointerEnter(PointerEventData eventData) 
    {
        targetScale = originalScale * hoverScale;
        PlaySound(hoverSound);
        VRHapticFeedback.TriggerBoth(0.1f, 0.04f);
    }
    
    /// <summary>
    /// Invoked when the pointer cursor exits the button bounds. Restores default scale.
    /// </summary>
    /// <param name="eventData">Pointer event data.</param>
    public void OnPointerExit(PointerEventData eventData) => targetScale = originalScale;
    
    /// <summary>
    /// Invoked when pointer click press begins. Triggers pressed scale, click audio, and click haptic pulse.
    /// </summary>
    /// <param name="eventData">Pointer event data.</param>
    public void OnPointerDown(PointerEventData eventData) 
    {
        targetScale = originalScale * clickScale;
        PlaySound(clickSound);
        VRHapticFeedback.Click();
    }
    
    /// <summary>
    /// Invoked when pointer click is released. Restores hover scale.
    /// </summary>
    /// <param name="eventData">Pointer event data.</param>
    public void OnPointerUp(PointerEventData eventData) => targetScale = originalScale * hoverScale;

    /// <summary>
    /// Invoked when this button receives UI navigation focus. Triggers hover scale, sound, and haptics.
    /// </summary>
    /// <param name="eventData">Base event data.</param>
    public void OnSelect(BaseEventData eventData) 
    {
        targetScale = originalScale * hoverScale;
        PlaySound(hoverSound);
        VRHapticFeedback.TriggerBoth(0.1f, 0.04f);
    }
    
    /// <summary>
    /// Invoked when this button loses UI navigation focus. Restores normal scale.
    /// </summary>
    /// <param name="eventData">Base event data.</param>
    public void OnDeselect(BaseEventData eventData) => targetScale = originalScale;

    /// <summary>
    /// Invoked when submit action is executed on this button. Triggers click sound, haptics, and click punch animation.
    /// </summary>
    /// <param name="eventData">Base event data.</param>
    public void OnSubmit(BaseEventData eventData)
    {
        PlaySound(clickSound);
        VRHapticFeedback.Click();
        StartCoroutine(ControllerClickPunch());
    }

    /// <summary>
    /// Brief momentary scale punch animation for controller submissions.
    /// </summary>
    /// <returns>IEnumerator for coroutine sequencing.</returns>
    private IEnumerator ControllerClickPunch()
    {
        targetScale = originalScale * clickScale;
        yield return new WaitForSeconds(0.1f);
        targetScale = originalScale * hoverScale;
    }
}