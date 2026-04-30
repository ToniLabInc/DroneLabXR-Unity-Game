using UnityEngine;
using UnityEngine.SceneManagement; // This line is REQUIRED to load scenes!

public class MainMenu : MonoBehaviour
{
    // This is the function our button will trigger
    public void LoadMission1()
    {
        // Loads the scene named exactly "Mission1"
        SceneManager.LoadScene("Mission1"); 
    }

    public void LoadMission2()
    {
        SceneManager.LoadScene("Mission2");
    }

    public void QuitGame()
    {
        // This closes the game
        Debug.Log("Quitting Game...");
        Application.Quit();
    }
}