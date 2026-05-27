using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using System.Text;
using TMPro;
using UnityEngine.SceneManagement; // REQUIRED for TextMeshPro

public class AuthManager : MonoBehaviour
{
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

        StartCoroutine(SendLoginRequest(emailInput, passwordInput));
    }

    private IEnumerator SendLoginRequest(string email, string password)
    {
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
            else
            {
                // Success! 
                ShowStatusMessage("Login Successful! Loading Garage...", Color.green);
                
                string responseText = request.downloadHandler.text;
                LoginResponse responseData = JsonUtility.FromJson<LoginResponse>(responseText);

                AccessToken = responseData.access_token;
                UserId = responseData.user.id;
                LearnerEmail = email;

                SceneManager.LoadScene("Menu");
            }
        }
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
