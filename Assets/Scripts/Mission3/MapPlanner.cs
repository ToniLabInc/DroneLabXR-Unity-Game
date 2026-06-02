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

    [Header("Prefabs & Links")]
    public GameObject miniWaypointPrefab;
    public GameObject realWaypointPrefab;
    public AutonomousFlightController droneBrain;

    [Header("Start/Finish Auto-Markers")]
    public Transform realDrone; // Drag the real drone here
    public Transform realFinalZone; // Drag your invisible FinalScanZone cube here
    public GameObject startMarkerPrefab; // E.g., a green glowing cube
    public GameObject finishMarkerPrefab; // E.g., a red/checkered glowing cube

    [Header("Input")]
    public InputActionReference triggerButton;
    public Transform laserOrigin;

    private float lastClickTime = 0f;
    private float clickCooldown = 0.3f;

    private void Start()
    {
        // Automatically draw the start and finish markers on the map when the game loads!
        if (realDrone != null && startMarkerPrefab != null)
            SpawnMiniMarker(realDrone.position, startMarkerPrefab);

        if (realFinalZone != null && finishMarkerPrefab != null)
            SpawnMiniMarker(realFinalZone.position, finishMarkerPrefab);
    }

    private void OnEnable()
    {
        triggerButton.action.Enable();
        triggerButton.action.performed += OnMapClicked;
    }

    private void OnDisable()
    {
        triggerButton.action.Disable();
        triggerButton.action.performed -= OnMapClicked;
    }

    private void OnMapClicked(InputAction.CallbackContext context)
    {
        if (Time.time - lastClickTime < clickCooldown) return;
        lastClickTime = Time.time;

        if (Physics.SphereCast(laserOrigin.position, 0.02f, laserOrigin.forward, out RaycastHit hit, 10f))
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
        Instantiate(miniWaypointPrefab, cleanMiniPosition, Quaternion.identity);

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
    private void SpawnMiniMarker(Vector3 realPosition, GameObject prefab)
    {
        Vector3 offsetFromRealCenter = realPosition - realWorldCenter.position;
        Vector3 offsetForMiniMap = offsetFromRealCenter / scaleMultiplier;
        Vector3 miniPos = miniMapCenter.position + offsetForMiniMap;

        // Lift them slightly above the table so they don't clip into the wood
        miniPos.y += 0.01f;

        Instantiate(prefab, miniPos, Quaternion.identity);
    }
}
