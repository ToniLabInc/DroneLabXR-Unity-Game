using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using UnityEngine.XR;

/// <summary>
/// Controller for the main menu hub scene.
/// Manages level selection transitions, VR screen fades, and multi-input quit/back commands
/// across VR controllers, gamepads, and keyboard/mouse.
/// </summary>
public class MainMenu : MonoBehaviour
{
    [Header("VR Input Settings (Optional)")]
    /// <summary>
    /// Optional Input Action Reference for the controller B button or exit action.
    /// If unassigned, OpenXR <see cref="CommonUsages.secondaryButton"/> is detected automatically.
    /// </summary>
    [Tooltip("Optional: Action Reference for B button / Exit. If unassigned, OpenXR secondaryButton is detected automatically.")]
    public InputActionReference bButtonAction;

    private UnityEngine.XR.InputDevice _cachedRightController;
    private float _nextDeviceCheckTime = 0f;
    private bool _isVRBButtonPressed = false;

    /// <summary>
    /// Polls and caches the right XR controller device if not already cached.
    /// </summary>
    private void CheckRightController()
    {
        if (!_cachedRightController.isValid && Time.unscaledTime >= _nextDeviceCheckTime)
        {
            _nextDeviceCheckTime = Time.unscaledTime + 2.0f;
            var list = new List<UnityEngine.XR.InputDevice>();
            UnityEngine.XR.InputDevices.GetDevicesWithCharacteristics(
                UnityEngine.XR.InputDeviceCharacteristics.Right | UnityEngine.XR.InputDeviceCharacteristics.Controller, list);
            if (list.Count > 0) _cachedRightController = list[0];
        }
    }

    /// <summary>
    /// Unity OnEnable callback. Binds the B button input action callback if assigned.
    /// </summary>
    private void OnEnable()
    {
        if (bButtonAction != null)
        {
            bButtonAction.action.Enable();
            bButtonAction.action.performed += OnBButtonPressed;
        }
    }

    /// <summary>
    /// Unity OnDisable callback. Unbinds the B button input action callback if assigned.
    /// </summary>
    private void OnDisable()
    {
        if (bButtonAction != null)
        {
            bButtonAction.action.Disable();
            bButtonAction.action.performed -= OnBButtonPressed;
        }
    }

    /// <summary>
    /// Callback invoked when the B button input action is performed.
    /// </summary>
    /// <param name="context">Action callback context.</param>
    private void OnBButtonPressed(InputAction.CallbackContext context)
    {
        QuitGame();
    }

    /// <summary>
    /// Initiates a smooth screen fade-out and loads the target mission scene.
    /// </summary>
    /// <param name="sceneName">Name of the target scene in Build Settings.</param>
    private void LoadSceneWithFade(string sceneName)
    {
        VRHapticFeedback.Click();
        if (VRScreenFader.Instance != null)
        {
            VRScreenFader.FadeOutAndLoadScene(sceneName, 0.4f);
        }
        else
        {
            SceneManager.LoadScene(sceneName);
        }
    }

    /// <summary>
    /// Loads Mission 1: Basic Drone Flight & Hover Training.
    /// </summary>
    public void LoadMission1()
    {
        LoadSceneWithFade("Mission1"); 
    }

    /// <summary>
    /// Loads Mission 2: Drone Pursuit & Urban Reconnaissance.
    /// </summary>
    public void LoadMission2()
    {
        LoadSceneWithFade("Mission2");
    }

    /// <summary>
    /// Loads Mission 3: Autonomous Waypoint Flight Planning.
    /// </summary>
    public void LoadMission3()
    {
        LoadSceneWithFade("Mission3");
    }

    /// <summary>
    /// Loads Mission 4: Drone Pilot Certification & Theory Exam.
    /// </summary>
    public void LoadMission4()
    {
        LoadSceneWithFade("Mission4");
    }
    
    /// <summary>
    /// Loads Mission 5: Drone Swarm Search & Rescue Operations.
    /// </summary>
    public void LoadMission5()
    {
        LoadSceneWithFade("Mission5");
    }

    /// <summary>
    /// Unity Update callback. Monitors keyboard shortcuts (1-5, Esc/B), gamepad buttons (D-Pad, B),
    /// and VR secondary controller buttons to trigger mission launch or game exit.
    /// </summary>
    private void Update()
    {
        var gamepad = Gamepad.current;
        var kb = Keyboard.current;

        // Number keys 1-5 or Gamepad buttons to select missions remotely
        if ((kb != null && kb.digit1Key.wasPressedThisFrame) || (gamepad != null && gamepad.dpad.up.wasPressedThisFrame)) LoadMission1();
        if ((kb != null && kb.digit2Key.wasPressedThisFrame) || (gamepad != null && gamepad.dpad.right.wasPressedThisFrame)) LoadMission2();
        if ((kb != null && kb.digit3Key.wasPressedThisFrame) || (gamepad != null && gamepad.dpad.down.wasPressedThisFrame)) LoadMission3();
        if ((kb != null && kb.digit4Key.wasPressedThisFrame) || (gamepad != null && gamepad.dpad.left.wasPressedThisFrame)) LoadMission4();
        if ((kb != null && kb.digit5Key.wasPressedThisFrame) || (gamepad != null && gamepad.rightShoulder.wasPressedThisFrame)) LoadMission5();

        // Exit on 'B' button (Keyboard B/Esc, Gamepad B/buttonEast, VR Right Controller B)
        bool exitRequested = false;

        if (kb != null && (kb.bKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
        {
            exitRequested = true;
        }

        if (gamepad != null && (gamepad.buttonEast.wasPressedThisFrame || gamepad.bButton.wasPressedThisFrame))
        {
            exitRequested = true;
        }

        // Check VR Right Controller Secondary Button ('B')
        CheckRightController();
        if (_cachedRightController.isValid && _cachedRightController.TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton, out bool isPressed))
        {
            if (isPressed)
            {
                if (!_isVRBButtonPressed)
                {
                    _isVRBButtonPressed = true;
                    exitRequested = true;
                }
            }
            else
            {
                _isVRBButtonPressed = false;
            }
        }

        if (exitRequested)
        {
            QuitGame();
        }
    }

    /// <summary>
    /// Plays haptic feedback, logs exit event, and initiates smooth fade out before quitting the application or stopping Play Mode.
    /// </summary>
    public void QuitGame()
    {
        VRHapticFeedback.Click();
        Debug.Log("[MainMenu] Button B pressed - Quitting Game...");
        VRScreenFader.FadeOutAndQuit(0.4f);
    }
}
