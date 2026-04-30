using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    [Header("Score Settings")]
    public int currentScore = 0;
    public int maxScore = 10;
    
    [Header("UI Settings")]
    public TextMeshProUGUI instructionText;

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
        
        SceneManager.LoadScene("Menu");
    }
}