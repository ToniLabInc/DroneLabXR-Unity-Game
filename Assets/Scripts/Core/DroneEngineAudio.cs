using UnityEngine;

/// <summary>
/// Controls multirotor brushless motor sound effects with dynamic pitch and volume modulation.
/// Blends instantaneous pilot stick throttle with physical drone airspeed for responsive audio,
/// and configures authentic OpenXR 3D spatialization with Doppler shift.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class DroneEngineAudio : MonoBehaviour
{
    [Header("Pitch Settings")]
    /// <summary>Audio pitch playback multiplier during steady hover or grounded idle.</summary>
    [Tooltip("Audio pitch when idling on the ground or steady hover")]
    [Range(0.2f, 1.5f)] public float idlePitch = 0.75f;

    /// <summary>Maximum audio pitch playback multiplier under full throttle and high forward speed.</summary>
    [Tooltip("Maximum audio pitch under full throttle punch and high speed")]
    [Range(1.0f, 3.0f)] public float maxPitch = 1.95f;

    /// <summary>Forward flight speed (m/s) required for maximum airspeed pitch contribution.</summary>
    [Tooltip("Forward/flight speed (m/s) required for maximum airspeed contribution")]
    public float speedForMaxPitch = 18f;

    /// <summary>Interpolation rate for pitch transitions to prevent audio popping.</summary>
    [Tooltip("How fast pitch interpolates to prevent glitchy jumps")]
    public float pitchSmoothSpeed = 8f;

    [Header("Volume Settings")]
    /// <summary>Audio volume level during quiet hover or low-throttle glide.</summary>
    [Tooltip("Volume during quiet hover/idle")]
    [Range(0.0f, 1.0f)] public float minVolume = 0.35f;

    /// <summary>Audio volume level under peak motor thrust and rapid climb.</summary>
    [Tooltip("Volume under heavy motor load / full throttle")]
    [Range(0.0f, 1.0f)] public float maxVolume = 0.85f;

    /// <summary>Interpolation rate for volume transitions.</summary>
    [Tooltip("How fast volume interpolates")]
    public float volumeSmoothSpeed = 6f;

    [Header("Responsiveness & Blending")]
    /// <summary>Relative weighting (0.0 to 1.0) of throttle stick / motor load for instantaneous spool-up sound.</summary>
    [Tooltip("Weight of throttle stick / motor thrust (0 to 1). Provides instant whine when throttling up!")]
    [Range(0f, 1f)] public float throttleWeight = 0.65f;

    /// <summary>Relative weighting (0.0 to 1.0) of physical drone velocity for sustained flyby sound.</summary>
    [Tooltip("Weight of drone physical flight speed (0 to 1)")]
    [Range(0f, 1f)] public float velocityWeight = 0.35f;

    [Header("VR 3D Spatial Audio Settings")]
    /// <summary>If true, automatically configures logarithmic attenuation, 3D spatial blend, and Doppler on the AudioSource.</summary>
    [Tooltip("Automatically configure AudioSource for optimal 3D spatialization in VR")]
    public bool autoConfigure3DAudio = true;

    /// <summary>Doppler effect level (1.0 = authentic acoustic Doppler shift in VR).</summary>
    [Tooltip("Doppler intensity in VR (1.0 = realistic Doppler shift as drone flies past)")]
    [Range(0f, 2f)] public float dopplerLevel = 1.0f;

    /// <summary>Inner distance threshold (meters) where sound attenuation begins.</summary>
    [Tooltip("Distance (meters) where sound starts attenuating")]
    public float minDistance = 1.5f;

    /// <summary>Outer distance threshold (meters) where engine audio reaches silence.</summary>
    [Tooltip("Distance (meters) beyond which engine sound is barely audible")]
    public float maxDistance = 50f;

    [Header("Optional References (Auto-detected if unassigned)")]
    [Tooltip("Reference to the DroneController component. Auto-detected in parent if unassigned.")]
    [SerializeField] private DroneController droneController;
    [Tooltip("Reference to the drone Rigidbody component. Auto-detected in parent if unassigned.")]
    [SerializeField] private Rigidbody rb;
    [Tooltip("AudioSource component for engine sound playback. Auto-detected on this GameObject if unassigned.")]
    [SerializeField] private AudioSource audioSource;

    private void Awake()
    {
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        if (rb == null) rb = GetComponentInParent<Rigidbody>();
        if (droneController == null) droneController = GetComponentInParent<DroneController>();

        if (autoConfigure3DAudio && audioSource != null)
        {
            SetupSpatialAudio();
        }
    }

    private void Start()
    {
        // Re-check references in Start in case parent hierarchy initialized late
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        if (rb == null) rb = GetComponentInParent<Rigidbody>();
        if (droneController == null) droneController = GetComponentInParent<DroneController>();

        if (audioSource != null && !audioSource.isPlaying && audioSource.clip != null)
        {
            audioSource.Play();
        }
    }

    private void SetupSpatialAudio()
    {
        // 1.0 = Full 3D spatialized sound (crucial for VR immersion)
        audioSource.spatialBlend = 1.0f;
        audioSource.spatialize = true;
        audioSource.spatializePostEffects = true;
        audioSource.rolloffMode = AudioRolloffMode.Logarithmic;
        audioSource.minDistance = minDistance;
        audioSource.maxDistance = maxDistance;
        audioSource.dopplerLevel = dopplerLevel;
        audioSource.loop = true;
    }

    private void Update()
    {
        if (audioSource == null) return;

        // 1. Velocity factor (0.0 to 1.0)
        float currentSpeed = (rb != null) ? rb.linearVelocity.magnitude : 0f;
        float speedFactor = Mathf.Clamp01(currentSpeed / Mathf.Max(speedForMaxPitch, 0.1f));

        // 2. Throttle / Motor Load factor (0.0 to 1.0)
        float throttleFactor;
        if (droneController != null)
        {
            throttleFactor = droneController.MotorLoadRatio;
        }
        else
        {
            // Standalone fallback: rely entirely on velocity
            throttleFactor = speedFactor;
        }

        // 3. Blend factors: throttle gives instantaneous response, speed sustains high-speed pass
        float totalWeight = throttleWeight + velocityWeight;
        float engineLoad = (totalWeight > 0.0001f)
            ? Mathf.Clamp01((throttleFactor * throttleWeight + speedFactor * velocityWeight) / totalWeight)
            : throttleFactor;

        // 4. Calculate target pitch and volume
        float targetPitch = Mathf.Lerp(idlePitch, maxPitch, engineLoad);
        float targetVolume = Mathf.Lerp(minVolume, maxVolume, engineLoad);

        // 5. Smoothly transition to prevent audio stutter or popping
        audioSource.pitch = Mathf.Lerp(audioSource.pitch, targetPitch, Time.deltaTime * pitchSmoothSpeed);
        audioSource.volume = Mathf.Lerp(audioSource.volume, targetVolume, Time.deltaTime * volumeSmoothSpeed);
    }

    /// <summary>
    /// Editor helper to validate / preview 3D settings.
    /// </summary>
    private void OnValidate()
    {
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        if (autoConfigure3DAudio && audioSource != null)
        {
            audioSource.spatialBlend = 1.0f;
            audioSource.minDistance = minDistance;
            audioSource.maxDistance = maxDistance;
            audioSource.dopplerLevel = dopplerLevel;
        }
    }
}