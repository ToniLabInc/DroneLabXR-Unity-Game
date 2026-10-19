using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.XR;

/// <summary>
/// Universal VR Holographic Mission Briefing & Ready System.
/// 
/// Solves user orientation, stability, and duplicate notes across all missions:
/// 1. Accurately locates the true VR headset camera (inside XR Origin with TrackedPoseDriver),
///    ignoring all stream, dash, minimap, or orphaned desktop cameras.
/// 2. Spawns ONLY ONCE per mission scene (zero duplicate cards).
/// 3. Anchors firmly in space at comfortable eye level (1.35m directly in front of gaze).
///    Remains completely stationary and rock-solid while reading (NO micro-stutter or Lerp judder).
///    Only re-centers if the player turns around more than 60 degrees.
/// 4. Presents clear objectives, flight/laser controls, and scoring tips.
/// 5. Waits until the user confirms they are READY (VR Trigger pull, Button 'A', Gamepad, Space/Enter, or Click).
/// 6. Safely disarms flight controls and halts timers while reading so no time penalty is accrued.
/// </summary>
public class VRMissionBriefing : MonoBehaviour
{
    /// <summary>
    /// Target mission identifier used to look up pre-configured mission objectives and control guides.
    /// </summary>
    public enum MissionId
    {
        /// <summary>Infers mission ID automatically from the active Unity scene name.</summary>
        AutoDetect,
        /// <summary>Mission 1: Basic flight and ring checkpoint course.</summary>
        Mission1,
        /// <summary>Mission 2: Urban target pursuit and surveillance.</summary>
        Mission2,
        /// <summary>Mission 3: Holographic tabletop waypoint route planner.</summary>
        Mission3,
        /// <summary>Mission 4: Pilot theory certification examination.</summary>
        Mission4,
        /// <summary>Mission 5: Multi-UAV swarm command and emergency fail-safe.</summary>
        Mission5,
        /// <summary>Custom operator-defined briefing content.</summary>
        Custom
    }

    /// <summary>
    /// Serializable data model defining text content for a holographic mission briefing card.
    /// </summary>
    [System.Serializable]
    public class BriefingContent
    {
        /// <summary>Short badge code (e.g. "MISSION 01").</summary>
        public string missionBadge = "MISSION 01";
        /// <summary>Primary title text of the mission.</summary>
        public string missionTitle = "FLIGHT FOUNDATIONS";
        /// <summary>Subtitle category or classification.</summary>
        public string category = "BASIC FLIGHT & RING COURSE";
        /// <summary>Bulleted list of mission operational objectives.</summary>
        [TextArea(3, 5)]
        public string objectives = "• Take off and stabilize your drone in the hover zone.\n• Fly sequentially through all 4 green checkpoint rings.\n• Maintain steady control and finish under 60 seconds.";
        /// <summary>Bulleted list of flight controller stick inputs and shortcut buttons.</summary>
        [TextArea(3, 5)]
        public string controls = "• Left Stick: Throttle (Up/Down) & Yaw (Turn Left/Right)\n• Right Stick: Pitch (Forward/Back) & Roll (Bank Left/Right)\n• 'B' Button / Esc: Return to Main Menu";
        /// <summary>Advice regarding scoring criteria and performance evaluation.</summary>
        [TextArea(2, 3)]
        public string gradingTips = "Evaluation is based on clean checkpoint navigation and completion time.";
    }

    /// <summary>
    /// Active mission briefing mode or target. Defaults to AutoDetect.
    /// </summary>
    [Header("Mission Configuration")]
    public MissionId mission = MissionId.AutoDetect;

    /// <summary>
    /// Custom briefing content used when <see cref="mission"/> is set to <see cref="MissionId.Custom"/>.
    /// </summary>
    public BriefingContent customContent;

    /// <summary>
    /// Comfortable reading distance in meters directly in front of the VR camera.
    /// </summary>
    [Header("Behavior Settings")]
    [Tooltip("Comfortable reading distance in meters directly in front of the VR camera.")]
    public float spawnDistance = 1.35f;

