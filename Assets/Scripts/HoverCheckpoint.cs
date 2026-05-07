using UnityEngine;
using TMPro;
using System.Collections;

public class HoverCheckpoint : MonoBehaviour
{
    [Header("Settings")]
    public float requiredHoverTime = 3f;
    private float currentTime = 0f;
    private bool isFinished = false; 
    private bool isPlayerInside = false; // NEW: Tracks if the drone is inside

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

        if (instructionText != null)
        {
            instructionText.text = customInstruction;
        }
        
        if (timerText != null)
        {
            timerText.text = ""; 
        }
    }

    // NEW: Count time safely inside Update, independent of physics glitches
    void Update()
    {
        if (isPlayerInside && !isFinished)
        {
            currentTime += Time.deltaTime;
            
            if (timerText != null)
            {
                timerText.text = "Hovering: " + currentTime.ToString("F1") + "s";
            }

            if (currentTime >= requiredHoverTime)
            {
                StartCoroutine(CompleteCheckpointSequence());
            }
        }
    }

    // NEW: Just flip the switch when they enter
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && !isFinished)
        {
            isPlayerInside = true;
        }
    }

    // NEW: Flip the switch back and reset when they leave
    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") && !isFinished)
        {
            isPlayerInside = false;
            currentTime = 0f;
            
            if (timerText != null)
            {
                timerText.text = "";
            }
        }
    }

    IEnumerator CompleteCheckpointSequence()
    {
        isFinished = true; 
        isPlayerInside = false; // Stop counting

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