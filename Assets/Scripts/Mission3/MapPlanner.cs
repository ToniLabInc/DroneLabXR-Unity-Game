using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Holographic mini-map tactical planner for Mission 3 autonomous route construction.
/// Projects real-world coordinates onto an interactive tabletop map table, translates VR raycast
/// clicks into scaled real-world waypoints, and updates altitude and speed parameters.
/// </summary>
public class MapPlanner : MonoBehaviour
{
    [Header("Map Settings")]
    /// <summary>Center origin Transform of the miniature holographic map table.</summary>
    [Tooltip("Center origin Transform of the miniature holographic map table.")]
    public Transform miniMapCenter;

    /// <summary>Center origin Transform of the 1:1 scale real-world city environment.</summary>
    [Tooltip("Center origin Transform of the 1:1 scale real-world city environment.")]
    public Transform realWorldCenter;

    /// <summary>Scale factor mapping miniature table units to real-world meters (e.g. 100x).</summary>
    [Tooltip("Scale factor mapping miniature table units to real-world meters (defaults to 100x).")]
    public float scaleMultiplier = 100f;

    [Header("Flight Settings")]
    /// <summary>Cruise flight altitude (meters) assigned to placed waypoints.</summary>
    [Tooltip("Cruise flight altitude in meters assigned to placed waypoints.")]
    [Range(2f, 25f)]
    public float flightAltitude = 5f;
    
    /// <summary>Cruise transit flight speed (m/s) assigned to the drone controller.</summary>
    [Tooltip("Cruise transit flight speed in m/s assigned to the drone.")]
    [Range(1f, 15f)]
    public float flightSpeed = 5f;

    [Header("Prefabs & Links")]
    /// <summary>Miniature pin marker prefab instantiated on the holographic map.</summary>
    [Tooltip("Miniature pin marker prefab instantiated on the holographic map.")]
    public GameObject miniWaypointPrefab;

    /// <summary>Full-scale 3D waypoint sphere prefab instantiated in the real-world airspace.</summary>
    [Tooltip("Full-scale 3D waypoint sphere prefab instantiated in the real-world airspace.")]
    public GameObject realWaypointPrefab;

    /// <summary>Autonomous flight controller component receiving the waypoint sequence.</summary>
    [Tooltip("AutonomousFlightController component on the drone receiving the waypoint sequence.")]
    public AutonomousFlightController droneBrain;

    /// <summary>Ghost holographic preview marker shown under the VR laser pointer.</summary>
    [Tooltip("Ghost holographic preview marker shown under the VR laser pointer before clicking.")]
    public GameObject ghostMarkerPrefab;

    [Header("Start/Finish Auto-Markers")]
    /// <summary>Real-world drone transform tracked as the starting waypoint.</summary>
    [Tooltip("Real-world player drone Transform tracked as the starting waypoint.")]
    public Transform realDrone; // Drag the real drone here

    /// <summary>Real-world final inspection target zone transform.</summary>
    [Tooltip("Real-world final inspection target zone Transform.")]
    public Transform realFinalZone; // Drag your invisible FinalScanZone cube here

    /// <summary>Mini-map pin prefab representing the takeoff pad.</summary>
    [Tooltip("Mini-map pin prefab representing the takeoff pad.")]
    public GameObject startMarkerPrefab; // E.g., a green glowing cube

    /// <summary>Mini-map pin prefab representing the finish/final inspection target.</summary>
    [Tooltip("Mini-map pin prefab representing the finish/final inspection target.")]
    public GameObject finishMarkerPrefab; // E.g., a red/checkered glowing cube

    [Header("Input")]
    /// <summary>VR controller trigger action reference for placing waypoints.</summary>
    [Tooltip("InputAction reference for VR trigger click to place waypoints.")]
    public InputActionReference triggerButton;

    /// <summary>VR controller menu action reference.</summary>
    [Tooltip("InputAction reference for VR menu button to confirm/clear route.")]
    public InputActionReference menuButton;

    /// <summary>Transform representing the VR hand pointer or controller raycast origin.</summary>
    [Tooltip("Transform representing the VR hand pointer or controller raycast origin.")]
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
        if (realDrone != null)
        {
            GameObject sPrefab = startMarkerPrefab != null ? startMarkerPrefab : miniWaypointPrefab;
            if (sPrefab != null)
            {
                liveDroneMarker = SpawnMiniMarker(realDrone.position, sPrefab, "START");
                if (startMarkerPrefab == null)
                {
                    Renderer rend = liveDroneMarker.GetComponentInChildren<Renderer>();
                    if (rend != null) rend.material.color = Color.green;
                }
            }
        }

        if (realFinalZone != null)
        {
            GameObject fPrefab = finishMarkerPrefab != null ? finishMarkerPrefab : miniWaypointPrefab;
            if (fPrefab != null)
            {
                GameObject finishObj = SpawnMiniMarker(realFinalZone.position, fPrefab, "END LINE");
                if (finishMarkerPrefab == null)
                {
                    Renderer rend = finishObj.GetComponentInChildren<Renderer>();
                    if (rend != null) rend.material.color = Color.red;
                }
            }
        }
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
                
