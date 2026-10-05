using UnityEngine;
using UnityEngine.UI;

public class SwarmUIController : MonoBehaviour
{
    public SwarmManager swarmManager;

    [Header("UI Elements")]
    public Button launchSwarmButton;
    public Button drone2RTLButton;
    
    [Header("Sector Buttons (A, B, C)")]
    public Image[] drone1Buttons; // Drag the 3 button Image components here
    public Image[] drone2Buttons;
    public Image[] drone3Buttons;
    public Color unselectedColor = new Color(0.8f, 0.8f, 0.8f, 1f); // Grey
    public Color selectedColor = new Color(0f, 0.8f, 0f, 1f); // Green

    [Header("Emergency Feedback")]
    public Image warningOverlay;
    public Color warningColor = new Color(1f, 0f, 0f, 0.3f);
    public TMPro.TextMeshProUGUI emergencyText;

    private void OnEnable()
    {
        if (swarmManager != null)
        {
            swarmManager.OnSwarmReadyToLaunch += EnableLaunchButton;
            swarmManager.OnSwarmNotReady += DisableLaunchButton;
            swarmManager.OnEmergencyStarted += ShowEmergencyUI;
            swarmManager.OnSectorUnassigned += UncolorButton;
            swarmManager.OnMissionSuccess += ShowMissionSuccess;
            swarmManager.OnMissionFailed += ShowMissionFailed;
        }

        if (launchSwarmButton != null)
        {
            launchSwarmButton.interactable = false;
            // Force hookup the event in case the user forgot to do it in the Inspector
            launchSwarmButton.onClick.RemoveListener(UI_LaunchSwarm);
            launchSwarmButton.onClick.AddListener(UI_LaunchSwarm);
        }
        
        if (drone2RTLButton != null)
        {
            drone2RTLButton.gameObject.SetActive(false);
            // Force hookup the event in case the user forgot
            drone2RTLButton.onClick.RemoveListener(UI_TriggerEmergencyRTL);
            drone2RTLButton.onClick.AddListener(UI_TriggerEmergencyRTL);
        }
        
        if (warningOverlay != null) warningOverlay.gameObject.SetActive(false);
        if (emergencyText != null) emergencyText.gameObject.SetActive(false);
        
        ResetAllButtonColors();
    }

    private void OnDisable()
    {
        if (swarmManager != null)
        {
            swarmManager.OnSwarmReadyToLaunch -= EnableLaunchButton;
            swarmManager.OnSwarmNotReady -= DisableLaunchButton;
            swarmManager.OnEmergencyStarted -= ShowEmergencyUI;
            swarmManager.OnSectorUnassigned -= UncolorButton;
            swarmManager.OnMissionSuccess -= ShowMissionSuccess;
            swarmManager.OnMissionFailed -= ShowMissionFailed;
        }
    }

    private bool _isBButtonPressed = false;

    private void Update()
    {
        // 1. Keyboard / Gamepad Remote Swarm Controls
        var kb = UnityEngine.InputSystem.Keyboard.current;
        var gp = UnityEngine.InputSystem.Gamepad.current;

        if (kb != null)
        {
            if (kb.digit1Key.wasPressedThisFrame) UI_AssignDrone1ToSector(0); // Sector A
            if (kb.digit2Key.wasPressedThisFrame) UI_AssignDrone2ToSector(1); // Sector B
            if (kb.digit3Key.wasPressedThisFrame) UI_AssignDrone3ToSector(2); // Sector C
            if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) UI_LaunchSwarm();
            if (kb.eKey.wasPressedThisFrame) UI_TriggerEmergencyRTL();
        }

        if (gp != null)
        {
            if (gp.dpad.left.wasPressedThisFrame) UI_AssignDrone1ToSector(0);
            if (gp.dpad.up.wasPressedThisFrame) UI_AssignDrone2ToSector(1);
            if (gp.dpad.right.wasPressedThisFrame) UI_AssignDrone3ToSector(2);
            if (gp.aButton.wasPressedThisFrame) UI_LaunchSwarm();
            if (gp.yButton.wasPressedThisFrame || gp.rightShoulder.wasPressedThisFrame) UI_TriggerEmergencyRTL();
        }

        // 2. Keyboard / Gamepad Exit ('B' button)
        if ((gp != null && (gp.buttonEast.wasPressedThisFrame || gp.bButton.wasPressedThisFrame)) ||
            (kb != null && (kb.bKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)))
        {
            UI_ExitMission();
            return;
        }

        // 2. True VR Controller Exit (Right Hand 'B' Button)
        cachedDevices.Clear();
        UnityEngine.XR.InputDevices.GetDevicesWithCharacteristics(UnityEngine.XR.InputDeviceCharacteristics.Right | UnityEngine.XR.InputDeviceCharacteristics.Controller, cachedDevices);
        
