using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;

namespace IslandsOfValheim
{
    // A whole structure of the game's on a 3.0.0 isle (Fable's plan, 2026-12-20: an isle's heart is the game's own
    // hand-made structure, taken whole, never pieces laid out by code). A draft line {"kind": "vanilla", "prefab":
    // "<the game's location>", x, z, aboveGround, turn}. The structure is never copied at startup (the old islets'
    // cost): its asset is loaded when it is needed and let go after.
    // - Its networked parts (pieces, chests, spawners...) are made once, with the isle's other networked things, by the
    //   server (IsleWork.MakeNetworked), as the game makes a location's own: each part of the asset instantiated where
    //   it stands. A building piece inside one of the isle's cores is not: it becomes a stripped static copy each load,
    //   so the heart can't be broken or taken down (the user's, 2026-12-17).
    // - Its static parts (rocks, walls, decals, its own levelling) are made each load, on each peer, by the isle's builder,
    //   one subtree a step within IsleQueue's budget.
    // - Its own random choices (RandomSpawn, RandomObject) are made from the isle's seed and the line's place in the
    //   draft, the same on every peer and every load, in both passes.
    // - What belongs to the game's world, not to an isle, is left out: way-stones, altars, traders, dungeon makers, mist.
    static class IsleVanilla
    {
        internal static readonly HashSet<GameObject> Made = new HashSet<GameObject>(); // (the live tour's floating check is of our own things)
        // Left out wherever they are: the game's world's things, and the Mistlands' mist (pink clouds over the sea).
        static bool Unwanted(Transform t)
        {
            if (t.GetComponent<Vegvisir>() != null || t.GetComponent<OfferingBowl>() != null || t.GetComponent<Trader>() != null ||
                t.GetComponent<DungeonGenerator>() != null || t.GetComponent<MistEmitter>() != null || t.GetComponent<Mister>() != null ||
                t.GetComponent<LocationProxy>() != null) return true;
            // its own chests, creatures and wards: an isle's guards and chest are its own (the draft's), as the old small
            // islets did (the lab, 2026-12-21: a Black Forest ruin brought its skeletons and its chest)
            if (t.GetComponent<Container>() != null || t.GetComponent<CreatureSpawner>() != null || t.GetComponent<SpawnArea>() != null ||
                t.GetComponent<PrivateArea>() != null) return true;
            ParticleSystem p = t.GetComponent<ParticleSystem>();
            if (p != null)
            {
                string n = t.name.ToLowerInvariant();
                if (n.Contains("mist") || n.Contains("fog") || n.Contains("cloud")) return true;
            }
            return false;
        }

        static bool Pure(Transform t)
        {
            // nothing under it that needs a decision or is networked or left out: copied whole in one step
            foreach (Transform c in t.GetComponentsInChildren<Transform>(true))
            {
                if (c.GetComponent<ZNetView>() != null || c.GetComponent<RandomSpawn>() != null || c.GetComponent<RandomObject>() != null || Unwanted(c)) return false;
            }
            return true;
        }

        // The asset's parts this isle has: its random choices made, what is left out taken away. net: the networked
        // parts (each made whole); still: the static subtrees (each copied whole). Same lists for the same seed.
        internal static void Parts(GameObject asset, int seed, List<Transform> net, List<Transform> still)
        {
            System.Random r = new System.Random(seed);
            HashSet<Transform> off = new HashSet<Transform>(), on = new HashSet<Transform>();
            foreach (RandomSpawn rs in asset.GetComponentsInChildren<RandomSpawn>(true))
            {
                bool spawn = r.NextDouble() * 100.0 <= rs.m_chanceToSpawn;
                if (!spawn)
                {
                    off.Add(rs.transform);
                    if (rs.m_OffObject != null) on.Add(rs.m_OffObject.transform); // (what stands there instead: kept off in the asset)
                }
                else if (rs.m_OffObject != null) off.Add(rs.m_OffObject.transform);
            }
            foreach (RandomObject ro in asset.GetComponentsInChildren<RandomObject>(true))
            {
                if (ro.m_objects == null || ro.m_objects.Count == 0) continue;
                float total = 0f;
                foreach (RandomObject.ObjectEntry o in ro.m_objects) total += Mathf.Max(0f, o.m_weight);
                double pick = r.NextDouble() * total;
                int keep = ro.m_objects.Count - 1;
                for (int i = 0; i < ro.m_objects.Count; i++) { pick -= Mathf.Max(0f, ro.m_objects[i].m_weight); if (pick < 0) { keep = i; break; } }
                for (int i = 0; i < ro.m_objects.Count; i++) if (i != keep && ro.m_objects[i].m_object != null) off.Add(ro.m_objects[i].m_object.transform);
            }
            Walk(asset.transform, asset.transform, off, on, net, still);
        }