                Vector3 cleanMiniPosition = new Vector3(
                    miniMapCenter.position.x + offsetFromMiniCenter.x,
                    hit.point.y + (flightAltitude / scaleMultiplier),
                    miniMapCenter.position.z + offsetFromMiniCenter.z
                );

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
            Vector3 miniPos = new Vector3(
                miniMapCenter.position.x + (offsetFromRealCenter.x / scaleMultiplier),
                miniMapCenter.position.y + 0.02f + (flightAltitude / scaleMultiplier),
                miniMapCenter.position.z + (offsetFromRealCenter.z / scaleMultiplier)
            );
            liveDroneMarker.transform.position = miniPos;
            
            // Match the real drone's Y-axis rotation
            liveDroneMarker.transform.rotation = Quaternion.Euler(0, realDrone.eulerAngles.y, 0);
        }

        // Exit check (VR Right Controller Secondary Button 'B')
        bool exitRequested = false;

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
        if (ServiceLocator.TryGet<ISessionService>(out var session))
        {
            session.EndSessionAndSubmitGrade(0f, "aborted");
        }
        else
        {
            VRScreenFader.FadeOutAndLoadScene("Menu", 0.4f);
        }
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
        // 1. Math to get the position relative to mini-map center
        Vector3 offsetFromMiniCenter = miniHitPosition - miniMapCenter.position;

        // SNAP TO GRID (Optional, keeps it clean)
        float gridSize = 0.05f;
        offsetFromMiniCenter.x = Mathf.Round(offsetFromMiniCenter.x / gridSize) * gridSize;
        offsetFromMiniCenter.z = Mathf.Round(offsetFromMiniCenter.z / gridSize) * gridSize;

        // 2. THE ALTITUDE FIX FOR THE MINI MAP
        Vector3 cleanMiniPosition = new Vector3(
            miniMapCenter.position.x + offsetFromMiniCenter.x,
            miniHitPosition.y + (flightAltitude / scaleMultiplier),
            miniMapCenter.position.z + offsetFromMiniCenter.z
        );
        GameObject miniWaypoint = Instantiate(miniWaypointPrefab, cleanMiniPosition, Quaternion.identity);
        activeMiniWaypoints.Add(miniWaypoint);

        // 3. THE ALTITUDE FIX FOR THE REAL WORLD
        // City ground level is anchored by the drone's initial pad height (~ -12m)
        float realGroundY = (realDrone != null) ? realDrone.position.y : (realWorldCenter != null ? realWorldCenter.position.y - 12f : -12f);
        Vector3 realWorldPosition = new Vector3(
            realWorldCenter.position.x + (offsetFromMiniCenter.x * scaleMultiplier),
            realGroundY + flightAltitude,
            realWorldCenter.position.z + (offsetFromMiniCenter.z * scaleMultiplier)
        );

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
        // Keep markers resting cleanly on the table plane
        Vector3 miniPos = new Vector3(
            miniMapCenter.position.x + (offsetFromRealCenter.x / scaleMultiplier),
            miniMapCenter.position.y + 0.02f,
            miniMapCenter.position.z + (offsetFromRealCenter.z / scaleMultiplier)
        );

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

    /// <summary>
    /// Destroys all miniature waypoint marker GameObjects placed on the mini-map table.
    /// </summary>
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

    /// <summary>Increases target cruise flight altitude by 1 meter (clamped to 20m max).</summary>
    public void IncreaseAltitude()
    {
        flightAltitude = Mathf.Clamp(flightAltitude + 1f, 1f, 20f);
        Debug.Log($"[MapPlanner] Flight altitude increased to {flightAltitude} meters.");
    }

    /// <summary>Decreases target cruise flight altitude by 1 meter (clamped to 1m min).</summary>
    public void DecreaseAltitude()
    {
        flightAltitude = Mathf.Clamp(flightAltitude - 1f, 1f, 20f);
        Debug.Log($"[MapPlanner] Flight altitude decreased to {flightAltitude} meters.");
    }

    /// <summary>Increases autonomous transit speed by 1 m/s (clamped to 20 m/s max).</summary>
    public void IncreaseSpeed()
    {
        flightSpeed = Mathf.Clamp(flightSpeed + 1f, 1f, 20f);
        if (droneBrain != null) droneBrain.flightSpeed = flightSpeed;
        Debug.Log($"[MapPlanner] Flight speed increased to {flightSpeed} m/s.");
    }

    /// <summary>Decreases autonomous transit speed by 1 m/s (clamped to 1 m/s min).</summary>
    public void DecreaseSpeed()
    {
        flightSpeed = Mathf.Clamp(flightSpeed - 1f, 1f, 20f);
        if (droneBrain != null) droneBrain.flightSpeed = flightSpeed;
        Debug.Log($"[MapPlanner] Flight speed decreased to {flightSpeed} m/s.");
    }
}
