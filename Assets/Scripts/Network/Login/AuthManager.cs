using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using System.Text;
using TMPro;

/// <summary>
/// Handles user authentication, token retrieval, and offline guest mode fallback.
/// Implements <see cref="IAuthService"/> for decoupled service location.
/// </summary>
public class AuthManager : MonoBehaviour, IAuthService
{
    /// <summary>
    /// Guard flag preventing overlapping concurrent login requests.
    /// </summary>
    private bool isLoggingIn = false;

    /// <summary>
    /// Singleton instance accessor.
    /// </summary>
    public static AuthManager Instance { get; private set; }

    /// <summary>
    /// Current OAuth2/JWT access token returned by the server or assigned in guest mode.
    /// </summary>
    public static string AccessToken { get; private set; }

    /// <summary>
    /// Unique user identifier string.
    /// </summary>
    public static string UserId { get; private set; }

    /// <summary>
    /// Registered email address of the authenticated learner.
    /// </summary>
    public static string LearnerEmail { get; private set; }

    /// <summary>
    /// Full display name of the authenticated user.
    /// </summary>
    public static string DisplayName { get; private set; }

    /// <summary>
    /// System login username of the authenticated pilot.
    /// </summary>
    public static string Username { get; private set; }

    /// <summary>
    /// Flag indicating whether the application is running in unauthenticated offline guest mode.
    /// </summary>
    public static bool IsGuestMode { get; private set; } = false;

    // IAuthService Implementation
    /// <summary>
    /// Active user ID string from <see cref="IAuthService"/>.
    /// </summary>
    public string CurrentUserId => UserId;

    /// <summary>
    /// Active JWT bearer token string from <see cref="IAuthService"/>.
    /// </summary>
    public string CurrentAccessToken => AccessToken;

    /// <summary>
    /// Indicates whether the active session is running in guest mode from <see cref="IAuthService"/>.
    /// </summary>
    public bool IsOfflineGuest => IsGuestMode;

    /// <summary>
    /// Explicit interface implementation to initialize offline guest mode.
    /// </summary>
    void IAuthService.SetOfflineGuestMode() => SetOfflineGuestMode();

    /// <summary>
    /// Initializes singleton instance.
    /// </summary>
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Cleans up singleton instance on destroy.
    /// </summary>
    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>
    /// Registers this service with the central <see cref="ServiceLocator"/>.
    /// </summary>
    private void OnEnable()
    {
        ServiceLocator.Register<IAuthService>(this);
        ServiceLocator.Register<AuthManager>(this);
    }

    /// <summary>
    /// Unregisters this service from <see cref="ServiceLocator"/> upon deactivation.
    /// </summary>
    private void OnDisable()
    {
        ServiceLocator.Unregister<IAuthService>();
        ServiceLocator.Unregister<AuthManager>();
    }

    /// <summary>
    /// UI text component displaying authentication feedback and status errors to the player.
    /// </summary>
    [Header("UI Feedback")]
    [Tooltip("Drag your Text_LoginStatus here")]
    public TextMeshProUGUI statusText; 

    /// <summary>
    /// Default username used when quick login or development bypass is triggered.
    /// </summary>
    [Header("Quick / Dev Login Credentials")]
    [Tooltip("Default username or email used when clicking Login without typing")]
    public string defaultUsername = "student1";

    /// <summary>
    /// Default password used when quick login or development bypass is triggered.
    /// </summary>
    [Tooltip("Default password used when clicking Login without typing")]
    public string defaultPassword = "Xr7-903bf3878e32d26c"; 

    // --- JSON DATA STRUCTURES ---
    /// <summary>
    /// Serialized JSON payload transmitted to the login endpoint.
    /// </summary>
    [System.Serializable]
    private class LoginPayload
    {
        /// <summary>User login name.</summary>
        public string username; // Moodle username or email
        /// <summary>User email address.</summary>
        public string email;
        /// <summary>Plaintext password string.</summary>
        public string password;
    }

    /// <summary>
    /// Serialized JSON representation of user identity returned in the login response.
    /// </summary>
    [System.Serializable]
    private class UserData
    {
        /// <summary>Unique user GUID or database ID.</summary>
        public string id;
        /// <summary>User registered email.</summary>
        public string email;
        /// <summary>User human-readable display name.</summary>
        public string display_name;
        /// <summary>User system handle.</summary>
        public string username;
        /// <summary>User system role.</summary>
        public string role;
    }

    /// <summary>
    /// Serialized JSON envelope for server authentication responses.
    /// </summary>
    [System.Serializable]
    private class LoginResponse
    {
        /// <summary>JWT bearer access token.</summary>
        public string access_token;
        /// <summary>Legacy token alias.</summary>
        public string token;
        /// <summary>User identity payload.</summary>
        public UserData user;
    }

    // --- THE LOGIN FUNCTION ---
    /// <summary>
    /// Initiates an asynchronous login request with provided user credentials.
    /// Falls back to defaults if inputs are empty or placeholder strings.
    /// </summary>
    /// <param name="emailInput">Username or email provided by the player.</param>
    /// <param name="passwordInput">Password provided by the player.</param>
    public void LoginUser(string emailInput, string passwordInput)
    {
        // Guard against empty or placeholder text
        if (string.IsNullOrWhiteSpace(emailInput) || emailInput.Trim().StartsWith("Enter ", System.StringComparison.OrdinalIgnoreCase))
        {
            emailInput = defaultUsername;
        }

        if (string.IsNullOrWhiteSpace(passwordInput) || passwordInput.Trim().StartsWith("Enter ", System.StringComparison.OrdinalIgnoreCase))
        {
            passwordInput = defaultPassword;
        }

        // Prevent double-click race condition
        if (isLoggingIn)
        {
            Debug.LogWarning("[AuthManager] Login already in progress, ignoring duplicate request.");
            return;
        }

        StartCoroutine(SendLoginRequest(emailInput, passwordInput));
    }

