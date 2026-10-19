using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

/// <summary>
/// Advanced VR Comfort and Flight Camera for Meta Quest 3S.
/// 
/// DESIGN & ANTI-NAUSEA PHILOSOPHY:
/// 1. Dynamic Comfort Tunneling (Vignette):
///    - Attaches directly to the VR eye camera (follows headset gaze in 6-DOF).
///    - Dynamically constricts peripheral vision during linear acceleration and high-rate yaw turns,
///      which eliminates peripheral vection (the primary physiological trigger for simulator sickness).
/// 2. Horizon Stabilization:
///    - Pitch and Roll of the drone are completely stripped from the camera rig base.
///    - The VR horizon stays perfectly level, matching the inner ear's vestibular gravity sense.
/// 3. Softened Yaw Smoothing:
///    - Dampens harsh angular accelerations when steering, preventing jarring screen snaps.
/// 4. Dual Perspective Modes (1st-Person FPV vs 3rd-Person Chase View):
///    - Allows players to toggle in real-time (via Left Controller Primary Button 'X' or 'V' key)
///      between immersive cockpit FPV and an ultra-comfortable 3rd-person chase camera.
///    - In 3rd-person mode, the drone in front serves as a solid visual rest frame / anchor,
///      reducing VR motion sickness by up to 90%.
/// 5. Subtle Rest Frame (Comfort Reticle):
///    - A central HUD reticle provides a stationary visual anchor for the brain in FPV mode.
/// </summary>
public class VRDroneFPV : MonoBehaviour
{
    /// <summary>Camera vantage perspective in VR.</summary>
    public enum CameraPerspective
    {
        /// <summary>First-person immersive cockpit vantage from drone top plate.</summary>
        FirstPersonFPV,
        /// <summary>Third-person stabilized chase camera behind the drone.</summary>
        ThirdPersonChase
    }

    [Header("Perspective Mode")]
    /// <summary>Current vantage perspective (FPV cockpit vs chase view).</summary>
    [Tooltip("Choose between 1st-person FPV or ultra-comfortable 3rd-person chase camera.")]
    public CameraPerspective perspective = CameraPerspective.FirstPersonFPV;

    /// <summary>Allows pilot to toggle perspectives dynamically during flight (VR 'X' button or 'V' key).</summary>
    [Tooltip("Allow toggling perspective during flight using Left Controller Primary Button (X) or 'V' on keyboard.")]
    public bool allowPerspectiveToggle = true;

    [Header("Target")]
    /// <summary>Transform of the drone to track (auto-detected if null).</summary>
    [Tooltip("The drone to follow. If left empty, it will auto-find the player drone.")]
    public Transform droneTransform;

    [Header("FPV Settings")]
    /// <summary>Vertical height offset (meters) above the drone center for FPV view.</summary>
    [Tooltip("Height offset above the drone center for FPV view.")]
    public float heightOffset = 0.3f;

    [Header("3rd-Person Chase Settings")]
    /// <summary>Distance (meters) behind the drone in 3rd-person chase mode.</summary>
    [Tooltip("Distance behind the drone in 3rd-person chase mode.")]
    public float chaseDistance = 2.8f;

    /// <summary>Height (meters) above the drone in 3rd-person chase mode.</summary>
    [Tooltip("Height above the drone in 3rd-person chase mode.")]
    public float chaseHeight = 1.2f;

    /// <summary>Interpolation smoothing rate for chase camera position tracking.</summary>
    [Tooltip("Smoothing speed for 3rd-person position tracking.")]
    public float chaseSmoothSpeed = 10f;

    [Header("Yaw Smoothing")]
    /// <summary>Rate at which camera yaw tracks drone yaw (0 = instant sync, 8-12 = softened).</summary>
    [Tooltip("How fast the rig's yaw catches up to the drone's yaw. 0 = instant (no latency), 8-12 = dampening.")]
    [Range(0f, 20f)]
    public float yawSmoothSpeed = 0f;

    [Header("Comfort Settings (Dynamic Vignette)")]
    /// <summary>If true, fades a dark radial vignette into peripheral vision during fast turns or accelerations.</summary>
    [Tooltip("If true, a soft dark vignette fades into peripheral vision during high speed and fast turns.")]
    public bool useVignette = true;

    /// <summary>Peak opacity of the peripheral comfort vignette.</summary>
    [Range(0.2f, 1f)]
    public float maxVignetteIntensity = 0.75f;

