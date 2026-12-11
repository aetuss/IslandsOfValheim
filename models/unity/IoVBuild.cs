// The Unity side of the mod's models (copied into the Unity project's Assets/Editor by build-models.ps1).
// Run in batch mode: Unity.exe -batchmode -quit -projectPath <project> -executeMethod IoVBuild.Build
// Everything in Assets/IoV goes into one asset bundle, iov_models: the models as meshes only (their materials
// are made in the game, on the game's own Standard shader, so no shader is carried in the bundle), the icons
// as sprites (drawn by Unity, IoVRender.Icons, before the bundle is built: run it without -nographics).
using System.IO;
using UnityEditor;
using UnityEngine;

public static class IoVBuild
{
    const string Source = "Assets/IoV", Bundle = "iov_models", Output = "Bundles";

    public static void Build()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { Source }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            ModelImporter model = (ModelImporter)AssetImporter.GetAtPath(path);
            model.materialImportMode = ModelImporterMaterialImportMode.None;
            model.importAnimation = false;
            model.importCameras = false;
            model.importLights = false;
            model.isReadable = false;
            model.assetBundleName = Bundle;
            model.SaveAndReimport();
        }
        // the icons, drawn here from the models in the game's own materials (IoVRender), not in Blender
        IoVRender.Icons(Source);
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Source }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter texture = (TextureImporter)AssetImporter.GetAtPath(path);
            texture.textureType = TextureImporterType.Sprite;
            texture.spriteImportMode = SpriteImportMode.Single;
            texture.alphaIsTransparency = true;
            texture.mipmapEnabled = false;
            texture.isReadable = true; // (so the sheets can show it; 64 KB each)
            texture.textureCompression = TextureImporterCompression.Uncompressed;
            texture.assetBundleName = Bundle;
            texture.SaveAndReimport();
        }
        // each model's parts' looks (<name>_looks.txt, written by Blender), read by the mod from the bundle
        foreach (string guid in AssetDatabase.FindAssets("t:TextAsset", new[] { Source }))
        {
            AssetImporter text = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
            text.assetBundleName = Bundle;
            text.SaveAndReimport();
        }
        Directory.CreateDirectory(Output);
        BuildPipeline.BuildAssetBundles(Output, BuildAssetBundleOptions.ChunkBasedCompression, BuildTarget.StandaloneWindows64);
        Debug.Log("IoV bundle built: " + Path.GetFullPath(Path.Combine(Output, Bundle)));
    }
}