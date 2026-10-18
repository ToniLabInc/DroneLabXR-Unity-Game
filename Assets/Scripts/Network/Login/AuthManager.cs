using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using System.Text;
using TMPro;
using UnityEngine.SceneManagement; // REQUIRED for TextMeshPro

public class AuthManager : MonoBehaviour
{
    private bool isLoggingIn = false;

    public static string AccessToken { get; private set; }
    public static string UserId { get; private set; }
    public static string LearnerEmail { get; private set; }
    public static string DisplayName { get; private set; }
    public static string Username { get; private set; }
    public static bool IsGuestMode { get; private set; } = false;

    [Header("UI Feedback")]
    [Tooltip("Drag your Text_LoginStatus here")]
    public TextMeshProUGUI statusText; 

    [Header("Quick / Dev Login Credentials")]
    [Tooltip("Default username or email used when clicking Login without typing")]
    public string defaultUsername = "student1";
    [Tooltip("Default password used when clicking Login without typing")]
    public string defaultPassword = "Xr7-903bf3878e32d26c"; 

    // --- JSON DATA STRUCTURES ---
    [System.Serializable]
    private class LoginPayload
    {
        public string username; // Moodle username or email
        public string email;
        public string password;
    }

    [System.Serializable]
    private class UserData
    {
        public string id;
        public string email;
        public string display_name;
        public string username;
        public string role;
    }

    [System.Serializable]
    private class LoginResponse
    {
        public string access_token;
        public string token;
        public UserData user;
    }

    // --- THE LOGIN FUNCTION ---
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

    // A handy helper function to change the text and color at the same time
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
