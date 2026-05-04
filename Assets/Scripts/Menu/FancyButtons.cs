using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections;

public class FancyButton : MonoBehaviour, 
    IPointerEnterHandler, IPointerExitHandler, 
    IPointerDownHandler, IPointerUpHandler, 
    ISelectHandler, IDeselectHandler, ISubmitHandler
{
    [Header("Hover Settings")]
    public float hoverScale = 1.1f;    // How big it gets on hover (10% bigger)
    public float clickScale = 0.95f;   // How small it shrinks when clicked
    public float animationSpeed = 15f; // How fast it snaps to the new size

    private Vector3 originalScale;
    private Vector3 targetScale;

    private void Start()
    {
        // Save the starting size
        originalScale = transform.localScale;
        targetScale = originalScale;
    }

    private void Update()
    {
        // Smoothly animate towards the target size every frame
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.deltaTime * animationSpeed);
    }

    // ─────────────────────────────────────────────
    // MOUSE INPUTS
    // ─────────────────────────────────────────────
    
    public void OnPointerEnter(PointerEventData eventData) => targetScale = originalScale * hoverScale;
    public void OnPointerExit(PointerEventData eventData) => targetScale = originalScale;
    public void OnPointerDown(PointerEventData eventData) => targetScale = originalScale * clickScale;
    public void OnPointerUp(PointerEventData eventData) => targetScale = originalScale * hoverScale;

    // ─────────────────────────────────────────────
    // CONTROLLER / KEYBOARD INPUTS
    // ─────────────────────────────────────────────

    // When highlighted by a controller (D-pad/Joystick)
    public void OnSelect(BaseEventData eventData) => targetScale = originalScale * hoverScale;
    
    // When the highlight moves away to another button
    public void OnDeselect(BaseEventData eventData) => targetScale = originalScale;

    // When the player presses 'A', 'X', or 'Enter'
    public void OnSubmit(BaseEventData eventData)
    {
        // Controllers press buttons instantly, so we use a quick Coroutine to show the shrink animation
        StartCoroutine(ControllerClickPunch());
    }

    private IEnumerator ControllerClickPunch()
    {
        // Shrink down
        targetScale = originalScale * clickScale;
        
        // Wait a tiny fraction of a second
        yield return new WaitForSeconds(0.1f);
        
        // Pop back out to the hover size
        targetScale = originalScale * hoverScale;
    }
}