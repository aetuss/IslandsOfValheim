using System.Collections.Generic;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;

namespace IslandsOfValheim
{
    // Worn things of our own (the user's wish, 2026-12-11: our armour seen on the player): a skinned mesh made on
    // the player's own bones, from the bundle's <model>_skin (models/_garment.py: each triangle's corners in the
    // body mesh's space, each with its four bones and weights, in the body's bone order). The game wears it as it
    // wears its own armour: it copies the item's "attach_skin" child onto the body and gives every skinned mesh
    // there the body's own bones and root (VisEquipment.AttachArmor), so the mesh carries the body's bind poses.
    // On the item lying on the ground it stays hidden (its "attach_skin" is only for wearing); the worn copy is
    // shown by WornShown below.
    static partial class Models
    {
        const string SkinPrefix = "IoV_skin_";
        static SkinnedMeshRenderer playerBody;

        static SkinnedMeshRenderer PlayerBody()
        {
            if (playerBody != null) return playerBody;
            GameObject player = PrefabManager.Instance.GetPrefab("Player");
            VisEquipment vis = player != null ? player.GetComponent<VisEquipment>() : null;
            if (vis != null) playerBody = Traverse.Create(vis).Field("m_bodyModel").GetValue<SkinnedMeshRenderer>();
            return playerBody;
        }

        // The game's own armour material (its iron chest's, on the game's creature shader: how its armour is lit, wet in
        // the rain, and shining where its metal map says: bare metal at its metal gloss, the rest at its gloss; the
        // 2026-12-14 tour read the game's armour so, the user saw ours dull beside it on the Standard shader)
        static Material armourBasis;
        static bool armourLooked; // (looked for once: not again, nor warned again, for every part of every piece)
        static Material ArmourBasis()
        {
            if (armourBasis != null || armourLooked) return armourBasis;
            armourLooked = true;
            GameObject chest = PrefabManager.Instance.GetPrefab("ArmorIronChest");
            if (chest != null)
                foreach (SkinnedMeshRenderer r in chest.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    if (r.sharedMaterial != null && r.sharedMaterial.HasProperty("_MetallicGlossMap") && r.sharedMaterial.HasProperty("_MetalGloss")) { armourBasis = r.sharedMaterial; break; }
            if (armourBasis == null) Plugin.Log.LogWarning("The game's armour material wasn't found: our armour stays on the Standard shader");
            return armourBasis;
        }

        // A part of our armour on it: our picture, our metal map (none: no bare metal), its gloss; none of the game's
        // maps. Null if the game's material isn't there.
        static Material ArmourMaterial(string model, string part, Look look, Texture2D painted, Texture2D metal, Texture2D glowMap)
        {
            Material basis = ArmourBasis();
            if (basis == null) return null;
            Material m = new Material(basis);
            m.name = "IoV_" + model + "_" + part;
            foreach (string map in m.GetTexturePropertyNames()) { m.SetTexture(map, null); m.SetTextureScale(map, Vector2.one); m.SetTextureOffset(map, Vector2.zero); }
            m.DisableKeyword("_NORMALMAP");
            m.DisableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
            m.SetTexture("_MainTex", painted != null ? painted : Texture2D.whiteTexture);
            if (m.HasProperty("_Color")) m.SetColor("_Color", painted != null ? Color.white : look.Colour);
            // (a metal part's picture lighter: bare metal shows no colour of its own, only what it mirrors, and our steel,
            // painted dark for the Standard shader, was near black beside the game's grey iron, the 2026-12-14 tour)
            if (painted != null && metal != null && look.Metallic > 0f && m.HasProperty("_Color"))
            {
                float k = Mathf.Min(1.3f, 0.80f / Mathf.Max(0.05f, look.Colour.maxColorComponent)); // (1.5 was a mirror in the sun from in front)
                m.SetColor("_Color", new Color(k, k, k, 1f));
            }
            m.EnableKeyword("_METALLICGLOSSMAP");
            m.SetTexture("_MetallicGlossMap", metal != null ? metal : Texture2D.blackTexture);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 1f);
            if (m.HasProperty("_MetalColor")) m.SetColor("_MetalColor", Color.white);
            if (m.HasProperty("_UseGlossmap")) m.SetFloat("_UseGlossmap", 0f);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", look.Gloss);
            // (bare metal about as the game's: its iron 0.73, its flametal 0.65, its padded 0.81; steel 0.65, gold 0.75)
            if (m.HasProperty("_MetalGloss")) m.SetFloat("_MetalGloss", Mathf.Clamp(look.Gloss + 0.35f, 0.60f, 0.75f));
            Glow(m, look, glowMap);
            return m;
        }