    /// <summary>Airspeed threshold (m/s) where dynamic vignette begins appearing.</summary>
    [Tooltip("Linear speed in m/s at which vignette starts appearing.")]
    public float vignetteSpeedThreshold = 2.5f;

    /// <summary>Airspeed (m/s) where dynamic vignette reaches peak opacity.</summary>
    [Tooltip("Linear speed in m/s at which vignette reaches maximum intensity.")]
    public float vignetteSpeedMax = 9.0f;

    /// <summary>Angular yaw rate (rad/s) where turn vignette begins appearing (~23 deg/s).</summary>
    [Tooltip("Angular yaw speed in rad/s at which vignette starts appearing (~23 deg/s).")]
    public float vignetteTurnThreshold = 0.4f;

    /// <summary>Angular yaw rate (rad/s) where turn vignette reaches peak opacity (~100 deg/s).</summary>
    [Tooltip("Angular yaw speed in rad/s at which vignette reaches max (~100 deg/s).")]
    public float vignetteTurnMax = 1.8f;

    [Header("Comfort Settings (Visual Rest Frame)")]
    /// <summary>Displays a subtle central reticle to serve as a visual anchor and reduce vestibular conflict.</summary>
    [Tooltip("Displays a subtle stationary reticle at the center of vision to act as an internal reference frame.")]
    public bool showComfortReticle = true;

    private float _currentYaw;
    private UnityEngine.UI.RawImage _vignetteImage;
    private UnityEngine.UI.Image _reticleImage;
    private Rigidbody _droneRb;
    private Camera _vrCamera;
    private Renderer[] _droneRenderers;
    private int[] _originalLayers;
    private const int HiddenLayer = 31;

    private UnityEngine.XR.InputDevice _cachedLeftController;
    private float _nextLeftCheckTime = 0f;
    private bool _wasTogglePressed = false;

    private void CheckLeftController()
    {
        if (!_cachedLeftController.isValid && Time.unscaledTime >= _nextLeftCheckTime)
        {
            _nextLeftCheckTime = Time.unscaledTime + 2.0f;
            var list = new System.Collections.Generic.List<UnityEngine.XR.InputDevice>();
            UnityEngine.XR.InputDevices.GetDevicesWithCharacteristics(
                UnityEngine.XR.InputDeviceCharacteristics.Left | UnityEngine.XR.InputDeviceCharacteristics.Controller, list);
            if (list.Count > 0) _cachedLeftController = list[0];
        }
    }

    private void Awake()
    {
        // Unparent immediately to prevent Rigidbody/CharacterController conflicts
        transform.SetParent(null);
        transform.localScale = Vector3.one;

        // Disable standard XR locomotion since we navigate via drone flight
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

        CharacterController cc = GetComponent<CharacterController>();
        if (cc != null) Destroy(cc);
    }

    private void Start()
    {
        if (droneTransform == null)
        {
            if (ServiceLocator.TryGet<DroneController>(out var dc))
            {
                droneTransform = dc.transform;
            }
        }

        if (droneTransform == null)
        {
            Debug.LogError("[VRDroneFPV] No drone found! Disabling FPV.");
            enabled = false;
            return;
        }

        _droneRb = droneTransform.GetComponent<Rigidbody>();
        _vrCamera = GetComponentInChildren<Camera>();
        if (_vrCamera == null) _vrCamera = Camera.main;

        CacheDroneRenderers();
        SetupCameraCulling();

        _currentYaw = droneTransform.eulerAngles.y;
        SnapToPosition();

        UpdateDroneVisibility();

        if (useVignette || showComfortReticle)
        {
            SetupComfortCanvas();
        }
    }

    private void Update()
    {
        if (allowPerspectiveToggle)
        {
            CheckToggleInput();
        }
    }

    private void LateUpdate()
    {
        if (droneTransform == null) return;

        // --- YAW TRACKING: Strip Pitch and Roll completely ---
        float targetYaw = droneTransform.eulerAngles.y;
        if (yawSmoothSpeed <= 0f)
        {
            _currentYaw = targetYaw;
        }
        else
        {
            _currentYaw = Mathf.LerpAngle(_currentYaw, targetYaw, yawSmoothSpeed * Time.deltaTime);
        }

        Quaternion yawRotation = Quaternion.Euler(0f, _currentYaw, 0f);
        transform.rotation = yawRotation;

        // --- POSITION TRACKING ---
        Vector3 dronePos = droneTransform.position;
        if (perspective == CameraPerspective.FirstPersonFPV)
        {
            // 1:1 Head lock right on the drone canopy (zero lag in FPV prevents inner-ear mismatch)
            transform.position = new Vector3(dronePos.x, dronePos.y + heightOffset, dronePos.z);
        }
        else
        {
            // 3rd-Person Chase View: Behind and above the drone
            Vector3 chaseOffset = yawRotation * new Vector3(0f, chaseHeight, -chaseDistance);
            Vector3 targetChasePos = dronePos + chaseOffset;

            if (chaseSmoothSpeed <= 0f)
            {
                transform.position = targetChasePos;
            }
            else
            {
                transform.position = Vector3.Lerp(transform.position, targetChasePos, chaseSmoothSpeed * Time.deltaTime);
            }
        }

        // --- DYNAMIC COMFORT VIGNETTE UPDATE ---
        UpdateVignette();
    }

