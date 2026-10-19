using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using TMPro;

/// <summary>
/// Mission 3 (Autonomous Flight Planning) &amp; Mission 5 (Swarm Operations) drone controller.
/// Executes autonomous waypoint path navigation, 360-degree surveillance scans,
/// Return-To-Launch (RTL) recovery procedures, waypoint efficiency evaluations, and multi-UAV swarm maneuvers.
/// </summary>
public class AutonomousFlightController : MissionBase
{
    [Header("Flight Plan")]
    /// <summary>Sequential list of waypoint transforms defining the autonomous flight route.</summary>
    [Tooltip("The waypoints the drone will visit")]
    public List<Transform> flightPath = new List<Transform>();

    [Header("Grading System")]
    /// <summary>Trigger colliders marking mandatory inspection target zones.</summary>
    [Tooltip("Drag your invisible Trigger Box Colliders here!")]
    public Collider[] targetZones;

    /// <summary>If true, instantiates semi-transparent green visualization cubes around target zones.</summary>
    public bool showZonesInGame = true;

    [Header("Settings")]
    /// <summary>Linear autonomous transit speed in meters per second.</summary>
    public float flightSpeed = 5f;

    /// <summary>Angular yaw rotation speed (degrees per second) during 360-degree area scans.</summary>
    public float scanSpeed = 45f; // degrees per second

    /// <summary>Dwell time (seconds) to hold position and scan at each waypoint (0 for continuous transit).</summary>
    public float scanTimePerWaypoint = 0f; // Set to 0 to fly continuously without pausing

    [Header("Time Grading")]
    /// <summary>Par time threshold (seconds) for full autonomous route execution.</summary>
    public float targetTimeSeconds = 60f;

    /// <summary>Score deduction per second elapsed over target time.</summary>
    public float timePenaltyPerSecond = 1f;

    private bool isFlying = false;
    private bool isReturningToLaunch = false;
    private int currentWaypointIndex = 0;
    private Coroutine flightCoroutine;
    
    [Header("Swarm Control")]
    /// <summary>If true, drone operates under Mission 5 SwarmManager orchestration.</summary>
    public bool isSwarmMode = false;

    /// <summary>Action callback invoked when an autonomous route or swarm maneuver concludes.</summary>
    public System.Action<AutonomousFlightController> OnFlightComplete;

    /// <summary>Gets the drone's initial takeoff pad position.</summary>
    public Vector3 InitialPosition => initialPosition;
    private Vector3 initialPosition;
    private Quaternion initialRotation;

    /// <summary>LineRenderer visualizing the planned flight trajectory between waypoints.</summary>
    public LineRenderer pathLine;

    [Header("UI Feedback")]
    /// <summary>HUD text element displaying autonomous flight status.</summary>
    public TextMeshProUGUI statusText;

    private bool missionComplete = false;

    private DroneController manualController;
    private Transform minimapLabel;

    protected override void Awake()
    {
        base.Awake();
        missionId = 3;
        initialPosition = transform.position;
        initialRotation = transform.rotation;
        manualController = GetComponent<DroneController>();
        if (manualController != null && !isSwarmMode)
        {
            manualController.SetFlightEnabled(false);
            manualController.enabled = false;
        }

        Transform labelTransform = transform.Find("Label");
        if (labelTransform != null) minimapLabel = labelTransform;
    }

    protected override void Start()
    {
        base.Start();

        if (manualController != null && !isSwarmMode)
        {
            manualController.SetFlightEnabled(false);
            manualController.enabled = false;
        }

        if (showZonesInGame && !isSwarmMode)
        {
            CreateZoneVisuals();
        }

        if (!isSwarmMode)
        {
            StartMission();
        }
    }

    protected override void Update()
    {
        if (!isSwarmMode)
        {
            base.Update();
        }
    }

    protected override void OnMissionStarted()
    {
        Debug.Log("[AutonomousFlightController] Mission 3 started.");
    }