        // The item's worn look made ours: the game's skinned meshes under its "attach_skin" taken out, ours put in,
        // and the game's painting of the body for it (its armour material) left off. False: it keeps the game's.
        internal static bool Wear(string prefab, string model)
        {
            try { return WearOrThrow(prefab, model); }
            catch (System.Exception e) { Plugin.Log.LogWarning(prefab + ": its worn model failed (" + e.Message + "); it keeps the game's worn look"); return false; }
        }

        static bool WearOrThrow(string prefab, string model)
        {
            GameObject thing = PrefabManager.Instance.GetPrefab(prefab);
            ItemDrop drop = thing != null ? thing.GetComponent<ItemDrop>() : null;
            TextAsset skin = Bundle != null ? Bundle.LoadAsset<TextAsset>(model + "_skin") : null;
            SkinnedMeshRenderer body = PlayerBody();
            if (drop == null || skin == null || body == null || body.sharedMesh == null)
            {
                Plugin.Log.LogWarning(prefab + ": no worn model " + model + " (or no body to fit it to); it keeps the game's worn look");
                return false;
            }
            List<string> parts;
            Mesh mesh = SkinMesh(skin.text, model, body.sharedMesh.bindposes, out parts);
            if (mesh == null || parts.Count == 0) { Plugin.Log.LogWarning(prefab + ": its worn model " + model + " is empty"); return false; }

            Transform skinRoot = thing.transform.Find("attach_skin");
            if (skinRoot == null)
            {
                skinRoot = new GameObject("attach_skin").transform;
                skinRoot.SetParent(thing.transform, false);
            }
            int layer = thing.layer;
            foreach (SkinnedMeshRenderer old in skinRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                layer = old.gameObject.layer;
                Object.DestroyImmediate(old.gameObject);
            }
            // bones for it on the item itself (the game's own items carry a skeleton under "attach_skin" too; the
            // worn copy is given the body's): the leather chest's, for an item that has none (the leather legs)
            Transform armature = skinRoot.Find("Armature");
            if (armature == null)
            {
                GameObject chest = PrefabManager.Instance.GetPrefab("ArmorLeatherChest");
                Transform source = chest != null ? chest.transform.Find("attach_skin/Armature") : null;
                if (source != null)
                {
                    armature = Object.Instantiate(source.gameObject, skinRoot, false).transform;
                    armature.name = "Armature";
                }
            }

            GameObject worn = new GameObject(SkinPrefix + model);
            worn.layer = layer;
            worn.transform.SetParent(skinRoot, false);
            SkinnedMeshRenderer r = worn.AddComponent<SkinnedMeshRenderer>();
            r.sharedMesh = mesh;
            Dictionary<string, Look> looks = Looks(model);
            Shader shader = StandardShader();
            if (shader == null) shader = body.sharedMaterial != null ? body.sharedMaterial.shader : null;
            Texture2D painted = Bundle.LoadAsset<Texture2D>(model + "_tex");
            Texture2D glowMap = Bundle.LoadAsset<Texture2D>(model + "_glow");
            Texture2D metal = Bundle.LoadAsset<Texture2D>(model + "_metal");
            Material[] materials = new Material[parts.Count];
            for (int i = 0; i < parts.Count; i++)
            {
                Look look;
                if (!looks.TryGetValue(parts[i], out look)) { look.Colour = new Color(0.6f, 0.6f, 0.6f); look.Gloss = 0.2f; }
                Material armour = ArmourMaterial(model, parts[i], look, painted, metal, glowMap);
                if (armour != null) { materials[i] = armour; continue; }
                Material m = new Material(shader);
                m.name = "IoV_" + model + "_" + parts[i];
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", painted != null ? painted : Texture2D.whiteTexture);
                if (m.HasProperty("_Color")) m.SetColor("_Color", painted != null ? Color.white : look.Colour);
                Glow(m, look, glowMap);
                if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", look.Gloss);
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", look.Metallic);
                Opaque(m);
                materials[i] = m;
            }
            r.sharedMaterials = materials;
            Transform[] bodyBones = body.bones;
            Transform[] bones = new Transform[bodyBones.Length];
            for (int i = 0; i < bodyBones.Length; i++) bones[i] = armature != null && bodyBones[i] != null ? Find(armature, bodyBones[i].name) : null;
            r.bones = bones;
            r.rootBone = armature != null ? Find(armature, "Hips") : null;
            Bounds bounds = body.localBounds;
            bounds.Expand(bounds.size * 0.25f); // (a little more than the body: what it wears stands out from it)
            r.localBounds = bounds;
            r.enabled = false;
            // (the game's painting of the body for this armour is kept, in our colours (the item's recolouring): where the
            // skin would show at a joint bent hard, cloth shows; the posed proof found a little at the shoulders)
            Plugin.Log.LogInfo(thing.name + ": its own worn model " + model + " (" + mesh.vertexCount / 3 + " triangles, " + parts.Count + " parts, on the body's " + bodyBones.Length + " bones)");
            return true;
        }

