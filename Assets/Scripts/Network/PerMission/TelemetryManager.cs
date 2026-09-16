using System;
using System.Collections;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.XR;

public class TelemetryManager : MonoBehaviour
{
    [Header("Stress Testing")]
    [Tooltip("How often in seconds to send telemetry to the backend")]
    public float sendInterval = 1.5f;
    
    [Tooltip("Injects a massive fake LiDAR payload into the JSON to stress test the network slicing")]
    public bool simulateHeavySensors = false;

    private ClientWebSocket webSocket = null;
    private bool isStreaming = false;
    private Transform mainDroneTransform;
    private ITelemetryProvider missionTelemetryProvider;

    private Ping networkPing;
    private float currentRtt = 20f;
    private float currentJitter = 2f;
    private float lastRtt = 20f;

    private void Start()
    {
        // Try to find the drone and mission provider in the scene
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

    public void StartTelemetry()
    {
        if (string.IsNullOrEmpty(SessionManager.SessionId))
        {
            Debug.LogWarning("[Telemetry] Cannot start telemetry without an active session ID.");
            return;
        }

        isStreaming = true;
        StartCoroutine(ConnectAndStream());
    }

    public void StopTelemetry()
    {
        isStreaming = false;
        if (webSocket != null && webSocket.State == WebSocketState.Open)
        {
            _ = webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Session Ended", CancellationToken.None);
        }
    }

    private IEnumerator ConnectAndStream()
    {
        webSocket = new ClientWebSocket();
        string url = $"{NetworkConfig.TelemetryWsUrl}?session_id={SessionManager.SessionId}";
        
        Uri serverUri = new Uri(url);
        
        Task connectTask = webSocket.ConnectAsync(serverUri, CancellationToken.None);
        
        while (!connectTask.IsCompleted)
        {
            yield return null;
        }

        if (connectTask.IsFaulted)
        {
            Debug.LogError($"[Telemetry] WebSocket Connection Failed: {connectTask.Exception}");
            isStreaming = false;
            yield break;
        }

        Debug.Log("[Telemetry] WebSocket Connected Successfully.");
        networkPing = new Ping(NetworkConfig.HOST);

        // Streaming loop
        WaitForSeconds waitInterval = new WaitForSeconds(sendInterval);
        while (isStreaming && webSocket.State == WebSocketState.Open)
        {
            SendTelemetryFrame();
            yield return waitInterval;
        }
    }

    private void SendTelemetryFrame()
    {
        // Gather core stats
        float posX = 0, posY = 0, posZ = 0;
        float rotX = 0, rotY = 0, rotZ = 0, rotW = 1;
        float battery = 100f - (Time.timeSinceLevelLoad * 0.1f); // Mock battery drain
        if (battery < 0) battery = 0;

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

        float frameRate = 1.0f / Time.smoothDeltaTime;

        // Gather REAL Network Slice KPIs
        if (networkPing != null && networkPing.isDone)
        {
            if (networkPing.time >= 0)
            {
                currentRtt = networkPing.time;
                currentJitter = Mathf.Abs(currentRtt - lastRtt);
                lastRtt = currentRtt;
            }
            // Fire off the next ping request
            networkPing = new Ping(NetworkConfig.HOST);
        }

        // True MTP (Motion to Photon) is complex without native hardware hooks, 
        // but render latency is strictly tied to frame delta + hardware display scanout (usually ~11ms on XR displays)
        float mtp = (Time.unscaledDeltaTime * 1000f) + 11.0f; 

        // Get Physical Hardware Batteries
        float headsetBattery = SystemInfo.batteryLevel >= 0 ? SystemInfo.batteryLevel * 100f : -1f;
        float leftControllerBattery = -1f;
        float rightControllerBattery = -1f;

        var leftHandDevices = new System.Collections.Generic.List<InputDevice>();
        InputDevices.GetDevicesAtXRNode(XRNode.LeftHand, leftHandDevices);
        if (leftHandDevices.Count > 0 && leftHandDevices[0].TryGetFeatureValue(CommonUsages.batteryLevel, out float leftBat))
        {
            leftControllerBattery = leftBat * 100f;
        }

        var rightHandDevices = new System.Collections.Generic.List<InputDevice>();
        InputDevices.GetDevicesAtXRNode(XRNode.RightHand, rightHandDevices);
        if (rightHandDevices.Count > 0 && rightHandDevices[0].TryGetFeatureValue(CommonUsages.batteryLevel, out float rightBat))
        {
            rightControllerBattery = rightBat * 100f;
        }

        // Build event_data JSON manually to handle dictionary merging without external JSON libs
        StringBuilder eventDataBuilder = new StringBuilder();
        eventDataBuilder.Append($"\"rtt\": {currentRtt.ToString(System.Globalization.CultureInfo.InvariantCulture)}, ");
        eventDataBuilder.Append($"\"jitter\": {currentJitter.ToString(System.Globalization.CultureInfo.InvariantCulture)}, ");
        eventDataBuilder.Append($"\"mtp\": {mtp.ToString(System.Globalization.CultureInfo.InvariantCulture)}, ");
        eventDataBuilder.Append($"\"headset_battery\": {headsetBattery.ToString(System.Globalization.CultureInfo.InvariantCulture)}, ");
        eventDataBuilder.Append($"\"left_controller_battery\": {leftControllerBattery.ToString(System.Globalization.CultureInfo.InvariantCulture)}, ");
        eventDataBuilder.Append($"\"right_controller_battery\": {rightControllerBattery.ToString(System.Globalization.CultureInfo.InvariantCulture)}");

        // Merge mission specific data if available
        if (missionTelemetryProvider != null)
        {
            Dictionary<string, object> customData = missionTelemetryProvider.GetTelemetryData();
            if (customData != null && customData.Count > 0)
            {
                foreach (var kvp in customData)
                {
                    eventDataBuilder.Append($", \"{kvp.Key}\": \"{kvp.Value}\"");
                }
            }
        }

        if (simulateHeavySensors)
        {
            // Inject an artificial 10,000 character string (approx 10KB payload) to simulate heavy point-cloud data
            string heavyData = new string('A', 10000);
            eventDataBuilder.Append($", \"lidar_point_cloud\": \"{heavyData}\"");
        }

        // Build the final payload matching the doc spec
        string payload = $@"{{
            ""session_id"": ""{SessionManager.SessionId}"",
            ""pos_x"": {posX.ToString(System.Globalization.CultureInfo.InvariantCulture)},
            ""pos_y"": {posY.ToString(System.Globalization.CultureInfo.InvariantCulture)},
            ""pos_z"": {posZ.ToString(System.Globalization.CultureInfo.InvariantCulture)},
            ""rot_x"": {rotX.ToString(System.Globalization.CultureInfo.InvariantCulture)},
            ""rot_y"": {rotY.ToString(System.Globalization.CultureInfo.InvariantCulture)},
            ""rot_z"": {rotZ.ToString(System.Globalization.CultureInfo.InvariantCulture)},
            ""rot_w"": {rotW.ToString(System.Globalization.CultureInfo.InvariantCulture)},
            ""frame_rate"": {frameRate.ToString(System.Globalization.CultureInfo.InvariantCulture)},
            ""battery_level"": {battery.ToString(System.Globalization.CultureInfo.InvariantCulture)},
            ""event_type"": ""status"",
            ""event_data"": {{ {eventDataBuilder.ToString()} }}
        }}";

        byte[] bytes = Encoding.UTF8.GetBytes(payload);
        _ = webSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
    }

    private void OnDestroy()
    {
        StopTelemetry();
    }
}
