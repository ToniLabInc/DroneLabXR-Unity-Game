using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// XR Performance and rendering optimization manager tailored for Meta Quest 3S and mobile standalone VR headsets.
/// <para>
/// Mitigates city-wide frame hitching and tile-GPU rendering bottlenecks:
/// 1. Clamps camera far clipping plane to 200m (cuts out distant city blocks beyond view range).
/// 2. Configures atmospheric linear sky fog (60m - 195m) to smoothly dissolve geometry before clipping.
/// 3. Enables native Layer Cull Distances for small city props (culls hundreds of tiny detail props beyond 55m).
/// 4. Optimizes URP real-time shadow distance to 32m (cuts shadow caster passes in half).
/// 5. Enforces 90 FPS target frame rate and disables HDR for maximum Quest tile-GPU throughput.
/// 6. Provides one-click recentering via VR controller stick click.
/// </para>
/// </summary>
public class XRPerformanceOptimizer : MonoBehaviour
{
    private static XRPerformanceOptimizer _instance;

    [Header("Frame Rate & Latency Settings")]
    /// <summary>
    /// Target application frame rate for the VR headset display (defaults to 90 Hz).
    /// </summary>
    [Tooltip("Target Application frame rate for Meta Quest 3S.")]
    public int targetApplicationFrameRate = 90;

    [Header("Rendering Optimization")]
    /// <summary>
    /// Maximum camera far clipping plane in meters. Prevents rendering geometry outside useful view range.
    /// </summary>
    [Tooltip("Maximum camera far clipping plane in meters.")]
    public float maxFarClipPlane = 200f;

    /// <summary>
    /// Optimal real-time shadow distance in meters for mobile VR tile memory efficiency.
    /// </summary>
    [Tooltip("Optimal real-time shadow distance in meters.")]
    public float optimalShadowDistance = 32f;

    /// <summary>
    /// Distance at which small city detail props (benches, trash cans, signs, lights) are culled on the GPU.
    /// </summary>
    [Tooltip("Distance at which small city detail props (benches, trash cans, signs, lights) are culled.")]
    public float propCullDistance = 55f;

    [Header("Fog Configuration")]
    /// <summary>
    /// Whether atmospheric linear sky fog should be automatically configured to blend with the far clipping plane.
    /// </summary>
    [Tooltip("Whether atmospheric linear sky fog should be automatically configured to blend with the far clipping plane.")]
    public bool enforceSkyFog = true;

    /// <summary>
    /// Distance in meters where linear fog begins fading geometry.
    /// </summary>
    [Tooltip("Distance in meters where linear atmospheric fog begins attenuating geometry.")]
    public float fogStartDistance = 60f;

    /// <summary>
    /// Distance in meters where linear fog completely masks geometry before clipping.
    /// </summary>
    [Tooltip("Distance in meters where linear atmospheric fog completely masks geometry before camera far clip.")]
    public float fogEndDistance = 195f;

    /// <summary>
    /// Color of the sky fog, matching the ambient skybox horizon.
    /// </summary>
    [Tooltip("Color tint of the atmospheric fog, blending with the skybox horizon.")]
    public Color skyFogColor = new Color(0.72f, 0.83f, 0.94f, 1f);

    /// <summary>
    /// Automatically instantiates a persistent optimizer instance after initial scene load.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoInitialize()
    {
        if (_instance == null && FindFirstObjectByType<XRPerformanceOptimizer>() == null)
        {
            GameObject optObj = new GameObject("[XRPerformanceOptimizer]");
            DontDestroyOnLoad(optObj);
            _instance = optObj.AddComponent<XRPerformanceOptimizer>();
        }
    }

