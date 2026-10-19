using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Orchestrates Mission 5 (Swarm Operations), managing synchronized multi-drone flight phases,
/// mutual exclusive sector assignments, battery emergency events, and grading penalties.
/// </summary>
public class SwarmManager : MissionBase
{
    /// <summary>
    /// Autonomous flight controllers for the swarm drones (size 3).
    /// </summary>
    [Header("Swarm Drones")]
    public AutonomousFlightController[] swarmDrones; // Size 3
    
    /// <summary>
    /// Target sector transforms (Sectors A, B, and C).
    /// </summary>
    [Header("Target Sectors")]
    public Transform[] sectors; // Size 3 (A, B, C)

    /// <summary>
    /// Assigned sector index per drone (-1 if unassigned).
    /// </summary>
    private int[] assignedSectors = new int[3] { -1, -1, -1 };

    /// <summary>
    /// Count of drones that have successfully completed their flight routine.
    /// </summary>
    private int completedDrones = 0;
    
    /// <summary>
    /// Index of the drone chosen for battery critical failure (defaults to drone 1 / index 1).
    /// </summary>
    [Header("Emergency System")]
    public int emergencyDroneIndex = 1; // Drone 2

    /// <summary>
    /// Delay in seconds before triggering the critical battery emergency.
    /// </summary>
    public float timeUntilEmergency = 5f;

    /// <summary>
    /// Window of time in seconds granted to the operator to react before crash.
    /// </summary>
    public float emergencyReactionTime = 10f;

    /// <summary>
    /// Elapsed seconds taken by the operator to resolve the emergency.
    /// </summary>
    private float actualReactionTime = 0f;

    /// <summary>
    /// Indicates whether the emergency sequence has started.
    /// </summary>
    private bool emergencyTriggered = false;

    /// <summary>
    /// Indicates whether the operator recalled the compromised drone in time.
    /// </summary>
    private bool emergencyResolved = false;

    /// <summary>
    /// Accumulated grade penalty points.
    /// </summary>
    private float penaltyPoints = 0f;

    /// <summary>
    /// Flag indicating whether the mission has completed or failed.
    /// </summary>
    private bool missionComplete = false;

    // Events for UI
    /// <summary>
    /// Event invoked when an emergency event starts, passing the drone index.
    /// </summary>
    public System.Action<int> OnEmergencyStarted;

    /// <summary>
    /// Event invoked when all drones are assigned distinct sectors and ready for launch.
    /// </summary>
    public System.Action OnSwarmReadyToLaunch;

    /// <summary>
    /// Event invoked when sector allocations are incomplete.
    /// </summary>
    public System.Action OnSwarmNotReady;

    /// <summary>
    /// Event invoked when a drone loses its assigned sector due to conflict resolution.
    /// </summary>
    public System.Action<int, int> OnSectorUnassigned; // droneIndex, sectorIndex

    /// <summary>
    /// Event invoked when all drones complete their flight phases successfully.
    /// </summary>
    public System.Action OnMissionSuccess;

    /// <summary>
    /// Event invoked when a drone crashes due to unhandled emergency.
    /// </summary>
    public System.Action OnMissionFailed;

    /// <summary>
    /// Sets the mission identifier to 5.
    /// </summary>
    protected override void Awake()
    {
        base.Awake();
        missionId = 5;
    }

    /// <summary>
    /// Subscribes to drone completion events and switches drone controllers into swarm mode.
    /// </summary>
    protected override void Start()
    {
        base.Start();

        // Tell drones we are in Swarm Mode so they don't auto-grade
        foreach(var drone in swarmDrones)
        {
            if (drone != null)
            {
                drone.isSwarmMode = true;
                drone.OnFlightComplete += HandleDroneFinished;
            }
        }

        StartMission();
    }

    /// <summary>
    /// Assigns a target sector to a specific drone with mutual-exclusion conflict resolution.
    /// </summary>
    /// <param name="droneIndex">Index of the drone (0 to 2).</param>
    /// <param name="sectorIndex">Target sector index (0 to 2).</param>
    public void AssignSectorToDrone(int droneIndex, int sectorIndex)
    {
        if (droneIndex < 0 || droneIndex >= 3) return;

        // Mutually Exclusive Logic: If another drone has this sector, unassign it
        for (int i = 0; i < 3; i++)
        {
            if (i != droneIndex && assignedSectors[i] == sectorIndex)
            {
                assignedSectors[i] = -1; // Strip the sector from the other drone
                Debug.Log($"[SwarmManager] Drone {i + 1} lost Sector {sectorIndex} because it was assigned to Drone {droneIndex + 1}.");
                if (OnSectorUnassigned != null) OnSectorUnassigned.Invoke(i, sectorIndex);
            }
        }

        assignedSectors[droneIndex] = sectorIndex;
        Debug.Log($"[SwarmManager] Assigned Drone {droneIndex + 1} to Sector {sectorIndex}");
        CheckIfReadyToLaunch();
    }

