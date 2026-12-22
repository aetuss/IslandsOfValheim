using System.Collections.Generic;
using HarmonyLib;
using SoftReferenceableAssets;
using UnityEngine;

namespace IslandsOfValheim
{
    // An islet is copied without the designs it doesn't show (2.4.3). A small islet's template holds every design of its
    // land, each turned two ways (IsletRuins.PlaceTemplates), and the game picks one by the islet's seed; but it then copied
    // the whole template, the unpicked ones too, switched off: a small dvergr islet came with 70,000 parts and showed a
    // quarter of them, which froze the game half a second as the ship came near and lay in memory till it was left behind.
    // Now, for the moment of the copying, what wasn't picked is set aside from the template, then put back exactly where it
    // was, in the same order (the picking goes by it). The islet that's seen is the same, part by part.
    // And without its networked things (a structure's walls, its chests): the game brings those one by one from the world's own
    // record, and the copies of them that came with the islet lay switched off, never used; on a large islet 29,000 parts of
    // 30,000. (A dungeon's generator stays: the game asks the islet's own copy for it.)
    // Only on our own places.
    static class IsletTrim
    {
        internal static bool Off; // (development: to compare)
        static GameObject copying;  // the template being copied for an islet that's already in the world, else null
        static Transform aside;
        static readonly Dictionary<GameObject, Transform[]> groups = new Dictionary<GameObject, Transform[]>();

        struct Place { internal Transform What, Parent; internal int Index; }
        static readonly List<Place> moved = new List<Place>();

        [HarmonyPatch(typeof(ZoneSystem), "SpawnLocation")]
        static class SpawnPatch
        {
            static void Prefix(ZoneSystem.ZoneLocation location, ZoneSystem.SpawnMode mode)
            {
                GameObject root = null;
                if (!Off && mode == ZoneSystem.SpawnMode.Client && location != null && location.m_prefabName != null)
                    IsletFar.Roots.TryGetValue(location.m_prefabName.GetStableHashCode(), out root);
                copying = root;
            }

            static void Finalizer() { copying = null; }
        }

        [HarmonyPatch(typeof(SoftReferenceUtility), "Instantiate", new[] { typeof(SoftReference<GameObject>), typeof(Vector3), typeof(Quaternion) })]
        static class CopyPatch
        {
            static void Prefix(SoftReference<GameObject> __0)
            {
                if (copying == null || __0.Asset != copying) return; // (only that template's own copying)
                try { SetAside(copying); }
                catch (System.Exception e) { PutBack(); Off = true; Plugin.Log.LogWarning("Islets are copied whole again: " + e.Message); }
            }

            static void Finalizer() { PutBack(); }
        }

        // (the groups in the template's own order, a parent before what's in it; looked up once for each template)
        static Transform[] GroupsOf(GameObject root)
        {
            Transform[] list;
            if (groups.TryGetValue(root, out list)) return list;
            List<Transform> found = new List<Transform>();
            foreach (RandomObject r in root.GetComponentsInChildren<RandomObject>(true))
                if (r.name == "IoV_OneOf" && r.m_objects != null)
                    foreach (RandomObject.ObjectEntry e in r.m_objects) if (e != null && e.m_object != null) found.Add(e.m_object.transform);
            foreach (RandomSpawn s in root.GetComponentsInChildren<RandomSpawn>(true))
                if (s.name == "IoV_Optional") found.Add(s.transform);
            foreach (ZNetView v in root.GetComponentsInChildren<ZNetView>(true))
                if (v.transform != root.transform && v.GetComponentInChildren<DungeonGenerator>(true) == null) found.Add(v.transform);
            list = found.ToArray();
            groups[root] = list;
            return list;
        }

        static void SetAside(GameObject root)
        {
            if (moved.Count > 0) PutBack();
            Transform[] all = GroupsOf(root);
            if (all.Length == 0) return;
            if (aside == null)
            {
                GameObject go = new GameObject("IoV_SetAside");
                go.SetActive(false);
                Object.DontDestroyOnLoad(go);
                aside = go.transform;
            }
            Transform top = root.transform;
            foreach (Transform t in all)
            {
                if (t == null || t.gameObject.activeSelf || !t.IsChildOf(top)) continue; // (shown, or gone with the one it's in)
                Place p = new Place();
                p.What = t;
                p.Parent = t.parent;
                p.Index = t.GetSiblingIndex();
                moved.Add(p);
                t.SetParent(aside, false);
            }
        }

        // (the last taken first, so each finds its brothers as they were when it left)
        static void PutBack()
        {
            for (int i = moved.Count - 1; i >= 0; i--)
            {
                Place p = moved[i];
                if (p.What == null || p.Parent == null) continue;
                p.What.SetParent(p.Parent, false);
                p.What.SetSiblingIndex(p.Index);
            }
            moved.Clear();
        }
    }
}