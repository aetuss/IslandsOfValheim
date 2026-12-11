// A check of the built bundle, the way the mod opens it (whole, from memory), before it goes into a build:
// Unity.exe -batchmode -quit -projectPath <project> -executeMethod IoVCheck.Check
using System.IO;
using UnityEngine;

public static class IoVCheck
{
    public static void Check()
    {
        AssetBundle bundle = AssetBundle.LoadFromMemory(File.ReadAllBytes("Bundles/iov_models"));
        if (bundle == null) { Debug.LogError("IoV check: the bundle doesn't open"); return; }
        foreach (string name in bundle.GetAllAssetNames()) Debug.Log("IoV check: has " + name);
        foreach (string asset in bundle.GetAllAssetNames())
        {
            if (!asset.EndsWith(".fbx")) continue;
            string model = Path.GetFileNameWithoutExtension(asset);
            GameObject go = bundle.LoadAsset<GameObject>(model);
            Sprite icon = bundle.LoadAsset<Sprite>(model + "_icon");
            string parts = "";
            if (go != null) foreach (MeshFilter f in go.GetComponentsInChildren<MeshFilter>(true)) parts += " " + f.name + "(" + (f.sharedMesh != null ? f.sharedMesh.vertexCount + " verts" : "no mesh") + ")";
            Debug.Log("IoV check: " + model + " model " + (go != null ? "OK:" + parts : "MISSING") + "; icon " + (icon != null ? "OK " + icon.rect.size : "MISSING"));
        }
        bundle.Unload(true);
    }
}
