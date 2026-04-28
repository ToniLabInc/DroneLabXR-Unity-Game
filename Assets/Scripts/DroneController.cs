using UnityEngine;
using UnityEngine.InputSystem;

public class DroneController : MonoBehaviour
{
    [Header("Drone Physics")]   
    [SerializeField] private float mass = 1.0f;
    // [SerializeField] private float gravity = 9.81f;
    
    [Header("Thrust Settings")]
    [SerializeField] private float maxThrust = 20.0f;
    [SerializeField] private float hoverThrust = 9.81f; // Equals gravity for hovering
    [SerializeField] private float thrustResponseTime = 0.1f;
    
    [Header("Movement Settings")]
    [SerializeField] private float maxTiltAngle = 45.0f;
    [SerializeField] private float tiltResponseTime = 0.05f;
    [SerializeField] private float lateralForceMultiplier = 30.0f;
    
    [Header("Rotation Settings")]
    [SerializeField] private float yawSpeed = 90.0f; // Degrees per second
    [SerializeField] private float yawResponseTime = 0.25f;
    
    [Header("Drag Settings")]
    [SerializeField] private float linearDragCoefficient = 1.0f;
    [SerializeField] private float angularDragCoefficient = 3.0f;
    
    [Header("Input Settings")]
    [SerializeField] private float inputDeadzone = 0.2f;

    [Header("Input Actions (New Input System)")]
    [SerializeField] private InputActionReference throttleAction;
    [SerializeField] private InputActionReference yawAction;
    [SerializeField] private InputActionReference pitchAction;
    [SerializeField] private InputActionReference rollAction;
    
    // Component references
    private Rigidbody rb;
    
    // Input values
    private float throttleInput;
    private float pitchInput;
    private float rollInput;
    private float yawInput;
    
    // Current state
    private float currentThrust;
    private float targetThrust;
    private float thrustVelocity;
    
    private float currentPitchTilt;
    private float targetPitchTilt;
    private float pitchVelocity;
    
    private float currentRollTilt;
    private float targetRollTilt;
    private float rollVelocity;
    
    private float currentYaw;
    private float targetYaw;
    private float yawVelocity;
    
    [HideInInspector] public float currentYRotation; // For camera
    
    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        
        // Configure rigidbody for realistic physics
        rb.mass = mass;
        rb.useGravity = true;
        rb.linearDamping = 0; // We'll handle drag manually
        rb.angularDamping = 0;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        
        // Initialize to hover thrust
        currentThrust = hoverThrust;
        targetThrust = hoverThrust;
        
        currentYRotation = transform.eulerAngles.y;
        
