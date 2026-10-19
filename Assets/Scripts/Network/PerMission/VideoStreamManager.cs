using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using Unity.WebRTC;

/// <summary>
/// Manages WebRTC WHIP video capture and broadcasting to the professor dashboard via MediaMTX.
/// Configures camera rendering overrides, encoder bitrates, frame rates, and SDP handshakes.
/// </summary>
public class VideoStreamManager : MonoBehaviour
{
    /// <summary>
    /// Singleton instance accessor.
    /// </summary>
    public static VideoStreamManager Instance { get; private set; }

    /// <summary>
    /// Supported video stream resolutions.
    /// </summary>
    public enum StreamResolution
    {
        /// <summary>540p resolution (960x540) for low-bandwidth connections.</summary>
        Res540p,
        /// <summary>720p resolution (1280x720) - default for low RTT and MTP.</summary>
        Res720p,
        /// <summary>1080p Full HD resolution (1920x1080).</summary>
        Res1080p,
        /// <summary>4K Ultra HD resolution (3840x2160).</summary>
        Res4K
    }

    /// <summary>
    /// Initializes singleton instance.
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
        ServiceLocator.Register<VideoStreamManager>(this);
    }

    /// <summary>
    /// Unregisters this service from the central <see cref="ServiceLocator"/>.
    /// </summary>
    private void OnDisable()
    {
        ServiceLocator.Unregister<VideoStreamManager>();
    }

    /// <summary>
    /// The Unity Camera whose output is captured for the WebRTC stream track.
    /// </summary>
    [Header("Camera Settings")]
    [Tooltip("The camera that will stream to the dashboard")]
    public Camera streamCamera;

    /// <summary>
    /// Target resolution for the captured video feed.
    /// </summary>
    [Header("WebRTC Stream Settings")]
    [Tooltip("The resolution to capture the camera at. Res720p or Res540p gives lowest RTT and MTP.")]
    public StreamResolution streamResolution = StreamResolution.Res720p;

    /// <summary>
    /// Maximum target bitrate in megabits per second (Mbps). Defaults to 1.5 Mbps to avoid bufferbloat.
    /// </summary>
    [Tooltip("The maximum bitrate in Mbps. 1.2 - 1.5 Mbps prevents bufferbloat, minimizing RTT and Jitter.")]
    public float targetBitrateMbps = 1.5f;

    /// <summary>
    /// Target framerate in frames per second (FPS). Defaults to 30.
    /// </summary>
    [Tooltip("The maximum framerate (FPS) to capture and stream the video at.")]
    public uint targetFPS = 30;

    /// <summary>
    /// Active WebRTC peer connection object.
    /// </summary>
    private RTCPeerConnection peerConnection;

    /// <summary>
    /// Captured camera video track.
    /// </summary>
    private VideoStreamTrack videoTrack;

    /// <summary>
    /// Coroutine reference for WebRTC internal engine processing.
    /// </summary>
    private Coroutine webRtcUpdateCoroutine;

    /// <summary>
    /// MediaMTX WHIP session Location URL captured from HTTP 201 response for teardown deletion.
    /// </summary>
    private string whipResourceUrl = null;

    /// <summary>
    /// Initiates WebRTC video streaming to the MediaMTX WHIP endpoint matching the active session room key.
    /// </summary>
    public void StartStreaming()
    {
        if (string.IsNullOrEmpty(SessionManager.RoomKey))
        {
            Debug.LogError("Cannot start stream: RoomKey is missing!");
            return;
        }

        if (webRtcUpdateCoroutine == null)
            webRtcUpdateCoroutine = StartCoroutine(WebRTC.Update());
        StartCoroutine(StartWebRTCStream());
    }

    /// <summary>
    /// Coroutine performing camera discovery, URP rendering optimization, WebRTC track capture,
    /// SDP offer generation, ICE gathering, and HTTP POST signaling to MediaMTX WHIP.
    /// </summary>
    /// <returns>IEnumerator for coroutine execution.</returns>
    private IEnumerator StartWebRTCStream()
    {
        // 1. Find and Stabilize the Stream Camera
        if (streamCamera == null)
        {
            GameObject scObj = GameObject.Find("StreamCamera");
            if (scObj != null)
            {
                streamCamera = scObj.GetComponent<Camera>();
                
                // If it's a child of the drone, it inherits wild pitch/roll. Unparent it and use DroneFollow instead!
                if (streamCamera != null)
                {
                    streamCamera.transform.SetParent(null); // Detach from drone to stop nausea-inducing rotation

                    DroneFollow df = streamCamera.GetComponent<DroneFollow>();
                    if (df == null)
                    {
                        df = streamCamera.gameObject.AddComponent<DroneFollow>();
                        GameObject drone = GameObject.FindGameObjectWithTag("Player");
                        if (drone != null)
                        {
                            df.droneTransform = drone.transform;
                        }
                    }
                }
            }
        }

        // Fallback to Main Camera if still not set
        if (streamCamera == null)
        {
            streamCamera = Camera.main;
        }

        if (streamCamera == null)
        {
            Debug.LogError("WebRTC Connection Failed: streamCamera is null, and no Main Camera found in the scene.");
            yield break;
        }

        // Strip heavy rendering features from StreamCamera to protect Quest GPU framerate and minimize Median MTP
        if (streamCamera != Camera.main)
        {
            streamCamera.allowHDR = false;
            streamCamera.allowMSAA = false;

            // Remove redundant AudioListener from stream camera to avoid log spam and audio crackle in VR
            AudioListener extraListener = streamCamera.GetComponent<AudioListener>();
            if (extraListener != null)
            {
                Destroy(extraListener);
            }

            var camData = streamCamera.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            if (camData != null)
            {
                camData.renderShadows = false; // Saves huge draw calls on Quest
                camData.renderPostProcessing = false;
                camData.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.None;
                camData.requiresColorOption = UnityEngine.Rendering.Universal.CameraOverrideOption.Off;
                camData.requiresDepthOption = UnityEngine.Rendering.Universal.CameraOverrideOption.Off;
            }
        }

        // 2. Set up the WebRTC Connection
        peerConnection = new RTCPeerConnection();

        // 3. Capture the Camera as a WebRTC Video Track based on selected resolution
        int width = 1280;
        int height = 720;
        if (streamResolution == StreamResolution.Res540p) { width = 960; height = 540; }
        else if (streamResolution == StreamResolution.Res1080p) { width = 1920; height = 1080; }
        else if (streamResolution == StreamResolution.Res4K) { width = 3840; height = 2160; }

        videoTrack = streamCamera.CaptureStreamTrack(width, height); 
        var sender = peerConnection.AddTrack(videoTrack);

        // Force Bitrate Limits to eliminate bufferbloat and packet bursts
        var parameters = sender.GetParameters();
        if (parameters.encodings != null && parameters.encodings.Length > 0)
        {
            // Convert Mbps to bps
            ulong targetBps = (ulong)(targetBitrateMbps * 1000000f);
            parameters.encodings[0].maxBitrate = targetBps;
            parameters.encodings[0].minBitrate = targetBps / 2;
            
            // Apply Framerate limit
            if (targetFPS > 0)
            {
                parameters.encodings[0].maxFramerate = targetFPS;
            }

            sender.SetParameters(parameters);
            Debug.Log($"[VideoStream] Enforcing Video Bitrate: {targetBitrateMbps} Mbps, FPS: {targetFPS}, at {width}x{height}");
        }

        // 4. Create the SDP Offer (Telling the server what video format we are sending)
        var offerOp = peerConnection.CreateOffer();
        yield return offerOp;
        
        var offerDesc = offerOp.Desc;
        var setLocalOp = peerConnection.SetLocalDescription(ref offerDesc);
        yield return setLocalOp;

        // Wait for ICE candidate gathering to complete (Vanilla ICE)
        // This ensures the SDP offer contains all network candidates needed by MediaMTX.
        float startGatherTime = Time.time;
        while (peerConnection.GatheringState != RTCIceGatheringState.Complete && Time.time - startGatherTime < 2.0f)
        {
            yield return null;
        }

        string sdpOffer = peerConnection.LocalDescription.sdp;

        // 5. Send the Offer to MediaMTX using the WHIP endpoint (Port 18889)
        // URL Format: http://<DOMAIN_IP>:18889/session_<session_id>/whip
        string whipUrl = NetworkConfig.GetWhipPublishUrl(SessionManager.RoomKey);
        
        using (UnityWebRequest request = new UnityWebRequest(whipUrl, "POST"))
        {
            // WHIP strictly requires the Content-Type to be "application/sdp"
            byte[] bodyRaw = Encoding.UTF8.GetBytes(sdpOffer);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/sdp");
            request.timeout = 10;

            Debug.Log("Sending WebRTC WHIP Offer to: " + whipUrl);
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("WebRTC Connection Failed: " + request.error);
                Debug.LogError(request.downloadHandler.text);
            }
            else
            {
                // Capture the Location header to DELETE when the mission ends (Section 6)
                string locHeader = request.GetResponseHeader("Location");
                if (!string.IsNullOrEmpty(locHeader))
                {
                    if (locHeader.StartsWith("http://") || locHeader.StartsWith("https://"))
                    {
                        whipResourceUrl = locHeader;
                    }
                    else
                    {
                        System.Uri baseUri = new System.Uri(whipUrl);
                        whipResourceUrl = new System.Uri(baseUri, locHeader).ToString();
                    }
                    Debug.Log($"[VideoStream] WHIP Resource URL: {whipResourceUrl}");
                }

                // 6. Success! The server accepted our stream and replied with an Answer.
                string answerSdp = request.downloadHandler.text;
                
                RTCSessionDescription answerDesc = new RTCSessionDescription
                {
                    type = RTCSdpType.Answer,
                    sdp = answerSdp
                };
                
                // Set the Remote Description to complete the WebRTC handshake
                var setRemoteOp = peerConnection.SetRemoteDescription(ref answerDesc);
                yield return setRemoteOp;
                
                Debug.Log("WebRTC Stream is LIVE on the Professor Dashboard!");
            }
        }
    }

    /// <summary>
    /// Terminates the WebRTC peer connection, disposes tracks, sends HTTP DELETE to the WHIP resource URL,
    /// and stops internal WebRTC processing coroutines.
    /// </summary>
    public void StopStreaming()
    {
        Debug.Log("Stopping WebRTC Video Stream.");

        // Section 6: When the mission ends: DELETE the Location URL, then close the peer connection
        if (!string.IsNullOrEmpty(whipResourceUrl))
        {
            string urlToDelete = whipResourceUrl;
            whipResourceUrl = null;
            StartCoroutine(DeleteWhipResourceRoutine(urlToDelete));
        }

        videoTrack?.Dispose();
        videoTrack = null;
        peerConnection?.Close();
        peerConnection?.Dispose();
        peerConnection = null;
        if (webRtcUpdateCoroutine != null)
        {
            StopCoroutine(webRtcUpdateCoroutine);
            webRtcUpdateCoroutine = null;
        }
    }

    /// <summary>
    /// Coroutine sending an HTTP DELETE request to the MediaMTX WHIP Location URL for clean server resource deallocation.
    /// </summary>
    /// <param name="resourceUrl">The full WHIP resource URL to delete.</param>
    /// <returns>IEnumerator for coroutine execution.</returns>
    private IEnumerator DeleteWhipResourceRoutine(string resourceUrl)
    {
        Debug.Log($"[VideoStream] Sending DELETE to WHIP resource: {resourceUrl}");
        using (UnityWebRequest deleteReq = UnityWebRequest.Delete(resourceUrl))
        {
            deleteReq.timeout = 5;
            yield return deleteReq.SendWebRequest();
            if (deleteReq.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"[VideoStream] WHIP DELETE response: {deleteReq.error}");
            }
            else
            {
                Debug.Log("[VideoStream] WHIP resource deleted successfully.");
            }
        }
    }

    /// <summary>
    /// Cleans up singleton instance and halts streaming on destroy.
    /// </summary>
    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        StopStreaming();
    }
}