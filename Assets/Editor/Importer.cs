using UnityEditor;
using UnityEngine;

/// Import rules for downloaded and Blender-made assets. File names decide everything:
/// *_d colour, *_n normal map, *_arm linear mask; models keep their material names (see Kit.Model).
public class Importer : AssetPostprocessor
{
    bool Mine { get { return assetPath.StartsWith("Assets/Resources/Props") || assetPath.StartsWith("Assets/Resources/Models") || assetPath.StartsWith("Assets/Resources/Tex") || assetPath.StartsWith("Assets/Resources/Pic") || assetPath.StartsWith("Assets/Resources/Sky"); } }
    void OnPreprocessTexture()
    {
        if (!Mine) return; var t = (TextureImporter)assetImporter; string n = System.IO.Path.GetFileNameWithoutExtension(assetPath); bool pic = assetPath.Contains("/Pic/");
        t.maxTextureSize = assetPath.Contains("w_goods_d") ? 4096 : pic || n.StartsWith("v_") ? 2048 : 1024; t.anisoLevel = pic ? 1 : 8; t.mipmapEnabled = !pic; t.wrapMode = pic ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; t.textureCompression = pic ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed; t.alphaIsTransparency = pic; if (pic) t.npotScale = TextureImporterNPOTScale.None;
        if (n.EndsWith("_n")) t.textureType = TextureImporterType.NormalMap; if (n.EndsWith("_arm")) t.sRGBTexture = false;
    }
    void OnPreprocessModel()
    {
        if (!Mine) return; var m = (ModelImporter)assetImporter; m.isReadable = true; m.importAnimation = false; m.animationType = ModelImporterAnimationType.None; m.importCameras = m.importLights = false; m.importBlendShapes = false; m.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; m.materialLocation = ModelImporterMaterialLocation.InPrefab; m.materialSearch = ModelImporterMaterialSearch.Local; m.materialName = ModelImporterMaterialName.BasedOnMaterialName; m.meshCompression = ModelImporterMeshCompression.Off; m.importNormals = ModelImporterNormals.Import; m.importTangents = ModelImporterTangents.CalculateMikk; m.useFileScale = true; m.bakeAxisConversion = true;
    }
    void OnPreprocessMaterialDescription(UnityEditor.AssetImporters.MaterialDescription d, Material m, AnimationClip[] c) { }
    void OnPostprocessMaterial(Material m) { if (!Mine) return; var s = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Shaders/Lit.shader"); if (s) m.shader = s; }
}
