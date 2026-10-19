using System;
using UnityEngine;

/// <summary>
/// Central decoupled Event Bus implementing the Observer Pattern for DroneLabXR.
/// Allows gameplay systems (Checkpoints, Drones, HUD, Telemetry, Haptics, Audio)
/// to publish and subscribe to game events without direct coupling or hardcoded references.
/// </summary>
public static class MissionEventBus
{
    // ─────────────────────────────────────────────
    // 1. Mission Lifecycle Events
    // ─────────────────────────────────────────────
    /// <summary>Fired when a curriculum mission begins. Parameter: missionId (1–5).</summary>
    public static event Action<int> OnMissionStarted;

    /// <summary>Fired when a mission completes successfully. Parameters: missionId, finalGrade (0–100).</summary>
    public static event Action<int, float> OnMissionCompleted;

    /// <summary>Fired when a mission fails. Parameters: missionId, failureReason.</summary>
    public static event Action<int, string> OnMissionFailed;

    /// <summary>Fired when the trainee requests an exit back to the main menu.</summary>
    public static event Action OnMissionExitRequested;

    /// <summary>Publishes the mission started event.</summary>
    /// <param name="missionId">The ID of the mission that started (1–5).</param>
    public static void PublishMissionStarted(int missionId)
    {
        OnMissionStarted?.Invoke(missionId);
    }

    /// <summary>Publishes the mission completed event with final calculated grade.</summary>
    /// <param name="missionId">Curriculum mission ID.</param>
    /// <param name="grade">Final percentage score (0–100).</param>
    public static void PublishMissionCompleted(int missionId, float grade)
    {
        OnMissionCompleted?.Invoke(missionId, grade);
    }

    /// <summary>Publishes the mission failed event.</summary>
    /// <param name="missionId">Curriculum mission ID.</param>
    /// <param name="reason">Failure description or reason string.</param>
    public static void PublishMissionFailed(int missionId, string reason)
    {
        OnMissionFailed?.Invoke(missionId, reason);
    }

    /// <summary>Publishes the exit to main menu request event.</summary>
    public static void PublishMissionExitRequested()
    {
        OnMissionExitRequested?.Invoke();
    }

    // ─────────────────────────────────────────────
    // 2. Progression & Scoring Events
    // ─────────────────────────────────────────────
    /// <summary>Fired when a waypoint ring or checkpoint is traversed. Parameters: checkpointIndex, worldPosition.</summary>
    public static event Action<int, Vector3> OnCheckpointCleared;

    /// <summary>Fired when flight mission score changes. Parameters: currentScore, maxScore.</summary>
    public static event Action<float, float> OnScoreChanged;

    /// <summary>Fired when a precision hover checkpoint dwell timer completes. Parameter: checkpointIdentifier.</summary>
    public static event Action<string> OnHoverCheckpointCompleted;

    /// <summary>Publishes that a checkpoint was cleared.</summary>
    /// <param name="checkpointIndex">Sequential checkpoint index.</param>
    /// <param name="position">World-space position where the checkpoint was traversed.</param>
    public static void PublishCheckpointCleared(int checkpointIndex, Vector3 position)
    {
        OnCheckpointCleared?.Invoke(checkpointIndex, position);
    }

    /// <summary>Publishes an updated score.</summary>
    /// <param name="currentScore">Current accumulated score.</param>
    /// <param name="maxScore">Maximum attainable score in this mission.</param>
    public static void PublishScoreChanged(float currentScore, float maxScore)
    {
        OnScoreChanged?.Invoke(currentScore, maxScore);
    }

    /// <summary>Publishes completion of a hover checkpoint dwell period.</summary>
    /// <param name="checkpointIdentifier">Name or tag of the cleared hover zone.</param>
    public static void PublishHoverCheckpointCompleted(string checkpointIdentifier)
    {
        OnHoverCheckpointCompleted?.Invoke(checkpointIdentifier);
    }

    // ─────────────────────────────────────────────
    // 3. Drone Physics, Hazard & Boundary Events
    // ─────────────────────────────────────────────
    /// <summary>Fired upon physical collision. Parameters: impactForce, contactPoint.</summary>
    public static event Action<float, Vector3> OnDroneCollision;

    /// <summary>Fired when the drone breaches safety borders or hits an obstacle. Parameter: reason.</summary>
    public static event Action<string> OnBorderBreach;

    /// <summary>Fired when target pursuit distance enters or exits allowable tracking envelope.</summary>
    public static event Action<bool> OnTargetProximityChanged;

    /// <summary>Fired when a critical drone emergency (e.g. autorotation, engine failure) begins.</summary>
    public static event Action OnDroneEmergencyTriggered;

    /// <summary>Publishes a drone collision event.</summary>
    /// <param name="impactForce">Magnitude of impact relative velocity.</param>
    /// <param name="contactPoint">World-space collision contact position.</param>
    public static void PublishDroneCollision(float impactForce, Vector3 contactPoint)
    {
        OnDroneCollision?.Invoke(impactForce, contactPoint);
    }

    /// <summary>Publishes a border breach or geofence boundary violation.</summary>
    /// <param name="reason">Description of the breach.</param>
    public static void PublishBorderBreach(string reason)
    {
        OnBorderBreach?.Invoke(reason);
    }

    /// <summary>Publishes changes in target tracking proximity.</summary>
    /// <param name="inRange"><c>true</c> if within surveillance distance; otherwise, <c>false</c>.</param>
    public static void PublishTargetProximityChanged(bool inRange)
    {
        OnTargetProximityChanged?.Invoke(inRange);
    }

    /// <summary>Publishes an emergency flight alert event.</summary>
    public static void PublishDroneEmergencyTriggered()
    {
        OnDroneEmergencyTriggered?.Invoke();
    }

    // ─────────────────────────────────────────────
    // 4. Reset / Cleanup Helper
    // ─────────────────────────────────────────────
    /// <summary>
    /// Clears all event delegate chains. Safe to call during scene unload or full test reset.
    /// </summary>
    public static void ClearAllSubscriptions()
    {
        OnMissionStarted = null;
        OnMissionCompleted = null;
        OnMissionFailed = null;
        OnMissionExitRequested = null;
        OnCheckpointCleared = null;
        OnScoreChanged = null;
        OnHoverCheckpointCompleted = null;
        OnDroneCollision = null;
        OnBorderBreach = null;
        OnTargetProximityChanged = null;
        OnDroneEmergencyTriggered = null;
    }
}
