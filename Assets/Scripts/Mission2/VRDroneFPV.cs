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

    [Header("Comfort Settings (Vignette)")]
    [Tooltip("If true, a black shadow fades in around the edges when moving fast.")]
    public bool useVignette = false;
    public float maxVignetteIntensity = 0.8f;

    private float _currentYaw;
    private UnityEngine.UI.RawImage _vignetteImage;
    private Rigidbody _droneRb;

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

        // Setup Vignette
        _droneRb = droneTransform.GetComponent<Rigidbody>();
        if (useVignette) SetupVignette();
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

        // --- VIGNETTE UPDATE ---
        if (useVignette && _droneRb != null && _vignetteImage != null)
        {
            float speed = _droneRb.linearVelocity.magnitude;
            float angularSpeed = _droneRb.angularVelocity.magnitude;

            // Trigger vignette if moving faster than 3 m/s, maxes out at 10 m/s
            float speedIntensity = Mathf.InverseLerp(3f, 10f, speed);
            // Trigger vignette if turning faster than 0.5 rad/s, maxes out at 2 rad/s
            float turnIntensity = Mathf.InverseLerp(0.5f, 2.0f, angularSpeed);

            float targetAlpha = Mathf.Clamp01(Mathf.Max(speedIntensity, turnIntensity)) * maxVignetteIntensity;

            float currentAlpha = _vignetteImage.color.a;
            currentAlpha = Mathf.Lerp(currentAlpha, targetAlpha, Time.deltaTime * 3f); // Smooth fade
            
            _vignetteImage.color = new Color(0, 0, 0, currentAlpha);
        }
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

    private void SetupVignette()
    {
        // 1. Create a Canvas right in front of the camera
        GameObject canvasObj = new GameObject("VignetteCanvas");
        canvasObj.transform.SetParent(transform);
        canvasObj.transform.localPosition = new Vector3(0, 0, 0.4f);
        canvasObj.transform.localRotation = Quaternion.identity;

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        
        RectTransform rt = canvasObj.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(1.5f, 1.5f); 

        // 2. Create the RawImage and assign the radial gradient texture
        _vignetteImage = canvasObj.AddComponent<UnityEngine.UI.RawImage>();
        _vignetteImage.texture = CreateVignetteTexture();
        _vignetteImage.raycastTarget = false;
        _vignetteImage.color = new Color(0, 0, 0, 0); // Start transparent
    }

    private Texture2D CreateVignetteTexture()
    {
        int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2(size / 2f, size / 2f);
        float radius = size / 2f;
        
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), center) / radius;
                // Soft gradient starting from 40% radius to the edge
                float alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((dist - 0.4f) * 2f)); 
                tex.SetPixel(x, y, new Color(0, 0, 0, alpha));
            }
        }
        tex.Apply();
        return tex;
    }
}
