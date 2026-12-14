#if IOV_DEV
// (development only, not in a release: it writes files, which a mod site's scan may hold a package for; 2.4.1)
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
        static readonly string[] Items = { "ArmorLeatherChest", "ArmorLeatherLegs", "CapeDeerHide", "CapeLinen", "HelmetLeather", "HelmetFishingHat", "SpearChitin", "draugr_sword", "JotunWarrior2HAxe_attack_slash",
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
                s.Append("\n# creature\n").Append(Creature(item));
                foreach (Renderer r in item.GetComponentsInChildren<Renderer>(true)) if (!(r is ParticleSystemRenderer)) s.Append("# materials of ").Append(r.name).Append("\n").Append(Materials(r));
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

        // A mesh the game keeps only on the graphics card (not readable): read back from there, the same lines as a
        // readable one's ("v x y z n nx ny nz", "t u v", "f a b c", "w b0 w0 ..."). For a boss of our own made on a
        // creature's skeleton: its body measured (how big, where its picture lies, how its weights go), never shown.
        static string GpuMeshText(Mesh mesh)
        {
            StringBuilder s = new StringBuilder();
            try
            {
                try { mesh.vertexBufferTarget |= GraphicsBuffer.Target.Raw; mesh.indexBufferTarget |= GraphicsBuffer.Target.Raw; }
                catch (Exception e) { s.Append("# gpu: raw targets not set: ").Append(e.Message).Append("\n"); }
                int count = mesh.vertexCount;
                UnityEngine.Rendering.VertexAttributeDescriptor[] attributes = mesh.GetVertexAttributes();
                byte[][] streams = new byte[mesh.vertexBufferCount][];
                int[] strides = new int[streams.Length];
                for (int i = 0; i < streams.Length; i++)
                {
                    strides[i] = mesh.GetVertexBufferStride(i);
                    streams[i] = ReadBack(mesh.GetVertexBuffer(i));
                }
                foreach (UnityEngine.Rendering.VertexAttributeDescriptor a in attributes)
                    s.Append("# gpu attribute ").Append(a.attribute).Append(" ").Append(a.format).Append(" x").Append(a.dimension).Append(" stream ").Append(a.stream).Append(" offset ").Append(mesh.GetVertexAttributeOffset(a.attribute)).Append(" stride ").Append(strides[a.stream]).Append(streams[a.stream] != null ? "" : " (not read)").Append("\n");
                float[][] pos = Attribute(mesh, attributes, streams, strides, UnityEngine.Rendering.VertexAttribute.Position);
                float[][] nor = Attribute(mesh, attributes, streams, strides, UnityEngine.Rendering.VertexAttribute.Normal);
                float[][] uv = Attribute(mesh, attributes, streams, strides, UnityEngine.Rendering.VertexAttribute.TexCoord0);
                float[][] bw = Attribute(mesh, attributes, streams, strides, UnityEngine.Rendering.VertexAttribute.BlendWeight);
                float[][] bi = Attribute(mesh, attributes, streams, strides, UnityEngine.Rendering.VertexAttribute.BlendIndices);
                if (pos == null) { s.Append("# gpu: no points read back\n"); return s.ToString(); }
                for (int i = 0; i < count; i++)
                {
                    s.Append("v ").Append(F(pos[i][0])).Append(" ").Append(F(pos[i][1])).Append(" ").Append(F(pos[i][2]));
                    if (nor != null) s.Append(" n ").Append(F(nor[i][0])).Append(" ").Append(F(nor[i][1])).Append(" ").Append(F(nor[i][2]));
                    s.Append("\n");
                }
                if (uv != null) for (int i = 0; i < count; i++) s.Append("t ").Append(F(uv[i][0])).Append(" ").Append(F(uv[i][1])).Append("\n");
                byte[] index = ReadBack(mesh.GetIndexBuffer());
                bool wide = mesh.indexFormat == UnityEngine.Rendering.IndexFormat.UInt32;
                if (index == null) s.Append("# gpu: no triangles read back\n");
                else
                    for (int sub = 0; sub < mesh.subMeshCount; sub++)
                    {
                        UnityEngine.Rendering.SubMeshDescriptor d = mesh.GetSubMesh(sub);
                        s.Append("# submesh ").Append(sub).Append(" ").Append(d.topology).Append(" from ").Append(d.indexStart).Append(" count ").Append(d.indexCount).Append(" base ").Append(d.baseVertex).Append("\n");
                        if (d.topology != MeshTopology.Triangles) continue;
                        for (int k = d.indexStart; k + 2 < d.indexStart + d.indexCount; k += 3)
                            s.Append("f ").Append(Index(index, k, wide) + d.baseVertex).Append(" ").Append(Index(index, k + 1, wide) + d.baseVertex).Append(" ").Append(Index(index, k + 2, wide) + d.baseVertex).Append("\n");
                    }
                if (bi != null)
                    for (int i = 0; i < count; i++)
                    {
                        s.Append("w");
                        for (int k = 0; k < 4; k++)
                        {
                            bool has = k < bi[i].Length;
                            float weight = bw != null && k < bw[i].Length ? bw[i][k] : (k == 0 ? 1f : 0f);
                            s.Append(" ").Append(has ? (int)bi[i][k] : 0).Append(" ").Append(F(has ? weight : 0f));
                        }
                        s.Append("\n");
                    }
                else s.Append("# gpu: no weights in the vertex streams\n");
            }
            catch (Exception e) { s.Append("# gpu: not read back: ").Append(e.GetType().Name).Append(" ").Append(e.Message).Append("\n"); }
            return s.ToString();
        }

        static byte[] ReadBack(GraphicsBuffer buffer)
        {
            if (buffer == null) return null;
            try
            {
                UnityEngine.Rendering.AsyncGPUReadbackRequest request = UnityEngine.Rendering.AsyncGPUReadback.Request(buffer);
                request.WaitForCompletion();
                if (request.hasError) { Plugin.Log.LogWarning("Rig dump: a buffer's read-back failed"); return null; }
                return request.GetData<byte>().ToArray();
            }
            finally { buffer.Dispose(); }
        }

        static int Index(byte[] data, int k, bool wide)
        {
            return wide ? (int)BitConverter.ToUInt32(data, k * 4) : BitConverter.ToUInt16(data, k * 2);
        }

        static float[][] Attribute(Mesh mesh, UnityEngine.Rendering.VertexAttributeDescriptor[] all, byte[][] streams, int[] strides, UnityEngine.Rendering.VertexAttribute which)
        {
            foreach (UnityEngine.Rendering.VertexAttributeDescriptor a in all)
            {
                if (a.attribute != which) continue;
                byte[] data = streams[a.stream];
                if (data == null) return null;
                int offset = mesh.GetVertexAttributeOffset(which), stride = strides[a.stream];
                float[][] values = new float[mesh.vertexCount][];
                for (int i = 0; i < values.Length; i++)
                {
                    values[i] = new float[a.dimension];
                    for (int k = 0; k < a.dimension; k++) values[i][k] = Element(data, i * stride + offset, k, a.format);
                }
                return values;
            }
            return null;
        }

        static float Element(byte[] d, int at, int k, UnityEngine.Rendering.VertexAttributeFormat format)
        {
            switch (format)
            {
                case UnityEngine.Rendering.VertexAttributeFormat.Float32: return BitConverter.ToSingle(d, at + k * 4);
                case UnityEngine.Rendering.VertexAttributeFormat.Float16: return Mathf.HalfToFloat(BitConverter.ToUInt16(d, at + k * 2));
                case UnityEngine.Rendering.VertexAttributeFormat.UNorm8: return d[at + k] / 255f;
                case UnityEngine.Rendering.VertexAttributeFormat.SNorm8: return Mathf.Max(-1f, (sbyte)d[at + k] / 127f);
                case UnityEngine.Rendering.VertexAttributeFormat.UNorm16: return BitConverter.ToUInt16(d, at + k * 2) / 65535f;
                case UnityEngine.Rendering.VertexAttributeFormat.SNorm16: return Mathf.Max(-1f, BitConverter.ToInt16(d, at + k * 2) / 32767f);
                case UnityEngine.Rendering.VertexAttributeFormat.UInt8: return d[at + k];
                case UnityEngine.Rendering.VertexAttributeFormat.SInt8: return (sbyte)d[at + k];
                case UnityEngine.Rendering.VertexAttributeFormat.UInt16: return BitConverter.ToUInt16(d, at + k * 2);
                case UnityEngine.Rendering.VertexAttributeFormat.SInt16: return BitConverter.ToInt16(d, at + k * 2);
                case UnityEngine.Rendering.VertexAttributeFormat.UInt32: return BitConverter.ToUInt32(d, at + k * 4);
                case UnityEngine.Rendering.VertexAttributeFormat.SInt32: return BitConverter.ToInt32(d, at + k * 4);
            }
            return 0f;
        }

        // A renderer's materials: its shader and each picture's name and size (how sharp the creature is drawn)
        static string Materials(Renderer r)
        {
            StringBuilder s = new StringBuilder();
            foreach (Material m in r.sharedMaterials)
            {
                if (m == null) continue;
                s.Append("material ").Append(m.name).Append(" shader ").Append(m.shader != null ? m.shader.name : "-");
                foreach (string p in m.GetTexturePropertyNames())
                {
                    Texture t = m.GetTexture(p);
                    if (t != null) s.Append(" | ").Append(p).Append(" ").Append(t.name).Append(" ").Append(t.width).Append("x").Append(t.height).Append(" scale ").Append(m.GetTextureScale(p).x).Append(" ").Append(m.GetTextureScale(p).y);
                }
                if (m.HasProperty("_Color")) s.Append(" | _Color ").Append(m.GetColor("_Color"));
                s.Append("\n");
            }
            return s.ToString();
        }

        // what a creature carries and how it moves: its default items and its animator's clips (for a boss's pose checks)
        static string Creature(GameObject go)
        {
            StringBuilder s = new StringBuilder();
            Humanoid h = go.GetComponent<Humanoid>();
            if (h != null)
            {
                foreach (GameObject[] list in new[] { h.m_defaultItems, h.m_randomWeapon, h.m_randomArmor, h.m_randomShield })
                    if (list != null) foreach (GameObject g in list) if (g != null)
                            {
                                ItemDrop d = g.GetComponent<ItemDrop>();
                                s.Append("item ").Append(g.name);
                                if (d != null && d.m_itemData.m_shared.m_attack != null) s.Append(" attack ").Append(d.m_itemData.m_shared.m_attack.m_attackAnimation);
                                if (d != null && d.m_itemData.m_shared.m_secondaryAttack != null) s.Append(" second ").Append(d.m_itemData.m_shared.m_secondaryAttack.m_attackAnimation);
                                s.Append("\n");
                            }
                if (h.m_randomSets != null) foreach (Humanoid.ItemSet set in h.m_randomSets) if (set != null && set.m_items != null) foreach (GameObject g in set.m_items) if (g != null) s.Append("set item ").Append(g.name).Append("\n");
            }
            foreach (Animator a in go.GetComponentsInChildren<Animator>(true))
                if (a.runtimeAnimatorController != null)
                    foreach (AnimationClip c in a.runtimeAnimatorController.animationClips)
                        if (c != null) s.Append("clip ").Append(c.name).Append(" ").Append(F(c.length)).Append(" s\n");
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
            if (!mesh.isReadable) { s.Append(GpuMeshText(mesh)); return s.ToString(); }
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
#endif
