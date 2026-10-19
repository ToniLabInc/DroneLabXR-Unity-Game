using UnityEngine;

/// <summary>
/// Enforces flight boundary geofencing and physical environment obstacle collisions.
/// Resets drone physics and position to a safe respawn origin or triggers mission failure (Mission 2).
/// Dispatches border breach events via <see cref="MissionEventBus"/> and delivers emergency haptic alerts.
/// </summary>
public class DroneBorderControl : MonoBehaviour
{
    [Header("Respawn Settings")]
    /// <summary>The world-space position the drone resets to upon breaching borders.</summary>
    [Tooltip("The position the drone will return to when hitting a border.")]
    public Vector3 respawnPosition = Vector3.zero; 
    
    /// <summary>Tag identifying world boundary trigger/collider volumes.</summary>
    [Tooltip("The tag assigned to your border objects.")]
    public string borderTag = "WorldBorder";

    /// <summary>Tag identifying physical environmental obstacles (walls, terrain, buildings).</summary>
    public string environmentTag = "WorldEnvironment";

    private Rigidbody rb;

    void Start()
    {
        // Get the Rigidbody component attached to the drone
        rb = GetComponent<Rigidbody>();
    }
    
    // Use this if your borders are Trigger Colliders (Recommended)
    void OnTriggerEnter(Collider other)
    {
        var afc = GetComponent<AutonomousFlightController>();
        if (afc != null && afc.isSwarmMode) return;

        if (other.CompareTag(borderTag))
        {
            ResetDrone();
        }
    }

    // Use this if your borders are solid physical Colliders
    void OnCollisionEnter(Collision collision)
    {
        var afc = GetComponent<AutonomousFlightController>();
        if (afc != null && afc.isSwarmMode) return;

        if (collision.gameObject.CompareTag(borderTag) || collision.gameObject.CompareTag(environmentTag))
        {
            ResetDrone();
        }
    }

    private void ResetDrone()
    {
        VRHapticFeedback.Emergency();
        MissionEventBus.PublishBorderBreach("Collision with Obstacle / Border");

        // In Mission 2 (Follow Mission), hitting borders or obstacle fails and restarts the entire mission
        FollowMissionManager followMission = Object.FindFirstObjectByType<FollowMissionManager>();
        if (followMission != null && followMission.State == FollowMissionManager.MissionState.Active)
        {
            followMission.TriggerFail("Collision with Obstacle / Border");
            return;
        }

        // 1. Reset Position and Rotation
        transform.position = respawnPosition;
        transform.rotation = Quaternion.identity;

        // 2. Reset Physics (Velocity & Angular Velocity)
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        Debug.Log("Drone hit the border! Resetting to origin.");
    }
}
