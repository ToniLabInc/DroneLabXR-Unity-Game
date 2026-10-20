using UnityEngine;

/// <summary>
/// Attach this to the Enemy Drone GameObject.
/// Assign waypoints (Empty Objects) in the Inspector.
/// The drone will fly through each waypoint in order,
/// with optional looping or ping-pong behaviour.
/// </summary>
public class EnemyDroneWaypoint : MonoBehaviour
{
    // ─────────────────────────────────────────────
    //  Inspector fields
    // ─────────────────────────────────────────────

    [Header("Waypoints")]
    [Tooltip("Drag your Empty-Object waypoints here IN ORDER.")]
    public Transform[] waypoints;

    [Header("Movement")]
    [Tooltip("Movement speed in units per second.")]
    public float speed = 8f;

    [Tooltip("How close the drone must get before moving to the next waypoint.")]
    public float waypointReachRadius = 0.5f;

    [Header("Rotation")]
    [Tooltip("How fast the drone rotates to face its target direction.")]
    public float rotationSpeed = 5f;

    [Tooltip("Only rotate on the Y axis (keeps drone level).")]
    public bool lockPitchAndRoll = true;

    [Header("Hover Effect")]
    [Tooltip("Adds a subtle up/down hover bobbing while flying.")]
    public bool enableHover = true;
    [Tooltip("Peak vertical hover displacement (meters) while bobbing.")]
    [Range(0.05f, 0.5f)]
    public float hoverAmplitude = 0.15f;
    [Tooltip("Oscillation speed (cycles per second) of the hover bobbing.")]
    [Range(0.5f, 3.0f)]
    public float hoverFrequency = 1.2f;

    [Header("Route Behaviour")]
    [Tooltip("Determines how the target drone behaves upon reaching the final waypoint.")]
    public RouteMode routeMode = RouteMode.Loop;

    public enum RouteMode
    {
        /// <summary>Stop at the last waypoint.</summary>
        Once,
        /// <summary>Teleport back to waypoint 0 and repeat.</summary>
        Loop,
        /// <summary>Reverse direction at each end.</summary>
        PingPong
    }

    [Header("Debug")]
    [Tooltip("Draw flight path line and waypoint spheres in the Unity Scene View.")]
    public bool drawGizmos = true;
    [Tooltip("Scene view debug gizmo wireframe color.")]
    public Color gizmoColor = Color.cyan;

    // ─────────────────────────────────────────────
    //  Public read-only state (used by MissionManager)
    // ─────────────────────────────────────────────

    /// <summary>Index of the waypoint the drone is currently heading to.</summary>
    public int CurrentWaypointIndex => _currentIndex;

    /// <summary>True once the drone has finished the route (Once mode only).</summary>
    public bool RouteCompleted => _routeCompleted;

    // ─────────────────────────────────────────────
    //  Private
    // ─────────────────────────────────────────────

    private int    _currentIndex   = 0;
    private bool   _routeCompleted = false;
    private bool   _movingForward  = true;
    private float  _hoverOffset    = 0f;

    // ─────────────────────────────────────────────
    //  Unity lifecycle
    // ─────────────────────────────────────────────

    private void Start()
    {
        if (waypoints == null || waypoints.Length == 0)
        {
            Debug.LogError("[EnemyDroneWaypoint] No waypoints assigned!", this);
            enabled = false;
            return;
        }

        SnapToStart();
    }

    [Header("Pause / Staging")]
    [Tooltip("If true, the drone will not move along the route until flight is started.")]
    public bool isPaused = false;

    private void Update()
    {
        if (isPaused || _routeCompleted || waypoints.Length == 0) return;

        MoveTowardsWaypoint();
        ApplyHover();
        RotateTowardsTarget();
        CheckWaypointReached();
    }

    /// <summary>
    /// Pause or unpause waypoint traversal.
    /// </summary>
    public void SetPaused(bool paused)
    {
        isPaused = paused;
    }

    // ─────────────────────────────────────────────
    //  Public reset (called by FollowMissionManager)
    // ─────────────────────────────────────────────

    /// <summary>
    /// Resets the enemy drone to waypoint 0 and restarts the route.
    /// Called automatically by FollowMissionManager on mission restart.
    /// </summary>
    public void ResetRoute()
    {
        _routeCompleted = false;
        _movingForward  = true;
        SnapToStart();
        Debug.Log("[EnemyDroneWaypoint] Route reset to waypoint 0.");
    }

    // ─────────────────────────────────────────────
    //  Movement
    // ─────────────────────────────────────────────

    private void SnapToStart()
    {
        transform.position = waypoints[0].position;
        _currentIndex      = 1 % waypoints.Length;
    }

    private void MoveTowardsWaypoint()
    {
        Vector3 target     = waypoints[_currentIndex].position;
        transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
    }

    private void ApplyHover()
    {
        if (!enableHover) return;

        _hoverOffset = Mathf.Sin(Time.time * hoverFrequency * Mathf.PI * 2f) * hoverAmplitude;
        Vector3 pos  = transform.position;
        pos.y       += _hoverOffset * Time.deltaTime;
        transform.position = pos;
    }

    private void RotateTowardsTarget()
    {
        Vector3 direction = waypoints[_currentIndex].position - transform.position;

        if (direction.sqrMagnitude < 0.001f) return;
        if (lockPitchAndRoll) direction.y = 0f;
        if (direction == Vector3.zero) return;

        Quaternion targetRot  = Quaternion.LookRotation(direction);
        transform.rotation    = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
    }

    // ─────────────────────────────────────────────
    //  Waypoint logic
    // ─────────────────────────────────────────────

    private void CheckWaypointReached()
    {
        float dist = Vector3.Distance(transform.position, waypoints[_currentIndex].position);
        if (dist > waypointReachRadius) return;

        AdvanceWaypoint();
    }

    private void AdvanceWaypoint()
    {
        switch (routeMode)
        {
            case RouteMode.Once:
                if (_currentIndex >= waypoints.Length - 1)
                {
                    _routeCompleted = true;
                    Debug.Log("[EnemyDroneWaypoint] Route completed.");
                }
                else
                {
                    _currentIndex++;
                }
                break;

            case RouteMode.Loop:
                _currentIndex = (_currentIndex + 1) % waypoints.Length;
                break;

            case RouteMode.PingPong:
                if (_movingForward)
                {
                    if (_currentIndex >= waypoints.Length - 1) { _movingForward = false; _currentIndex--; }
                    else _currentIndex++;
                }
                else
                {
                    if (_currentIndex <= 0) { _movingForward = true; _currentIndex++; }
                    else _currentIndex--;
                }
                break;
        }
    }

    // ─────────────────────────────────────────────
    //  Gizmos
    // ─────────────────────────────────────────────

    private void OnDrawGizmos()
    {
        if (!drawGizmos || waypoints == null || waypoints.Length < 2) return;

        Gizmos.color = gizmoColor;

        for (int i = 0; i < waypoints.Length; i++)
        {
            if (waypoints[i] == null) continue;

            Gizmos.DrawWireSphere(waypoints[i].position, waypointReachRadius);

            int nextIndex = (i + 1) % waypoints.Length;
            if (waypoints[nextIndex] != null)
            {
                if (routeMode == RouteMode.Once && i == waypoints.Length - 1) break;
                Gizmos.DrawLine(waypoints[i].position, waypoints[nextIndex].position);
            }
        }
    }
}