    /// <summary>
    /// Validates whether all 3 drones have valid sector assignments and updates UI readiness.
    /// </summary>
    private void CheckIfReadyToLaunch()
    {
        // Check if all 3 drones have a sector
        foreach (int sector in assignedSectors)
        {
            if (sector == -1) 
            {
                if (OnSwarmNotReady != null) OnSwarmNotReady.Invoke();
                return;
            }
        }

        Debug.Log("[SwarmManager] All drones assigned! Ready to launch.");
        if (OnSwarmReadyToLaunch != null) OnSwarmReadyToLaunch.Invoke();
    }

    /// <summary>
    /// Discrete flight execution phases for swarm members.
    /// </summary>
    public enum DroneState
    {
        /// <summary>Drone is stationary on its launch pad.</summary>
        Idle,
        /// <summary>Drone is ascending and navigating toward its sector.</summary>
        FlyingToSector,
        /// <summary>Drone has arrived at its designated sector coordinates.</summary>
        ReachedSector,
        /// <summary>Drone is performing a 360-degree scan rotation.</summary>
        Scanning,
        /// <summary>Drone has finished scanning its designated sector.</summary>
        ScanComplete,
        /// <summary>Drone is returning to hover above its launch pad.</summary>
        ReturningToHover,
        /// <summary>Drone is hovering above its launch pad.</summary>
        ReachedHover,
        /// <summary>Drone is performing descent landing.</summary>
        Landing,
        /// <summary>Drone has successfully landed on its pad.</summary>
        Landed,
        /// <summary>Drone was detached from the swarm pipeline to execute emergency RTL.</summary>
        EmergencyRTL
    }

    /// <summary>
    /// Current state tracking array for each swarm drone.
    /// </summary>
    public DroneState[] droneStates = new DroneState[3];

    /// <summary>
    /// Indices of drones actively participating in the synchronized swarm pipeline.
    /// </summary>
    private List<int> activeDrones = new List<int>();

    /// <summary>
    /// Prevents duplicate swarm launch invocations.
    /// </summary>
    private bool isLaunched = false;

    /// <summary>
    /// Initiates synchronized launch of all assigned swarm drones and starts the emergency timer.
    /// </summary>
    public void LaunchSwarm()
    {
        if (isLaunched)
        {
            Debug.LogWarning("[SwarmManager] Swarm already launched! Ignoring duplicate call.");
            return;
        }
        isLaunched = true;
        activeDrones.Clear();

        for (int i = 0; i < 3; i++)
        {
            if (swarmDrones[i] != null && assignedSectors[i] != -1)
            {
                activeDrones.Add(i);
                droneStates[i] = DroneState.Idle;
                swarmDrones[i].flightPath.Clear();
            }
        }

        StartCoroutine(SwarmPipelineRoutine());
        StartCoroutine(EmergencyRoutine());
    }

    /// <summary>
    /// Checks whether all currently active swarm drones have achieved at least the specified flight state.
    /// </summary>
    /// <param name="requiredState">The minimum state required for all active drones.</param>
    /// <returns>True if every active drone's state is greater than or equal to <paramref name="requiredState"/>.</returns>
    private bool AllActiveDronesAtLeast(DroneState requiredState)
    {
        if (activeDrones.Count == 0) return false;
        foreach (int i in activeDrones)
        {
            if (droneStates[i] < requiredState) return false;
        }
        return true;
    }