    protected override float CalculateFinalGrade()
    {
        return CalculateGrade();
    }

    protected override float CalculateAbortGrade()
    {
        return CalculateGrade() * 0.5f;
    }

    private void LateUpdate()
    {
        // Keep the minimap label perfectly flat so it doesn't disappear when the drone tilts
        if (minimapLabel != null)
        {
            minimapLabel.rotation = Quaternion.Euler(90f, transform.eulerAngles.y - 90f, 0f);
            // Push it 1.5 units directly UP in world space so the drone body never occludes it when pitching forward
            minimapLabel.position = transform.position + Vector3.up * 1.5f;
        }
    }

    private void CreateZoneVisuals()
    {
        if (targetZones == null) return;

        // Create a standard semi-transparent green material
        Material zoneMat = new Material(Shader.Find("Standard"));
        zoneMat.color = new Color(0f, 1f, 0f, 0.3f);
        
        // Configure standard shader for transparency
        zoneMat.SetFloat("_Mode", 3);
        zoneMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        zoneMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        zoneMat.SetInt("_ZWrite", 0);
        zoneMat.DisableKeyword("_ALPHATEST_ON");
        zoneMat.EnableKeyword("_ALPHABLEND_ON");
        zoneMat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        zoneMat.renderQueue = 3000;

        foreach (Collider zone in targetZones)
        {
            if (zone != null)
            {
                GameObject visualCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                visualCube.name = "ZoneVisual_" + zone.gameObject.name;
                
                // Position and scale it to match the zone bounds exactly
                visualCube.transform.position = zone.bounds.center;
                visualCube.transform.localScale = zone.bounds.size;
                
                // Remove the collider so it doesn't block the drone
                Destroy(visualCube.GetComponent<Collider>());
                
                // Apply the transparent material
                Renderer rend = visualCube.GetComponent<Renderer>();
                if (rend != null) rend.material = zoneMat;
            }
        }
    }

    /// <summary>
    /// Adds a waypoint transform to the autonomous flight trajectory, updates the trajectory LineRenderer, and emits an xAPI statement.
    /// </summary>
    /// <param name="newWaypoint">Transform representing the target 3D waypoint coordinate.</param>
    public void AddWaypointToPlan(Transform newWaypoint)
    {
        if (!flightPath.Contains(newWaypoint))
        {
            flightPath.Add(newWaypoint);

            if (pathLine != null)
            {
                pathLine.positionCount = flightPath.Count;
                pathLine.SetPosition(flightPath.Count - 1, newWaypoint.position);
            }
            
            xAPIManager.SendStatement("http://adlnet.gov/expapi/verbs/interacted", "interacted", $"{NetworkConfig.XAPI_ACTIVITY_BASE}/waypoint", "Added Waypoint");
            VRHapticFeedback.Click();
        }
    }

    /// <summary>
    /// Disables manual flight controls and begins autonomous navigation along the planned waypoint route.
    /// </summary>
    public void ExecuteFlightPlan()
    {
        if (flightPath.Count > 0)
        {
            if (manualController != null) manualController.enabled = false;
            
            isFlying = true;
            isReturningToLaunch = false; // Normal flight out
            missionStartTime = Time.time;
            VRHapticFeedback.Click();
            Debug.Log("Taking off! Executing flight plan...");
            if (flightCoroutine != null) StopCoroutine(flightCoroutine);
            flightCoroutine = StartCoroutine(FollowPathRoutine());
        }
        else
        {
            Debug.LogWarning("Cannot execute: No waypoints selected!");
        }
    }

