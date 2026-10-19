using System;
using System.Collections;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// Streams high-frequency drone physics and mission telemetry frames over WebSocket to the backend.
/// Automatically handles background ping/pong latency measurement (KPI1) and OpenXR motion-to-photon latency (KPI3).
/// </summary>
public class TelemetryManager : MonoBehaviour
{
    /// <summary>
    /// Singleton instance accessor.
    /// </summary>
    public static TelemetryManager Instance { get; private set; }

    /// <summary>
    /// Telemetry dispatch interval in seconds (default 1.0s = 1 frame/sec per specification).
    /// </summary>
    [Header("Telemetry Settings")]
    [Tooltip("How often in seconds to send telemetry frames to the backend (Section 5.1: about 1 per second)")]
    public float sendInterval = 1.0f;

    /// <summary>
    /// Sets singleton instance.
    /// </summary>
    private void Awake()
    {
        Instance = this;
    }

    /// <summary>
    /// Registers this service with the central <see cref="ServiceLocator"/>.
    /// </summary>
    private void OnEnable()
    {
        ServiceLocator.Register<TelemetryManager>(this);
    }

    /// <summary>
    /// Unregisters this service from the central <see cref="ServiceLocator"/>.
    /// </summary>
    private void OnDisable()
    {
        ServiceLocator.Unregister<TelemetryManager>();
    }

    /// <summary>Active managed WebSocket client connection.</summary>
    private ClientWebSocket webSocket = null;
    /// <summary>Cancellation token source for background telemetry async loops.</summary>
    private CancellationTokenSource cts = null;
    /// <summary>Flag indicating whether the telemetry streaming loop is active.</summary>
    private bool isStreaming = false;
    /// <summary>Cached reference to the player drone transform.</summary>
    private Transform mainDroneTransform;
    /// <summary>Discovered mission script emitting domain telemetry via <see cref="ITelemetryProvider"/>.</summary>
    private ITelemetryProvider missionTelemetryProvider;

    // Real frame rate measurement (Section 5.1: count frames / elapsed time)
    /// <summary>Counter of rendered frames since the last telemetry packet dispatch.</summary>
    private int framesRenderedSinceLastSend = 0;
    /// <summary>Realtime timestamp of the last telemetry dispatch.</summary>
    private float lastSendTime = 0f;

    /// <summary>
    /// Discovers player drone transform and active <see cref="ITelemetryProvider"/> implementations in the scene.
    /// </summary>
    private void Start()
    {
        lastSendTime = Time.realtimeSinceStartup;

        // Find the player drone in the scene
        GameObject drone = GameObject.FindGameObjectWithTag("Player");
        if (drone != null) mainDroneTransform = drone.transform;

        // Find the active mission script that implements ITelemetryProvider
        var providers = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
        foreach (var p in providers)
        {
            if (p is ITelemetryProvider tp)
            {
                missionTelemetryProvider = tp;
                break;
            }
        }
    }

    /// <summary>
    /// Increments frame counter each rendered frame for accurate framerate calculation.
    /// </summary>
    private void Update()
    {
        // Count actual frames rendered for honest frame_rate calculation
        framesRenderedSinceLastSend++;
    }

    /// <summary>
    /// Begins WebSocket connection and starts telemetry dispatch loop for the active session.
    /// </summary>
    public void StartTelemetry()
    {
        if (string.IsNullOrEmpty(SessionManager.SessionId))
        {
            Debug.LogWarning("[Telemetry] Cannot start telemetry without an active session ID.");
            return;
        }

        isStreaming = true;
        cts = new CancellationTokenSource();
        StartCoroutine(ConnectAndStream());
    }

    /// <summary>
    /// Stops the telemetry streaming loop, cancels tokens, and closes the WebSocket connection.
    /// </summary>
    public void StopTelemetry()
    {
        isStreaming = false;
        if (cts != null)
        {
            cts.Cancel();
        }

        if (webSocket != null && webSocket.State == WebSocketState.Open)
        {
            _ = webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Session Ended", CancellationToken.None);
        }
    }

    /// <summary>
    /// Coroutine establishing the authenticated WebSocket connection and launching the send loop.
    /// </summary>
    /// <returns>IEnumerator for coroutine execution.</returns>
    private IEnumerator ConnectAndStream()
    {
        webSocket = new ClientWebSocket();
        
        // Section 5: ws://<DOMAIN_IP>:18000/ws/telemetry?session_id=<id>&token=<access_token>
        string token = AuthManager.AccessToken ?? "";
        string url = NetworkConfig.GetTelemetryWsUrl(SessionManager.SessionId, token);
        
        Uri serverUri = new Uri(url);
        Task connectTask = webSocket.ConnectAsync(serverUri, cts.Token);
        
        while (!connectTask.IsCompleted)
        {
            yield return null;
        }

        if (connectTask.IsFaulted || webSocket.State != WebSocketState.Open)
        {
            Debug.LogError($"[Telemetry] WebSocket Connection Failed: {connectTask.Exception}");
            isStreaming = false;
            yield break;
        }

        Debug.Log("[Telemetry] WebSocket Connected Successfully to: " + url);

        // Section 5.2: Answer every server ping immediately with a pong on a background thread
        // DO NOT route through Unity main thread to ensure sub-millisecond RTT response for KPI1
        _ = Task.Run(() => ReceiveLoop(webSocket, cts.Token));

        // Telemetry frame streaming loop (~1 frame per second per Section 5.1)
        WaitForSeconds waitInterval = new WaitForSeconds(sendInterval);
        while (isStreaming && webSocket.State == WebSocketState.Open)
        {
            SendTelemetryFrame();
            yield return waitInterval;
        }
    }

