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

    private bool isSessionClosing = false;

    private void Awake()
    {
        ResolveMissionIdFromScene();
    }

    private void ResolveMissionIdFromScene()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        if (string.IsNullOrEmpty(sceneName)) return;

        if (sceneName.IndexOf("Mission1", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            currentMissionId = 1;
        }
        else if (sceneName.IndexOf("Mission2", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            currentMissionId = 2;
        }
        else if (sceneName.IndexOf("Mission3", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            currentMissionId = 3;
        }
        else if (sceneName.IndexOf("Mission4", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            currentMissionId = 4;
        }
        else if (sceneName.IndexOf("Mission5", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            currentMissionId = 5;
        }
        Debug.Log($"[SessionManager] Detected Active Scene '{sceneName}' -> currentMissionId = {currentMissionId}");
    }

    // Run this the moment the level loads
    private void Start()
    {
        ResolveMissionIdFromScene();

        // Double check they actually logged in before loading this scene
        if (string.IsNullOrEmpty(AuthManager.UserId))
        {
            Debug.LogWarning("[SessionManager] No User ID found. Auto-initializing Offline Guest Mode for local testing.");
            AuthManager.SetOfflineGuestMode();
        }

        Debug.Log($"Starting Boot Sequence: Creating Session for Mission {currentMissionId}...");
        StartCoroutine(CreateGameSession());
    }

    private IEnumerator CreateGameSession()
    {
        // 0. Offline Guest Mode bypass: generate local session without network dependency
        if (AuthManager.IsGuestMode)
        {
            SessionId = "offline_" + System.Guid.NewGuid().ToString().Substring(0, 8);
            RoomKey = "session_" + SessionId;
            Debug.Log($"[SessionManager] Guest / Offline Mode Active. Local SessionId: {SessionId}");
            StartSubsystems();
            yield break;
        }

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

    // Call this when the mission ends (supports outcome: "completed", "failed", "aborted", with optional transition callback)
    public void EndSessionAndSubmitGrade(float finalScore, string outcome = "completed", Action onComplete = null)
    {
        if (isSessionClosing)
        {
            Debug.LogWarning("[SessionManager] Session close already in progress. Ignoring duplicate request.");
            return;
        }

        if (string.IsNullOrEmpty(SessionId))
        {
            Debug.LogError("Cannot submit grade: No active session found.");
            if (onComplete != null) onComplete();
            else VRScreenFader.FadeOutAndLoadScene("Menu", 0.4f);
            return;
        }

        isSessionClosing = true;
        Debug.Log($"Mission Ending. Outcome: {outcome}, score: {finalScore}");
        StartCoroutine(SubmitGradeRoutine(finalScore, outcome, onComplete));
    }

    private IEnumerator SubmitGradeRoutine(float score, string outcome, Action onComplete)
    {
        if (AuthManager.IsGuestMode)
        {
            Debug.Log($"[SessionManager] Offline Guest Mode: Grade recorded locally ({outcome}, score: {score}).");
            if (onComplete != null) onComplete();
            else VRScreenFader.FadeOutAndLoadScene("Menu", 0.4f);
            yield break;
        }

        // 1. Pack the grade data with outcome matching Section 4 of GAME_DEVELOPER_GUIDE
        bool isCompleted = (outcome == "completed");
        GradePayload payload = new GradePayload 
        { 
            completed = isCompleted, 
            outcome = outcome, 
            score = (outcome == "aborted") ? 0f : score 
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
                    Debug.LogWarning("[SessionManager] Grade submission failed. Proceeding with clean teardown.");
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
                string verbDisplay = isCompleted ? "completed" : (outcome == "aborted" ? "abandoned" : "failed");
                string activityIri = $"{NetworkConfig.XAPI_ACTIVITY_BASE}/mission-{currentMissionId}";
                xAPIManager.SendStatement(verbId, verbDisplay, activityIri, "Drone Mission " + currentMissionId);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SessionManager] Error sending completion xAPI: " + ex.Message);
            }

            SessionId = null;

            if (onComplete != null)
            {
                onComplete.Invoke();
            }
            else
            {
                VRScreenFader.FadeOutAndLoadScene("Menu", 0.4f);
            }
        }
    }

    private void OnDestroy()
    {
        // Safety net: if the scene is destroyed or reloaded while a session is active and not cleanly closed,
        // send an immediate abort to the server so the session is never abandoned to time out (KPI4 penalty).
        if (!isSessionClosing && !string.IsNullOrEmpty(SessionId))
        {
            string lingeringId = SessionId;
            SessionId = null;
            isSessionClosing = true;
            Debug.LogWarning($"[SessionManager] OnDestroy reached with active session {lingeringId}! Sending emergency abort...");
            SendAbortSync(lingeringId, AuthManager.AccessToken);
        }
    }

    private static void SendAbortSync(string sessionId, string token)
    {
        try
        {
            string endpoint = $"{NetworkConfig.SessionsUrl}/{sessionId}";
            var req = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(endpoint);
            req.Method = "PATCH";
            req.ContentType = "application/json";
            req.Timeout = 3000;
            if (!string.IsNullOrEmpty(token))
            {
                req.Headers["Authorization"] = "Bearer " + token;
            }
            string json = "{\"completed\":false,\"outcome\":\"aborted\",\"score\":0}";
            byte[] body = Encoding.UTF8.GetBytes(json);
            req.ContentLength = body.Length;
            using (var stream = req.GetRequestStream())
            {
                stream.Write(body, 0, body.Length);
            }
            using (var resp = req.GetResponse()) { }
            Debug.Log($"[SessionManager] Emergency abort successfully confirmed for session {sessionId}.");
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[SessionManager] Emergency abort error: {ex.Message}");
        }
    }

    private void StartSubsystems()
    {
        if (AuthManager.IsGuestMode)
        {
            Debug.Log("[SessionManager] Guest / Offline Mode: Skipping network streams & telemetry.");
            return;
        }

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
