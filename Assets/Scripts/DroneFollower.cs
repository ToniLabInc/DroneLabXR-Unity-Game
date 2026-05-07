using UnityEngine;

public class DroneFollow : MonoBehaviour
{
    [Header("Target")]
    public Transform droneTransform;

    [Header("Camera Positioning")]
    [Tooltip("Where the camera sits relative to the drone (X=Left/Right, Y=Up/Down, Z=Forward/Back)")]
    public Vector3 localOffset = new Vector3(0, 1.5f, -3f); 
    
    [Header("Smoothing")]
    public float followSpeed = 5f;
    public float rotationSpeed = 3f;

    void LateUpdate()
    {
        if (droneTransform == null) return;

        // 1. Get ONLY the Left/Right turn (Yaw) of the drone. 
        // We strip out Pitch and Roll so the VR player never gets dizzy.
        Vector3 droneEuler = droneTransform.eulerAngles;
        Quaternion flatDroneRotation = Quaternion.Euler(0, droneEuler.y, 0);

        // 2. Calculate where the camera should hover (behind the drone, based on the flat rotation)
        Vector3 targetPosition = droneTransform.position + (flatDroneRotation * localOffset);
        
        // 3. Smoothly move the XR Origin to that position
        transform.position = Vector3.Lerp(transform.position, targetPosition, followSpeed * Time.deltaTime);

        // 4. Smoothly rotate the XR Origin so you are always looking in the same direction the drone is flying
        transform.rotation = Quaternion.Slerp(transform.rotation, flatDroneRotation, rotationSpeed * Time.deltaTime);
    }
}