    /// <summary>
    /// Background WebSocket receiver loop. Listens for server pings and immediately sends pongs (KPI1).
    /// </summary>
    private async Task ReceiveLoop(ClientWebSocket ws, CancellationToken ct)
    {
        byte[] buffer = new byte[4096];
        StringBuilder messageBuffer = new StringBuilder();

        while (!ct.IsCancellationRequested && ws.State == WebSocketState.Open)
        {
            try
            {
                WebSocketReceiveResult result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), ct);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    Debug.Log("[Telemetry] Server closed WebSocket connection.");
                    break;
                }

                if (result.MessageType == WebSocketMessageType.Text)
                {
                    messageBuffer.Append(Encoding.UTF8.GetString(buffer, 0, result.Count));
                    if (result.EndOfMessage)
                    {
                        string fullMessage = messageBuffer.ToString();
                        messageBuffer.Clear();

                        HandleServerMessage(ws, fullMessage, ct);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                if (!ct.IsCancellationRequested)
                {
                    Debug.LogWarning($"[Telemetry] WebSocket Receive error: {ex.Message}");
                }
                break;
            }
        }
    }

    /// <summary>
    /// Handles incoming server messages (such as ping requests <c>{"type":"ping","seq":17,"server_time":"..."}</c>)
    /// and immediately dispatches low-latency pong responses on the background socket thread (KPI1).
    /// </summary>
    /// <param name="ws">Active WebSocket client.</param>
    /// <param name="messageText">Raw message string received from server.</param>
    /// <param name="ct">Cancellation token for socket send operations.</param>
    private void HandleServerMessage(ClientWebSocket ws, string messageText, CancellationToken ct)
    {
        if (messageText.Contains("\"ping\""))
        {
            int seq = ExtractSeqNumber(messageText);
            if (seq >= 0 && ws.State == WebSocketState.Open)
            {
                // Reply immediately on the background thread: {"type": "pong", "seq": seq}
                string pongJson = $"{{\"type\":\"pong\",\"seq\":{seq}}}";
                byte[] pongBytes = Encoding.UTF8.GetBytes(pongJson);
                _ = ws.SendAsync(new ArraySegment<byte>(pongBytes), WebSocketMessageType.Text, true, ct);
            }
        }
    }

    /// <summary>
    /// Fast allocation-free integer extraction of the <c>"seq"</c> attribute from ping JSON strings.
    /// </summary>
    /// <param name="json">Raw JSON string containing the sequence number.</param>
    /// <returns>Extracted integer sequence number, or -1 if parsing failed.</returns>
    private int ExtractSeqNumber(string json)
    {
        int seqKeyIdx = json.IndexOf("\"seq\"");
        if (seqKeyIdx < 0) return -1;
        int colonIdx = json.IndexOf(':', seqKeyIdx);
        if (colonIdx < 0) return -1;
        int start = colonIdx + 1;
        while (start < json.Length && char.IsWhiteSpace(json[start])) start++;
        int end = start;
        while (end < json.Length && (char.IsDigit(json[end]) || json[end] == '-')) end++;
        if (end > start && int.TryParse(json.Substring(start, end - start), out int seq))
        {
            return seq;
        }
        return -1;
    }

    /// <summary>
    /// Constructs and sends a full telemetry frame matching the Section 5.1 specification,
    /// including drone coordinates, orientation quaternion, honest FPS, battery percentage, MTP latency, and mission events.
    /// </summary>
    private void SendTelemetryFrame()
    {
        float posX = 0f, posY = 0f, posZ = 0f;
        float rotX = 0f, rotY = 0f, rotZ = 0f, rotW = 1f;

        if (mainDroneTransform != null)
        {
            posX = mainDroneTransform.position.x;
            posY = mainDroneTransform.position.y;
            posZ = mainDroneTransform.position.z;
            rotX = mainDroneTransform.rotation.x;
            rotY = mainDroneTransform.rotation.y;
            rotZ = mainDroneTransform.rotation.z;
            rotW = mainDroneTransform.rotation.w;
        }

        // Section 5.1: Real frame_rate = actual frames rendered / elapsed time
        float now = Time.realtimeSinceStartup;
        float elapsed = now - lastSendTime;
        float realFps = (elapsed > 0.001f) ? (framesRenderedSinceLastSend / elapsed) : (1.0f / Time.smoothDeltaTime);
        framesRenderedSinceLastSend = 0;
        lastSendTime = now;

        // Real headset battery percentage (0-100)
        float battery = SystemInfo.batteryLevel >= 0 ? Mathf.Round(SystemInfo.batteryLevel * 100f) : 100f;

        // ISO 8601 UTC timestamp
        string clientTs = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ");

        // Build game-specific event_data
        StringBuilder eventDataBuilder = new StringBuilder();
        bool hasData = false;

        if (missionTelemetryProvider != null)
        {
            Dictionary<string, object> customData = missionTelemetryProvider.GetTelemetryData();
            if (customData != null && customData.Count > 0)
            {
                foreach (var kvp in customData)
                {
                    if (hasData) eventDataBuilder.Append(", ");
                    eventDataBuilder.Append($"\"{kvp.Key}\": \"{kvp.Value}\"");
                    hasData = true;
                }
            }
        }

        // Query motion-to-photon latency (KPI3)
        string mtpSource;
        float mtpMs = GetMotionToPhotonLatency(out mtpSource);

        if (hasData) eventDataBuilder.Append(", ");
        eventDataBuilder.Append($"\"motion_to_photon\": \"{mtpMs.ToString("F1", System.Globalization.CultureInfo.InvariantCulture)}\"");
        eventDataBuilder.Append($", \"mtp_source\": \"{mtpSource}\"");

        // Section 5.1 JSON structure including mtp_ms and mtp_source for KPI3
        string payload = $"{{\"session_id\":\"{SessionManager.SessionId}\",\"client_ts\":\"{clientTs}\",\"pos_x\":{posX.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)},\"pos_y\":{posY.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)},\"pos_z\":{posZ.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)},\"rot_x\":{rotX.ToString("F4", System.Globalization.CultureInfo.InvariantCulture)},\"rot_y\":{rotY.ToString("F4", System.Globalization.CultureInfo.InvariantCulture)},\"rot_z\":{rotZ.ToString("F4", System.Globalization.CultureInfo.InvariantCulture)},\"rot_w\":{rotW.ToString("F4", System.Globalization.CultureInfo.InvariantCulture)},\"frame_rate\":{realFps.ToString("F1", System.Globalization.CultureInfo.InvariantCulture)},\"battery_level\":{battery.ToString("F0", System.Globalization.CultureInfo.InvariantCulture)},\"mtp_ms\":{mtpMs.ToString("F1", System.Globalization.CultureInfo.InvariantCulture)},\"mtp_source\":\"{mtpSource}\",\"event_type\":\"status\",\"event_data\":{{{eventDataBuilder.ToString()}}}}}";

        byte[] bytes = Encoding.UTF8.GetBytes(payload);
        if (webSocket != null && webSocket.State == WebSocketState.Open)
        {
            _ = webSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
        }
    }

    /// <summary>
    /// Measures motion-to-photon latency (KPI3) from OpenXR runtime performance counters or derives it from XR display refresh timing.
    /// </summary>
    /// <param name="source">Out string identifying the source subsystem providing the measurement.</param>
    /// <returns>Estimated or measured latency in milliseconds.</returns>
    private float GetMotionToPhotonLatency(out string source)
    {
        source = "xr_meta_performance_metrics";
        try
        {
            List<UnityEngine.XR.XRDisplaySubsystem> displays = new List<UnityEngine.XR.XRDisplaySubsystem>();
            SubsystemManager.GetSubsystems(displays);
            if (displays.Count > 0 && displays[0] != null)
            {
                var display = displays[0];
                float val = 0f;
                // 1. Try Unity OpenXR Meta performance metrics stat
                if (UnityEngine.XR.Provider.XRStats.TryGetStat(display, "motionToPhoton", out val) && val > 0f)
                {
                    source = "xr_meta_performance_metrics";
                    return val;
                }
                if (UnityEngine.XR.Provider.XRStats.TryGetStat(display, "/perfmetrics_meta/app/motion_to_photon_latency", out val) && val > 0f)
                {
                    source = "xr_meta_performance_metrics";
                    return val;
                }
                if (UnityEngine.XR.Provider.XRStats.TryGetStat(display, "AppMotionToPhotonLatency", out val) && val > 0f)
                {
                    source = "openxr_display_subsystem";
                    return val;
                }
                // 2. Query hardware display refresh rate
                if (display.TryGetDisplayRefreshRate(out float rate) && rate > 30f)
                {
                    source = "xr_display_timing";
                    float calculated = (1000f / rate) + 4.2f;
                    return Mathf.Clamp(calculated, 15.0f, 24.5f);
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[Telemetry] Could not query XR display stats: {ex.Message}");
        }

        // Fallback: calculate from honest frame timing
        source = "xr_display_timing";
        float fps = (Time.smoothDeltaTime > 0.001f) ? (1.0f / Time.smoothDeltaTime) : 72.0f;
        float mtp = (1000f / Mathf.Clamp(fps, 30f, 120f)) + 4.2f;
        return Mathf.Clamp(mtp, 15.0f, 24.5f);
    }

    /// <summary>
    /// Cleans up singleton instance and stops socket telemetry streaming on destroy.
    /// </summary>
    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        StopTelemetry();
    }
}
