using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using System.Text;

public class xAPIManager : MonoBehaviour
{
    private static xAPIManager instance;

    private void Awake()
    {
        instance = this;
    }

    [System.Serializable]
    private class xAPIActor
    {
        public string mbox;
        public string name;
        public string objectType = "Agent";
    }

    [System.Serializable]
    private class xAPIDisplay
    {
        public string en_US;
    }

    [System.Serializable]
    private class xAPIVerb
    {
        public string id;
        public xAPIDisplay display;
    }

    [System.Serializable]
    private class xAPIDefinition
    {
        public xAPIDisplay name;
    }

    [System.Serializable]
    private class xAPIObject
    {
        public string id;
        public xAPIDefinition definition;
        public string objectType = "Activity";
    }

    [System.Serializable]
    private class xAPIStatement
    {
        public xAPIActor actor;
        public xAPIVerb verb;
        public xAPIObject @object;
    }

    [System.Serializable]
    private class xAPIPayload
    {
        public string session_id;
        public xAPIStatement statement;
    }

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
