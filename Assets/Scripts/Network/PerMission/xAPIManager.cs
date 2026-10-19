using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using System.Text;

/// <summary>
/// Formats and dispatches standard Experience API (xAPI / Tin Can) learning analytics statements
/// to the backend LRS endpoint with automatic retry resilience.
/// </summary>
public class xAPIManager : MonoBehaviour
{
    /// <summary>
    /// Static singleton instance reference.
    /// </summary>
    private static xAPIManager instance;

    /// <summary>
    /// Assigns static singleton instance on initialization.
    /// </summary>
    private void Awake()
    {
        instance = this;
    }

    /// <summary>
    /// xAPI Agent actor entity containing learner mailbox and name.
    /// </summary>
    [System.Serializable]
    private class xAPIActor
    {
        /// <summary>Mailto IRI identifier.</summary>
        public string mbox;
        /// <summary>Display name of the learner.</summary>
        public string name;
        /// <summary>xAPI object type (defaults to "Agent").</summary>
        public string objectType = "Agent";
    }

    /// <summary>
    /// Localized string dictionary wrapper for xAPI language maps.
    /// </summary>
    [System.Serializable]
    private class xAPIDisplay
    {
        /// <summary>US English text display string.</summary>
        public string en_US;
    }

    /// <summary>
    /// xAPI Verb specification including unique IRI and display map.
    /// </summary>
    [System.Serializable]
    private class xAPIVerb
    {
        /// <summary>Standardized verb IRI.</summary>
        public string id;
        /// <summary>Human-readable verb display.</summary>
        public xAPIDisplay display;
    }

    /// <summary>
    /// Definition metadata for an xAPI Activity object.
    /// </summary>
    [System.Serializable]
    private class xAPIDefinition
    {
        /// <summary>Display name of the activity object.</summary>
        public xAPIDisplay name;
    }

    /// <summary>
    /// Target xAPI Object describing the game activity or entity interacted with.
    /// </summary>
    [System.Serializable]
    private class xAPIObject
    {
        /// <summary>Unique activity IRI.</summary>
        public string id;
        /// <summary>Activity metadata definition.</summary>
        public xAPIDefinition definition;
        /// <summary>Object type (defaults to "Activity").</summary>
        public string objectType = "Activity";
    }

    /// <summary>
    /// Core standard xAPI Statement structure (Actor, Verb, Object).
    /// </summary>
    [System.Serializable]
    private class xAPIStatement
    {
        /// <summary>Actor executing the action.</summary>
        public xAPIActor actor;
        /// <summary>Verb performed.</summary>
        public xAPIVerb verb;
        /// <summary>Object acted upon.</summary>
        public xAPIObject @object;
    }

    /// <summary>
    /// Outermost payload envelope combining the active session ID with the xAPI statement.
    /// </summary>
    [System.Serializable]
    private class xAPIPayload
    {
        /// <summary>Session GUID.</summary>
        public string session_id;
        /// <summary>The xAPI statement payload.</summary>
        public xAPIStatement statement;
    }

    /// <summary>
    /// Dispatches an xAPI statement asynchronously to the server.
    /// </summary>
    /// <param name="verbId">Standard xAPI verb IRI (e.g. "http://adlnet.gov/expapi/verbs/completed").</param>
    /// <param name="verbDisplay">Display name for the verb (e.g. "completed").</param>
    /// <param name="objectId">Target activity IRI (e.g. "http://dronelabxr/activities/drone-serious-game/mission-1").</param>
    /// <param name="objectDisplay">Human-readable name of the activity.</param>
    /// <returns>Running Coroutine reference, or null if uninitialized.</returns>
    public static Coroutine SendStatement(string verbId, string verbDisplay, string objectId, string objectDisplay)
    {
        if (instance != null)
        {
            return instance.StartCoroutine(instance.SendStatementRoutine(verbId, verbDisplay, objectId, objectDisplay));
        }
        else
        {
            Debug.LogWarning("[xAPI] Manager not initialized, cannot send statement. Call xAPIManager.Initialize() first or put it in the scene.");
            return null;
        }
    }

