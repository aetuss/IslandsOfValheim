using System.Collections.Generic;
using UnityEngine;

namespace IslandsOfValheim
{
    // The mod's own models (the user's wish, 2026-12-10: the things we add should look our own, not the game's
    // things coloured anew). Each is made in code in Blender (models/<name>.py), packed by the game's own Unity
    // version into the asset bundle iov_models (models/build-models.ps1), and carried inside the dll.
    // The bundle holds only the meshes and the icons; the materials are made here, on the game's Standard
    // shader, part by part (each part of a model is its own object, named in its script).
    // A thing keeps its prefab, its name and all it does: only its look changes. One already in a player's bag
    // or on the ground looks the new way the next time it loads.
    static class Models
    {
        static AssetBundle bundle;
        static bool tried;

        static AssetBundle Bundle
        {
            get
            {
                if (tried) return bundle;
                tried = true;
                // Read whole into memory and opened from there. (Not Jötunn's LoadAssetBundleFromResources: it opens
                // the bundle on the dll's resource stream and closes the stream, and a compressed bundle is read
                // from its stream later, as each thing is taken out: the game crashed at the first, the user's
                // first try, 2026-12-11.)
                try
                {
                    using (System.IO.Stream stream = typeof(Models).Assembly.GetManifestResourceStream("IoV.Models.iov_models"))
                    {
                        if (stream == null) return null;
                        byte[] data = new byte[stream.Length];
                        int read = 0;
                        while (read < data.Length)
                        {
                            int n = stream.Read(data, read, data.Length - read);
                            if (n <= 0) break;
                            read += n;
                        }
                        if (read != data.Length) { Plugin.Log.LogWarning("The mod's models couldn't be read whole (things keep the game's looks)"); return null; }
                        bundle = AssetBundle.LoadFromMemory(data);
                    }
                }
                catch (System.Exception e) { Plugin.Log.LogWarning("The mod's models couldn't be loaded (things keep the game's looks): " + e.Message); }
                return bundle;
            }
        }

        // How one part of a model looks: its colour and how glossy it is (0 matt, 1 a mirror).
        internal struct Look
        {
            internal Color Colour;
            internal float Gloss;
            internal Color Glow; // (a light of its own, as a glowing thing's: black for none)
            internal Look(float r, float g, float b, float gloss) { Colour = new Color(r, g, b); Gloss = gloss; Glow = Color.black; }
            internal Look(float r, float g, float b, float gloss, Color glow) { Colour = new Color(r, g, b); Gloss = gloss; Glow = glow; }
        }

        // Rán's Blessing: a flask of sea glass in Rán's net, a cork and a small shell on it (models/ransblessing.py).
        internal static readonly Dictionary<string, Look> RansBlessing = new Dictionary<string, Look>
        {
            { "Flask", new Look(0.36f, 0.72f, 0.66f, 0.55f) },
            { "Liquid", new Look(0.06f, 0.30f, 0.38f, 0.4f) },
            { "Cork", new Look(0.48f, 0.34f, 0.20f, 0.05f) },
            { "Shell", new Look(0.88f, 0.82f, 0.70f, 0.2f) },
            { "Net", new Look(0.36f, 0.26f, 0.15f, 0.0f) },
        };

        // The Storm Glass: clear water in a wooden frame with brass bands, frost-like crystals on it (models/stormglass.py).
        internal static readonly Dictionary<string, Look> StormGlass = new Dictionary<string, Look>
        {
            { "Frame", new Look(0.40f, 0.27f, 0.16f, 0.05f) },
            { "Brass", new Look(0.66f, 0.50f, 0.24f, 0.55f) },
            { "Glass", new Look(0.30f, 0.48f, 0.60f, 0.6f, new Color(0.6f, 0.82f, 1f) * 0.30f) }, // (its calm light: the item's glow)
            { "Crystals", new Look(0.93f, 0.96f, 0.98f, 0.3f, new Color(0.6f, 0.82f, 1f) * 0.45f) },
        };

        // The Serpent Charm: a bone disc with a serpent coiled on it and an iron ring (models/serpentcharm.py).
        internal static readonly Dictionary<string, Look> SerpentCharm = new Dictionary<string, Look>
        {
            { "Disc", new Look(0.74f, 0.67f, 0.52f, 0.1f) },
            { "Serpent", new Look(0.20f, 0.42f, 0.36f, 0.35f) },
            { "Ring", new Look(0.32f, 0.30f, 0.28f, 0.5f) },
        };

