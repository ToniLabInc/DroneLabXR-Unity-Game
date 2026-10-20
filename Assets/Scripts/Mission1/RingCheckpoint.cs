using UnityEngine;

/// <summary>
/// Slalom waypoint ring checkpoint for Mission 1 navigation training.
/// Detects drone pass-through via trigger collision, updates scoring via <see cref="GameManager"/>,
/// publishes progress through <see cref="MissionEventBus"/>, delivers tactile haptics,
/// transitions visual material color, and features a procedural sky beacon pillar for orientation.
/// </summary>
public class RingCheckpoint : MonoBehaviour
{
    [Header("Visual Settings")]
    /// <summary>Material color applied after the drone traverses this ring.</summary>
    [Tooltip("Color applied to the ring mesh after the drone successfully traverses it.")]
    public Color passedColor = Color.green;

    /// <summary>Material color while this ring is active and awaiting traversal.</summary>
    [Tooltip("Color applied to the ring mesh while it is the active awaiting objective.")]
    public Color activeColor = Color.red;

    /// <summary>Mesh renderer of the visual ring torus.</summary>
    [Tooltip("MeshRenderer of the ring model to swap colors on. Auto-detected if unassigned.")]
    public MeshRenderer ringRenderer;

    [Header("Sky Beacon (VR Navigation Pillar)")]
    /// <summary>Enables a vertical procedural light pillar reaching into the sky for long-range VR visibility.</summary>
    [Tooltip("Enable high-visibility vertical light pillar reaching into the sky so players can spot objectives off-screen")]
    public bool enableSkyBeacon = true;

    /// <summary>Vertical height of the light pillar in meters.</summary>
    [Tooltip("Vertical height of the light pillar in meters")]
    public float beaconHeight = 40f;

    /// <summary>Width and thickness of the light pillar.</summary>
    [Tooltip("Width / thickness of the light pillar")]
    public float beaconWidth = 0.4f;

    /// <summary>Color tint and alpha of the sky beacon light pillar.</summary>
    [Tooltip("Color of the sky beacon")]
    public Color beaconColor = new Color(0.1f, 0.85f, 1f, 0.75f); // Vibrant Cyan/Sky Blue

    /// <summary>If true, subtly modulates beacon width with a sine wave to attract peripheral VR vision.</summary>
    [Tooltip("Subtly pulse the light pillar to catch peripheral VR vision")]
    public bool pulseBeacon = true;

    /// <summary>Optional custom prefab or light beam object. If null, a zero-overhead procedural beam is auto-generated.</summary>
    [Tooltip("Optional custom prefab or light beam object. If null, a zero-overhead procedural beam is auto-generated")]
    public GameObject customBeaconObject;

    [Header("Detection Settings")]
    /// <summary>Collider tag required to trigger checkpoint completion.</summary>
    [Tooltip("Collider tag required on the drone GameObject to trigger ring traversal.")]
    public string droneTag = "Player";

    [Header("UI Instructions")]
    /// <summary>Optional pilot instruction message displayed upon reaching this ring.</summary>
    [Tooltip("Type a message here ONLY for the first ring!")]
    public string newInstructionMessage = "";

    [Header("Chained Checkpoints (Optional)")]
    /// <summary>Optional next checkpoint GameObject to activate upon clearing this ring.</summary>
    [Tooltip("Optional reference to next checkpoint to activate upon clearing this ring")]
    public GameObject nextCheckpoint;

    private bool hasPassed = false;
    private GameObject activeBeaconObj;
    private LineRenderer beaconLine;
    private float baseWidth;

    void Start()
    {
        if (ringRenderer == null)
        {
            ringRenderer = GetComponentInChildren<MeshRenderer>();
        }

        if (ringRenderer != null && ringRenderer.material != null)
        {
            ringRenderer.material.color = activeColor;
        }
        
        if (!string.IsNullOrEmpty(newInstructionMessage) && GameManager.instance != null)
        {
            GameManager.instance.ShowInstruction(newInstructionMessage);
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

        // Procedural sky beacon: Lightweight 2-vertex LineRenderer (1 draw call, ~8 tris)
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

        // Compatible URP unlit shaders for Quest 3S
        Shader unlitShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (unlitShader == null) unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlitShader == null) unlitShader = Shader.Find("Mobile/Particles/Alpha Blended");
        if (unlitShader == null) unlitShader = Shader.Find("Sprites/Default");

        Material beamMat = new Material(unlitShader != null ? unlitShader : Shader.Find("Unlit/Color"));
        beamMat.color = beaconColor;

        beaconLine.material = beamMat;

        // Gradient: Vibrant at ring level, soft fade towards sky apex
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

    void Update()
    {
        if (hasPassed || !enableSkyBeacon || beaconLine == null) return;

        if (pulseBeacon)
        {
            float pulse = 1f + 0.2f * Mathf.Sin(Time.time * 3f);
            beaconLine.startWidth = baseWidth * pulse;
            beaconLine.endWidth = baseWidth * 1.5f * pulse;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (!hasPassed && other.CompareTag(droneTag))
        {
            hasPassed = true; 
            ChangeColor();
            DisableBeacon();
            VRHapticFeedback.Success();

            // Publish to Observer Event Bus
            MissionEventBus.PublishCheckpointCleared(0, transform.position);
            
            if (GameManager.instance != null)
            {
                GameManager.instance.AddPoint();
            }

            if (nextCheckpoint != null)
            {
                nextCheckpoint.SetActive(true);
            }
        }
    }

    private void DisableBeacon()
    {
        if (activeBeaconObj != null)
        {
            activeBeaconObj.SetActive(false);
        }
    }

    private void ChangeColor()
    {
        if (ringRenderer != null && ringRenderer.material != null)
        {
            ringRenderer.material.color = passedColor;
        }
    }
}