using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Concrete Strategy for Keyboard Testing in Unity Editor or headless testing.
/// WASD for Throttle/Yaw, Arrow keys / IJKL for Pitch/Roll.
/// </summary>
public class KeyboardFlightInputStrategy : IFlightInputStrategy
{
    /// <summary>
    /// Checks whether a keyboard device is connected and available.
    /// </summary>
    /// <returns><c>true</c> if a keyboard is detected; otherwise, <c>false</c>.</returns>
    public bool IsConnected()
    {
        return Keyboard.current != null;
    }

    /// <summary>
    /// Reads flight inputs from keyboard keys (W/S for Throttle, A/D for Yaw, Up/Down or I/K for Pitch, Left/Right or J/L for Roll).
    /// </summary>
    /// <returns>A populated <see cref="FlightInputData"/> vector.</returns>
    public FlightInputData ReadFlightInput()
    {
        var kb = Keyboard.current;
        if (kb == null) return default;

        float throttle = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
        float yaw = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);

        float pitch = ((kb.upArrowKey.isPressed || kb.iKey.isPressed) ? 1f : 0f) - 
                      ((kb.downArrowKey.isPressed || kb.kKey.isPressed) ? 1f : 0f);
        float roll = ((kb.rightArrowKey.isPressed || kb.lKey.isPressed) ? 1f : 0f) - 
                     ((kb.leftArrowKey.isPressed || kb.jKey.isPressed) ? 1f : 0f);

        return new FlightInputData
        {
            Throttle = throttle,
            Yaw = yaw,
            Pitch = pitch,
            Roll = roll
        };
    }
}
