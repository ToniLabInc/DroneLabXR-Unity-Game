using UnityEngine;
using TMPro; // Required for TextMeshPro

public class VRLoginManager : MonoBehaviour
{
    [Header("UI References")]
    public TMP_InputField usernameInput;
    public TMP_InputField passwordInput;
    
    [Header("Authentication")]
    public AuthManager authManager;

    public void AttemptLogin()
    {
        // Grab the text the user typed
        string enteredUsername = usernameInput.text;
        string enteredPassword = passwordInput.text;

        Debug.Log("Attempting to log in user: " + enteredUsername);
        
        Object.FindFirstObjectByType<AuthManager>().LoginUser(enteredUsername, enteredPassword);
    }
}