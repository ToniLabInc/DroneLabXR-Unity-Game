using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

/// <summary>
/// Mission 2 Manager (Follow / Surveillance):
/// Inherits from MissionBase (Template Method Pattern) for unified lifecycle,
/// exit input handling, telemetry reporting, and backend grade submission.
/// </summary>
public class FollowMissionManager : MissionBase
{
    // ─────────────────────────────────────────────
    //  Inspector fields
    // ─────────────────────────────────────────────

    [Header("References")]
    /// <summary>Transform of the pilot-controlled drone.</summary>
    [Tooltip("The player drone Transform.")]
    public Transform playerDrone;

    /// <summary>Transform of the target/enemy drone being pursued.</summary>
    [Tooltip("The enemy drone Transform.")]
    public Transform enemyDrone;

    /// <summary>Waypoint navigation component of the enemy drone.</summary>
    [Tooltip("Optional: the EnemyDroneWaypoint component (used to detect route completion).")]
    public EnemyDroneWaypoint enemyDroneWaypoint;

    [Header("Mission Settings")]
    /// <summary>Maximum allowable pursuit distance (meters) before out-of-range countdown starts.</summary>
    [Tooltip("Maximum allowed distance between player and enemy before the mission fails.")]
    public float maxFollowDistance = 20f;

    /// <summary>Grace period in seconds the player can remain outside the follow envelope before mission failure.</summary>
    [Tooltip("Seconds the player can stay out of range before failing the mission.")]
    public float outOfRangeGracePeriod = 4f;

    /// <summary>Required dwell time (seconds) in range at the final waypoint to confirm mission success.</summary>
    [Tooltip("Seconds the player must stay within range at the end to succeed (Once mode).")]
    public float missionSuccessHoldTime = 2f;

    [Header("Restart Settings")]
    /// <summary>If true, reloads the scene upon failure; if false, resets positions in-place.</summary>
    [Tooltip("If true, reloads the entire scene on fail. If false, resets in-place.")]
    public bool reloadSceneOnFail = true;

    /// <summary>Delay in seconds before reloading or resetting after a failure.</summary>
    [Tooltip("Delay in seconds before the mission restarts after failing.")]
    public float restartDelay = 1.5f;

    /// <summary>Spawn transform for in-place resets (defaults to initial spawn position if unassigned).</summary>
    [Tooltip("Where to teleport the player drone on in-place restart. Leave empty to use the original spawn position.")]
    public Transform playerSpawnPoint;

    [Header("HUD / Feedback")]
    /// <summary>HUD text display for target distance, out-of-range warnings, and completion feedback.</summary>
    [Tooltip("Optional TextMeshPro component to display mission status.")]
    public TMPro.TextMeshProUGUI statusText;
    
    [Header("Mission Launch Delay / Loading Screen")]
    /// <summary>If true, halts simulation until the player confirms ready on the holographic briefing card.</summary>
    [Tooltip("If true, displays a VR holographic briefing and 3-2-1 countdown before enemy drone and flight controls engage.")]
    public bool useLoadingCountdown = true;

    [Header("Grading Settings")]
    /// <summary>Guaranteed base grade percentage for completing the pursuit route.</summary>
    [Tooltip("The guaranteed grade just for finishing the mission")]
    public float baseGrade = 80f;
    
    /// <summary>Maximum bonus score percentage awarded for rapid completion.</summary>
    [Tooltip("The maximum bonus points they can earn for being fast")]
    public float maxTimeBonus = 20f;
    
    /// <summary>Completion time (seconds) required to earn 100% of the speed bonus.</summary>
    [Tooltip("Finish under this time to get the MAX bonus")]
    public float parTimeSeconds = 60f;
    
    /// <summary>Completion time cutoff (seconds) beyond which zero speed bonus is awarded.</summary>
    [Tooltip("Take longer than this time and you get NO bonus")]
    public float maxTimeSeconds = 120f;

    // ─────────────────────────────────────────────
    //  Public state
    // ─────────────────────────────────────────────

    /// <summary>Gets the current operational state of Mission 2.</summary>
    public MissionState State { get; private set; } = MissionState.NotStarted;

    /// <summary>Lifecycle states for Mission 2.</summary>
    public enum MissionState
    {
        /// <summary>Mission staged but waiting for pilot briefing confirmation.</summary>
        NotStarted,
        /// <summary>Active flight surveillance in progress.</summary>
        Active,
        /// <summary>Surveillance route successfully completed.</summary>
        Success,
        /// <summary>Target lost or collision occurred.</summary>
        Failed
    }

    // ─────────────────────────────────────────────
    //  Private fields
    // ─────────────────────────────────────────────

    private float      _outOfRangeTimer  = 0f;
    private float      _successHoldTimer = 0f;
    private bool       _playerWasInRange = true;
    private Vector3    _playerStartPos;
    private Quaternion _playerStartRot;

