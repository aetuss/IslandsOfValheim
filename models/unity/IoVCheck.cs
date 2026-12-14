// A check of the built bundle, the way the mod opens it (whole, from memory), before it goes into a build:
// Unity.exe -batchmode -quit -projectPath <project> -executeMethod IoVCheck.Check
// Every model build-models.ps1 made (IOV_MODELS: their names) must be in it with its icon and its looks, and every
// part of each model must have a look (a part without one shows grey in the game). Anything wrong is a line with
// MISSING or NO LOOK, which stops the build (Fable's review, 2026-12-11: a missing model printed nothing).
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class IoVCheck
{
    public static void Check()
    {
        AssetBundle bundle = AssetBundle.LoadFromMemory(File.ReadAllBytes("Bundles/iov_models"));
        if (bundle == null) { Debug.LogError("IoV check: the bundle doesn't open"); return; }
        foreach (string name in bundle.GetAllAssetNames()) Debug.Log("IoV check: has " + name);
        List<string> models = new List<string>();
        string wanted = System.Environment.GetEnvironmentVariable("IOV_MODELS");
        if (!string.IsNullOrEmpty(wanted)) models.AddRange(wanted.Split(','));
        foreach (string asset in bundle.GetAllAssetNames())
        {
            string model = Path.GetFileNameWithoutExtension(asset);
            if (asset.EndsWith(".fbx") && !models.Contains(model)) models.Add(model);
        }
        foreach (string model in models)
        {
            GameObject go = bundle.LoadAsset<GameObject>(model);
            Sprite icon = bundle.LoadAsset<Sprite>(model + "_icon");
            TextAsset looks = bundle.LoadAsset<TextAsset>(model + "_looks");
            HashSet<string> looked = new HashSet<string>();
            if (looks != null)
                foreach (string line in looks.text.Split('\n'))
                {
                    string[] f = line.Trim().Split(' ');
                    if (f.Length >= 9) looked.Add(f[0]);
                }
            string parts = "";
            if (go != null)
                foreach (MeshFilter f in go.GetComponentsInChildren<MeshFilter>(true))
                    parts += " " + f.name + "(" + (f.sharedMesh != null ? f.sharedMesh.vertexCount + " verts" : "no mesh") + (looked.Contains(f.name) ? "" : ", NO LOOK") + ")";
            Debug.Log("IoV check: " + model + " model " + (go != null ? "OK:" + parts : "MISSING") + "; icon " + (icon != null ? "OK " + icon.rect.size : "MISSING") +
                "; looks " + (looks != null ? "OK" : "MISSING"));
        }
        // and each piece of music (IOV_MUSIC: their names) there, whole, as a sound (NO SOUND stops the build)
        string pieces = System.Environment.GetEnvironmentVariable("IOV_MUSIC");
        if (!string.IsNullOrEmpty(pieces))
            foreach (string piece in pieces.Split(','))
            {
                AudioClip clip = bundle.LoadAsset<AudioClip>(piece);
                Debug.Log("IoV check: music " + piece + " " + (clip != null && clip.length > 1f ? "OK " + clip.length.ToString("0.0") + " s, " + clip.channels + " channels, " + clip.frequency + " Hz" : "NO SOUND"));
            }
        bundle.Unload(true);
    }
}