    private IEnumerator FollowPathRoutine()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.useGravity = false;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        while (currentWaypointIndex < flightPath.Count)
        {
            Transform target = flightPath[currentWaypointIndex];

            // Increased threshold from 0.1f to 0.5f to prevent the drone from getting stuck
            // on the outer edge of the waypoint's physical collider.
            while (Vector3.Distance(transform.position, target.position) > 0.5f)
            {
                // Prevent the drone from pitching straight up/down by keeping the look target at the drone's current height
                Vector3 lookTarget = new Vector3(target.position.x, transform.position.y, target.position.z);
                
                if (rb != null)
                {
                    Vector3 nextPos = Vector3.MoveTowards(rb.position, target.position, flightSpeed * Time.fixedDeltaTime);
                    rb.MovePosition(nextPos);
                    
                    if (Vector3.Distance(rb.position, lookTarget) > 0.5f)
                    {
                        Vector3 dir = (lookTarget - rb.position).normalized;
                        if (dir != Vector3.zero) 
                        {
                            Quaternion targetRot = Quaternion.LookRotation(dir);
                            rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRot, 5f * Time.fixedDeltaTime));
                        }
                    }
                }
                else
                {
                    transform.position = Vector3.MoveTowards(transform.position, target.position, flightSpeed * Time.fixedDeltaTime);
                    if (Vector3.Distance(transform.position, lookTarget) > 0.5f)
                    {
                        Vector3 dir = (lookTarget - transform.position).normalized;
                        if (dir != Vector3.zero)
                        {
                            Quaternion targetRot = Quaternion.LookRotation(dir);
                            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 5f * Time.fixedDeltaTime);
                        }
                    }
                }

                // Continuous check: Has the drone entered or reached proximity to any target end zone?
                if (targetZones != null)
                {
                    foreach (Collider zone in targetZones)
                    {
                        if (zone != null)
                        {
                            if (zone.bounds.Contains(transform.position) || Vector3.Distance(transform.position, zone.bounds.center) <= 6.0f)
                            {
                                Debug.Log("[AutonomousFlightController] Reached End Line (FinalScanZone)! Completing Mission 3.");
                                CompleteMissionSuccess();
                                yield break;
                            }
                        }
                    }
                }
                
                yield return new WaitForFixedUpdate();
            }

            VRHapticFeedback.Click();

            if (scanTimePerWaypoint > 0f)
            {
                Debug.Log($"Scanning Waypoint {currentWaypointIndex + 1}...");
                yield return new WaitForSeconds(scanTimePerWaypoint);
            }
            
            currentWaypointIndex++;
        }

        if (isSwarmMode)
        {
            if (isReturningToLaunch)
            {
                Debug.Log("Swarm Drone RTL Complete! Landing safely.");
                VRHapticFeedback.Success();
                isFlying = false;
                if (rb != null) rb.useGravity = true;
                if (OnFlightComplete != null) OnFlightComplete.Invoke(this);
            }
            else
            {
                Debug.Log("Swarm Drone reached sector! Hovering in place.");
                VRHapticFeedback.Click();
                // We do NOT restore gravity or trigger OnFlightComplete here.
                // We want the drone to just sit and hover until RTL is called.
            }
            yield break; 
        }

        Debug.Log("[AutonomousFlightController] Flight Plan Complete! Completing mission at end line.");
        CompleteMissionSuccess();
    }

    /// <summary>
    /// Gracefully completes Mission 3 upon reaching the end line / final scan zone.
    /// Stabilizes the drone, prevents plumetting, keeps manual flight disabled, and submits results.
    /// </summary>
    private void CompleteMissionSuccess()
    {
        if (missionComplete) return;
        missionComplete = true;
        isFlying = false;

        if (flightCoroutine != null)
        {
            StopCoroutine(flightCoroutine);
            flightCoroutine = null;
        }

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.useGravity = false; // Hover stably at end line without falling
        }

        if (manualController != null)
        {
            manualController.SetFlightEnabled(false);
            manualController.enabled = false;
        }

        VRHapticFeedback.Success();
        Debug.Log("[AutonomousFlightController] Drone reached the end line! Mission 3 Complete.");

        if (!isSwarmMode)
        {
            FinishMission("completed");
        }
        else if (OnFlightComplete != null)
        {
            OnFlightComplete.Invoke(this);
        }
    }

    private float CalculateGrade()
    {
        float score = 100f;

        // SAFETY CHECK: If you forgot to add zones, just give them 100%
        if (targetZones == null || targetZones.Length == 0) return 100f;

        // Automatically calculate how much each zone is worth
        float pointsPerZone = 100f / targetZones.Length;

        // 1. Accuracy Check
        foreach (Collider zone in targetZones)
        {
            if (zone == null) continue;
            bool zoneHit = false;

            foreach (Transform waypoint in flightPath)
            {
                if (waypoint != null && (zone.bounds.Contains(waypoint.position) || Vector3.Distance(waypoint.position, zone.bounds.center) <= 8f))
                {
                    zoneHit = true;
                    break;
                }
            }

            if (!zoneHit && (zone.bounds.Contains(transform.position) || Vector3.Distance(transform.position, zone.bounds.center) <= 8f || missionComplete))
            {
                zoneHit = true;
            }

            if (zoneHit)
            {
                Debug.Log("[AutonomousFlightController] Successfully reached target zone!");
            }
            else
            {
                score -= pointsPerZone;
                Debug.LogWarning($"[AutonomousFlightController] Missed target zone. -{pointsPerZone} points.");
            }
        }

        // 2. Efficiency Check: Allow reasonable waypoints for city street navigation
        int allowedWaypoints = Mathf.Max(targetZones.Length + 4, 5);
        if (flightPath.Count > allowedWaypoints)
        {
            int extraPoints = flightPath.Count - allowedWaypoints;
            score -= (extraPoints * 3f);
            Debug.Log($"[AutonomousFlightController] Efficiency Penalty: -{extraPoints * 3f} points for extra waypoints.");
        }

        // 3. Time Penalty Check
        float timeTaken = Time.time - missionStartTime;
        float secondsOver = Mathf.Max(0f, timeTaken - targetTimeSeconds);
        float timePenalty = secondsOver * timePenaltyPerSecond;
        score -= timePenalty;
        Debug.Log($"[AutonomousFlightController] Time taken: {timeTaken:F1}s (Target: {targetTimeSeconds:F1}s). Time Penalty: -{timePenalty:F1} points.");

        return Mathf.Clamp(Mathf.Round(score), 0f, 100f);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (isSwarmMode) return;

        // If we hit our own waypoint marker, ignore it!
        if (collision.gameObject.CompareTag("Waypoint") || flightPath.Contains(collision.transform)) 
            return;

        // If we are flying and hit something else, reset the mission
        if (isFlying)
        {
            Debug.LogWarning($"Drone crashed into {collision.gameObject.name}! Resetting mission.");
            VRHapticFeedback.Emergency();
            xAPIManager.SendStatement("http://adlnet.gov/expapi/verbs/failed", "failed", $"{NetworkConfig.XAPI_ACTIVITY_BASE}/collision", "Drone Collision");
            ResetMission();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (missionComplete) return;

        bool isEndLine = other.gameObject.name.Contains("FinalScanZone") || 
                         other.CompareTag("Finish") ||
                         (targetZones != null && System.Array.Exists(targetZones, z => z != null && z.gameObject == other.gameObject));

        if (isEndLine)
        {
            Debug.Log($"[AutonomousFlightController] Drone entered end line trigger '{other.gameObject.name}'. Mission Complete!");
            CompleteMissionSuccess();
        }
    }

    /// <summary>
    /// Initiates autonomous Return-To-Launch (RTL) fail-safe recovery: ascends to safe ceiling, cruises above pad, and descends to land.
    /// </summary>
    public void ExecuteRTL()
    {
        Debug.Log("Executing Return To Launch (RTL)...");
        VRHapticFeedback.Warning();
        if (flightCoroutine != null) StopCoroutine(flightCoroutine);

        if (manualController != null)
        {
            manualController.SetFlightEnabled(false);
            manualController.enabled = false;
        }

        flightPath.Clear();
        currentWaypointIndex = 0;

        // 1. Ascend to safe altitude at current location
        GameObject rtlAscent = new GameObject("RTLWaypoint_Ascent");
        rtlAscent.transform.position = new Vector3(transform.position.x, 12.5f, transform.position.z);
        AddWaypointToPlan(rtlAscent.transform);

        // 2. Travel to safe altitude directly above launch pad
        GameObject rtlHover = new GameObject("RTLWaypoint_Hover");
        rtlHover.transform.position = new Vector3(initialPosition.x, 12.5f, initialPosition.z);
        AddWaypointToPlan(rtlHover.transform);

        // 3. Descend to launch pad
        GameObject rtlLand = new GameObject("RTLWaypoint_Land");
        rtlLand.transform.position = initialPosition;
        AddWaypointToPlan(rtlLand.transform);

        isFlying = true;
        isReturningToLaunch = true; // We are now heading home
        flightCoroutine = StartCoroutine(FollowPathRoutine());
    }

    /// <summary>
    /// Resets the drone position, clears the waypoint plan, and restores manual flight controls.
    /// </summary>
    public void ResetMission()
    {
        VRHapticFeedback.Click();
        if (flightCoroutine != null)
        {
            StopCoroutine(flightCoroutine);
            flightCoroutine = null;
        }

        isFlying = false;
        currentWaypointIndex = 0;

        // Reset transform to initial state
        transform.position = initialPosition;
        transform.rotation = initialRotation;

        // Clear real waypoints
        foreach (Transform wp in flightPath)
        {
            if (wp != null)
            {
                Destroy(wp.gameObject);
            }
        }
        flightPath.Clear();

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.useGravity = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        // Mission 3 is strictly autonomous; keep manual flight controls disabled
        if (manualController != null)
        {
            manualController.SetFlightEnabled(false);
            manualController.enabled = false;
        }

        if (pathLine != null)
        {
            pathLine.positionCount = 0;
        }

        // Inform MapPlanner to clear mini-waypoints
        if (ServiceLocator.TryGet<MapPlanner>(out var mapPlanner))
        {
            mapPlanner.ClearMiniWaypoints();
        }

        Debug.Log("Mission reset. Please place new waypoints and try again.");
    }

    // --- NEW SYNCHRONIZED SWARM STATE MACHINE METHODS ---

    /// <summary>
    /// Commands the swarm drone to navigate autonomously through an array of 3D path points.
    /// </summary>
    /// <param name="points">Array of target coordinates in sequence.</param>
    /// <param name="onComplete">Callback invoked upon reaching the final coordinate.</param>
    public void SwarmFlyTo(Vector3[] points, System.Action onComplete)
    {
        if (flightCoroutine != null) StopCoroutine(flightCoroutine);
        if (manualController != null) manualController.enabled = false;
        isFlying = true;
        flightCoroutine = StartCoroutine(SwarmFlyRoutine(points, onComplete));
    }

    private IEnumerator SwarmFlyRoutine(Vector3[] points, System.Action onComplete)
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        foreach (Vector3 target in points)
        {
            while (Vector3.Distance(transform.position, target) > 0.5f)
            {
                Vector3 lookTarget = new Vector3(target.x, transform.position.y, target.z);
                Vector3 nextPos = Vector3.MoveTowards(transform.position, target, flightSpeed * Time.fixedDeltaTime);
                
                if (rb != null)
                {
                    rb.MovePosition(nextPos);
                }
                transform.position = nextPos;
                
                if (Vector3.Distance(transform.position, lookTarget) > 0.5f)
                {
                    Vector3 dir = (lookTarget - transform.position).normalized;
                    if (dir != Vector3.zero) 
                    {
                        Quaternion targetRot = Quaternion.LookRotation(dir);
                        Quaternion nextRot = Quaternion.Slerp(transform.rotation, targetRot, 5f * Time.fixedDeltaTime);
                        if (rb != null) rb.MoveRotation(nextRot);
                        transform.rotation = nextRot;
                    }
                }
                yield return new WaitForFixedUpdate();
            }
        }

        if (onComplete != null) onComplete.Invoke();
    }

    /// <summary>
    /// Rotates the drone 360 degrees on the Y axis to perform a situational surveillance scan.
    /// </summary>
    /// <param name="onComplete">Callback invoked when the 360-degree rotation completes.</param>
    public void SwarmScan360(System.Action onComplete)
    {
        if (flightCoroutine != null) StopCoroutine(flightCoroutine);
        flightCoroutine = StartCoroutine(SwarmScanRoutine(onComplete));
    }

    private IEnumerator SwarmScanRoutine(System.Action onComplete)
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        float totalRotation = 0f;
        
        while (totalRotation < 360f)
        {
            float step = scanSpeed * Time.fixedDeltaTime;
            totalRotation += step;

            if (rb != null)
            {
                Quaternion deltaRot = Quaternion.Euler(0, step, 0);
                rb.MoveRotation(rb.rotation * deltaRot);
            }
            else
            {
                transform.Rotate(0, step, 0);
            }
            yield return new WaitForFixedUpdate();
        }

        if (onComplete != null) onComplete.Invoke();
    }

    /// <summary>
    /// Navigates the swarm drone to a designated landing pad coordinate and powers down.
    /// </summary>
    /// <param name="landPoint">World-space coordinate of the landing site.</param>
    /// <param name="onComplete">Callback invoked after landing is complete.</param>
    public void SwarmLand(Vector3 landPoint, System.Action onComplete)
    {
        if (flightCoroutine != null) StopCoroutine(flightCoroutine);
        flightCoroutine = StartCoroutine(SwarmLandRoutine(landPoint, onComplete));
    }

    private IEnumerator SwarmLandRoutine(Vector3 landPoint, System.Action onComplete)
    {
        yield return StartCoroutine(SwarmFlyRoutine(new Vector3[] { landPoint }, null));
        
        isFlying = false;
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.useGravity = true;
        }
        if (manualController != null && isSwarmMode) manualController.enabled = true;
        
        if (onComplete != null) onComplete.Invoke();
    }

    private void OnDrawGizmosSelected()
    {
        if (targetZones == null) return;

        Gizmos.color = new Color(0f, 1f, 0f, 0.3f); // Semi-transparent green
        foreach (Collider zone in targetZones)
        {
            if (zone != null)
            {
                // Draw a solid translucent cube
                Gizmos.DrawCube(zone.bounds.center, zone.bounds.size);
                
                // Draw a solid wireframe border
                Gizmos.color = Color.green;
                Gizmos.DrawWireCube(zone.bounds.center, zone.bounds.size);
                
                // Reset color for the next zone in the array
                Gizmos.color = new Color(0f, 1f, 0f, 0.3f);
            }
        }
    }

    public override Dictionary<string, object> GetTelemetryData()
    {
        Dictionary<string, object> data = base.GetTelemetryData();
        
        if (flightPath != null)
        {
            data["waypoints_added"] = flightPath.Count;
        }

        if (targetZones != null && targetZones.Length > 0 && targetZones[targetZones.Length - 1] != null)
        {
            float dist = Vector3.Distance(transform.position, targetZones[targetZones.Length - 1].bounds.center);
            data["distance_from_final"] = dist.ToString("F2");
        }
        else if (flightPath != null && flightPath.Count > 0)
        {
            float dist = Vector3.Distance(transform.position, flightPath[flightPath.Count - 1].position);
            data["distance_from_final"] = dist.ToString("F2");
        }
        
        return data;
    }
}
