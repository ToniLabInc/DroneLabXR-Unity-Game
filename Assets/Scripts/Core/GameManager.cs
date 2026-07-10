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
    }
    
    void Start()
    {
        // Record the exact time the mission started
        missionStartTime = Time.time;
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

    private void LevelComplete()
    {
        // 1. Calculate how long they played
        float timeTaken = Time.time - missionStartTime;
        
        // 2. Do the Grading Math
        float baseGrade = ((float)currentScore / maxScore) * 100f;
        
        // Calculate seconds over (using Mathf.Max so we don't accidentally reward them for finishing early)
        float secondsOver = Mathf.Max(0f, timeTaken - targetTimeInSeconds);
        float timePenalty = secondsOver * penaltyPerSecondOver;
        
        // Clamp the final grade so it stays between 0 and 100
        float finalGrade = Mathf.Clamp(baseGrade - timePenalty, 0f, 100f);

        Debug.Log($"Time: {timeTaken}s. Base: {baseGrade}. Penalty: {timePenalty}. Final: {finalGrade}");
        ShowInstruction($"Mission Complete!\nTime: {timeTaken.ToString("F1")}s\nGrade: {finalGrade.ToString("F1")}%\nUploading...");

        // 3. Send it to the Session Manager using your modern Find command!
        SessionManager session = FindFirstObjectByType<SessionManager>();
        
        if (session != null)
        {
            session.EndSessionAndSubmitGrade(finalGrade);
        }
        else
        {
            SceneManager.LoadScene(mainMenuSceneName);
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
        Time.timeScale = 1f; 
        ShowInstruction("Aborting Mission...\nSaving current progress...");
        
        if (string.IsNullOrEmpty(AuthManager.UserId))
        {
            Debug.LogError("CRITICAL: No User ID found. Did you skip the login screen?");
            SceneManager.LoadScene("Menu");
            return;
        }
        
        // Even if they quit early, we apply the exact same time formula to their partial score!
        // Final Grade = Base Grade - Seconds Over Target X Penalty Per Second
        float timeTaken = Time.time - missionStartTime;
        float baseGrade = ((float)currentScore / maxScore) * 100f;
        float secondsOver = Mathf.Max(0f, timeTaken - targetTimeInSeconds);
        float finalGrade = Mathf.Clamp(baseGrade - (secondsOver * penaltyPerSecondOver), 0f, 100f);
        
        SessionManager session = FindFirstObjectByType<SessionManager>();
        if (session != null) session.EndSessionAndSubmitGrade(finalGrade);
        else SceneManager.LoadScene(mainMenuSceneName);
    }
}