        // Dress one of the mod's things by its prefab's name; its icon for its status effect too, if it has one.
        internal static void Dress(string prefab, string model, Dictionary<string, Look> looks, StatusEffect effect)
        {
            GameObject thing = Jotunn.Managers.PrefabManager.Instance.GetPrefab(prefab);
            ItemDrop drop = thing != null ? thing.GetComponent<ItemDrop>() : null;
            if (drop != null && Dress(thing, model, looks, drop.m_itemData.m_shared) && effect != null) effect.m_icon = drop.m_itemData.GetIcon();
        }

        // The thing's own look hidden and the model put in its place, as big as the game's was and standing where
        // it stood; its icon too, if the bundle has one. False (the game's look kept) if the model isn't there.
        internal static bool Dress(GameObject thing, string model, Dictionary<string, Look> looks, ItemDrop.ItemData.SharedData shared)
        {
            if (thing == null || Bundle == null) return false;
            GameObject source = Bundle.LoadAsset<GameObject>(model);
            if (source == null) { Plugin.Log.LogWarning("No model " + model + " in the bundle: " + thing.name + " keeps the game's look"); return false; }

            List<Renderer> old = new List<Renderer>();
            foreach (Renderer r in thing.GetComponentsInChildren<Renderer>(true))
                if (r is MeshRenderer || r is SkinnedMeshRenderer) old.Add(r);
            Bounds was;
            if (!LocalBounds(thing.transform, old, out was)) { Plugin.Log.LogWarning(thing.name + ": no mesh of its own to measure; it keeps the game's look"); return false; }
            // The parts' material: the game's own, the one the thing had (its shader lit as the game's things are,
            // wet in the rain), its picture taken off and the part's colour put on. (The user's first try, 2026-12-11:
            // the game has no Standard shader to be found.)
            Material basis = null;
            foreach (Renderer r in old) if (r.sharedMaterial != null) { basis = r.sharedMaterial; break; }
            if (basis == null) { Plugin.Log.LogWarning(thing.name + ": no material of its own to start from; it keeps the game's look"); return false; }

            GameObject made = Object.Instantiate(source, thing.transform, false);
            made.name = "IoV_Model_" + model;
            int layer = old.Count > 0 ? old[0].gameObject.layer : thing.layer;
            foreach (Transform t in made.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
            List<Renderer> mine = new List<Renderer>(made.GetComponentsInChildren<MeshRenderer>(true));
            Bounds now;
            if (!LocalBounds(thing.transform, mine, out now) || now.size.y < 0.0001f) { Object.DestroyImmediate(made); return false; }
            // As tall as the game's was, its foot on the bottom of what the thing rests on (its collider: the user's
            // first look, 2026-12-11, had the flask half in the ground, its foot put at the old picture's foot).
            Bounds rests;
            bool hasCollider = ColliderBounds(thing.transform, out rests);
            Bounds stand = hasCollider ? rests : was;
            float scale = was.size.y / now.size.y;
            made.transform.localScale *= scale;
            Vector3 foot = new Vector3(now.center.x, now.min.y, now.center.z) * scale;
            made.transform.localPosition += new Vector3(stand.center.x, stand.min.y, stand.center.z) - foot;
            Plugin.Debug(thing.name + ": the old look " + was.min.y.ToString("F3") + ".." + was.max.y.ToString("F3") + ", its collider " +
                (hasCollider ? rests.min.y.ToString("F3") + ".." + rests.max.y.ToString("F3") : "none"));

            foreach (Renderer r in mine)
            {
                Look look;
                if (!looks.TryGetValue(r.gameObject.name, out look)) look = new Look(0.6f, 0.6f, 0.6f, 0.2f);
                // A new material on the game's shader, nothing of the old one's in it (2.3.x's first models copied the
                // old material: its other maps, its glow and its colouring came along, and the storm glass and the
                // charm showed blue all over, the user saw)
                Material m = new Material(basis.shader);
                m.name = "IoV_" + model + "_" + r.gameObject.name;
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", Texture2D.whiteTexture);
                if (m.HasProperty("_Color")) m.SetColor("_Color", look.Colour);
                if (look.Glow.maxColorComponent > 0f && m.HasProperty("_EmissionColor"))
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", look.Glow);
                }
                if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", look.Gloss);
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
                Opaque(m); // (the mead's own is see-through: drawn so, the parts sorted by distance anew as you moved, and the net hid behind the glass, the user saw)
                Material[] all = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
                for (int i = 0; i < all.Length; i++) all[i] = m;
                r.sharedMaterials = all;
            }
            // The old look gone for good: its renderers off and their meshes taken away (so nothing can show them
            // again), and the thing's own levels of detail let go (they only ever switched between old looks).
            foreach (Renderer r in old)
            {
                r.enabled = false;
                MeshFilter filter = r.GetComponent<MeshFilter>();
                if (filter != null) filter.sharedMesh = null;
                SkinnedMeshRenderer skinned = r as SkinnedMeshRenderer;
                if (skinned != null) skinned.sharedMesh = null;
            }
            foreach (LODGroup lod in thing.GetComponentsInChildren<LODGroup>(true)) lod.enabled = false;

            Sprite icon = Bundle.LoadAsset<Sprite>(model + "_icon");
            if (icon != null && shared != null) shared.m_icons = new[] { icon };
            Plugin.Log.LogInfo(thing.name + ": its own model " + model + " (" + mine.Count + " parts, " + scale.ToString("F2") + " of the model's size, on the game's " + basis.shader.name + ", its queue " + basis.renderQueue + " made solid), " + (icon != null ? "its own icon" : "the old icon"));
            return true;
        }

