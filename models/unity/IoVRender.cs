// The mod's models as the game draws them, by the game's Unity version: (1) the inventory icons, made here and
// not in Blender, from the very materials the mod gives the model in the game (Models.Dress: the game's Standard
// shader, each part's look from <name>_looks.txt), so an icon can't show other colours than the thing on the
// ground (the user's, 2026-12-11: the flask's icon was full and deep, on the ground it looked empty); (2) a sheet
// per model to look at before anyone plays it: standing, lying on one face, on the other, from a player's height,
// in a day's light with the sky in its shine as the game has it, and the icon.
// Linear colour, as the game. Not -nographics (it draws).
//   Unity.exe -batchmode -quit -projectPath <project> -executeMethod IoVBuild.Build     (calls Icons, then builds)
//   Unity.exe -batchmode -quit -projectPath <project> -executeMethod IoVRender.Render   (the sheets, from the bundle)
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class IoVRender
{
    const int Icon = 128, Big = 512, Cell = 384;

    // ---- the game's light, roughly: a day's sun, the sky's light round, and the sky in glossy things' shine ----
    static Light sun;
    static Camera cam;

    static void Stage()
    {
        if (cam != null) return;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.fog = false;
        // the sky as glossy things show it (in the game a glossy flask showed the sky's pale shine on its side)
        Cubemap sky = new Cubemap(32, TextureFormat.RGBA32, true);
        for (int face = 0; face < 6; face++)
        {
            Color[] px = new Color[32 * 32];
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    Vector3 d = Direction((CubemapFace)face, (x + 0.5f) / 32f * 2f - 1f, (y + 0.5f) / 32f * 2f - 1f);
                    float up = d.normalized.y;
                    px[y * 32 + x] = up >= 0f ? Color.Lerp(new Color(0.80f, 0.84f, 0.86f), new Color(0.45f, 0.62f, 0.85f), Mathf.Sqrt(up))
                                              : Color.Lerp(new Color(0.55f, 0.50f, 0.40f), new Color(0.30f, 0.25f, 0.17f), Mathf.Sqrt(-up));
                }
            sky.SetPixels(px, (CubemapFace)face);
        }
        sky.Apply(true);
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        RenderSettings.customReflectionTexture = sky;
        RenderSettings.reflectionIntensity = 1f;

        sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.93f, 0.82f);
        sun.shadows = LightShadows.None;
        cam = new GameObject("Camera").AddComponent<Camera>();
        cam.orthographic = true;
        cam.nearClipPlane = 0.01f;
        cam.farClipPlane = 50f;
        cam.allowMSAA = true;
    }

    static Vector3 Direction(CubemapFace face, float u, float v)
    {
        switch (face)
        {
            case CubemapFace.PositiveX: return new Vector3(1f, -v, -u);
            case CubemapFace.NegativeX: return new Vector3(-1f, -v, u);
            case CubemapFace.PositiveY: return new Vector3(u, 1f, v);
            case CubemapFace.NegativeY: return new Vector3(u, -1f, -v);
            case CubemapFace.PositiveZ: return new Vector3(u, -v, 1f);
            default: return new Vector3(-u, -v, -1f);
        }
    }

    // ---- a model dressed as Models.Dress dresses it in the game ----
    static GameObject Dressed(GameObject source, string looks, Texture2D painted, Texture2D glow = null)
    {
        GameObject made = Object.Instantiate(source);
        Shader standard = Shader.Find("Standard");
        foreach (MeshRenderer r in made.GetComponentsInChildren<MeshRenderer>(true))
        {
            float[] look = Look(looks, r.gameObject.name);
            Material m = new Material(standard);
            m.color = painted != null ? Color.white : new Color(look[0], look[1], look[2]); // (a painted model: its colours are in its picture)
            if (painted != null) m.mainTexture = painted;
            m.SetFloat("_Glossiness", look[3]);
            m.SetFloat("_Metallic", look[4]);
            if (glow != null) { m.EnableKeyword("_EMISSION"); m.SetTexture("_EmissionMap", glow); m.SetColor("_EmissionColor", Color.white); } // (its glow painted: models/_paint.py, the parts' and the marks')
            else if (look[5] + look[6] + look[7] > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(look[5], look[6], look[7])); }
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }
        return made;
    }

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

    // the icon's view, from the looks' "@icon x y z roll" line (Blender's axes: x right, y back, z up; the way from
    // the thing to the eye), turned into Unity's (the fbx comes in as x -> -x, z -> y, y -> -z)
    static void IconView(string looks, out Vector3 from, out float roll)
    {
        from = new Vector3(-0.40f, 0.36f, 0.60f);
        roll = -20f;
        foreach (string line in looks.Split('\n'))
        {
            string[] f = line.Trim().Split(' ');
            if (f.Length < 5 || f[0] != "@icon") continue;
            float x = float.Parse(f[1], CultureInfo.InvariantCulture), y = float.Parse(f[2], CultureInfo.InvariantCulture), z = float.Parse(f[3], CultureInfo.InvariantCulture);
            from = new Vector3(-x, z, -y);
            roll = float.Parse(f[4], CultureInfo.InvariantCulture);
        }
        from.Normalize();
    }

    static Bounds BoundsOf(GameObject made)
    {
        Bounds b = new Bounds(made.transform.position, Vector3.zero);
        bool first = true;
        foreach (Renderer r in made.GetComponentsInChildren<Renderer>())
        {
            if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
        }
        return b;
    }

    // one picture of the thing, the eye along from (towards the thing), filling the picture's fill part of it
    static Texture2D Shoot(GameObject made, Vector3 from, float roll, int size, Color back, float fill, bool sunFromEye)
    {
        Stage();
        Bounds b = BoundsOf(made);
        cam.transform.position = b.center + from * Mathf.Max(3f, b.extents.magnitude * 6f);
        cam.transform.LookAt(b.center, Vector3.up);
        cam.transform.Rotate(0f, 0f, roll, Space.Self);
        if (sunFromEye)
        {
            // the icon's light: from the upper left, a little in front, the shadows not as deep as a day's
            sun.transform.rotation = Quaternion.LookRotation(cam.transform.forward * 0.9f - cam.transform.up * 0.75f + cam.transform.right * 0.55f, cam.transform.up);
            sun.intensity = 1.35f;
            Ambient(0.62f);
        }
        else
        {
            // a day's sun, high and from the side: strong, the shade deep (measured in the user's picture of the
            // game, 2026-12-11: the storm glass's cap in the sun 0.67 0.38 0.19 for its 0.40 0.27 0.16, its posts
            // in shade 0.15 0.12 0.08)
            sun.transform.rotation = Quaternion.Euler(50f, -40f, 0f);
            sun.intensity = 1.35f;
            Ambient(0.40f);
        }
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = back;
        RenderTexture target = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        target.antiAliasing = 8;
        cam.targetTexture = target;

        // twice: once to see where it lies in the picture, then fitted to fill it
        cam.orthographicSize = b.extents.magnitude * 1.2f;
        for (int pass = 0; pass < 2; pass++)
        {
            Texture2D seen = Grab(target);
            if (pass == 1) { cam.targetTexture = null; Object.DestroyImmediate(target); Grade(seen); return seen; }
            int x0 = size, y0 = size, x1 = -1, y1 = -1;
            Color[] px = seen.GetPixels();
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    if (Different(px[y * size + x], back)) { x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y); }
            Object.DestroyImmediate(seen);
            if (x1 < 0) break;
            float unit = cam.orthographicSize * 2f / size;
            Vector3 shift = cam.transform.right * ((x0 + x1 + 1) * 0.5f - size * 0.5f) * unit + cam.transform.up * ((y0 + y1 + 1) * 0.5f - size * 0.5f) * unit;
            cam.transform.position += shift;
            cam.orthographicSize = Mathf.Max(x1 - x0 + 1, y1 - y0 + 1) * unit * 0.5f / fill;
        }
        Texture2D last = Grab(target);
        cam.targetTexture = null;
        Object.DestroyImmediate(target);
        Grade(last);
        return last;
    }

    static void Ambient(float k)
    {
        RenderSettings.ambientSkyColor = new Color(0.78f, 0.90f, 1.10f) * k;
        RenderSettings.ambientEquatorColor = new Color(0.80f, 0.80f, 0.74f) * k;
        RenderSettings.ambientGroundColor = new Color(0.45f, 0.38f, 0.28f) * k;
    }

    // the game's colour grading, roughly: a little fuller than the materials' (measured, 2026-12-11: a lit spatula's
    // 0.66 0.50 0.30 showed 0.73 0.56 0.30, a biscuit's 0.84 0.78 0.64 showed 0.72 0.65 0.53; 1.3 had them orange)
    static void Grade(Texture2D t)
    {
        Color[] px = t.GetPixels();
        for (int i = 0; i < px.Length; i++)
        {
            Color c = px[i];
            float grey = (c.r + c.g + c.b) / 3f;
            px[i] = new Color(Mathf.Clamp01(grey + (c.r - grey) * 1.1f), Mathf.Clamp01(grey + (c.g - grey) * 1.1f), Mathf.Clamp01(grey + (c.b - grey) * 1.1f), c.a);
        }
        t.SetPixels(px);
        t.Apply();
    }

    static bool Different(Color a, Color b)
    {
        return Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) + Mathf.Abs(a.a - b.a) > 0.01f;
    }

    static Texture2D Grab(RenderTexture target)
    {
        cam.Render();
        RenderTexture.active = target;
        Texture2D t = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false, false);
        t.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
        t.Apply();
        RenderTexture.active = null;
        return t;
    }

    // the icon: drawn big on nothing, a dark line round it (as the game's icons have), made small
    static Texture2D MakeIcon(GameObject made, string looks)
    {
        Vector3 from;
        float roll;
        IconView(looks, out from, out roll);
        Texture2D big = Shoot(made, from, roll, Big, new Color(0f, 0f, 0f, 0f), 0.86f, true);
        Color[] px = big.GetPixels();
        Color line = new Color(0.07f, 0.05f, 0.035f, 1f);
        Color[] lined = new Color[px.Length];
        const int reach = 6; // (in the big picture: a line of about 1.5 of the icon's pixels)
        for (int y = 0; y < Big; y++)
            for (int x = 0; x < Big; x++)
            {
                float near = 0f;
                for (int dy = -reach; dy <= reach && near < 1f; dy++)
                    for (int dx = -reach; dx <= reach; dx++)
                    {
                        if (dx * dx + dy * dy > reach * reach) continue;
                        int xx = x + dx, yy = y + dy;
                        if (xx < 0 || yy < 0 || xx >= Big || yy >= Big) continue;
                        near = Mathf.Max(near, px[yy * Big + xx].a);
                        if (near >= 1f) break;
                    }
                Color c = px[y * Big + x];
                float a = c.a + near * (1f - c.a);
                lined[y * Big + x] = a <= 0f ? new Color(0f, 0f, 0f, 0f) : new Color((c.r * c.a + line.r * near * (1f - c.a)) / a, (c.g * c.a + line.g * near * (1f - c.a)) / a, (c.b * c.a + line.b * near * (1f - c.a)) / a, a);
            }
        Object.DestroyImmediate(big);
        // made small: each icon pixel the mean of its square (colour weighted by how much is there)
        int k = Big / Icon;
        Texture2D icon = new Texture2D(Icon, Icon, TextureFormat.RGBA32, false, false);
        Color[] small = new Color[Icon * Icon];
        for (int y = 0; y < Icon; y++)
            for (int x = 0; x < Icon; x++)
            {
                float r = 0, g = 0, bl = 0, a = 0;
                for (int dy = 0; dy < k; dy++)
                    for (int dx = 0; dx < k; dx++)
                    {
                        Color c = lined[(y * k + dy) * Big + x * k + dx];
                        r += c.r * c.a; g += c.g * c.a; bl += c.b * c.a; a += c.a;
                    }
                small[y * Icon + x] = a <= 0f ? new Color(0f, 0f, 0f, 0f) : new Color(r / a, g / a, bl / a, a / (k * k));
            }
        icon.SetPixels(small);
        icon.Apply();
        return icon;
    }

    // ---- (1) the icons, into Assets/IoV, before the bundle is built (IoVBuild.Build calls it) ----
    public static void Icons(string source)
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { source }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string model = Path.GetFileNameWithoutExtension(path);
            if (model.EndsWith("_iconshape")) continue;
            string looksPath = Path.Combine(source, model + "_looks.txt");
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            // a garment's icon from its worn shape, if it has one (models/_iov.py: export_icon_shape), not its bundle
            GameObject shape = AssetDatabase.LoadAssetAtPath<GameObject>(Path.Combine(source, model + "_iconshape.fbx").Replace('\\', '/'));
            if (shape != null) asset = shape;
            if (asset == null || !File.Exists(looksPath)) { Debug.LogError("IoV icon: " + model + " has no model or no looks"); continue; }
            string looks = File.ReadAllText(looksPath);
            GameObject made = Dressed(asset, looks, AssetDatabase.LoadAssetAtPath<Texture2D>(Path.Combine(source, model + "_tex.png").Replace('\\', '/')),
                AssetDatabase.LoadAssetAtPath<Texture2D>(Path.Combine(source, model + "_glow.png").Replace('\\', '/')));
            Texture2D icon = MakeIcon(made, looks);
            Object.DestroyImmediate(made);
            string iconPath = Path.Combine(source, model + "_icon.png");
            File.WriteAllBytes(iconPath, icon.EncodeToPNG());
            Object.DestroyImmediate(icon);
            AssetDatabase.ImportAsset(iconPath.Replace('\\', '/'), ImportAssetOptions.ForceUpdate);
            Debug.Log("IoV icon: " + model + " drawn");
        }
    }

    // ---- (2) the sheets: from the bundle, as the mod gets it ----
    public static void Render()
    {
        AssetBundle bundle = AssetBundle.LoadFromMemory(File.ReadAllBytes("Bundles/iov_models"));
        if (bundle == null) { Debug.LogError("IoV render: the bundle doesn't open"); return; }
        Directory.CreateDirectory("Renders");
        Color ground = new Color(0.49f, 0.40f, 0.21f); // (the ground they lay on in the game, as measured from the user's picture)
        Vector3 eye = new Vector3(0.55f, 0.80f, -0.75f).normalized; // (a player standing by it, looking down)
        foreach (string asset in bundle.GetAllAssetNames())
        {
            if (!asset.EndsWith(".fbx")) continue;
            string model = Path.GetFileNameWithoutExtension(asset);
            GameObject source = bundle.LoadAsset<GameObject>(model);
            TextAsset looks = bundle.LoadAsset<TextAsset>(model + "_looks");
            Sprite iconSprite = bundle.LoadAsset<Sprite>(model + "_icon");
            Texture2D painted = bundle.LoadAsset<Texture2D>(model + "_tex");
            if (source == null || looks == null) { Debug.LogError("IoV render: " + model + " has no model or no looks"); continue; }
            List<Texture2D> cells = new List<Texture2D>();
            foreach (Vector3 turn in new[] { Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(-90f, 0f, 0f), new Vector3(0f, 180f, 0f) })
            {
                GameObject made = Dressed(source, looks.text, painted, bundle.LoadAsset<Texture2D>(model + "_glow"));
                made.transform.rotation = Quaternion.Euler(turn);
                cells.Add(Shoot(made, eye, 0f, Cell, ground, 0.80f, false));
                Object.DestroyImmediate(made);
            }
            // the icon from the bundle, on the inventory's dark, made big to see
            Texture2D sheet = new Texture2D(Cell * 5, Cell, TextureFormat.RGB24, false, false);
            for (int i = 0; i < cells.Count; i++) sheet.SetPixels(i * Cell, 0, Cell, Cell, cells[i].GetPixels());
            Color slot = new Color(0.16f, 0.14f, 0.12f);
            Texture2D iconTex = iconSprite != null ? iconSprite.texture : null;
            for (int y = 0; y < Cell; y++)
                for (int x = 0; x < Cell; x++)
                {
                    Color c = slot;
                    int ix = (x - Cell / 2 + 160) * Icon / 320, iy = (y - Cell / 2 + 160) * Icon / 320;
                    if (iconTex != null && ix >= 0 && iy >= 0 && ix < Icon && iy < Icon)
                    {
                        Color p = iconTex.GetPixel(ix, iy);
                        c = Color.Lerp(slot, new Color(p.r, p.g, p.b), p.a);
                    }
                    sheet.SetPixel(4 * Cell + x, y, c);
                }
            sheet.Apply();
            File.WriteAllBytes(Path.Combine("Renders", model + "_sheet.png"), sheet.EncodeToPNG());
            Debug.Log("IoV render: " + model + " drawn (" + (iconTex != null ? "with" : "without") + " its icon)");
        }
        bundle.Unload(true);
    }
}