        static void Walk(Transform t, Transform root, HashSet<Transform> off, HashSet<Transform> on, List<Transform> net, List<Transform> still)
        {
            foreach (Transform c in t)
            {
                if (off.Contains(c) || Unwanted(c) || (!c.gameObject.activeSelf && !on.Contains(c))) continue;
                if (c.GetComponent<ZNetView>() != null) { net.Add(c); continue; } // (made whole, as the game does)
                if (Pure(c)) { still.Add(c); continue; }
                Walk(c, root, off, on, net, still); // (a group with mixed parts: its parts one by one, the group's own transform kept in their places)
            }
        }

        // A line's own seed: the isle's, and where the line is in the draft (two structures on one isle choose apart).
        internal static int SeedOf(int isleSeed, IsletBuilder.DraftEntry e)
        {
            if (e.Seed != 0) return e.Seed; // (the design's own: the heart as it was chosen in the live tour)
            return isleSeed ^ (Mathf.RoundToInt(e.X * 10f) * 92821) ^ (Mathf.RoundToInt(e.Z * 10f) * 68917) ^ e.Prefab.GetStableHashCode();
        }

        // Where a part of the structure stands in the world, and where in the isle's own space (for its cores).
        static void Place(Transform part, Transform root, Vector3 origin, Quaternion turn, Quaternion isleRot, Vector3 islePos, out Vector3 at, out Quaternion rot, out Vector3 inIsle)
        {
            Vector3 local = root.InverseTransformPoint(part.position);
            Quaternion localRot = Quaternion.Inverse(root.rotation) * part.rotation;
            at = origin + turn * local;
            rot = turn * localRot;
            inIsle = Quaternion.Inverse(isleRot) * (at - islePos);
        }

        static ZoneSystem.ZoneLocation Find(string name)
        {
            return ZoneManager.Instance.GetZoneLocation(name);
        }

        // The server's pass, in the isle's generation (IsleWork.MakeNetworked).
        internal static int MakeNetworked(IsleDesign d, IsletBuilder.DraftEntry e, int isleSeed, Vector3 pos, Quaternion rot, bool ghost, List<GameObject> ghosts, bool cheated, int place)
        {
            ZoneSystem.ZoneLocation loc = Find(e.Prefab);
            if (loc == null || !loc.m_prefab.IsValid) { Plugin.Log.LogWarning("Isle " + d.Name + ": no structure " + e.Prefab + " in the game"); return 0; }
            loc.m_prefab.Load();
            int made = 0;
            bool damage = WearNTear.m_randomInitialDamage;
            try
            {
                GameObject asset = loc.m_prefab.Asset;
                if (asset == null) return 0;
                Location vl = asset.GetComponent<Location>();
                WearNTear.m_randomInitialDamage = vl != null && vl.m_applyRandomDamage; // (a ruin looks worn as the game's own)
                List<Transform> net = new List<Transform>(), still = new List<Transform>();
                Parts(asset, SeedOf(isleSeed, e), net, still);
                Vector3 origin = IsleWork.At(d, e, pos, rot);
                Quaternion turn = rot * e.Rot;
                foreach (Transform part in net)
                {
                    Vector3 at, inIsle;
                    Quaternion r;
                    Place(part, asset.transform, origin, turn, rot, pos, out at, out r, out inIsle);
                    if (d.InCore(inIsle.x, inIsle.z) && IsletBuilder.IsStructurePart(part.gameObject)) continue; // (the builder's: a static copy)
                    if (ghost) ZNetView.StartGhostInit();
                    GameObject go = Object.Instantiate(part.gameObject, at, r);
                    if (!go.activeSelf) go.SetActive(true);
#if IOV_DEV
                    Made.Add(go);
#endif
                    IsletBuilder.FixShadersOf(go, e.Prefab); // (some of the game's structures' materials draw pink outside their own bundle: pointed at the loaded shader)
                    ZNetView view = go.GetComponent<ZNetView>();
                    ZDO zdo = view != null ? view.GetZDO() : null;
                    if (zdo != null)
                    {
                        zdo.Set(IsleWork.Key, place);
                        if (go.GetComponent<WearNTear>() != null) zdo.Set(ZDOVars.s_preSnow, true);
                    }
                    if (ghost)
                    {
                        if (ghosts != null) ghosts.Add(go);
                        ZNetView.FinishGhostInit();
                    }
                    made++;
                }
            }
            finally
            {
                WearNTear.m_randomInitialDamage = damage;
                loc.m_prefab.Release();
            }
            return made;
        }

