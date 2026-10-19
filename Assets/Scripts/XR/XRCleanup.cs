using UnityEngine;

/// <summary>
/// Utility component attached to the XR Origin root to suppress distracting UI lasers and line visuals.
/// <para>
/// 1) Disables all <see cref="UnityEngine.XR.Interaction.Toolkit.Interactors.XRRayInteractor"/> components.
/// 2) Disables attached <see cref="LineRenderer"/> components on controller objects.
/// 3) Disables XRI 3.x interactor line visuals, ensuring clean cockpit/drone flight immersion.
/// </para>
/// Runs during <see cref="Awake"/> before graphics pipeline presentation.
/// </summary>
public class XRCleanup : MonoBehaviour
{
    /// <summary>
    /// Unity Awake callback. Executes visual laser suppression before initial frame presentation.
    /// </summary>
    private void Awake()
    {
        DisableRayInteractors();
    }

    /// <summary>
    /// Scans children for ray interactors, line renderers, and line visual scripts, setting their enabled state to false.
    /// </summary>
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
