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
            string[] names = SkinBones(skin.text);
            List<string> parts;
            Mesh mesh = SkinMesh(skin.text, model, body.sharedMesh.bindposes, out parts);
            if (mesh == null || parts.Count == 0) { Plugin.Log.LogWarning(creature.name + ": its body " + model + " is empty"); return false; }
            Mesh source = Object.Instantiate(mesh); // (kept in the skin's bone order, for its ragdoll's bones)
            source.name = mesh.name;
            if (!OnBones(mesh, names, body)) return false;
            Material[] materials = BodyMaterials(model, parts, body);
            bodies[model] = source;
            bodyMaterials[model] = materials;
            bodyBones[model] = names;
            bodyOf[creature.name] = model;
            Put(body, mesh, materials);
            Plugin.Log.LogInfo(creature.name + ": its own body " + model + " (" + mesh.vertexCount / 3 + " triangles, " + parts.Count + " parts) on the game's " + body.bones.Length + " bones");
            return true;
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
            int at = text.IndexOf("bones ");
            int end = text.IndexOf('\n');
            if (at < 0 || end < at) return new string[0];
            return text.Substring(at + 6, end - at - 6).Trim().Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
        }

        // the mesh's bone indices turned from the skin's order to this renderer's (the same names), its bind poses
        // the renderer's own; false if a bone it needs isn't there
        static bool OnBones(Mesh mesh, string[] names, SkinnedMeshRenderer r)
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
            mesh.boneWeights = w;
            mesh.bindposes = r.sharedMesh.bindposes;
            return true;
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
            Shader shader = StandardShader();
            if (shader == null) shader = body.sharedMaterial != null ? body.sharedMaterial.shader : null;
            Texture2D painted = Bundle.LoadAsset<Texture2D>(model + "_tex");
            Texture2D glowMap = Bundle.LoadAsset<Texture2D>(model + "_glow");
            Material[] materials = new Material[parts.Count];
            for (int i = 0; i < parts.Count; i++)
            {
                Look look;
                if (!looks.TryGetValue(parts[i], out look)) { look.Colour = new Color(0.6f, 0.6f, 0.6f); look.Gloss = 0.2f; }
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
            SkinnedMeshRenderer body = BodyOf(ragdoll.gameObject);
            if (body == null || body.sharedMesh == null || body.sharedMesh == ours || body.sharedMesh.name.StartsWith(SkinPrefix)) return;
            Mesh copy = Object.Instantiate(ours);
            copy.name = ours.name;
            if (!OnBones(copy, bodyBones[model], body)) return;
            Put(body, copy, bodyMaterials[model]);
            Plugin.Debug(model + ": its ragdoll given our body");
        }
    }
}