        if (cachedDevices.Count > 0)
        {
            if (cachedDevices[0].TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton, out bool isPressed) && isPressed)
            {
                if (!_isBButtonPressed)
                {
                    _isBButtonPressed = true;
                    UI_ExitMission();
                }
            }
            else
            {
                _isBButtonPressed = false;
            }
        }
    }

    // Cached to avoid GC allocation every frame
    private System.Collections.Generic.List<UnityEngine.XR.InputDevice> cachedDevices = new System.Collections.Generic.List<UnityEngine.XR.InputDevice>();

    private void ResetAllButtonColors()
    {
        for (int i = 0; i < 3; i++)
        {
            UncolorButton(0, i);
            UncolorButton(1, i);
            UncolorButton(2, i);
        }
    }

    // --- SECTOR ASSIGNMENT BUTTON METHODS ---
    // Sector indices: 0 = A, 1 = B, 2 = C

    public void UI_AssignDrone1ToSector(int sectorIndex)
    {
        VRHapticFeedback.Click();
        ColorButtonRow(drone1Buttons, sectorIndex);
        swarmManager.AssignSectorToDrone(0, sectorIndex);
    }

    public void UI_AssignDrone2ToSector(int sectorIndex)
    {
        VRHapticFeedback.Click();
        ColorButtonRow(drone2Buttons, sectorIndex);
        swarmManager.AssignSectorToDrone(1, sectorIndex);
    }

    public void UI_AssignDrone3ToSector(int sectorIndex)
    {
        VRHapticFeedback.Click();
        ColorButtonRow(drone3Buttons, sectorIndex);
        swarmManager.AssignSectorToDrone(2, sectorIndex);
    }

    private void ColorButtonRow(Image[] buttonRow, int activeIndex)
    {
        if (buttonRow == null || buttonRow.Length != 3) return;
        
        for (int i = 0; i < 3; i++)
        {
            if (buttonRow[i] != null)
            {
                buttonRow[i].color = (i == activeIndex) ? selectedColor : unselectedColor;
            }
        }
    }

    private void UncolorButton(int droneIndex, int sectorIndex)
    {
        Image[] row = null;
        if (droneIndex == 0) row = drone1Buttons;
        else if (droneIndex == 1) row = drone2Buttons;
        else if (droneIndex == 2) row = drone3Buttons;

        if (row != null && row.Length == 3 && row[sectorIndex] != null)
        {
            row[sectorIndex].color = unselectedColor;
        }
    }

    // --- MISSION CONTROL BUTTON METHODS ---

    private void EnableLaunchButton()
    {
        if (launchSwarmButton != null) launchSwarmButton.interactable = true;
    }

    private void DisableLaunchButton()
    {
        if (launchSwarmButton != null) launchSwarmButton.interactable = false;
    }

    public void UI_LaunchSwarm()
    {
        if (launchSwarmButton != null) launchSwarmButton.interactable = false;
        VRHapticFeedback.Success();
        swarmManager.LaunchSwarm();
    }

    private void ShowEmergencyUI(int droneIndex)
    {
        if (droneIndex == swarmManager.emergencyDroneIndex && drone2RTLButton != null)
        {
            drone2RTLButton.gameObject.SetActive(true);
            
            if (warningOverlay != null)
            {
                warningOverlay.color = warningColor;
                warningOverlay.gameObject.SetActive(true);
            }

            if (emergencyText != null)
            {
                emergencyText.text = $"CRITICAL EMERGENCY!\nDrone {droneIndex + 1} Battery Failure.\nRecall Drone 2 Fast!";
                emergencyText.gameObject.SetActive(true);
            }
        }
    }

    public void UI_TriggerEmergencyRTL()
    {
        VRHapticFeedback.Click();
        if (drone2RTLButton != null) drone2RTLButton.gameObject.SetActive(false);
        if (warningOverlay != null) warningOverlay.gameObject.SetActive(false);
        if (emergencyText != null) emergencyText.gameObject.SetActive(false);
        
        swarmManager.TriggerRTL(swarmManager.emergencyDroneIndex);
    }

    private void ShowMissionSuccess()
    {
        if (drone2RTLButton != null) drone2RTLButton.gameObject.SetActive(false);
        if (warningOverlay != null)
        {
            warningOverlay.color = new Color(0f, 1f, 0f, 0.2f); // Green tint
            warningOverlay.gameObject.SetActive(true);
        }
        if (emergencyText != null)
        {
            emergencyText.text = "MISSION SUCCESS!\nSwarm operations completed safely.";
            emergencyText.color = Color.white;
            emergencyText.gameObject.SetActive(true);
        }
    }

    private void ShowMissionFailed()
    {
        if (drone2RTLButton != null) drone2RTLButton.gameObject.SetActive(false);
        if (warningOverlay != null)
        {
            warningOverlay.color = new Color(1f, 0f, 0f, 0.4f); // Red tint
            warningOverlay.gameObject.SetActive(true);
        }
        if (emergencyText != null)
        {
            emergencyText.text = "MISSION FAILED!\nDrone 2 crashed due to battery depletion.";
            emergencyText.color = Color.white;
            emergencyText.gameObject.SetActive(true);
        }
    }

    public void UI_ExitMission()
    {
        Debug.Log("Exiting Mission 5...");
        SessionManager session = FindFirstObjectByType<SessionManager>();
        if (session != null)
        {
            session.EndSessionAndSubmitGrade(0f, "aborted");
        }
        else
        {
            VRScreenFader.FadeOutAndLoadScene("Menu", 0.4f);
        }
    }
}
