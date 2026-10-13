using UnityEngine;

/// <summary>
/// Network configuration dedicated exclusively to the dlxrapitest server (100.111.91.101).
/// All services (FastAPI, WebSocket Telemetry, Socket.IO Chat, MediaMTX WHIP, and Moodle)
/// run on this single host.
/// </summary>
public static class NetworkConfig
{
    // The single active server IP (dlxrapitest)
    public const string HOST = "172.28.22.189";
    // public const string HOST = "100.111.91.101";
    public const string MEDIAMTX_HOST = "100.111.91.101";

    public static void SetHost(string newHost)
    {
        // Dedicated to dlxrapitest; preserved for API compatibility
    }

    // Default Ports per docs/GAME_DEVELOPER_GUIDE.md Section 1
    public const int API_PORT = 18000;              // REST API & xAPI & Sessions
    public const int TELEMETRY_PORT = 18000;        // WebSocket Telemetry & Ping/Pong RTT
    public const int CHAT_PORT = 15000;             // Socket.IO v4 Comms
    public const int MEDIAMTX_WEBRTC_PORT = 18889;  // WebRTC WHIP / WHEP (Media UDP 18189)
    public const int MOODLE_HTTP_PORT = 18080;      // Moodle Student Portal

    // Derived URLs
    public static string ApiUrl => $"http://{HOST}:{API_PORT}";
    public static string LoginUrl => $"{ApiUrl}/auth/login";
    public static string SessionsUrl => $"{ApiUrl}/api/sessions";
    public static string SusUrl => $"{ApiUrl}/api/sus";
    public static string ChatUrl => $"http://{HOST}:{CHAT_PORT}";
    public static string MoodleUrl => $"http://{HOST}:{MOODLE_HTTP_PORT}";
    public static string TelemetryWsUrl => $"ws://{HOST}:{TELEMETRY_PORT}/ws/telemetry";
    public static string GetTelemetryWsUrl(string sessionId, string token) => 
        $"{TelemetryWsUrl}?session_id={sessionId}&token={token}";
    public static string xApiUrl => $"{ApiUrl}/xapi/statements";

    // WebRTC WHIP Publishing (Media flows over UDP 18189)
    public static string GetWhipPublishUrl(string roomKey) => 
        $"http://{MEDIAMTX_HOST}:{MEDIAMTX_WEBRTC_PORT}/{roomKey}/whip";

    // Constant activity IRIs (Section 8: must not contain server IP)
    public const string XAPI_ACTIVITY_BASE = "http://dronelabxr/activities/drone-serious-game";
}
