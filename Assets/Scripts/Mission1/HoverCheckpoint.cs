using UnityEngine;
using TMPro;
using System.Collections;

/// <summary>
/// Precision hover checkpoint for Mission 1 flight qualification.
/// Requires the pilot to fly inside the designated volume and sustain a steady hover
/// for a specified dwell duration (<see cref="requiredHoverTime"/>).
/// Uses world-space AABB bounding calculation to prevent VR physics clipping artifacts
/// and features an optional vertical procedural sky beacon pillar for off-screen navigation.
/// </summary>
public class HoverCheckpoint : MonoBehaviour
{
    [Header("Settings")]
    /// <summary>Required continuous hover dwell duration (seconds) inside the zone.</summary>
    [Tooltip("Continuous dwell time (seconds) the drone must remain inside the zone to clear it.")]
    [Range(1f, 10f)]
    public float requiredHoverTime = 3f;
    private float currentTime = 0f;
    private bool isFinished = false; 

    [Header("Next Objective")]
    /// <summary>Optional next checkpoint GameObject to activate upon clearing this hover objective.</summary>
    [Tooltip("Next checkpoint GameObject to activate once this checkpoint is completed. Leave empty if this is the final goal.")]
    public GameObject nextCheckpoint;

    [Header("Sky Beacon (VR Navigation Pillar)")]
    /// <summary>Enables a vertical procedural light pillar reaching into the sky for long-range VR visibility.</summary>
    [Tooltip("Enable high-visibility vertical light pillar reaching into the sky")]
    public bool enableSkyBeacon = true;

    /// <summary>Height in meters of the vertical sky beacon light pillar.</summary>
    [Tooltip("Height in meters of the vertical light beacon pillar.")]
    public float beaconHeight = 40f;

    /// <summary>Base line thickness of the light pillar.</summary>
    [Tooltip("Base thickness (width in meters) of the sky beacon.")]
    public float beaconWidth = 0.5f;

    /// <summary>Color tint and alpha of the sky beacon light pillar.</summary>
    [Tooltip("Color tint and emission alpha of the light beacon.")]
    public Color beaconColor = new Color(1f, 0.4f, 0.1f, 0.75f); // Vibrant Amber/Orange

    /// <summary>If true, subtly modulates beacon width with a sine wave to attract peripheral VR vision.</summary>
    [Tooltip("Subtly modulates the beacon pillar width with a breathing sine wave for enhanced VR visibility.")]
    public bool pulseBeacon = true;

    /// <summary>Optional custom prefab to use as the visual beacon instead of procedural line.</summary>
    [Tooltip("Optional custom GameObject to spawn as the visual beacon instead of the procedural line.")]
    public GameObject customBeaconObject;

    private GameObject activeBeaconObj;
    private LineRenderer beaconLine;
    private float baseWidth;

    [Header("Visuals & UI")]
    /// <summary>Material applied to the checkpoint bounding box upon successful hover completion.</summary>
    [Tooltip("Material swapped onto the boundary box upon successful hover completion.")]
    public Material successMaterial; 
    private Renderer myRenderer;
    
    /// <summary>HUD text element displaying live hover countdown timer.</summary>
    [Tooltip("World or screen-space TextMeshPro element displaying the countdown seconds.")]
    public TextMeshProUGUI timerText;

    /// <summary>HUD text element displaying pilot instructions.</summary>
    [Tooltip("TextMeshPro element displaying pilot mission instructions.")]
    public TextMeshProUGUI instructionText;

    /// <summary>Custom instruction text shown when this checkpoint is active.</summary>
    [Tooltip("Prompt string displayed to the pilot while this checkpoint is active.")]
    public string customInstruction = "Fly into the red box!";

    void Start()
    {
        myRenderer = GetComponent<Renderer>();
        myCollider = GetComponent<BoxCollider>();
        CacheDrone();

        if (instructionText != null)
        {
            instructionText.text = customInstruction;
        }

        if (timerText != null)
        {
            timerText.text = "";
        }

        SetupSkyBeacon();
    }

    private void SetupSkyBeacon()
    {
        if (!enableSkyBeacon) return;

        if (customBeaconObject != null)
        {
            activeBeaconObj = customBeaconObject;
            activeBeaconObj.SetActive(true);
            return;
        }

        activeBeaconObj = new GameObject("SkyBeacon_Pillar");
        activeBeaconObj.transform.SetParent(transform, false);
        activeBeaconObj.transform.localPosition = Vector3.zero;

        beaconLine = activeBeaconObj.AddComponent<LineRenderer>();
        beaconLine.useWorldSpace = false;
        beaconLine.positionCount = 2;
        beaconLine.SetPosition(0, Vector3.zero);
        beaconLine.SetPosition(1, Vector3.up * beaconHeight);

        baseWidth = beaconWidth;
        beaconLine.startWidth = baseWidth;
        beaconLine.endWidth = baseWidth * 1.5f;

        Shader unlitShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (unlitShader == null) unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlitShader == null) unlitShader = Shader.Find("Mobile/Particles/Alpha Blended");
        if (unlitShader == null) unlitShader = Shader.Find("Sprites/Default");

