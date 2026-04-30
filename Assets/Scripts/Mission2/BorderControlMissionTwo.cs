using UnityEngine;
using UnityEngine.SceneManagement;

public class BorderControlMissionTwo : MonoBehaviour
{
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("WorldBorder"))
        {
            SceneManager.LoadScene("Mission2");
        }
    }
}
