// SessionManager.cs — Create, track, and end training sessions via dlxr-api

using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public class SessionManager : MonoBehaviour
{
    public static SessionManager instance;

    [Header("API Settings")]
    public string apiBaseUrl = "http://100.67.12.128:8000";

    [Header("Learner Settings")]
    public string learnerId = "learner_001";
    public int missionId = 1;

    /// <summary>Current session ID (set after CreateSession succeeds).</summary>
    public string CurrentSessionId { get; private set; }

    void Awake()
    {
        if (instance == null) instance = this;
        else { Destroy(gameObject); return; }
    }

    // ───────── Public API ─────────

    public void CreateSession(Action<string> onSuccess = null, Action<string> onError = null)
    {
        string json = $"{{\"learner_id\":\"{learnerId}\",\"mission_id\":{missionId}}}";
        StartCoroutine(Post("/api/sessions", json, (response) =>
        {
            // Parse the "id" field from the response
            CurrentSessionId = JsonUtility.FromJson<SessionResponse>(response).id;
            Debug.Log($"[Session] Created: {CurrentSessionId}");
            onSuccess?.Invoke(CurrentSessionId);
        }, onError));
    }

    public void EndSession(float score, bool completed = true,
                           Action<string> onSuccess = null, Action<string> onError = null)
    {
        if (string.IsNullOrEmpty(CurrentSessionId))
        {
            onError?.Invoke("No active session");
            return;
        }

        string json = $"{{\"completed\":{completed.ToString().ToLower()},\"score\":{score}}}";
        StartCoroutine(Patch($"/api/sessions/{CurrentSessionId}", json, (response) =>
        {
            Debug.Log($"[Session] Ended: {CurrentSessionId}, score={score}");
            onSuccess?.Invoke(response);
        }, onError));
    }

    // ───────── HTTP Helpers ─────────

    private IEnumerator Post(string path, string json,
                             Action<string> onSuccess, Action<string> onError)
    {
        byte[] body = Encoding.UTF8.GetBytes(json);
        using var req = new UnityWebRequest(apiBaseUrl + path, "POST");
        req.uploadHandler = new UploadHandlerRaw(body);
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");

        yield return req.SendWebRequest();

        if (req.result == UnityWebRequest.Result.Success)
            onSuccess?.Invoke(req.downloadHandler.text);
        else
            onError?.Invoke(req.error);
    }

    private IEnumerator Patch(string path, string json,
                              Action<string> onSuccess, Action<string> onError)
    {
        byte[] body = Encoding.UTF8.GetBytes(json);
        using var req = new UnityWebRequest(apiBaseUrl + path, "PATCH");
        req.uploadHandler = new UploadHandlerRaw(body);
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");

        yield return req.SendWebRequest();

        if (req.result == UnityWebRequest.Result.Success)
            onSuccess?.Invoke(req.downloadHandler.text);
        else
            onError?.Invoke(req.error);
    }

    [Serializable]
    private class SessionResponse
    {
        public string id;
    }
}