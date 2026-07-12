using UnityEngine;
using TMPro;
using System.Collections;

public class HoverCheckpoint : MonoBehaviour
{
    [Header("Settings")]
    public float requiredHoverTime = 3f;
    private float currentTime = 0f;
    private bool isFinished = false; 

    [Header("Next Objective")]
    public GameObject nextCheckpoint;

    [Header("Visuals & UI")]
    public Material successMaterial; 
    private Renderer myRenderer;
    
    public TextMeshProUGUI timerText;
    public TextMeshProUGUI instructionText;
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