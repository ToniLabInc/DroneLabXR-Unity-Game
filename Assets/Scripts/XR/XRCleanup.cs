using UnityEngine;


/// <summary>
/// Attach to the XR Origin root.
/// 1) Disables all XR Ray Interactors (removes the red laser lines from controllers)
/// 2) Disables all XR Line Renderers (belt-and-suspenders approach)
/// Runs in Awake so it fires before anything renders.
/// </summary>
public class XRCleanup : MonoBehaviour
{
    private void Awake()
    {
        DisableRayInteractors();
    }

    private void DisableRayInteractors()
    {
        // 1. Disable all Ray Interactors (these create the laser pointer + line)
        UnityEngine.XR.Interaction.Toolkit.Interactors.XRRayInteractor[] rays = GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Interactors.XRRayInteractor>(true);
        foreach (var ray in rays)
        {
            ray.enabled = false;
        }

        // 2. Disable all Line Renderers on the controllers (the visual red/white line)
        LineRenderer[] lines = GetComponentsInChildren<LineRenderer>(true);
        foreach (var line in lines)
        {
            line.enabled = false;
        }

        // 3. Disable XRInteractorLineVisual components (XRI 3.x uses these to draw the line)
        MonoBehaviour[] allComponents = GetComponentsInChildren<MonoBehaviour>(true);
        foreach (var comp in allComponents)
        {
            if (comp != null && comp.GetType().Name.Contains("LineVisual"))
            {
                comp.enabled = false;
            }
        }

        Debug.Log("[XRCleanup] Disabled all ray interactors and line renderers.");
    }
}