    /// <summary>
    /// Coroutine managing the 4-phase synchronized swarm flight lifecycle:
    /// Phase 1 (Fly to Sector), Phase 2 (360-degree Scan), Phase 3 (Return to Hover), and Phase 4 (Synchronized Landing).
    /// </summary>
    /// <returns>IEnumerator for coroutine sequencing.</returns>
    private IEnumerator SwarmPipelineRoutine()
    {
        // PHASE 1: FLY TO SECTOR
        Debug.Log("[SwarmManager] PHASE 1: Flying to sectors...");
        foreach (int i in activeDrones)
        {
            droneStates[i] = DroneState.FlyingToSector;
            Vector3 startPos = swarmDrones[i].transform.position;
            Vector3 ascentPoint = new Vector3(startPos.x, 12.5f, startPos.z);
            Vector3 sectorPoint = new Vector3(sectors[assignedSectors[i]].position.x, 12.5f, sectors[assignedSectors[i]].position.z);
            
            swarmDrones[i].SwarmFlyTo(new Vector3[] { ascentPoint, sectorPoint }, () => {
                if (droneStates[i] != DroneState.EmergencyRTL) droneStates[i] = DroneState.ReachedSector; 
            });
        }
        yield return new WaitUntil(() => AllActiveDronesAtLeast(DroneState.ReachedSector));

        // PHASE 2: 360 SCAN
        Debug.Log("[SwarmManager] PHASE 2: Reached Sectors! Initiating 360 Scan...");
        foreach (int i in activeDrones)
        {
            droneStates[i] = DroneState.Scanning;
            swarmDrones[i].SwarmScan360(() => {
                if (droneStates[i] != DroneState.EmergencyRTL) droneStates[i] = DroneState.ScanComplete;
            });
        }
        yield return new WaitUntil(() => AllActiveDronesAtLeast(DroneState.ScanComplete));

        // PHASE 3: FLY TO HOVER
        Debug.Log("[SwarmManager] PHASE 3: Scan complete! Returning to hover...");
        foreach (int i in activeDrones)
        {
            droneStates[i] = DroneState.ReturningToHover;
            Vector3 startPos = swarmDrones[i].InitialPosition;
            Vector3 hoverPoint = new Vector3(startPos.x, 12.5f, startPos.z);
            
            swarmDrones[i].SwarmFlyTo(new Vector3[] { hoverPoint }, () => {
                if (droneStates[i] != DroneState.EmergencyRTL) droneStates[i] = DroneState.ReachedHover;
            });
        }
        yield return new WaitUntil(() => AllActiveDronesAtLeast(DroneState.ReachedHover));

        // PHASE 4: LAND
        Debug.Log("[SwarmManager] PHASE 4: Swarm in position! Initiating Landing...");
        foreach (int i in activeDrones)
        {
            droneStates[i] = DroneState.Landing;
            Vector3 landPoint = swarmDrones[i].InitialPosition;
            
            swarmDrones[i].SwarmLand(landPoint, () => {
                if (droneStates[i] != DroneState.EmergencyRTL) droneStates[i] = DroneState.Landed;
                HandleDroneFinished(swarmDrones[i]);
            });
        }
        yield return new WaitUntil(() => AllActiveDronesAtLeast(DroneState.Landed));
    }

