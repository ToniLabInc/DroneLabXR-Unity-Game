using UnityEngine;

/// <summary>
/// Provides animated 3D scale feedback and VR controller haptics for physical 3D mesh buttons
/// triggered via XR Simple Interactables or pointer events in world space.
/// </summary>
public class Fancy3DButtons : MonoBehaviour
{
    private Vector3 originalScale;
    private Vector3 targetScale;
    
    [Header("Animation Settings")]
    /// <summary>
    /// Scale multiplier applied when an XR interactor hovers over the 3D button (defaults to 1.15).
    /// </summary>
    [Tooltip("Scale multiplier applied when an XR ray or hand hovers over the 3D button.")]
    [Range(1.0f, 1.5f)]
    public float hoverMultiplier = 1.15f;

    /// <summary>
    /// Scale multiplier applied when the button is clicked or pressed down (defaults to 0.90).
    /// </summary>
    [Tooltip("Scale multiplier applied when the button is clicked or depressed.")]
    [Range(0.7f, 1.0f)]
    public float clickMultiplier = 0.9f;

    /// <summary>
    /// Interpolation rate for smooth scale animation transitions.
    /// </summary>
    [Tooltip("Speed of the smooth scale spring interpolation animation.")]
    [Range(5f, 30f)]
    public float animationSpeed = 15f;

    /// <summary>
    /// Unity Start callback. Caches the initial 3D object scale.
    /// </summary>
    private void Start()
    {
        originalScale = transform.localScale;
        targetScale = originalScale;
    }

    /// <summary>
    /// Unity Update callback. Smoothly interpolates transform scale toward the target scale.
    /// </summary>
    private void Update()
    {
        // Smoothly transitions the size every frame
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.deltaTime * animationSpeed);
    }

    /// <summary>
    /// Invoked when an XR interactor hovers over this 3D button. Expands object scale and pulses haptics.
    /// </summary>
    public void HoverEnter()
    {
        targetScale = originalScale * hoverMultiplier;
        VRHapticFeedback.TriggerBoth(0.12f, 0.04f);
    }

    /// <summary>
    /// Invoked when an XR interactor exits hovering over this 3D button. Restores standard scale.
    /// </summary>
    public void HoverExit()
    {
        targetScale = originalScale;
    }

    /// <summary>
    /// Invoked when this 3D button is pressed or activated. Squishes object scale and triggers click haptics.
    /// </summary>
    public void ClickDown()
    {
        targetScale = originalScale * clickMultiplier;
        VRHapticFeedback.Click();
    }
}