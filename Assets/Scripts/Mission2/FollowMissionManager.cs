using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

/// <summary>
/// Attach this to any persistent GameObject (e.g. "MissionManager").
/// Tracks whether the player drone is close enough to the enemy drone.
/// Also handles mission restart on fail (scene reload or in-place reset).
/// </summary>
public class FollowMissionManager : MonoBehaviour
{
    // ─────────────────────────────────────────────
    //  Inspector fields
    // ─────────────────────────────────────────────

    [Header("References")]
    [Tooltip("The player drone Transform.")]
    public Transform playerDrone;

    [Tooltip("The enemy drone Transform.")]
    public Transform enemyDrone;

    [Tooltip("Optional: the EnemyDroneWaypoint component (used to detect route completion).")]
    public EnemyDroneWaypoint enemyDroneWaypoint;

    [Header("Mission Settings")]
    [Tooltip("Maximum allowed distance between player and enemy before the mission fails.")]
    public float maxFollowDistance = 20f;

    [Tooltip("Seconds the player can stay out of range before failing the mission.")]
    public float outOfRangeGracePeriod = 4f;

    [Tooltip("Seconds the player must stay within range at the end to succeed (Once mode).")]
    public float missionSuccessHoldTime = 2f;

    [Header("Restart Settings")]
    [Tooltip("If true, reloads the entire scene on fail. If false, resets in-place.")]
    public bool reloadSceneOnFail = true;

    [Tooltip("Delay in seconds before the mission restarts after failing.")]
    public float restartDelay = 1.5f;

    [Tooltip("Where to teleport the player drone on in-place restart. Leave empty to use the original spawn position.")]
    public Transform playerSpawnPoint;

    [Header("HUD / Feedback")]
    [Tooltip("Optional TextMeshPro component to display mission status.")]
    public TMPro.TextMeshProUGUI statusText;
    
    [Header("Input Settings")]
    [Tooltip("Drag the MenuButton input action here")]
    public InputActionReference menuButton;
    
    [Header("Scene Settings")]
    [Tooltip("Type the EXACT name of your Main Menu scene here")]
    public string mainMenuSceneName = "Menu";
    
    [Header("Mission Launch Delay / Loading Screen")]
    [Tooltip("If true, displays a VR holographic briefing and 3-2-1 countdown before enemy drone and flight controls engage.")]
    public bool useLoadingCountdown = true;

    [Header("Grading Settings")]
    [Tooltip("The guaranteed grade just for finishing the mission")]
    public float baseGrade = 80f;
    
    [Tooltip("The maximum bonus points they can earn for being fast")]
    public float maxTimeBonus = 20f;
    
    [Tooltip("Finish under this time to get the MAX bonus")]
    public float parTimeSeconds = 60f;
    
    [Tooltip("Take longer than this time and you get NO bonus")]
    public float maxTimeSeconds = 120f;
    
    [Header("Autopilot / Automation")]
    [Tooltip("If true, the player drone will automatically chase and shadow the enemy drone.")]
    public bool autoPlayMission = false;

    private Coroutine autopilotCoroutine;
    public bool isAutopilotActive { get; private set; } = false;

    // Secretly track when the mission starts
    private float _missionStartTime;
    
    // ─────────────────────────────────────────────
    //  Public state
    // ─────────────────────────────────────────────

    public MissionState State { get; private set; } = MissionState.NotStarted;

    public enum MissionState
    {
        NotStarted,
        Active,
        Success,
        Failed
    }

    // ─────────────────────────────────────────────
    //  Private
    // ─────────────────────────────────────────────

    private float      _outOfRangeTimer  = 0f;
    private float      _successHoldTimer = 0f;
    private bool       _playerWasInRange = true;
    private Vector3    _playerStartPos;
    private Quaternion _playerStartRot;

    // ─────────────────────────────────────────────
    //  Unity lifecycle
    // ─────────────────────────────────────────────

