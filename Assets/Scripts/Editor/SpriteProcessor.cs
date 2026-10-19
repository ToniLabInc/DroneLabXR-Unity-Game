using UnityEditor;
using UnityEngine;

/// <summary>
/// Unity Editor asset post-processor that automatically converts textures placed
/// in the QuizPack graphs folder into 2D UI Sprites with appropriate import settings.
/// </summary>
public class SpriteProcessor : AssetPostprocessor
{
    /// <summary>
    /// Unity AssetPostprocessor callback. Intercepts texture imports under Assets/Resources/QuizPack/graphs
    /// and configures them as single sprites with transparency enabled and mipmaps disabled.
    /// </summary>
    private void OnPreprocessTexture()
    {
        // Only target textures in the QuizPack/graphs folder
        if (assetPath.Contains("Assets/Resources/QuizPack/graphs"))
        {
            TextureImporter textureImporter = (TextureImporter)assetImporter;
            
            // If it's already a Sprite, leave it alone to save time
            if (textureImporter.textureType != TextureImporterType.Sprite)
            {
                textureImporter.textureType = TextureImporterType.Sprite;
                textureImporter.spriteImportMode = SpriteImportMode.Single;
                textureImporter.alphaIsTransparency = true;
                textureImporter.mipmapEnabled = false; // Don't need mipmaps for UI images
            }
        }
    }
}
