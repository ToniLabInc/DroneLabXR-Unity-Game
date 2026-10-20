#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Professional Scene Hierarchy Organizer for DroneLabXR.
/// Automatically categorizes root GameObjects into clean, standard architectural groups
/// with identity transforms (Vector3.zero, Quaternion.identity, Vector3.one) and
/// preserves exact world positions and orientations (worldPositionStays = true).
/// </summary>
public static class SceneHierarchyOrganizer
{
    private const string CAT_MANAGEMENT = "--- [MANAGEMENT] ---";
    private const string CAT_LIGHTING   = "--- [LIGHTING & FX] ---";
    private const string CAT_ENV        = "--- [ENVIRONMENT] ---";
    private const string CAT_GAMEPLAY   = "--- [GAMEPLAY] ---";
    private const string CAT_PLAYER     = "--- [PLAYER & ACTORS] ---";
    private const string CAT_UI_CAM     = "--- [UI & CAMERAS] ---";

    private static readonly HashSet<string> CategoryHeaders = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        CAT_MANAGEMENT,
        CAT_LIGHTING,
        CAT_ENV,
        CAT_GAMEPLAY,
        CAT_PLAYER,
        CAT_UI_CAM
    };

    [MenuItem("Tools/DroneLabXR/Organize Active Scene Hierarchy")]
    public static void OrganizeActiveScene()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.isLoaded)
        {
            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog("Hierarchy Organizer", "No active loaded scene to organize.", "OK");
            }
            return;
        }

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Organize Scene Hierarchy");
        int groupIndex = Undo.GetCurrentGroup();

        int movedCount = OrganizeScene(activeScene);

        Undo.CollapseUndoOperations(groupIndex);
        EditorSceneManager.MarkSceneDirty(activeScene);
        Debug.Log($"<color=green>[SceneHierarchyOrganizer]</color> Successfully organized {movedCount} root objects in scene '{activeScene.name}'!");
    }

    [MenuItem("Tools/DroneLabXR/Organize All Scenes (Batch)")]
    public static void OrganizeAllScenes()
    {
        string[] scenes = new string[]
        {
            "Assets/Scenes/Login.unity",
            "Assets/Scenes/Menu.unity",
            "Assets/Scenes/Mission1.unity",
            "Assets/Scenes/Mission2.unity",
            "Assets/Scenes/Mission3.unity",
            "Assets/Scenes/Mission4.unity",
            "Assets/Scenes/Mission5.unity"
        };

        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        int totalOrganized = 0;
        foreach (string scenePath in scenes)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            if (!scene.isLoaded) continue;

            int moved = OrganizeScene(scene);
            totalOrganized += moved;
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[SceneHierarchyOrganizer] Organized & saved '{scene.name}' ({moved} objects categorized).");
        }

        if (!Application.isBatchMode)
        {
            EditorUtility.DisplayDialog(
                "Hierarchy Organizer Complete",
                $"All active mission scenes have been successfully reorganized into standard categories!\nTotal root objects structured: {totalOrganized}",
                "Great!"
            );
        }
    }

    /// <summary>
    /// Categorizes root objects of the specified scene into standard folders.
    /// Preserves exact world transforms (worldPositionStays = true).
    /// </summary>
    public static int OrganizeScene(Scene scene)
    {
        GameObject[] rootObjects = scene.GetRootGameObjects();

        // 1. Ensure category folder parents exist with identity transforms
        Transform tManagement = GetOrCreateCategory(scene, CAT_MANAGEMENT);
        Transform tLighting   = GetOrCreateCategory(scene, CAT_LIGHTING);
        Transform tEnv        = GetOrCreateCategory(scene, CAT_ENV);
        Transform tGameplay   = GetOrCreateCategory(scene, CAT_GAMEPLAY);
        Transform tPlayer     = GetOrCreateCategory(scene, CAT_PLAYER);
        Transform tUiCam      = GetOrCreateCategory(scene, CAT_UI_CAM);

        int movedCount = 0;

        foreach (GameObject go in rootObjects)
        {
            if (go == null) continue;
            string goName = go.name.Trim();

            // Skip the organizational category parents themselves
            if (CategoryHeaders.Contains(goName)) continue;

            Transform targetCategory = ClassifyObject(go, goName, tManagement, tLighting, tEnv, tGameplay, tPlayer, tUiCam);

            if (targetCategory != null && go.transform.parent != targetCategory)
            {
                Undo.SetTransformParent(go.transform, targetCategory, "Categorize GameObject");
                movedCount++;

                // Automatically apply mobile VR static batching to static environment meshes
                if (targetCategory == tEnv)
                {
                    ApplyStaticFlagsRecursively(go);
                }
            }
        }

        // Sort categories to the top in a consistent aesthetic order
        tManagement.SetSiblingIndex(0);
        tLighting.SetSiblingIndex(1);
        tEnv.SetSiblingIndex(2);
        tGameplay.SetSiblingIndex(3);
        tPlayer.SetSiblingIndex(4);
        tUiCam.SetSiblingIndex(5);

        return movedCount;
    }

    [MenuItem("Tools/DroneLabXR/Optimize Environment Static Batching (Active Scene)")]
    public static void OptimizeEnvironmentStaticActiveScene()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.isLoaded) return;

        int count = 0;
        foreach (GameObject root in activeScene.GetRootGameObjects())
        {
            if (string.Equals(root.name, CAT_ENV, StringComparison.OrdinalIgnoreCase) ||
                root.name.ToLowerInvariant().Contains("environment") ||
                root.name.ToLowerInvariant().Contains("borders"))
            {
                ApplyStaticFlagsRecursively(root);
                count++;
            }
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        Debug.Log($"<color=green>[SceneHierarchyOrganizer]</color> Applied Batching Static optimization to {count} environment trees in '{activeScene.name}'!");
    }

    /// <summary>
    /// Recursively marks static environment meshes with BatchingStatic and OccludeeStatic
    /// flags for mobile GPU draw call merging on Meta Quest 3S.
    /// Excludes rigidbodies and animated objects.
    /// </summary>
    public static void ApplyStaticFlagsRecursively(GameObject go)
    {
        if (go == null) return;
        if (go.GetComponent<Rigidbody>() != null) return;
        if (go.GetComponent<Animation>() != null || go.GetComponent<Animator>() != null) return;

        StaticEditorFlags currentFlags = GameObjectUtility.GetStaticEditorFlags(go);
        StaticEditorFlags targetFlags = currentFlags | StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic;

        if (currentFlags != targetFlags)
        {
            GameObjectUtility.SetStaticEditorFlags(go, targetFlags);
        }

        for (int i = 0; i < go.transform.childCount; i++)
        {
            ApplyStaticFlagsRecursively(go.transform.GetChild(i).gameObject);
        }
    }

    private static Transform GetOrCreateCategory(Scene scene, string categoryName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (string.Equals(root.name, categoryName, StringComparison.OrdinalIgnoreCase))
            {
                // Enforce identity transform
                root.transform.position = Vector3.zero;
                root.transform.rotation = Quaternion.identity;
                root.transform.localScale = Vector3.one;
                return root.transform;
            }
        }

        GameObject newCategory = new GameObject(categoryName);
        newCategory.transform.position = Vector3.zero;
        newCategory.transform.rotation = Quaternion.identity;
        newCategory.transform.localScale = Vector3.one;
        SceneManager.MoveGameObjectToScene(newCategory, scene);
        Undo.RegisterCreatedObjectUndo(newCategory, "Create Hierarchy Category");

        return newCategory.transform;
    }

    /// <summary>
    /// Assigns a GameObject to the appropriate architectural category.
    /// </summary>
    private static Transform ClassifyObject(
        GameObject go,
        string name,
        Transform tManagement,
        Transform tLighting,
        Transform tEnv,
        Transform tGameplay,
        Transform tPlayer,
        Transform tUiCam)
    {
        string lower = name.ToLowerInvariant();

        // 1. MANAGEMENT
        if (lower.Contains("gamemanager") ||
            lower.Contains("missionmanager") ||
            lower.Contains("networkmanager") ||
            lower.Contains("authmanager") ||
            lower.Contains("loginmanager") ||
            lower.Contains("mainmenumanager") ||
            lower.Contains("swarmmanager") ||
            lower.Contains("quizmanager") ||
            lower.Contains("xrcleanup") ||
            lower.Contains("xr interaction manager") ||
            lower.Contains("eventsystem"))
        {
            return tManagement;
        }

        // 2. LIGHTING & FX
        if (lower.Contains("directional light") ||
            lower.Contains("global volume") ||
            lower.Contains("reflection probe") ||
            lower.Contains("point light") ||
            lower.Contains("spot light") ||
            lower.Contains("lightprobe"))
        {
            return tLighting;
        }

        // 3. CAMERAS & UI
        if (lower.Contains("streamcamera") ||
            lower.Contains("dashcamera") ||
            lower.Contains("minimapcamera") ||
            lower.Contains("fpvstream") ||
            lower.Contains("canvas") ||
            lower.Contains("tvscreen") ||
            lower.Contains("missionquit") ||
            lower.Contains("main camera") ||
            lower.Contains("camera") ||
            lower.Contains("quad"))
        {
            return tUiCam;
        }

        // 4. PLAYER & ACTORS
        if (lower.Contains("xr origin") ||
            lower.Contains("droneparent") ||
            lower.Contains("enemydrone") ||
            lower.Contains("drone1") ||
            lower.Contains("drone2") ||
            lower.Contains("drone3") ||
            lower.Contains("player") ||
            lower.StartsWith("assign"))
        {
            return tPlayer;
        }

        // 5. GAMEPLAY (Waypoints, scan zones, markers, rings)
        if (lower.Contains("waypoint") ||
            lower.Contains("checkpoint") ||
            lower.Contains("marker") ||
            lower.Contains("scanzone") ||
            lower.Contains("ring") ||
            lower.Contains("zone") ||
            lower.StartsWith("sector") ||
            lower.Contains("mini_world_center"))
        {
            return tGameplay;
        }

        // 6. ENVIRONMENT & WORLD
        // Includes Terrain, Borders, Walls, Sidewalks, Grass, Walkways, Streets, Lamps, Fences, Signs, Stones
        if (lower.Contains("environment") ||
            lower.Contains("enviroment") ||
            lower.Contains("borders") ||
            lower.Contains("terrain") ||
            lower.Contains("forest") ||
            lower.Contains("obstacles") ||
            lower.Contains("obsticles") ||
            lower.Contains("grass") ||
            lower.Contains("sidewalk") ||
            lower.Contains("walkway") ||
            lower.Contains("street") ||
            lower.Contains("lamp") ||
            lower.Contains("fence") ||
            lower.Contains("wall") ||
            lower.Contains("road") ||
            lower.Contains("sign") ||
            lower.Contains("stone") ||
            lower.Contains("concrete") ||
            lower.Contains("real_world_center") ||
            lower.Contains("lobbymusicplayer") ||
            lower.Contains("lobbymussicplayer"))
        {
            return tEnv;
        }

        // Default fallback for remaining props/geometry: Environment
        return tEnv;
    }
}
#endif
