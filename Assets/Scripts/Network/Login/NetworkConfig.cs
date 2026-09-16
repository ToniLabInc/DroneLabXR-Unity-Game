using UnityEngine;

// We don't inherit from MonoBehaviour because this is just a data container
public static class NetworkConfig
{
    // 1. Set your base IP here! (For Chat, API, Telemetry)
    public static string HOST = "100.117.150.82"; 

    // 2. Set your MediaMTX server IP here! (If hosted on a separate machine)
    public static string MEDIAMTX_HOST = "100.72.75.118";

    // 3. The script automatically builds all the derived URLs for you
    public static string ApiUrl => $"http://{HOST}:8000";
    public static string ChatUrl => $"http://{HOST}:5000";
    public static string MoodleUrl => $"http://{HOST}:8080";
    public static string TelemetryWsUrl => $"ws://{HOST}:8000/ws/telemetry";
    public static string xApiUrl => $"http://{HOST}:8000/xapi/statements";

    // MediaMTX URLs now use the dedicated MEDIAMTX_HOST
    public static string RtmpPublishUrl => $"rtmp://{MEDIAMTX_HOST}:1935";
    public static string HlsPlaybackUrl => $"http://{MEDIAMTX_HOST}:8888";
}
