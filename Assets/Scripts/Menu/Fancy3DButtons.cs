using UnityEngine;

public class Fancy3DButtons : MonoBehaviour
{
    private Vector3 originalScale;
    private Vector3 targetScale;
    
    [Header("Animation Settings")]
    public float hoverMultiplier = 1.15f; // Grows by 15%
    public float clickMultiplier = 0.9f;  // Squishes to 90%
    public float animationSpeed = 15f;

    void Start()
    {
        originalScale = transform.localScale;
        targetScale = originalScale;
    }

    void Update()
    {
        // Smoothly transitions the size every frame
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.deltaTime * animationSpeed);
    }

    // We will trigger these from the XR Simple Interactable
    public void HoverEnter()
    {
        targetScale = originalScale * hoverMultiplier;
        VRHapticFeedback.TriggerBoth(0.12f, 0.04f);
    }

    public void HoverExit()
    {
        targetScale = originalScale;
    }

    public void ClickDown()
    {
        targetScale = originalScale * clickMultiplier;
        VRHapticFeedback.Click();
    }
}