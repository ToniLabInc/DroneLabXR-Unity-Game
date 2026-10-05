using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.XR;

/// <summary>
/// Dedicated VR Holographic Briefing & Ready Screen for Mission 2.
/// 
/// Solves startup disorientation and user control:
/// 1. Accurately locates the true VR headset camera and centers directly at eye level (1.30m).
/// 2. Features smooth Lazy Follow so the note remains in comfortable view regardless of head orientation.
/// 3. Holds the enemy drone stationary at launch so it doesn't fly away while the user is reading.
/// 4. Disarms player flight controls so the drone stays stable until the user is ready.
/// 5. Displays a clean, holographic mission briefing card explaining:
///    - Mission directive & tracking rules (stay within 20m).
///    - Complete flight controls (Throttle, Pitch, Roll, Yaw, Camera Switch).
/// 6. WAITS INDEFINITELY until the user tells the game they are READY:
///    - Listens for VR Trigger pull, Button 'A', Gamepad, Keyboard (Space/Enter), or pointer click.
/// 7. Launches pursuit smoothly when ready, fading out the briefing card.
/// </summary>
public class Mission2LoadingScreen : MonoBehaviour
{
    [Header("Briefing Text")]
    public string missionTitle = "MISSION 2: SURVEILLANCE & PURSUIT";
    [TextArea(2, 4)]
    public string missionDirective = "Hostile quadcopter detected in the urban district.\nIntercept target and maintain tracking within 20 meters.\nAvoid building collisions and keep continuous line-of-sight.";

    [Header("Timing & Transition")]
    [Tooltip("Comfortable reading distance in meters directly in front of the VR camera.")]
    public float spawnDistance = 1.30f;
    [Tooltip("How fast the loading panel fades out when pursuit begins.")]
    public float panelFadeOutDuration = 0.4f;

    [Header("References (Auto-detected if unassigned)")]
    public FollowMissionManager missionManager;
    public EnemyDroneWaypoint enemyDrone;
    public DroneController playerDrone;

    [Header("Optional Inspector UI")]
    [Tooltip("Optional Canvas in scene. If not assigned, a lightweight VR canvas is created automatically.")]
    public Canvas customBriefingCanvas;

    private GameObject _panelRoot;
    private CanvasGroup _panelCanvasGroup;
    private Text _statusText;
    private Text _countdownText;
    private bool _hasLaunched = false;
    private Camera _vrCamera;
    private bool _hasPositionedOnce = false;

    private readonly List<UnityEngine.XR.InputDevice> _cachedVRDevices = new List<UnityEngine.XR.InputDevice>();
    private float _nextDeviceCheckTime = 0f;

    public bool IsComplete => _hasLaunched;

    private void Awake()
    {
        if (missionManager == null) missionManager = FindFirstObjectByType<FollowMissionManager>();
        if (enemyDrone == null) enemyDrone = FindFirstObjectByType<EnemyDroneWaypoint>();
        if (playerDrone == null) playerDrone = FindFirstObjectByType<DroneController>();

        // Temporarily pause the enemy drone so it doesn't escape before the player starts
        if (enemyDrone != null) enemyDrone.SetPaused(true);
        if (playerDrone != null) playerDrone.SetFlightEnabled(false);
    }