    /// <summary>
    /// Coroutine dispatching HTTP POST login credentials to the FastAPI backend and handling the JSON response.
    /// </summary>
    /// <param name="usernameOrEmail">User credentials username or email.</param>
    /// <param name="password">User credentials password.</param>
    /// <returns>IEnumerator for coroutine sequencing.</returns>
    private IEnumerator SendLoginRequest(string usernameOrEmail, string password)
    {
        isLoggingIn = true;

        // Tell the VR player we are working on it
        ShowStatusMessage("Connecting to server...", Color.yellow);

        LoginPayload payload = new LoginPayload 
        { 
            username = usernameOrEmail,
            email = usernameOrEmail, 
            password = password 
        };
        string jsonData = JsonUtility.ToJson(payload);

        string endpoint = NetworkConfig.LoginUrl;
        using (UnityWebRequest request = new UnityWebRequest(endpoint, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = 10;

            yield return request.SendWebRequest();

            // Check for network errors (like the server being offline)
            if (request.result == UnityWebRequest.Result.ConnectionError)
            {
                VRHapticFeedback.Warning();
                ShowStatusMessage("Network Error: Could not reach server.\nPress Left Controller 'X' (or 'G') for Guest Mode.", Color.red);
            }
            // Check for login errors (wrong password)
            else if (request.result == UnityWebRequest.Result.ProtocolError)
            {
                VRHapticFeedback.Warning();
                ShowStatusMessage("Login Failed: Incorrect username/email or password.", Color.red);
            }
            // Handle data processing errors (malformed response, etc.)
            else if (request.result == UnityWebRequest.Result.DataProcessingError)
            {
                VRHapticFeedback.Warning();
                ShowStatusMessage("Error: Invalid response from server.", Color.red);
                Debug.LogError("[AuthManager] DataProcessingError: " + request.error);
            }
            else
            {
                // Success! 
                string responseText = request.downloadHandler.text;
                LoginResponse responseData = JsonUtility.FromJson<LoginResponse>(responseText);

                if (responseData == null)
                {
                    VRHapticFeedback.Warning();
                    ShowStatusMessage("Error: Could not parse server response.", Color.red);
                    Debug.LogError("[AuthManager] JSON parse returned null.");
                    isLoggingIn = false;
                    yield break;
                }

                if (string.IsNullOrEmpty(responseData.access_token))
                {
                    VRHapticFeedback.Warning();
                    ShowStatusMessage("Error: Server did not return an access token.", Color.red);
                    Debug.LogError("[AuthManager] access_token is null or empty.");
                    isLoggingIn = false;
                    yield break;
                }

                if (responseData.user == null || string.IsNullOrEmpty(responseData.user.id))
                {
                    VRHapticFeedback.Warning();
                    ShowStatusMessage("Error: Server did not return user data.", Color.red);
                    Debug.LogError("[AuthManager] user or user.id is null.");
                    isLoggingIn = false;
                    yield break;
                }

                VRHapticFeedback.Success();
                ShowStatusMessage("Login Successful! Loading Garage...", Color.green);

                AccessToken = responseData.access_token;
                UserId = responseData.user.id;
                LearnerEmail = !string.IsNullOrEmpty(responseData.user.email) ? responseData.user.email : usernameOrEmail;
                DisplayName = !string.IsNullOrEmpty(responseData.user.display_name) ? responseData.user.display_name : usernameOrEmail;
                Username = !string.IsNullOrEmpty(responseData.user.username) ? responseData.user.username : usernameOrEmail;

                Debug.Log($"[AuthManager] Logged in as: {DisplayName} ({LearnerEmail})");
                VRScreenFader.FadeOutAndLoadScene("Menu", 0.4f);
            }
        }

        isLoggingIn = false;
    }

    /// <summary>
    /// Displays a colored message banner to the user on the login panel UI.
    /// </summary>
    /// <param name="message">Status message to display.</param>
    /// <param name="textColor">Color of the text.</param>
    private void ShowStatusMessage(string message, Color textColor)
    {
        if (statusText != null)
        {
            statusText.text = message;
            statusText.color = textColor;
        }
        else
        {
            Debug.LogWarning("You forgot to assign the Status Text in the Inspector!");
        }
    }
    
    /// <summary>
    /// Development shortcut login using preconfigured default test credentials.
    /// </summary>
    public void DevLogin()
    {
        StartCoroutine(SendLoginRequest(defaultUsername, defaultPassword));
    }

    /// <summary>
    /// Configures session state for offline play when the backend server is unreachable.
    /// </summary>
    public static void SetOfflineGuestMode()
    {
        IsGuestMode = true;
        AccessToken = "guest_offline_token";
        UserId = "guest_pilot_" + System.Guid.NewGuid().ToString().Substring(0, 8);
        LearnerEmail = "guest@dronelab.local";
        DisplayName = "Guest Pilot";
        Username = "guest_pilot";
        Debug.Log($"[AuthManager] Offline Guest Mode initialized: {DisplayName} ({UserId})");
    }

    /// <summary>
    /// Instant 1-click login for visitors/students in the lab without requiring a server connection.
    /// </summary>
    public void LoginAsGuest()
    {
        SetOfflineGuestMode();
        VRHapticFeedback.Success();
        ShowStatusMessage("Guest Mode Activated! Loading Garage...", Color.cyan);
        VRScreenFader.FadeOutAndLoadScene("Menu", 0.4f);
    }
}
