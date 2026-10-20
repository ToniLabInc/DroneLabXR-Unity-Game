using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Primary flight dynamics controller for the multirotor UAV simulation.
/// Implements realistic 6-DOF physics including tilt-compensated vertical thrust,
/// aerodynamic linear and angular drag, smooth input filtering, OpenXR haptic motor rumble,
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class DroneController : MonoBehaviour
{
    [Header("Drone Physics")]   
    [Tooltip("Total mass of the drone in kilograms. Configures the Rigidbody mass on startup.")]
    [SerializeField] private float mass = 1.0f;
    
    [Header("Thrust Settings")]
    [Tooltip("Maximum upward vertical thrust acceleration (m/s²) applied at 100% full throttle stick.")]
    [SerializeField] private float maxThrust = 20.0f;
    [Tooltip("Baseline thrust acceleration (m/s²) required to counter gravity (9.81 m/s²) and maintain level hover.")]
    [SerializeField] private float hoverThrust = 9.81f; 
    [Tooltip("SmoothDamp smoothing filter duration (seconds) for throttle transitions to simulate motor spool inertia.")]
    [Range(0.01f, 0.5f)]
    [SerializeField] private float thrustResponseTime = 0.1f;
    
    [Header("Movement Settings")]
    [Tooltip("Maximum allowable pitch and roll tilt angle in degrees.")]
    [Range(10.0f, 60.0f)]
    [SerializeField] private float maxTiltAngle = 45.0f;
    [Tooltip("SmoothDamp filter duration (seconds) for pitch and roll attitude transitions.")]
    [Range(0.01f, 0.3f)]
    [SerializeField] private float tiltResponseTime = 0.05f;
    [Tooltip("Lateral acceleration force multiplier applied in the direction of tilt.")]
    [SerializeField] private float lateralForceMultiplier = 30.0f;
    
    [Header("Rotation Settings")]
    [Tooltip("Maximum yaw angular turn rate in degrees per second.")]
    [SerializeField] private float yawSpeed = 90.0f; 
    [Tooltip("SmoothDamp filter duration (seconds) for yaw angular transitions.")]
    [Range(0.05f, 0.5f)]
    [SerializeField] private float yawResponseTime = 0.25f;
    
    [Header("Drag Settings")]
    [Tooltip("Aerodynamic linear drag coefficient opposing velocity to simulate air resistance.")]
    [SerializeField] private float linearDragCoefficient = 1.0f;
    [Tooltip("Aerodynamic angular drag coefficient dampening rotational inertia.")]
    [SerializeField] private float angularDragCoefficient = 3.0f;
    
    [Header("Input Settings")]
    [Tooltip("Stick deadzone threshold (0.0 to 1.0). Inputs below this radius are clamped to zero to prevent stick drift.")]
    [Range(0.05f, 0.4f)]
    [SerializeField] private float inputDeadzone = 0.2f;

    [Header("VR Controller Inputs")]
    [Tooltip("InputAction reference for Left Controller thumbstick (Throttle Y, Yaw X).")]
    [SerializeField] private InputActionReference leftThumbstick; 
    [Tooltip("InputAction reference for Right Controller thumbstick (Pitch Y, Roll X).")]
    [SerializeField] private InputActionReference rightThumbstick; 
    
    [Header("VR Flight Haptics")]
    /// <summary>Enables subtle continuous motor vibration on the left VR controller proportional to throttle level.</summary>
    [Tooltip("Enable subtle continuous motor rumble in the left hand when throttling up")]
    public bool enableThrottleRumble = true;
    /// <summary>Minimum haptic vibration intensity during hover / low throttle.</summary>
    [Range(0.02f, 0.25f)] public float minRumbleIntensity = 0.05f;
    /// <summary>Maximum haptic vibration intensity under full throttle punch.</summary>
    [Range(0.10f, 0.40f)] public float maxRumbleIntensity = 0.18f;

    [Header("VR Flight Immersion & Comfort")]
    /// <summary>Automatically attaches the diegetic FPV flight instrument HUD in VR.</summary>
    [Tooltip("Automatically attaches the authentic FPV flight instrument HUD in VR")]
    public bool enableFlightHUD = true;

    /// <summary>Automatically attaches the procedural DSP aerodynamic wind rush audio synthesizer.</summary>
    [Tooltip("Automatically attaches aerodynamic wind rush audio")]
    public bool enableWindAudio = true;

    /// <summary>Automatically attaches the dynamic comfort tunneling vignette to prevent motion sickness.</summary>
    [Tooltip("Automatically attaches dynamic comfort tunneling vignette")]
    public bool enableComfortVignette = true;

    private float _lastRumbleTime = 0f;
    private Rigidbody rb;
    
    private float throttleInput, pitchInput, rollInput, yawInput;
    private float currentThrust, targetThrust, thrustVelocity;
    private float currentPitchTilt, targetPitchTilt, pitchVelocity;
    private float currentRollTilt, targetRollTilt, rollVelocity;
    private float currentYaw, targetYaw, yawVelocity;
    
    /// <summary>Current world-space Y heading angle (degrees) of the drone.</summary>
    [HideInInspector] public float currentYRotation; 

    // Public telemetry and audio accessors
    /// <summary>Filtered throttle input value (-1.0 to 1.0).</summary>
    public float ThrottleInput => throttleInput;

    /// <summary>Filtered pitch input value (-1.0 to 1.0).</summary>
    public float PitchInput => pitchInput;

    /// <summary>Filtered roll input value (-1.0 to 1.0).</summary>
    public float RollInput => rollInput;

    /// <summary>Filtered yaw input value (-1.0 to 1.0).</summary>
    public float YawInput => yawInput;

    /// <summary>Current instantaneous upward thrust acceleration in m/s².</summary>
    public float CurrentThrust => currentThrust;

    /// <summary>Target upward thrust acceleration in m/s² demanded by input.</summary>
    public float TargetThrust => targetThrust;

    /// <summary>Maximum achievable upward thrust acceleration in m/s².</summary>
    public float MaxThrust => maxThrust;

    /// <summary>Upward thrust acceleration required to counteract gravity in hover (9.81 m/s²).</summary>
    public float HoverThrust => hoverThrust;

    /// <summary>Normalized current thrust ratio from 0.0 (idle) to 1.0 (max thrust).</summary>
    public float NormalizedThrust => Mathf.Clamp01(currentThrust / Mathf.Max(maxThrust, 0.001f));

    /// <summary>Calculates combined motor load ratio (0.0 to 1.0) blending stick input and active thrust.</summary>
    public float MotorLoadRatio
    {
        get
        {
            float thrustRatio = Mathf.Clamp01(currentThrust / Mathf.Max(maxThrust, 0.001f));
            float stickRatio = Mathf.Clamp01((throttleInput + 1f) * 0.5f);
            return Mathf.Max(thrustRatio, stickRatio);
        }
    } 
    
    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.mass = mass;
        rb.useGravity = true;
        rb.linearDamping = 0; 
        rb.angularDamping = 0;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        
        currentThrust = hoverThrust;
        targetThrust = hoverThrust;
        
        currentYRotation = transform.eulerAngles.y;
        currentYaw = currentYRotation;
        targetYaw = currentYRotation;
    }

    private void Start()
    {
        string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        var afc = GetComponent<AutonomousFlightController>();
        if (sceneName == "Mission3" || (afc != null && !afc.isSwarmMode))
        {
            // Mission 3 is strictly autonomous tactical waypoint navigation.
            // Direct manual thumbstick piloting must remain completely disabled.
            SetFlightEnabled(false);
            enabled = false;
            return;
        }

        if (enableWindAudio && GetComponent<DroneWindAudio>() == null)
        {
            gameObject.AddComponent<DroneWindAudio>();
        }

        bool isManualPilotScene = (sceneName == "Mission1" || sceneName == "Mission2");

        if (enableFlightHUD && isManualPilotScene && GetComponent<VRFlightHUD>() == null)
        {
            gameObject.AddComponent<VRFlightHUD>();
        }

        if (enableComfortVignette && isManualPilotScene && GetComponent<VRComfortVignette>() == null)
        {
            gameObject.AddComponent<VRComfortVignette>();
        }
    }

    private void OnEnable()
    {
        ServiceLocator.Register<DroneController>(this);
        if (leftThumbstick != null) leftThumbstick.action.Enable();
        if (rightThumbstick != null) rightThumbstick.action.Enable();
    }
    
    private void OnDisable()
    {
        ServiceLocator.Unregister<DroneController>();
        if (leftThumbstick != null) leftThumbstick.action.Disable();
        if (rightThumbstick != null) rightThumbstick.action.Disable();
    }
    
    private void Update()
    {
        ProcessInput();
        UpdateThrottleHaptics();
    }
    
    private void FixedUpdate()
    {
        if (!isFlightEnabled) return;
        ApplyThrust();
        ApplyTiltForces();
        ApplyRotation();
        ApplyDrag();
        UpdateVisualRotation();
    }

    [Header("Flight Arming / Staging")]
    /// <summary>Master switch indicating whether flight controls and physics responses are active.</summary>
    [Tooltip("If false, flight controls are locked and the drone remains disarmed/stationary.")]
    public bool isFlightEnabled = true;

    /// <summary>
    /// Arms or disarms the flight controls. When disarmed, all flight inputs and physics velocities are zeroed.
    /// </summary>
    /// <param name="enabled"><c>true</c> to arm flight controls; <c>false</c> to disarm and hold position.</param>
    public void SetFlightEnabled(bool enabled)
    {
        isFlightEnabled = enabled;
        if (!enabled)
        {
            throttleInput = 0f;
            pitchInput = 0f;
            rollInput = 0f;
            yawInput = 0f;
            targetThrust = hoverThrust;
            currentThrust = hoverThrust;
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }
    }

    private IFlightInputStrategy _vrStrategy;

    private void InitializeInputStrategies()
    {
        _vrStrategy = new VRTouchFlightInputStrategy(leftThumbstick, rightThumbstick);
    }

    private void ProcessInput()
    {
        if (!isFlightEnabled)
        {
            throttleInput = 0f;
            pitchInput = 0f;
            rollInput = 0f;
            yawInput = 0f;
            return;
        }

        if (_vrStrategy == null) InitializeInputStrategies();

        // Query VR Touch controller input strategy
        FlightInputData data = _vrStrategy.ReadFlightInput();

        // 3. Apply Deadzone filtering
        throttleInput = Mathf.Abs(data.Throttle) < inputDeadzone ? 0f : data.Throttle;
        yawInput = Mathf.Abs(data.Yaw) < inputDeadzone ? 0f : data.Yaw;
        pitchInput = Mathf.Abs(data.Pitch) < inputDeadzone ? 0f : data.Pitch;
        rollInput = Mathf.Abs(data.Roll) < inputDeadzone ? 0f : data.Roll;

        // Calculate targets
        targetThrust = hoverThrust + (throttleInput * (maxThrust - hoverThrust));
        targetPitchTilt = pitchInput * maxTiltAngle; 
        targetRollTilt = -rollInput * maxTiltAngle;
        targetYaw += yawInput * yawSpeed * Time.deltaTime;
    }

    // --- The rest of the physics methods remain completely untouched ---

    private void ApplyThrust()
    {
        currentThrust = Mathf.SmoothDamp(currentThrust, targetThrust, ref thrustVelocity, thrustResponseTime);

        // Compensate for tilt: when the drone pitches/rolls, the upward
        // component of its thrust shrinks (cos of the tilt angle).
        // Dividing by that cosine keeps the vertical lift constant,
        // so the drone no longer sinks while pitching or rolling.
        float pitchRad = currentPitchTilt * Mathf.Deg2Rad;
        float rollRad  = currentRollTilt  * Mathf.Deg2Rad;
        float tiltCompensation = 1f / Mathf.Max(Mathf.Cos(pitchRad) * Mathf.Cos(rollRad), 0.5f);

        rb.AddForce(Vector3.up * currentThrust * tiltCompensation, ForceMode.Acceleration);
    }

    private void ApplyTiltForces()
    {
        currentPitchTilt = Mathf.SmoothDamp(currentPitchTilt, targetPitchTilt, ref pitchVelocity, tiltResponseTime);
        currentRollTilt = Mathf.SmoothDamp(currentRollTilt, targetRollTilt, ref rollVelocity, tiltResponseTime);
        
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
        currentYaw = Mathf.SmoothDamp(currentYaw, targetYaw, ref yawVelocity, yawResponseTime);
        currentYRotation = currentYaw; 
    }

    private void ApplyDrag()
    {
        Vector3 dragForce = -rb.linearVelocity * linearDragCoefficient;
        rb.AddForce(dragForce, ForceMode.Acceleration);
        
        Vector3 angularDrag = -rb.angularVelocity * angularDragCoefficient;
        rb.AddTorque(angularDrag, ForceMode.Acceleration);
    }

    private void UpdateVisualRotation()
    {
        Quaternion targetRotation = Quaternion.Euler(currentPitchTilt, currentYaw, currentRollTilt);
        rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRotation, Time.fixedDeltaTime * 20f));
    }

    private void OnCollisionEnter(Collision collision)
    {
        float impactForce = collision.relativeVelocity.magnitude;
        float hapticStrength = Mathf.Clamp01(impactForce / 6f);
        if (hapticStrength > 0.08f)
        {
            VRHapticFeedback.TriggerBoth(hapticStrength, 0.10f);
        }
    }

    /// <summary>
    /// Delivers subtle continuous micro-rumble on the left controller proportional to throttle input.
    /// Provides physical motor feedback without interfering with collision or checkpoint haptics.
    private void UpdateThrottleHaptics()
    {
        if (!enableThrottleRumble || !isFlightEnabled) return;

        if (throttleInput > 0.06f)
        {
            float t = Mathf.Clamp01((throttleInput - 0.06f) / 0.94f);
            float intensity = Mathf.Lerp(minRumbleIntensity, maxRumbleIntensity, t);

            if (Time.unscaledTime - _lastRumbleTime >= 0.065f)
            {
                _lastRumbleTime = Time.unscaledTime;
                VRHapticFeedback.TriggerHaptic(false, intensity, 0.075f);
            }
        }
    }
}