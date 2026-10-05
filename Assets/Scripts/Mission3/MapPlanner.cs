using UnityEngine;
using UnityEngine.InputSystem;

public class MapPlanner : MonoBehaviour
{
    [Header("Map Settings")]
    public Transform miniMapCenter;
    public Transform realWorldCenter;
    public float scaleMultiplier = 100f;

    [Header("Flight Settings")]
    [Tooltip("How high in meters the drone should fly")]
    public float flightAltitude = 5f;
    
    [Tooltip("How fast in m/s the drone should fly")]
    public float flightSpeed = 5f;

    [Header("Prefabs & Links")]
    public GameObject miniWaypointPrefab;
    public GameObject realWaypointPrefab;
    public AutonomousFlightController droneBrain;
    public GameObject ghostMarkerPrefab;

    [Header("Start/Finish Auto-Markers")]
    public Transform realDrone; // Drag the real drone here
    public Transform realFinalZone; // Drag your invisible FinalScanZone cube here
    public GameObject startMarkerPrefab; // E.g., a green glowing cube
    public GameObject finishMarkerPrefab; // E.g., a red/checkered glowing cube

    [Header("Input")]
    public InputActionReference triggerButton;
    public InputActionReference menuButton;
    public Transform laserOrigin;

    private float lastClickTime = 0f;
    private float clickCooldown = 0.6f;

    private System.Collections.Generic.List<GameObject> activeMiniWaypoints = new System.Collections.Generic.List<GameObject>();
    private GameObject currentGhostMarker;
    private GameObject liveDroneMarker;

    private void Start()
    {
        if (ghostMarkerPrefab != null)
        {
            currentGhostMarker = Instantiate(ghostMarkerPrefab);
            currentGhostMarker.SetActive(false);
        }

        if (droneBrain != null)
        {
            droneBrain.flightSpeed = flightSpeed;
        }

        // Automatically draw the start and finish markers on the map when the game loads!
        if (realDrone != null && startMarkerPrefab != null)
            liveDroneMarker = SpawnMiniMarker(realDrone.position, startMarkerPrefab, "DRONE");

        if (realFinalZone != null && finishMarkerPrefab != null)
            SpawnMiniMarker(realFinalZone.position, finishMarkerPrefab, "FINISH");
    }

    private void Update()
    {
        if (currentGhostMarker == null || laserOrigin == null) return;

        // Continuously raycast to show the ghost marker (using Raycast instead of SphereCast for more precision)
        if (Physics.Raycast(laserOrigin.position, laserOrigin.forward, out RaycastHit hit, 10f))
        {
            if (hit.collider.transform == miniMapCenter || hit.collider.transform.IsChildOf(miniMapCenter))
            {
                // Calculate grid snapped position just like CreateWaypoint
                Vector3 offsetFromMiniCenter = hit.point - miniMapCenter.position;
                float gridSize = 0.05f;
                offsetFromMiniCenter.x = Mathf.Round(offsetFromMiniCenter.x / gridSize) * gridSize;
                offsetFromMiniCenter.z = Mathf.Round(offsetFromMiniCenter.z / gridSize) * gridSize;
                
                Vector3 cleanMiniPosition = miniMapCenter.position + offsetFromMiniCenter;
                cleanMiniPosition.y += (flightAltitude / scaleMultiplier);

                // Smoothly move the ghost marker to prevent grid-edge jitter
                currentGhostMarker.transform.position = Vector3.Lerp(currentGhostMarker.transform.position, cleanMiniPosition, Time.deltaTime * 15f);
                if (!currentGhostMarker.activeSelf) currentGhostMarker.SetActive(true);
            }
            else
            {
                if (currentGhostMarker.activeSelf) currentGhostMarker.SetActive(false);
            }
        }
        else
        {
            if (currentGhostMarker.activeSelf) currentGhostMarker.SetActive(false);
        }

        // Live update the drone marker on the minimap
        if (liveDroneMarker != null && realDrone != null)
        {
            Vector3 offsetFromRealCenter = realDrone.position - realWorldCenter.position;
            Vector3 offsetForMiniMap = offsetFromRealCenter / scaleMultiplier;
            Vector3 miniPos = miniMapCenter.position + offsetForMiniMap;
            miniPos.y += 0.01f;
            liveDroneMarker.transform.position = miniPos;
            
            // Match the real drone's Y-axis rotation
            liveDroneMarker.transform.rotation = Quaternion.Euler(0, realDrone.eulerAngles.y, 0);
        }

        // Remote Gamepad and Keyboard Controls for Mission 3
        var kb = UnityEngine.InputSystem.Keyboard.current;
        var gp = UnityEngine.InputSystem.Gamepad.current;

        bool exitRequested = false;

        if (kb != null)
        {
            if (kb.bKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame) exitRequested = true;
            if (kb.pKey.wasPressedThisFrame) RemoteAutoPlanRoute();
            if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) RemoteExecuteFlight();
        }

