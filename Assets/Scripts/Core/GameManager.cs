using System.Collections.Generic;
using UnityEngine;
using TMPro;

/// <summary>
/// Mission 1 Manager (Basic Flight Training):
/// Inherits from MissionBase (Template Method Pattern) for standardized lifecycle,
/// timing, exit input handling, and grade submission.
/// </summary>
public class GameManager : MissionBase
{
    /// <summary>Singleton instance of the Mission 1 manager.</summary>
    public static GameManager instance;

    [Header("Score Settings")]
    /// <summary>Current accumulated score (number of cleared checkpoint rings).</summary>
    public int currentScore = 0;

    /// <summary>Maximum required score to complete the mission.</summary>
    public int maxScore = 10;
    
    [Header("Grading & Time Settings")]
    /// <summary>Par time threshold (seconds) before overdue time penalties begin.</summary>
    [Tooltip("How many seconds they have before losing points")]
    public float targetTimeInSeconds = 60f; 

    /// <summary>Percentage points deducted per second exceeded over par time.</summary>
    [Tooltip("How many percentage points they lose per extra second")]
    public float penaltyPerSecondOver = 0.5f; 
    
    [Header("UI Settings")]
    /// <summary>HUD text display for pilot instructions, time, and grades.</summary>
    public TextMeshProUGUI instructionText;
    
    protected override void Awake()
    {
        base.Awake();
        missionId = 1;

        if (instance == null) instance = this;
        else Destroy(gameObject);
    }
    
    protected override void Start()
    {
        base.Start();
        
        // Guard against division by zero in grade calculations
        if (maxScore <= 0)
        {
            Debug.LogError("GameManager: maxScore must be greater than 0! Defaulting to 1.");
            maxScore = 1;
        }

        StartMission();
    }

    /// <summary>
    /// Resets the mission start time to the current moment when the user confirms ready.
    /// Ensures zero time penalty is accrued while reading the mission briefing card.
    /// </summary>
    public void StartMissionTimer()
    {
        StartMission();
        Debug.Log($"[GameManager] Mission timer started fresh at {missionStartTime:F2}s");
    }

    /// <summary>
    /// Displays a text message on the pilot's HUD text display.
    /// </summary>
    /// <param name="message">Instruction or feedback string to display.</param>
    public void ShowInstruction(string message)
    {
        if (instructionText != null) instructionText.text = message;
    }

    /// <summary>
    /// Increments score by 1 when a ring checkpoint is passed, publishing score changes and completing the mission if target reached.
    /// </summary>
    public void AddPoint()
    {
        currentScore++;
        Debug.Log($"Score is now: {currentScore} / {maxScore}");
        MissionEventBus.PublishScoreChanged(currentScore, maxScore);

        if (currentScore >= maxScore)
        {
            FinishMission("completed");
        }
    }

    protected override void OnMissionStarted()
    {
        Debug.Log("[GameManager] Mission 1 started: Fly through all rings!");
    }

    protected override float CalculateFinalGrade()
    {
        float timeTaken = MissionDuration;
        float baseGrade = ((float)currentScore / maxScore) * 100f;
        float secondsOver = Mathf.Max(0f, timeTaken - targetTimeInSeconds);
        float timePenalty = secondsOver * penaltyPerSecondOver;
        float finalGrade = Mathf.Clamp(baseGrade - timePenalty, 0f, 100f);
        
        Debug.Log($"[GameManager] Time: {timeTaken:F1}s. Base: {baseGrade:F1}. Penalty: {timePenalty:F1}. Final: {finalGrade:F1}");
        return finalGrade;
    }

    protected override float CalculateAbortGrade()
    {
        // Even on early abort, apply the exact same time formula to partial score
        return CalculateFinalGrade();
    }

    protected override void OnMissionFinished(string outcome, float grade)
    {
        float timeTaken = MissionDuration;
        ShowInstruction($"Mission Complete!\nTime: {timeTaken:F1}s\nGrade: {grade:F1}%\nUploading...");
    }

    protected override void OnMissionAborted()
    {
        ShowInstruction("Aborting Mission...\nSaving current progress...");
    }

    /// <summary>
    /// Provides Mission 1 telemetry dictionary including currentScore and maxScore.
    /// </summary>
    /// <returns>Key-value telemetry dictionary.</returns>
    public override Dictionary<string, object> GetTelemetryData()
    {
        return new Dictionary<string, object>
        {
            { "mission_id", missionId },
            { "score", currentScore },
            { "max_score", maxScore },
            { "duration_seconds", MissionDuration },
            { "is_active", isMissionActive }
        };
    }
}