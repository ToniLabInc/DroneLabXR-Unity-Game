using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SwarmManager : MonoBehaviour, ITelemetryProvider
{
    [Header("Swarm Drones")]
    public AutonomousFlightController[] swarmDrones; // Size 3
    
    [Header("Target Sectors")]
    public Transform[] sectors; // Size 3 (A, B, C)

    private int[] assignedSectors = new int[3] { -1, -1, -1 };
    private int completedDrones = 0;
    
    [Header("Emergency System")]
    public int emergencyDroneIndex = 1; // Drone 2
    public float timeUntilEmergency = 5f;
    public float emergencyReactionTime = 10f;
    private float actualReactionTime = 0f;
    private bool emergencyTriggered = false;
    private bool emergencyResolved = false;
    private float penaltyPoints = 0f;
    private bool missionComplete = false;

    // Events for UI
    public System.Action<int> OnEmergencyStarted;
    public System.Action OnSwarmReadyToLaunch;
    public System.Action OnSwarmNotReady;
    public System.Action<int, int> OnSectorUnassigned; // droneIndex, sectorIndex
    public System.Action OnMissionSuccess;
    public System.Action OnMissionFailed;

    private void Start()
    {
        // Tell drones we are in Swarm Mode so they don't auto-grade
        foreach(var drone in swarmDrones)
        {
            if (drone != null)
            {
                drone.isSwarmMode = true;
                drone.OnFlightComplete += HandleDroneFinished;
            }
        }
    }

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

    public enum DroneState { Idle, FlyingToSector, ReachedSector, Scanning, ScanComplete, ReturningToHover, ReachedHover, Landing, Landed, EmergencyRTL }
    public DroneState[] droneStates = new DroneState[3];
    private List<int> activeDrones = new List<int>();

    private bool isLaunched = false;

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

    private bool AllActiveDronesAtLeast(DroneState requiredState)
    {
        if (activeDrones.Count == 0) return false;
        foreach (int i in activeDrones)
        {
            if (droneStates[i] < requiredState) return false;
        }
        return true;
    }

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
            StartCoroutine(EndMissionWithDelay(Mathf.Clamp(100f - penaltyPoints, 0f, 100f), "failed"));
        }
    }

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

    private void HandleDroneFinished(AutonomousFlightController drone)
    {
        completedDrones++;
        CheckMissionComplete();
    }

    private void CheckMissionComplete()
    {
        if (!missionComplete && completedDrones >= 3) // We explicitly wait for all 3 drones to finish
        {
            missionComplete = true;
            Debug.Log("[SwarmManager] All drones have completed their flights.");
            float finalScore = 100f - penaltyPoints;
            Debug.Log($"[SwarmManager] Final Swarm Grade: {finalScore}");

            SessionManager session = FindFirstObjectByType<SessionManager>();
            
            VRHapticFeedback.Success();
            if (OnMissionSuccess != null) OnMissionSuccess.Invoke();
            StartCoroutine(EndMissionWithDelay(finalScore, "completed"));
        }
    }

    private IEnumerator EndMissionWithDelay(float score, string outcome = "completed")
    {
        yield return new WaitForSeconds(5f);
        SessionManager session = FindFirstObjectByType<SessionManager>();
        if (session != null) session.EndSessionAndSubmitGrade(score, outcome);
        else VRScreenFader.FadeOutAndLoadScene("Menu", 0.4f);
    }

    public Dictionary<string, object> GetTelemetryData()
    {
        Dictionary<string, object> data = new Dictionary<string, object>();
        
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
