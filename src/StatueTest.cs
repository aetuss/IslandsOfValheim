#if IOV_DEV
using System.Collections.Generic;
using UnityEngine;

namespace IslandsOfValheim
{
    // Development only (2.3.0): the game's statues, totems and idols in a row in front of you, as plain copies
    // (no scripts, nothing saved to the world), each numbered over its head and in the console, to choose the
    // captain's statue in Sævar's harbour from. Again: the old row goes first; "clear" only takes it away.
    static partial class IsletBuilder
    {
        static readonly string[] StatueWords = { "statue", "totem", "idol" };
        static GameObject statueRow;

        internal static void StatueTest(Terminal context, bool clear)
        {
            if (statueRow != null) { Object.Destroy(statueRow); statueRow = null; }
            Player player = Player.m_localPlayer;
            if (clear || player == null || ZNetScene.instance == null) return;

            List<GameObject> found = new List<GameObject>();
            foreach (GameObject prefab in ZNetScene.instance.m_prefabs)
            {
                if (prefab == null || prefab.GetComponent<ItemDrop>() != null || prefab.GetComponent<Character>() != null) continue;
                string n = prefab.name.ToLowerInvariant();
                foreach (string word in StatueWords)
                    if (n.Contains(word)) { found.Add(prefab); break; }
            }
            found.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            if (found.Count == 0) { context.AddString("No statues found."); return; }

            Vector3 f = player.transform.forward; f.y = 0f; f.Normalize();
            Vector3 r = new Vector3(f.z, 0f, -f.x);
            Vector3 start = player.transform.position + f * 8f;
            Quaternion facing = Quaternion.LookRotation(-f);

            // Built inside an inactive holder, so no game script of theirs ever wakes; let out once stripped.
            statueRow = new GameObject("IoV_StatueTest");
            statueRow.SetActive(false);
            List<GameObject> made = new List<GameObject>();
            List<Bounds> sizes = new List<Bounds>();
            float width = 0f;
            foreach (GameObject prefab in found)
            {
                GameObject go = Object.Instantiate(prefab, statueRow.transform, false);
                go.name = prefab.name;
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                Strip(go);
                Bounds b = MeshBounds(go, statueRow.transform);
                made.Add(go);
                sizes.Add(b);
                width += Mathf.Max(b.size.x, b.size.z, 1f) + 2f;
            }

            float along = -width * 0.5f;
            for (int i = 0; i < made.Count; i++)
            {
                Bounds b = sizes[i];
                float w = Mathf.Max(b.size.x, b.size.z, 1f) + 2f;
                Vector3 at = start + r * (along + w * 0.5f);
                along += w;
                at.y = ZoneSystem.instance != null ? ZoneSystem.instance.GetGroundHeight(at) : at.y;
                // the copy's lowest point on the ground, its middle over the spot
                made[i].transform.localRotation = facing;
                Vector3 offset = facing * new Vector3(b.center.x, 0f, b.center.z);
                made[i].transform.localPosition = at - offset - Vector3.up * b.min.y;
                string label = (i + 1) + ": " + made[i].name;
                string line = label + "  (" + b.size.x.ToString("F1") + " x " + b.size.z.ToString("F1") + ", " + b.size.y.ToString("F1") + " m high)";
                context.AddString(line);
                Plugin.Log.LogInfo("iov_statues " + line);
            }
            statueRow.SetActive(true);
            if (Chat.instance != null)
                for (int i = 0; i < made.Count; i++)
                    Chat.instance.SetNpcText(made[i], Vector3.up * (sizes[i].size.y + 0.6f), 60f, 900f, "", (i + 1) + ": " + made[i].name, false);
            context.AddString(made.Count + " statues in a row in front of you, left to right (iov_statues clear takes them away)");
        }

        // The visible meshes' bounds in the row's space (the copy still unturned at its origin), from the meshes themselves.
        static Bounds MeshBounds(GameObject go, Transform space)
        {
            bool any = false;
            Bounds result = new Bounds();
            foreach (MeshFilter filter in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null || !ActiveBelow(filter.transform, go.transform)) continue;
                Bounds mb = filter.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 p = space.InverseTransformPoint(filter.transform.TransformPoint(corner));
                    if (!any) { result = new Bounds(p, Vector3.zero); any = true; }
                    else result.Encapsulate(p);
                }
            }
            return result;
        }
    }
}
#endif
