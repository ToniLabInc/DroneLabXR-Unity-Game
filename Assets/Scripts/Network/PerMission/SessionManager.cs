using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using System.Text;
using UnityEngine.SceneManagement;

/// <summary>
/// Controls the mission session lifecycle, requesting session UUIDs from the FastAPI backend,
/// initializing networked subsystems (WHIP stream, Socket.IO chat, telemetry), and reporting grades.
/// Implements <see cref="ISessionService"/> for service locator decoupling.
/// </summary>
public class SessionManager : MonoBehaviour, ISessionService
{
    /// <summary>
    /// Singleton instance accessor.
    /// </summary>
    public static SessionManager Instance { get; private set; }

    // These are the golden keys the rest of your game will use
    /// <summary>
    /// Active backend session GUID returned from the server or generated for offline guest mode.
    /// </summary>
    public static string SessionId { get; private set; }

    /// <summary>
    /// Unified room key formatted as <c>session_{SessionId}</c> used for WebRTC WHIP and Socket.IO chat.
    /// </summary>
    public static string RoomKey { get; private set; }

    // ISessionService Implementation
    /// <summary>Active session GUID string from <see cref="ISessionService"/>.</summary>
    public string CurrentSessionId => SessionId;
    /// <summary>Active unified room key string from <see cref="ISessionService"/>.</summary>
    public string CurrentRoomKey => RoomKey;
    /// <summary>Current active numeric mission ID from <see cref="ISessionService"/>.</summary>
    public int CurrentMissionId => currentMissionId;

    /// <summary>
    /// Numeric identifier for the active mission level (1 through 5).
    /// </summary>
    [Header("Mission Settings")]
    [Tooltip("The ID of the current level/mission")]
    public int currentMissionId = 1; 

    // --- JSON DATA STRUCTURES ---
    /// <summary>
    /// Serialized client metadata transmitted when provisioning a new session.
    /// </summary>
    [System.Serializable]
    private class ClientInfo
    {
        /// <summary>Application semantic version.</summary>
        public string app_version = "1.4.0";
        /// <summary>Target hardware model designation.</summary>
        public string device = "Quest 3S";
    }

    /// <summary>
    /// Serialized JSON payload for the POST /api/sessions session creation request.
    /// </summary>
    [System.Serializable]
    private class SessionPayload
    {
        /// <summary>Numeric level/mission ID.</summary>
        public int mission_id;
        /// <summary>Hardware and application details.</summary>
        public ClientInfo client_info;
        /// <summary>Learner email address.</summary>
        public string learner_id;
        /// <summary>Learner database user GUID.</summary>
        public string user_id;
    }

    /// <summary>
    /// Serialized JSON response returned by the backend session creation endpoint.
    /// </summary>
    [System.Serializable]
    private class SessionResponse
    {
        /// <summary>Assigned session GUID string.</summary>
        public string id; // The backend returns a UUID
    }

    /// <summary>
    /// Prevents duplicate shutdown and grade submission calls.
    /// </summary>
    private bool isSessionClosing = false;

    /// <summary>
    /// Assigns singleton instance and detects the active mission ID from scene name.
    /// </summary>
    private void Awake()
    {
        Instance = this;
        ResolveMissionIdFromScene();
    }

    /// <summary>
    /// Registers this service with the central <see cref="ServiceLocator"/>.
    /// </summary>
    private void OnEnable()
    {
        ServiceLocator.Register<ISessionService>(this);
        ServiceLocator.Register<SessionManager>(this);
    }

    /// <summary>
    /// Unregisters this service from the central <see cref="ServiceLocator"/>.
    /// </summary>
    private void OnDisable()
    {
        ServiceLocator.Unregister<ISessionService>();
        ServiceLocator.Unregister<SessionManager>();
    }

    /// <summary>
    /// Parses the active Unity scene name to automatically infer the numeric mission ID.
    /// </summary>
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

    /// <summary>
    /// Verifies authentication and initiates asynchronous session creation on mission startup.
    /// </summary>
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

    /// <summary>
    /// Coroutine requesting a new session GUID from the backend or generating local offline credentials.
    /// </summary>
    /// <returns>IEnumerator for coroutine sequencing.</returns>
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
    
    /// <summary>
    /// Serialized JSON payload for the PATCH /api/sessions/<c>session_id</c> grade reporting request.
    /// </summary>
    [System.Serializable]
    private class GradePayload
    {
        /// <summary>True if the user finished all mission objectives.</summary>
        public bool completed;
        /// <summary>Session conclusion status ("completed", "failed", or "aborted").</summary>
        public string outcome; // "completed", "failed", "aborted"
        /// <summary>Final calculated percentage grade score (0 to 100).</summary>
        public float score;
    }

    /// <summary>
    /// Closes the active session, reports final score and outcome to the backend, shuts down subsystems,
    /// and invokes completion or transitions to the Menu scene.
    /// </summary>
    /// <param name="finalScore">Calculated score (0 to 100).</param>
    /// <param name="outcome">Mission outcome state ("completed", "failed", or "aborted").</param>
    /// <param name="onComplete">Optional completion callback executed after teardown.</param>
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

    /// <summary>
    /// Coroutine dispatching PATCH grade data to the server, stopping subsystems, and sending completion xAPI statements.
    /// </summary>
    /// <param name="score">Final numeric grade score.</param>
    /// <param name="outcome">Mission outcome status.</param>
    /// <param name="onComplete">Optional completion callback.</param>
    /// <returns>IEnumerator for coroutine execution.</returns>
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
                if (ServiceLocator.TryGet<VideoStreamManager>(out var video)) video.StopStreaming();
                if (ServiceLocator.TryGet<TelemetryManager>(out var tel)) tel.StopTelemetry();
                if (ServiceLocator.TryGet<ChatManager>(out var chat)) chat.StopChat();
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

    /// <summary>
    /// Teardown handler ensuring emergency synchronous abort is sent if the session was left lingering unclosed.
    /// </summary>
    private void OnDestroy()
    {
        if (Instance == this) Instance = null;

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

    /// <summary>
    /// Sends a low-level synchronous HTTP PATCH request marking the abandoned session as aborted to prevent KPI penalties.
    /// </summary>
    /// <param name="sessionId">The lingering session GUID.</param>
    /// <param name="token">JWT bearer authentication token.</param>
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

    /// <summary>
    /// Boots up peripheral networked subsystems: WebRTC WHIP streaming, Socket.IO chat, and WebSocket telemetry.
    /// </summary>
    private void StartSubsystems()
    {
        if (AuthManager.IsGuestMode)
        {
            Debug.Log("[SessionManager] Guest / Offline Mode: Skipping network streams & telemetry.");
            return;
        }

        Debug.Log("Session secured. Booting up Stream, Chat, and Telemetry...");
        
        // 1. Start the Video Stream (WHIP to session_<id>)
        if (ServiceLocator.TryGet<VideoStreamManager>(out var videoManager))
        {
            videoManager.StartStreaming();
        }
        else
        {
            Debug.LogWarning("No VideoStreamManager found in the scene!");
        }
        
        // 2. Start Chat (Socket.IO joining session_<id>)
        if (ServiceLocator.TryGet<ChatManager>(out var chatManager))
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
        if (ServiceLocator.TryGet<TelemetryManager>(out var telemetry))
        {
            telemetry.StartTelemetry();
        }
        else
        {
            Debug.LogWarning("No TelemetryManager found in the scene! Telemetry will not be streamed.");
        }
    }
}