    /// <summary>
    /// Panel fade-out speed in seconds after ready is pressed.
    /// </summary>
    [Tooltip("Panel fade-out speed in seconds after ready is pressed.")]
    public float fadeOutDuration = 0.35f;

    /// <summary>
    /// Event invoked when the user confirms readiness to begin the mission.
    /// </summary>
    public event Action OnMissionReady;

    /// <summary>Instantiated WorldSpace root GameObject for the holographic card.</summary>
    private GameObject _panelRoot;
    /// <summary>CanvasGroup managing card alpha fading.</summary>
    private CanvasGroup _canvasGroup;
    /// <summary>Pulsing text prompting the user to press ready.</summary>
    private Text _promptText;
    /// <summary>Flag indicating whether the player confirmed readiness.</summary>
    private bool _isReady = false;
    /// <summary>Resolved text content displayed on the card.</summary>
    private BriefingContent _activeContent;
    /// <summary>Cached reference to the true VR eye camera.</summary>
    private Camera _vrCamera;

    /// <summary>Preallocated input device list for VR controller polling.</summary>
    private readonly List<UnityEngine.XR.InputDevice> _cachedVRDevices = new List<UnityEngine.XR.InputDevice>();
    /// <summary>Timestamp throttling XR input device characteristic queries.</summary>
    private float _nextDeviceCheckTime = 0f;

    /// <summary>
    /// Subscribes to scene load events to auto-spawn the briefing card in mission scenes.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoInitForActiveScene()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        TrySpawnBriefingForScene(activeScene.name);

