using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    [Header("Score Settings")]
    public int currentScore = 0;
    public int maxScore = 10;
    
    [Header("Grading & Time Settings")]
    [Tooltip("How many seconds they have before losing points")]
    public float targetTimeInSeconds = 60f; 
    [Tooltip("How many percentage points they lose per extra second")]
    public float penaltyPerSecondOver = 0.5f; 
    
    [Header("Autopilot / Automation")]
    [Tooltip("If true, the drone will automatically fly through all zones and rings on mission start.")]
    public bool autoPlayMission = false;

    private Coroutine autopilotCoroutine;
    public bool isAutopilotActive { get; private set; } = false;

    // This will secretly track how long they've been playing
    private float missionStartTime;
    
    [Header("UI Settings")]
    public TextMeshProUGUI instructionText;
    
    [Header("Scene Settings")]
    public string mainMenuSceneName = "Menu";
    
    [Header("Input Settings")]
    public InputActionReference menuButton;
    
    void Awake()
    {
        if (instance == null) instance = this;
        else Destroy(gameObject);

        // Lock to 90 FPS on Meta Quest 3S to minimize Median MTP latency
        Application.targetFrameRate = 90;
    }
    
    void Start()
    {
        // Record the exact time the mission started
        missionStartTime = Time.time;
        
        // Guard against division by zero in grade calculations
        if (maxScore <= 0)
        {
            Debug.LogError("GameManager: maxScore must be greater than 0! Defaulting to 1.");
            maxScore = 1;
        }

        if (autoPlayMission)
        {
            StartAutopilot();
        }
    }

    /// <summary>
    /// Resets the mission start time to the current moment when the user confirms ready.
    /// Ensures zero time penalty is accrued while reading the mission briefing card.
    /// </summary>
    public void StartMissionTimer()
    {
        missionStartTime = Time.time;
        Debug.Log($"[GameManager] Mission timer started fresh at {missionStartTime:F2}s");
    }

    public void ShowInstruction(string message)
    {
        if (instructionText != null) instructionText.text = message;
    }

    public void AddPoint()
    {
        currentScore++;
        Debug.Log($"Score is now: {currentScore} / {maxScore}");

        if (currentScore >= maxScore)
        {
            LevelComplete();
        }
    }

    private float CalculateGrade()
    {
        float timeTaken = Time.time - missionStartTime;
        float baseGrade = ((float)currentScore / maxScore) * 100f;
        float secondsOver = Mathf.Max(0f, timeTaken - targetTimeInSeconds);
        float timePenalty = secondsOver * penaltyPerSecondOver;
        float finalGrade = Mathf.Clamp(baseGrade - timePenalty, 0f, 100f);
        
        Debug.Log($"Time: {timeTaken}s. Base: {baseGrade}. Penalty: {timePenalty}. Final: {finalGrade}");
        return finalGrade;
    }

    private void LevelComplete()
    {
        float finalGrade = CalculateGrade();
        float timeTaken = Time.time - missionStartTime;

        VRHapticFeedback.Success();

        ShowInstruction($"Mission Complete!\nTime: {timeTaken.ToString("F1")}s\nGrade: {finalGrade.ToString("F1")}%\nUploading...");

        // Send it to the Session Manager using your modern Find command!
        SessionManager session = FindFirstObjectByType<SessionManager>();
        
        if (session != null)
        {
            session.EndSessionAndSubmitGrade(finalGrade, "completed", () => VRScreenFader.FadeOutAndLoadScene(mainMenuSceneName, 0.4f));
        }
        else
        {
            VRScreenFader.FadeOutAndLoadScene(mainMenuSceneName, 0.4f);
        }
    }
    private System.Collections.Generic.List<UnityEngine.XR.InputDevice> cachedVRDevices = new System.Collections.Generic.List<UnityEngine.XR.InputDevice>();
    private bool _isVRBButtonPressed = false;

    private void Update()
    {
        // Exit on 'B' button (Keyboard B/Esc, Gamepad B/buttonEast, VR Right Controller B)
        var kb = Keyboard.current;
        var gp = Gamepad.current;

        bool exitRequested = false;

        if (kb != null)
        {
            if (kb.bKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)
                exitRequested = true;

            // Automation shortcuts: 'P' to toggle full Autopilot flight, 'O' / F10 for Instant Auto-Complete
            if (kb.pKey.wasPressedThisFrame)
            {
                ToggleAutopilot();
            }
            if (kb.oKey.wasPressedThisFrame || kb.f10Key.wasPressedThisFrame)
            {
                InstantComplete();
            }
        }

        if (gp != null && gp.buttonEast.wasPressedThisFrame)
        {
            exitRequested = true;
        }

        // VR Right Controller Secondary Button ('B')
        cachedVRDevices.Clear();
        UnityEngine.XR.InputDevices.GetDevicesWithCharacteristics(
            UnityEngine.XR.InputDeviceCharacteristics.Right | UnityEngine.XR.InputDeviceCharacteristics.Controller, 
            cachedVRDevices);

        if (cachedVRDevices.Count > 0)
        {
            if (cachedVRDevices[0].TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton, out bool isPressed) && isPressed)
            {
                if (!_isVRBButtonPressed)
                {
                    _isVRBButtonPressed = true;
                    exitRequested = true;
                }
            }
            else
            {
                _isVRBButtonPressed = false;
            }
        }

        if (exitRequested)
        {
            ExitMission();
        }
    }
    
    private void OnEnable()
    {
        if (menuButton != null)
        {
            menuButton.action.Enable();
            menuButton.action.performed += GoToMainMenu; 
        }
    }

    private void OnDisable()
    {
        if (menuButton != null)
        {
            menuButton.action.Disable();
            menuButton.action.performed -= GoToMainMenu; 
        }
    }

    private void GoToMainMenu(InputAction.CallbackContext context)
    {
        ExitMission();
    }

    public void ExitMission()
    {
        VRHapticFeedback.Click();
        Debug.Log("B Button Pressed! Aborting Mission 1...");
        Time.timeScale = 1f; 
        ShowInstruction("Aborting Mission...\nSaving current progress...");
        
        if (string.IsNullOrEmpty(AuthManager.UserId))
        {
            Debug.LogError("CRITICAL: No User ID found. Did you skip the login screen?");
            VRScreenFader.FadeOutAndLoadScene(mainMenuSceneName, 0.4f);
            return;
        }
        
        // Even if they quit early, we apply the exact same time formula to their partial score!
        float finalGrade = CalculateGrade();
        
        SessionManager session = FindFirstObjectByType<SessionManager>();
        if (session != null) session.EndSessionAndSubmitGrade(finalGrade, "aborted", () => VRScreenFader.FadeOutAndLoadScene(mainMenuSceneName, 0.4f));
        else VRScreenFader.FadeOutAndLoadScene(mainMenuSceneName, 0.4f);
    }

    // ─────────────────────────────────────────────
    //  Mission 1 Automation & Autopilot System
    // ─────────────────────────────────────────────

    public void ToggleAutopilot()
    {
        if (isAutopilotActive) StopAutopilot();
        else StartAutopilot();
    }

    public void StartAutopilot()
    {
        if (isAutopilotActive) return;
        isAutopilotActive = true;
        autopilotCoroutine = StartCoroutine(AutopilotRoutine());
    }

    public void StopAutopilot()
    {
        if (!isAutopilotActive) return;
        isAutopilotActive = false;
        if (autopilotCoroutine != null)
        {
            StopCoroutine(autopilotCoroutine);
            autopilotCoroutine = null;
        }

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            var dc = player.GetComponent<DroneController>();
            if (dc != null) dc.SetFlightEnabled(true);
            var rb = player.GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = false;
        }

        ShowInstruction("Autopilot Disengaged. Manual control restored.");
    }

    public void InstantComplete()
    {
        Debug.Log("[GameManager] Instant Complete requested!");
        if (isAutopilotActive) StopAutopilot();
        currentScore = maxScore;
        LevelComplete();
    }

    private System.Collections.IEnumerator AutopilotRoutine()
    {
        Debug.Log("[GameManager] Mission 1 Autopilot activated!");
        ShowInstruction("[AUTOPILOT ENGAGED]\nPreparing flight path...");

        yield return new WaitForSeconds(1.0f);

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            Debug.LogWarning("[Autopilot] Could not find GameObject with tag 'Player'!");
            isAutopilotActive = false;
            yield break;
        }

        var dc = player.GetComponent<DroneController>();
        if (dc != null)
        {
            dc.SetFlightEnabled(false);
            dc.useGamepad = true; // Automatically activates 3rd-person chase camera!
        }

        Rigidbody rb = player.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
        }

        float flightSpeed = 8.5f;

        // Phase 1: Complete all HoverCheckpoints (Zones)
        var zones = FindObjectsByType<HoverCheckpoint>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        System.Array.Sort(zones, (a, b) => string.Compare(a.name, b.name, System.StringComparison.Ordinal));

        int zoneIndex = 1;
        foreach (var zone in zones)
        {
            if (zone == null) continue;

            // Wait until this zone becomes active
            while (!zone.gameObject.activeInHierarchy)
            {
                yield return null;
            }

            Vector3 targetPos = zone.transform.position;
            var boxCol = zone.GetComponent<BoxCollider>();
            if (boxCol != null) targetPos = boxCol.bounds.center;

            ShowInstruction($"[AUTOPILOT: {zoneIndex++}/{zones.Length}]\nNavigating to {zone.name}...");

            while (Vector3.Distance(player.transform.position, targetPos) > 0.4f)
            {
                player.transform.position = Vector3.MoveTowards(player.transform.position, targetPos, flightSpeed * Time.deltaTime);
                Vector3 flatDir = targetPos - player.transform.position;
                flatDir.y = 0;
                if (flatDir.sqrMagnitude > 0.01f)
                {
                    player.transform.rotation = Quaternion.Slerp(player.transform.rotation, Quaternion.LookRotation(flatDir), 6f * Time.deltaTime);
                }
                yield return null;
            }

            ShowInstruction($"[AUTOPILOT]\nHovering in {zone.name}...");

            // Stay centered until the required hover time completes and the zone deactivates
            while (zone.gameObject.activeInHierarchy)
            {
                player.transform.position = Vector3.MoveTowards(player.transform.position, targetPos, 1.5f * Time.deltaTime);
                yield return null;
            }

            yield return new WaitForSeconds(0.4f);
        }

        // Phase 2: Complete all RingCheckpoints
        GameObject ringsParent = GameObject.Find("Rings");
        if (ringsParent != null && !ringsParent.activeInHierarchy)
        {
            ringsParent.SetActive(true);
        }

        var rings = FindObjectsByType<RingCheckpoint>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        System.Array.Sort(rings, (a, b) => string.Compare(a.name, b.name, System.StringComparison.Ordinal));

        int ringIndex = 1;
        foreach (var ring in rings)
        {
            if (ring == null) continue;

            while (!ring.gameObject.activeInHierarchy)
            {
                yield return null;
            }

            Vector3 ringPos = ring.transform.position;
            ShowInstruction($"[AUTOPILOT]\nFlying through Ring {ringIndex++}/{rings.Length}...");

            // Fly into ring center
            while (Vector3.Distance(player.transform.position, ringPos) > 0.3f)
            {
                player.transform.position = Vector3.MoveTowards(player.transform.position, ringPos, flightSpeed * Time.deltaTime);
                Vector3 dir = ringPos - player.transform.position;
                dir.y = 0;
                if (dir.sqrMagnitude > 0.01f)
                {
                    player.transform.rotation = Quaternion.Slerp(player.transform.rotation, Quaternion.LookRotation(dir), 6f * Time.deltaTime);
                }
                yield return null;
            }

            // Punch through ring
            Vector3 throughPos = ringPos + ring.transform.forward * 2.5f;
            while (Vector3.Distance(player.transform.position, throughPos) > 0.3f)
            {
                player.transform.position = Vector3.MoveTowards(player.transform.position, throughPos, flightSpeed * Time.deltaTime);
                yield return null;
            }

            yield return new WaitForSeconds(0.2f);

            if (currentScore >= maxScore) break;
        }

        if (rb != null) rb.isKinematic = false;
        isAutopilotActive = false;
    }
}