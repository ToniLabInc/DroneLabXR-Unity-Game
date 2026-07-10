using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    private Transform myDrone;
    private DroneController droneController;

    private Vector3 velocityCameraFollow;
    private Vector3 behindPosition = new Vector3(0, 2, -4);
    public float angle = 20f; // Default camera angle looking down at drone
    
    void Awake()
    {
        myDrone = GameObject.FindGameObjectWithTag("Player").transform;
        droneController = myDrone.GetComponent<DroneController>();
    }

    void FixedUpdate()
    {
        // Calculate target position behind the drone based on its yaw rotation
        Quaternion droneYawRotation = Quaternion.Euler(0, droneController.currentYRotation, 0);
        Vector3 targetPosition = myDrone.position + droneYawRotation * behindPosition;
        
        // Smoothly follow the drone
        transform.position = Vector3.SmoothDamp(transform.position, 
                                                targetPosition, 
                                                ref velocityCameraFollow,
                                                0.1f);
        
        // Camera looks at drone with angle offset
        transform.rotation = Quaternion.Euler(new Vector3(angle, droneController.currentYRotation, 0));
    }
}