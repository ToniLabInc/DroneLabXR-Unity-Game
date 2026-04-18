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

        // When this box turns on, update the instructions on screen!
        if (instructionText != null)
        {
            instructionText.text = customInstruction;
        }
        
        // Ensure the timer is hidden at the start
        if (timerText != null)
        {
            timerText.text = ""; 
        }
    }

    void OnTriggerStay(Collider other)
    {
        if (other.CompareTag("Player") && !isFinished)
        {
            // Count up
            currentTime += Time.deltaTime;
            
            if (timerText != null)
            {
                // "F1" formats the number to show only 1 decimal place (e.g., 2.4s)
                timerText.text = "Hovering: " + currentTime.ToString("F1") + "s";
            }

            if (currentTime >= requiredHoverTime)
            {
                StartCoroutine(CompleteCheckpointSequence());
            }
        }
    }

    void OnTriggerExit(Collider other)
    {
        // If they fly out early, reset everything
        if (other.CompareTag("Player") && !isFinished)
        {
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

        // Clear the timer text before this box deletes itself
        if (timerText != null && nextCheckpoint != null)
        {
            timerText.text = "";
        }

        gameObject.SetActive(false);
    }
}