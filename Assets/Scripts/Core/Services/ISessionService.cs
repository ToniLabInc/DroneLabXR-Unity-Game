using System;

/// <summary>
/// Interface for session lifecycle management and grade submission.
/// Registered with <see cref="ServiceLocator"/> to decouple mission reporting from backend state.
/// </summary>
public interface ISessionService
{
    /// <summary>Gets the unique UUID of the active training session.</summary>
    string CurrentSessionId { get; }

    /// <summary>Gets the WebRTC WHIP / Socket.IO room key for the active session.</summary>
    string CurrentRoomKey { get; }

    /// <summary>Gets the active curriculum mission ID (1–5).</summary>
    int CurrentMissionId { get; }

    /// <summary>
    /// Concludes the training session and submits the calculated final grade to the backend.
    /// </summary>
    /// <param name="finalScore">Final percentage grade (0.0 to 100.0).</param>
    /// <param name="outcome">Session completion status: "completed", "failed", or "aborted".</param>
    /// <param name="onComplete">Optional callback invoked after backend PATCH request finishes.</param>
    void EndSessionAndSubmitGrade(float finalScore, string outcome = "completed", Action onComplete = null);
}
