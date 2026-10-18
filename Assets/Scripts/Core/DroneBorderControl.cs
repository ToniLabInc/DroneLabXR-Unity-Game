using UnityEngine;

public class DroneBorderControl : MonoBehaviour
{
    [Header("Respawn Settings")]
    [Tooltip("The position the drone will return to when hitting a border.")]
    public Vector3 respawnPosition = Vector3.zero; 
    
    [Tooltip("The tag assigned to your border objects.")]
    public string borderTag = "WorldBorder";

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