        // A cape of our own, worn as the game wears its capes: on the game's cape cloth (MagicaCloth 2, on the
        // skinned mesh under the item's "attach_skin"). Its mesh becomes ours (on the body's bones and bind poses,
        // as Wear's); the cloth's pre-built data (made from the game's own mesh) is turned off, so the cloth is built
        // from ours as it's put on, and the game's cape's held and moving points (its selection: points in space,
        // matched to the mesh's by nearness) hold ours where they held the game's (models/seafarercape.py hangs it
        // there). False: it keeps the game's worn look.
        internal static bool WearCape(string prefab, string model)
        {
            try { return WearCapeOrThrow(prefab, model); }
            catch (System.Exception e) { Plugin.Log.LogWarning(prefab + ": its worn cape failed (" + e.Message + "); it keeps the game's worn look"); return false; }
        }

        static bool WearCapeOrThrow(string prefab, string model)
        {
            GameObject thing = PrefabManager.Instance.GetPrefab(prefab);
            TextAsset skin = Bundle != null ? Bundle.LoadAsset<TextAsset>(model + "_skin") : null;
            SkinnedMeshRenderer body = PlayerBody();
            if (thing == null || skin == null || body == null || body.sharedMesh == null) { Plugin.Log.LogWarning(prefab + ": no worn cape " + model + "; it keeps the game's"); return false; }
            Transform skinRoot = thing.transform.Find("attach_skin");
            Transform armature = skinRoot != null ? skinRoot.Find("Armature") : null;
            SkinnedMeshRenderer cape = null;
            Component cloth = null;
            if (skinRoot != null)
                foreach (SkinnedMeshRenderer r in skinRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    foreach (Component c in r.GetComponents<Component>())
                        if (c != null && c.GetType().Name == "MagicaCloth") { cape = r; cloth = c; }
            if (cape == null || armature == null) { Plugin.Log.LogWarning(prefab + ": no cape cloth to put " + model + " on; it keeps the game's"); return false; }
            // the cloth built from our mesh, not from its pre-built data (the game's mesh's)
            const System.Reflection.BindingFlags all = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            System.Reflection.MethodInfo second = cloth.GetType().GetMethod("GetSerializeData2", all);
            object data2 = second != null ? second.Invoke(cloth, null) : null;
            object pre = data2 != null ? data2.GetType().GetField("preBuildData", all).GetValue(data2) : null;
            System.Reflection.FieldInfo enabled = pre != null ? pre.GetType().GetField("enabled", all) : null;
            if (enabled == null) { Plugin.Log.LogWarning(prefab + ": its cape cloth isn't the one the mod knows; it keeps the game's"); return false; }
            List<string> parts;
            Mesh mesh = SkinMesh(skin.text, model, body.sharedMesh.bindposes, out parts);
            if (mesh == null || parts.Count == 0) { Plugin.Log.LogWarning(prefab + ": its worn cape " + model + " is empty"); return false; }
            mesh = Joined(mesh); // (one cloth: unjoined, each triangle flew on its own, in strips)
            // and its kept setup cleared: it holds the game's own mesh (its originalMesh) and builds from that if it
            // has it: the cloth was the game's deer hide cape in our texture, the user's pictures, 2026-12-12
            object init = data2.GetType().GetField("initData", all).GetValue(data2);
            System.Reflection.MethodInfo clear = init != null ? init.GetType().GetMethod("Clear", all) : null;
            if (clear == null) { Plugin.Log.LogWarning(prefab + ": its cape cloth's kept setup can't be cleared; it keeps the game's"); return false; }
            clear.Invoke(init, null);
            enabled.SetValue(pre, false);
            // (a game update changing the cloth's selection costs only this, not our cape: Fable's review)
            try { Surrounded(data2, all, prefab); }
            catch (System.Exception e) { Plugin.Log.LogWarning(prefab + ": its cape cloth's selection couldn't be widened: " + (e.InnerException ?? e).Message); }
            cape.sharedMesh = mesh;
            Transform[] bodyBones = body.bones;
            Transform[] bones = new Transform[bodyBones.Length];
            for (int i = 0; i < bodyBones.Length; i++) bones[i] = bodyBones[i] != null ? Find(armature, bodyBones[i].name) : null;
            cape.bones = bones;
            cape.rootBone = Find(armature, "Hips");
            Bounds bounds = body.localBounds;
            bounds.Expand(bounds.size * 0.5f); // (a cape swings well out from the body)
            cape.localBounds = bounds;
            // its material: the game's cape's own (it draws both sides of the cloth: one layer of it, seen from in
            // front through the arms or swung up, shows its inside), with our painted texture in place of its own and
            // none of its other maps; the Standard shader if it has none
            Dictionary<string, Look> looks = Looks(model);
            Material capeMaterial = cape.sharedMaterial;
            Shader shader = StandardShader();
            Texture2D painted = Bundle.LoadAsset<Texture2D>(model + "_tex");
            Material[] materials = new Material[parts.Count];
            for (int i = 0; i < parts.Count; i++)
            {
                Look look;
                if (!looks.TryGetValue(parts[i], out look)) { look.Colour = new Color(0.6f, 0.6f, 0.6f); look.Gloss = 0.2f; }
                Material m = capeMaterial != null ? new Material(capeMaterial) : new Material(shader);
                m.name = "IoV_" + model + "_" + parts[i];
                foreach (string map in m.GetTexturePropertyNames()) if (map != "_MainTex") m.SetTexture(map, null);
                if (m.HasProperty("_MainTex"))
                {
                    m.SetTexture("_MainTex", painted != null ? painted : Texture2D.whiteTexture);
                    // (its picture's scale and offset the plain ones: the game's cape draws its own picture scaled, and
                    // ours came out stretched over the cape with the bundle's colours on it, the 2026-12-12 tour)
                    m.SetTextureScale("_MainTex", Vector2.one);
                    m.SetTextureOffset("_MainTex", Vector2.zero);
                }
                if (m.HasProperty("_Color")) m.SetColor("_Color", painted != null ? Color.white : look.Colour);
                if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", look.Gloss);
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", look.Metallic);
                m.DisableKeyword("_EMISSION");
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
                materials[i] = m;
            }
            cape.sharedMaterials = materials;
            Plugin.Log.LogInfo(thing.name + ": its own worn cape " + model + " (" + mesh.vertexCount / 3 + " triangles, " + parts.Count + " parts) on the game's cape cloth, built from it; its material on " + (capeMaterial != null ? capeMaterial.shader.name : "Standard"));
            return true;
        }

        // The cloth's selection (the game's cape's held and moving points) with moving points all round it, 10 cm
        // apart, away from the held ones. The cloth, built as the cape is put on, keeps only the triangles of the mesh
        // with a selection point near (within 1.5 times 0.077 of the cape's height: MagicaCloth's SelectionMesh), and
        // it takes the mesh as the body stands then: a cape weighted to the back swings off the game's few points as
        // the back bends, and the cloth dropped what swung off, a third of the cape some times, other parts other
        // times. The rest of the mesh hung on what was kept, and moved as a second piece, and a point left on one edge
        // hung to the ground, the user saw in the 2.4.1 build, 2026-12-17. (The game's own capes are built ahead,
        // from their own meshes, and never meet it.)
        static readonly List<object> surrounded = new List<object>();
        static void Surrounded(object data2, System.Reflection.BindingFlags all, string prefab)
        {
            System.Reflection.FieldInfo field = data2.GetType().GetField("selectionData", all);
            object old = field != null ? field.GetValue(data2) : null;
            if (old == null) { Plugin.Log.LogWarning(prefab + ": its cape cloth has no selection; left as it is"); return; }
            foreach (object done in surrounded) if (ReferenceEquals(done, old)) return; // (one cloth, more than one cape on it)
            System.Type type = old.GetType();
            System.Array positions = type.GetField("positions", all).GetValue(old) as System.Array;
            System.Array attributes = type.GetField("attributes", all).GetValue(old) as System.Array;
            if (positions == null || attributes == null || positions.Length != attributes.Length || positions.Length == 0) { Plugin.Log.LogWarning(prefab + ": its cape cloth's selection is empty; left as it is"); return; }
            System.Type float3 = positions.GetType().GetElementType(), attribute = attributes.GetType().GetElementType();
            System.Reflection.ConstructorInfo make = float3.GetConstructor(new[] { typeof(float), typeof(float), typeof(float) });
            System.Reflection.FieldInfo fx = float3.GetField("x"), fy = float3.GetField("y"), fz = float3.GetField("z"), value = attribute.GetField("Value", all);
            if (make == null || fx == null || value == null) { Plugin.Log.LogWarning(prefab + ": its cape cloth's selection isn't the one the mod knows; left as it is"); return; }
            // (the game's selection is in its cape's own space: the body's, a hundredth of a metre to the unit)
            const float unit = 0.01f;
            List<Vector3> at = new List<Vector3>();
            List<byte> kinds = new List<byte>();
            List<Vector3> held = new List<Vector3>();
            byte moving = 0, holding = 0;
            for (int i = 0; i < positions.Length; i++)
            {
                object p = positions.GetValue(i);
                Vector3 v = new Vector3((float)fx.GetValue(p), (float)fy.GetValue(p), (float)fz.GetValue(p)) / unit;
                byte kind = (byte)value.GetValue(attributes.GetValue(i));
                // (its points left out of the cloth, the deer hide's collar before the neck: ours has nothing there,
                // and the top of ours, put on as the body turned, came nearest them and was left out, held by nothing)
                if ((kind & 3) == 0) continue;
                at.Add(v);
                kinds.Add(kind);
                if ((kind & 1) != 0) { held.Add(v); holding = kind; } // (Flag_Fixed)
                else if (kind == 2) moving = kind; // (Flag_Move alone)
            }
            if (at.Count == 0) { Plugin.Log.LogWarning(prefab + ": its cape cloth's selection has no points to keep; left as it is"); return; }
            if (moving == 0) moving = 2;
            if (holding == 0) holding = 1;
            // (round all of the game's points, 35 cm beyond them every way: its capes' spaces differ, the linen's
            // upright on y, the deer hide's, that ours are on, on z)
            Bounds round = new Bounds(at[0], Vector3.zero);
            foreach (Vector3 v in at) round.Encapsulate(v);
            round.Expand(0.7f);
            int added = 0;
            for (float x = round.min.x; x <= round.max.x + 0.001f; x += 0.1f)
                for (float y = round.min.y; y <= round.max.y + 0.001f; y += 0.1f)
                    for (float z = round.min.z; z <= round.max.z + 0.001f; z += 0.1f)
                    {
                        // (held themselves near the game's held points, 18 cm round them: put on as the body stands
                        // turned, the top of ours meets them a little aside, and only one shoulder of it was held)
                        Vector3 v = new Vector3(x, y, z);
                        bool near = false;
                        foreach (Vector3 h in held) if ((h - v).sqrMagnitude < 0.18f * 0.18f) { near = true; break; }
                        at.Add(v);
                        kinds.Add(near ? holding : moving);
                        added++;
                    }
            object made = System.Activator.CreateInstance(type);
            System.Array newPositions = System.Array.CreateInstance(float3, at.Count), newAttributes = System.Array.CreateInstance(attribute, at.Count);
            for (int i = 0; i < at.Count; i++)
            {
                newPositions.SetValue(make.Invoke(new object[] { at[i].x * unit, at[i].y * unit, at[i].z * unit }), i);
                object a = System.Activator.CreateInstance(attribute);
                value.SetValue(a, kinds[i]);
                newAttributes.SetValue(a, i);
            }
            type.GetField("positions", all).SetValue(made, newPositions);
            type.GetField("attributes", all).SetValue(made, newAttributes);
            foreach (string copied in new[] { "maxConnectionDistance", "userEdit" })
            {
                System.Reflection.FieldInfo f = type.GetField(copied, all);
                if (f != null) f.SetValue(made, f.GetValue(old));
            }
            field.SetValue(data2, made);
            surrounded.Add(made);
            Plugin.Log.LogInfo(prefab + ": its cape cloth's selection, " + positions.Length + " points (" + held.Count + " held), with " + added + " moving ones round it, " + round.min.ToString("F2") + ".." + round.max.ToString("F2"));
        }

        // The mesh with its triangles' corners joined where they are one point (the same place and the same place on
        // the picture): the skin file gives each triangle its own three, which a cloth takes for triangles apart.
        static Mesh Joined(Mesh mesh)
        {
            Vector3[] v = mesh.vertices;
            Vector2[] uv = mesh.uv;
            Vector3[] n = mesh.normals;
            BoneWeight[] w = mesh.boneWeights;
            Dictionary<string, int> seen = new Dictionary<string, int>();
            List<Vector3> points = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<Vector3> normals = new List<Vector3>();
            List<BoneWeight> weights = new List<BoneWeight>();
            int[] map = new int[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                Vector2 t = i < uv.Length ? uv[i] : Vector2.zero;
                string key = Mathf.RoundToInt(v[i].x * 1e6f) + " " + Mathf.RoundToInt(v[i].y * 1e6f) + " " + Mathf.RoundToInt(v[i].z * 1e6f) + " " + Mathf.RoundToInt(t.x * 1e4f) + " " + Mathf.RoundToInt(t.y * 1e4f);
                int at;
                if (!seen.TryGetValue(key, out at))
                {
                    at = points.Count;
                    seen[key] = at;
                    points.Add(v[i]);
                    uvs.Add(t);
                    normals.Add(Vector3.zero);
                    weights.Add(i < w.Length ? w[i] : new BoneWeight());
                }
                if (i < n.Length) normals[at] += n[i];
                map[i] = at;
            }
            for (int i = 0; i < normals.Count; i++) normals[i] = normals[i].sqrMagnitude > 1e-12f ? normals[i].normalized : Vector3.up;
            Mesh joined = new Mesh();
            joined.name = mesh.name;
            joined.SetVertices(points);
            joined.SetUVs(0, uvs);
            joined.SetNormals(normals);
            joined.boneWeights = weights.ToArray();
            joined.bindposes = mesh.bindposes;
            joined.subMeshCount = mesh.subMeshCount;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                int[] tris = mesh.GetTriangles(s);
                for (int i = 0; i < tris.Length; i++) tris[i] = map[tris[i]];
                joined.SetTriangles(tris, s);
            }
            joined.RecalculateBounds();
            Plugin.Debug(mesh.name + ": " + v.Length + " corners joined into " + points.Count + " points");
            return joined;
        }

