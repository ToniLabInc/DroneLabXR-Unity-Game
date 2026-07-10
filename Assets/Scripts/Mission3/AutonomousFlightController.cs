using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AutonomousFlightController : MonoBehaviour
{
    [Header("Flight Plan")]
    [Tooltip("The waypoints the drone will visit")]
    public List<Transform> flightPath = new List<Transform>();

    [Header("Grading System")]
    [Tooltip("Drag your invisible Trigger Box Colliders here!")]
    public Collider[] targetZones;

    [Header("Settings")]
    public float flightSpeed = 5f;
    public float scanTimePerWaypoint = 2f;

    private bool isFlying = false;
    private int currentWaypointIndex = 0;
    private Coroutine flightCoroutine;

    private Vector3 initialPosition;
    private Quaternion initialRotation;

    public LineRenderer pathLine;

    private void Start()
    {
        initialPosition = transform.position;
        initialRotation = transform.rotation;
    }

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
        }
    }

    public void ExecuteFlightPlan()
    {
        if (flightPath.Count > 0)
        {
            isFlying = true;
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
        while (currentWaypointIndex < flightPath.Count)
        {
            Transform target = flightPath[currentWaypointIndex];

            // Increased threshold from 0.1f to 0.5f to prevent the drone from getting stuck
            // on the outer edge of the waypoint's physical collider.
            while (Vector3.Distance(transform.position, target.position) > 0.5f)
            {
                transform.position = Vector3.MoveTowards(transform.position, target.position, flightSpeed * Time.deltaTime);
                transform.LookAt(target);
                yield return null;
            }

            Debug.Log($"Scanning Waypoint {currentWaypointIndex + 1}...");
            yield return new WaitForSeconds(scanTimePerWaypoint);
            currentWaypointIndex++;
        }

        Debug.Log("Flight Plan Complete! Landing...");
        isFlying = false;

        // --- DYNAMIC GRADING INJECTED HERE ---
        float finalGrade = CalculateGrade();
        Debug.Log($"Mission Complete! Final Grade: {finalGrade}%");

        SessionManager session = FindFirstObjectByType<SessionManager>();
        if (session != null) session.EndSessionAndSubmitGrade(finalGrade);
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
            bool zoneHit = false;

            foreach (Transform waypoint in flightPath)
            {
                // Unity checks if the waypoint is physically inside the invisible box
                if (zone.bounds.Contains(waypoint.position))
                {
                    zoneHit = true;
                    break;
                }
            }

            if (zoneHit)
            {
                Debug.Log("Successfully scanned a target zone!");
            }
            else
            {
                score -= pointsPerZone;
                Debug.LogWarning($"Missed a zone. -{pointsPerZone} points.");
            }
        }

        // 2. Efficiency Check: Don't let them spam waypoints
        if (flightPath.Count > targetZones.Length)
        {
            int extraPoints = flightPath.Count - targetZones.Length;
            score -= (extraPoints * 5f);
            Debug.Log($"Efficiency Penalty: -{extraPoints * 5f} points for messy flight plan.");
        }

        return Mathf.Clamp(Mathf.Round(score), 0f, 100f);
    }

    private void OnCollisionEnter(Collision collision)
    {
        // If we hit our own waypoint marker, ignore it!
        if (collision.gameObject.CompareTag("Waypoint") || flightPath.Contains(collision.transform)) 
            return;

        // If we are flying and hit something else, reset the mission
        if (isFlying)
        {
            Debug.LogWarning($"Drone crashed into {collision.gameObject.name}! Resetting mission.");
            ResetMission();
        }
    }

    public void ResetMission()
    {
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

        if (pathLine != null)
        {
            pathLine.positionCount = 0;
        }

        // Inform MapPlanner to clear mini-waypoints
        MapPlanner mapPlanner = FindFirstObjectByType<MapPlanner>();
        if (mapPlanner != null)
        {
            mapPlanner.ClearMiniWaypoints();
        }

        Debug.Log("Mission reset. Please place new waypoints and try again.");
    }
}
