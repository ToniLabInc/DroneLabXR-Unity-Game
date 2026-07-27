using UnityEngine;

/// <summary>
/// Third Person camera follow script for the Stream Camera.
/// Smoothly follows behind the drone, stripping pitch and roll
/// so the stream view stays stable and professional.
/// </summary>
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

        // Get ONLY the Yaw of the drone — strip Pitch and Roll for a stable stream view
        Vector3 droneEuler = droneTransform.eulerAngles;
        Quaternion flatDroneRotation = Quaternion.Euler(0, droneEuler.y, 0);

        // Calculate where the camera should hover (behind the drone)
        Vector3 targetPosition = droneTransform.position + (flatDroneRotation * localOffset);

        // Smoothly move the camera to that position
        transform.position = Vector3.Lerp(transform.position, targetPosition, followSpeed * Time.deltaTime);

        // Smoothly rotate the camera to ALWAYS look exactly at the drone!
        // This guarantees the camera never "leans forward or backwards" when the drone pitches,
        // while keeping the drone perfectly centered on the dashboard stream.
        Vector3 directionToDrone = droneTransform.position - transform.position;
        if (directionToDrone != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(directionToDrone);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }
    }
}
