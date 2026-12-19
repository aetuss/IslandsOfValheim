using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace IslandsOfValheim
{
    // 3.0.0's islets ("isles"): one design each, of its own size, on the game's own terrain (BakedGround), built lazily
    // (vhm\plans\lazy-islet-build-research.md, the IL research of 2026-12-20):
    // - The registered location holds only its ground's heights and a builder: no content. (The old islets held
    //   everything from the start, about 400 MB, and the game cloned all of it again each time one loaded: the
    //   stutter a player reported, 2026-12-19.)
    // - Its networked things (trees, rocks, pickables, chests, pieces, the lighthouse) are made once, by the server, as
    //   the game makes a location's: in ZoneSystem.SpawnLocation's Full or Ghost pass (IsleSpawn), all in that frame,
    //   so nothing is ever half made or made twice.
    // - Its static things (no ZNetView) are built each time it loads, on each peer, a few at a time within one budget
    //   a frame shared by every islet loading (IsleQueue), by the builder on the location's own instance.
    // Placement is exact: every draft entry goes at its x, z (in the islet's space) and its height above the islet's
    // own ground there (the baked heights), as iov_capture writes it, with no settling.
    class IsleDesign
    {
        internal IsletTier Tier;
        internal int Number;
        internal string Name { get { return "IoV_Isle_" + Tier.Name + "_" + Number; } }
        internal string DraftId { get { return "Isle_" + Tier.Name + "_" + Number; } }
        // its shape (as the old islets' variants: IsletBuilder.Height)
        internal float Radius = 20f, Plateau = 9.5f, Height = 3f, StretchX = 1f, StretchZ = 1f, CliffDeg = 200f, CoveDeg = float.NaN, HillDeg = float.NaN;
        internal int Count = 1;   // islets of it in a world at 100% (before the amount setting)
        internal float Reach { get { return Radius * Mathf.Max(StretchX, StretchZ) + 8f; } } // how far its shore reaches: spacing

        // built at registration
        internal BakedGround Ground;
        internal List<IsletBuilder.DraftEntry> Networked = new List<IsletBuilder.DraftEntry>(), Static = new List<IsletBuilder.DraftEntry>();

        // The islet's ground over the sea at a point in its own space (the baked heights), 0 off its grid.
        internal float GroundAt(float x, float z)
        {
            float h = Ground != null ? Ground.Sample(x, z) : float.NaN;
            return float.IsNaN(h) ? 0f : h;
        }
    }

    static partial class IsletBuilder
    {
        internal const string IsleGroup = "IoV_Isles";
        internal static readonly List<IsleDesign> Isles = new List<IsleDesign>();
        static readonly Dictionary<string, IsleDesign> islesByName = new Dictionary<string, IsleDesign>();

        internal static IsleDesign IsleNamed(string name)
        {
            IsleDesign d;
            return name != null && islesByName.TryGetValue(name, out d) ? d : null;
        }

        // The designs (the Meadows pilot first; the rest of the lands follow it).
        static void DefineIsles()
        {
            if (Isles.Count > 0) return;
            IsletTier meadows = null;
            foreach (IsletTier t in IsletTier.All) if (t.Name == "Meadows") meadows = t;
            if (meadows == null) return;
            Isles.Add(new IsleDesign { Tier = meadows, Number = 1, Radius = 20f, Plateau = 9.5f, Height = 3f, CliffDeg = 206f });
        }

        // Every design's location: its baked ground and its builder, nothing else. Quantity 0 while the pilot is
        // only placed by hand (TerrainIsletTest.Place, iov_goto); the amount setting comes with the system's step 1.
        internal static void RegisterIsles()
        {
            DefineIsles();
            foreach (IsleDesign d in Isles)
            {
                try { RegisterIsle(d, 0); }
                catch (System.Exception e) { Plugin.Log.LogWarning("Isle " + d.Name + " couldn't be made: " + e); }
            }
        }

        static void RegisterIsle(IsleDesign d, int quantity)
        {
            tier = d.Tier;
            locationName = d.Name;
            SetVariant(0);
            seed = tier.Seed + 7000f + d.Number * 53f;
            stretchX = d.StretchX;
            stretchZ = d.StretchZ;
            cliffDeg = d.CliffDeg;
            coveDeg = d.CoveDeg;
            hillDeg = d.HillDeg;
            plateauRadius = d.Plateau;
            shoreRadius = d.Radius;
            maxRadius = shoreRadius * Mathf.Max(stretchX, stretchZ) + 26f;
            PlateauHeight = d.Height;
            root = ZoneManager.Instance.CreateLocationContainer(d.Name);
            parent = root.transform;
            try
            {
                GameObject ground = new GameObject("IoV_BakedGround");
                ground.transform.SetParent(root.transform, false);
                BakedGround.Bake(ground, maxRadius, shoreRadius * Mathf.Max(stretchX, stretchZ) * 1.1f, tier.Biome, Height);
                d.Ground = ground.GetComponent<BakedGround>();
            }
            finally { PlateauHeight = SmallPlateau; }

            ReadIsleDraft(d);
            root.AddComponent<IsleBuilder>().Design = d.Name;
            Location location = root.AddComponent<Location>();
            location.m_applyRandomDamage = false;
            location.m_exteriorRadius = d.Reach;
            location.m_noBuild = false; // building is free on every islet (its core is kept apart: step 1)

            LocationConfig config = new LocationConfig();
            config.Biome = Heightmap.Biome.Ocean;
            config.BiomeArea = Heightmap.BiomeArea.Median;
            config.Quantity = quantity;
            config.Priotized = true;
            config.SnapToWater = true;
            config.RandomRotation = true;
            config.ClearArea = false;
            config.ExteriorRadius = d.Reach;
            config.MinAltitude = -1000f;
            config.MaxAltitude = -6f;
            config.MinTerrainDelta = 0f;
            config.MaxTerrainDelta = 1000f;
            config.MinDistance = tier.MinDistance;
            config.MaxDistance = tier.MaxDistance;
            config.Group = IsleGroup;
            config.MinDistanceFromSimilar = 300f;
            IsletFar.Mark(root); // (its ground loads from afar with its trees)
            islesByName[d.Name] = d;
            ZoneManager.Instance.AddCustomLocation(new CustomLocation(root, false, config));
            Plugin.Log.LogInfo("Registered isle " + d.Name + " (quantity " + quantity + ", reach " + d.Reach.ToString("F0") + " m; " + d.Networked.Count + " networked and " + d.Static.Count + " static draft entries)");
        }

        // The draft split into what the server makes once (a prefab with a ZNetView) and what each load builds.
        internal static void ReadIsleDraft(IsleDesign d)
        {
            d.Networked.Clear();
            d.Static.Clear();
            List<DraftEntry> draft = ReadDraft(d.DraftId);
            if (draft == null) { Plugin.Log.LogWarning("Isle " + d.Name + ": no draft " + d.DraftId); return; }
            int unknown = 0;
            foreach (DraftEntry e in draft)
            {
                if (e.Kind == "marker" || e.Kind == "paint" || e.Kind == "creature" || e.Kind == "level") continue; // (markers: step 2)
                GameObject prefab = PrefabManager.Instance.GetPrefab(e.Prefab);
                if (prefab == null) { unknown++; continue; }
                (prefab.GetComponent<ZNetView>() != null ? d.Networked : d.Static).Add(e);
            }
            if (unknown > 0) Plugin.Log.LogWarning("Isle " + d.Name + ": " + unknown + " draft entries name no prefab the game knows");
        }
    }

    // The networked things, once, by the server, in the location's own spawn (Full, or Ghost for a zone a remote peer
    // made the server build): placed the game's way, each ZDO marked with the islet it belongs to (IsleWork.Key).
    [HarmonyPatch(typeof(ZoneSystem), "SpawnLocation")]
    static class IsleSpawn
    {
        static void Postfix(ZoneSystem.ZoneLocation location, int seed, Vector3 pos, Quaternion rot, ZoneSystem.SpawnMode mode, List<GameObject> spawnedGhostObjects, bool cheated)
        {
            if (mode == ZoneSystem.SpawnMode.Client || location == null) return;
            IsleDesign d = IsletBuilder.IsleNamed(location.m_prefabName);
            if (d == null) return;
            try { IsleWork.MakeNetworked(d, seed, pos, rot, mode == ZoneSystem.SpawnMode.Ghost, spawnedGhostObjects, cheated); }
            catch (System.Exception e) { Plugin.Log.LogError("Isle " + d.Name + ": its things couldn't be made: " + e); }
        }
    }

    static class IsleWork
    {
        internal const string Key = "IoV_Isle"; // on each networked thing's ZDO: which islet (Place) it belongs to

        // An islet's mark: its place, rounded (the same on every peer, for iov_reload to find its things).
        internal static int Place(Vector3 pos) { return (Mathf.RoundToInt(pos.x) * 73856093) ^ (Mathf.RoundToInt(pos.z) * 19349663); }

        // Which entries this islet has: its optional ones (chance) and one of each group, from the islet's seed (the
        // same answer on every peer and every load).
        internal static List<IsletBuilder.DraftEntry> Chosen(List<IsletBuilder.DraftEntry> entries, int seed)
        {
            System.Random r = new System.Random(seed);
            Dictionary<string, List<IsletBuilder.DraftEntry>> groups = new Dictionary<string, List<IsletBuilder.DraftEntry>>();
            List<IsletBuilder.DraftEntry> chosen = new List<IsletBuilder.DraftEntry>();
            foreach (IsletBuilder.DraftEntry e in entries)
            {
                if (e.Group != "")
                {
                    List<IsletBuilder.DraftEntry> g;
                    if (!groups.TryGetValue(e.Group, out g)) groups[e.Group] = g = new List<IsletBuilder.DraftEntry>();
                    g.Add(e);
                    continue;
                }
                if (e.Chance < 1f && r.NextDouble() >= e.Chance) continue;
                chosen.Add(e);
            }
            List<string> names = new List<string>(groups.Keys);
            names.Sort(System.StringComparer.Ordinal);
            foreach (string n in names) chosen.Add(groups[n][r.Next(groups[n].Count)]);
            return chosen;
        }

        // Its place and turn in the world: x, z in the islet's space, its height above the islet's ground there.
        internal static Vector3 At(IsleDesign d, IsletBuilder.DraftEntry e, Vector3 pos, Quaternion rot)
        {
            Vector3 p = pos + rot * new Vector3(e.X, 0f, e.Z);
            p.y = pos.y + d.GroundAt(e.X, e.Z) + e.Above;
            return p;
        }

        internal static int MakeNetworked(IsleDesign d, int seed, Vector3 pos, Quaternion rot, bool ghost, List<GameObject> ghosts, bool cheated)
        {
            int made = 0, place = Place(pos);
            bool damage = WearNTear.m_randomInitialDamage;
            WearNTear.m_randomInitialDamage = false;
            try
            {
                foreach (IsletBuilder.DraftEntry e in Chosen(d.Networked, seed))
                {
                    GameObject prefab = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(e.Prefab) : null;
                    if (prefab == null) continue;
                    if (ghost) ZNetView.StartGhostInit();
                    GameObject go = Object.Instantiate(prefab, At(d, e, pos, rot), rot * e.Rot);
                    ZNetView view = go.GetComponent<ZNetView>();
                    ZDO zdo = view != null ? view.GetZDO() : null;
                    if (zdo != null)
                    {
                        zdo.Set(Key, place);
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
            finally { WearNTear.m_randomInitialDamage = damage; }
            Plugin.Debug("Isle " + d.Name + " at " + pos.ToString("F0") + (ghost ? " (ghost)" : "") + ": " + made + " networked things made");
            return made;
        }
    }

    // On the location's instance (each load, each peer): its static things, a few at a time (IsleQueue).
    class IsleBuilder : MonoBehaviour
    {
        public string Design;
        internal readonly List<GameObject> Built = new List<GameObject>();
        IsleDesign design;
        List<IsletBuilder.DraftEntry> todo;
        int next;

        void Start()
        {
            design = IsletBuilder.IsleNamed(Design);
            if (design == null || design.Static.Count == 0) return;
            int seed = 0;
            LocationProxy proxy = GetComponentInParent<LocationProxy>();
            ZNetView view = proxy != null ? proxy.GetComponent<ZNetView>() : null;
            if (view != null && view.GetZDO() != null) seed = view.GetZDO().GetInt(ZDOVars.s_seed, 0);
            todo = IsleWork.Chosen(design.Static, seed);
            next = 0;
            IsleQueue.Add(this);
        }

        // One static thing; false when there are none left.
        internal bool Step()
        {
            if (design == null || todo == null || next >= todo.Count) return false;
            IsletBuilder.DraftEntry e = todo[next++];
            GameObject prefab = PrefabManager.Instance.GetPrefab(e.Prefab);
            if (prefab != null)
            {
                Transform t = transform;
                GameObject go = Object.Instantiate(prefab, IsleWork.At(design, e, t.position, t.rotation), t.rotation * e.Rot, t);
                if (e.Scale != Vector3.one) go.transform.localScale = e.Scale;
                Built.Add(go);
            }
            return next < todo.Count;
        }

        // (dev's iov_reload: everything built taken away and built again from the design as it is now)
        internal void Rebuild()
        {
            foreach (GameObject go in Built) if (go != null) Object.Destroy(go);
            Built.Clear();
            Start();
        }

        void OnDestroy() { IsleQueue.Remove(this); }
    }

    // One budget a frame for every islet's static things (a fast ship loads several at once).
    class IsleQueue : MonoBehaviour
    {
        internal static float BudgetMs = 2.5f;
        static IsleQueue runner;
        static readonly List<IsleBuilder> waiting = new List<IsleBuilder>();
        readonly System.Diagnostics.Stopwatch watch = new System.Diagnostics.Stopwatch();

        internal static void Add(IsleBuilder b)
        {
            if (!waiting.Contains(b)) waiting.Add(b);
            if (runner == null && Plugin.Instance != null) runner = Plugin.Instance.gameObject.AddComponent<IsleQueue>();
        }

        internal static void Remove(IsleBuilder b) { waiting.Remove(b); }

        void Update()
        {
            if (waiting.Count == 0) return;
            watch.Reset();
            watch.Start();
            while (waiting.Count > 0 && watch.Elapsed.TotalMilliseconds < BudgetMs)
            {
                IsleBuilder b = waiting[0];
                if (b == null || !b.Step()) waiting.RemoveAt(0);
            }
        }
    }
}