        Material beamMat = new Material(unlitShader != null ? unlitShader : Shader.Find("Unlit/Color"));
        beamMat.color = beaconColor;
        beaconLine.material = beamMat;

        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[] {
                new GradientColorKey(beaconColor, 0.0f),
                new GradientColorKey(beaconColor, 1.0f)
            },
            new GradientAlphaKey[] {
                new GradientAlphaKey(beaconColor.a, 0.0f),
                new GradientAlphaKey(beaconColor.a * 0.5f, 0.5f),
                new GradientAlphaKey(0.0f, 1.0f)
            }
        );
        beaconLine.colorGradient = gradient;
        beaconLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        beaconLine.receiveShadows = false;
    }

    private BoxCollider myCollider;
    private Transform droneTransform;
    private Collider droneCollider;
    private Renderer[] droneRenderers;

    private void CacheDrone()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            droneTransform = player.transform;
            droneCollider = player.GetComponent<Collider>();
            droneRenderers = player.GetComponentsInChildren<Renderer>();
        }
    }

    // Build a world-space AABB that covers the entire visible drone, so
    // detection matches what the player actually sees rather than a tiny
    // physics collider that may be offset from the visible mesh.
    private bool TryGetDroneBounds(out Bounds bounds)
    {
        bounds = new Bounds();
        bool hasBounds = false;

        if (droneCollider != null)
        {
            bounds = droneCollider.bounds;
            hasBounds = true;
        }

        if (droneRenderers != null)
        {
            for (int i = 0; i < droneRenderers.Length; i++)
            {
                Renderer r = droneRenderers[i];
                if (r == null || !r.enabled) continue;
                if (!hasBounds)
                {
                    bounds = r.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(r.bounds);
                }
            }
        }

        return hasBounds;
    }


    void Update()
    {
        if (!isFinished)
        {
            if (pulseBeacon && beaconLine != null)
            {
                float pulse = 1f + 0.2f * Mathf.Sin(Time.time * 3f);
                beaconLine.startWidth = baseWidth * pulse;
                beaconLine.endWidth = baseWidth * 1.5f * pulse;
            }

            // Fallback to find player if not found in Start
            if (droneTransform == null || (droneCollider == null && (droneRenderers == null || droneRenderers.Length == 0)))
            {
                CacheDrone();
            }

            // Math-based bounds check completely bypasses any VR physics bugs.
            // Match against the visible drone bounds (collider + renderers) so the
            // timer starts the moment any visible part of the drone enters the zone.
            bool isInside = false;
            if (myCollider != null && TryGetDroneBounds(out Bounds droneBounds))
            {
                isInside = myCollider.bounds.Intersects(droneBounds);
            }
            else if (myCollider != null && droneTransform != null)
            {
                isInside = myCollider.bounds.Contains(droneTransform.position);
            }

            if (isInside)
            {
                currentTime += Time.deltaTime;
                
                if (timerText != null)
                {
                    timerText.text = "Hovering: " + currentTime.ToString("F1") + "s";
                }

                if (currentTime >= requiredHoverTime)
                {
                    isFinished = true;
                    StartCoroutine(CompleteCheckpointSequence());
                }
            }
            else
            {
                // Reset timer if they leave
                if (currentTime > 0f)
                {
                    currentTime = 0f;
                    if (timerText != null)
                    {
                        timerText.text = "";
                    }
                }
            }
        }
    }

    IEnumerator CompleteCheckpointSequence()
    {
        isFinished = true; 

        if (myRenderer != null && successMaterial != null)
        {
            myRenderer.material = successMaterial;
        }
        
        if (timerText != null)
        {
            timerText.text = "<color=green>SUCCESS!</color>";
        }

        VRHapticFeedback.Success();
        MissionEventBus.PublishHoverCheckpointCompleted(gameObject.name);

        yield return new WaitForSeconds(0.5f);

        if (nextCheckpoint != null)
        {
            nextCheckpoint.SetActive(true);
        }
        else
        {
            if (instructionText != null)
            {
                instructionText.text = "Course Complete! Great flying.";
            }
        }

        if (timerText != null && nextCheckpoint != null)
        {
            timerText.text = "";
        }

        gameObject.SetActive(false);
    }
}