// TelemetryStreamer.cs — Stream XR headset telemetry over WebSocket

using System;
using System.Text;
using System.Threading;
using System.Net.WebSockets;
using UnityEngine;

public class TelemetryStreamer : MonoBehaviour
{
    public static TelemetryStreamer instance;

    [Header("WebSocket Settings")]
    public string wsUrl = "ws://100.67.12.128:8000/ws/telemetry";
    public float sendInterval = 1.0f;

    [Header("Reconnection Settings")]
    [Tooltip("Seconds to wait before attempting to reconnect after a disconnect.")]
    public float reconnectDelay = 3.0f;
    [Tooltip("Maximum number of consecutive reconnection attempts (0 = unlimited).")]
    public int maxReconnectAttempts = 10;

    [Header("Tracked Transform")]
    [Tooltip("The XR headset or drone transform to track.")]
    public Transform trackedTransform;

    private ClientWebSocket _ws;
    private CancellationTokenSource _cts;
    private bool _connected;
    private bool _streaming; // true while we *want* to be streaming
    private int _reconnectCount;

    void Awake()
    {
        if (instance == null) instance = this;
        else { Destroy(gameObject); return; }
    }

    /// <summary>Opens the WebSocket and begins streaming.</summary>
    public async void StartStreaming()
    {
        if (_streaming) return;
        _streaming = true;
        _reconnectCount = 0;

        await ConnectAndStream();
    }

    /// <summary>Closes the WebSocket gracefully and stops reconnection.</summary>
    public async void StopStreaming()
    {
        _streaming = false;
        CancelInvoke(nameof(QueueFrame));
        CancelInvoke(nameof(AttemptReconnect));

        if (_ws != null && _ws.State == WebSocketState.Open)
        {
            try
            {
                await _ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Telemetry] Close error (safe to ignore): {ex.Message}");
            }
        }

        _cts?.Cancel();
        _cts?.Dispose();
        _ws?.Dispose();
        _ws = null;
        _connected = false;
        Debug.Log("[Telemetry] Streaming stopped.");
    }

    // ───────── Connection ─────────

    private async System.Threading.Tasks.Task ConnectAndStream()
    {
        // Clean up any previous socket
        _cts?.Cancel();
        _cts?.Dispose();
        _ws?.Dispose();
        _connected = false;
        CancelInvoke(nameof(QueueFrame));

        _cts = new CancellationTokenSource();
        _ws = new ClientWebSocket();

        try
        {
            Debug.Log($"[Telemetry] Connecting to {wsUrl}...");
            await _ws.ConnectAsync(new Uri(wsUrl), _cts.Token);
            _connected = true;
            _reconnectCount = 0;
            Debug.Log("[Telemetry] WebSocket connected.");
            InvokeRepeating(nameof(QueueFrame), 0f, sendInterval);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[Telemetry] Connection failed: {ex.Message}");
            _connected = false;
            ScheduleReconnect();
        }
    }

    // ───────── Reconnection ─────────

    private void ScheduleReconnect()
    {
        if (!_streaming) return;

        if (maxReconnectAttempts > 0 && _reconnectCount >= maxReconnectAttempts)
        {
            Debug.LogError($"[Telemetry] Gave up reconnecting after {_reconnectCount} attempts.");
            return;
        }

        _reconnectCount++;
        Debug.Log($"[Telemetry] Reconnecting in {reconnectDelay}s (attempt {_reconnectCount})...");
        Invoke(nameof(AttemptReconnect), reconnectDelay);
    }

    private async void AttemptReconnect()
    {
        if (!_streaming) return;
        await ConnectAndStream();
    }

    // ───────── Sending ─────────

    private async void QueueFrame()
    {
        if (!_connected || _ws == null || _ws.State != WebSocketState.Open)
        {
            // Connection dropped — stop sending frames, trigger reconnect
            CancelInvoke(nameof(QueueFrame));
            _connected = false;
            ScheduleReconnect();
            return;
        }

        if (trackedTransform == null) return;

        string sessionId = SessionManager.instance?.CurrentSessionId;
        if (string.IsNullOrEmpty(sessionId)) return;

        Vector3 pos = trackedTransform.position;
        Quaternion rot = trackedTransform.rotation;

        string json = $@"{{
            ""session_id"": ""{sessionId}"",
            ""pos_x"": {pos.x:F4},
            ""pos_y"": {pos.y:F4},
            ""pos_z"": {pos.z:F4},
            ""rot_x"": {rot.x:F4},
            ""rot_y"": {rot.y:F4},
            ""rot_z"": {rot.z:F4},
            ""rot_w"": {rot.w:F4},
            ""frame_rate"": {1f / Time.deltaTime:F1},
            ""battery_level"": null
        }}";

        try
        {
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            await _ws.SendAsync(new ArraySegment<byte>(bytes),
                                WebSocketMessageType.Text, true, _cts.Token);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[Telemetry] Send failed: {ex.Message}");
            CancelInvoke(nameof(QueueFrame));
            _connected = false;
            ScheduleReconnect();
        }
    }

    void OnDestroy() => StopStreaming();
}