    private void Start()
    {
        Application.targetFrameRate = 90;

        if (playerDrone == null || enemyDrone == null)
        {
            Debug.LogError("[FollowMissionManager] Player or Enemy Drone not assigned!", this);
            enabled = false;
            return;
        }

        // Auto-assign the enemy drone waypoint component if not set in inspector
        if (enemyDroneWaypoint == null)
        {
            enemyDroneWaypoint = enemyDrone.GetComponent<EnemyDroneWaypoint>();
            if (enemyDroneWaypoint == null)
            {
                Debug.LogWarning("[FollowMissionManager] EnemyDroneWaypoint component missing on enemyDrone!");
            }
        }

        // Cache the player's starting transform for in-place resets
        _playerStartPos = playerSpawnPoint != null ? playerSpawnPoint.position : playerDrone.position;
        _playerStartRot = playerSpawnPoint != null ? playerSpawnPoint.rotation : playerDrone.rotation;

        if (useLoadingCountdown)
        {
            if (enemyDroneWaypoint != null) enemyDroneWaypoint.SetPaused(true);
            if (playerDrone != null)
            {
                DroneController dc = playerDrone.GetComponent<DroneController>();
                if (dc != null) dc.SetFlightEnabled(false);
            }

            VRMissionBriefing briefing = FindFirstObjectByType<VRMissionBriefing>();
            if (briefing != null)
            {
                briefing.OnMissionReady += StartMission;
            }
            else
            {
                StartCoroutine(WaitForBriefingRoutine());
            }
        }
        else
        {
            StartMission();
        }
    }

    private IEnumerator WaitForBriefingRoutine()
    {
        VRMissionBriefing briefing = null;
        while (briefing == null)
        {
            briefing = FindFirstObjectByType<VRMissionBriefing>();
            yield return null;
        }
        briefing.OnMissionReady += StartMission;
    }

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

    private void Update()
    {
        // Exit on 'B' button (Keyboard B/Esc, Gamepad B/buttonEast, VR Controller Right 'B')
        var kb = Keyboard.current;
        var gp = Gamepad.current;

        bool exitPressed = false;
        if (kb != null)
        {
            if (kb.bKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)
                exitPressed = true;
            if (kb.rKey.wasPressedThisFrame)
            {
                TriggerFail("Manual Restart");
                return;
            }

            // Automation shortcuts: 'P' to toggle full Autopilot chase, 'O' / F10 for Instant Auto-Complete
            if (kb.pKey.wasPressedThisFrame)
            {
                ToggleAutopilot();
            }
            if (kb.oKey.wasPressedThisFrame || kb.f10Key.wasPressedThisFrame)
            {
                InstantComplete();
            }
        }

        if (gp != null && gp.buttonEast.wasPressedThisFrame)
        {
            exitPressed = true;
        }

        // VR Right Controller Secondary Button ('B')
        CheckRightController();
        if (_cachedRightController.isValid && _cachedRightController.TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton, out bool isPressed))
        {
            if (isPressed)
            {
                if (!_isVRBButtonPressed)
                {
                    _isVRBButtonPressed = true;
                    exitPressed = true;
                }
            }
            else
            {
                _isVRBButtonPressed = false;
            }
        }

        if (exitPressed)
        {
            ExitMission();
            return;
        }

        if (State != MissionState.Active) return;

        float distance      = Vector3.Distance(playerDrone.position, enemyDrone.position);
        bool  playerInRange = distance <= maxFollowDistance;

