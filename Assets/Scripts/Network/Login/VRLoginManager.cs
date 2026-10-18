using UnityEngine;
using TMPro; // Required for TextMeshPro
using UnityEngine.InputSystem;
using System.Collections.Generic;
using UnityEngine.XR;

public class VRLoginManager : MonoBehaviour
{
    [Header("UI References")]
    public TMP_InputField usernameInput;
    public TMP_InputField passwordInput;
    [Tooltip("Optional: input field to enter or display server IP / hostname")]
    public TMP_InputField serverIpInput;
    
    [Header("Default 1-Button Login Credentials")]
    public string defaultUsername = "student1";
    public string defaultPassword = "Xr7-903bf3878e32d26c";

    [Header("Authentication")]
    public AuthManager authManager;

    [Header("VR Input Settings (Optional)")]
    [Tooltip("Optional: Action Reference for B button / Exit. If unassigned, OpenXR secondaryButton is detected automatically.")]
    public InputActionReference bButtonAction;

    private List<UnityEngine.XR.InputDevice> cachedVRDevices = new List<UnityEngine.XR.InputDevice>();
    private bool _isVRBButtonPressed = false;
    private bool _isVRGuestButtonPressed = false;

    private void OnEnable()
    {
        if (bButtonAction != null)
        {
            bButtonAction.action.Enable();
            bButtonAction.action.performed += OnBButtonPressed;
        }
    }

    private void OnDisable()
    {
        if (bButtonAction != null)
        {
            bButtonAction.action.Disable();
            bButtonAction.action.performed -= OnBButtonPressed;
        }
    }

    private void OnBButtonPressed(InputAction.CallbackContext context)
    {
        QuitGame();
    }

    private bool IsPlaceholderOrEmpty(string val, string placeholderType)
    {
        if (string.IsNullOrWhiteSpace(val)) return true;
        string trimmed = val.Trim();
        if (trimmed.Equals(placeholderType, System.StringComparison.OrdinalIgnoreCase)) return true;
        if (trimmed.StartsWith("Enter ", System.StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    private void Start()
    {
        // Pre-fill server IP if input field is present
        if (serverIpInput != null && (string.IsNullOrWhiteSpace(serverIpInput.text) || serverIpInput.text.StartsWith("Enter ")))
        {
            serverIpInput.text = NetworkConfig.HOST;
        }

        // Pre-fill username and password if fields are present or contain placeholder text
        if (usernameInput != null && IsPlaceholderOrEmpty(usernameInput.text, "Enter Email"))
        {
            usernameInput.text = defaultUsername;
        }

        if (passwordInput != null && IsPlaceholderOrEmpty(passwordInput.text, "Enter Password"))
        {
            passwordInput.text = defaultPassword;
        }
    }

    private void Update()
    {
        var kb = Keyboard.current;
        var gp = Gamepad.current;

        bool triggerLogin = false;
        bool exitRequested = false;

        if (kb != null)
        {
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
            {
                triggerLogin = true;
            }
            if (kb.gKey.wasPressedThisFrame)
            {
                LoginAsGuest();
                return;
            }
            if (kb.bKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)
            {
                exitRequested = true;
            }
        }

        if (gp != null)
        {
            if (gp.buttonSouth.wasPressedThisFrame || gp.startButton.wasPressedThisFrame)
            {
                triggerLogin = true;
            }
            if (gp.xButton.wasPressedThisFrame || gp.selectButton.wasPressedThisFrame)
            {
                LoginAsGuest();
                return;
            }
            if (gp.buttonEast.wasPressedThisFrame || gp.bButton.wasPressedThisFrame)
            {
                exitRequested = true;
            }
        }

        // Check VR Right Controller Secondary Button ('B')
        cachedVRDevices.Clear();
        UnityEngine.XR.InputDevices.GetDevicesWithCharacteristics(
            UnityEngine.XR.InputDeviceCharacteristics.Right | UnityEngine.XR.InputDeviceCharacteristics.Controller, 
            cachedVRDevices);

        if (cachedVRDevices.Count > 0)
        {
            if (cachedVRDevices[0].TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton, out bool isPressed) && isPressed)
            {
                if (!_isVRBButtonPressed)
                {
                    _isVRBButtonPressed = true;
                    exitRequested = true;
                }
            }
            else
            {
                _isVRBButtonPressed = false;
            }
        }

        // Check VR Left Controller Primary ('X') or Secondary ('Y') for Guest Mode
        var leftDevices = new List<UnityEngine.XR.InputDevice>();
        UnityEngine.XR.InputDevices.GetDevicesWithCharacteristics(
            UnityEngine.XR.InputDeviceCharacteristics.Left | UnityEngine.XR.InputDeviceCharacteristics.Controller,
            leftDevices);

        if (leftDevices.Count > 0)
        {
            bool xOrYPressed = false;
            if (leftDevices[0].TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton, out bool xPressed) && xPressed) xOrYPressed = true;
            if (leftDevices[0].TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton, out bool yPressed) && yPressed) xOrYPressed = true;

            if (xOrYPressed)
            {
                if (!_isVRGuestButtonPressed)
                {
                    _isVRGuestButtonPressed = true;
                    LoginAsGuest();
                    return;
                }
            }
            else
            {
                _isVRGuestButtonPressed = false;
            }
        }

        if (exitRequested)
        {
            QuitGame();
            return;
        }

        if (triggerLogin)
        {
            AttemptLogin();
        }
    }

    public void LoginAsGuest()
    {
        VRHapticFeedback.Click();
        AuthManager manager = authManager != null ? authManager : Object.FindFirstObjectByType<AuthManager>();
        if (manager != null)
        {
            manager.LoginAsGuest();
        }
        else
        {
            Debug.LogError("[VRLoginManager] Could not find AuthManager in the scene!");
        }
    }

    public void AttemptLogin()
    {
        VRHapticFeedback.Click();
        AuthManager manager = authManager != null ? authManager : Object.FindFirstObjectByType<AuthManager>();
        if (manager == null)
        {
            Debug.LogError("[VRLoginManager] Could not find AuthManager in the scene!");
            return;
        }

        // If the player typed a custom Server IP, update and save it immediately
        if (serverIpInput != null && !string.IsNullOrWhiteSpace(serverIpInput.text))
        {
            NetworkConfig.SetHost(serverIpInput.text);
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

        // If credentials are blank or still contain placeholder text, auto-fill default credentials
        if (IsPlaceholderOrEmpty(enteredUsername, "Enter Email"))
        {
            enteredUsername = defaultUsername;
            usernameInput.text = defaultUsername;
        }

        if (IsPlaceholderOrEmpty(enteredPassword, "Enter Password"))
        {
            enteredPassword = defaultPassword;
            passwordInput.text = defaultPassword;
        }

        Debug.Log($"[VRLoginManager] Logging in user '{enteredUsername}' at server http://{NetworkConfig.HOST}:{NetworkConfig.API_PORT}");
        manager.LoginUser(enteredUsername, enteredPassword);
    }

    public void QuitGame()
    {
        VRHapticFeedback.Click();
        Debug.Log("[VRLoginManager] Button B pressed - Quitting Game...");
        VRScreenFader.FadeOutAndQuit(0.4f);
    }
}