    /// <summary>
    /// Coroutine building JSON payloads, performing HTTP POST, and executing retry upon failure.
    /// </summary>
    /// <param name="verbId">Verb IRI.</param>
    /// <param name="verbDisplay">Verb display title.</param>
    /// <param name="objectId">Object activity IRI.</param>
    /// <param name="objectDisplay">Object display title.</param>
    /// <returns>IEnumerator for coroutine sequencing.</returns>
    private IEnumerator SendStatementRoutine(string verbId, string verbDisplay, string objectId, string objectDisplay)
    {
        if (string.IsNullOrEmpty(SessionManager.SessionId))
        {
            Debug.LogWarning("[xAPI] No active session ID found. Statement aborted.");
            yield break;
        }

        string email = string.IsNullOrEmpty(AuthManager.LearnerEmail) ? "unknown@student.com" : AuthManager.LearnerEmail;
        string actorName = !string.IsNullOrEmpty(AuthManager.DisplayName)
            ? AuthManager.DisplayName
            : (!string.IsNullOrEmpty(AuthManager.Username) ? AuthManager.Username : email.Split('@')[0]);

        xAPIPayload payload = new xAPIPayload
        {
            session_id = SessionManager.SessionId,
            statement = new xAPIStatement
            {
                actor = new xAPIActor { mbox = "mailto:" + email, name = actorName, objectType = "Agent" },
                verb = new xAPIVerb
                {
                    id = verbId,
                    display = new xAPIDisplay { en_US = verbDisplay }
                },
                @object = new xAPIObject
                {
                    id = objectId,
                    definition = new xAPIDefinition { name = new xAPIDisplay { en_US = objectDisplay } },
                    objectType = "Activity"
                }
            }
        };

        // Unity's JsonUtility does not handle [JsonProperty("en-US")] natively easily.
        // Quick string replacement hack for the required en-US hyphen:
        string jsonData = JsonUtility.ToJson(payload);
        jsonData = jsonData.Replace("en_US", "en-US");

        using (UnityWebRequest request = new UnityWebRequest(NetworkConfig.xApiUrl, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            if (!string.IsNullOrEmpty(AuthManager.AccessToken))
            {
                request.SetRequestHeader("Authorization", "Bearer " + AuthManager.AccessToken);
            }

            request.timeout = 10;

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"[xAPI] Failed to post statement '{verbDisplay}': {request.error}. Retrying in 2 seconds...");
                yield return new WaitForSeconds(2.0f);

                using (UnityWebRequest retryRequest = new UnityWebRequest(NetworkConfig.xApiUrl, "POST"))
                {
                    retryRequest.uploadHandler = new UploadHandlerRaw(bodyRaw);
                    retryRequest.downloadHandler = new DownloadHandlerBuffer();
                    retryRequest.SetRequestHeader("Content-Type", "application/json");

                    if (!string.IsNullOrEmpty(AuthManager.AccessToken))
                    {
                        retryRequest.SetRequestHeader("Authorization", "Bearer " + AuthManager.AccessToken);
                    }

                    retryRequest.timeout = 10;
                    yield return retryRequest.SendWebRequest();

                    if (retryRequest.result != UnityWebRequest.Result.Success)
                    {
                        Debug.LogError($"[xAPI] Retry failed for statement '{verbDisplay}': {retryRequest.error}");
                        Debug.LogError($"[xAPI] Backend: {retryRequest.downloadHandler.text}");
                    }
                    else
                    {
                        Debug.Log($"[xAPI] Successfully submitted statement on retry: {verbDisplay} -> {objectDisplay}");
                    }
                }
            }
            else
            {
                Debug.Log($"[xAPI] Successfully submitted statement: {verbDisplay} -> {objectDisplay}");
            }
        }
    }
}
