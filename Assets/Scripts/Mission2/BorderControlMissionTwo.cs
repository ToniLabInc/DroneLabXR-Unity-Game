using UnityEngine;

public class BorderControlMissionTwo : MonoBehaviour
{
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("WorldBorder"))
        {
            // Find the active mission manager
            FollowMissionManager manager = FindFirstObjectByType<FollowMissionManager>();
            
            if (manager != null)
            {
                // Trigger a failure instead of reloading the scene!
                manager.TriggerFail("Drone flew out of bounds!");
            }
            else
            {
                Debug.LogWarning("Hit border, but no FollowMissionManager found!");
            }
        }
    }
}