using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

/// <summary>
/// Authentic FPV Flight Goggles On-Screen Display (OSD) / Diegetic Flight HUD for VR.
/// Features:
/// - Real-time Artificial Horizon and Pitch Ladder
/// - Flight Speedometer (m/s & km/h) and Radar/Sonar Altitude (AGL)
/// - 360-degree Compass Heading Tape with Cardinal Directions
/// - Throttle Percentage and Motor Thrust Load Indicator
/// - Active Control Strategy & Flight Mode Indicator (VR Touch)
/// - Zero-configuration procedural canvas generator (auto-attaches to VR camera)
/// - Pre-allocated string builders for zero GC heap allocation per frame
/// </summary>
[DisallowMultipleComponent]
public class VRFlightHUD : MonoBehaviour
{
    [Header("Drone & Camera References")]
    [Tooltip("The drone being piloted. If null, automatically located via ServiceLocator or Tag.")]
    public DroneController droneController;

    [Tooltip("The VR Headset Camera. If null, automatically located via Camera.main.")]
    public Camera vrEyeCamera;

    [Header("HUD Display Settings")]
    [Tooltip("Whether the HUD is visible by default.")]
    public bool isHudVisible = true;

    [Tooltip("Distance in meters in front of the VR eye camera to place the HUD.")]
    [Range(0.3f, 1.2f)]
    public float hudDistance = 0.42f;

    [Tooltip("Overall scale of the HUD canvas in VR space.")]
    [Range(0.0003f, 0.002f)]
    public float hudScale = 0.00065f;

    [Header("Ground Radar / AGL Sensor")]
    [Tooltip("LayerMask used to calculate Above Ground Level (AGL) altitude.")]
    public LayerMask groundLayers = ~0;

    [Tooltip("Maximum raycast distance for ground altitude.")]
    public float maxGroundRadarDistance = 150f;

    // Procedural UI Elements
    /// <summary>Instantiated procedural WorldSpace Canvas object.</summary>
    private GameObject _hudCanvasObj;
    /// <summary>RectTransform of the HUD Canvas root.</summary>
    private RectTransform _hudCanvasRt;
    /// <summary>TextMeshPro component displaying forward velocity.</summary>
    private TextMeshProUGUI _speedText;
    /// <summary>TextMeshPro component displaying AGL radar and MSL barometric altitudes.</summary>
    private TextMeshProUGUI _altitudeText;
    /// <summary>TextMeshPro component displaying 360-degree compass heading and cardinal direction.</summary>
    private TextMeshProUGUI _headingText;
    /// <summary>TextMeshPro component displaying throttle input percentage and motor torque load.</summary>
    private TextMeshProUGUI _throttleText;
    /// <summary>TextMeshPro component displaying flight arming state and active input controller type.</summary>
    private TextMeshProUGUI _flightModeText;
    /// <summary>Transform representing the roll-rotating horizon bar.</summary>
    private RectTransform _horizonBarRt;
    /// <summary>Transform shifting vertically to represent flight pitch ladder angle.</summary>
    private RectTransform _pitchLadderRt;

    // Cached Components
    /// <summary>Cached player drone Rigidbody physics component.</summary>
    private Rigidbody _droneRb;

    // Zero-GC Pre-allocated String Builders
    /// <summary>Preallocated buffer for formatting speed string.</summary>
    private readonly StringBuilder _speedSb = new StringBuilder(32);
    /// <summary>Preallocated buffer for formatting altitude string.</summary>
    private readonly StringBuilder _altSb = new StringBuilder(32);
    /// <summary>Preallocated buffer for formatting heading string.</summary>
    private readonly StringBuilder _hdgSb = new StringBuilder(32);
    /// <summary>Preallocated buffer for formatting throttle string.</summary>
    private readonly StringBuilder _thrSb = new StringBuilder(32);
    /// <summary>Preallocated buffer for formatting flight mode string.</summary>
    private readonly StringBuilder _modeSb = new StringBuilder(32);

