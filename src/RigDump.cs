using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Jotunn.Managers;
using UnityEngine;

namespace IslandsOfValheim
{
    // For making our own armour (worn on the body) and, later, our own bosses: the game's skeletons written out,
    // once, with DebugLog on, into BepInEx/config/IoV_rig. Worn armour is a skinned mesh under an item's
    // "attach_skin": the game gives it the body's bones, in the body's order (VisEquipment.AttachArmor), so ours has
    // to be made on the very same bones and bind poses. Each file: the bones (name, parent, bind pose), and the
    // mesh's points, triangles and weights where the game lets them be read. Only read; nothing of the game changed.
    internal static class RigDump
    {
        static readonly string[] Items = { "ArmorLeatherChest", "ArmorLeatherLegs", "CapeDeerHide", "CapeLinen", "HelmetLeather", "HelmetFishingHat", "SpearChitin",
            Story.Ketill, Story.Grimr, Story.OrmrBoss, Story.Hafdis, Kolga.Prefab, RanNet.Hafgufa }; // (the bosses: the game's creatures they are made from, as we have them)

        internal static void Run()
        {
            if (Plugin.DebugLog == null || !Plugin.DebugLog.Value) return;
            string dir = Path.Combine(BepInEx.Paths.ConfigPath, "IoV_rig");
            Directory.CreateDirectory(dir);
            GameObject player = PrefabManager.Instance.GetPrefab("Player");
            VisEquipment vis = player != null ? player.GetComponent<VisEquipment>() : null;
            SkinnedMeshRenderer body = vis != null ? HarmonyLib.Traverse.Create(vis).Field("m_bodyModel").GetValue<SkinnedMeshRenderer>() : null;
            if (body != null) Write(Path.Combine(dir, "player_body.txt"), Skinned(body, player.transform));
            else Plugin.Log.LogWarning("Rig dump: no player body found");
            if (player != null) Write(Path.Combine(dir, "player_tree.txt"), Tree(player.transform));
            foreach (string name in Items)
            {
                GameObject item = PrefabManager.Instance.GetPrefab(name);
                if (item == null) continue;
                StringBuilder s = new StringBuilder(Tree(item.transform));
                foreach (SkinnedMeshRenderer r in item.GetComponentsInChildren<SkinnedMeshRenderer>(true)) s.Append("\n").Append(Skinned(r, item.transform));
                foreach (MeshFilter f in item.GetComponentsInChildren<MeshFilter>(true)) s.Append("\n").Append(Rigid(f));
                foreach (Component c in item.GetComponentsInChildren<Component>(true))
                    if (c != null && c.GetType().Name == "MagicaCloth") s.Append("\n").Append(Cloth(c, item.transform));
                Write(Path.Combine(dir, name + ".txt"), s.ToString());
                // a thrown weapon's flying look (its throw's projectile: a prefab of its own)
                ItemDrop drop = item.GetComponent<ItemDrop>();
                GameObject thrown = drop != null && drop.m_itemData.m_shared.m_secondaryAttack != null ? drop.m_itemData.m_shared.m_secondaryAttack.m_attackProjectile : null;
                if (drop != null) Plugin.Log.LogInfo("Rig dump: " + name + " attacks: " + (drop.m_itemData.m_shared.m_attack != null ? drop.m_itemData.m_shared.m_attack.m_attackType + " " + drop.m_itemData.m_shared.m_attack.m_attackProjectile : "-") + " / " + (drop.m_itemData.m_shared.m_secondaryAttack != null ? drop.m_itemData.m_shared.m_secondaryAttack.m_attackType + " " + drop.m_itemData.m_shared.m_secondaryAttack.m_attackProjectile : "-"));
                if (thrown == null && drop != null && drop.m_itemData.m_shared.m_attack != null) thrown = drop.m_itemData.m_shared.m_attack.m_attackProjectile;
                if (thrown != null)
                {
                    StringBuilder p = new StringBuilder(Tree(thrown.transform));
                    foreach (MeshFilter f in thrown.GetComponentsInChildren<MeshFilter>(true)) p.Append("\n").Append(Rigid(f).Split('\n')[0]).Append(" ").Append(f.sharedMesh != null ? "bounds " + V(f.sharedMesh.bounds.center) + " " + V(f.sharedMesh.bounds.size) : "").Append("\n");
                    Write(Path.Combine(dir, name + "_thrown.txt"), p.ToString());
                }
            }
            Plugin.Log.LogInfo("Rig dump: written to " + dir);
        }