    // ─────────────────────────────────────────────
    //  Unity lifecycle & Event Subscriptions
    // ─────────────────────────────────────────────

    protected override void Awake()
    {
        base.Awake();
        missionId = 2;
    }

    private void HandleBorderBreach(string reason)
    {
        if (State == MissionState.Active)
        {
            TriggerFail(reason);
        }
    }

    protected override void Start()
    {
        base.Start();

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

            VRMissionBriefing briefing = null;
            if (ServiceLocator.TryGet<VRMissionBriefing>(out var b)) briefing = b;
            else briefing = FindFirstObjectByType<VRMissionBriefing>();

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
            if (!ServiceLocator.TryGet<VRMissionBriefing>(out briefing))
            {
                briefing = FindFirstObjectByType<VRMissionBriefing>();
            }
            yield return null;
        }
        briefing.OnMissionReady += StartMission;
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        MissionEventBus.OnBorderBreach += HandleBorderBreach;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        MissionEventBus.OnBorderBreach -= HandleBorderBreach;
    }

    protected override void Update()
    {
        // 1. Process base exit inputs (B button / Esc / Gamepad East)
        base.Update();

        // 2. Editor shortcut: 'R' key manual restart
        var kb = Keyboard.current;
        if (kb != null && kb.rKey.wasPressedThisFrame)
        {
            TriggerFail("Manual Restart");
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
    //  Mission flow (Template Method Overrides)
    // ─────────────────────────────────────────────

    public override void StartMission()
    {
        base.StartMission();
        State             = MissionState.Active;
        _outOfRangeTimer  = 0f;
        _successHoldTimer = 0f;
        _playerWasInRange = true;
        
        VRHapticFeedback.Click();
        Debug.Log("[FollowMissionManager] Mission started: follow the enemy drone!");
    }

    protected override void OnMissionStarted()
    {
        // Handled in StartMission() above
    }

    private void HandleRangeTracking(bool playerInRange)
    {
        MissionEventBus.PublishTargetProximityChanged(playerInRange);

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
        FinishMission("completed");
    }

    protected override float CalculateFinalGrade()
    {
        float timeTaken = MissionDuration;
        float bonus = 0f;
        if (timeTaken <= parTimeSeconds)
        {
            bonus = maxTimeBonus;
        }
        else if (timeTaken < maxTimeSeconds)
        {
            float timeRange = maxTimeSeconds - parTimeSeconds;
            float timeOverPar = timeTaken - parTimeSeconds;
            float percentageOfBonusLost = timeOverPar / timeRange;
            bonus = maxTimeBonus * (1f - percentageOfBonusLost);
        }

        float finalGrade = Mathf.Clamp(baseGrade + bonus, 0f, 100f);
        Debug.Log($"[FollowMissionManager] SUCCESS! Time: {timeTaken:F1}s | Base: {baseGrade} | Bonus: {bonus:F1} | Final: {finalGrade:F1}%");
        return finalGrade;
    }

    protected override float CalculateAbortGrade()
    {
        return 0f;
    }

    protected override void OnMissionFinished(string outcome, float grade)
    {
        float timeTaken = MissionDuration;
        if (statusText != null)
        {
            statusText.text = $"[OK] TIME: {timeTaken:F1}s - GRADE: {grade:F1}%\nUPLOADING...";
            statusText.color = Color.green;
        }
    }

    protected override void OnMissionAborted()
    {
        State = MissionState.Failed;
        if (statusText != null)
        {
            statusText.text = "ABORTING... SAVING DATA";
            statusText.color = Color.yellow;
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
        MissionEventBus.PublishMissionFailed(2, reason);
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

        if (ServiceLocator.TryGet<ISessionService>(out var sessionService))
        {
            sessionService.EndSessionAndSubmitGrade(0f, "aborted", () =>
            {
                VRScreenFader.FadeOutAndLoadScene(SceneManager.GetActiveScene().buildIndex, 0.4f);
            });
        }
        else
        {
            SessionManager session = FindFirstObjectByType<SessionManager>();
            if (session != null)
            {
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
    }

    public void ResetInPlace()
    {
        playerDrone.position = _playerStartPos;
        playerDrone.rotation = _playerStartRot;

        Rigidbody rb = playerDrone.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity  = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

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

    public override Dictionary<string, object> GetTelemetryData()
    {
        float dist = (playerDrone != null && enemyDrone != null) ? Vector3.Distance(playerDrone.position, enemyDrone.position) : 0f;
        return new Dictionary<string, object>
        {
            { "mission_id", missionId },
            { "state", State.ToString() },
            { "follow_distance", dist },
            { "duration_seconds", MissionDuration },
            { "is_active", isMissionActive }
        };
    }
}