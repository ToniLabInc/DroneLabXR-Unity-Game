using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manages the VR world-space control panel UI for Mission 5 (Swarm Operations).
/// Handles mutual sector selection buttons, swarm launch authorization, and emergency recall alerts.
/// </summary>
public class SwarmUIController : MonoBehaviour
{
    [Header("Manager Reference")]
    /// <summary>
    /// Reference to the central SwarmManager orchestrator.
    /// </summary>
    [Tooltip("Reference to the central SwarmManager orchestrator component.")]
    public SwarmManager swarmManager;

    /// <summary>
    /// Button used to trigger synchronized swarm launch once all sectors are assigned.
    /// </summary>
    [Header("UI Elements")]
    [Tooltip("Button used to trigger synchronized swarm launch once all sectors are assigned.")]
    public Button launchSwarmButton;

    /// <summary>
    /// Emergency Return-To-Launch button displayed during battery crisis.
    /// </summary>
    [Tooltip("Emergency Return-To-Launch button displayed during battery crisis.")]
    public Button drone2RTLButton;
    
    /// <summary>
    /// Button image components for Drone 1 sector selection (A, B, C).
    /// </summary>
    [Header("Sector Buttons (A, B, C)")]
    [Tooltip("Button image components for Drone 1 sector selection (Sectors A, B, C).")]
    public Image[] drone1Buttons; // Drag the 3 button Image components here

    /// <summary>
    /// Button image components for Drone 2 sector selection (A, B, C).
    /// </summary>
    [Tooltip("Button image components for Drone 2 sector selection (Sectors A, B, C).")]
    public Image[] drone2Buttons;

    /// <summary>
    /// Button image components for Drone 3 sector selection (A, B, C).
    /// </summary>
    [Tooltip("Button image components for Drone 3 sector selection (Sectors A, B, C).")]
    public Image[] drone3Buttons;

    /// <summary>
    /// Color applied to unselected sector buttons (default light grey).
    /// </summary>
    [Tooltip("Color applied to unselected sector buttons.")]
    public Color unselectedColor = new Color(0.8f, 0.8f, 0.8f, 1f); // Grey

    /// <summary>
    /// Color applied to active sector selection buttons (default green).
    /// </summary>
    [Tooltip("Color applied to active sector selection buttons.")]
    public Color selectedColor = new Color(0f, 0.8f, 0f, 1f); // Green

    /// <summary>
    /// Fullscreen or panel warning overlay tint displayed during emergency.
    /// </summary>
    [Header("Emergency Feedback")]
    [Tooltip("Fullscreen or panel warning overlay tint displayed during an emergency.")]
    public Image warningOverlay;

    /// <summary>
    /// Tint color for emergency warning visual indicators.
    /// </summary>
    [Tooltip("Tint color for emergency warning visual indicators.")]
    public Color warningColor = new Color(1f, 0f, 0f, 0.3f);

    /// <summary>
    /// TextMeshPro display for emergency warning instructions and status banners.
    /// </summary>
    [Tooltip("TextMeshPro display for emergency warning instructions and status banners.")]
    public TMPro.TextMeshProUGUI emergencyText;

    /// <summary>
    /// Subscribes to SwarmManager events and initializes UI button listeners and color states.
    /// </summary>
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

    /// <summary>
    /// Unsubscribes from SwarmManager events when disabled or destroyed.
    /// </summary>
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

    /// <summary>
    /// State tracking flag to debounce the VR controller 'B' button press.
    /// </summary>
    private bool _isBButtonPressed = false;

