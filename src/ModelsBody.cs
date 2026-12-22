using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace IslandsOfValheim
{
    // A boss's body of our own (the user's choice, 2026-12-12, "path 2": no one should know the game's creature in
    // it): our own mesh, made on the game's creature's skeleton (models/_creature.py: each triangle's corners in its
    // body mesh's space, with four bones and weights by the bones' names), put in place of the creature's skinned
    // body. The creature keeps its skeleton, so its own animations and its fight still work. Its ragdoll (another
    // prefab, the game's creature as it falls) is given the same mesh when it falls.
    static partial class Models
    {
        // the game's body mesh's name -> ours, for the ragdolls (the bosses' prefab names that fall with it)
        static readonly Dictionary<string, Mesh> bodies = new Dictionary<string, Mesh>();
        static readonly Dictionary<string, Material[]> bodyMaterials = new Dictionary<string, Material[]>();
        static readonly Dictionary<string, string[]> bodyBones = new Dictionary<string, string[]>();
        static readonly Dictionary<string, string> bodyOf = new Dictionary<string, string>(); // creature prefab -> model
        static readonly Dictionary<string, string> bodyName = new Dictionary<string, string>(); // model -> the game's body renderer's name

        // the creature's other skinned looks off (the Jotun's armour, clothes, hair, beard and horns: ours is all of him)
        static void HideOthers(GameObject go, SkinnedMeshRenderer body)
        {
            foreach (SkinnedMeshRenderer r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (r != body) { r.enabled = false; r.sharedMesh = null; }
            // (the game's cloth was sewn to its own meshes: on ours it could only fail, with an error each time one came)
            foreach (Cloth c in go.GetComponentsInChildren<Cloth>(true)) Object.DestroyImmediate(c);
        }

        // the items whose names begin so taken out of every list a creature draws from (the Jotun's random hair, beard
        // and horns are items it wears: hidden at first, they came back once it was armed, the 2026-12-13 tour saw)
        internal static void DropItems(Humanoid body, string prefix)
        {
            if (body == null) return;
            body.m_defaultItems = Without(body.m_defaultItems, prefix);
            body.m_randomWeapon = Without(body.m_randomWeapon, prefix);
            body.m_randomArmor = Without(body.m_randomArmor, prefix);
            body.m_randomShield = Without(body.m_randomShield, prefix);
            if (body.m_randomSets != null)
                foreach (Humanoid.ItemSet set in body.m_randomSets)
                    if (set != null) set.m_items = Without(set.m_items, prefix);
        }

        static GameObject[] Without(GameObject[] list, string prefix)
        {
            if (list == null) return null;
            List<GameObject> kept = new List<GameObject>();
            foreach (GameObject g in list) if (g == null || !g.name.StartsWith(prefix)) kept.Add(g);
            return kept.ToArray();
        }

        // A creature's weapon made its own: the game's item cloned under a name of its own (every other creature carries
        // the game's), dressed in our model, and given it in the game's item's place in every list it draws from.
        internal static GameObject OwnWeapon(Humanoid body, string vanilla, string clone, string model)
        {
            if (body == null) return null;
            GameObject item = Jotunn.Managers.PrefabManager.Instance.GetPrefab(clone);
            if (item == null)
            {
                if (Jotunn.Managers.PrefabManager.Instance.GetPrefab(vanilla) == null) return null;
                Jotunn.Entities.CustomItem made = new Jotunn.Entities.CustomItem(clone, vanilla);
                if (made.ItemDrop == null) return null;
                if (!Dress(made.ItemPrefab, model, made.ItemDrop.m_itemData.m_shared)) return null; // (no model: the game's weapon stays)
                Jotunn.Managers.ItemManager.Instance.AddItem(made);
                item = made.ItemPrefab;
            }
            foreach (GameObject[] list in new[] { body.m_defaultItems, body.m_randomWeapon, body.m_randomArmor, body.m_randomShield })
                if (list != null)
                    for (int i = 0; i < list.Length; i++)
                        if (list[i] != null && list[i].name == vanilla) list[i] = item;
            if (body.m_randomSets != null)
                foreach (Humanoid.ItemSet set in body.m_randomSets)
                    if (set != null && set.m_items != null)
                        for (int i = 0; i < set.m_items.Length; i++)
                            if (set.m_items[i] != null && set.m_items[i].name == vanilla) set.m_items[i] = item;
            return item;
        }

        internal static bool CreatureBody(GameObject creature, string model)
        {
            try { return CreatureBodyOrThrow(creature, model); }
            catch (System.Exception e) { Plugin.Log.LogWarning(creature.name + ": its own body failed (" + e.Message + "); it keeps the game's"); return false; }
        }

        static bool CreatureBodyOrThrow(GameObject creature, string model)
        {
            TextAsset skin = Bundle != null ? Bundle.LoadAsset<TextAsset>(model + "_skin") : null;
            SkinnedMeshRenderer body = BodyOf(creature);
            if (skin == null || body == null || body.sharedMesh == null) { Plugin.Log.LogWarning(creature.name + ": no body " + model + " (or nothing to put it on); it keeps the game's"); return false; }
            string text = skin.text; // (once: the bundle makes the whole string anew each time it's asked)
            string[] names = SkinBones(text);
            List<string> parts;
            Mesh mesh = SkinMesh(text, model, body.sharedMesh.bindposes, out parts);
            if (mesh == null || parts.Count == 0) { Plugin.Log.LogWarning(creature.name + ": its body " + model + " is empty"); return false; }
            Mesh source = Object.Instantiate(mesh); // (kept in the skin's bone order, for its ragdoll's bones)
            source.name = mesh.name;
            List<Joint> own = OwnJoints(text);
            bodyJoints[model] = own;
            Matrix4x4[] binds = AddJoints(body, own);
            if (!OnBones(mesh, names, body, binds)) return false;
            Material[] materials = BodyMaterials(model, parts, body);
            bodies[model] = source;
            bodyMaterials[model] = materials;
            bodyBones[model] = names;
            bodyOf[creature.name] = model;
            bodyName[model] = body.name;
            Put(body, mesh, materials);
            HideOthers(creature, body);
            Plugin.Log.LogInfo(creature.name + ": its own body " + model + " (" + mesh.vertexCount / 3 + " triangles, " + parts.Count + " parts) on the game's " + body.bones.Length + " bones");
            return true;
        }

        // A point a creature's body model names in its looks ("@<key> x y z", in its body mesh's space), where it is on
        // the creature as it stands: through the bone given, as the body is drawn (its bind pose). False if none.
        internal static bool BodyPoint(GameObject creature, string model, string key, string bone, out Transform on, out Vector3 world)
        {
            on = null;
            world = Vector3.zero;
            TextAsset text = Bundle != null ? Bundle.LoadAsset<TextAsset>(model + "_looks") : null;
            SkinnedMeshRenderer body = BodyOf(creature);
            if (text == null || body == null || body.sharedMesh == null) return false;
            System.Globalization.CultureInfo c = System.Globalization.CultureInfo.InvariantCulture;
            System.Globalization.NumberStyles n = System.Globalization.NumberStyles.Float;
            foreach (string line in text.text.Split('\n'))
            {
                string[] f = line.Trim().Split(' ');
                float x, y, z;
                if (f.Length < 4 || f[0] != key || !float.TryParse(f[1], n, c, out x) || !float.TryParse(f[2], n, c, out y) || !float.TryParse(f[3], n, c, out z)) continue;
                Transform[] bones = body.bones;
                Matrix4x4[] binds = body.sharedMesh.bindposes;
                for (int i = 0; i < bones.Length && i < binds.Length; i++)
                    if (bones[i] != null && bones[i].name == bone)
                    {
                        on = bones[i];
                        world = (bones[i].localToWorldMatrix * binds[i]).MultiplyPoint3x4(new Vector3(x, y, z));
                        return true;
                    }
            }
            return false;
        }

        // the creature's skinned body: the one VisEquipment wears things on, else its biggest skinned mesh
        static SkinnedMeshRenderer BodyOf(GameObject go)
        {
            VisEquipment vis = go.GetComponent<VisEquipment>();
            if (vis != null && vis.m_bodyModel != null) return vis.m_bodyModel;
            SkinnedMeshRenderer best = null;
            foreach (SkinnedMeshRenderer r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (r.sharedMesh != null && (best == null || r.sharedMesh.vertexCount > best.sharedMesh.vertexCount)) best = r;
            return best;
        }

        // the bones the skin was made on, by name ("# skin of x: the body's bones a b c ...")
        static string[] SkinBones(string text)
        {
            int at = text.IndexOf("bones ", System.StringComparison.Ordinal);
            int end = text.IndexOf('\n');
            if (at < 0 || end < at) return new string[0];
            return text.Substring(at + 6, end - at - 6).Trim().Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
        }

        // the mesh's bone indices turned from the skin's order to this renderer's (the same names), its bind poses
        // the renderer's own; false if a bone it needs isn't there
        static bool OnBones(Mesh mesh, string[] names, SkinnedMeshRenderer r, Matrix4x4[] binds)
        {
            Transform[] bones = r.bones;
            int[] map = new int[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                map[i] = -1;
                for (int k = 0; k < bones.Length; k++) if (bones[k] != null && bones[k].name == names[i]) { map[i] = k; break; }
            }
            BoneWeight[] w = mesh.boneWeights;
            for (int i = 0; i < w.Length; i++)
            {
                BoneWeight b = w[i];
                int i0 = Remap(b.boneIndex0, b.weight0, map), i1 = Remap(b.boneIndex1, b.weight1, map), i2 = Remap(b.boneIndex2, b.weight2, map), i3 = Remap(b.boneIndex3, b.weight3, map);
                if (i0 < 0 || i1 < 0 || i2 < 0 || i3 < 0)
                {
                    Plugin.Log.LogWarning(r.name + ": a bone of our body isn't on it; it keeps the game's");
                    return false;
                }
                b.boneIndex0 = i0; b.boneIndex1 = i1; b.boneIndex2 = i2; b.boneIndex3 = i3;
                w[i] = b;
            }
            mesh.bindposes = binds; // (before the weights: they may name joints of ours, past the game's own)
            mesh.boneWeights = w;
            return true;
        }

        // A body's joints of its own, which the game's skeleton hasn't (Kólga's maiden, KolgaMaiden): "b Name Parent x y z"
        // in its skin, its place in the body mesh's space. Each hung on its bone, where the bind pose has it, turned as
        // the mesh is; so at rest it draws its points just as its parent would.
        struct Joint { internal string Name, Parent; internal Vector3 At; }
        static readonly Dictionary<string, List<Joint>> bodyJoints = new Dictionary<string, List<Joint>>();

        static List<Joint> OwnJoints(string text)
        {
            List<Joint> list = new List<Joint>();
            System.Globalization.CultureInfo c = System.Globalization.CultureInfo.InvariantCulture;
            for (int start = 0, end; start < text.Length; start = end + 1)
            {
                end = text.IndexOf('\n', start);
                if (end < 0) end = text.Length;
                string line = text.Substring(start, end - start);
                if (line.StartsWith("p ")) break; // (they stand before the first part)
                if (!line.StartsWith("b ")) continue;
                string[] f = line.Trim().Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (f.Length < 6) continue;
                Joint j = new Joint();
                j.Name = f[1];
                j.Parent = f[2];
                j.At = new Vector3(float.Parse(f[3], c), float.Parse(f[4], c), float.Parse(f[5], c));
                list.Add(j);
            }
            return list;
        }

        // the joints made under the renderer's bones (once) and added to them; the bind poses with theirs
        static Matrix4x4[] AddJoints(SkinnedMeshRenderer r, List<Joint> own)
        {
            Matrix4x4[] theirs = r.sharedMesh.bindposes;
            if (own == null || own.Count == 0) return theirs;
            List<Transform> bones = new List<Transform>(r.bones);
            List<Matrix4x4> binds = new List<Matrix4x4>(theirs);
            foreach (Joint j in own)
            {
                int up = bones.FindIndex(b => b != null && b.name == j.Parent);
                if (up < 0 || up >= binds.Count) throw new System.Exception("no bone " + j.Parent + " for " + j.Name);
                Transform made = new GameObject(j.Name).transform;
                made.gameObject.layer = bones[up].gameObject.layer;
                made.SetParent(bones[up], false);
                Matrix4x4 local = binds[up] * Matrix4x4.Translate(j.At);
                made.localPosition = local.GetColumn(3);
                made.localRotation = local.rotation;
                made.localScale = local.lossyScale;
                bones.Add(made);
                binds.Add(Matrix4x4.Translate(-j.At));
            }
            r.bones = bones.ToArray();
            return binds.ToArray();
        }

        // (-1: a bone it leans on that the renderer hasn't)
        static int Remap(int index, float weight, int[] map)
        {
            if (weight <= 0f) return 0;
            if (index < 0 || index >= map.Length) return -1;
            return map[index];
        }

        static Material[] BodyMaterials(string model, List<string> parts, SkinnedMeshRenderer body)
        {
            Dictionary<string, Look> looks = Looks(model);
            // On the creature's own material (its shader lit as the game's creatures are: on the Standard shader his face
            // and mantle went sea-blue in every shade beside the warm draugr, the 2026-12-12 tour), its pictures taken off
            // and ours put on; the Standard shader if it has none.
            Material basis = body.sharedMaterial;
            Shader shader = StandardShader();
            if (shader == null && basis != null) shader = basis.shader;
            Texture2D painted = Bundle.LoadAsset<Texture2D>(model + "_tex");
            Texture2D glowMap = Bundle.LoadAsset<Texture2D>(model + "_glow");
            Material[] materials = new Material[parts.Count];
            for (int i = 0; i < parts.Count; i++)
            {
                Look look;
                if (!looks.TryGetValue(parts[i], out look)) { look.Colour = new Color(0.6f, 0.6f, 0.6f); look.Gloss = 0.2f; }
                Material m = basis != null ? new Material(basis) : new Material(shader);
                if (basis != null)
                {
                    foreach (string map in m.GetTexturePropertyNames()) m.SetTexture(map, null);
                    foreach (string map in m.GetTexturePropertyNames()) { m.SetTextureScale(map, Vector2.one); m.SetTextureOffset(map, Vector2.zero); }
                    m.DisableKeyword("_NORMALMAP");
                    m.DisableKeyword("_METALLICGLOSSMAP");
                    m.DisableKeyword("_EMISSION");
                    if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
                    // (its gloss from our numbers, not from the gloss map we took off: the Bonemaw's reads one, and with none
                    // Kólga was full gloss and metal, the sky's blue in a mirror whatever her paint, 2026-12-13)
                    if (m.HasProperty("_UseGlossmap")) m.SetFloat("_UseGlossmap", 0f);
                }
                m.name = "IoV_" + model + "_" + parts[i];
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", painted != null ? painted : Texture2D.whiteTexture);
                if (m.HasProperty("_Color")) m.SetColor("_Color", painted != null ? Color.white : look.Colour);
                Glow(m, look, glowMap);
                // (a part that is a light of its own, Ketill's shard: twice as bright, Fable's fifth review; the eyes' glow,
                // on the skin's part, stays as painted)
                float boost = Number(model, "@glowboost"); // (its looks say how much: Hafgufa's knots, doubled, were white balls)
                if (glowMap != null && boost > 0f && look.Glow.maxColorComponent > 0f && m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.white * boost);
                if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", look.Gloss);
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", look.Metallic);
                Opaque(m);
                materials[i] = m;
            }
            return materials;
        }

        static void Put(SkinnedMeshRenderer r, Mesh mesh, Material[] materials)
        {
            Bounds bounds = r.localBounds;
            r.sharedMesh = mesh;
            r.sharedMaterials = materials;
            bounds.Expand(bounds.size * 0.3f); // (a little more than the game's body: ours reaches out further in places)
            r.localBounds = bounds;
            r.updateWhenOffscreen = false;
        }

        // ---- the body when it falls: the game's ragdoll is its own prefab, the game's creature ----
        const string BodyFellKey = "IoV_BodyOf";

        [HarmonyPatch(typeof(Character), "OnRagdollCreated")]
        static class BodyFallsCharacter { static void Postfix(Character __instance, Ragdoll ragdoll) { BodyFell(__instance, ragdoll); } }

        [HarmonyPatch(typeof(Humanoid), "OnRagdollCreated")]
        static class BodyFallsHumanoid { static void Postfix(Humanoid __instance, Ragdoll ragdoll) { BodyFell(__instance, ragdoll); } }

        static void BodyFell(Character who, Ragdoll ragdoll)
        {
            string model;
            if (who == null || ragdoll == null || bodyOf.Count == 0 || !bodyOf.TryGetValue(Utils.GetPrefabName(who.gameObject), out model)) return;
            ZNetView nview = ragdoll.GetComponent<ZNetView>();
            if (nview != null && nview.IsValid()) nview.GetZDO().Set(BodyFellKey, model);
            DressRagdoll(ragdoll, model);
        }

        [HarmonyPatch(typeof(Ragdoll), "Start")]
        static class BodyFallSeen
        {
            static void Postfix(Ragdoll __instance)
            {
                if (bodies.Count == 0) return;
                ZNetView nview = __instance.GetComponent<ZNetView>();
                string model = nview != null && nview.IsValid() ? nview.GetZDO().GetString(BodyFellKey, "") : "";
                if (model.Length > 0) DressRagdoll(__instance, model);
            }
        }

        static void DressRagdoll(Ragdoll ragdoll, string model)
        {
            Mesh ours;
            if (!bodies.TryGetValue(model, out ours)) return;
            // (the ragdoll's body by the creature's body's name: the biggest is the Jotun's armour)
            SkinnedMeshRenderer body = null;
            string want;
            if (bodyName.TryGetValue(model, out want))
                foreach (SkinnedMeshRenderer r in ragdoll.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.name == want) body = r;
            if (body == null) body = BodyOf(ragdoll.gameObject);
            if (body == null || body.sharedMesh == null || body.sharedMesh == ours || body.sharedMesh.name.StartsWith(SkinPrefix)) return;
            Mesh copy = Object.Instantiate(ours);
            copy.name = ours.name;
            List<Joint> own;
            if (!OnBones(copy, bodyBones[model], body, AddJoints(body, bodyJoints.TryGetValue(model, out own) ? own : null))) return;
            Put(body, copy, bodyMaterials[model]);
            HideOthers(ragdoll.gameObject, body);
            Plugin.Debug(model + ": its ragdoll given our body");
        }
    }
}
