using UnityEngine;
using TMPro; // Required for TextMeshPro
using UnityEngine.InputSystem;

public class VRLoginManager : MonoBehaviour
{
    [Header("UI References")]
    public TMP_InputField usernameInput;
    public TMP_InputField passwordInput;
    
    [Header("Authentication")]
    public AuthManager authManager;

    private void Update()
    {
        var kb = Keyboard.current;
        var gp = Gamepad.current;

        bool triggerLogin = false;

        if (kb != null)
        {
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
            {
                triggerLogin = true;
            }
        }

        if (gp != null)
        {
            if (gp.buttonSouth.wasPressedThisFrame || gp.startButton.wasPressedThisFrame)
            {
                triggerLogin = true;
            }
        }

        if (triggerLogin)
        {
            AttemptLogin();
        }
    }

    public void AttemptLogin()
    {
        AuthManager manager = authManager != null ? authManager : Object.FindFirstObjectByType<AuthManager>();
        if (manager == null)
        {
            Debug.LogError("[VRLoginManager] Could not find AuthManager in the scene!");
            return;
        }

        if (usernameInput == null || passwordInput == null)
        {
            Debug.LogWarning("[VRLoginManager] Input fields not assigned, executing DevLogin directly.");
            manager.DevLogin();
            return;
        }

        // Grab the text the user typed
        string enteredUsername = usernameInput.text;
        string enteredPassword = passwordInput.text;

        // If credentials are blank, auto-fill dev test credentials for instant 1-button login
        if (string.IsNullOrWhiteSpace(enteredUsername) || string.IsNullOrWhiteSpace(enteredPassword))
        {
            Debug.Log("[VRLoginManager] Fields empty, auto-filling dev credentials for instant login.");
            enteredUsername = "student.dlxr@test.com";
            enteredPassword = "StudentPass!123";
            usernameInput.text = enteredUsername;
            passwordInput.text = enteredPassword;
        }

        Debug.Log("Attempting to log in user: " + enteredUsername);
        manager.LoginUser(enteredUsername, enteredPassword);
    }
}