        // One structure's static parts for a builder, a step each (IsleBuilder): its asset held while they're made.
        internal class Work
        {
            internal ZoneSystem.ZoneLocation Loc;
            internal IsletBuilder.DraftEntry Entry;
            internal List<Transform> Steps;   // (static subtrees, then the core's pieces as static copies)
            internal int Pure;                // how many of Steps are static subtrees; the rest are core pieces
            internal int Next;
            internal bool Held, Failed, Loading;
        }

        internal static Work Begin(IsletBuilder.DraftEntry e)
        {
            ZoneSystem.ZoneLocation loc = Find(e.Prefab);
            if (loc == null || !loc.m_prefab.IsValid) { Plugin.Log.LogWarning("Isle structure " + e.Prefab + ": not in the game"); return new Work { Entry = e, Failed = true }; }
            // (no hitch: its asset comes in while the builder waits; LoadAsync holds a reference, as Load does, given back
            // by End's Release: read from SoftReferenceableAssets' AssetBundleLoader)
            loc.m_prefab.LoadAsync();
            return new Work { Loc = loc, Entry = e, Held = true };
        }

        // One step; false when this structure is done (or can't be).
        internal static bool Step(Work w, IsleDesign d, Transform isle, int isleSeed, List<GameObject> built)
        {
            if (w.Failed) return false;
            if (w.Steps == null)
            {
                w.Loading = !w.Loc.m_prefab.IsLoaded;
                if (w.Loading) return true; // (still coming in)
                GameObject asset = w.Loc.m_prefab.Asset;
                if (asset == null) { End(w); return false; }
                List<Transform> net = new List<Transform>(), still = new List<Transform>();
                Parts(asset, SeedOf(isleSeed, w.Entry), net, still);
                w.Pure = still.Count;
                Vector3 origin = IsleWork.At(d, w.Entry, isle.position, isle.rotation);
                Quaternion turn = isle.rotation * w.Entry.Rot;
                foreach (Transform part in net)
                {
                    Vector3 at, inIsle;
                    Quaternion r;
                    Place(part, asset.transform, origin, turn, isle.rotation, isle.position, out at, out r, out inIsle);
                    if (d.InCore(inIsle.x, inIsle.z) && IsletBuilder.IsStructurePart(part.gameObject)) still.Add(part);
                }
                w.Steps = still;
                w.Next = 0;
                return true;
            }
            if (w.Next >= w.Steps.Count) { End(w); return false; }
            int i = w.Next++;
            Transform p = w.Steps[i];
            GameObject root = w.Loc.m_prefab.Asset;
            if (root == null || p == null) return w.Next < w.Steps.Count;
            Vector3 o = IsleWork.At(d, w.Entry, isle.position, isle.rotation);
            Quaternion t = isle.rotation * w.Entry.Rot;
            Vector3 pAt, pIn;
            Quaternion pRot;
            Place(p, root.transform, o, t, isle.rotation, isle.position, out pAt, out pRot, out pIn);
            GameObject go = i < w.Pure ? Object.Instantiate(p.gameObject, pAt, pRot, isle) : IsletBuilder.StaticCopy(p.gameObject, pAt, pRot, isle);
            if (!go.activeSelf) go.SetActive(true);
            IsletBuilder.FixShadersOf(go, w.Entry.Prefab);
            go.transform.localScale = Vector3.Scale(go.transform.localScale, LossyIn(p, root.transform));
            built.Add(go);
#if IOV_DEV
            Made.Add(go);
#endif
            if (w.Next >= w.Steps.Count) { End(w); return false; }
            return true;
        }

        // A part's scale from the structure's own parents (a part under a scaled group keeps its size).
        static Vector3 LossyIn(Transform part, Transform root)
        {
            Vector3 s = Vector3.one;
            for (Transform t = part.parent; t != null && t != root; t = t.parent) s = Vector3.Scale(s, t.localScale);
            return s;
        }

        internal static void End(Work w)
        {
            if (w == null || !w.Held || w.Loc == null) return;
            w.Held = false;
            w.Loc.m_prefab.Release();
        }
    }
}