    /// <summary>
    /// Unity Awake callback. Enforces singleton pattern, marks DontDestroyOnLoad, and applies initial settings.
    /// </summary>
    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);

        ApplyGlobalPerformanceSettings();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    /// <summary>
    /// Unity OnDestroy callback. Unregisters scene loaded event handler.
    /// </summary>
    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    /// <summary>
    /// Unity Start callback. Applies optimizations to the active starting scene.
    /// </summary>
    private void Start()
    {
        OptimizeScene(SceneManager.GetActiveScene());
    }

    /// <summary>
    /// Invoked whenever a new scene is loaded to apply camera and environment optimizations.
    /// </summary>
    /// <param name="scene">The loaded scene.</param>
    /// <param name="mode">The load mode.</param>
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        OptimizeScene(scene);
    }

    /// <summary>
    /// Configures global application settings including sleep timeout, target framerate, vsync, and shadow distance.
    /// </summary>
    public void ApplyGlobalPerformanceSettings()
    {
        // 1. Never sleep headset screen during flight
        Screen.sleepTimeout = SleepTimeout.NeverSleep;

        // 2. Lock target frame rate to Quest 3S display (90 Hz)
        Application.targetFrameRate = targetApplicationFrameRate;

        // 3. VR compositor handles vsync
        QualitySettings.vSyncCount = 0;

        // 4. Optimize shadow distance for mobile VR tile memory
        QualitySettings.shadowDistance = optimalShadowDistance;

        // 5. Synchronize physics fixed timestep with VR display refresh rate (1/90s = ~11.1ms)
        // Eliminates Rigidbody flight micro-stutter in VR by matching physics steps to screen refresh 1:1
        Time.fixedDeltaTime = 1f / targetApplicationFrameRate;

        Debug.Log($"[XRPerformanceOptimizer] Global XR Settings applied: {targetApplicationFrameRate} FPS, fixedDeltaTime={Time.fixedDeltaTime:F4}s, shadowDistance={optimalShadowDistance}m");
    }

    /// <summary>
    /// Optimizes cameras and environment props for the specified scene.
    /// </summary>
    /// <param name="scene">Target scene being optimized.</param>
    public void OptimizeScene(Scene scene)
    {
        ApplyGlobalPerformanceSettings();

        // 1. Optimize all cameras in the scene
        OptimizeCameras();

        // 2. Optimize Mission 2 city rendering
        if (scene.name.Contains("Mission2") || scene.name.Contains("City"))
        {
            OptimizeCityEnvironment();
        }
    }

    /// <summary>
    /// Adjusts all active cameras in the scene: clamps far clipping plane, disables mobile-costly HDR,
    /// ensures MSAA is active, and applies layer cull distances for props.
    /// </summary>
    private void OptimizeCameras()
    {
        Camera[] cameras = FindObjectsByType<Camera>(FindObjectsSortMode.None);
        int propLayer = LayerMask.NameToLayer("CityProps");

        foreach (Camera cam in cameras)
        {
            if (cam == null) continue;

            // Clamp far clip plane to 200m so entire city is not rendered
            if (cam.farClipPlane > maxFarClipPlane)
            {
                cam.farClipPlane = maxFarClipPlane;
            }

            // Disable HDR to prevent expensive FP16 render buffer allocation on Quest tiled GPU
            cam.allowHDR = false;
            cam.allowMSAA = true;

            // Apply layer culling distances if CityProps layer exists
            if (propLayer >= 0)
            {
                float[] cullDistances = new float[32];
                cullDistances[propLayer] = propCullDistance;
                cam.layerCullDistances = cullDistances;
            }

            // Strip expensive rendering passes from auxiliary cameras (StreamCamera, MiniMap, multi-drone FPV)
            // Eliminates "Ran out of Graphics Ring Buffer space" and saves massive GPU fill-rate on Quest
            if (cam != Camera.main && !cam.CompareTag("MainCamera"))
            {
                cam.allowMSAA = false; // Secondary render textures do not need 4x MSAA
                var camData = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                if (camData != null)
                {
                    camData.renderShadows = false; // Prevents duplicate cascaded shadow map passes
                    camData.renderPostProcessing = false;
                    camData.requiresColorOption = UnityEngine.Rendering.Universal.CameraOverrideOption.Off;
                    camData.requiresDepthOption = UnityEngine.Rendering.Universal.CameraOverrideOption.Off;
                }
            }
        }
    }

    /// <summary>
    /// Configures atmospheric sky fog and dynamically assigns small urban props to the CityProps layer for GPU distance culling.
    /// </summary>
    private void OptimizeCityEnvironment()
    {
        // 1. Atmospheric sky fog to mask the 200m far clipping smoothly
        if (enforceSkyFog)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = fogStartDistance;
            RenderSettings.fogEndDistance = fogEndDistance;
            RenderSettings.fogColor = skyFogColor;
        }

        int propLayer = LayerMask.NameToLayer("CityProps");
        if (propLayer < 0) return;

        // 2. Classify small detail props under CityProps layer for native GPU distance culling
        int culledCount = 0;
        MeshRenderer[] renderers = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);

        foreach (MeshRenderer r in renderers)
        {
            if (r == null) continue;
            GameObject go = r.gameObject;

            // Never cull player drone, enemy drone, checkpoints, or UI
            if (go.CompareTag("Player") || go.CompareTag("Waypoint") || go.name.Contains("Drone") || go.name.Contains("Checkpoint"))
            {
                continue;
            }

            // Check if object is a small prop based on bounding box size or naming
            Bounds b = r.bounds;
            float maxDimension = Mathf.Max(b.size.x, b.size.y, b.size.z);

            bool isSmallProp = maxDimension < 4.5f;
            string goName = go.name.ToLowerInvariant();
            if (goName.Contains("prop") || goName.Contains("sign") || goName.Contains("light") ||
                goName.Contains("bench") || goName.Contains("trash") || goName.Contains("box") ||
                goName.Contains("hydrant") || goName.Contains("ac_") || goName.Contains("fence") ||
                goName.Contains("debris") || goName.Contains("vent") || goName.Contains("barrel"))
            {
                isSmallProp = true;
            }

            // Keep large buildings and road surfaces at standard distance
            if (goName.Contains("building") || goName.Contains("road") || goName.Contains("ground") || goName.Contains("terrain"))
            {
                if (maxDimension > 8.0f) isSmallProp = false;
            }

            if (isSmallProp)
            {
                go.layer = propLayer;
                culledCount++;
            }
        }

        Debug.Log($"[XRPerformanceOptimizer] City Optimization complete: {culledCount} small props assigned to CityProps layer (culled past {propCullDistance}m), fog range [{fogStartDistance}m-{fogEndDistance}m], farClip={maxFarClipPlane}m.");
    }

    private float _nextXRCheck = 0f;
    private readonly List<UnityEngine.XR.InputDevice> _xrLeftDevices = new List<UnityEngine.XR.InputDevice>();
    private bool _wasStickRecenterPressed = false;

    /// <summary>
    /// Unity Update callback. Monitors VR left stick click (primary2DAxisClick) to trigger origin recentering.
    /// </summary>
    private void Update()
    {
        // VR Left Controller Thumbstick Click (L3 / primary2DAxisClick)
        if (Time.unscaledTime >= _nextXRCheck)
        {
            _nextXRCheck = Time.unscaledTime + 2.0f;
            _xrLeftDevices.Clear();
            UnityEngine.XR.InputDevices.GetDevicesWithCharacteristics(
                UnityEngine.XR.InputDeviceCharacteristics.Left | UnityEngine.XR.InputDeviceCharacteristics.Controller,
                _xrLeftDevices);
        }

        if (_xrLeftDevices.Count > 0 && _xrLeftDevices[0].isValid)
        {
            if (_xrLeftDevices[0].TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxisClick, out bool isClicked) && isClicked)
            {
                if (!_wasStickRecenterPressed)
                {
                    _wasStickRecenterPressed = true;
                    RecenterTracking();
                    VRHapticFeedback.Click(false);
                }
            }
            else
            {
                _wasStickRecenterPressed = false;
            }
        }
    }

    /// <summary>
    /// Programmatically recenters the OpenXR / Meta Quest tracking origin.
    /// Snaps orientation and height to the headset's current pose.
    /// </summary>
    public static void RecenterTracking()
    {
        var inputSubsystems = new List<UnityEngine.XR.XRInputSubsystem>();
        SubsystemManager.GetSubsystems(inputSubsystems);
        bool recentered = false;
        foreach (var sub in inputSubsystems)
        {
            if (sub != null && sub.running)
            {
                sub.TryRecenter();
                recentered = true;
            }
        }
        #pragma warning disable CS0618
        UnityEngine.XR.InputTracking.Recenter();
        #pragma warning restore CS0618
        Debug.Log($"[XRPerformanceOptimizer] Headset Recenter triggered (Subsystems: {recentered})");
    }
}
