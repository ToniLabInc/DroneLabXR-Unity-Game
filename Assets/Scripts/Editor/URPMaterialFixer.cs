using UnityEngine;
using UnityEditor;

/// <summary>
/// Unity Editor utility window/command that batch upgrades legacy materials to the Universal Render Pipeline (URP).
/// </summary>
public class URPMaterialFixer : EditorWindow
{
    /// <summary>
    /// Scans the Polytope Studio assets folder for standard materials and converts their shaders
    /// to <c>Universal Render Pipeline/Simple Lit</c> to resolve unrendered pink/magenta materials.
    /// </summary>
    [MenuItem("Tools/Fix Pink Materials (URP)")]
    public static void FixMaterials()
    {
        // Find all materials in the Polytope Studio folder
        string[] allMaterials = AssetDatabase.FindAssets("t:Material", new[] { "Assets/Polytope Studio" });
        Shader urpShader = Shader.Find("Universal Render Pipeline/Simple Lit");

        if (urpShader == null)
        {
            Debug.LogError("Could not find URP Simple Lit shader!");
            return;
        }

        int count = 0;
        foreach (string guid in allMaterials)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);

            if (mat != null)
            {
                // Force the shader to URP Simple Lit
                mat.shader = urpShader;
                EditorUtility.SetDirty(mat);
                count++;
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"Successfully fixed {count} pink materials for URP!");
    }
}