        HandleRangeTracking(playerInRange);
        HandleSuccessCondition(playerInRange);
        UpdateHUD(distance, playerInRange);
    }

    // ─────────────────────────────────────────────
    //  Mission flow
    // ─────────────────────────────────────────────

    public void StartMission()
    {
        State             = MissionState.Active;
        _outOfRangeTimer  = 0f;
        _successHoldTimer = 0f;
        _playerWasInRange = true;
        
        _missionStartTime = Time.time;
        VRHapticFeedback.Click();

        Debug.Log("[FollowMissionManager] Mission started: follow the enemy drone!");

        if (autoPlayMission)
        {
            StartAutopilot();
        }
    }

    private void HandleRangeTracking(bool playerInRange)
    {
        if (!playerInRange)
        {
            _outOfRangeTimer += Time.deltaTime;

            if (_playerWasInRange)
            {
                _playerWasInRange = false;
                Debug.LogWarning("[FollowMissionManager] Player left follow range!");
                VRHapticFeedback.Warning();
            }

            if (_outOfRangeTimer >= outOfRangeGracePeriod)
                TriggerFail("Out of range");
        }
        else
        {
            if (!_playerWasInRange)
            {
                _playerWasInRange = true;
                _outOfRangeTimer  = 0f;
                Debug.Log("[FollowMissionManager] Player back in range.");
                VRHapticFeedback.Click();
            }
        }
    }

    private void HandleSuccessCondition(bool playerInRange)
    {
        if (enemyDroneWaypoint != null && enemyDroneWaypoint.RouteCompleted)
        {
            if (playerInRange)
            {
                _successHoldTimer += Time.deltaTime;
                if (_successHoldTimer >= missionSuccessHoldTime)
                    TriggerSuccess();
            }
            else
            {
                _successHoldTimer = 0f;
            }
        }
    }

    private void TriggerSuccess()
    {
        if (State == MissionState.Success) return;

        State = MissionState.Success;
        
        // 1. Calculate total time taken
        float timeTaken = Time.time - _missionStartTime;
        
        // 2. Calculate the Time Bonus
        float bonus = 0f;
        if (timeTaken <= parTimeSeconds)
        {
            bonus = maxTimeBonus; // So fast they get the max!
        }
        else if (timeTaken < maxTimeSeconds)
        {
            // Calculate a partial bonus if they are in the middle
            float timeRange = maxTimeSeconds - parTimeSeconds;
            float timeOverPar = timeTaken - parTimeSeconds;
            
            // Formula: MaxBonus * (1 - (TimeOver / TotalTimeRange))
            float percentageOfBonusLost = timeOverPar / timeRange;
            bonus = maxTimeBonus * (1f - percentageOfBonusLost);
        }
        // If they took longer than maxTimeSeconds, bonus stays 0.

        // 3. Add it all together
        float finalGrade = Mathf.Clamp(baseGrade + bonus, 0f, 100f);

        Debug.Log($"[FollowMissionManager] SUCCESS! Time: {timeTaken:F1}s | Base: {baseGrade} | Bonus: {bonus:F1} | Final: {finalGrade:F1}%");
        
        if (statusText != null)
        {
            statusText.text = $"[OK] TIME: {timeTaken:F1}s - GRADE: {finalGrade:F1}%\nUPLOADING...";
            statusText.color = Color.green;
        }

        // 4. Send to DLXR Backend
        VRHapticFeedback.Success();
        SessionManager session = FindFirstObjectByType<SessionManager>();
        if (session != null)
        {
            session.EndSessionAndSubmitGrade(finalGrade, "completed", () =>
            {
                VRScreenFader.FadeOutAndLoadScene(mainMenuSceneName, 0.4f);
            }); 
        }
        else
        {
            VRScreenFader.FadeOutAndLoadScene(mainMenuSceneName, 0.4f);
        }
    }

    /// <summary>
    /// Call this from anywhere (e.g. PlayerDroneCollision) to fail the mission.
    /// </summary>
    public void TriggerFail(string reason = "Unknown")
    {
        if (State != MissionState.Active) return;

        State = MissionState.Failed;
        VRHapticFeedback.Emergency();
        Debug.LogWarning($"[FollowMissionManager] Mission FAILED — Reason: {reason}");

        if (statusText != null)
        {
            statusText.text = $"[FAILED] {reason.ToUpper()}\nRESTARTING MISSION...";
            statusText.color = Color.red;
        }

        StartCoroutine(RestartAfterDelay());
    }
    // ─────────────────────────────────────────────
    //  Restart
    // ─────────────────────────────────────────────

    private IEnumerator RestartAfterDelay()
    {
        yield return new WaitForSeconds(restartDelay);

        SessionManager session = FindFirstObjectByType<SessionManager>();
        if (session != null)
        {
            // End session cleanly with "aborted" outcome before reloading the scene (KPI4/KPI5)
            session.EndSessionAndSubmitGrade(0f, "aborted", () =>
            {
                VRScreenFader.FadeOutAndLoadScene(SceneManager.GetActiveScene().buildIndex, 0.4f);
            });
        }
        else
        {
            VRScreenFader.FadeOutAndLoadScene(SceneManager.GetActiveScene().buildIndex, 0.4f);
        }
    }

    private void ResetInPlace()
    {
        // Reset player position & rotation
        playerDrone.position = _playerStartPos;
        playerDrone.rotation = _playerStartRot;

        // Kill any leftover velocity on the player's Rigidbody
        Rigidbody rb = playerDrone.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity  = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        // Reset the enemy drone back to waypoint 0
        if (enemyDroneWaypoint != null)
            enemyDroneWaypoint.ResetRoute();

        Debug.Log("[FollowMissionManager] Mission reset in-place.");
        StartMission();
    }

    // ─────────────────────────────────────────────
    //  HUD helpers
    // ─────────────────────────────────────────────

    private void UpdateHUD(float distance, bool playerInRange)
    {
        if (statusText == null) return;
 
        if (!playerInRange)
        {
            float remaining  = outOfRangeGracePeriod - _outOfRangeTimer;
            statusText.text  = $"[!] TARGET LOST — return in {remaining:F1}s";
            statusText.color = Color.red;
        }
        else if (enemyDroneWaypoint != null && enemyDroneWaypoint.RouteCompleted)
        {
            statusText.text  = "[OK] HOLD POSITION…";
            statusText.color = Color.green;
        }
        else
        {
            statusText.text  = $"● FOLLOWING — {distance:F1}m";
            statusText.color = Color.white;
        }
    }

    private void OnEnable()
    {
        if (menuButton != null)
        {
            menuButton.action.Enable();
            menuButton.action.performed += GoToMainMenu; 
        }
    }

    private void OnDisable()
    {
        if (menuButton != null)
        {
            menuButton.action.Disable();
            menuButton.action.performed -= GoToMainMenu; 
        }
    }

    private void GoToMainMenu(InputAction.CallbackContext context)
    {
        ExitMission();
    }

    public void ExitMission()
    {
        VRHapticFeedback.Click();
        Debug.Log("B Button Pressed! Aborting Mission 2...");
        Time.timeScale = 1f; 

        if (statusText != null)
        {
            statusText.text = "ABORTING... SAVING DATA";
            statusText.color = Color.yellow;
        }

        // --- DLXR BACKEND LOGIC ---
        SessionManager session = FindFirstObjectByType<SessionManager>();
        if (session != null)
        {
            // Submit abort to backend, then transition cleanly upon completion
            session.EndSessionAndSubmitGrade(0f, "aborted", () =>
            {
                VRScreenFader.FadeOutAndLoadScene(mainMenuSceneName, 0.4f);
            }); 
        }
        else
        {
            VRScreenFader.FadeOutAndLoadScene(mainMenuSceneName, 0.4f);
        }
    }
    
    // ─────────────────────────────────────────────
    //  Gizmos
    // ─────────────────────────────────────────────

    private void OnDrawGizmosSelected()
    {
        if (enemyDrone == null) return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(enemyDrone.position, maxFollowDistance);
    }

    // ─────────────────────────────────────────────
    //  Mission 2 Automation & Autopilot System
    // ─────────────────────────────────────────────

    public void ToggleAutopilot()
    {
        if (isAutopilotActive) StopAutopilot();
        else StartAutopilot();
    }

    public void StartAutopilot()
    {
        if (isAutopilotActive) return;
        isAutopilotActive = true;
        autopilotCoroutine = StartCoroutine(AutopilotRoutine());
    }

    public void StopAutopilot()
    {
        if (!isAutopilotActive) return;
        isAutopilotActive = false;
        if (autopilotCoroutine != null)
        {
            StopCoroutine(autopilotCoroutine);
            autopilotCoroutine = null;
        }

        if (playerDrone != null)
        {
            var dc = playerDrone.GetComponent<DroneController>();
            if (dc != null) dc.SetFlightEnabled(true);
            var rb = playerDrone.GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = false;
        }

        if (statusText != null) statusText.text = "Autopilot Disengaged. Manual control restored.";
    }

    public void InstantComplete()
    {
        Debug.Log("[FollowMissionManager] Instant Complete requested!");
        if (isAutopilotActive) StopAutopilot();
        TriggerSuccess();
    }

    private IEnumerator AutopilotRoutine()
    {
        Debug.Log("[FollowMissionManager] Mission 2 Autopilot activated: shadowing enemy drone!");
        if (statusText != null) statusText.text = "[AUTOPILOT ACTIVE]\nShadowing target drone...";

        if (playerDrone == null || enemyDrone == null)
        {
            isAutopilotActive = false;
            yield break;
        }

        var dc = playerDrone.GetComponent<DroneController>();
        if (dc != null)
        {
            dc.SetFlightEnabled(false);
        }

        // Switch to 3rd-person chase camera if available
        VRDroneFPV fpv = FindFirstObjectByType<VRDroneFPV>();
        if (fpv != null)
        {
            fpv.perspective = VRDroneFPV.CameraPerspective.ThirdPersonChase;
        }

        var rb = playerDrone.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        while (State == MissionState.Active && enemyDrone != null && playerDrone != null)
        {
            float targetSpeed = enemyDroneWaypoint != null ? enemyDroneWaypoint.speed : 8f;
            float followSpeed = targetSpeed * 1.5f;

            // Maintain smooth 6 meters behind target drone and 1.2m above
            Vector3 desiredPos = enemyDrone.position - enemyDrone.forward * 6f + Vector3.up * 1.2f;

            playerDrone.position = Vector3.MoveTowards(playerDrone.position, desiredPos, followSpeed * Time.deltaTime);

            Vector3 lookTarget = enemyDrone.position - playerDrone.position;
            if (lookTarget.sqrMagnitude > 0.1f)
            {
                Quaternion targetRot = Quaternion.LookRotation(lookTarget);
                playerDrone.rotation = Quaternion.Slerp(playerDrone.rotation, targetRot, 6f * Time.deltaTime);
            }

            yield return null;
        }

        if (rb != null) rb.isKinematic = false;
        isAutopilotActive = false;
    }
}