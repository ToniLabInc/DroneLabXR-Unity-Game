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

    public void LoadMission4()
    {
        SceneManager.LoadScene("Mission4");
    }
    
    public void LoadMission5()
    {
        SceneManager.LoadScene("Mission5");
    }

    private void Update()
    {
        var gamepad = UnityEngine.InputSystem.Gamepad.current;
        var kb = UnityEngine.InputSystem.Keyboard.current;

        // Number keys 1-5 or Gamepad buttons to select missions remotely
        if ((kb != null && kb.digit1Key.wasPressedThisFrame) || (gamepad != null && gamepad.dpad.up.wasPressedThisFrame)) LoadMission1();
        if ((kb != null && kb.digit2Key.wasPressedThisFrame) || (gamepad != null && gamepad.dpad.right.wasPressedThisFrame)) LoadMission2();
        if ((kb != null && kb.digit3Key.wasPressedThisFrame) || (gamepad != null && gamepad.dpad.down.wasPressedThisFrame)) LoadMission3();
        if ((kb != null && kb.digit4Key.wasPressedThisFrame) || (gamepad != null && gamepad.dpad.left.wasPressedThisFrame)) LoadMission4();
        if ((kb != null && kb.digit5Key.wasPressedThisFrame) || (gamepad != null && gamepad.rightShoulder.wasPressedThisFrame)) LoadMission5();
    }

    public void QuitGame()
    {
        // This closes the game
        Debug.Log("Quitting Game...");
        Application.Quit();
    }
}