    private void Start()
    {
        _vrCamera = VRMissionBriefing.FindVRCamera();

        try
        {
            if (customBriefingCanvas != null)
            {
                _panelRoot = customBriefingCanvas.gameObject;
                _panelCanvasGroup = customBriefingCanvas.GetComponent<CanvasGroup>();
            }
            else
            {
                CreateSafeBriefingPanel();
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("[Mission2LoadingScreen] Warning creating briefing panel: " + ex.Message);
        }
    }

    private void LateUpdate()
    {
        if (_hasLaunched || _panelRoot == null) return;
        UpdateCardPosition();
    }

    private void UpdateCardPosition()
    {
        if (_vrCamera == null)
        {
            _vrCamera = VRMissionBriefing.FindVRCamera();
            if (_vrCamera == null) return;
        }

        Vector3 camPos = _vrCamera.transform.position;
        Vector3 camFwd = _vrCamera.transform.forward;
        camFwd.y = 0f;
        if (camFwd.sqrMagnitude < 0.001f) camFwd = Vector3.forward;
        camFwd.Normalize();

        Vector3 desiredPos = camPos + camFwd * spawnDistance;
        desiredPos.y = camPos.y - 0.05f;

        Quaternion desiredRot = Quaternion.LookRotation(camFwd, Vector3.up);

        if (!_hasPositionedOnce)
        {
            _panelRoot.transform.position = desiredPos;
            _panelRoot.transform.rotation = desiredRot;
            _hasPositionedOnce = true;
        }
        else
        {
            Vector3 toCard = _panelRoot.transform.position - camPos;
            toCard.y = 0f;
            float angle = Vector3.Angle(camFwd, toCard);
            float dist = Vector3.Distance(_panelRoot.transform.position, desiredPos);

            if (angle > 20f || dist > 0.35f)
            {
                _panelRoot.transform.position = Vector3.Lerp(_panelRoot.transform.position, desiredPos, Time.unscaledDeltaTime * 4.5f);
                _panelRoot.transform.rotation = Quaternion.Slerp(_panelRoot.transform.rotation, desiredRot, Time.unscaledDeltaTime * 4.5f);
            }
            else
            {
                Vector3 lookDir = _panelRoot.transform.position - camPos;
                if (lookDir.sqrMagnitude > 0.001f)
                {
                    _panelRoot.transform.rotation = Quaternion.LookRotation(lookDir, Vector3.up);
                }
            }
        }
    }

    private void Update()
    {
        if (_hasLaunched) return;

        // Smooth pulsating glow on ready prompt
        if (_countdownText != null)
        {
            float pulse = Mathf.PingPong(Time.unscaledTime * 2.2f, 0.4f) + 0.6f;
            _countdownText.color = new Color(1f, 0.85f, 0.2f, pulse);
        }

        // Check user input: VR Controllers, Gamepad, Keyboard, Mouse
        if (CheckUserReadyInput())
        {
            LaunchPursuit();
        }
    }

    private bool CheckUserReadyInput()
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

    private void CreateSafeBriefingPanel()
    {
        _panelRoot = new GameObject("Mission2_BriefingCard");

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
            _hasPositionedOnce = true;
        }

        _panelRoot.transform.position = spawnPos;
        _panelRoot.transform.rotation = spawnRot;
        _panelRoot.transform.localScale = Vector3.one * 0.0014f;

        Canvas canvas = _panelRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 6000;

        _panelCanvasGroup = _panelRoot.AddComponent<CanvasGroup>();

        RectTransform rootRt = _panelRoot.GetComponent<RectTransform>();
        rootRt.sizeDelta = new Vector2(860f, 580f);

        // 1. Dark semi-transparent cybernetic background
        GameObject bgObj = new GameObject("BackgroundPanel");
        bgObj.transform.SetParent(_panelRoot.transform, false);
        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.color = new Color(0.03f, 0.06f, 0.12f, 0.94f);
        bgImg.raycastTarget = false;
        RectTransform bgRt = bgObj.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.sizeDelta = Vector2.zero;

        // Border Outline
        Outline outline = bgObj.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0.8f, 1f, 0.6f);
        outline.effectDistance = new Vector2(2f, 2f);

        // Font
        Font defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (defaultFont == null) defaultFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

        // 2. Title Header
        GameObject titleObj = new GameObject("TitleText");
        titleObj.transform.SetParent(_panelRoot.transform, false);
        Text titleText = titleObj.AddComponent<Text>();
        titleText.font = defaultFont;
        titleText.text = $"<color=#00E5FF><b>[MISSION 02]</b></color>  <b>{missionTitle}</b>\n<size=16><color=#7FA8D0>URBAN TARGET TRACKING</color></size>";
        titleText.fontSize = 24;
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.color = Color.white;
        titleText.supportRichText = true;
        titleText.raycastTarget = false;
        RectTransform titleRt = titleObj.GetComponent<RectTransform>();
        titleRt.anchoredPosition = new Vector2(0f, 220f);
        titleRt.sizeDelta = new Vector2(800f, 75f);

        // 3. Directive Text (What to do)
        GameObject dirObj = new GameObject("DirectiveText");
        dirObj.transform.SetParent(_panelRoot.transform, false);
        Text dirText = dirObj.AddComponent<Text>();
        dirText.font = defaultFont;
        dirText.text = $"<color=#00E5FF><b>► MISSION OBJECTIVES (WHAT TO DO):</b></color>\n{missionDirective}";
        dirText.fontSize = 19;
        dirText.alignment = TextAnchor.UpperLeft;
        dirText.color = new Color(0.92f, 0.95f, 1f, 1f);
        dirText.supportRichText = true;
        dirText.raycastTarget = false;
        RectTransform dirRt = dirObj.GetComponent<RectTransform>();
        dirRt.anchoredPosition = new Vector2(0f, 110f);
        dirRt.sizeDelta = new Vector2(780f, 110f);

        // 4. Controls Text (How to act)
        GameObject ctrlObj = new GameObject("ControlsText");
        ctrlObj.transform.SetParent(_panelRoot.transform, false);
        Text ctrlText = ctrlObj.AddComponent<Text>();
        ctrlText.font = defaultFont;
        ctrlText.text = "<color=#FFD700><b>► CONTROLS & FLIGHT MANUAL:</b></color>\n" +
                        "• Left Stick: Throttle (Altitude Up/Down) & Yaw (Turn Left/Right)\n" +
                        "• Right Stick: Pitch (Forward/Back) & Roll (Bank Left/Right)\n" +
                        "• Right Grip: Toggle FPV / 3rd-Person Chase Camera\n" +
                        "• Right Controller 'B' Button / Esc: Return to Main Menu";
        ctrlText.fontSize = 19;
        ctrlText.alignment = TextAnchor.UpperLeft;
        ctrlText.color = new Color(0.92f, 0.95f, 1f, 1f);
        ctrlText.supportRichText = true;
        ctrlText.raycastTarget = false;
        RectTransform ctrlRt = ctrlObj.GetComponent<RectTransform>();
        ctrlRt.anchoredPosition = new Vector2(0f, -20f);
        ctrlRt.sizeDelta = new Vector2(780f, 105f);