        SceneManager.sceneLoaded += (scene, mode) =>
        {
            TrySpawnBriefingForScene(scene.name);
        };
    }

    /// <summary>
    /// Instantiates a briefing manager if the loaded scene is a mission and no briefing exists yet.
    /// </summary>
    /// <param name="sceneName">Name of the loaded Unity scene.</param>
    private static void TrySpawnBriefingForScene(string sceneName)
    {
        if (!sceneName.StartsWith("Mission", StringComparison.OrdinalIgnoreCase)) return;

        // Prevent any duplicate spawning
        if (FindFirstObjectByType<VRMissionBriefing>() != null) return;

        GameObject briefingObj = new GameObject("[VRMissionBriefing_Auto]");
        var briefing = briefingObj.AddComponent<VRMissionBriefing>();
        briefing.mission = MissionId.AutoDetect;
    }

    /// <summary>
    /// Resolves briefing text content and pauses drone flight and simulation.
    /// </summary>
    private void Awake()
    {
        ResolveMissionContent();
        DisarmSimulation();
    }

    /// <summary>
    /// Waits for OpenXR tracking frame and constructs and anchors the holographic card.
    /// </summary>
    /// <returns>IEnumerator for 1-frame tracking delay.</returns>
    private IEnumerator Start()
    {
        // Wait 1 frame for OpenXR tracking & XR Rig transforms to settle
        yield return null;

        _vrCamera = FindVRCamera();
        CreateHolographicCard();
        AnchorCardInFrontOfUser();
    }

    /// <summary>
    /// Smoothly re-centers the holographic briefing panel only if the player turns away more than 60 degrees
    /// or walks outside the comfortable reading distance envelope (0.6m - 2.2m).
    /// </summary>
    private void LateUpdate()
    {
        if (_isReady || _panelRoot == null) return;

        if (_vrCamera == null)
        {
            _vrCamera = FindVRCamera();
            if (_vrCamera == null) return;
        }

        Vector3 camPos = _vrCamera.transform.position;
        Vector3 camFwd = _vrCamera.transform.forward;
        camFwd.y = 0f;
        if (camFwd.sqrMagnitude < 0.001f) camFwd = Vector3.forward;
        camFwd.Normalize();

        Vector3 toCard = _panelRoot.transform.position - camPos;
        toCard.y = 0f;
        float angle = Vector3.Angle(camFwd, toCard);
        float dist = Vector3.Distance(_panelRoot.transform.position, camPos);

        // ONLY re-center if the user has turned far away (> 60 deg) or moved out of range (> 2.2m or < 0.6m)
        // Keeps the card 100% stationary and judder-free while reading!
        if (angle > 60f || dist > 2.2f || dist < 0.6f)
        {
            Vector3 desiredPos = camPos + camFwd * spawnDistance;
            desiredPos.y = camPos.y - 0.05f;
            Quaternion desiredRot = Quaternion.LookRotation(camFwd, Vector3.up);

            _panelRoot.transform.position = Vector3.Lerp(_panelRoot.transform.position, desiredPos, Time.unscaledDeltaTime * 6f);
            _panelRoot.transform.rotation = Quaternion.Slerp(_panelRoot.transform.rotation, desiredRot, Time.unscaledDeltaTime * 6f);
        }
    }

    /// <summary>
    /// Robustly locates the true VR headset camera, filtering out stream cameras,
    /// minimap cameras, dash cameras, and deactivated desktop cameras.
    /// </summary>
    /// <returns>The primary active VR eye <see cref="Camera"/>.</returns>
    public static Camera FindVRCamera()
    {
        // 1. First Priority: Camera with active TrackedPoseDriver (OpenXR VR Headset)
        var trackedDrivers = FindObjectsByType<UnityEngine.InputSystem.XR.TrackedPoseDriver>(FindObjectsSortMode.None);
        foreach (var driver in trackedDrivers)
        {
            if (driver == null || !driver.isActiveAndEnabled) continue;
            Camera c = driver.GetComponent<Camera>();
            if (c != null && c.isActiveAndEnabled && c.targetTexture == null && IsLegitimateVRCamera(c))
                return c;
        }

        // 2. Second Priority: Camera inside XR Origin / XR Rig hierarchy
        Transform[] allTransforms = FindObjectsByType<Transform>(FindObjectsSortMode.None);
        foreach (var t in allTransforms)
        {
            if (t.name.Contains("XR Origin") || t.name.Contains("XR Rig"))
            {
                Camera[] xrCams = t.GetComponentsInChildren<Camera>(true);
                foreach (var c in xrCams)
                {
                    if (c.isActiveAndEnabled && c.targetTexture == null && IsLegitimateVRCamera(c))
                        return c;
                }
            }
        }

        // 3. Third Priority: Active Camera tagged MainCamera that is legitimate
        Camera[] allCameras = FindObjectsByType<Camera>(FindObjectsSortMode.None);
        foreach (var c in allCameras)
        {
            if (c.isActiveAndEnabled && c.CompareTag("MainCamera") && c.targetTexture == null && IsLegitimateVRCamera(c))
            {
                return c;
            }
        }

        // 4. Fallback: Any active legitimate scene camera
        foreach (var c in allCameras)
        {
            if (c.isActiveAndEnabled && c.targetTexture == null && IsLegitimateVRCamera(c))
            {
                return c;
            }
        }

        return Camera.main;
    }

    /// <summary>
    /// Filters out non-player cameras (e.g. video streaming WHIP, mini-maps, FPV cameras, or depth cameras).
    /// </summary>
    /// <param name="c">Camera component to test.</param>
    /// <returns>True if the camera represents the player's true VR eye viewport.</returns>
    private static bool IsLegitimateVRCamera(Camera c)
    {
        if (c == null) return false;
        string name = c.gameObject.name.ToLowerInvariant();
        if (name.Contains("stream") || name.Contains("minimap") || name.Contains("dash") ||
            name.Contains("fpv") || name.Contains("overview") || name.Contains("depth") || name.Contains("wall"))
        {
            return false;
        }
        return true;
    }

    /// <summary>
    /// Firmly anchors the briefing card in space directly in front of the VR camera.
    /// Parents to the XR Rig so moving the rig maintains relative distance with zero head judder.
    /// </summary>
    private void AnchorCardInFrontOfUser()
    {
        if (_vrCamera == null) _vrCamera = FindVRCamera();
        if (_vrCamera == null || _panelRoot == null) return;

        Vector3 camPos = _vrCamera.transform.position;
        Vector3 camFwd = _vrCamera.transform.forward;
        camFwd.y = 0f;
        if (camFwd.sqrMagnitude < 0.001f) camFwd = Vector3.forward;
        camFwd.Normalize();

        Vector3 targetPos = camPos + camFwd * spawnDistance;
        targetPos.y = camPos.y - 0.05f;

        _panelRoot.transform.position = targetPos;
        _panelRoot.transform.rotation = Quaternion.LookRotation(camFwd, Vector3.up);

        // Parent to XR Rig / Camera parent so room-scale movements move with player,
        // but head rotation does NOT move the card
        Transform rigParent = _vrCamera.transform.parent;
        if (rigParent != null)
        {
            _panelRoot.transform.SetParent(rigParent, true);
        }
    }

    /// <summary>
    /// Populates text badges, objectives, flight controls, and scoring tips tailored to the active mission level.
    /// </summary>
    private void ResolveMissionContent()
    {
        MissionId detectedId = mission;
        if (detectedId == MissionId.AutoDetect)
        {
            string sceneName = SceneManager.GetActiveScene().name.ToLowerInvariant();
            if (sceneName.Contains("mission1")) detectedId = MissionId.Mission1;
            else if (sceneName.Contains("mission2")) detectedId = MissionId.Mission2;
            else if (sceneName.Contains("mission3")) detectedId = MissionId.Mission3;
            else if (sceneName.Contains("mission4")) detectedId = MissionId.Mission4;
            else if (sceneName.Contains("mission5")) detectedId = MissionId.Mission5;
            else detectedId = MissionId.Mission1;
        }

        switch (detectedId)
        {
            case MissionId.Mission1:
                _activeContent = new BriefingContent
                {
                    missionBadge = "MISSION 01",
                    missionTitle = "FLIGHT FOUNDATIONS",
                    category = "BASIC FLIGHT & RING COURSE",
                    objectives = "• Take off and stabilize your quadcopter in the hover zone.\n• Fly sequentially through all green checkpoint rings.\n• Maintain smooth flight lines and complete under 60 seconds.",
                    controls = "• [LEFT STICK]  ▲/▼ Altitude Climb/Lower  |  ◄/► Yaw Rotate\n• [RIGHT STICK] ▲/▼ Pitch Forward/Back  |  ◄/► Roll Strafe\n• Click Left Stick (L3): Recenter Headset View\n• Left 'X' / Grip: Toggle FPV / 3rd-Person Chase View\n• Controller 'B' Button / Esc: Return to Main Menu",
                    gradingTips = "Final grade is based on rings cleared (10 pts) and completion time."
                };
                break;

            case MissionId.Mission2:
                _activeContent = new BriefingContent
                {
                    missionBadge = "MISSION 02",
                    missionTitle = "SURVEILLANCE & PURSUIT",
                    category = "URBAN TARGET TRACKING",
                    objectives = "• Hostile drone detected in the metropolitan district.\n• Intercept and shadow the target within 20 meters.\n• Maintain visual tracking without crashing into city structures.",
                    controls = "• [LEFT STICK]  ▲/▼ Altitude Climb/Lower  |  ◄/► Yaw Rotate\n• [RIGHT STICK] ▲/▼ Pitch Forward/Back  |  ◄/► Roll Strafe\n• Click Left Stick (L3): Recenter Headset View\n• Left 'X' / Grip: Toggle FPV / 3rd-Person Chase View\n• Controller 'B' Button / Esc: Return to Main Menu",
                    gradingTips = "Stay within 20m of the target. Proximity tracking earns maximum grade."
                };
                break;

            case MissionId.Mission3:
                _activeContent = new BriefingContent
                {
                    missionBadge = "MISSION 03",
                    missionTitle = "AUTONOMOUS FLIGHT PLANNER",
                    category = "WAYPOINT ROUTE DESIGN",
                    objectives = "• Examine the 3D holographic tabletop map of the sector.\n• Point laser and press Trigger to plot consecutive waypoints.\n• Connect launch pad through all survey zones to the target.\n• Press Execute to launch automated UAV flight plan.",
                    controls = "• Laser + Trigger: Place flight waypoints on tabletop map\n• Menu / Primary Button ('A'): Execute flight plan\n• Controller 'B' Button / Esc: Return to Main Menu",
                    gradingTips = "Ensure the flight path passes through all target survey zones."
                };
                break;

            case MissionId.Mission4:
                _activeContent = new BriefingContent
                {
                    missionBadge = "MISSION 04",
                    missionTitle = "DRONE THEORY & REGULATIONS",
                    category = "PILOT CERTIFICATION EXAM",
                    objectives = "• Official pilot theory examination covering airspace rules.\n• Answer 5 multiple-choice questions on drone safety and physics.\n• Achieve 80% or higher to earn your certified pilot badge.",
                    controls = "• Right Controller Laser: Point at answer options (A, B, C, or D)\n• Trigger: Select and lock in answer\n• Controller 'B' Button / Esc: Return to Main Menu",
                    gradingTips = "Score at least 4 out of 5 correct answers to pass certification."
                };
                break;

            case MissionId.Mission5:
                _activeContent = new BriefingContent
                {
                    missionBadge = "MISSION 05",
                    missionTitle = "SWARM FLEET COMMAND",
                    category = "MULTI-UAV OPERATIONS & FAIL-SAFE",
                    objectives = "• Command a 3-drone search and rescue swarm fleet.\n• Assign each drone to a unique surveillance sector (A, B, or C).\n• Launch swarm and monitor fleet telemetry.\n• Stand by for emergency fail-safe protocol if an alarm sounds!",
                    controls = "• Laser Pointer: Select Drone and Sector on the interactive console\n• Launch Button: Dispatches the swarm once all sectors are assigned\n• Emergency Button: Activates fail-safe return for malfunctioning drone\n• Controller 'B' Button / Esc: Return to Main Menu",
                    gradingTips = "Successfully deploy the swarm and react rapidly to in-flight emergency."
                };
                break;

            default:
                _activeContent = customContent ?? new BriefingContent();
                break;
        }
    }

    /// <summary>
    /// Disables drone flight physics and halts enemy drone movement until the player confirms ready.
    /// </summary>
    private void DisarmSimulation()
    {
        if (ServiceLocator.TryGet<DroneController>(out var playerDrone)) playerDrone.SetFlightEnabled(false);

        EnemyDroneWaypoint enemy = FindFirstObjectByType<EnemyDroneWaypoint>();
        if (enemy != null) enemy.SetPaused(true);
    }

    /// <summary>
    /// Constructs the world-space holographic UI panel and positions it in front of the player's VR camera.
    /// Sets up frosted glass background, outlines, title badge, objective descriptions, controls manual, scoring tips, and ready prompt.
    /// </summary>
    private void CreateHolographicCard()
    {
        _panelRoot = new GameObject("VR_MissionBriefingCard");

        Vector3 spawnPos = Vector3.forward * spawnDistance + Vector3.up * 0.05f;
        Quaternion spawnRot = Quaternion.identity;

        if (_vrCamera != null)
        {
            Vector3 camForward = _vrCamera.transform.forward;
            camForward.y = 0f;
            if (camForward.sqrMagnitude < 0.001f) camForward = Vector3.forward;
            camForward.Normalize();

            spawnPos = _vrCamera.transform.position + camForward * spawnDistance;
            spawnPos.y = _vrCamera.transform.position.y - 0.05f;
            spawnRot = Quaternion.LookRotation(camForward, Vector3.up);
        }

        _panelRoot.transform.position = spawnPos;
        _panelRoot.transform.rotation = spawnRot;
        _panelRoot.transform.localScale = Vector3.one * 0.0014f;

        Canvas canvas = _panelRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 6000;

        _canvasGroup = _panelRoot.AddComponent<CanvasGroup>();

        RectTransform rootRt = _panelRoot.GetComponent<RectTransform>();
        rootRt.sizeDelta = new Vector2(880f, 660f);

        // 1. Dark frosted glass background
        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(_panelRoot.transform, false);
        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.color = new Color(0.03f, 0.06f, 0.12f, 0.94f);
        bgImg.raycastTarget = false;
        RectTransform bgRt = bgObj.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.sizeDelta = Vector2.zero;

        // 2. Cybernetic Border Outline
        Outline outline = bgObj.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0.8f, 1f, 0.6f);
        outline.effectDistance = new Vector2(2f, 2f);

        Font defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (defaultFont == null) defaultFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

        // 3. Header: Mission Badge & Title
        GameObject headerObj = new GameObject("Header");
        headerObj.transform.SetParent(_panelRoot.transform, false);
        Text headerText = headerObj.AddComponent<Text>();
        headerText.font = defaultFont;
        headerText.text = $"<color=#00E5FF><b>[{_activeContent.missionBadge}]</b></color>  <b>{_activeContent.missionTitle}</b>\n<size=16><color=#7FA8D0>{_activeContent.category}</color></size>";
        headerText.fontSize = 24;
        headerText.alignment = TextAnchor.MiddleCenter;
        headerText.color = Color.white;
        headerText.supportRichText = true;
        headerText.raycastTarget = false;
        RectTransform headerRt = headerObj.GetComponent<RectTransform>();
        headerRt.anchoredPosition = new Vector2(0f, 255f);
        headerRt.sizeDelta = new Vector2(800f, 75f);

        // 4. Section 1: Objectives (What to do)
        GameObject objBlock = new GameObject("ObjectivesBlock");
        objBlock.transform.SetParent(_panelRoot.transform, false);
        Text objText = objBlock.AddComponent<Text>();
        objText.font = defaultFont;
        objText.text = $"<color=#00E5FF><b>► MISSION OBJECTIVES (WHAT TO DO):</b></color>\n{_activeContent.objectives}";
        objText.fontSize = 19;
        objText.alignment = TextAnchor.UpperLeft;
        objText.color = new Color(0.92f, 0.95f, 1f, 1f);
        objText.supportRichText = true;
        objText.raycastTarget = false;
        RectTransform objRt = objBlock.GetComponent<RectTransform>();
        objRt.anchoredPosition = new Vector2(0f, 150f);
        objRt.sizeDelta = new Vector2(800f, 110f);

        // 5. Section 2: Controls & Actions (How to act)
        GameObject ctrlBlock = new GameObject("ControlsBlock");
        ctrlBlock.transform.SetParent(_panelRoot.transform, false);
        Text ctrlText = ctrlBlock.AddComponent<Text>();
        ctrlText.font = defaultFont;
        ctrlText.text = $"<color=#FFD700><b>► CONTROLS & FLIGHT MANUAL:</b></color>\n{_activeContent.controls}";
        ctrlText.fontSize = 18;
        ctrlText.lineSpacing = 1.15f;
        ctrlText.alignment = TextAnchor.UpperLeft;
        ctrlText.color = new Color(0.92f, 0.95f, 1f, 1f);
        ctrlText.supportRichText = true;
        ctrlText.raycastTarget = false;
        RectTransform ctrlRt = ctrlBlock.GetComponent<RectTransform>();
        ctrlRt.anchoredPosition = new Vector2(0f, 15f);
        ctrlRt.sizeDelta = new Vector2(800f, 135f);

        // 6. Section 3: Grading / Tips
        GameObject tipBlock = new GameObject("TipsBlock");
        tipBlock.transform.SetParent(_panelRoot.transform, false);
        Text tipText = tipBlock.AddComponent<Text>();
        tipText.font = defaultFont;
        tipText.text = $"<color=#00FFAA><b>► SCORING TIP:</b></color> {_activeContent.gradingTips}";
        tipText.fontSize = 17;
        tipText.alignment = TextAnchor.UpperLeft;
        tipText.color = new Color(0.75f, 0.9f, 0.85f, 1f);
        tipText.supportRichText = true;
        tipText.raycastTarget = false;
        RectTransform tipRt = tipBlock.GetComponent<RectTransform>();
        tipRt.anchoredPosition = new Vector2(0f, -95f);
        tipRt.sizeDelta = new Vector2(800f, 50f);

        // 7. Ready Action Button & Pulsing Prompt
        GameObject readyPromptObj = new GameObject("ReadyPrompt");
        readyPromptObj.transform.SetParent(_panelRoot.transform, false);
        _promptText = readyPromptObj.AddComponent<Text>();
        _promptText.font = defaultFont;
        _promptText.text = "► PRESS TRIGGER OR 'A' WHEN READY ◄";
        _promptText.fontSize = 26;
        _promptText.fontStyle = FontStyle.Bold;
        _promptText.alignment = TextAnchor.MiddleCenter;
        _promptText.color = new Color(1f, 0.85f, 0.2f, 1f);
        _promptText.raycastTarget = false;
        RectTransform readyRt = readyPromptObj.GetComponent<RectTransform>();
        readyRt.anchoredPosition = new Vector2(0f, -170f);
        readyRt.sizeDelta = new Vector2(800f, 50f);

        // 8. Interactive Click Button for UI laser pointer
        GameObject btnObj = new GameObject("ReadyButton");
        btnObj.transform.SetParent(_panelRoot.transform, false);
        Image btnImg = btnObj.AddComponent<Image>();
        btnImg.color = new Color(0f, 0.6f, 0.8f, 0.45f);
        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = btnImg;
        btn.onClick.AddListener(ConfirmReadyAndLaunch);
        RectTransform btnRt = btnObj.GetComponent<RectTransform>();
        btnRt.anchoredPosition = new Vector2(0f, -225f);
        btnRt.sizeDelta = new Vector2(400f, 44f);

        GameObject btnLabel = new GameObject("BtnLabel");
        btnLabel.transform.SetParent(btnObj.transform, false);
        Text btnLabelText = btnLabel.AddComponent<Text>();
        btnLabelText.font = defaultFont;
        btnLabelText.text = "START MISSION (CLICK / TRIGGER)";
        btnLabelText.fontSize = 18;
        btnLabelText.fontStyle = FontStyle.Bold;
        btnLabelText.alignment = TextAnchor.MiddleCenter;
        btnLabelText.color = Color.white;
        btnLabelText.raycastTarget = false;
        RectTransform btnLabelRt = btnLabel.GetComponent<RectTransform>();
        btnLabelRt.anchorMin = Vector2.zero;
        btnLabelRt.anchorMax = Vector2.one;
        btnLabelRt.sizeDelta = Vector2.zero;
    }

    /// <summary>
    /// Unity Update callback. Drives prompt glow pulse and polls for ready confirmation inputs.
    /// </summary>
    private void Update()
    {
        if (_isReady) return;

        // Smooth pulsing glow on ready prompt
        if (_promptText != null)
        {
            float pulse = Mathf.PingPong(Time.unscaledTime * 2.2f, 0.4f) + 0.6f;
            _promptText.color = new Color(1f, 0.85f, 0.2f, pulse);
        }

        // Check user input: VR Controllers, Gamepad, Keyboard, Mouse
        if (CheckUserInputReady())
        {
            ConfirmReadyAndLaunch();
        }
    }

    /// <summary>
    /// Checks all input modalities (VR controllers, gamepad buttons, keyboard, mouse) for mission launch confirmation.
    /// </summary>
    /// <returns><c>true</c> if any confirmed input event is detected this frame; otherwise <c>false</c>.</returns>
    private bool CheckUserInputReady()
    {
        // 1. VR Controllers (Right & Left)
        if (Time.unscaledTime >= _nextDeviceCheckTime)
        {
            _nextDeviceCheckTime = Time.unscaledTime + 0.15f;
            _cachedVRDevices.Clear();
            UnityEngine.XR.InputDevices.GetDevicesWithCharacteristics(
                UnityEngine.XR.InputDeviceCharacteristics.Controller, _cachedVRDevices);
        }

        for (int i = 0; i < _cachedVRDevices.Count; i++)
        {
            var device = _cachedVRDevices[i];
            if (!device.isValid) continue;

            if (device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.triggerButton, out bool triggerBtn) && triggerBtn)
                return true;
            if (device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.trigger, out float triggerVal) && triggerVal > 0.5f)
                return true;
            if (device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton, out bool primaryBtn) && primaryBtn)
                return true;
        }

        // 2. Gamepad
        var gp = Gamepad.current;
        if (gp != null)
        {
            if (gp.buttonSouth.wasPressedThisFrame || gp.rightTrigger.wasPressedThisFrame || gp.leftTrigger.wasPressedThisFrame)
                return true;
        }

        // 3. Keyboard & Mouse (for Play Mode & PC testing)
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)
                return true;
        }

        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame)
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// Confirms that the player is ready, enables drone flight systems, unpauses targets/timers,
    /// fires the <see cref="OnMissionReady"/> event, and begins panel fade-out.
    /// </summary>
    public void ConfirmReadyAndLaunch()
    {
        if (_isReady) return;
        _isReady = true;

        if (_promptText != null)
        {
            _promptText.text = "● SYSTEMS ARMED - COMMENCING MISSION!";
            _promptText.color = new Color(0f, 1f, 0.5f, 1f);
        }

        VRHapticFeedback.Success();

        // 1. Arm player drone flight controls
        if (ServiceLocator.TryGet<DroneController>(out var playerDrone))
        {
            playerDrone.SetFlightEnabled(true);
        }

        // 2. Unpause enemy drone if pursuit mission
        EnemyDroneWaypoint enemy = FindFirstObjectByType<EnemyDroneWaypoint>();
        if (enemy != null)
        {
            enemy.SetPaused(false);
        }

        // 3. Start Mission 1 Timer freshly (zero penalty for reading time)
        if (GameManager.instance != null)
        {
            GameManager.instance.StartMissionTimer();
        }

        // 4. Start Mission 2 if FollowMissionManager present
        if (ServiceLocator.TryGet<FollowMissionManager>(out var mission2Mgr))
        {
            mission2Mgr.StartMission();
        }

        OnMissionReady?.Invoke();

        StartCoroutine(FadeOutRoutine());
    }

    /// <summary>
    /// Coroutine that smoothly fades the briefing panel canvas out to transparent and destroys the briefing object.
    /// </summary>
    /// <returns>Enumerator for coroutine execution.</returns>
    private IEnumerator FadeOutRoutine()
    {
        yield return new WaitForSecondsRealtime(0.25f);

        if (_canvasGroup != null)
        {
            float elapsed = 0f;
            while (elapsed < fadeOutDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                _canvasGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / fadeOutDuration);
                yield return null;
            }
        }

        if (_panelRoot != null)
        {
            Destroy(_panelRoot);
        }

        Destroy(gameObject);
    }

    /// <summary>
    /// Unity OnDestroy callback. Safety cleanup that re-arms player flight controls and enemy waypoints
    /// in case the briefing object was destroyed prematurely.
    /// </summary>
    private void OnDestroy()
    {
        if (ServiceLocator.TryGet<DroneController>(out var playerDrone)) playerDrone.SetFlightEnabled(true);

        EnemyDroneWaypoint enemy = FindFirstObjectByType<EnemyDroneWaypoint>();
        if (enemy != null) enemy.SetPaused(false);
    }
}