        static void Write(string path, string text)
        {
            File.WriteAllText(path, text, new UTF8Encoding(false));
        }

        static string F(float x)
        {
            return x.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
        }

        static string V(Vector3 v)
        {
            return F(v.x) + " " + F(v.y) + " " + F(v.z);
        }

        static string M(Matrix4x4 m)
        {
            StringBuilder s = new StringBuilder();
            for (int i = 0; i < 16; i++) s.Append(i == 0 ? "" : " ").Append(F(m[i % 4, i / 4]));
            return s.ToString();
        }

        // the hierarchy: each transform's path, local position, rotation (euler) and scale
        static string Tree(Transform root)
        {
            StringBuilder s = new StringBuilder("# tree " + root.name + "\n");
            Walk(root, "", s);
            return s.ToString();
        }

        static void Walk(Transform t, string path, StringBuilder s)
        {
            string here = path.Length == 0 ? t.name : path + "/" + t.name;
            s.Append("node ").Append(here).Append(" | ").Append(V(t.localPosition)).Append(" | ").Append(V(t.localEulerAngles)).Append(" | ").Append(V(t.localScale));
            foreach (Component c in t.GetComponents<Component>()) if (c != null && !(c is Transform)) s.Append(" | ").Append(c.GetType().Name);
            s.Append("\n");
            foreach (Transform child in t) Walk(child, here, s);
        }

        static string Skinned(SkinnedMeshRenderer r, Transform root)
        {
            StringBuilder s = new StringBuilder("# skinned " + r.name + " root " + (r.rootBone != null ? r.rootBone.name : "-") + "\n");
            Transform[] bones = r.bones;
            Mesh mesh = r.sharedMesh;
            Matrix4x4[] binds = mesh != null ? mesh.bindposes : new Matrix4x4[0];
            for (int i = 0; i < bones.Length; i++)
            {
                Transform b = bones[i];
                s.Append("bone ").Append(i).Append(" ").Append(b != null ? b.name : "-").Append(" parent ").Append(b != null && b.parent != null ? b.parent.name : "-");
                if (b != null) s.Append(" at ").Append(V(root.InverseTransformPoint(b.position)));
                if (i < binds.Length) s.Append(" bind ").Append(M(binds[i]));
                s.Append("\n");
            }
            s.Append(MeshText(mesh, true));
            return s.ToString();
        }

