using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class DroneEngineAudio : MonoBehaviour
{
    [Header("Engine Sound Settings")]
    public float idlePitch = 0.8f;      // How it sounds when hovering
    public float maxPitch = 2.0f;       // How high it whines at top speed
    public float speedForMaxPitch = 20f; // The speed required to hit max pitch

    private AudioSource audioSource;
    private Rigidbody rb;

    private void Start()
    {
        audioSource = GetComponent<AudioSource>();
        rb = GetComponentInParent<Rigidbody>(); 
    }

    private void Update()
    {
        if (rb == null || audioSource == null) return;

        // Get the current speed of the drone from its Rigidbody
        float currentSpeed = rb.linearVelocity.magnitude;

        // Calculate what the pitch should be based on our speed
        float targetPitch = Mathf.Lerp(idlePitch, maxPitch, currentSpeed / speedForMaxPitch);

        // Smoothly transition to that new pitch so it doesn't sound glitchy
        audioSource.pitch = Mathf.Lerp(audioSource.pitch, targetPitch, Time.deltaTime * 5f);
    }
}