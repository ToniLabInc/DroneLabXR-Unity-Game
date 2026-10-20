using UnityEngine;

/// <summary>
/// Third Person camera follow script for the Stream Camera.
/// Smoothly follows the drone while keeping a stable, non-rotating view
/// so the dashboard stream stays clear, professional, and nausea-free.
/// </summary>
public class DroneFollow : MonoBehaviour
{
    [Header("Target")]
    /// <summary>Transform of the drone to follow.</summary>
    [Tooltip("Target drone Transform to follow. If unassigned, automatically finds the GameObject tagged 'Player'.")]
    public Transform droneTransform;

    [Header("Camera Positioning")]
    /// <summary>Relative offset vector from the drone origin (X=lateral, Y=vertical, Z=longitudinal).</summary>
    [Tooltip("Where the camera sits relative to the drone (X=Left/Right, Y=Up/Down, Z=Forward/Back)")]
    public Vector3 localOffset = new Vector3(0, 1.5f, -5f);

    [Header("Rotation Settings")]
    /// <summary>If true, locks the camera rotation to prevent disorienting rotations.</summary>
    [Tooltip("If true, camera rotation is locked so it does not rotate or orbit around the drone.")]
    public bool lockRotation = true;

    /// <summary>If true and rotation is locked, matches the initial offset angle with the drone's spawn yaw.</summary>
    [Tooltip("If true when lockRotation is enabled, aligns the fixed offset and camera angle with the drone's starting yaw.")]
    public bool alignWithInitialDroneYaw = true;

    /// <summary>Optional custom world Euler angles when rotation is locked (Vector3.zero auto-aligns toward target).</summary>
    [Tooltip("Optional custom fixed Euler angles when lockRotation is true. Leave at Vector3.zero to automatically look at the drone from the offset.")]
    public Vector3 fixedEulerAngles = Vector3.zero;

    [Header("Smoothing")]
    /// <summary>Positional lerp interpolation speed.</summary>
    [Tooltip("Camera position interpolation speed. Higher values track more tightly; lower values produce cinematic smoothing.")]
    public float followSpeed = 5f;

    /// <summary>Rotational slerp interpolation speed when rotation is unlocked.</summary>
    [Tooltip("Camera rotation interpolation speed used when rotation locking is disabled.")]
    public float rotationSpeed = 3f;

    private Vector3 _worldOffset;
    private Quaternion _fixedRotation;
    private bool _isInitialized = false;

    private void Awake()
    {
        // If attached as a child in the hierarchy (e.g., child of the drone), detach to world root
        // so physics forces, pitch, and roll on the drone do not jitter the camera.
        if (transform.parent != null)
        {
            transform.SetParent(null);
        }
    }

    private void Start()
    {
        EnsureDroneTarget();
        InitializeOffsets();
    }

    private void EnsureDroneTarget()
    {
        if (droneTransform == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                droneTransform = playerObj.transform;
            }
            else if (ServiceLocator.TryGet<DroneController>(out var controller))
            {
                droneTransform = controller.transform;
            }
        }
    }

    /// <summary>
    /// Computes world-space position offsets and rotation targets based on drone heading.
    /// </summary>
    public void InitializeOffsets()
    {
        if (droneTransform != null && alignWithInitialDroneYaw)
        {
            Quaternion initialFlatRotation = Quaternion.Euler(0, droneTransform.eulerAngles.y, 0);
            _worldOffset = initialFlatRotation * localOffset;
        }
        else
        {
            _worldOffset = localOffset;
        }

        if (fixedEulerAngles != Vector3.zero)
        {
            _fixedRotation = Quaternion.Euler(fixedEulerAngles);
        }
        else if (_worldOffset != Vector3.zero)
        {
            _fixedRotation = Quaternion.LookRotation(-_worldOffset, Vector3.up);
        }
        else
        {
            _fixedRotation = transform.rotation;
        }

        if (droneTransform != null)
        {
            Vector3 targetPosition = droneTransform.position + _worldOffset;
            transform.position = targetPosition;
            if (lockRotation)
            {
                transform.rotation = _fixedRotation;
            }
            _isInitialized = true;
        }
    }

    private void LateUpdate()
    {
        if (droneTransform == null)
        {
            EnsureDroneTarget();
            if (droneTransform == null) return;
            if (!_isInitialized)
            {
                InitializeOffsets();
            }
        }

        Vector3 targetPosition;

        if (lockRotation)
        {
            // Position tracks the drone in world space at a fixed offset (no orbiting when drone turns)
            targetPosition = droneTransform.position + _worldOffset;

            // Orientation is strictly locked to prevent disorienting camera spins
            transform.rotation = _fixedRotation;
        }
        else
        {
            // Dynamic yaw-following (orbits behind drone yaw)
            Vector3 droneEuler = droneTransform.eulerAngles;
            Quaternion flatDroneRotation = Quaternion.Euler(0, droneEuler.y, 0);
            targetPosition = droneTransform.position + (flatDroneRotation * localOffset);

            Vector3 directionToDrone = droneTransform.position - transform.position;
            if (directionToDrone != Vector3.zero)
            {
                Quaternion targetRotation = Quaternion.LookRotation(directionToDrone);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
            }
        }

        // Snap immediately on first frame, smooth thereafter
        if (!_isInitialized)
        {
            transform.position = targetPosition;
            _isInitialized = true;
        }
        else
        {
            transform.position = Vector3.Lerp(transform.position, targetPosition, followSpeed * Time.deltaTime);
        }
    }

    private void OnValidate()
    {
        if (Application.isPlaying && droneTransform != null)
        {
            InitializeOffsets();
        }
    }
}