        // A cape's cloth (MagicaCloth 2): how it's set up, and which of its points are held and which move (its
        // selection: points in space with an attribute each, matched to the mesh's points by nearness), so a cape of
        // our own can be made to hang where the game's is held.
        static string Cloth(Component cloth, Transform root)
        {
            StringBuilder s = new StringBuilder("# cloth on " + cloth.gameObject.name + " local-to-item " + M(root.worldToLocalMatrix * cloth.transform.localToWorldMatrix) + "\n");
            const System.Reflection.BindingFlags all = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            try
            {
                object data = cloth.GetType().GetProperty("SerializeData", all) != null ? cloth.GetType().GetProperty("SerializeData", all).GetValue(cloth, null) : null;
                if (data != null)
                    foreach (System.Reflection.FieldInfo f in data.GetType().GetFields(all))
                    {
                        object v = f.GetValue(data);
                        System.Collections.IList list = v as System.Collections.IList;
                        s.Append("set ").Append(f.Name).Append(" = ").Append(list != null ? "list of " + list.Count : (v != null ? v.ToString() : "null"));
                        if (v != null && list == null && !v.GetType().IsPrimitive && !v.GetType().IsEnum && v.GetType() != typeof(string))
                            foreach (System.Reflection.FieldInfo g in v.GetType().GetFields(all)) s.Append(" ; ").Append(g.Name).Append("=").Append(g.GetValue(v));
                        s.Append("\n");
                    }
                System.Reflection.MethodInfo second = cloth.GetType().GetMethod("GetSerializeData2", all);
                object data2 = second != null ? second.Invoke(cloth, null) : null;
                if (data2 != null)
                {
                    object pre = data2.GetType().GetField("preBuildData", all).GetValue(data2);
                    if (pre != null) foreach (System.Reflection.FieldInfo g in pre.GetType().GetFields(all)) s.Append("prebuild ").Append(g.Name).Append(" = ").Append(g.GetValue(pre)).Append("\n");
                    object sel = data2.GetType().GetField("selectionData", all).GetValue(data2);
                    if (sel != null)
                    {
                        Array positions = sel.GetType().GetField("positions", all).GetValue(sel) as Array;
                        Array attributes = sel.GetType().GetField("attributes", all).GetValue(sel) as Array;
                        s.Append("selection maxConnectionDistance ").Append(sel.GetType().GetField("maxConnectionDistance", all).GetValue(sel)).Append(" points ").Append(positions != null ? positions.Length : -1).Append("\n");
                        for (int i = 0; positions != null && i < positions.Length; i++)
                        {
                            object a = attributes != null && i < attributes.Length ? attributes.GetValue(i) : null;
                            object value = a != null ? a.GetType().GetField("Value", all) != null ? a.GetType().GetField("Value", all).GetValue(a) : a : null;
                            s.Append("sel ").Append(positions.GetValue(i)).Append(" attr ").Append(value).Append("\n");
                        }
                    }
                }
            }
            catch (Exception e) { s.Append("cloth not read: ").Append(e.Message).Append("\n"); }
            return s.ToString();
        }

        static string Rigid(MeshFilter f)
        {
            return "# rigid " + f.name + "\n" + MeshText(f.sharedMesh, false);
        }

        static string MeshText(Mesh mesh, bool weights)
        {
            if (mesh == null) return "mesh none\n";
            StringBuilder s = new StringBuilder("mesh " + mesh.name + " readable " + mesh.isReadable + " points " + mesh.vertexCount + " bounds " + V(mesh.bounds.center) + " " + V(mesh.bounds.size) + "\n");
            if (!mesh.isReadable) return s.ToString();
            Vector3[] v = mesh.vertices;
            Vector3[] n = mesh.normals;
            for (int i = 0; i < v.Length; i++) s.Append("v ").Append(V(v[i])).Append(i < n.Length ? " n " + V(n[i]) : "").Append("\n");
            int[] tris = mesh.triangles;
            for (int i = 0; i + 2 < tris.Length; i += 3) s.Append("f ").Append(tris[i]).Append(" ").Append(tris[i + 1]).Append(" ").Append(tris[i + 2]).Append("\n");
            if (weights)
            {
                BoneWeight[] w = mesh.boneWeights;
                for (int i = 0; i < w.Length; i++)
                    s.Append("w ").Append(w[i].boneIndex0).Append(" ").Append(F(w[i].weight0)).Append(" ").Append(w[i].boneIndex1).Append(" ").Append(F(w[i].weight1))
                     .Append(" ").Append(w[i].boneIndex2).Append(" ").Append(F(w[i].weight2)).Append(" ").Append(w[i].boneIndex3).Append(" ").Append(F(w[i].weight3)).Append("\n");
            }
            return s.ToString();
        }
    }
}