        if (gp != null)
        {
            if (gp.buttonEast.wasPressedThisFrame) exitRequested = true;
            if (gp.yButton.wasPressedThisFrame) RemoteAutoPlanRoute();
            if (gp.aButton.wasPressedThisFrame || gp.startButton.wasPressedThisFrame) RemoteExecuteFlight();
        }

        // VR Right Controller Secondary Button ('B')
        CheckVRBButton(ref exitRequested);

        if (exitRequested)
        {
            ExitMission();
            return;
        }
    }

    private System.Collections.Generic.List<UnityEngine.XR.InputDevice> cachedVRDevices = new System.Collections.Generic.List<UnityEngine.XR.InputDevice>();
    private bool _isVRBButtonPressed = false;

    private void CheckVRBButton(ref bool exitRequested)
    {
        if (exitRequested) return;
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
    }

    public void RemoteAutoPlanRoute()
    {
        if (droneBrain == null) return;

        // Auto-place waypoints through each target zone
        if (droneBrain.targetZones != null)
        {
            foreach (var zone in droneBrain.targetZones)
            {
                if (zone != null)
                {
                    Vector3 zonePos = zone.bounds.center;
                    zonePos.y = flightAltitude;
                    GameObject wp = Instantiate(realWaypointPrefab, zonePos, Quaternion.identity);
                    droneBrain.AddWaypointToPlan(wp.transform);
                    SpawnMiniMarker(zonePos, miniWaypointPrefab, "SCAN");
                }
            }
        }

        // Add final finish zone waypoint
        if (realFinalZone != null)
        {
            Vector3 finalPos = realFinalZone.position;
            finalPos.y = flightAltitude;
            GameObject finalWp = Instantiate(realWaypointPrefab, finalPos, Quaternion.identity);
            droneBrain.AddWaypointToPlan(finalWp.transform);
        }

        VRHapticFeedback.Click();
        Debug.Log("[MapPlanner] Route auto-planned across all target zones!");
    }

    public void RemoteExecuteFlight()
    {
        if (droneBrain != null)
        {
            if (droneBrain.flightPath.Count == 0)
            {
                RemoteAutoPlanRoute();
            }
            droneBrain.ExecuteFlightPlan();
        }
    }

    private void OnEnable()
    {
        triggerButton.action.Enable();
        triggerButton.action.performed += OnMapClicked;

        if (menuButton != null)
        {
            menuButton.action.Enable();
            menuButton.action.performed += GoToMainMenu;
        }
    }

    private void OnDisable()
    {
        triggerButton.action.Disable();
        triggerButton.action.performed -= OnMapClicked;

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
        Debug.Log("B Button Pressed! Aborting Mission 3...");
        Time.timeScale = 1f;
        // In Mission 3, if they quit early, we submit grade 0 or return to menu
        SessionManager session = FindFirstObjectByType<SessionManager>();
        if (session != null) session.EndSessionAndSubmitGrade(0f, "aborted");
        else VRScreenFader.FadeOutAndLoadScene("Menu", 0.4f);
    }

    private void OnMapClicked(InputAction.CallbackContext context)
    {
        // Double check that it's actually the "performed" phase to stop analog trigger bouncing
        if (!context.performed) return;

        if (Time.time - lastClickTime < clickCooldown) return;
        lastClickTime = Time.time;

        if (Physics.Raycast(laserOrigin.position, laserOrigin.forward, out RaycastHit hit, 10f))
        {
            if (hit.collider.transform == miniMapCenter || hit.collider.transform.IsChildOf(miniMapCenter))
            {
                CreateWaypoint(hit.point);
            }
        }
    }

    private void CreateWaypoint(Vector3 miniHitPosition)
    {
        // 1. Math to get the position
        Vector3 offsetFromMiniCenter = miniHitPosition - miniMapCenter.position;

        // SNAP TO GRID (Optional, keeps it clean)
        float gridSize = 0.05f;
        offsetFromMiniCenter.x = Mathf.Round(offsetFromMiniCenter.x / gridSize) * gridSize;
        offsetFromMiniCenter.z = Mathf.Round(offsetFromMiniCenter.z / gridSize) * gridSize;

        // 2. THE ALTITUDE FIX FOR THE MINI MAP
        Vector3 cleanMiniPosition = miniMapCenter.position + offsetFromMiniCenter;
        // Float the mini waypoint slightly above the table based on the scale
        cleanMiniPosition.y += (flightAltitude / scaleMultiplier);
        GameObject miniWaypoint = Instantiate(miniWaypointPrefab, cleanMiniPosition, Quaternion.identity);
        activeMiniWaypoints.Add(miniWaypoint);

        // 3. THE ALTITUDE FIX FOR THE REAL WORLD
        Vector3 offsetForRealWorld = offsetFromMiniCenter * scaleMultiplier;
        Vector3 realWorldPosition = realWorldCenter.position + offsetForRealWorld;
        // Inject the actual height in meters!
        realWorldPosition.y += flightAltitude;

        GameObject realWaypoint = Instantiate(realWaypointPrefab, realWorldPosition, Quaternion.identity);

        if (droneBrain != null)
        {
            droneBrain.AddWaypointToPlan(realWaypoint.transform);
        }
    }

    // This handles the reverse math (Real World -> Mini Map)
    private GameObject SpawnMiniMarker(Vector3 realPosition, GameObject prefab, string labelText = "")
    {
        Vector3 offsetFromRealCenter = realPosition - realWorldCenter.position;
        Vector3 offsetForMiniMap = offsetFromRealCenter / scaleMultiplier;
        Vector3 miniPos = miniMapCenter.position + offsetForMiniMap;

        // Lift them slightly above the table so they don't clip into the wood
        miniPos.y += 0.01f;

        GameObject marker = Instantiate(prefab, miniPos, Quaternion.identity);

        if (!string.IsNullOrEmpty(labelText))
        {
            GameObject textObj = new GameObject(labelText + "_Label");
            textObj.transform.SetParent(marker.transform);
            
            // Position 3cm above the marker
            textObj.transform.localPosition = new Vector3(0, 0.03f, 0); 
            
            // Rotate 90 degrees on X so the text lies flat facing UP towards the player
            textObj.transform.localRotation = Quaternion.Euler(90, 0, 0);

            // Assign to MinimapOnly layer if it exists, so the main camera doesn't render it weirdly
            int minimapLayer = LayerMask.NameToLayer("MinimapOnly");
            if (minimapLayer != -1) textObj.layer = minimapLayer;

            TMPro.TextMeshPro tmp = textObj.AddComponent<TMPro.TextMeshPro>();
            tmp.text = labelText;
            tmp.fontSize = 0.5f; // Small enough for the minimap
            tmp.alignment = TMPro.TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.fontStyle = TMPro.FontStyles.Bold;
            
            // Add a black outline for readability
            tmp.outlineColor = Color.black;
            tmp.outlineWidth = 0.2f;
        }

        return marker;
    }

    public void ClearMiniWaypoints()
    {
        foreach (GameObject wp in activeMiniWaypoints)
        {
            if (wp != null)
            {
                Destroy(wp);
            }
        }
        activeMiniWaypoints.Clear();
    }

    public void IncreaseAltitude()
    {
        flightAltitude = Mathf.Clamp(flightAltitude + 1f, 1f, 20f);
        Debug.Log($"[MapPlanner] Flight altitude increased to {flightAltitude} meters.");
    }

    public void DecreaseAltitude()
    {
        flightAltitude = Mathf.Clamp(flightAltitude - 1f, 1f, 20f);
        Debug.Log($"[MapPlanner] Flight altitude decreased to {flightAltitude} meters.");
    }

    public void IncreaseSpeed()
    {
        flightSpeed = Mathf.Clamp(flightSpeed + 1f, 1f, 20f);
        if (droneBrain != null) droneBrain.flightSpeed = flightSpeed;
        Debug.Log($"[MapPlanner] Flight speed increased to {flightSpeed} m/s.");
    }

    public void DecreaseSpeed()
    {
        flightSpeed = Mathf.Clamp(flightSpeed - 1f, 1f, 20f);
        if (droneBrain != null) droneBrain.flightSpeed = flightSpeed;
        Debug.Log($"[MapPlanner] Flight speed decreased to {flightSpeed} m/s.");
    }
}
