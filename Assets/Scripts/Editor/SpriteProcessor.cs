using UnityEditor;
using UnityEngine;

public class SpriteProcessor : AssetPostprocessor
{
    void OnPreprocessTexture()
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