        // A Standard-like material (the game's mead is on Autodesk Interactive, see-through) made solid: drawn
        // with the solid things, writing its depth, blending nothing.
        static void Opaque(Material m)
        {
            m.SetOverrideTag("RenderType", "");
            foreach (string keyword in new[] { "_ALPHATEST_ON", "_ALPHABLEND_ON", "_ALPHAPREMULTIPLY_ON" }) m.DisableKeyword(keyword);
            if (m.HasProperty("_Mode")) m.SetFloat("_Mode", 0f);
            if (m.HasProperty("_SrcBlend")) m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            if (m.HasProperty("_DstBlend")) m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
            if (m.HasProperty("_ZWrite")) m.SetInt("_ZWrite", 1);
            if (m.HasProperty("_Color")) { Color c = m.GetColor("_Color"); c.a = 1f; m.SetColor("_Color", c); }
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry;
        }

        // What the thing rests on, in its own space: its solid colliders (box, capsule, sphere, mesh) together.
        static bool ColliderBounds(Transform root, out Bounds bounds)
        {
            bounds = new Bounds();
            bool any = false;
            Matrix4x4 toRoot = root.worldToLocalMatrix;
            foreach (Collider c in root.GetComponentsInChildren<Collider>(true))
            {
                if (c.isTrigger) continue;
                Bounds b;
                BoxCollider box = c as BoxCollider;
                CapsuleCollider capsule = c as CapsuleCollider;
                SphereCollider sphere = c as SphereCollider;
                MeshCollider mesh = c as MeshCollider;
                if (box != null) b = new Bounds(box.center, box.size);
                else if (capsule != null)
                {
                    Vector3 size = Vector3.one * capsule.radius * 2f;
                    size[capsule.direction] = Mathf.Max(capsule.height, capsule.radius * 2f);
                    b = new Bounds(capsule.center, size);
                }
                else if (sphere != null) b = new Bounds(sphere.center, Vector3.one * sphere.radius * 2f);
                else if (mesh != null && mesh.sharedMesh != null) b = mesh.sharedMesh.bounds;
                else continue;
                Matrix4x4 m = toRoot * c.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 p = m.MultiplyPoint3x4(corner);
                    if (!any) { bounds = new Bounds(p, Vector3.zero); any = true; }
                    else bounds.Encapsulate(p);
                }
            }
            return any;
        }

        // The meshes' bounds in the thing's own space (from the meshes themselves: a prefab's renderers have none).
        static bool LocalBounds(Transform root, List<Renderer> renderers, out Bounds bounds)
        {
            bounds = new Bounds();
            bool any = false;
            Matrix4x4 toRoot = root.worldToLocalMatrix;
            foreach (Renderer r in renderers)
            {
                Mesh mesh = null;
                MeshFilter filter = r.GetComponent<MeshFilter>();
                if (filter != null) mesh = filter.sharedMesh;
                SkinnedMeshRenderer skinned = r as SkinnedMeshRenderer;
                if (skinned != null) mesh = skinned.sharedMesh;
                if (mesh == null) continue;
                Matrix4x4 m = toRoot * r.transform.localToWorldMatrix;
                Bounds b = mesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 p = m.MultiplyPoint3x4(corner);
                    if (!any) { bounds = new Bounds(p, Vector3.zero); any = true; }
                    else bounds.Encapsulate(p);
                }
            }
            return any;
        }
    }
}
