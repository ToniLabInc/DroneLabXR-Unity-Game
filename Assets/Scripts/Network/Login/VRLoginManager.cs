using UnityEngine;
using TMPro; // Required for TextMeshPro
using UnityEngine.InputSystem;
using System.Collections.Generic;
using UnityEngine.XR;

/// <summary>
/// Controls the VR login scene user interface, routing inputs via Meta Quest Touch controllers
/// to authenticate, enter guest mode, or exit the application.
/// </summary>
public class VRLoginManager : MonoBehaviour
{
    /// <summary>
    /// TextMeshPro input field for entering email or username.
    /// </summary>
    [Header("UI References")]
    [Tooltip("TextMeshPro input field for entering email or Moodle student username.")]
    public TMP_InputField usernameInput;

    /// <summary>
    /// TextMeshPro input field for entering the account password.
    /// </summary>
    [Tooltip("TextMeshPro input field for entering the Moodle account password.")]
    public TMP_InputField passwordInput;

    /// <summary>
    /// Optional TextMeshPro input field for custom server IP address or hostname.
    /// </summary>
    [Tooltip("Optional: input field to enter or display server IP / hostname")]
    public TMP_InputField serverIpInput;
    
    /// <summary>
    /// Preconfigured fallback username used for 1-click login.
    /// </summary>
    [Header("Default 1-Button Login Credentials")]
    [Tooltip("Preconfigured student username used for 1-click instant login.")]
    public string defaultUsername = "student1";

    /// <summary>
    /// Preconfigured fallback password used for 1-click login.
    /// </summary>
    [Tooltip("Preconfigured password used for 1-click instant login.")]
    public string defaultPassword = "Xr7-903bf3878e32d26c";

    /// <summary>
    /// Optional direct Inspector reference to the AuthManager service.
    /// </summary>
    [Header("Authentication")]
    [Tooltip("Direct Inspector reference to the AuthManager service component (auto-detected if unassigned).")]
    public AuthManager authManager;

    /// <summary>
    /// Optional Input Action Reference for the 'B' button or exit action.
    /// </summary>
    [Header("VR Input Settings (Optional)")]
    [Tooltip("Optional: Action Reference for B button / Exit. If unassigned, OpenXR secondaryButton is detected automatically.")]
    public InputActionReference bButtonAction;

    /// <summary>
    /// Preallocated right controller device buffer.
    /// </summary>
    private List<UnityEngine.XR.InputDevice> cachedVRDevices = new List<UnityEngine.XR.InputDevice>();

    /// <summary>
    /// Preallocated left controller device buffer.
    /// </summary>
    private List<UnityEngine.XR.InputDevice> cachedLeftVRDevices = new List<UnityEngine.XR.InputDevice>();

    /// <summary>
    /// Debounce flag for right controller 'A' button presses.
    /// </summary>
    private bool _isVRAButtonPressed = false;

    /// <summary>
    /// Debounce flag for right controller 'B' button presses.
    /// </summary>
    private bool _isVRBButtonPressed = false;

    /// <summary>
    /// Debounce flag for left controller guest mode button presses.
    /// </summary>
    private bool _isVRGuestButtonPressed = false;

    /// <summary>
    /// Hooks input action callbacks when enabled.
    /// </summary>
    private void OnEnable()
    {
        if (bButtonAction != null)
        {
            bButtonAction.action.Enable();
            bButtonAction.action.performed += OnBButtonPressed;
        }
    }

    /// <summary>
    /// Unhooks input action callbacks when disabled.
    /// </summary>
    private void OnDisable()
    {
        if (bButtonAction != null)
        {
            bButtonAction.action.Disable();
            bButtonAction.action.performed -= OnBButtonPressed;
        }
    }

    /// <summary>
    /// Callback triggered when the 'B' action fires via the Input System.
    /// </summary>
    /// <param name="context">Action callback context.</param>
    private void OnBButtonPressed(InputAction.CallbackContext context)
    {
        QuitGame();
    }

