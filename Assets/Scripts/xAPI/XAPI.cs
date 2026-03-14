
using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public class XAPI : MonoBehaviour
{
    public static XAPI instance;
    
    [Header("dlxr-api Endpoint Settings")]
    [Tooltip("The dlxr-api base URL (xAPI statements will be sent to /xapi/statements).")]
    public string apiBaseUrl = "http://100.67.12.128:8000";

    [Header("Actor Settings")]
    [Tooltip("The actor's email (mailto IFI).")]
    public string actorEmail = "mailto:learner@example.com";

    [Tooltip("The actor's display name.")]
    public string actorName = "Test Learner";

    /// <summary>Full endpoint derived from the base URL.</summary>
    private string Endpoint => apiBaseUrl.TrimEnd('/') + "/xapi/statements";

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // ───────── Public API ─────────

    /// <summary>Sends a generic xAPI statement via the dlxr-api.</summary>
    public void SendStatement(string verbId, string verbDisplay,
                              string objectId, string objectName,
                              string resultJson = null)
    {
        string json = BuildRequestBody(verbId, verbDisplay, objectId, objectName, resultJson);
        StartCoroutine(PostStatement(json));
    }

    /// <summary>Shortcut: "launched" the simulation.</summary>
    public void SendLaunched()
    {
        SendStatement(
            "http://adlnet.gov/expapi/verbs/launched", "launched",
            "http://example.com/activities/drone-lab-xr", "DroneLabXR Simulation");
    }

    /// <summary>Shortcut: drone "passed" a checkpoint ring.</summary>
    public void SendPassedCheckpoint(string ringId, int currentScore, int maxScore)
    {
        string resultJson =
            $"\"result\":{{\"score\":{{\"raw\":{currentScore},\"max\":{maxScore}}}}}";
        SendStatement(
            "http://adlnet.gov/expapi/verbs/passed", "passed",
            $"http://example.com/activities/drone-lab-xr/ring/{ringId}", $"Ring {ringId}",
            resultJson);
    }

    /// <summary>Shortcut: learner "completed" the level.</summary>
    public void SendCompleted(int finalScore, int maxScore)
    {
        bool success = finalScore >= maxScore;
        string resultJson =
            $"\"result\":{{\"score\":{{\"raw\":{finalScore},\"max\":{maxScore}}}," +
            $"\"success\":{success.ToString().ToLower()},\"completion\":true}}";

        SendStatement(
            "http://adlnet.gov/expapi/verbs/completed", "completed",
            "http://example.com/activities/drone-lab-xr", "DroneLabXR Simulation",
            resultJson);
    }

    /// <summary>Shortcut: drone went out of bounds ("exited").</summary>
    public void SendBorderHit()
    {
        SendStatement(
            "http://adlnet.gov/expapi/verbs/exited", "exited",
            "http://example.com/activities/drone-lab-xr/border", "World Border");
    }

    // ───────── Internals ─────────

    /// <summary>
    /// Builds the full request body expected by dlxr-api's POST /xapi/statements.
    /// Shape: { "statement": { actor, verb, object, result? }, "session_id": "..." }
    /// </summary>
    private string BuildRequestBody(string verbId, string verbDisplay,
                                    string objectId, string objectName,
                                    string resultJson)
    {
        StringBuilder sb = new StringBuilder();
        sb.Append('{');

        // ── Wrap the xAPI statement inside a "statement" key ──
        sb.Append("\"statement\":{");

        // Actor
        sb.Append($"\"actor\":{{\"mbox\":\"{actorEmail}\",\"name\":\"{actorName}\",\"objectType\":\"Agent\"}},");

        // Verb
        sb.Append($"\"verb\":{{\"id\":\"{verbId}\",\"display\":{{\"en-US\":\"{verbDisplay}\"}}}},");

        // Object
        sb.Append($"\"object\":{{\"id\":\"{objectId}\",\"definition\":{{\"name\":{{\"en-US\":\"{objectName}\"}}}},\"objectType\":\"Activity\"}}");

        // Optional result block
        if (!string.IsNullOrEmpty(resultJson))
        {
            sb.Append(',');
            sb.Append(resultJson);
        }

        sb.Append('}'); // close "statement"

        // ── Attach the session_id if a session is active ──
        string sessionId = SessionManager.instance != null
            ? SessionManager.instance.CurrentSessionId
            : null;

        if (!string.IsNullOrEmpty(sessionId))
        {
            sb.Append($",\"session_id\":\"{sessionId}\"");
        }

        sb.Append('}');
        return sb.ToString();
    }

    private IEnumerator PostStatement(string json)
    {
        byte[] bodyRaw = Encoding.UTF8.GetBytes(json);

        using UnityWebRequest request = new UnityWebRequest(Endpoint, "POST");
        request.uploadHandler = new UploadHandlerRaw(bodyRaw);
        request.downloadHandler = new DownloadHandlerBuffer();

        request.SetRequestHeader("Content-Type", "application/json");

        Debug.Log($"[xAPI] Sending statement → {Endpoint}\n{json}");

        yield return request.SendWebRequest();

        if (request.result == UnityWebRequest.Result.Success)
        {
            Debug.Log($"[xAPI] Statement sent successfully ({request.responseCode}).");
        }
        else
        {
            Debug.LogWarning($"[xAPI] Failed to send statement: {request.error} ({request.responseCode})");
        }
    }
}