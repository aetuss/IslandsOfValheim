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
    static partial class Models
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

        // A sound of ours from the bundle (the land fights' music, FightMusic): null if it isn't there.
        internal static AudioClip Sound(string name)
        {
            AssetBundle b = Bundle;
            return b != null ? b.LoadAsset<AudioClip>(name) : null;
        }

        // How one part of a model looks: its colour (as the game shows it), how glossy (0 matt, 1 a mirror), how
        // metallic, and a light of its own (black for none).
        internal struct Look
        {
            internal Color Colour, Glow;
            internal float Gloss, Metallic;
        }

        // A model's parts' looks, from the bundle (<model>_looks.txt, written by Blender from the model's own
        // materials: one place for a model's colours, so the game can't show other ones than its script says).
        static Dictionary<string, Look> Looks(string model)
        {
            Dictionary<string, Look> looks = new Dictionary<string, Look>();
            TextAsset text = Bundle != null ? Bundle.LoadAsset<TextAsset>(model + "_looks") : null;
            if (text == null) return looks;
            foreach (string line in text.text.Split('\n'))
            {
                string[] f = line.Trim().Split(' ');
                if (f.Length < 9) continue;
                float[] v = new float[8];
                bool ok = true;
                for (int i = 0; i < 8 && ok; i++) ok = float.TryParse(f[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v[i]);
                if (!ok) continue;
                Look look = new Look();
                look.Colour = new Color(v[0], v[1], v[2]);
                look.Gloss = v[3];
                look.Metallic = v[4];
                look.Glow = new Color(v[5], v[6], v[7]);
                looks[f[0]] = look;
            }
            return looks;
        }

        // The game's own Standard shader (Shader.Find doesn't find it in the game: it is in the game's loaded things)
        static Shader standard;
        static Shader StandardShader()
        {
            if (standard != null) return standard;
            foreach (Shader s in Resources.FindObjectsOfTypeAll<Shader>())
                if (s != null && s.name == "Standard") { standard = s; break; }
            return standard;
        }
        // Under armour's "attach_skin": what it shows worn, bent with the body (not a look the model replaces)
        static bool Attached(Transform t, Transform root)
        {
            for (; t != null && t != root; t = t.parent)
                if (t.name == "attach_skin") return true;
            return false;
        }

        // The thing's "attach" or "attach_<joint>" child holding t, if any: a tool's look, held by "attach", or a
        // trinket's, worn by "attach_<joint>" (the game puts a copy of that child on the body: the model has to be
        // in it, or the worn trinket shows nothing, its old meshes taken away; Fable's review, 2026-12-11)
        static Transform HeldBy(Transform t, Transform root)
        {
            for (; t != null && t != root; t = t.parent)
                if (t.parent == root && (t.name == "attach" || (t.name.StartsWith("attach_") && t.name != "attach_skin"))) return t;
            return null;
        }

        // A model's own longest side in the game (its looks' "@length l": for a flat thing, a feather or a horseshoe,
        // whose height is only its thickness), or 0
        static float Length(string model)
        {
            return Number(model, "@length");
        }

        // A model's own height in the game (its looks' "@size h" line), or 0: as tall as the game's thing it dresses.
        static float Size(string model)
        {
            return Number(model, "@size");
        }

        // A hat's seat in its "attach" child's space (its looks' "@seat x y z": metres, y up, +z the face's way)
        static bool Seat(string model, out Vector3 seat)
        {
            seat = Vector3.zero;
            TextAsset text = Bundle != null ? Bundle.LoadAsset<TextAsset>(model + "_looks") : null;
            if (text == null) return false;
            System.Globalization.CultureInfo c = System.Globalization.CultureInfo.InvariantCulture;
            System.Globalization.NumberStyles n = System.Globalization.NumberStyles.Float;
            foreach (string line in text.text.Split('\n'))
            {
                string[] f = line.Trim().Split(' ');
                float x, y, z;
                if (f.Length >= 4 && f[0] == "@seat" && float.TryParse(f[1], n, c, out x) && float.TryParse(f[2], n, c, out y) && float.TryParse(f[3], n, c, out z)) { seat = new Vector3(x, y, z); return true; }
            }
            return false;
        }

        static float Number(string model, string key)
        {
            TextAsset text = Bundle != null ? Bundle.LoadAsset<TextAsset>(model + "_looks") : null;
            if (text == null) return 0f;
            foreach (string line in text.text.Split('\n'))
            {
                string[] f = line.Trim().Split(' ');
                float h;
                if (f.Length >= 2 && f[0] == key && float.TryParse(f[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out h) && h > 0f) return h;
            }
            return 0f;
        }
        // Dress one of the mod's things by its prefab's name; its icon for its status effect too, if it has one.
        internal static void Dress(string prefab, string model, StatusEffect effect)
        {
            GameObject thing = Jotunn.Managers.PrefabManager.Instance.GetPrefab(prefab);
            ItemDrop drop = thing != null ? thing.GetComponent<ItemDrop>() : null;
            if (drop != null && Dress(thing, model, drop.m_itemData.m_shared) && effect != null) effect.m_icon = drop.m_itemData.GetIcon();
        }
        // The thing's own look hidden and the model put in its place, as big as the game's was and standing where
        // it stood; its icon too, if the bundle has one. False (the game's look kept) if the model isn't there.
        internal static bool Dress(GameObject thing, string model, ItemDrop.ItemData.SharedData shared)
        {
            // (whatever goes wrong, the thing keeps the game's look and the items after it are still made)
            try { return DressOrThrow(thing, model, shared); }
            catch (System.Exception e) { Plugin.Log.LogWarning((thing != null ? thing.name : model) + ": its model failed (" + e.Message + "); it keeps the game's look"); return false; }
        }

        static bool DressOrThrow(GameObject thing, string model, ItemDrop.ItemData.SharedData shared)
        {
            if (thing == null || Bundle == null) return false;
            GameObject source = Bundle.LoadAsset<GameObject>(model);
            Dictionary<string, Look> looks = Looks(model);
            if (source == null || looks.Count == 0) { Plugin.Log.LogWarning("No model " + model + " (or no looks for it) in the bundle: " + thing.name + " keeps the game's look"); return false; }

            // (not what armour shows worn, its skinned "attach_skin"; a tool's or a trinket's look on the ground is
            // its "attach" child, the one it is held or worn by, and the model goes in there with it: the 2026-12-11
            // try that left "attach" alone left the caulking kit a hammer and the fish the game's, the user saw)
            // (a tool made as held: its look in its "attach" child wherever that is; the Jotun's axe's is 49 m up the
            // item, never dropped, and the axe kept the game's look, 2026-12-13)
            bool held = Number(model, "@held") > 0f;
            List<Renderer> old = new List<Renderer>();
            foreach (Renderer r in thing.GetComponentsInChildren<Renderer>(true))
                if ((r is MeshRenderer || r is SkinnedMeshRenderer) && !Attached(r.transform, thing.transform) && ((thing.transform.worldToLocalMatrix * r.transform.localToWorldMatrix).MultiplyPoint3x4(Vector3.zero).magnitude < 10f || (held && HeldBy(r.transform, thing.transform) != null))) old.Add(r); // (not a piece kept far under it: the cooked fish's and the bread's, 50 m down, left as they are)
            Bounds was;
            Transform heldBy = null;
            foreach (Renderer r in old) { heldBy = HeldBy(r.transform, thing.transform); if (heldBy != null) break; }
            if (!LocalBounds(thing.transform, old, out was) && !(held && heldBy != null && LocalBounds(heldBy, old, out was))) { Plugin.Log.LogWarning(thing.name + ": no mesh of its own to measure; it keeps the game's look"); return false; }
            // The parts' material: the game's own, the one the thing had (its shader lit as the game's things are,
            // wet in the rain), its picture taken off and the part's colour put on. (The user's first try, 2026-12-11:
            // the game has no Standard shader to be found.)
            Material basis = null;
            foreach (Renderer r in old) if (r.sharedMaterial != null) { basis = r.sharedMaterial; break; }
            if (basis == null) { Plugin.Log.LogWarning(thing.name + ": no material of its own to start from; it keeps the game's look"); return false; }

            // The game's Standard shader, whatever the old thing had (the caulking kit's, the hammer's, is the
            // creatures' shader: its shade fell black on half the bucket, the user saw, 2026-12-11); the models are
            // drawn on Standard before anyone plays them (models/unity/IoVRender.cs). The old one if it can't be found.
            Shader shader = basis.shader.name == "Standard" ? basis.shader : StandardShader();
            if (shader == null) shader = basis.shader;
            GameObject made = Object.Instantiate(source, thing.transform, false);
            Transform holder = null; // (the thing's "attach" child, if its look was there: the model goes there at the end)
            foreach (Renderer r in old) { holder = HeldBy(r.transform, thing.transform); if (holder != null) break; }
            Bounds hat = new Bounds(); // (the old look in its "attach" child, measured before it is taken away: for a hat)
            bool seated = holder != null && Number(model, "@fit") > 0f && LocalBounds(holder, old, out hat);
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
            // Or, for a model of another shape than the game's thing it stands in for (the caulking kit is the game's
            // hammer: a bucket as long as a hammer would be huge), its own height (its looks' "@size"), and a box to
            // rest on of its own shape in place of the old thing's.
            float own = Size(model);
            float longest = Length(model);
            if (longest > 0f) own = longest * now.size.y / Mathf.Max(now.size.x, Mathf.Max(now.size.y, now.size.z));
            float scale = own > 0f ? own / now.size.y : was.size.y / now.size.y;
            made.transform.localScale *= scale;
            Vector3 foot = new Vector3(now.center.x, now.min.y, now.center.z) * scale;
            if (own > 0f)
            {
                made.transform.localPosition -= foot;
                foreach (Collider c in thing.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                BoxCollider box = thing.AddComponent<BoxCollider>();
                box.size = Vector3.Max(now.size * scale, Vector3.one * 0.05f); // (at least 5 cm through: a feather's or a horseshoe's own thinness could slip through a floor)
                box.center = new Vector3(0f, box.size.y / 2f, 0f);
            }
            else made.transform.localPosition += new Vector3(stand.center.x, stand.min.y, stand.center.z) - foot;
            Plugin.Debug(thing.name + ": the old look " + was.min.y.ToString("F3") + ".." + was.max.y.ToString("F3") + ", its collider " +
                (hasCollider ? rests.min.y.ToString("F3") + ".." + rests.max.y.ToString("F3") : "none"));

            // (armour, on the ground and on the head, on the game's armour material as worn armour is: ModelsWorn.cs)
            ItemDrop.ItemData.ItemType kind = shared != null ? shared.m_itemType : ItemDrop.ItemData.ItemType.None;
            bool armour = kind == ItemDrop.ItemData.ItemType.Helmet || kind == ItemDrop.ItemData.ItemType.Chest || kind == ItemDrop.ItemData.ItemType.Legs || kind == ItemDrop.ItemData.ItemType.Shoulder;
            Paint(mine, model, looks, shader, armour);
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
            foreach (LODGroup lod in thing.GetComponentsInChildren<LODGroup>(true))
                if (!Attached(lod.transform, thing.transform) && (thing.transform.worldToLocalMatrix * lod.transform.localToWorldMatrix).MultiplyPoint3x4(Vector3.zero).magnitude < 10f) lod.enabled = false; // (not the far piece's: it culls it as before)
            if (seated)
            {
                // A hat: the game puts its "attach" child on the head (Helmet_attach, as it is, rotation none), so the
                // model is seated in that child where the game's hat was: the bottoms and middles matched, its own
                // size kept (the model is made in metres, as the hat's space is). On the ground it lies as the
                // game's hat lay.
                made.transform.SetParent(holder, false);
                made.transform.localPosition = Vector3.zero;
                made.transform.localRotation = Quaternion.identity;
                made.transform.localScale = Vector3.one;
                // its bottom's middle on the old hat's, or where its looks' "@seat x y z" says (the head measured in
                // the hat's space from the game's skeleton, 2026-12-11: the old hat's bottom is at the nose, its brim
                // hanging; a bicorne's bottom goes at the hairline)
                Bounds sits;
                Vector3 seat;
                if (!Seat(model, out seat)) seat = new Vector3(hat.center.x, hat.min.y, hat.center.z);
                if (LocalBounds(holder, mine, out sits))
                    made.transform.localPosition = seat - new Vector3(sits.center.x, sits.min.y, sits.center.z);
                // and what it rests on, on the ground, moved with it (or it would float above its old place)
                Vector3 moved = seat - new Vector3(hat.center.x, hat.min.y, hat.center.z);
                foreach (Collider c in holder.GetComponentsInChildren<Collider>(true))
                    if (c.transform.parent == holder) c.transform.localPosition += moved;
                // or, one that stands on the ground as worn (its looks' "@stand"): what it rests on a flat box under its
                // bottom instead (the game's copy on the head has its colliders turned off, as the old ones were)
                Bounds standing;
                if (Number(model, "@stand") > 0f && LocalBounds(holder, mine, out standing))
                {
                    foreach (Collider c in holder.GetComponentsInChildren<Collider>(true))
                        if (c.transform.parent == holder || c.transform == holder) c.enabled = false;
                    BoxCollider under = holder.gameObject.AddComponent<BoxCollider>();
                    under.center = new Vector3(standing.center.x, standing.min.y + 0.015f, standing.center.z);
                    under.size = new Vector3(standing.size.x * 0.85f, 0.03f, Mathf.Max(0.05f, standing.size.z * 0.8f));
                }
            }
            else if (holder != null && Number(model, "@held") > 0f)
            {
                // A tool made as it is held (its looks' "@held"): in the game's tool's "attach" child, where the
                // game's own look was, as it was made (a spear's hand at its middle, its head ahead): so it lies on
                // the ground as the game's did and is held where the game's was
                made.transform.SetParent(holder, false);
                made.transform.localPosition = Vector3.zero;
                made.transform.localRotation = Quaternion.identity;
                made.transform.localScale = Vector3.one;
            }
            else if (holder != null) made.transform.SetParent(holder, true);
            made.AddComponent<ModelSeen>().model = model; // (with DebugLog: what the game made of it, once each)
            Sprite icon = Bundle.LoadAsset<Sprite>(model + "_icon");
            if (icon != null && shared != null) shared.m_icons = new[] { icon };
            Plugin.Log.LogInfo(thing.name + ": its own model " + model + " (" + mine.Count + " parts, " + scale.ToString("F2") + " of the model's size, on the game's " + shader.name + ", its queue " + basis.renderQueue + " made solid), " + (icon != null ? "its own icon" : "the old icon"));
            return true;
        }

        // A part's own light: its painted glow map if the model has one (the light is in it, where the runes and
        // cracks are, models/_paint.py), else its look's glow colour over the whole part.
        static void Glow(Material m, Look look, Texture2D glowMap)
        {
            if (!m.HasProperty("_EmissionColor")) return;
            if (glowMap != null && m.HasProperty("_EmissionMap"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetTexture("_EmissionMap", glowMap);
                m.SetColor("_EmissionColor", Color.white);
            }
            else if (look.Glow.maxColorComponent > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", look.Glow);
            }
        }

        // Each part of a model given its material: a new one on the game's shader (nothing of the old one's in it:
        // 2.3.x's first models copied the old material, its other maps, its glow and its colouring came along, and
        // the storm glass and the charm showed blue all over, the user saw), its painted texture (models/_paint.py:
        // its colours are in it), its gloss and metal, and its light.
        static void Paint(List<Renderer> mine, string model, Dictionary<string, Look> looks, Shader shader, bool armour = false)
        {
            Texture2D painted = Bundle.LoadAsset<Texture2D>(model + "_tex");
            Texture2D glowMap = Bundle.LoadAsset<Texture2D>(model + "_glow"); // (where it gives light, if anywhere: its runes, embers, cracks)
            Texture2D metal = armour ? Bundle.LoadAsset<Texture2D>(model + "_metal") : null;
            foreach (Renderer r in mine)
            {
                Look look;
                if (!looks.TryGetValue(r.gameObject.name, out look)) { Plugin.Log.LogWarning(model + ": no look for its part " + r.gameObject.name + "; grey"); look.Colour = new Color(0.6f, 0.6f, 0.6f); look.Gloss = 0.2f; }
                Material worn = armour ? ArmourMaterial(model, r.gameObject.name, look, painted, metal, glowMap) : null;
                if (worn != null)
                {
                    Material[] each = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
                    for (int i = 0; i < each.Length; i++) each[i] = worn;
                    r.sharedMaterials = each;
                    continue;
                }
                Material m = new Material(shader);
                m.name = "IoV_" + model + "_" + r.gameObject.name;
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", painted != null ? painted : Texture2D.whiteTexture);
                if (m.HasProperty("_Color")) m.SetColor("_Color", painted != null ? Color.white : look.Colour);
                Glow(m, look, glowMap);
                if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", look.Gloss);
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", look.Metallic);
                Opaque(m); // (the mead's own is see-through: drawn so, the parts sorted by distance anew as you moved, and the net hid behind the glass, the user saw)
                Material[] all = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
                for (int i = 0; i < all.Length; i++) all[i] = m;
                r.sharedMaterials = all;
            }
        }

        // A thrown tool's flying look (its throw's projectile, a prefab of its own) made ours too, for a tool dressed
        // with "@held": the projectile cloned under name (the game's own is the game's weapon's too), the model put
        // where the game's flying look is, turned as the game turns its held look into its flying one, and the clone
        // made the tool's throw. (The harpoon flew as the game's chitin harpoon, 2026-12-12.)
        internal static void DressThrown(string prefab, string model, string name)
        {
            try
            {
                GameObject thing = Jotunn.Managers.PrefabManager.Instance.GetPrefab(prefab);
                ItemDrop drop = thing != null ? thing.GetComponent<ItemDrop>() : null;
                ItemDrop.ItemData.SharedData shared = drop != null ? drop.m_itemData.m_shared : null;
                GameObject thrown = shared != null && shared.m_attack != null ? shared.m_attack.m_attackProjectile : null;
                GameObject source = Bundle != null ? Bundle.LoadAsset<GameObject>(model) : null;
                Transform held = thing != null ? thing.transform.Find("attach/model") : null; // (the game's held look's place: its mesh taken away by Dress, its place kept)
                if (thrown == null || source == null || held == null) { Plugin.Log.LogWarning(prefab + ": its throw keeps the game's look (no projectile, model or held look found)"); return; }
                MeshRenderer flying = null;
                foreach (MeshRenderer r in thrown.GetComponentsInChildren<MeshRenderer>(true)) { flying = r; break; }
                if (flying == null) { Plugin.Log.LogWarning(prefab + ": its throw has no look of its own to change"); return; }
                GameObject clone = Jotunn.Managers.PrefabManager.Instance.CreateClonedPrefab(name, thrown);
                if (clone == null) return;
                Transform fly = null;
                foreach (MeshRenderer r in clone.GetComponentsInChildren<MeshRenderer>(true)) { fly = r.transform; break; }
                // the game's held mesh in the attach child and the same mesh in the projectile: our model (made in the
                // attach child's space) goes into the projectile as the one turns into the other
                Matrix4x4 toFlying = Matrix4x4.TRS(fly.localPosition, fly.localRotation, fly.localScale) * Matrix4x4.TRS(held.localPosition, held.localRotation, held.localScale).inverse;
                GameObject made = Object.Instantiate(source, fly.parent, false);
                made.name = "IoV_Model_" + model;
                made.transform.localPosition = toFlying.GetColumn(3);
                made.transform.localRotation = toFlying.rotation;
                made.transform.localScale = Vector3.one;
                foreach (Transform t in made.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = fly.gameObject.layer;
                Shader shader = StandardShader();
                if (shader == null) shader = flying.sharedMaterial != null ? flying.sharedMaterial.shader : null;
                Paint(new List<Renderer>(made.GetComponentsInChildren<MeshRenderer>(true)), model, Looks(model), shader);
                fly.GetComponent<MeshRenderer>().enabled = false;
                MeshFilter oldMesh = fly.GetComponent<MeshFilter>();
                if (oldMesh != null) oldMesh.sharedMesh = null;
                // (known to the net scene: a clone alone isn't, and in multiplayer the other peers couldn't make the
                // thrown harpoon, the server destroyed it in flight; Fable's save audit, 2026-12-14)
                Jotunn.Managers.PrefabManager.Instance.AddPrefab(new Jotunn.Entities.CustomPrefab(clone, false));
                shared.m_attack.m_attackProjectile = clone;
                Plugin.Log.LogInfo(prefab + ": its throw flies as its own model " + model);
            }
            catch (System.Exception e) { Plugin.Log.LogWarning(prefab + ": its throw keeps the game's look (" + e.Message + ")"); }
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
                if (m.MultiplyPoint3x4(b.center).magnitude > 10f) continue; // (as for the looks: something 50 m under it)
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
                if (m.MultiplyPoint3x4(b.center).magnitude > 10f) continue; // (the game's cooked fish and bread have a piece 50 m under them: not their look)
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

    // With DebugLog, the first of each model the game shows, as it is then: every part's shader, colour, gloss,
    // metallic, its material still ours or not; and what else on the thing draws. For a model that looks other in
    // the game than in its pictures (the serpent charm showed blue, 2026-12-11).
    class ModelSeen : MonoBehaviour
    {
        public string model;
        static readonly HashSet<string> told = new HashSet<string>();

        void Start()
        {
            if (Plugin.DebugLog == null || !Plugin.DebugLog.Value || model == null || !told.Add(model)) return;
            System.Text.StringBuilder s = new System.Text.StringBuilder("Model " + model + " as the game shows it:");
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            {
                Material m = r.sharedMaterial;
                s.Append("\n  " + r.gameObject.name + ": " + (r.enabled ? "on" : "off") + ", " + (m == null ? "no material" : m.name + " (" + m.shader.name + ")" +
                    (m.HasProperty("_Color") ? " colour " + m.GetColor("_Color") : "") + (m.HasProperty("_Glossiness") ? " gloss " + m.GetFloat("_Glossiness") : "") +
                    (m.HasProperty("_Metallic") ? " metallic " + m.GetFloat("_Metallic") : "") + " keywords [" + string.Join(" ", m.shaderKeywords) + "] queue " + m.renderQueue));
                MaterialPropertyBlock block = new MaterialPropertyBlock();
                r.GetPropertyBlock(block);
                if (!block.isEmpty) s.Append(" (and a property block on it)");
            }
            Transform thing = transform.parent;
            if (thing != null)
                foreach (Renderer r in thing.GetComponentsInChildren<Renderer>(true))
                    if (!r.transform.IsChildOf(transform)) s.Append("\n  the thing's own " + r.GetType().Name + " " + r.gameObject.name + ": " + (r.enabled ? "on" : "off"));
            if (thing != null)
                foreach (Component c in thing.GetComponentsInChildren<Component>(true))
                    if (c != null && !(c is Transform) && !(c is Renderer) && !(c is MeshFilter) && !c.transform.IsChildOf(transform)) s.Append("\n  on the thing: " + c.GetType().Name + " (" + c.gameObject.name + ")");
            Plugin.Log.LogInfo(s.ToString());
        }
    }
}
