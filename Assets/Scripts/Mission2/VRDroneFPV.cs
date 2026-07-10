using UnityEngine;

/// <summary>
/// True VR FPV for Meta Quest 3S.
/// 
/// DESIGN PHILOSOPHY:
/// - Position: Locks 1:1 to the drone. No lerp, no lag. Your head IS the drone.
///   Any position lag in VR causes instant nausea because your inner ear feels stationary
///   while your eyes see delayed movement.
/// - Rotation: Only YAW follows the drone. Pitch and Roll are completely stripped.
///   The drone tilts when flying, but your VR horizon stays perfectly flat.
///   This is the industry-standard anti-nausea technique used in every VR flight sim.
/// - Head tracking: Works naturally on top. You can look around freely.
///   The XR camera adds your real head rotation to the rig's yaw-only base rotation.
/// </summary>
public class VRDroneFPV : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("The drone to follow. If left empty, it will auto-find the player drone.")]
    public Transform droneTransform;

    [Header("FPV Settings")]
    [Tooltip("Height offset above the drone center (so camera sits on top of the drone body)")]
    public float heightOffset = 0.3f;

    [Header("Yaw Smoothing")]
    [Tooltip("How fast the rig's yaw catches up to the drone's yaw. Higher = snappier. 0 = instant.")]
    [Range(0f, 20f)]
    public float yawSmoothSpeed = 0f; // 0 = instant (most immersive for FPV)

    private float _currentYaw;

    private void Awake()
    {
        // Unparent immediately (before physics) to prevent Rigidbody/CharacterController conflicts
        transform.SetParent(null);
        transform.localScale = Vector3.one;

        // Disable XR locomotion — we are controlling movement via the drone, not walking
        foreach (var comp in GetComponents<MonoBehaviour>())
        {
            string typeName = comp.GetType().Name;
            if (typeName.Contains("MoveProvider") ||
                typeName.Contains("TurnProvider") ||
                typeName.Contains("CharacterControllerDriver"))
            {
                comp.enabled = false;
            }
        }

        // Destroy CharacterController to prevent any physics overlap with the drone
        CharacterController cc = GetComponent<CharacterController>();
        if (cc != null) Destroy(cc);
    }

    private void Start()
    {
        // Auto-find the player drone
        if (droneTransform == null)
        {
            DroneController dc = FindFirstObjectByType<DroneController>();
            if (dc != null) droneTransform = dc.transform;
        }

        if (droneTransform == null)
        {
            Debug.LogError("[VRDroneFPV] No drone found! Disabling FPV.");
            enabled = false;
            return;
        }

        // Hide the drone body so it doesn't block the FPV view
        HideDroneMesh();

        // Initialize yaw and snap to starting position
        _currentYaw = droneTransform.eulerAngles.y;
        SnapToPosition();
    }

    private void LateUpdate()
    {
        if (droneTransform == null) return;

        // --- POSITION: Lock 1:1 to the drone. Zero lag. ---
        // In VR, ANY position lag causes nausea. The position must be frame-perfect.
        Vector3 dronePos = droneTransform.position;
        transform.position = new Vector3(dronePos.x, dronePos.y + heightOffset, dronePos.z);

        // --- ROTATION: Yaw only. Strip pitch and roll completely. ---
        float targetYaw = droneTransform.eulerAngles.y;

        if (yawSmoothSpeed <= 0f)
        {
            // Instant yaw — most immersive, feels like your head IS the drone
            _currentYaw = targetYaw;
        }
        else
        {
            // Optional: slight smoothing to soften rapid yaw snaps
            _currentYaw = Mathf.LerpAngle(_currentYaw, targetYaw, yawSmoothSpeed * Time.deltaTime);
        }

        transform.rotation = Quaternion.Euler(0f, _currentYaw, 0f);
    }

    private void SnapToPosition()
    {
        _currentYaw = droneTransform.eulerAngles.y;
        Vector3 dronePos = droneTransform.position;
        transform.position = new Vector3(dronePos.x, dronePos.y + heightOffset, dronePos.z);
        transform.rotation = Quaternion.Euler(0f, _currentYaw, 0f);
    }

    private void HideDroneMesh()
    {
        // Put all drone mesh renderers on a hidden layer, then exclude that layer from our VR camera.
        // We use Layer 31 (unused by default) to avoid conflicts with other systems.
        const int hiddenLayer = 31;

        // Hide all visual parts of the drone
        Renderer[] renderers = droneTransform.GetComponentsInChildren<Renderer>();
        foreach (Renderer r in renderers)
        {
            r.gameObject.layer = hiddenLayer;
        }

        // Tell our VR camera to ignore that layer
        Camera[] myCameras = GetComponentsInChildren<Camera>();
        foreach (Camera cam in myCameras)
        {
            cam.cullingMask &= ~(1 << hiddenLayer);
        }
    }
}