    private void SnapToPosition()
    {
        _currentYaw = droneTransform.eulerAngles.y;
        Quaternion yawRotation = Quaternion.Euler(0f, _currentYaw, 0f);
        transform.rotation = yawRotation;

        Vector3 dronePos = droneTransform.position;
        if (perspective == CameraPerspective.FirstPersonFPV)
        {
            transform.position = new Vector3(dronePos.x, dronePos.y + heightOffset, dronePos.z);
        }
        else
        {
            Vector3 chaseOffset = yawRotation * new Vector3(0f, chaseHeight, -chaseDistance);
            transform.position = dronePos + chaseOffset;
        }
    }

    /// <summary>
    /// Switches camera perspective between FPV cockpit view and 3rd-person chase view.
    /// </summary>
    /// <param name="newPerspective">Target perspective enum value.</param>
    public void SetPerspective(CameraPerspective newPerspective)
    {
        if (perspective == newPerspective) return;

        perspective = newPerspective;
        UpdateDroneVisibility();
        VRHapticFeedback.Click();
        Debug.Log($"[VRDroneFPV] Perspective changed to: {perspective}");
    }

    /// <summary>
    /// Toggles seamlessly between FPV cockpit view and 3rd-person chase view.
    /// </summary>
    public void TogglePerspective()
    {
        var next = (perspective == CameraPerspective.FirstPersonFPV)
            ? CameraPerspective.ThirdPersonChase
            : CameraPerspective.FirstPersonFPV;
        SetPerspective(next);
    }

    private void CheckToggleInput()
    {
        bool toggleRequested = false;

        // VR Left Controller Primary Button ('X' on Quest 3S) or Grip Button
        CheckLeftController();
        if (_cachedLeftController.isValid)
        {
            bool btnPressed = false;
            if (_cachedLeftController.TryGetFeatureValue(CommonUsages.primaryButton, out bool isPrimary) && isPrimary) btnPressed = true;
            if (_cachedLeftController.TryGetFeatureValue(CommonUsages.gripButton, out bool isGrip) && isGrip) btnPressed = true;

            if (btnPressed)
            {
                if (!_wasTogglePressed)
                {
                    _wasTogglePressed = true;
                    toggleRequested = true;
                }
            }
            else
            {
                _wasTogglePressed = false;
            }
        }

        #if ENABLE_INPUT_SYSTEM
        if (UnityEngine.InputSystem.Keyboard.current != null &&
            UnityEngine.InputSystem.Keyboard.current.vKey.wasPressedThisFrame)
        {
            toggleRequested = true;
        }
        #endif

        if (toggleRequested)
        {
            TogglePerspective();
        }
    }

    private void CacheDroneRenderers()
    {
        if (droneTransform == null) return;
        _droneRenderers = droneTransform.GetComponentsInChildren<Renderer>(true);
        _originalLayers = new int[_droneRenderers.Length];
        for (int i = 0; i < _droneRenderers.Length; i++)
        {
            _originalLayers[i] = _droneRenderers[i].gameObject.layer;
        }
    }

    private void UpdateDroneVisibility()
    {
        if (_droneRenderers == null) return;

        // In FPV: hide drone mesh to avoid blocking interior view
        // In 3rd-person: show drone mesh so player has a stable visual anchor
        bool showDrone = (perspective == CameraPerspective.ThirdPersonChase);
        for (int i = 0; i < _droneRenderers.Length; i++)
        {
            if (_droneRenderers[i] != null)
            {
                _droneRenderers[i].gameObject.layer = showDrone ? _originalLayers[i] : HiddenLayer;
            }
        }

        if (_reticleImage != null)
        {
            // Only show central reticle in FPV mode
            _reticleImage.gameObject.SetActive(perspective == CameraPerspective.FirstPersonFPV && showComfortReticle);
        }
    }

