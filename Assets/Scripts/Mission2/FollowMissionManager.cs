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
    public float outOfRangeGracePeriod = 3f;

    [Tooltip("Seconds the player must stay within range at the end to succeed (Once mode).")]
    public float missionSuccessHoldTime = 2f;

    [Header("Restart Settings")]
    [Tooltip("If true, reloads the entire scene on fail. If false, resets in-place.")]
    public bool reloadSceneOnFail = false;

    [Tooltip("Delay in seconds before the mission restarts after failing.")]
    public float restartDelay = 2f;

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
        if (playerDrone == null || enemyDrone == null)
        {
            Debug.LogError("[FollowMissionManager] Player or Enemy Drone not assigned!", this);
            enabled = false;
            return;
        }

        // Cache the player's starting transform for in-place resets
        _playerStartPos = playerSpawnPoint != null ? playerSpawnPoint.position : playerDrone.position;
        _playerStartRot = playerSpawnPoint != null ? playerSpawnPoint.rotation : playerDrone.rotation;

        StartMission();
    }

    private void Update()
    {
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

        Debug.Log("[FollowMissionManager] Mission started: follow the enemy drone!");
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
        Debug.Log("[FollowMissionManager] Mission SUCCESS!");
        SceneManager.LoadScene(mainMenuSceneName);
    }

    /// <summary>
    /// Call this from anywhere (e.g. PlayerDroneCollision) to fail the mission.
    /// </summary>
    public void TriggerFail(string reason = "Unknown")
    {
        if (State != MissionState.Active) return;

        State = MissionState.Failed;
        Debug.LogWarning($"[FollowMissionManager] Mission FAILED — Reason: {reason}");

        StartCoroutine(RestartAfterDelay());
    }
    // ─────────────────────────────────────────────
    //  Restart
    // ─────────────────────────────────────────────

    private IEnumerator RestartAfterDelay()
    {
        yield return new WaitForSeconds(restartDelay);

        if (reloadSceneOnFail)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
        else
        {
            ResetInPlace();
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
        Debug.Log("B Button Pressed! Loading Main Menu...");
        
        // Optional: If you ever pause your game using Time.timeScale = 0, 
        // you MUST reset it to 1 before loading a new scene, or the menu will be frozen!
        Time.timeScale = 1f; 

        // Load the scene
        SceneManager.LoadScene(mainMenuSceneName);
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
}