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
    const string Source = "Assets/IoV", Music = "Assets/IoVMusic", Bundle = "iov_models", Output = "Bundles";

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
            // (the lighthouse's meshes kept readable: its Col part is the collider you walk up its stair on, which the
            // game can't make from an unreadable mesh; and the isles' things whose *_hit parts are bumped into as they
            // are: the rowboat's hull had no collider at all, and a greydwarf walked through it, the user saw, tour 7)
            string modelName = Path.GetFileNameWithoutExtension(path);
            model.isReadable = modelName == "lighthouse" || modelName == "rowboat" || modelName == "eaglepillar";
            model.assetBundleName = path.EndsWith("_iconshape.fbx") ? "" : Bundle; // (a garment's worn shape: for its icon only)
            model.SaveAndReimport();
        }
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Source }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter texture = (TextureImporter)AssetImporter.GetAtPath(path);
            if (path.EndsWith("_tex.png") || path.EndsWith("_glow.png"))
            {
                // a model's painted texture or its glow map (models/_paint.py): a plain texture, with mipmaps, compressed
                texture.textureType = TextureImporterType.Default;
                texture.sRGBTexture = true;
                texture.mipmapEnabled = true;
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.filterMode = FilterMode.Point; // (pixel by pixel, as the game's own pictures)
                if (Path.GetFileName(path).StartsWith("lighthouse_"))
                {
                    // (the lighthouse's own pictures, its inside masonry, its wood and shingles: tiled over its parts,
                    // smooth close by, no square pixels at 1 m)
                    texture.wrapMode = TextureWrapMode.Repeat;
                    texture.filterMode = FilterMode.Trilinear;
                    texture.anisoLevel = 9; // (4 left the stair's undersides blurred, looked at slant from below, the user's try)
                }
                texture.alphaSource = TextureImporterAlphaSource.None;
                texture.isReadable = false;
                texture.textureCompression = TextureImporterCompression.CompressedHQ;
                texture.assetBundleName = Bundle;
                texture.SaveAndReimport();
                continue;
            }
            if (path.EndsWith("_metal.png"))
            {
                // armour's metal map (models/_paint.py, shine): where it is bare metal, in every channel; data, not colour
                texture.textureType = TextureImporterType.Default;
                texture.sRGBTexture = false;
                texture.mipmapEnabled = true;
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.filterMode = FilterMode.Point;
                texture.alphaSource = TextureImporterAlphaSource.FromInput;
                texture.isReadable = false;
                texture.textureCompression = TextureImporterCompression.CompressedHQ;
                texture.assetBundleName = Bundle;
                texture.SaveAndReimport();
                continue;
            }
            texture.textureType = TextureImporterType.Sprite;
            texture.spriteImportMode = SpriteImportMode.Single;
            texture.alphaIsTransparency = true;
            texture.mipmapEnabled = false;
            texture.isReadable = true; // (so the sheets can show it; 64 KB each)
            texture.textureCompression = TextureImporterCompression.Uncompressed;
            texture.assetBundleName = Bundle;
            texture.SaveAndReimport();
        }
        // the icons, drawn here from the models in the game's own materials and their painted textures (IoVRender),
        // not in Blender; then made sprites like any icon
        IoVRender.Icons(Source);
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Source }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.EndsWith("_icon.png")) continue;
            TextureImporter icon = (TextureImporter)AssetImporter.GetAtPath(path);
            icon.textureType = TextureImporterType.Sprite;
            icon.spriteImportMode = SpriteImportMode.Single;
            icon.alphaIsTransparency = true;
            icon.mipmapEnabled = false;
            icon.isReadable = true;
            icon.textureCompression = TextureImporterCompression.Uncompressed;
            icon.assetBundleName = Bundle;
            icon.SaveAndReimport();
        }
        // each model's parts' looks (<name>_looks.txt, written by Blender), read by the mod from the bundle
        foreach (string guid in AssetDatabase.FindAssets("t:TextAsset", new[] { Source }))
        {
            AssetImporter text = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
            text.assetBundleName = Bundle;
            text.SaveAndReimport();
        }
        // the land fights' music (Assets/IoVMusic), kept compressed (Vorbis) and unpacked as it plays, as the mod
        // loaded the files before; in the same bundle, so the mod reads it from the dll (no web request)
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Music }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            AudioImporter audio = (AudioImporter)AssetImporter.GetAtPath(path);
            AudioImporterSampleSettings sound = audio.defaultSampleSettings;
            sound.loadType = AudioClipLoadType.CompressedInMemory;
            sound.compressionFormat = AudioCompressionFormat.Vorbis;
            sound.quality = 0.85f;
            audio.defaultSampleSettings = sound;
            audio.forceToMono = false;
            audio.loadInBackground = false;
            audio.assetBundleName = Bundle;
            audio.SaveAndReimport();
        }
        Directory.CreateDirectory(Output);
        BuildPipeline.BuildAssetBundles(Output, BuildAssetBundleOptions.ChunkBasedCompression, BuildTarget.StandaloneWindows64);
        Debug.Log("IoV bundle built: " + Path.GetFullPath(Path.Combine(Output, Bundle)));
    }
}