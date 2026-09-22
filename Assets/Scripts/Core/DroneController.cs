using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class DroneController : MonoBehaviour
{
    [Header("Input Mode Switcher")]
    [Tooltip("Check this to start the game in Gamepad Mode instead of VR Mode")]
    public bool useGamepad = false;

    [Header("Drone Physics")]   
    [SerializeField] private float mass = 1.0f;
    
    [Header("Thrust Settings")]
    [SerializeField] private float maxThrust = 20.0f;
    [SerializeField] private float hoverThrust = 9.81f; 
    [SerializeField] private float thrustResponseTime = 0.1f;
    
    [Header("Movement Settings")]
    [SerializeField] private float maxTiltAngle = 45.0f;
    [SerializeField] private float tiltResponseTime = 0.05f;
    [SerializeField] private float lateralForceMultiplier = 30.0f;
    
    [Header("Rotation Settings")]
    [SerializeField] private float yawSpeed = 90.0f; 
    [SerializeField] private float yawResponseTime = 0.25f;
    
    [Header("Drag Settings")]
    [SerializeField] private float linearDragCoefficient = 1.0f;
    [SerializeField] private float angularDragCoefficient = 3.0f;
    
    [Header("Input Settings")]
    [SerializeField] private float inputDeadzone = 0.2f;

    [Header("VR Controller Inputs")]
    [SerializeField] private InputActionReference leftThumbstick; 
    [SerializeField] private InputActionReference rightThumbstick; 
    
    private Rigidbody rb;
    
    private float throttleInput, pitchInput, rollInput, yawInput;
    private float currentThrust, targetThrust, thrustVelocity;
    private float currentPitchTilt, targetPitchTilt, pitchVelocity;
    private float currentRollTilt, targetRollTilt, rollVelocity;
    private float currentYaw, targetYaw, yawVelocity;
    
    [HideInInspector] public float currentYRotation; 
    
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

    private void OnEnable()
    {
        if (leftThumbstick != null) leftThumbstick.action.Enable();
        if (rightThumbstick != null) rightThumbstick.action.Enable();
    }
    
    private void OnDisable()
    {
        if (leftThumbstick != null) leftThumbstick.action.Disable();
        if (rightThumbstick != null) rightThumbstick.action.Disable();
    }
    
    private void Update()
    {
        CheckForInputSwitch();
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

    private Transform xrCameraRigRoot;

    private void LateUpdate()
    {
        // When flying via Gamepad remotely (headset sitting on a desk in the lab),
        // smoothly position the XR camera rig behind the drone so the player has a full 3rd-person chase view!
        if (useGamepad)
        {
            if (xrCameraRigRoot == null && Camera.main != null)
            {
                xrCameraRigRoot = Camera.main.transform.root;
            }

            if (xrCameraRigRoot != null && xrCameraRigRoot != transform)
            {
                Quaternion flatRot = Quaternion.Euler(0, transform.eulerAngles.y, 0);
                Vector3 targetPos = transform.position + (flatRot * new Vector3(0, 1.2f, -3.2f));
                xrCameraRigRoot.position = Vector3.Lerp(xrCameraRigRoot.position, targetPos, Time.deltaTime * 6f);

                Vector3 lookTarget = transform.position + (Vector3.up * 0.3f);
                Vector3 dir = lookTarget - xrCameraRigRoot.position;
                if (dir != Vector3.zero)
                {
                    xrCameraRigRoot.rotation = Quaternion.Slerp(xrCameraRigRoot.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 6f);
                }
            }
        }
    }

    private void CheckForInputSwitch()
    {
        // Auto-switch to Gamepad immediately if any stick or button is touched
        if (Gamepad.current != null)
        {
            if (Gamepad.current.leftStick.ReadValue().sqrMagnitude > 0.05f ||
                Gamepad.current.rightStick.ReadValue().sqrMagnitude > 0.05f ||
                Gamepad.current.buttonSouth.wasPressedThisFrame ||
                Gamepad.current.selectButton.wasPressedThisFrame)
            {
                if (!useGamepad)
                {
                    useGamepad = true;
                    Debug.Log("[DroneController] Gamepad input detected - Switched to Gamepad Control Mode.");
                }
            }
        }

        // Toggle via Keyboard 'G'
        if (Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame)
        {
            useGamepad = !useGamepad;
            Debug.Log("Switched Control Mode. Gamepad Active: " + useGamepad);
        }

        // Toggle via Gamepad 'Select' or 'Share' button
        if (Gamepad.current != null && Gamepad.current.selectButton.wasPressedThisFrame)
        {
            useGamepad = !useGamepad;
            Debug.Log("Switched Control Mode. Gamepad Active: " + useGamepad);
        }
    }

    private void ProcessInput()
    {
        Vector2 leftStick = Vector2.zero;
        Vector2 rightStick = Vector2.zero;

        // 1. Read from Gamepad if active, otherwise read from VR Actions
        if (useGamepad && Gamepad.current != null)
        {
            leftStick = Gamepad.current.leftStick.ReadValue();
            rightStick = Gamepad.current.rightStick.ReadValue();
        }
        else
        {
            leftStick = leftThumbstick != null ? leftThumbstick.action.ReadValue<Vector2>() : Vector2.zero;
            rightStick = rightThumbstick != null ? rightThumbstick.action.ReadValue<Vector2>() : Vector2.zero;
        }

        // 2. Split the Vector2 into our 4 drone inputs
        throttleInput = leftStick.y; // Left Stick Up/Down = Lift
        yawInput = leftStick.x;      // Left Stick Left/Right = Turn
        pitchInput = rightStick.y;   // Right Stick Up/Down = Forward/Back
        rollInput = rightStick.x;    // Right Stick Left/Right = Strafe

        // 3. Apply Deadzone
        if (Mathf.Abs(throttleInput) < inputDeadzone) throttleInput = 0.0f;
        if (Mathf.Abs(yawInput) < inputDeadzone) yawInput = 0.0f;
        if (Mathf.Abs(pitchInput) < inputDeadzone) pitchInput = 0.0f;
        if (Mathf.Abs(rollInput) < inputDeadzone) rollInput = 0.0f;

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
}