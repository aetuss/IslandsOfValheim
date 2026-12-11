// Each model of the bundle drawn as the game draws it, for me to look at before anyone plays it (the user's,
// 2026-12-11: Blender's previews light both sides of every face and use their own colours, and the charm
// showed blue in the game though fine in them). The game's Unity version, the game's Standard shader, a
// material made the way the mod makes it (Models.Dress) from the part's look in the bundle, a sun and a sky's
// light; the thing standing and lying on its side. Pictures in <project>/Renders.
// Unity.exe -batchmode -quit -projectPath <project> -executeMethod IoVRender.Render   (not -nographics)
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

public static class IoVRender
{
    public static void Render()
    {
        AssetBundle bundle = AssetBundle.LoadFromMemory(File.ReadAllBytes("Bundles/iov_models"));
        if (bundle == null) { Debug.LogError("IoV render: the bundle doesn't open"); return; }
        Directory.CreateDirectory("Renders");
        Shader standard = Shader.Find("Standard");

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.42f, 0.55f, 0.72f);
        RenderSettings.ambientEquatorColor = new Color(0.40f, 0.42f, 0.40f);
        RenderSettings.ambientGroundColor = new Color(0.20f, 0.18f, 0.14f);
        GameObject sun = new GameObject("Sun");
        Light light = sun.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.1f;
        light.color = new Color(1f, 0.96f, 0.88f);
        sun.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
        GameObject eye = new GameObject("Camera");
        Camera cam = eye.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.36f, 0.33f, 0.26f); // (sand-ish, like the ground they lie on)
        cam.orthographic = true;
        cam.nearClipPlane = 0.01f;
        cam.farClipPlane = 50f;
        RenderTexture target = new RenderTexture(512, 512, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = target;

        foreach (string asset in bundle.GetAllAssetNames())
        {
            if (!asset.EndsWith(".fbx")) continue;
            string model = Path.GetFileNameWithoutExtension(asset);
            GameObject source = bundle.LoadAsset<GameObject>(model);
            TextAsset looks = bundle.LoadAsset<TextAsset>(model + "_looks");
            if (source == null || looks == null) { Debug.LogError("IoV render: " + model + " has no model or no looks"); continue; }
            foreach (string pose in new[] { "standing", "lying" })
            {
                GameObject made = Object.Instantiate(source);
                if (pose == "lying") made.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                foreach (MeshRenderer r in made.GetComponentsInChildren<MeshRenderer>(true))
                {
                    Material m = new Material(standard);
                    float[] look = Look(looks.text, r.gameObject.name);
                    m.color = new Color(look[0], look[1], look[2]);
                    m.SetFloat("_Glossiness", look[3]);
                    m.SetFloat("_Metallic", look[4]);
                    if (look[5] + look[6] + look[7] > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(look[5], look[6], look[7])); }
                    r.sharedMaterial = m;
                }
                Bounds b = new Bounds(made.transform.position, Vector3.zero);
                foreach (Renderer r in made.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
                cam.orthographicSize = Mathf.Max(b.extents.x, b.extents.y, b.extents.z) * 1.4f;
                Vector3 from = new Vector3(0.6f, 0.75f, -1f).normalized;
                eye.transform.position = b.center + from * Mathf.Max(2f, b.extents.magnitude * 4f); // (far enough for any size: a small thing was cut by the near plane)
                eye.transform.LookAt(b.center);
                cam.Render();
                RenderTexture.active = target;
                Texture2D picture = new Texture2D(512, 512, TextureFormat.RGB24, false);
                picture.ReadPixels(new Rect(0, 0, 512, 512), 0, 0);
                picture.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine("Renders", model + "_" + pose + ".png"), picture.EncodeToPNG());
                Object.DestroyImmediate(made);
            }
            Debug.Log("IoV render: " + model + " drawn");
        }
        bundle.Unload(true);
    }

    // A part's look: r g b gloss metallic glow-r glow-g glow-b (grey if the part isn't listed)
    static float[] Look(string text, string part)
    {
        foreach (string line in text.Split('\n'))
        {
            string[] f = line.Trim().Split(' ');
            if (f.Length < 9 || f[0] != part) continue;
            float[] v = new float[8];
            for (int i = 0; i < 8; i++) v[i] = float.Parse(f[i + 1], CultureInfo.InvariantCulture);
            return v;
        }
        Debug.LogWarning("IoV render: no look for " + part);
        return new float[] { 0.6f, 0.6f, 0.6f, 0.2f, 0f, 0f, 0f, 0f };
    }
}
