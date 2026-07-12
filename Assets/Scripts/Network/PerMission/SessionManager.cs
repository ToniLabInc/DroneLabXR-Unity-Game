using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using System.Text;
using UnityEngine.SceneManagement;

public class SessionManager : MonoBehaviour
{
    // These are the golden keys the rest of your game will use
    public static string SessionId { get; private set; }
    public static string RoomKey { get; private set; }

    [Header("Mission Settings")]
    [Tooltip("The ID of the current level/mission")]
    public int currentMissionId = 1; 

    // --- JSON DATA STRUCTURES ---
    [System.Serializable]
    private class SessionPayload
    {
        public string learner_id;
        public int mission_id;
        public string user_id;
    }

    [System.Serializable]
    private class SessionResponse
    {
        public string id; // The backend returns a UUID
    }

    // Run this the moment the level loads
    private void Start()
    {
        // Double check they actually logged in before loading this scene
        if (string.IsNullOrEmpty(AuthManager.UserId))
        {
            Debug.LogError("CRITICAL: No User ID found. Did you skip the login screen?");
            // TODO: Kick the player back to the Main Menu
            return;
        }

        Debug.Log("Starting Boot Sequence: Creating Session...");
        StartCoroutine(CreateGameSession());
    }

    private IEnumerator CreateGameSession()
    {
        // 1. Pack the data matching the backend schema
        SessionPayload payload = new SessionPayload 
        { 
            learner_id = AuthManager.LearnerEmail, 
            mission_id = currentMissionId, 
            user_id = AuthManager.UserId 
        };
        string jsonData = JsonUtility.ToJson(payload);

        // 2. Prepare the web request
        string endpoint = NetworkConfig.ApiUrl + "/api/sessions";
        using (UnityWebRequest request = new UnityWebRequest(endpoint, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            
            // VERY IMPORTANT: If your API requires the token for this endpoint, add it here:
            // request.SetRequestHeader("Authorization", "Bearer " + AuthManager.AccessToken);

            // 3. Send and wait
            yield return request.SendWebRequest();

            // 4. Handle Failure (The doc explicitly says: "retry with backoff" if this fails)
            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Failed to create session: " + request.error);
                Debug.LogError("Backend: " + request.downloadHandler.text);
                
                // Retry after 3 seconds
                Debug.Log("Retrying in 3 seconds...");
                yield return new WaitForSeconds(3f);
                StartCoroutine(CreateGameSession());
            }
            else
            {
                // 5. Success! Extract the UUID
                string responseText = request.downloadHandler.text;
                SessionResponse responseData = JsonUtility.FromJson<SessionResponse>(responseText);

                // 6. Generate the specific formats required by the docs
                SessionId = responseData.id;
                RoomKey = "session_" + SessionId; // <-- This is exactly what the doc asked for!

                Debug.Log($"Session Created Successfully! Room Key: {RoomKey}");

                // 7. FIRE UP THE REST OF THE GAME SYSTEMS
                // Now that we have the key, we can safely start the heavy lifters.
                StartSubsystems();
            }
        }
    }
    
    [System.Serializable]
    private class GradePayload
    {
        public bool completed;
        public float score;
    }

    // Call this when the mission is entirely finished!
    public void EndSessionAndSubmitGrade(float finalScore)
    {
        if (string.IsNullOrEmpty(SessionId))
        {
            Debug.LogError("Cannot submit grade: No active session found.");
            return;
        }

        Debug.Log($"Mission Complete. Submitting final score: {finalScore}");
        StartCoroutine(SubmitGradeRoutine(finalScore));
    }

    private IEnumerator SubmitGradeRoutine(float score)
    {
        // 1. Pack the grade data
        GradePayload payload = new GradePayload { completed = true, score = score };
        string jsonData = JsonUtility.ToJson(payload);

        // 2. Prepare the PATCH request
        // URL Format: http://HOST:8000/api/sessions/<session_id>
        string endpoint = $"{NetworkConfig.ApiUrl}/api/sessions/{SessionId}";
        
        using (UnityWebRequest request = new UnityWebRequest(endpoint, "PATCH"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            // 3. Send the grade
            yield return request.SendWebRequest();

            // 4. Handle the response
            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Failed to submit grade: " + request.error);
                Debug.LogError("Backend: " + request.downloadHandler.text);
                
                // CRITICAL REQUIREMENT FROM DOCS: 
                // "If session end patch fails: keep pending completion record and retry until success."
                Debug.Log("Retrying grade submission in 5 seconds...");
                yield return new WaitForSeconds(5f);
                StartCoroutine(SubmitGradeRoutine(score));
            }
            else
            {
                Debug.Log("Grade submitted successfully! Session is now officially closed.");
                
                // 5. Turn off the active streams
                FindFirstObjectByType<VideoStreamManager>()?.StopStreaming();
                FindFirstObjectByType<TelemetryManager>()?.StopTelemetry();
                
                Coroutine xapiSend = xAPIManager.SendStatement("http://adlnet.gov/expapi/verbs/completed", "completed", $"http://{NetworkConfig.HOST}/activities/drone-serious-game/mission-{currentMissionId}", "Drone Mission " + currentMissionId);
                if (xapiSend != null) yield return xapiSend;

                SceneManager.LoadScene("Menu");
            }
        }
    }

    private void StartSubsystems()
    {
        Debug.Log("Session secured. Booting up Stream, Chat, and Telemetry...");
        
        // 1. Start the Video Stream
        VideoStreamManager videoManager = FindFirstObjectByType<VideoStreamManager>();
        if (videoManager != null)
        {
            videoManager.StartStreaming();
        }
        else
        {
            Debug.LogWarning("No VideoStreamManager found in the scene!");
        }
        
        ChatManager chatManager = FindFirstObjectByType<ChatManager>();
        if (chatManager != null)
        {
            chatManager.StartChat();
        }
        else
        {
            Debug.LogWarning("No ChatManager found in the scene!");
        }

        // Send the Initialized xAPI statement
        xAPIManager.SendStatement("http://adlnet.gov/expapi/verbs/initialized", "initialized", $"http://{NetworkConfig.HOST}/activities/drone-serious-game/mission-{currentMissionId}", "Drone Mission " + currentMissionId);
        
        // Start Telemetry
        TelemetryManager telemetry = FindFirstObjectByType<TelemetryManager>();
        if (telemetry != null)
        {
            telemetry.StartTelemetry();
        }
        else
        {
            Debug.LogWarning("No TelemetryManager found in the scene! Telemetry will not be streamed.");
        }
    }
}
