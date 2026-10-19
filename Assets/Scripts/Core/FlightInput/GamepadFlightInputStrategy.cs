using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Concrete Strategy for Standard Dual-Stick Gamepads (Xbox, PlayStation, Generic USB/Bluetooth).
/// </summary>
public class GamepadFlightInputStrategy : IFlightInputStrategy
{
    /// <summary>
    /// Checks whether a supported Gamepad device is currently connected.
    /// </summary>
    /// <returns><c>true</c> if a gamepad is detected; otherwise, <c>false</c>.</returns>
    public bool IsConnected()
    {
        return Gamepad.current != null;
    }

    /// <summary>
    /// Reads normalized flight axis inputs from the connected Gamepad (Left Stick = Throttle/Yaw, Right Stick = Pitch/Roll).
    /// </summary>
    /// <returns>A populated <see cref="FlightInputData"/> vector, or default if no gamepad is active.</returns>
    public FlightInputData ReadFlightInput()
    {
        var gp = Gamepad.current;
        if (gp == null) return default;

        Vector2 left = gp.leftStick.ReadValue();
        Vector2 right = gp.rightStick.ReadValue();

        return new FlightInputData
        {
            Throttle = left.y,
            Yaw = left.x,
            Pitch = right.y,
            Roll = right.x
        };
    }
}