    /// <summary>
    /// Polls XR controller input (Right Hand 'B' Button) to allow quick exit back to Menu.
    /// </summary>
    private void Update()
    {
        // VR Controller Exit (Right Hand 'B' Button)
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

    /// <summary>
    /// Preallocated XR input device list to avoid garbage collection allocations every frame.
    /// </summary>
    private System.Collections.Generic.List<UnityEngine.XR.InputDevice> cachedDevices = new System.Collections.Generic.List<UnityEngine.XR.InputDevice>();

    /// <summary>
    /// Resets all sector button highlight colors back to unselected grey.
    /// </summary>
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

    /// <summary>
    /// UI callback assigning Drone 1 to a specific target sector.
    /// </summary>
    /// <param name="sectorIndex">Sector index (0 = A, 1 = B, 2 = C).</param>
    public void UI_AssignDrone1ToSector(int sectorIndex)
    {
        VRHapticFeedback.Click();
        ColorButtonRow(drone1Buttons, sectorIndex);
        swarmManager.AssignSectorToDrone(0, sectorIndex);
    }

    /// <summary>
    /// UI callback assigning Drone 2 to a specific target sector.
    /// </summary>
    /// <param name="sectorIndex">Sector index (0 = A, 1 = B, 2 = C).</param>
    public void UI_AssignDrone2ToSector(int sectorIndex)
    {
        VRHapticFeedback.Click();
        ColorButtonRow(drone2Buttons, sectorIndex);
        swarmManager.AssignSectorToDrone(1, sectorIndex);
    }

    /// <summary>
    /// UI callback assigning Drone 3 to a specific target sector.
    /// </summary>
    /// <param name="sectorIndex">Sector index (0 = A, 1 = B, 2 = C).</param>
    public void UI_AssignDrone3ToSector(int sectorIndex)
    {
        VRHapticFeedback.Click();
        ColorButtonRow(drone3Buttons, sectorIndex);
        swarmManager.AssignSectorToDrone(2, sectorIndex);
    }

    /// <summary>
    /// Highlights the selected button in a drone's sector row while resetting the others.
    /// </summary>
    /// <param name="buttonRow">Array of 3 sector button images.</param>
    /// <param name="activeIndex">Index of the currently active button.</param>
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

    /// <summary>
    /// Resets the specified drone's sector button color to unselected grey when stripped.
    /// </summary>
    /// <param name="droneIndex">Index of the drone.</param>
    /// <param name="sectorIndex">Index of the lost sector.</param>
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

    /// <summary>
    /// Enables the launch swarm button once all drones have valid sector assignments.
    /// </summary>
    private void EnableLaunchButton()
    {
        if (launchSwarmButton != null) launchSwarmButton.interactable = true;
    }

    /// <summary>
    /// Disables the launch swarm button if any drone lacks a sector assignment.
    /// </summary>
    private void DisableLaunchButton()
    {
        if (launchSwarmButton != null) launchSwarmButton.interactable = false;
    }

    /// <summary>
    /// UI callback executing the synchronized launch sequence of the swarm.
    /// </summary>
    public void UI_LaunchSwarm()
    {
        if (launchSwarmButton != null) launchSwarmButton.interactable = false;
        VRHapticFeedback.Success();
        swarmManager.LaunchSwarm();
    }

    /// <summary>
    /// Displays the critical emergency alert overlay and emergency RTL recall button.
    /// </summary>
    /// <param name="droneIndex">Index of the failing drone.</param>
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

    /// <summary>
    /// UI callback triggering emergency Return-To-Launch for the distressed drone.
    /// </summary>
    public void UI_TriggerEmergencyRTL()
    {
        VRHapticFeedback.Click();
        if (drone2RTLButton != null) drone2RTLButton.gameObject.SetActive(false);
        if (warningOverlay != null) warningOverlay.gameObject.SetActive(false);
        if (emergencyText != null) emergencyText.gameObject.SetActive(false);
        
        swarmManager.TriggerRTL(swarmManager.emergencyDroneIndex);
    }

    /// <summary>
    /// Displays mission completion victory banner and disables emergency recall controls.
    /// </summary>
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

    /// <summary>
    /// Displays mission failure banner when a drone crashes due to battery exhaustion.
    /// </summary>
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

    /// <summary>
    /// Exits Mission 5, submitting an aborted session grade if active and transitioning to the Menu scene.
    /// </summary>
    public void UI_ExitMission()
    {
        Debug.Log("Exiting Mission 5...");
        if (ServiceLocator.TryGet<ISessionService>(out var session))
        {
            session.EndSessionAndSubmitGrade(0f, "aborted");
        }
        else
        {
            VRScreenFader.FadeOutAndLoadScene("Menu", 0.4f);
        }
    }
}
