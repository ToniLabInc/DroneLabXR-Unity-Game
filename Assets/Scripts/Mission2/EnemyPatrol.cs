using UnityEngine;

public class EnemyPatrol : MonoBehaviour
{
    [Header("Patrol Route")]
    [Tooltip("Drag your Waypoint objects in here!")]
    public Transform[] waypoints; 
    
    [Header("Flight Settings")]
    public float speed = 5f;
    public float rotationSpeed = 3f;

    private int currentWaypointIndex = 0;

    void Update()
    {
        // Safety check: if you forgot to add waypoints, do nothing!
        if (waypoints.Length == 0) return;

        // Find the current target
        Transform targetWaypoint = waypoints[currentWaypointIndex];

        // 1. FLY FORWARD: Move smoothly towards the target
        transform.position = Vector3.MoveTowards(transform.position, targetWaypoint.position, speed * Time.deltaTime);

        // 2. TURN SMOOTHLY: Make the drone look exactly where it's going
        Vector3 directionToTarget = targetWaypoint.position - transform.position;
        if (directionToTarget != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(directionToTarget);
            // Slerp makes the rotation smooth so the drone doesn't instantly snap its neck
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        // 3. CHECK ARRIVAL: Are we close enough to the target?
        // We use 0.5f instead of 0 because it's hard to hit the exact microscopic center
        if (Vector3.Distance(transform.position, targetWaypoint.position) < 0.5f)
        {
            // Move to the next waypoint! 
            // The "% waypoints.Length" math trick makes it loop back to 0 when it hits the end.
            currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
        }
    }
}