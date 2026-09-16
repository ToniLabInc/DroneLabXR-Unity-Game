using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using Unity.WebRTC;

public class VideoStreamManager : MonoBehaviour
{
    public enum StreamResolution { Res540p, Res720p, Res1080p, Res4K }

    [Header("Camera Settings")]
    [Tooltip("The camera that will stream to the dashboard")]
    public Camera streamCamera;

    [Header("WebRTC Stream Settings")]
    [Tooltip("The resolution to capture the camera at. Res720p or Res540p gives lowest RTT and MTP.")]
    public StreamResolution streamResolution = StreamResolution.Res720p;

    [Tooltip("The maximum bitrate in Mbps. 1.2 - 1.5 Mbps prevents bufferbloat, minimizing RTT and Jitter.")]
    public float targetBitrateMbps = 1.5f;

    [Tooltip("The maximum framerate (FPS) to capture and stream the video at.")]
    public uint targetFPS = 30;

    private RTCPeerConnection peerConnection;
    private VideoStreamTrack videoTrack;
    private Coroutine webRtcUpdateCoroutine;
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

        // 5. Send the Offer to MediaMTX using the WHIP endpoint (Port 8889)
        // URL Format: http://MEDIAMTX_HOST:8889/session_<session_id>/whip
        string whipUrl = $"http://{NetworkConfig.MEDIAMTX_HOST}:8889/{SessionManager.RoomKey}/whip";
        
        using (UnityWebRequest request = new UnityWebRequest(whipUrl, "POST"))
        {
            // WHIP strictly requires the Content-Type to be "application/sdp"
            byte[] bodyRaw = Encoding.UTF8.GetBytes(sdpOffer);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/sdp");

            Debug.Log("Sending WebRTC WHIP Offer to: " + whipUrl);
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("WebRTC Connection Failed: " + request.error);
                Debug.LogError(request.downloadHandler.text);
            }
            else
            {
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

    public void StopStreaming()
    {
        Debug.Log("Stopping WebRTC Video Stream.");
        videoTrack?.Dispose();
        peerConnection?.Close();
        peerConnection?.Dispose();
        if (webRtcUpdateCoroutine != null)
        {
            StopCoroutine(webRtcUpdateCoroutine);
            webRtcUpdateCoroutine = null;
        }
    }

    private void OnDestroy()
    {
        StopStreaming();
    }
}