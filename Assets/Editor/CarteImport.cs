using System.IO;
using UnityEditor;
using UnityEngine;

/// Réglages d'import des cartes peintes (Assets/Resources/Sprites/carte_*.png).
/// Par défaut Unity ramène leur hauteur à une puissance de 2 (2048 x 1152 devient 2048 x 1024) : l'image
/// perd de la finesse. On garde ici la taille d'origine, sans mipmaps (inutiles en 2D vue de dessus).
public class CarteImport : AssetPostprocessor
{
    const string Folder = "Assets/Resources/Sprites";

    static bool IsCarte(string path)
    {
        return path.Replace('\\', '/').StartsWith(Folder + "/") && Path.GetFileName(path).StartsWith("carte_");
    }

    void OnPreprocessTexture()
    {
        if (!IsCarte(assetPath)) return;
        var importer = (TextureImporter)assetImporter;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = 2048;
        importer.mipmapEnabled = false;
    }

    /// À lancer une fois après avoir récupéré ce script : réimporte les cartes déjà présentes.
    [MenuItem("Brumeval/Réimporter les cartes peintes")]
    public static void Reimport()
    {
        int n = 0;
        foreach (var guid in AssetDatabase.FindAssets("carte_ t:Texture2D", new[] { Folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!IsCarte(path)) continue;
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            n++;
        }
        Debug.Log("Cartes peintes réimportées : " + n);
    }
}