    /// <summary>
    /// Coroutine timing the battery emergency failure event and penalizing or crashing the drone if ignored.
    /// </summary>
    /// <returns>IEnumerator for coroutine execution.</returns>
    private IEnumerator EmergencyRoutine()
    {
        float timer = 0f;
        while (timer < timeUntilEmergency)
        {
            if (missionComplete) yield break; // Cancel if mission finishes before emergency
            timer += Time.deltaTime;
            yield return null;
        }

        emergencyTriggered = true;
        Debug.LogWarning($"[SwarmManager] EMERGENCY: Drone {emergencyDroneIndex + 1} Battery Critical!");
        VRHapticFeedback.Emergency();
        
        xAPIManager.SendStatement("http://adlnet.gov/expapi/verbs/experienced", "experienced", $"{NetworkConfig.XAPI_ACTIVITY_BASE}/emergency", "Swarm Emergency Triggered");

        if (OnEmergencyStarted != null) OnEmergencyStarted.Invoke(emergencyDroneIndex);

        actualReactionTime = 0f;
        while (!emergencyResolved && actualReactionTime < emergencyReactionTime)
        {
            if (missionComplete) yield break; // Cancel if mission finishes
            actualReactionTime += Time.deltaTime;
            yield return null;
        }

        if (!emergencyResolved && !missionComplete)
        {
            Debug.LogError("[SwarmManager] Emergency ignored! Drone 2 crashes.");
            VRHapticFeedback.Emergency();
            xAPIManager.SendStatement("http://adlnet.gov/expapi/verbs/failed", "failed", $"{NetworkConfig.XAPI_ACTIVITY_BASE}/emergency", "Swarm Emergency Ignored");
            
            penaltyPoints += 35f; // User requested 35% penalty

            // Crash Drone 2
            missionComplete = true;
            var crashedDrone = swarmDrones[emergencyDroneIndex];
            if (crashedDrone != null)
            {
                crashedDrone.StopAllCoroutines();
                Rigidbody rb = crashedDrone.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.isKinematic = false;
                    rb.useGravity = true;
                }
            }

            if (OnMissionFailed != null) OnMissionFailed.Invoke();
            FinishMission("failed");
        }
    }

    /// <summary>
    /// Commands a drone to initiate Return-To-Launch, resolving any active emergency if applicable.
    /// </summary>
    /// <param name="droneIndex">Index of the drone to command.</param>
    public void TriggerRTL(int droneIndex)
    {
        if (emergencyTriggered && !emergencyResolved && droneIndex == emergencyDroneIndex)
        {
            emergencyResolved = true;
            VRHapticFeedback.Success();
            
            // Calculate time penalty based on reaction time (max 15% penalty if they take the full 10s)
            float timePenalty = (actualReactionTime / emergencyReactionTime) * 15f;
            penaltyPoints += timePenalty;
            
            Debug.Log($"[SwarmManager] Drone {droneIndex + 1} DETACHED for Emergency RTL. Reaction: {actualReactionTime:F1}s, Time Penalty: {timePenalty:F1}");
            
            xAPIManager.SendStatement("http://adlnet.gov/expapi/verbs/interacted", "interacted", $"{NetworkConfig.XAPI_ACTIVITY_BASE}/emergency", "Swarm Emergency Resolved");
            
            // Remove from active swarm pool so others don't wait for it
            activeDrones.Remove(droneIndex);
            droneStates[droneIndex] = DroneState.EmergencyRTL;

            StartCoroutine(EmergencyDroneRTLRoutine(droneIndex));
        }
        else if (swarmDrones[droneIndex] != null)
        {
            swarmDrones[droneIndex].ExecuteRTL();
        }
    }

    /// <summary>
    /// Coroutine performing dedicated RTL routing and safe landing for an emergency-recalled drone.
    /// </summary>
    /// <param name="i">Index of the drone.</param>
    /// <returns>IEnumerator for coroutine execution.</returns>
    private IEnumerator EmergencyDroneRTLRoutine(int i)
    {
        Vector3 startPos = swarmDrones[i].InitialPosition;
        Vector3 hoverPoint = new Vector3(startPos.x, 12.5f, startPos.z);
        Vector3 landPoint = startPos;
        
        bool reachedHover = false;
        swarmDrones[i].SwarmFlyTo(new Vector3[] { hoverPoint }, () => { reachedHover = true; });
        yield return new WaitUntil(() => reachedHover);

        bool landed = false;
        swarmDrones[i].SwarmLand(landPoint, () => { landed = true; });
        yield return new WaitUntil(() => landed);

        HandleDroneFinished(swarmDrones[i]);
    }

    /// <summary>
    /// Callback triggered when an individual drone controller finishes landing.
    /// </summary>
    /// <param name="drone">The completed autonomous flight controller.</param>
    private void HandleDroneFinished(AutonomousFlightController drone)
    {
        completedDrones++;
        CheckMissionComplete();
    }

    /// <summary>
    /// Evaluates if all 3 drones have completed landing, finalizing and submitting the mission grade.
    /// </summary>
    private void CheckMissionComplete()
    {
        if (!missionComplete && completedDrones >= 3) // We explicitly wait for all 3 drones to finish
        {
            missionComplete = true;
            Debug.Log("[SwarmManager] All drones have completed their flights.");
            float finalScore = CalculateFinalGrade();
            Debug.Log($"[SwarmManager] Final Swarm Grade: {finalScore}");

            if (OnMissionSuccess != null) OnMissionSuccess.Invoke();
            FinishMission("completed");
        }
    }

    /// <summary>
    /// Per-frame update loop delegating to base mission class.
    /// </summary>
    protected override void Update()
    {
        base.Update();
    }

    /// <summary>
    /// Logs mission startup.
    /// </summary>
    protected override void OnMissionStarted()
    {
        Debug.Log("[SwarmManager] Mission 5 (Swarm Operations) started.");
    }

    /// <summary>
    /// Calculates the final mission score subtracting accumulated emergency and crash penalty points.
    /// </summary>
    /// <returns>Clamped grade between 0 and 100.</returns>
    protected override float CalculateFinalGrade()
    {
        return Mathf.Clamp(100f - penaltyPoints, 0f, 100f);
    }

    /// <summary>
    /// Calculates the grade penalty for premature mission abort.
    /// </summary>
    /// <returns>Clamped score between 0 and 100.</returns>
    protected override float CalculateAbortGrade()
    {
        return Mathf.Clamp(100f - penaltyPoints - 25f, 0f, 100f);
    }

    /// <summary>
    /// Compiles live telemetry metrics including per-drone states, assigned sectors, and emergency flags.
    /// </summary>
    /// <returns>Key-value dictionary of mission telemetry.</returns>
    public override Dictionary<string, object> GetTelemetryData()
    {
        Dictionary<string, object> data = base.GetTelemetryData();
        
        for (int i = 0; i < 3; i++)
        {
            data[$"drone_{i+1}_state"] = droneStates[i].ToString();
            data[$"drone_{i+1}_sector"] = assignedSectors[i].ToString();
        }

        data["emergency_triggered"] = emergencyTriggered.ToString().ToLower();
        data["emergency_resolved"] = emergencyResolved.ToString().ToLower();
        
        return data;
    }
}
