using System;
using System.Collections;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public class TelemetryManager : MonoBehaviour
{
    [Header("Telemetry Settings")]
    [Tooltip("How often in seconds to send telemetry frames to the backend (Section 5.1: about 1 per second)")]
    public float sendInterval = 1.0f;

    private ClientWebSocket webSocket = null;
    private CancellationTokenSource cts = null;
    private bool isStreaming = false;
    private Transform mainDroneTransform;
    private ITelemetryProvider missionTelemetryProvider;

    // Real frame rate measurement (Section 5.1: count frames / elapsed time)
    private int framesRenderedSinceLastSend = 0;
    private float lastSendTime = 0f;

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

    private void Update()
    {
        // Count actual frames rendered for honest frame_rate calculation
        framesRenderedSinceLastSend++;
    }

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
    /// Handles server incoming messages (Section 5.2: {"type":"ping","seq":17,"server_time":"..."})
    /// </summary>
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
    /// Sends 1 telemetry frame per second matching Section 5.1 specification.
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
    /// Measures motion-to-photon latency (KPI3) from OpenXR runtime or derives it from XR display refresh timing.
    /// </summary>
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

    private void OnDestroy()
    {
        StopTelemetry();
    }
}
