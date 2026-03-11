using UnityEngine;

public class GameManager : MonoBehaviour
{
    // This makes the GameManager a "Singleton", meaning any script can easily find it without linking it in the Inspector.
    public static GameManager instance; 

    [Header("Score Settings")]
    public int currentScore = 0;
    public int maxScore = 10; // Change this to the total number of rings in your level

    void Awake()
    {
        // Set up the Singleton
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // Other scripts will call this function to add points
    public void AddPoint()
    {
        currentScore++;
        Debug.Log("Score is now: " + currentScore + " / " + maxScore);

        // Check if the player has collected everything
        if (currentScore >= maxScore)
        {
            LevelComplete();
        }
    }

    private void LevelComplete()
    {
        // This is where the "End Screen" logic will go
        Debug.Log("LEVEL COMPLETE! Final Score: " + currentScore + " out of " + maxScore);
    }
}
