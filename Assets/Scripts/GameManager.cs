using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    [Header("Score Settings")]
    public int currentScore = 0;
    public int maxScore = 10;
    
    [Header("UI Settings")]
    public TextMeshProUGUI instructionText;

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

    void Start()
    {
        // Create a session on the dlxr-api, then start telemetry + send "launched"
        if (SessionManager.instance != null)
        {
            SessionManager.instance.CreateSession(
                onSuccess: (sessionId) =>
                {
                    Debug.Log($"[GameManager] Session ready: {sessionId}");

                    // Start streaming telemetry over WebSocket
                    if (TelemetryStreamer.instance != null)
                        TelemetryStreamer.instance.StartStreaming();

                    // Send the "launched" xAPI statement
                    if (XAPI.instance != null)
                        XAPI.instance.SendLaunched();
                },
                onError: (error) =>
                {
                    Debug.LogWarning($"[GameManager] Failed to create session: {error}. Continuing offline.");

                    // Still send xAPI locally even if session creation failed
                    if (XAPI.instance != null)
                        XAPI.instance.SendLaunched();
                }
            );
        }
        else
        {
            Debug.LogWarning("[GameManager] No SessionManager in scene. Running without session tracking.");
            if (XAPI.instance != null)
                XAPI.instance.SendLaunched();
        }
    }
    
    public void ShowInstruction(string message)
    {
        if (instructionText != null)
        {
            instructionText.text = message;
        }
    }

    public void AddPoint()
    {
        currentScore++;
        Debug.Log("Score is now: " + currentScore + " / " + maxScore);

        if (currentScore >= maxScore)
        {
            LevelComplete();
        }
    }

    private void LevelComplete()
    {
        Debug.Log("LEVEL COMPLETE! Final Score: " + currentScore + " out of " + maxScore);

        // Send the "completed" xAPI statement
        if (XAPI.instance != null)
            XAPI.instance.SendCompleted(currentScore, maxScore);

        // Stop telemetry streaming
        if (TelemetryStreamer.instance != null)
            TelemetryStreamer.instance.StopStreaming();

        // End the session on dlxr-api (sends score)
        if (SessionManager.instance != null)
        {
            SessionManager.instance.EndSession(currentScore,
                onSuccess: (_) => Debug.Log("[GameManager] Session ended on server."),
                onError: (err) => Debug.LogWarning($"[GameManager] Failed to end session: {err}")
            );
        }
        
        SceneManager.LoadScene("Menu");
    }
}