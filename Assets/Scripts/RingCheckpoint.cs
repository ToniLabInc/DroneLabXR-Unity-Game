using UnityEngine;

public class RingCheckpoint : MonoBehaviour
{
    [Header("Visual Settings")]
    public Color passedColor = Color.green;
    public MeshRenderer ringRenderer;

    [Header("Detection Settings")]
    public string droneTag = "Player";

    private bool hasPassed = false; 

    void Start()
    {
        if (ringRenderer == null)
        {
            ringRenderer = GetComponentInChildren<MeshRenderer>();
        }

        ringRenderer.material.color = Color.red;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!hasPassed && other.CompareTag(droneTag))
        {
            hasPassed = true; 
            ChangeColor();
            
            if (GameManager.instance != null)
            {
                GameManager.instance.AddPoint();
                
                if (XAPI.instance != null)
                    XAPI.instance.SendPassedCheckpoint(gameObject.name, GameManager.instance.currentScore, GameManager.instance.maxScore);
            }
            else
            {
                Debug.LogWarning("I was hit, but there is no GameManager in the scene!");
            }
        }
    }

    private void ChangeColor()
    {
        if (ringRenderer != null)
        {
            ringRenderer.material.color = passedColor;
        }
    }
}