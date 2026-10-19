using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Template Method Pattern: Defines the invariant execution lifecycle for all DroneLabXR missions
/// (start timing, abort handling, VR controller inputs, telemetry reporting, grade submission).
/// Concrete mission classes override the primitive hooks (OnMissionStarted, CalculateFinalGrade, etc.).
/// </summary>
public abstract class MissionBase : MonoBehaviour, ITelemetryProvider
{
    [Header("Mission Base Settings")]
    /// <summary>Unique numerical identifier for this curriculum mission (1–5).</summary>
    [Tooltip("Unique identifier for this mission (1-5)")]
    public int missionId = 1;

    /// <summary>Scene name to transition to upon mission completion or exit.</summary>
    [Tooltip("Scene name to transition to upon mission completion or exit")]
    public string mainMenuSceneName = "Menu";

    [Header("Input Settings")]
    /// <summary>Input action reference for Menu/Exit button.</summary>
    [Tooltip("Input Action for Menu/Exit button")]
    public InputActionReference menuButton;

    // Mission State
    /// <summary>Gets a value indicating whether this mission is currently running.</summary>
    public bool isMissionActive { get; protected set; }

    /// <summary>Timestamp (seconds) when the mission started.</summary>
    protected float missionStartTime;

    /// <summary>Gets the elapsed time in seconds since the mission started.</summary>
    public float MissionDuration => isMissionActive ? (Time.time - missionStartTime) : 0f;

    // Cached VR Input
    private readonly List<UnityEngine.XR.InputDevice> _cachedVRDevices = new List<UnityEngine.XR.InputDevice>();
    private bool _isVRBButtonPressed = false;

    protected virtual void Awake()
    {
        // Enforce 90 FPS target on Meta Quest 3/3S to minimize motion-to-photon latency
        Application.targetFrameRate = 90;
    }

    protected virtual void Start()
    {
        missionStartTime = Time.time;
    }

    protected virtual void OnEnable()
    {
        if (menuButton != null)
        {
            menuButton.action.Enable();
            menuButton.action.performed += OnMenuButtonPressed;
        }
    }

    protected virtual void OnDisable()
    {
        if (menuButton != null)
        {
            menuButton.action.Disable();
            menuButton.action.performed -= OnMenuButtonPressed;
        }
    }

    private void OnMenuButtonPressed(InputAction.CallbackContext context)
    {
        ExitMission();
    }

    protected virtual void Update()
    {
        CheckExitInput();
    }

    /// <summary>
    /// Checks for universal exit/abort input across VR controllers, gamepads, and keyboard.
    /// </summary>
    protected void CheckExitInput()
    {
        var kb = Keyboard.current;
        var gp = Gamepad.current;
        bool exitRequested = false;

        if (kb != null)
        {
            if (kb.bKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)
                exitRequested = true;
        }

        if (gp != null && gp.buttonEast.wasPressedThisFrame)
        {
            exitRequested = true;
        }

        // VR Right Controller Secondary Button ('B')
        _cachedVRDevices.Clear();
        UnityEngine.XR.InputDevices.GetDevicesWithCharacteristics(
            UnityEngine.XR.InputDeviceCharacteristics.Right | UnityEngine.XR.InputDeviceCharacteristics.Controller,
            _cachedVRDevices);

        if (_cachedVRDevices.Count > 0)
        {
            if (_cachedVRDevices[0].TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton, out bool isPressed) && isPressed)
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
            ExitMission();
        }
    }

    /// <summary>
    /// Starts the active mission, records timing, and fires events.
    /// </summary>
    public virtual void StartMission()
    {
        isMissionActive = true;
        missionStartTime = Time.time;
        MissionEventBus.PublishMissionStarted(missionId);
        Debug.Log($"[MissionBase] Mission {missionId} started at {missionStartTime:F2}s");
        OnMissionStarted();
    }

    /// <summary>
    /// Completes the mission successfully, evaluates grade, and uploads results.
    /// </summary>
    public virtual void FinishMission(string outcome = "completed")
    {
        if (!isMissionActive) return;
        isMissionActive = false;

        float finalGrade = CalculateFinalGrade();
        VRHapticFeedback.Success();
        MissionEventBus.PublishMissionCompleted(missionId, finalGrade);
        OnMissionFinished(outcome, finalGrade);
        SubmitGradeAndExit(finalGrade, outcome);
    }

    /// <summary>
    /// Aborts the mission, handles partial score, and returns to menu.
    /// </summary>
    public virtual void ExitMission()
    {
        VRHapticFeedback.Click();
        Debug.Log($"[MissionBase] Aborting Mission {missionId}...");
        Time.timeScale = 1f;

        isMissionActive = false;
        OnMissionAborted();

        float abortGrade = CalculateAbortGrade();
        SubmitGradeAndExit(abortGrade, "aborted");
    }

    /// <summary>
    /// Submits session outcome and grade, then transitions smoothly to the menu scene.
    /// </summary>
    protected virtual void SubmitGradeAndExit(float grade, string outcome)
    {
        if (ServiceLocator.TryGet<ISessionService>(out var sessionService))
        {
            sessionService.EndSessionAndSubmitGrade(grade, outcome, () =>
            {
                VRScreenFader.FadeOutAndLoadScene(mainMenuSceneName, 0.4f);
            });
        }
        else
        {
            SessionManager session = FindFirstObjectByType<SessionManager>();
            if (session != null)
            {
                session.EndSessionAndSubmitGrade(grade, outcome, () =>
                {
                    VRScreenFader.FadeOutAndLoadScene(mainMenuSceneName, 0.4f);
                });
            }
            else
            {
                VRScreenFader.FadeOutAndLoadScene(mainMenuSceneName, 0.4f);
            }
        }
    }

    // ─────────────────────────────────────────────
    //  Template Method Primitive Hooks
    // ─────────────────────────────────────────────

    /// <summary>
    /// Invoked when the mission starts (e.g. arming drones, starting AI routes).
    /// </summary>
    protected abstract void OnMissionStarted();

    /// <summary>
    /// Calculates the final performance grade (0 - 100%).
    /// </summary>
    protected abstract float CalculateFinalGrade();

    /// <summary>
    /// Calculates the grade when mission is aborted early. Defaults to 0%.
    /// </summary>
    protected virtual float CalculateAbortGrade() => 0f;

    /// <summary>
    /// Optional hook called right before grade submission when finished.
    /// </summary>
    protected virtual void OnMissionFinished(string outcome, float grade)
    {
        // Intentionally empty: Derived mission classes may override to execute custom teardown
    }

    /// <summary>
    /// Optional hook called when mission is aborted.
    /// </summary>
    protected virtual void OnMissionAborted()
    {
        // Intentionally empty: Derived mission classes may override to execute custom abort logic
    }

    /// <summary>
    /// ITelemetryProvider implementation: Provides base mission telemetry dictionary.
    /// Derived classes may override to include additional telemetry parameters.
    /// </summary>
    public virtual Dictionary<string, object> GetTelemetryData()
    {
        return new Dictionary<string, object>
        {
            { "mission_id", missionId },
            { "duration_seconds", MissionDuration },
            { "is_active", isMissionActive }
        };
    }
}
