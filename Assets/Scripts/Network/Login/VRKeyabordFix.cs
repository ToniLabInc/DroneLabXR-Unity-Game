using UnityEngine;
using UnityEngine.EventSystems; // Required for raw VR laser clicks
using TMPro;

[RequireComponent(typeof(TMP_InputField))]
// Adding IPointerClickHandler forces this script to listen to the XR Ray Interactor
public class VRKeyboardFix : MonoBehaviour, IPointerClickHandler 
{
    private TMP_InputField inputField;
    private TouchScreenKeyboard keyboard;

    void Start()
    {
        inputField = GetComponent<TMP_InputField>();
    }

    // This function fires the EXACT moment the VR laser trigger is pulled on this box
    public void OnPointerClick(PointerEventData eventData)
    {
        Debug.Log("VR Laser Clicked! Forcing keyboard open...");
        
        if (keyboard != null && TouchScreenKeyboard.visible) return;

        // Force the OS keyboard open
        keyboard = TouchScreenKeyboard.Open(inputField.text, TouchScreenKeyboardType.Default);
    }

    void Update()
    {
        // Safely sync the text from the floating keyboard back into your Unity UI
        if (keyboard != null && keyboard.status == TouchScreenKeyboard.Status.Visible)
        {
            inputField.text = keyboard.text;
        }
    }
}