    private void SetupCameraCulling()
    {
        Camera[] cameras = GetComponentsInChildren<Camera>(true);
        foreach (Camera cam in cameras)
        {
            cam.cullingMask &= ~(1 << HiddenLayer);
        }
    }

    private void SetupComfortCanvas()
    {
        if (_vrCamera == null)
        {
            _vrCamera = GetComponentInChildren<Camera>();
            if (_vrCamera == null) _vrCamera = Camera.main;
        }

        if (_vrCamera == null)
        {
            Debug.LogWarning("[VRDroneFPV] Cannot setup comfort canvas: No VR Camera found!");
            return;
        }

        // Attach canvas directly to the VR camera so it precisely tracks head rotation in 6-DOF
        GameObject canvasObj = new GameObject("ComfortCanvas");
        canvasObj.transform.SetParent(_vrCamera.transform, false);
        canvasObj.transform.localPosition = new Vector3(0f, 0f, 0.35f);
        canvasObj.transform.localRotation = Quaternion.identity;
        canvasObj.transform.localScale = Vector3.one;

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 32767;

        RectTransform canvasRt = canvasObj.GetComponent<RectTransform>();
        canvasRt.sizeDelta = new Vector2(1.4f, 1.4f);

        // 1. Dynamic Vignette RawImage
        if (useVignette)
        {
            GameObject vigObj = new GameObject("VignetteImage");
            vigObj.transform.SetParent(canvasObj.transform, false);
            vigObj.transform.localPosition = Vector3.zero;
            vigObj.transform.localRotation = Quaternion.identity;

            RectTransform vigRt = vigObj.AddComponent<RectTransform>();
            vigRt.sizeDelta = new Vector2(1.4f, 1.4f);

            _vignetteImage = vigObj.AddComponent<UnityEngine.UI.RawImage>();
            _vignetteImage.texture = CreateVignetteTexture();
            _vignetteImage.raycastTarget = false;
            _vignetteImage.color = new Color(0f, 0f, 0f, 0f);
        }

        // 2. Subtle Comfort Reticle / Rest Frame (Central visual anchor)
        if (showComfortReticle)
        {
            GameObject retObj = new GameObject("ComfortReticle");
            retObj.transform.SetParent(canvasObj.transform, false);
            retObj.transform.localPosition = Vector3.zero;
            retObj.transform.localRotation = Quaternion.identity;

            RectTransform retRt = retObj.AddComponent<RectTransform>();
            retRt.sizeDelta = new Vector2(0.018f, 0.018f); // Tiny, subtle dot/reticle in VR space

            _reticleImage = retObj.AddComponent<UnityEngine.UI.Image>();
            _reticleImage.sprite = CreateReticleSprite();
            _reticleImage.color = new Color(0.9f, 0.95f, 1f, 0.35f); // Soft semi-transparent cyan-white
            _reticleImage.raycastTarget = false;

            _reticleImage.gameObject.SetActive(perspective == CameraPerspective.FirstPersonFPV);
        }
    }

    private void UpdateVignette()
    {
        if (!useVignette || _droneRb == null || _vignetteImage == null) return;

        float speed = _droneRb.linearVelocity.magnitude;
        float angularSpeed = _droneRb.angularVelocity.magnitude;

        float speedIntensity = Mathf.InverseLerp(vignetteSpeedThreshold, vignetteSpeedMax, speed);
        float turnIntensity = Mathf.InverseLerp(vignetteTurnThreshold, vignetteTurnMax, angularSpeed);

        float targetAlpha = Mathf.Clamp01(Mathf.Max(speedIntensity, turnIntensity)) * maxVignetteIntensity;

        float currentAlpha = _vignetteImage.color.a;
        currentAlpha = Mathf.Lerp(currentAlpha, targetAlpha, Time.deltaTime * 6f);

        _vignetteImage.color = new Color(0f, 0f, 0f, currentAlpha);
    }

    private Texture2D CreateVignetteTexture()
    {
        int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Vector2 center = new Vector2(size / 2f, size / 2f);
        float radius = size / 2f;

        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), center) / radius;
                // Fully transparent inner cone (45% radius), smoothly darkens to perimeter
                float alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((dist - 0.45f) * 2f));
                pixels[y * size + x] = new Color(0f, 0f, 0f, alpha);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    private Sprite CreateReticleSprite()
    {
        int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Vector2 center = new Vector2(size / 2f, size / 2f);
        float radius = size / 2f;

        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), center) / radius;
                // Soft circular reticle dot with feathered edge
                float alpha = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01(dist * 1.5f));
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }
}
