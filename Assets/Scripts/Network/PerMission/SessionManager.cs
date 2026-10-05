using System;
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
    private class ClientInfo
    {
        public string app_version = "1.4.0";
        public string device = "Quest 3S";
    }

    [System.Serializable]
    private class SessionPayload
    {
        public int mission_id;
        public ClientInfo client_info;
        public string learner_id;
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
            VRScreenFader.FadeOutAndLoadScene("Menu", 0.4f);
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
            mission_id = currentMissionId,
            client_info = new ClientInfo(),
            learner_id = AuthManager.LearnerEmail, 
            user_id = AuthManager.UserId 
        };
        string jsonData = JsonUtility.ToJson(payload);

        // 2. Prepare the web request (POST /api/sessions)
        string endpoint = NetworkConfig.SessionsUrl;
        using (UnityWebRequest request = new UnityWebRequest(endpoint, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            
            // Authorization Bearer token required for all API endpoints
            if (!string.IsNullOrEmpty(AuthManager.AccessToken))
            {
                request.SetRequestHeader("Authorization", "Bearer " + AuthManager.AccessToken);
            }

            request.timeout = 10;

            // 3. Send and wait
            yield return request.SendWebRequest();

            // 4. Handle Failure (retry with backoff)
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
                RoomKey = "session_" + SessionId; // <-- Exact format for WHIP & Chat room

                Debug.Log($"Session Created Successfully! Room Key: {RoomKey}");

                // 7. FIRE UP THE REST OF THE GAME SYSTEMS
                StartSubsystems();
            }
        }
    }
    
    [System.Serializable]
    private class GradePayload
    {
        public bool completed;
        public string outcome; // "completed", "failed", "aborted"
        public float score;
    }

    // Call this when the mission ends (supports outcome: "completed", "failed", "aborted")
    public void EndSessionAndSubmitGrade(float finalScore, string outcome = "completed")
    {
        if (string.IsNullOrEmpty(SessionId))
        {
            Debug.LogError("Cannot submit grade: No active session found.");
            VRScreenFader.FadeOutAndLoadScene("Menu", 0.4f);
            return;
        }

        Debug.Log($"Mission Ending. Outcome: {outcome}, score: {finalScore}");
        StartCoroutine(SubmitGradeRoutine(finalScore, outcome));
    }

    private IEnumerator SubmitGradeRoutine(float score, string outcome)
    {
        // 1. Pack the grade data with outcome matching Section 4 of GAME_DEVELOPER_GUIDE
        bool isCompleted = (outcome == "completed");
        GradePayload payload = new GradePayload 
        { 
            completed = isCompleted, 
            outcome = outcome, 
            score = score 
        };
        string jsonData = JsonUtility.ToJson(payload);

        // 2. Prepare the PATCH request: PATCH /api/sessions/<session_id>
        string endpoint = $"{NetworkConfig.SessionsUrl}/{SessionId}";
        
        using (UnityWebRequest request = new UnityWebRequest(endpoint, "PATCH"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            if (!string.IsNullOrEmpty(AuthManager.AccessToken))
            {
                request.SetRequestHeader("Authorization", "Bearer " + AuthManager.AccessToken);
            }

            request.timeout = 10;

            // 3. Send the grade
            yield return request.SendWebRequest();

            // 4. Handle the response
            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Failed to submit grade: " + request.error);
                Debug.LogError("Backend: " + request.downloadHandler.text);
                
                // If conflict 409, session is already closed
                if (request.responseCode == 409)
                {
                    Debug.LogWarning("[SessionManager] Session already closed (409 Conflict). Proceeding to exit.");
                }
                else
                {
                    Debug.LogWarning("[SessionManager] Grade submission failed. Exiting cleanly to menu.");
                }
            }
            else
            {
                Debug.Log($"Session ended with outcome '{outcome}'. Grade passed back to backend.");
            }

            // 5. Clean teardown of active streams & sockets
            try
            {
                FindFirstObjectByType<VideoStreamManager>()?.StopStreaming();
                FindFirstObjectByType<TelemetryManager>()?.StopTelemetry();
                FindFirstObjectByType<ChatManager>()?.StopChat();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SessionManager] Error stopping subsystems: " + ex.Message);
            }
            
            // xAPI statement for mission conclusion with constant activity IRI
            try
            {
                string verbId = isCompleted ? "http://adlnet.gov/expapi/verbs/completed" : "http://adlnet.gov/expapi/verbs/failed";
                string verbDisplay = isCompleted ? "completed" : "failed";
                string activityIri = $"{NetworkConfig.XAPI_ACTIVITY_BASE}/mission-{currentMissionId}";
                xAPIManager.SendStatement(verbId, verbDisplay, activityIri, "Drone Mission " + currentMissionId);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SessionManager] Error sending completion xAPI: " + ex.Message);
            }

            VRScreenFader.FadeOutAndLoadScene("Menu", 0.4f);
        }
    }

    private void StartSubsystems()
    {
        Debug.Log("Session secured. Booting up Stream, Chat, and Telemetry...");
        
        // 1. Start the Video Stream (WHIP to session_<id>)
        VideoStreamManager videoManager = FindFirstObjectByType<VideoStreamManager>();
        if (videoManager != null)
        {
            videoManager.StartStreaming();
        }
        else
        {
            Debug.LogWarning("No VideoStreamManager found in the scene!");
        }
        
        // 2. Start Chat (Socket.IO joining session_<id>)
        ChatManager chatManager = FindFirstObjectByType<ChatManager>();
        if (chatManager != null)
        {
            chatManager.StartChat();
        }
        else
        {
            Debug.LogWarning("No ChatManager found in the scene!");
        }

        // 3. Send the 'launched' xAPI statement with constant activity IRI
        string activityIri = $"{NetworkConfig.XAPI_ACTIVITY_BASE}/mission-{currentMissionId}";
        xAPIManager.SendStatement("http://adlnet.gov/expapi/verbs/launched", "launched", activityIri, "Drone Mission " + currentMissionId);
        
        // 4. Start Telemetry WebSocket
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
