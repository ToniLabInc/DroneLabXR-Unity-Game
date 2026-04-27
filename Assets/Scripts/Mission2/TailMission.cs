using UnityEngine;
using TMPro; // Needed for the warning UI

public class TailMission : MonoBehaviour
{
    [Header("Mission Settings")]
    public float maxTimeAllowedOutside = 5f; // 5 seconds to get back inside!
    private float timeOutside = 0f;
    private bool isPlayerInside = false; // We start outside the zone
    private bool missionFailed = false;

    [Header("Visuals")]
    public Material greenZoneMat;
    public Material redZoneMat;
    private Renderer zoneRenderer;

    [Header("UI")]
    public TextMeshProUGUI warningText; 

    void Start()
    {
        zoneRenderer = GetComponent<Renderer>();
        zoneRenderer.material = redZoneMat; // Starts red because player isn't in it yet
    }

    void Update()
    {
        // If the mission is already failed, stop doing math
        if (missionFailed) return; 

        // If the player is outside, start counting up!
        if (!isPlayerInside)
        {
            timeOutside += Time.deltaTime;

            // Update the UI to show a countdown of how much time they have left
            if (warningText != null)
            {
                float timeLeft = maxTimeAllowedOutside - timeOutside;
                warningText.text = "WARNING: Target lost! " + timeLeft.ToString("F1") + "s";
                warningText.color = Color.red;
            }

            // Did they run out of time?
            if (timeOutside >= maxTimeAllowedOutside)
            {
                FailMission();
            }
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && !missionFailed)
        {
            isPlayerInside = true;
            timeOutside = 0f; // Reset the penalty timer!
            
            zoneRenderer.material = greenZoneMat; // Turn the box green

            if (warningText != null)
            {
                warningText.text = "Target Locked. Keep following!";
                warningText.color = Color.green;
            }
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") && !missionFailed)
        {
            isPlayerInside = false;
            zoneRenderer.material = redZoneMat; // Turn the box back to red
        }
    }

    void FailMission()
    {
        missionFailed = true;
        
        if (warningText != null)
        {
            warningText.text = "MISSION FAILED! Target Escaped.";
        }

        // Optional: If you want to talk to your GameManager to restart the level
        // GameManager.instance.LevelFailed();
    }
}
