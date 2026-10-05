using UnityEngine;
using UnityEngine.SceneManagement; // This line is REQUIRED to load scenes!
using UnityEngine.InputSystem;
using System.Collections.Generic;
using UnityEngine.XR;

public class MainMenu : MonoBehaviour
{
    [Header("VR Input Settings (Optional)")]
    [Tooltip("Optional: Action Reference for B button / Exit. If unassigned, OpenXR secondaryButton is detected automatically.")]
    public InputActionReference bButtonAction;

    private UnityEngine.XR.InputDevice _cachedRightController;
    private float _nextDeviceCheckTime = 0f;
    private bool _isVRBButtonPressed = false;

    private void CheckRightController()
    {
        if (!_cachedRightController.isValid && Time.unscaledTime >= _nextDeviceCheckTime)
        {
            _nextDeviceCheckTime = Time.unscaledTime + 2.0f;
            var list = new System.Collections.Generic.List<UnityEngine.XR.InputDevice>();
            UnityEngine.XR.InputDevices.GetDevicesWithCharacteristics(
                UnityEngine.XR.InputDeviceCharacteristics.Right | UnityEngine.XR.InputDeviceCharacteristics.Controller, list);
            if (list.Count > 0) _cachedRightController = list[0];
        }
    }

    private void OnEnable()
    {
        if (bButtonAction != null)
        {
            bButtonAction.action.Enable();
            bButtonAction.action.performed += OnBButtonPressed;
        }
    }

    private void OnDisable()
    {
        if (bButtonAction != null)
        {
            bButtonAction.action.Disable();
            bButtonAction.action.performed -= OnBButtonPressed;
        }
    }

    private void OnBButtonPressed(InputAction.CallbackContext context)
    {
        QuitGame();
    }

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

    public void LoadMission1()
    {
        LoadSceneWithFade("Mission1"); 
    }

    public void LoadMission2()
    {
        LoadSceneWithFade("Mission2");
    }

    public void LoadMission3()
    {
        LoadSceneWithFade("Mission3");
    }

    public void LoadMission4()
    {
        LoadSceneWithFade("Mission4");
    }
    
    public void LoadMission5()
    {
        LoadSceneWithFade("Mission5");
    }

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

    public void QuitGame()
    {
        VRHapticFeedback.Click();
        Debug.Log("[MainMenu] Button B pressed - Quitting Game...");
        VRScreenFader.FadeOutAndQuit(0.4f);
    }
}
