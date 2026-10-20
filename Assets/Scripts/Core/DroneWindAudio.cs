using UnityEngine;

/// <summary>
/// Dynamic Aerodynamic Wind & Slipstream Audio for VR Drone Flight.
/// Features:
/// - Real-time velocity-driven wind rush audio.
/// - Procedural DSP mode via OnAudioFilterRead: Generates realistic filtered white noise
///   using a sweeping resonant lowpass filter with zero external audio files required.
/// - Optional sample-based mode: If an AudioClip is assigned, smoothly scales volume and pitch.
/// - 3D VR Spatialization with Doppler effect.
/// </summary>
[RequireComponent(typeof(AudioSource))]
[DisallowMultipleComponent]
public class DroneWindAudio : MonoBehaviour
{
    [Header("Target Tracking")]
    /// <summary>Target drone Rigidbody tracked for airspeed calculations.</summary>
    [Tooltip("The drone Rigidbody. Auto-detected from DroneController if unassigned.")]
    public Rigidbody droneRigidbody;

    [Header("Airspeed Response")]
    /// <summary>Airspeed threshold in m/s where slipstream audio starts fading in.</summary>
    [Tooltip("Speed in m/s where aerodynamic wind rush begins to become audible.")]
    public float minAudibleSpeed = 1.5f;

    /// <summary>Airspeed in m/s where slipstream audio reaches maximum intensity.</summary>
    [Tooltip("Speed in m/s where wind rush reaches maximum intensity.")]
    public float maxSpeed = 16.0f;

    [Header("Audio Tuning")]
    /// <summary>Peak volume limit for procedural or sampled wind noise.</summary>
    [Tooltip("Peak master volume limit (0.0 to 1.0) for slipstream wind audio.")]
    [Range(0f, 1f)]
    public float maxWindVolume = 0.65f;

    /// <summary>Smoothing rate for wind volume transitions.</summary>
    [Tooltip("Smooth transition speed for volume.")]
    public float volumeSmoothSpeed = 5.0f;

    [Header("Procedural Filter Tuning (Zero-Asset Mode)")]
    /// <summary>Biquad resonant lowpass cutoff frequency (Hz) at low speed.</summary>
    [Tooltip("Lowpass cutoff frequency at minimum speed (Hz) - deep gentle breeze.")]
    public float minCutoffFreq = 180f;

    /// <summary>Biquad resonant lowpass cutoff frequency (Hz) at high speed.</summary>
    [Tooltip("Lowpass cutoff frequency at maximum speed (Hz) - roaring rushing air.")]
    public float maxCutoffFreq = 2200f;

    /// <summary>Resonance Q factor for the procedural biquad filter.</summary>
    [Tooltip("Filter resonance Q factor.")]
    [Range(0.5f, 2.0f)]
    public float filterResonance = 0.85f;

    private AudioSource _audioSource;
    private float _targetVolume = 0f;
    private float _currentVolume = 0f;
    private float _currentSpeed = 0f;

    // Procedural Biquad Filter State
    private float _cutoffFreq = 200f;
    private float _sampleRate = 48000f;
    private float _b0, _b1, _b2, _a1, _a2;
    private float _x1, _x2, _y1, _y2;
    private readonly System.Random _noiseRng = new System.Random();

    private void Awake()
    {
        _audioSource = GetComponent<AudioSource>();
        _sampleRate = AudioSettings.outputSampleRate > 0 ? AudioSettings.outputSampleRate : 48000f;

        ConfigureAudioSource();
        ResolveRigidbody();
        UpdateBiquadCoefficients(_minCutoffFreqSafe);
    }

    private float _minCutoffFreqSafe => Mathf.Clamp(minCutoffFreq, 50f, 10000f);

    private void Start()
    {
        ResolveRigidbody();

        if (_audioSource != null && !_audioSource.isPlaying)
        {
            _audioSource.Play();
        }
    }

    private void ResolveRigidbody()
    {
        if (droneRigidbody == null)
        {
            if (ServiceLocator.TryGet<DroneController>(out var dc))
            {
                droneRigidbody = dc.GetComponent<Rigidbody>();
            }
            else
            {
                droneRigidbody = GetComponentInParent<Rigidbody>();
            }
        }
    }

    private void ConfigureAudioSource()
    {
        _audioSource.loop = true;
        _audioSource.playOnAwake = true;
        _audioSource.spatialBlend = 0.75f; // Blend 3D positioning with VR stereo presence
        _audioSource.dopplerLevel = 0.5f;
        _audioSource.minDistance = 1.0f;
        _audioSource.maxDistance = 40.0f;
        _audioSource.volume = 0f;
    }

    private void Update()
    {
        if (droneRigidbody == null)
        {
            ResolveRigidbody();
            if (droneRigidbody == null) return;
        }

        _currentSpeed = droneRigidbody.linearVelocity.magnitude;
        float speedRatio = Mathf.Clamp01((_currentSpeed - minAudibleSpeed) / Mathf.Max(maxSpeed - minAudibleSpeed, 0.1f));

        // Smooth volume adjustment
        _targetVolume = speedRatio * maxWindVolume;
        _currentVolume = Mathf.Lerp(_currentVolume, _targetVolume, Time.deltaTime * volumeSmoothSpeed);
        _audioSource.volume = _currentVolume;

        // In sample mode, scale pitch
        if (_audioSource.clip != null)
        {
            _audioSource.pitch = Mathf.Lerp(0.8f, 1.4f, speedRatio);
        }
        else
        {
            // In procedural DSP mode, sweep cutoff frequency
            float targetCutoff = Mathf.Lerp(_minCutoffFreqSafe, maxCutoffFreq, speedRatio);
            _cutoffFreq = Mathf.Lerp(_cutoffFreq, targetCutoff, Time.deltaTime * volumeSmoothSpeed);
            UpdateBiquadCoefficients(_cutoffFreq);
        }
    }

    private void UpdateBiquadCoefficients(float cutoff)
    {
        float w0 = 2f * Mathf.PI * Mathf.Clamp(cutoff, 20f, _sampleRate * 0.45f) / _sampleRate;
        float alpha = Mathf.Sin(w0) / (2f * filterResonance);
        float cosW0 = Mathf.Cos(w0);

        float a0 = 1f + alpha;
        _b0 = ((1f - cosW0) / 2f) / a0;
        _b1 = (1f - cosW0) / a0;
        _b2 = ((1f - cosW0) / 2f) / a0;
        _a1 = (-2f * cosW0) / a0;
        _a2 = (1f - alpha) / a0;
    }

    /// <summary>
    /// Procedural Real-time White Noise Filter for Wind Rush.
    /// Only active when no static AudioClip is assigned to AudioSource.
    /// </summary>
    private void OnAudioFilterRead(float[] data, int channels)
    {
        if (_audioSource.clip != null || _currentVolume < 0.001f) return;

        for (int i = 0; i < data.Length; i += channels)
        {
            // Generate white noise sample (-1.0 to 1.0)
            float noise = (float)(_noiseRng.NextDouble() * 2.0 - 1.0);

            // Apply Direct Form I Biquad Lowpass Filter
            float filtered = _b0 * noise + _b1 * _x1 + _b2 * _x2 - _a1 * _y1 - _a2 * _y2;

            _x2 = _x1;
            _x1 = noise;
            _y2 = _y1;
            _y1 = filtered;

            for (int ch = 0; ch < channels; ch++)
            {
                data[i + ch] = filtered * _currentVolume;
            }
        }
    }
}
