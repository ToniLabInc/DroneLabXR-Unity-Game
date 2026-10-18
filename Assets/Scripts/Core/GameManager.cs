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
}