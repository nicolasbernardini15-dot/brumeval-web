using UnityEditor;

/// Réglages d'import des images d'interface (Assets/Resources/UI) et des icônes (Assets/Resources/Icons) :
/// taille d'origine (pas de puissance de 2 forcée), pas de mipmaps, bords nets, transparence propre.
public class UiImport : AssetPostprocessor
{
    static bool IsUi(string path)
    {
        path = path.Replace('\\', '/');
        return path.StartsWith("Assets/Resources/UI/") || path.StartsWith("Assets/Resources/Icons/");
    }

    void OnPreprocessTexture()
    {
        if (!IsUi(assetPath)) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Default;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = UnityEngine.TextureWrapMode.Clamp;
        importer.maxTextureSize = 1024;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
