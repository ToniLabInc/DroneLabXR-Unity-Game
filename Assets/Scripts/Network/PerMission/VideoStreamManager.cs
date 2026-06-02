using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using Unity.WebRTC;

public class VideoStreamManager : MonoBehaviour
{
    [Header("Camera Settings")]
    [Tooltip("The camera that will stream to the dashboard")]
    public Camera streamCamera;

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

        Debug.Log("Initializing WebRTC Encoder...");
        if (webRtcUpdateCoroutine == null)
            webRtcUpdateCoroutine = StartCoroutine(WebRTC.Update());
        StartCoroutine(StartWebRTCStream());
    }

    private IEnumerator StartWebRTCStream()
    {
        // Fallback to Main Camera if not set
        if (streamCamera == null)
        {
            streamCamera = Camera.main;
        }

        if (streamCamera == null)
        {
            Debug.LogError("WebRTC Connection Failed: streamCamera is null, and no Main Camera found in the scene.");
            yield break;
        }

        // 2. Set up the WebRTC Connection
        peerConnection = new RTCPeerConnection();

        // 3. Capture the Camera as a WebRTC Video Track (720p to save Quest battery)
        videoTrack = streamCamera.CaptureStreamTrack(1280, 720); 
        peerConnection.AddTrack(videoTrack);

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
        // URL Format: http://HOST:8889/session_<session_id>/whip
        string whipUrl = $"http://{NetworkConfig.HOST}:8889/{SessionManager.RoomKey}/whip";
        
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