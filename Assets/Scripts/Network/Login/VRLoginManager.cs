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
        if (usernameInput == null || passwordInput == null)
        {
            Debug.LogError("[VRLoginManager] Input fields are not assigned in the Inspector!");
            return;
        }

        // Grab the text the user typed
        string enteredUsername = usernameInput.text;
        string enteredPassword = passwordInput.text;

        Debug.Log("Attempting to log in user: " + enteredUsername);
        
        AuthManager manager = Object.FindFirstObjectByType<AuthManager>();
        if (manager == null)
        {
            Debug.LogError("[VRLoginManager] Could not find AuthManager in the scene!");
            return;
        }
        
        manager.LoginUser(enteredUsername, enteredPassword);
    }
}