        currentYaw = currentYRotation;
        targetYaw = currentYRotation;
    }

    private void OnEnable()
    {
        if (throttleAction != null)
        {
            throttleAction.action.Enable();
        }

        if (yawAction != null)
        {
            yawAction.action.Enable();
        }

        if (pitchAction != null)
        {
            pitchAction.action.Enable();
        }
        
        if (rollAction != null)
        {
            rollAction.action.Enable();
        }
    }
    
    private void OnDisable()
    {
        if (throttleAction != null)
        {
            throttleAction.action.Disable();
        }
        if (yawAction != null)
        {
            yawAction.action.Disable();
        }
        if (pitchAction != null)
        {
            pitchAction.action.Disable();
        }
        if (rollAction != null)
        {
            rollAction.action.Disable();
        }
    }
    
    private void Update()
    {
        ProcessInput();
    }
    
    private void FixedUpdate()
    {
        ApplyThrust();
        ApplyTiltForces();
        ApplyRotation();
        ApplyDrag();
        UpdateVisualRotation();
    }

    private void ProcessInput()
    {
        throttleInput = throttleAction != null ? throttleAction.action.ReadValue<float>() : 0.0f;
        yawInput = yawAction != null ? yawAction.action.ReadValue<float>() : 0.0f;
        pitchInput = pitchAction != null ? pitchAction.action.ReadValue<float>() : 0.0f;
        rollInput = rollAction != null ? rollAction.action.ReadValue<float>() : 0.0f;

        if (Mathf.Abs(throttleInput) < inputDeadzone)
        {
            throttleInput = 0.0f;
        }
        if (Mathf.Abs(yawInput) < inputDeadzone)
        {
            yawInput = 0.0f;
        }
        if (Mathf.Abs(pitchInput) < inputDeadzone)
        {
            pitchInput = 0.0f;
        }
        if (Mathf.Abs(rollInput) < inputDeadzone)
        {
            rollInput = 0.0f;
        }

        targetThrust = hoverThrust + (throttleInput * (maxThrust - hoverThrust));
        targetPitchTilt = pitchInput * maxTiltAngle; // Negative for intuitive controls
        targetRollTilt = -rollInput * maxTiltAngle;
        targetYaw += yawInput * yawSpeed * Time.deltaTime;
    }

    private void ApplyThrust()
    {
        // Smooth thrust changes
        currentThrust = Mathf.SmoothDamp(currentThrust, targetThrust, ref thrustVelocity, thrustResponseTime);
        
        // Apply thrust in the up direction (world space)
        rb.AddForce(Vector3.up * currentThrust, ForceMode.Acceleration);
    }

    private void ApplyTiltForces()
    {
        // Smooth tilt transitions
        currentPitchTilt = Mathf.SmoothDamp(currentPitchTilt, targetPitchTilt, ref pitchVelocity, tiltResponseTime);
        currentRollTilt = Mathf.SmoothDamp(currentRollTilt, targetRollTilt, ref rollVelocity, tiltResponseTime);
        
        // Apply forces based on tilt (simulating how drones move by tilting)
        if (Mathf.Abs(currentPitchTilt) > 0.1f)
        {
            float pitchForce = currentPitchTilt / maxTiltAngle * lateralForceMultiplier;
            rb.AddRelativeForce(Vector3.forward * pitchForce, ForceMode.Acceleration);
        }
        
        if (Mathf.Abs(currentRollTilt) > 0.1f)
        {
            float rollForce = -currentRollTilt / maxTiltAngle * lateralForceMultiplier;
            rb.AddRelativeForce(Vector3.right * rollForce, ForceMode.Acceleration);
        }
    }

    private void ApplyRotation()
    {
        // Smooth yaw rotation
        currentYaw = Mathf.SmoothDamp(currentYaw, targetYaw, ref yawVelocity, yawResponseTime);
        currentYRotation = currentYaw; // Update public property for camera
    }

    private void ApplyDrag()
    {
        // Apply custom linear drag (air resistance)
        Vector3 dragForce = -rb.linearVelocity * linearDragCoefficient;
        rb.AddForce(dragForce, ForceMode.Acceleration);
        
        // Apply angular drag
        Vector3 angularDrag = -rb.angularVelocity * angularDragCoefficient;
        rb.AddTorque(angularDrag, ForceMode.Acceleration);
    }

    private void UpdateVisualRotation()
    {
        // Update drone's visual rotation to match tilt and yaw
        // Use a combination of physics-based rotation and visual tilt
        Quaternion targetRotation = Quaternion.Euler(currentPitchTilt, currentYaw, currentRollTilt);
        rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRotation, Time.fixedDeltaTime * 20f));
    }

    // Optional: Gizmos for debugging
    private void OnDrawGizmos()
    {
        if (!Application.isPlaying) return;
        
        // Draw thrust vector
        Gizmos.color = Color.yellow;
        Gizmos.DrawRay(transform.position, Vector3.up * currentThrust * 0.1f);
        
        // Draw velocity vector
        Gizmos.color = Color.green;
        if (rb != null)
            Gizmos.DrawRay(transform.position, rb.linearVelocity);
    }
}