    /// <summary>
    /// Checks whether an input field's text is empty, whitespace, or default placeholder text.
    /// </summary>
    /// <param name="val">The input text string to evaluate.</param>
    /// <param name="placeholderType">The placeholder template string (e.g. "Enter Email").</param>
    /// <returns>True if the string should be treated as empty or placeholder.</returns>
    private bool IsPlaceholderOrEmpty(string val, string placeholderType)
    {
        if (string.IsNullOrWhiteSpace(val)) return true;
        string trimmed = val.Trim();
        if (trimmed.Equals(placeholderType, System.StringComparison.OrdinalIgnoreCase)) return true;
        if (trimmed.StartsWith("Enter ", System.StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    /// <summary>
    /// Pre-populates UI fields with default credentials and network host configurations.
    /// </summary>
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

    /// <summary>
    /// Polls VR controller inputs each frame for login triggers, guest bypass, or quit requests.
    /// </summary>
    private void Update()
    {
        bool triggerLogin = false;
        bool exitRequested = false;

        ProcessVRRightController(ref triggerLogin, ref exitRequested);
        ProcessVRLeftController();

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

    /// <summary>
    /// Reads OpenXR right controller buttons: 'A' to attempt login, 'B' to exit application.
    /// </summary>
    /// <param name="triggerLogin">Out parameter set true if the 'A' button was pressed.</param>
    /// <param name="exitRequested">Out parameter set true if the 'B' button was pressed.</param>
    private void ProcessVRRightController(ref bool triggerLogin, ref bool exitRequested)
    {
        cachedVRDevices.Clear();
        UnityEngine.XR.InputDevices.GetDevicesWithCharacteristics(
            UnityEngine.XR.InputDeviceCharacteristics.Right | UnityEngine.XR.InputDeviceCharacteristics.Controller, 
            cachedVRDevices);

        if (cachedVRDevices.Count > 0)
        {
            // Primary button ('A') -> Attempt Login
            if (cachedVRDevices[0].TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton, out bool aPressed) && aPressed)
            {
                if (!_isVRAButtonPressed)
                {
                    _isVRAButtonPressed = true;
                    triggerLogin = true;
                }
            }
            else
            {
                _isVRAButtonPressed = false;
            }

            // Secondary button ('B') -> Exit
            if (cachedVRDevices[0].TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton, out bool bPressed) && bPressed)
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
    }

    /// <summary>
    /// Reads OpenXR left controller primary ('X') and secondary ('Y') buttons to trigger guest mode bypass.
    /// </summary>
    private void ProcessVRLeftController()
    {
        cachedLeftVRDevices.Clear();
        UnityEngine.XR.InputDevices.GetDevicesWithCharacteristics(
            UnityEngine.XR.InputDeviceCharacteristics.Left | UnityEngine.XR.InputDeviceCharacteristics.Controller,
            cachedLeftVRDevices);

        if (cachedLeftVRDevices.Count > 0)
        {
            bool xOrYPressed = false;
            if (cachedLeftVRDevices[0].TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton, out bool xPressed) && xPressed) xOrYPressed = true;
            if (cachedLeftVRDevices[0].TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton, out bool yPressed) && yPressed) xOrYPressed = true;

            if (xOrYPressed)
            {
                if (!_isVRGuestButtonPressed)
                {
                    _isVRGuestButtonPressed = true;
                    LoginAsGuest();
                }
            }
            else
            {
                _isVRGuestButtonPressed = false;
            }
        }
    }

    /// <summary>
    /// Triggers offline guest mode bypass via the active AuthManager service.
    /// </summary>
    public void LoginAsGuest()
    {
        VRHapticFeedback.Click();
        AuthManager manager = authManager != null ? authManager : (ServiceLocator.TryGet<AuthManager>(out var m) ? m : null);
        if (manager != null)
        {
            manager.LoginAsGuest();
        }
        else
        {
            Debug.LogError("[VRLoginManager] Could not find AuthManager in the scene!");
        }
    }

    /// <summary>
    /// Validates inputs, saves custom host if specified, and submits login credentials to the AuthManager service.
    /// </summary>
    public void AttemptLogin()
    {
        VRHapticFeedback.Click();
        AuthManager manager = authManager != null ? authManager : (ServiceLocator.TryGet<AuthManager>(out var m) ? m : null);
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

    /// <summary>
    /// Gracefully exits the VR application after playing haptics and screen fade-out.
    /// </summary>
    public void QuitGame()
    {
        VRHapticFeedback.Click();
        Debug.Log("[VRLoginManager] Button B pressed - Quitting Game...");
        VRScreenFader.FadeOutAndQuit(0.4f);
    }
}