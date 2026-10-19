using UnityEngine;

/// <summary>
/// Central network configuration for DroneLabXR.
/// All backend microservices (FastAPI REST, WebSocket Telemetry, Socket.IO Chat, MediaMTX WebRTC WHIP, and Moodle)
/// route to a single target host IP address.
/// </summary>
public static class NetworkConfig
{
    /// <summary>
    /// The primary host IP address hosting all backend services.
    /// </summary>
    public const string HOST = "100.111.91.101";

    /// <summary>
    /// Host IP address for MediaMTX WebRTC WHIP streaming (aliased to <see cref="HOST"/>).
    /// </summary>
    public const string MEDIAMTX_HOST = HOST;

    /// <summary>
    /// Updates the host IP address (retained for backward API compatibility).
    /// </summary>
    /// <param name="newHost">The new host IP address string.</param>
    public static void SetHost(string newHost)
    {
        // Preserved for API compatibility
    }

    /// <summary>
    /// Port number for REST API endpoints, session lifecycle, and xAPI statement ingestion (default 18000).
    /// </summary>
    public const int API_PORT = 18000;              // REST API & xAPI & Sessions

    /// <summary>
    /// Port number for real-time WebSocket telemetry ingestion and ping/pong latency measurement (default 18000).
    /// </summary>
    public const int TELEMETRY_PORT = 18000;        // WebSocket Telemetry & Ping/Pong RTT

    /// <summary>
    /// Port number for Socket.IO v4 collaborative mission text chat (default 15000).
    /// </summary>
    public const int CHAT_PORT = 15000;             // Socket.IO v4 Comms

    /// <summary>
    /// HTTP signaling port for MediaMTX WebRTC WHIP publication (default 18889).
    /// </summary>
    public const int MEDIAMTX_WEBRTC_PORT = 18889;  // WebRTC WHIP / WHEP (Media UDP 18189)

    /// <summary>
    /// Port number for the student Moodle LMS portal (default 18080).
    /// </summary>
    public const int MOODLE_HTTP_PORT = 18080;      // Moodle Student Portal

    /// <summary>
    /// Base REST API root URL.
    /// </summary>
    public static string ApiUrl => $"http://{HOST}:{API_PORT}";

    /// <summary>
    /// HTTP POST endpoint for user authentication and OAuth2/JWT token retrieval.
    /// </summary>
    public static string LoginUrl => $"{ApiUrl}/auth/login";

    /// <summary>
    /// HTTP REST endpoint for mission session creation, heartbeat, and final grade submission.
    /// </summary>
    public static string SessionsUrl => $"{ApiUrl}/api/sessions";

    /// <summary>
    /// HTTP endpoint for System Usability Scale (SUS) survey data submission.
    /// </summary>
    public static string SusUrl => $"{ApiUrl}/api/sus";

    /// <summary>
    /// Base URL for Socket.IO v4 mission chat server.
    /// </summary>
    public static string ChatUrl => $"http://{HOST}:{CHAT_PORT}";

    /// <summary>
    /// Base URL for accessing the student Moodle LMS portal.
    /// </summary>
    public static string MoodleUrl => $"http://{HOST}:{MOODLE_HTTP_PORT}";

    /// <summary>
    /// Base WebSocket endpoint URL for telemetry streaming.
    /// </summary>
    public static string TelemetryWsUrl => $"ws://{HOST}:{TELEMETRY_PORT}/ws/telemetry";

    /// <summary>
    /// Constructs the authenticated WebSocket connection URL including session ID and JWT access token.
    /// </summary>
    /// <param name="sessionId">Active mission session GUID.</param>
    /// <param name="token">JWT bearer access token.</param>
    /// <returns>Formatted WebSocket URL query string.</returns>
    public static string GetTelemetryWsUrl(string sessionId, string token) => 
        $"{TelemetryWsUrl}?session_id={sessionId}&token={token}";

    /// <summary>
    /// HTTP POST endpoint for xAPI learning analytics statement ingestion.
    /// </summary>
    public static string xApiUrl => $"{ApiUrl}/xapi/statements";

    /// <summary>
    /// Constructs the WebRTC WHIP HTTP signaling endpoint URL for broadcasting the drone camera stream.
    /// </summary>
    /// <param name="roomKey">Session room key identifying the video stream channel.</param>
    /// <returns>Full WHIP HTTP endpoint URL.</returns>
    public static string GetWhipPublishUrl(string roomKey) => 
        $"http://{HOST}:{MEDIAMTX_WEBRTC_PORT}/{roomKey}/whip";

    /// <summary>
    /// Standardized xAPI activity IRI base prefix (independent of server IP).
    /// </summary>
    public const string XAPI_ACTIVITY_BASE = "http://dronelabxr/activities/drone-serious-game";
}
