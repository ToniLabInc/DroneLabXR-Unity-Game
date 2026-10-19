using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

/// <summary>
/// Concrete Strategy for Meta Quest Touch Controllers using OpenXR ActionReferences
/// with automatic fallback to native XR CommonUsages.
/// </summary>
public class VRTouchFlightInputStrategy : IFlightInputStrategy
{
    private readonly InputActionReference _leftThumbstick;
    private readonly InputActionReference _rightThumbstick;

    private UnityEngine.XR.InputDevice _xrLeftDevice;
    private UnityEngine.XR.InputDevice _xrRightDevice;
    private float _nextDeviceCheckTime = 0f;

    /// <summary>
    /// Initializes a new instance of the <see cref="VRTouchFlightInputStrategy"/> class.
    /// Enables the specified OpenXR input action references.
    /// </summary>
    /// <param name="leftStick">OpenXR action reference for the left controller thumbstick (Throttle/Yaw).</param>
    /// <param name="rightStick">OpenXR action reference for the right controller thumbstick (Pitch/Roll).</param>
    public VRTouchFlightInputStrategy(InputActionReference leftStick, InputActionReference rightStick)
    {
        _leftThumbstick = leftStick;
        _rightThumbstick = rightStick;

        if (_leftThumbstick != null && _leftThumbstick.action != null && !_leftThumbstick.action.enabled)
            _leftThumbstick.action.Enable();

        if (_rightThumbstick != null && _rightThumbstick.action != null && !_rightThumbstick.action.enabled)
            _rightThumbstick.action.Enable();
    }

    private void RefreshXRDevicesIfNeeded()
    {
        if (Time.unscaledTime >= _nextDeviceCheckTime && (!_xrLeftDevice.isValid || !_xrRightDevice.isValid))
        {
            _nextDeviceCheckTime = Time.unscaledTime + 2.0f;
            var leftList = new List<UnityEngine.XR.InputDevice>();
            InputDevices.GetDevicesWithCharacteristics(
                InputDeviceCharacteristics.Left | InputDeviceCharacteristics.Controller, leftList);
            if (leftList.Count > 0) _xrLeftDevice = leftList[0];

            var rightList = new List<UnityEngine.XR.InputDevice>();
            InputDevices.GetDevicesWithCharacteristics(
                InputDeviceCharacteristics.Right | InputDeviceCharacteristics.Controller, rightList);
            if (rightList.Count > 0) _xrRightDevice = rightList[0];
        }
    }

    /// <summary>
    /// Checks whether either the left or right Meta Quest Touch controller is tracked and valid.
    /// </summary>
    /// <returns><c>true</c> if at least one VR controller is valid and connected; otherwise, <c>false</c>.</returns>
    public bool IsConnected()
    {
        RefreshXRDevicesIfNeeded();
        return _xrLeftDevice.isValid || _xrRightDevice.isValid;
    }

    /// <summary>
    /// Reads normalized flight axis inputs from VR Touch thumbsticks with automatic fallback to native XR nodes.
    /// </summary>
    /// <returns>A populated <see cref="FlightInputData"/> vector.</returns>
    public FlightInputData ReadFlightInput()
    {
        Vector2 left = Vector2.zero;
        Vector2 right = Vector2.zero;

        // 1. Primary: Read from Input Action References
        if (_leftThumbstick != null && _leftThumbstick.action != null)
        {
            if (!_leftThumbstick.action.enabled) _leftThumbstick.action.Enable();
            left = _leftThumbstick.action.ReadValue<Vector2>();
        }
        if (_rightThumbstick != null && _rightThumbstick.action != null)
        {
            if (!_rightThumbstick.action.enabled) _rightThumbstick.action.Enable();
            right = _rightThumbstick.action.ReadValue<Vector2>();
        }

        // 2. Secondary Fallback: Direct XR Node polling
        if (left == Vector2.zero || right == Vector2.zero)
        {
            RefreshXRDevicesIfNeeded();
            if (left == Vector2.zero && _xrLeftDevice.isValid)
            {
                _xrLeftDevice.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis, out left);
            }
            if (right == Vector2.zero && _xrRightDevice.isValid)
            {
                _xrRightDevice.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis, out right);
            }
        }

        return new FlightInputData
        {
            Throttle = left.y,
            Yaw = left.x,
            Pitch = right.y,
            Roll = right.x
        };
    }
}