        // 5. Tips Text
        GameObject tipObj = new GameObject("TipsText");
        tipObj.transform.SetParent(_panelRoot.transform, false);
        Text tipText = tipObj.AddComponent<Text>();
        tipText.font = defaultFont;
        tipText.text = "<color=#00FFAA><b>► SCORING TIP:</b></color> Stay within 20m of the target. Proximity tracking earns maximum grade.";
        tipText.fontSize = 17;
        tipText.alignment = TextAnchor.UpperLeft;
        tipText.color = new Color(0.75f, 0.9f, 0.85f, 1f);
        tipText.supportRichText = true;
        tipText.raycastTarget = false;
        RectTransform tipRt = tipObj.GetComponent<RectTransform>();
        tipRt.anchoredPosition = new Vector2(0f, -120f);
        tipRt.sizeDelta = new Vector2(780f, 50f);

        // 6. Ready Action Prompt
        GameObject countObj = new GameObject("CountdownText");
        countObj.transform.SetParent(_panelRoot.transform, false);
        _countdownText = countObj.AddComponent<Text>();
        _countdownText.font = defaultFont;
        _countdownText.text = "► PRESS TRIGGER OR 'A' WHEN READY ◄";
        _countdownText.fontSize = 26;
        _countdownText.fontStyle = FontStyle.Bold;
        _countdownText.alignment = TextAnchor.MiddleCenter;
        _countdownText.color = new Color(1f, 0.85f, 0.2f, 1f);
        _countdownText.raycastTarget = false;
        RectTransform countRt = countObj.GetComponent<RectTransform>();
        countRt.anchoredPosition = new Vector2(0f, -195f);
        countRt.sizeDelta = new Vector2(800f, 50f);

        // 7. Interactive Click Button
        GameObject btnObj = new GameObject("ReadyButton");
        btnObj.transform.SetParent(_panelRoot.transform, false);
        Image btnImg = btnObj.AddComponent<Image>();
        btnImg.color = new Color(0f, 0.6f, 0.8f, 0.45f);
        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = btnImg;
        btn.onClick.AddListener(LaunchPursuit);
        RectTransform btnRt = btnObj.GetComponent<RectTransform>();
        btnRt.anchoredPosition = new Vector2(0f, -245f);
        btnRt.sizeDelta = new Vector2(400f, 44f);

        GameObject btnLabel = new GameObject("BtnLabel");
        btnLabel.transform.SetParent(btnObj.transform, false);
        Text btnLabelText = btnLabel.AddComponent<Text>();
        btnLabelText.font = defaultFont;
        btnLabelText.text = "LAUNCH PURSUIT (CLICK / TRIGGER)";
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

    public void LaunchPursuit()
    {
        if (_hasLaunched) return;
        _hasLaunched = true;

        if (_countdownText != null)
        {
            _countdownText.text = "● SYSTEMS ARMED - COMMENCING PURSUIT!";
            _countdownText.color = new Color(0f, 1f, 0.5f, 1f);
        }

        VRHapticFeedback.Success();

        // 1. Arm player drone flight controls
        if (playerDrone != null)
        {
            playerDrone.SetFlightEnabled(true);
        }
        else
        {
            DroneController dc = FindFirstObjectByType<DroneController>();
            if (dc != null) dc.SetFlightEnabled(true);
        }

        // 2. Unpause enemy drone waypoint route
        if (enemyDrone != null)
        {
            enemyDrone.SetPaused(false);
        }
        else
        {
            EnemyDroneWaypoint ed = FindFirstObjectByType<EnemyDroneWaypoint>();
            if (ed != null) ed.SetPaused(false);
        }

        // 3. Start Mission
        if (missionManager != null)
        {
            missionManager.StartMission();
        }
        else
        {
            FollowMissionManager mm = FindFirstObjectByType<FollowMissionManager>();
            if (mm != null) mm.StartMission();
        }

        StartCoroutine(FadeOutPanelRoutine());
    }

    private IEnumerator FadeOutPanelRoutine()
    {
        yield return new WaitForSecondsRealtime(0.25f);

        if (_panelCanvasGroup != null)
        {
            float elapsed = 0f;
            while (elapsed < panelFadeOutDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                _panelCanvasGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / panelFadeOutDuration);
                yield return null;
            }
        }

        if (_panelRoot != null)
        {
            Destroy(_panelRoot);
        }

        Destroy(this);
    }

    private void OnDestroy()
    {
        // Safety guard: ensure flight is never left disabled when this component is destroyed
        if (playerDrone != null) playerDrone.SetFlightEnabled(true);
        if (enemyDrone != null) enemyDrone.SetPaused(false);
    }
}
