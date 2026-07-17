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

    [Header("UI Feedback")]
    [Tooltip("Drag your Text_LoginStatus here")]
    public TextMeshProUGUI statusText; 

    // --- JSON DATA STRUCTURES ---
    [System.Serializable]
    private class LoginPayload
    {
        public string email;
        public string password;
    }

    [System.Serializable]
    private class UserData
    {
        public string id;
        public string display_name;
    }

    [System.Serializable]
    private class LoginResponse
    {
        public string access_token;
        public UserData user;
    }

    // --- THE LOGIN FUNCTION ---
    public void LoginUser(string emailInput, string passwordInput)
    {
        // Don't let them try to log in with empty boxes!
        if (string.IsNullOrEmpty(emailInput) || string.IsNullOrEmpty(passwordInput))
        {
            ShowStatusMessage("Please enter email and password.", Color.red);
            return;
        }

        // Prevent double-click race condition
        if (isLoggingIn)
        {
            Debug.LogWarning("[AuthManager] Login already in progress, ignoring duplicate request.");
            return;
        }

        StartCoroutine(SendLoginRequest(emailInput, passwordInput));
    }

    private IEnumerator SendLoginRequest(string email, string password)
    {
        isLoggingIn = true;

        // Tell the VR player we are working on it
        ShowStatusMessage("Connecting to server...", Color.yellow);

        LoginPayload payload = new LoginPayload { email = email, password = password };
        string jsonData = JsonUtility.ToJson(payload);

        string endpoint = NetworkConfig.ApiUrl + "/auth/login";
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
                ShowStatusMessage("Network Error: Could not reach server.", Color.red);
            }
            // Check for login errors (wrong password)
            else if (request.result == UnityWebRequest.Result.ProtocolError)
            {
                ShowStatusMessage("Login Failed: Incorrect email or password.", Color.red);
            }
            // Handle data processing errors (malformed response, etc.)
            else if (request.result == UnityWebRequest.Result.DataProcessingError)
            {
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
                    ShowStatusMessage("Error: Could not parse server response.", Color.red);
                    Debug.LogError("[AuthManager] JSON parse returned null.");
                    isLoggingIn = false;
                    yield break;
                }

                if (string.IsNullOrEmpty(responseData.access_token))
                {
                    ShowStatusMessage("Error: Server did not return an access token.", Color.red);
                    Debug.LogError("[AuthManager] access_token is null or empty.");
                    isLoggingIn = false;
                    yield break;
                }

                if (responseData.user == null || string.IsNullOrEmpty(responseData.user.id))
                {
                    ShowStatusMessage("Error: Server did not return user data.", Color.red);
                    Debug.LogError("[AuthManager] user or user.id is null.");
                    isLoggingIn = false;
                    yield break;
                }

                ShowStatusMessage("Login Successful! Loading Garage...", Color.green);

                AccessToken = responseData.access_token;
                UserId = responseData.user.id;
                LearnerEmail = email;

                SceneManager.LoadScene("Menu");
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
        // Hardcode your actual testing credentials here!
        StartCoroutine(SendLoginRequest("student.dlxr@test.com", "StudentPass!123"));
    }
}
