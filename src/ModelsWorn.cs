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
            Material[] materials = new Material[parts.Count];
            for (int i = 0; i < parts.Count; i++)
            {
                Look look;
                if (!looks.TryGetValue(parts[i], out look)) { look.Colour = new Color(0.6f, 0.6f, 0.6f); look.Gloss = 0.2f; }
                Material m = new Material(shader);
                m.name = "IoV_" + model + "_" + parts[i];
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", painted != null ? painted : Texture2D.whiteTexture);
                if (m.HasProperty("_Color")) m.SetColor("_Color", painted != null ? Color.white : look.Colour);
                if (look.Glow.maxColorComponent > 0f && m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", look.Glow); }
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
            parts = new List<string>();
            List<Vector3> points = new List<Vector3>();
            List<BoneWeight> weights = new List<BoneWeight>();
            List<Vector2> uvs = new List<Vector2>();
            List<Vector3> normals = new List<Vector3>();
            List<List<int>> triangles = new List<List<int>>();
            System.Globalization.CultureInfo c = System.Globalization.CultureInfo.InvariantCulture;
            System.Globalization.NumberStyles n = System.Globalization.NumberStyles.Float;
            foreach (string raw in text.Split('\n'))
            {
                string[] f = raw.Trim().Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (f.Length == 0) continue;
                if (f[0] == "p" && f.Length >= 2) { parts.Add(f[1]); triangles.Add(new List<int>()); continue; }
                if (f[0] != "v" || f.Length < 12 || triangles.Count == 0) continue;
                float x, y, z;
                float.TryParse(f[1], n, c, out x); float.TryParse(f[2], n, c, out y); float.TryParse(f[3], n, c, out z);
                BoneWeight w = new BoneWeight();
                int b; float bw;
                int.TryParse(f[4], out b); float.TryParse(f[5], n, c, out bw); w.boneIndex0 = b; w.weight0 = bw;
                int.TryParse(f[6], out b); float.TryParse(f[7], n, c, out bw); w.boneIndex1 = b; w.weight1 = bw;
                int.TryParse(f[8], out b); float.TryParse(f[9], n, c, out bw); w.boneIndex2 = b; w.weight2 = bw;
                int.TryParse(f[10], out b); float.TryParse(f[11], n, c, out bw); w.boneIndex3 = b; w.weight3 = bw;
                triangles[triangles.Count - 1].Add(points.Count);
                points.Add(new Vector3(x, y, z));
                weights.Add(w);
                float u = 0f, v = 0f;
                if (f.Length >= 14) { float.TryParse(f[12], n, c, out u); float.TryParse(f[13], n, c, out v); }
                uvs.Add(new Vector2(u, v));
                float nx = 0f, ny = 0f, nz = 0f;
                if (f.Length >= 17) { float.TryParse(f[14], n, c, out nx); float.TryParse(f[15], n, c, out ny); float.TryParse(f[16], n, c, out nz); }
                normals.Add(new Vector3(nx, ny, nz));
            }
            if (points.Count == 0) return null;
            Mesh mesh = new Mesh();
            mesh.name = SkinPrefix + model;
            if (points.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(points);
            mesh.boneWeights = weights.ToArray();
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = triangles.Count;
            for (int i = 0; i < triangles.Count; i++) mesh.SetTriangles(triangles[i], i);
            mesh.bindposes = bindposes;
            // its own normals (smooth, hard at creases, as every model now); none written: flat, each triangle its own
            bool shaded = normals.Count == points.Count && normals.TrueForAll(x => x.sqrMagnitude > 0.5f);
            if (shaded) mesh.SetNormals(normals);
            else mesh.RecalculateNormals();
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
