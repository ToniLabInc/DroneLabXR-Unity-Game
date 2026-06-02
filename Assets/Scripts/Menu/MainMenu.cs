using UnityEngine;
using UnityEngine.SceneManagement; // This line is REQUIRED to load scenes!

public class MainMenu : MonoBehaviour
{
    public void LoadMission1()
    {
        SceneManager.LoadScene("Mission1"); 
    }

    public void LoadMission2()
    {
        SceneManager.LoadScene("Mission2");
    }

    public void LoadMission3()
    {
        SceneManager.LoadScene("Mission3");
    }

    public void QuitGame()
    {
        // This closes the game
        Debug.Log("Quitting Game...");
        Application.Quit();
    }
}
