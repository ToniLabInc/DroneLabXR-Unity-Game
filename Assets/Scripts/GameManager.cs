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
    
    [Header("UI Settings")]
    public TextMeshProUGUI instructionText;
    
    [Header("Scene Settings")]
    [Tooltip("Type the EXACT name of your Main Menu scene here")]
    public string mainMenuSceneName = "Menu";
    
    [Header("Input Settings")]
    [Tooltip("Drag the MenuButton input action here")]
    public InputActionReference menuButton;
    
    void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    public void ShowInstruction(string message)
    {
        if (instructionText != null)
        {
            instructionText.text = message;
        }
    }

    public void AddPoint()
    {
        currentScore++;
        Debug.Log("Score is now: " + currentScore + " / " + maxScore);

        if (currentScore >= maxScore)
        {
            LevelComplete();
        }
    }

    private void LevelComplete()
    {
        Debug.Log("LEVEL COMPLETE! Final Score: " + currentScore + " out of " + maxScore);
        
        SceneManager.LoadScene(mainMenuSceneName);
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
        Debug.Log("B Button Pressed! Loading Main Menu...");
        
        // Optional: If you ever pause your game using Time.timeScale = 0, 
        // you MUST reset it to 1 before loading a new scene, or the menu will be frozen!
        Time.timeScale = 1f; 

        // Load the scene
        SceneManager.LoadScene(mainMenuSceneName);
    }
}