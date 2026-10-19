using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

/// <summary>
/// Universal VR Haptic Feedback system for Meta Quest and OpenXR.
/// Provides tactile physical sensations for collisions, checkpoints, UI clicks, and warnings.
/// </summary>
public static class VRHapticFeedback
{
    /// <summary>Cached left XR controller input devices.</summary>
    private static List<InputDevice> leftControllers = new List<InputDevice>();
    /// <summary>Cached right XR controller input devices.</summary>
    private static List<InputDevice> rightControllers = new List<InputDevice>();
    /// <summary>Timestamp in unscaled seconds of the last controller device query.</summary>
    private static float lastRefreshTime = -10f;

    /// <summary>
    /// Refreshes connected OpenXR controller device lists every 2 seconds if needed.
    /// </summary>
    private static void RefreshDevicesIfNeeded()
    {
        if (Time.unscaledTime - lastRefreshTime > 2f)
        {
            lastRefreshTime = Time.unscaledTime;
            leftControllers.Clear();
            rightControllers.Clear();

            InputDevices.GetDevicesWithCharacteristics(
                InputDeviceCharacteristics.Left | InputDeviceCharacteristics.Controller, 
                leftControllers);

            InputDevices.GetDevicesWithCharacteristics(
                InputDeviceCharacteristics.Right | InputDeviceCharacteristics.Controller, 
                rightControllers);
        }
    }

    /// <summary>
    /// Triggers haptic vibration on a specific controller.
    /// </summary>
    /// <param name="isRightHand">True for right controller, False for left controller.</param>
    /// <param name="amplitude">Vibration strength between 0.0 and 1.0.</param>
    /// <param name="durationSeconds">Duration in seconds (e.g. 0.05 to 0.3s).</param>
    public static void TriggerHaptic(bool isRightHand, float amplitude, float durationSeconds)
    {
        RefreshDevicesIfNeeded();
        var list = isRightHand ? rightControllers : leftControllers;

        for (int i = 0; i < list.Count; i++)
        {
            var device = list[i];
            if (device.isValid && device.TryGetHapticCapabilities(out HapticCapabilities caps) && caps.supportsImpulse)
            {
                device.SendHapticImpulse(0u, Mathf.Clamp01(amplitude), Mathf.Max(0.01f, durationSeconds));
            }
        }
    }

    /// <summary>
    /// Triggers vibration on both left and right controllers simultaneously.
    /// </summary>
    public static void TriggerBoth(float amplitude, float durationSeconds)
    {
        TriggerHaptic(true, amplitude, durationSeconds);
        TriggerHaptic(false, amplitude, durationSeconds);
    }

    /// <summary>
    /// Crisp, subtle tactile click for UI buttons, toggles, or waypoint placement.
    /// </summary>
    public static void Click(bool isRightHand = true)
    {
        TriggerHaptic(isRightHand, 0.25f, 0.03f);
    }

    /// <summary>
    /// Satisfying positive feedback pulse when passing a checkpoint ring or solving an objective.
    /// </summary>
    public static void Success()
    {
        TriggerBoth(0.65f, 0.12f);
    }

    /// <summary>
    /// Cautionary pulse when leaving the mission tracking perimeter or entering a hazard zone.
    /// </summary>
    public static void Warning(bool isRightHand = true)
    {
        TriggerHaptic(isRightHand, 0.45f, 0.10f);
    }

    /// <summary>
    /// Heavy vibration pulse for crashes, critical battery alarms, or mission failures.
    /// </summary>
    public static void Emergency()
    {
        TriggerBoth(0.95f, 0.25f);
    }

    /// <summary>
    /// Gentle wrist buzz when a new chat communication arrives.
    /// </summary>
    public static void WristNotification()
    {
        TriggerHaptic(false, 0.35f, 0.08f); // Left hand wrist watch
    }
}