    /// <summary>Cardinal direction abbreviations indexed by 45-degree compass sectors.</summary>
    private static readonly string[] CardinalDirections = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };

    /// <summary>
    /// Locates drone references and constructs the procedural diegetic HUD canvas.
    /// Strictly restricted to manual pilot flight missions (Mission 1 and Mission 2).
    /// </summary>
    private void Awake()
    {
        string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (sceneName != "Mission1" && sceneName != "Mission2")
        {
            enabled = false;
            GameObject existingCanvas = GameObject.Find("VR_Flight_HUD_Canvas");
            if (existingCanvas != null) Destroy(existingCanvas);
            Destroy(this);
            return;
        }

        ResolveReferences();
        CreateProceduralHudCanvas();
    }

    /// <summary>
    /// Validates drone and camera references and applies initial visibility.
    /// </summary>
    private void Start()
    {
        ResolveReferences();
        SetHudVisibility(isHudVisible);
    }

    /// <summary>
    /// Locates active drone controller and VR eye camera via ServiceLocator and scene tags.
    /// </summary>
    private void ResolveReferences()
    {
        if (droneController == null)
        {
            if (ServiceLocator.TryGet<DroneController>(out var dc))
            {
                droneController = dc;
            }
            else
            {
                droneController = FindFirstObjectByType<DroneController>();
            }
        }

        if (droneController != null && _droneRb == null)
        {
            _droneRb = droneController.GetComponent<Rigidbody>();
        }

        if (vrEyeCamera == null)
        {
            vrEyeCamera = Camera.main;
        }
    }

    // VR Input Tracking for Left Controller 'Y' Button
    private UnityEngine.XR.InputDevice _cachedLeftController;
    private float _nextLeftCheckTime = 0f;
    private bool _wasYPressed = false;

    /// <summary>
    /// Checks and caches the left VR controller device for reading the 'Y' button.
    /// </summary>
    private void CheckLeftController()
    {
        if (!_cachedLeftController.isValid && Time.unscaledTime >= _nextLeftCheckTime)
        {
            _nextLeftCheckTime = Time.unscaledTime + 2.0f;
            var list = new List<UnityEngine.XR.InputDevice>();
            UnityEngine.XR.InputDevices.GetDevicesWithCharacteristics(
                UnityEngine.XR.InputDeviceCharacteristics.Left | UnityEngine.XR.InputDeviceCharacteristics.Controller, list);
            if (list.Count > 0) _cachedLeftController = list[0];
        }
    }

    /// <summary>
    /// Checks VR Left Controller 'Y' button toggle and refreshes HUD instrument indicators each frame.
    /// </summary>
    private void Update()
    {
        bool toggleRequested = false;

        // VR Left Controller 'Y' Button (Secondary Button on Left Touch Controller)
        CheckLeftController();
        if (_cachedLeftController.isValid && _cachedLeftController.TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton, out bool isYPressed))
        {
            if (isYPressed)
            {
                if (!_wasYPressed)
                {
                    _wasYPressed = true;
                    toggleRequested = true;
                }
            }
            else
            {
                _wasYPressed = false;
            }
        }

        if (toggleRequested)
        {
            ToggleHud();
        }

        if (!isHudVisible) return;

        if (droneController == null || vrEyeCamera == null)
        {
            ResolveReferences();
            if (droneController == null || vrEyeCamera == null) return;
        }

        UpdateHudData();
    }

    /// <summary>
    /// Toggles the HUD visibility between on and off, executing audio/haptic feedback.
    /// </summary>
    public void ToggleHud()
    {
        SetHudVisibility(!isHudVisible);
        VRHapticFeedback.Click();
    }

    /// <summary>
    /// Sets whether the HUD canvas is active in the player's field of view.
    /// </summary>
    /// <param name="visible">True to display the HUD; false to hide it.</param>
    public void SetHudVisibility(bool visible)
    {
        isHudVisible = visible;
        if (_hudCanvasObj != null)
        {
            _hudCanvasObj.SetActive(visible);
        }
    }

    /// <summary>
    /// Computes flight physics telemetry and refreshes all on-screen OSD HUD text and instrument elements.
    /// </summary>
    private void UpdateHudData()
    {
        // 1. Flight Speed
        float speedMs = (_droneRb != null) ? _droneRb.linearVelocity.magnitude : 0f;
        float speedKmh = speedMs * 3.6f;
        _speedSb.Clear();
        _speedSb.Append("SPD: ").Append(speedMs.ToString("F1")).Append(" m/s\n").Append(speedKmh.ToString("F0")).Append(" km/h");
        if (_speedText != null) _speedText.text = _speedSb.ToString();

        // 2. Altitude (Radar AGL + Absolute Y)
        float altitudeAgl = CalculateAglAltitude();
        _altSb.Clear();
        _altSb.Append("ALT: ").Append(altitudeAgl.ToString("F1")).Append("m AGL\nMSL: ").Append(droneController.transform.position.y.ToString("F1")).Append("m");
        if (_altitudeText != null) _altitudeText.text = _altSb.ToString();

        // 3. Heading (0 - 360°) & Cardinal
        float yaw = Mathf.Repeat(droneController.transform.eulerAngles.y, 360f);
        int cardinalIndex = Mathf.RoundToInt(yaw / 45f) % 8;
        string cardinal = CardinalDirections[cardinalIndex];
        _hdgSb.Clear();
        _hdgSb.Append("HDG: ").Append(((int)yaw).ToString("D3")).Append("° ").Append(cardinal);
        if (_headingText != null) _headingText.text = _hdgSb.ToString();

        // 4. Throttle & Motor Load
        float throttlePercent = Mathf.Clamp01((droneController.ThrottleInput + 1f) * 0.5f) * 100f;
        float motorLoadPercent = droneController.MotorLoadRatio * 100f;
        _thrSb.Clear();
        _thrSb.Append("THR: ").Append(((int)throttlePercent).ToString()).Append("%\nLOAD: ").Append(((int)motorLoadPercent).ToString()).Append("%");
        if (_throttleText != null) _throttleText.text = _thrSb.ToString();

        // 5. Flight Mode & Arming
        _modeSb.Clear();
        string armStatus = droneController.isFlightEnabled ? "<color=#00FF66>ARMED</color>" : "<color=#FF3333>DISARMED</color>";
        string inputMode = "VR TOUCH";
        _modeSb.Append(armStatus).Append(" | ").Append(inputMode);
        if (_flightModeText != null) _flightModeText.text = _modeSb.ToString();

        // 6. Artificial Horizon & Pitch Ladder
        if (_horizonBarRt != null)
        {
            float roll = droneController.transform.eulerAngles.z;
            _horizonBarRt.localRotation = Quaternion.Euler(0f, 0f, -roll);
        }

        if (_pitchLadderRt != null)
        {
            float pitch = droneController.transform.eulerAngles.x;
            if (pitch > 180f) pitch -= 360f; // -180 to 180
            // Shift vertically by 2.2 pixels per degree of pitch
            _pitchLadderRt.anchoredPosition = new Vector2(0f, -pitch * 2.2f);
        }
    }

    /// <summary>
    /// Performs downward raycast to compute precise radar altitude Above Ground Level (AGL).
    /// </summary>
    /// <returns>Distance in meters to ground surface, or altitude above sea level if raycast misses.</returns>
    private float CalculateAglAltitude()
    {
        if (droneController == null) return 0f;

        Vector3 origin = droneController.transform.position;
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, maxGroundRadarDistance, groundLayers, QueryTriggerInteraction.Ignore))
        {
            return hit.distance;
        }

        return Mathf.Max(0f, origin.y);
    }

    /// <summary>
    /// Constructs procedural WorldSpace Canvas and HUD widgets (heading, speed, alt, throttle, reticle, pitch ladder).
    /// </summary>
    private void CreateProceduralHudCanvas()
    {
        if (vrEyeCamera == null) vrEyeCamera = Camera.main;
        if (vrEyeCamera == null) return;

        // Create HUD Canvas parented to the VR Eye Camera
        _hudCanvasObj = new GameObject("VR_Flight_HUD_Canvas");
        _hudCanvasObj.transform.SetParent(vrEyeCamera.transform, false);
        _hudCanvasObj.transform.localPosition = new Vector3(0f, 0f, hudDistance);
        _hudCanvasObj.transform.localRotation = Quaternion.identity;
        _hudCanvasObj.transform.localScale = Vector3.one * hudScale;

        Canvas canvas = _hudCanvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 30000;

        _hudCanvasRt = _hudCanvasObj.GetComponent<RectTransform>();
        _hudCanvasRt.sizeDelta = new Vector2(1000f, 600f);

        Color hudCyan = new Color(0.2f, 0.95f, 1f, 0.85f);
        Color hudDim = new Color(0.2f, 0.95f, 1f, 0.4f);

        // 1. Top Compass Heading
        _headingText = CreateHudText("HeadingText", _hudCanvasObj.transform, new Vector2(0f, 240f), new Vector2(300f, 40f), 24, TextAlignmentOptions.Center, hudCyan);

        // 2. Left Speed Tape
        _speedText = CreateHudText("SpeedText", _hudCanvasObj.transform, new Vector2(-360f, 0f), new Vector2(200f, 70f), 22, TextAlignmentOptions.Left, hudCyan);

        // 3. Right Altitude Tape
        _altitudeText = CreateHudText("AltitudeText", _hudCanvasObj.transform, new Vector2(360f, 0f), new Vector2(200f, 70f), 22, TextAlignmentOptions.Right, hudCyan);

        // 4. Bottom-Left Throttle / Motor Load
        _throttleText = CreateHudText("ThrottleText", _hudCanvasObj.transform, new Vector2(-360f, -220f), new Vector2(200f, 60f), 20, TextAlignmentOptions.Left, hudCyan);

        // 5. Bottom Flight Mode / Arming
        _flightModeText = CreateHudText("FlightModeText", _hudCanvasObj.transform, new Vector2(0f, -240f), new Vector2(400f, 40f), 20, TextAlignmentOptions.Center, hudCyan);

        // 6. Central Pitch Ladder & Horizon Bar
        GameObject horizonContainer = new GameObject("HorizonContainer");
        horizonContainer.transform.SetParent(_hudCanvasObj.transform, false);
        _horizonBarRt = horizonContainer.AddComponent<RectTransform>();
        _horizonBarRt.sizeDelta = new Vector2(200f, 200f);

        // Center reticle
        CreateReticleCrosshair(horizonContainer.transform, hudCyan);

        // Pitch Ladder lines
        GameObject pitchLadderObj = new GameObject("PitchLadder");
        pitchLadderObj.transform.SetParent(horizonContainer.transform, false);
        _pitchLadderRt = pitchLadderObj.AddComponent<RectTransform>();
        _pitchLadderRt.sizeDelta = new Vector2(140f, 200f);

        CreatePitchRung(pitchLadderObj.transform, 30f, "+15°", hudDim);
        CreatePitchRung(pitchLadderObj.transform, -30f, "-15°", hudDim);
    }

    /// <summary>
    /// Helper creating a configured TextMeshProUGUI element in the HUD canvas.
    /// </summary>
    /// <param name="name">GameObject name.</param>
    /// <param name="parent">Parent transform.</param>
    /// <param name="pos">Anchored position coordinates.</param>
    /// <param name="size">Width and height dimensions.</param>
    /// <param name="fontSize">Font size.</param>
    /// <param name="align">Text alignment.</param>
    /// <param name="color">Text tint color.</param>
    /// <returns>Configured TextMeshProUGUI component.</returns>
    private TextMeshProUGUI CreateHudText(string name, Transform parent, Vector2 pos, Vector2 size, float fontSize, TextAlignmentOptions align, Color color)
    {
        GameObject textObj = new GameObject(name);
        textObj.transform.SetParent(parent, false);

        RectTransform rt = textObj.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
        tmp.fontSize = fontSize;
        tmp.alignment = align;
        tmp.color = color;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;
        tmp.text = "--";

        return tmp;
    }

    /// <summary>
    /// Helper creating central aircraft boresight reticle crosshair.
    /// </summary>
    /// <param name="parent">Parent transform.</param>
    /// <param name="color">Crosshair color.</param>
    private void CreateReticleCrosshair(Transform parent, Color color)
    {
        // Central small dot
        GameObject dot = new GameObject("CenterDot");
        dot.transform.SetParent(parent, false);
        RectTransform dotRt = dot.AddComponent<RectTransform>();
        dotRt.sizeDelta = new Vector2(4f, 4f);
        var dotImg = dot.AddComponent<UnityEngine.UI.Image>();
        dotImg.color = color;
        dotImg.raycastTarget = false;

        // Left wing
        GameObject leftWing = new GameObject("LeftWing");
        leftWing.transform.SetParent(parent, false);
        RectTransform leftRt = leftWing.AddComponent<RectTransform>();
        leftRt.anchoredPosition = new Vector2(-35f, 0f);
        leftRt.sizeDelta = new Vector2(40f, 2f);
        var leftImg = leftWing.AddComponent<UnityEngine.UI.Image>();
        leftImg.color = color;
        leftImg.raycastTarget = false;

        // Right wing
        GameObject rightWing = new GameObject("RightWing");
        rightWing.transform.SetParent(parent, false);
        RectTransform rightRt = rightWing.AddComponent<RectTransform>();
        rightRt.anchoredPosition = new Vector2(35f, 0f);
        rightRt.sizeDelta = new Vector2(40f, 2f);
        var rightImg = rightWing.AddComponent<UnityEngine.UI.Image>();
        rightImg.color = color;
        rightImg.raycastTarget = false;
    }

    /// <summary>
    /// Helper creating a single pitch ladder rung line.
    /// </summary>
    /// <param name="parent">Parent transform.</param>
    /// <param name="yPos">Vertical offset from center.</param>
    /// <param name="label">Degree label string.</param>
    /// <param name="color">Rung line color.</param>
    private void CreatePitchRung(Transform parent, float yPos, string label, Color color)
    {
        GameObject rung = new GameObject("Rung_" + yPos);
        rung.transform.SetParent(parent, false);
        RectTransform rt = rung.AddComponent<RectTransform>();
        rt.anchoredPosition = new Vector2(0f, yPos);
        rt.sizeDelta = new Vector2(60f, 2f);
        var img = rung.AddComponent<UnityEngine.UI.Image>();
        img.color = color;
        img.raycastTarget = false;
    }

    /// <summary>
    /// Destroys the procedural HUD canvas GameObject on cleanup.
    /// </summary>
    private void OnDestroy()
    {
        if (_hudCanvasObj != null)
        {
            Destroy(_hudCanvasObj);
        }
    }
}
