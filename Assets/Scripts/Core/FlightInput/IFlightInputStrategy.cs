using UnityEngine;

/// <summary>
/// Immutable flight control vector holding standardized drone axis values (-1.0 to 1.0).
/// </summary>
public struct FlightInputData
{
    /// <summary>Lift axis value (-1.0 descend to +1.0 ascend, typically Left Stick Y or W/S).</summary>
    public float Throttle;

    /// <summary>Turn axis value (-1.0 yaw left to +1.0 yaw right, typically Left Stick X or A/D).</summary>
    public float Yaw;

    /// <summary>Pitch axis value (-1.0 backward to +1.0 forward, typically Right Stick Y or Up/Down).</summary>
    public float Pitch;

    /// <summary>Roll axis value (-1.0 strafe left to +1.0 strafe right, typically Right Stick X or Left/Right).</summary>
    public float Roll;

    /// <summary>Indicates whether any non-trivial flight input is being asserted above threshold.</summary>
    public bool HasInput => Mathf.Abs(Throttle) > 0.01f || Mathf.Abs(Yaw) > 0.01f || 
                            Mathf.Abs(Pitch) > 0.01f || Mathf.Abs(Roll) > 0.01f;
}

/// <summary>
/// Strategy Pattern interface for interchangeable flight input sources (VR Touch, Gamepad, Keyboard).
/// Decouples physical input hardware from the drone physics engine.
/// </summary>
public interface IFlightInputStrategy
{
    /// <summary>
    /// Reads and normalizes input values across all 4 flight axes.
    /// </summary>
    FlightInputData ReadFlightInput();

    /// <summary>
    /// Returns true if the underlying controller hardware or input source is currently active/connected.
    /// </summary>
    bool IsConnected();
}