        static Transform Find(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform child in root)
            {
                Transform found = Find(child, name);
                if (found != null) return found;
            }
            return null;
        }

        // The skin text into a mesh: "p Part" starts a part (a submesh); each "v x y z b0 w0 b1 w1 b2 w2 b3 w3" is a
        // corner, three a triangle.
        static Mesh SkinMesh(string text, string model, Matrix4x4[] bindposes, out List<string> parts)
        {
            SkinText skin = SkinText.Read(text);
            parts = skin.Parts;
            int count = skin.Corners;
            if (count == 0) return null;
            Vector3[] points = new Vector3[count];
            Vector3[] normals = new Vector3[count];
            Vector2[] uvs = new Vector2[count];
            BoneWeight[] weights = new BoneWeight[count];
            bool shaded = true; // (its own normals written for every corner)
            int top = bindposes.Length - 1;
            for (int i = 0; i < count; i++)
            {
                float[] f = skin.Numbers;
                int r = i * SkinText.Most;
                points[i] = new Vector3(f[r], f[r + 1], f[r + 2]);
                BoneWeight w = new BoneWeight();
                w.boneIndex0 = (int)f[r + 3]; w.weight0 = f[r + 4];
                w.boneIndex1 = (int)f[r + 5]; w.weight1 = f[r + 6];
                w.boneIndex2 = (int)f[r + 7]; w.weight2 = f[r + 8];
                w.boneIndex3 = (int)f[r + 9]; w.weight3 = f[r + 10];
                top = Mathf.Max(top, Mathf.Max(Mathf.Max(w.boneIndex0, w.boneIndex1), Mathf.Max(w.boneIndex2, w.boneIndex3)));
                weights[i] = w;
                if (skin.Given[i] >= 13) uvs[i] = new Vector2(f[r + 11], f[r + 12]);
                if (skin.Given[i] >= 16) normals[i] = new Vector3(f[r + 13], f[r + 14], f[r + 15]);
                if (normals[i].sqrMagnitude <= 0.5f) shaded = false;
            }
            // (a pose for every bone its corners name, before they name them: Kólga's maiden has joints past the game's own,
            // and Unity wrote an error for them, 2.4.3; OnBones gives the true ones)
            if (top >= bindposes.Length)
            {
                int had = bindposes.Length;
                System.Array.Resize(ref bindposes, top + 1);
                for (int i = had; i <= top; i++) bindposes[i] = Matrix4x4.identity;
            }
            Mesh mesh = new Mesh();
            mesh.name = SkinPrefix + model;
            if (count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = points;
            mesh.bindposes = bindposes;
            mesh.boneWeights = weights;
            mesh.uv = uvs;
            mesh.subMeshCount = parts.Count;
            for (int i = 0; i < parts.Count; i++)
            {
                int from = skin.Starts[i], to = i + 1 < parts.Count ? skin.Starts[i + 1] : count;
                int[] triangles = new int[to - from];
                for (int k = 0; k < triangles.Length; k++) triangles[k] = from + k;
                mesh.SetTriangles(triangles, i);
            }
            // its own normals (smooth, hard at creases, as every model now); none written: flat, each triangle its own
            if (shaded) mesh.normals = normals;
            else mesh.RecalculateNormals();
            mesh.RecalculateTangents(); // (the game's armour shader lights by them: without, a shade can fall black)
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    // The worn copy of one of our worn models shown (the item's own stays hidden on the ground).
    [HarmonyPatch(typeof(VisEquipment), "AttachArmor")]
    static class WornShown
    {
        static void Postfix(List<GameObject> __result)
        {
            if (__result == null) return;
            foreach (GameObject go in __result)
            {
                if (go == null) continue;
                foreach (SkinnedMeshRenderer r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    if (r.name.StartsWith("IoV_skin_")) r.enabled = true;
            }
        }
    }
}
