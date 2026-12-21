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
        internal bool Ready;      // placed by world generation (a design still being made is placed by hand only)
        internal float Reach { get { return Radius * Mathf.Max(StretchX, StretchZ) + 8f; } } // how far its shore reaches: spacing

        // built at registration
        internal BakedGround Ground;
        internal List<IsletBuilder.DraftEntry> Networked = new List<IsletBuilder.DraftEntry>(), Static = new List<IsletBuilder.DraftEntry>();
        // the game's whole structures on it (IsleVanilla), and how its ground is shaped round them ("land" lines: HILL,
        // RIDGE, FLAT; a SHAPE line overrides the shape set here)
        internal List<IsletBuilder.DraftEntry> Vanilla = new List<IsletBuilder.DraftEntry>(), Land = new List<IsletBuilder.DraftEntry>();
        internal readonly List<IsletBuilder.DraftEntry> Worn = new List<IsletBuilder.DraftEntry>(); // (its paths and yards: "paint" lines)
        internal const int VanillaSeed = 0x5A5A3C3C;
        // (an isle built in the game and saved with iov_ada: its ground as it was there, heights over the sea every GridStep
        // metres from -GridHalf to +GridHalf, row by row along z; null for an isle shaped by its SHAPE and land lines)
        internal float[] Grid;
        internal int GridSize;
        internal float GridHalf, GridStep = 1f;

        internal float GridHeight(float x, float z)
        {
            float gx = (x + GridHalf) / GridStep, gz = (z + GridHalf) / GridStep;
            if (Grid == null || gx < 0f || gz < 0f || gx > GridSize - 1 || gz > GridSize - 1) return -1000f;
            int x0 = Mathf.Min((int)gx, GridSize - 2), z0 = Mathf.Min((int)gz, GridSize - 2);
            float tx = gx - x0, tz = gz - z0;
            float h = Mathf.Lerp(Mathf.Lerp(Grid[z0 * GridSize + x0], Grid[z0 * GridSize + x0 + 1], tx), Mathf.Lerp(Grid[(z0 + 1) * GridSize + x0], Grid[(z0 + 1) * GridSize + x0 + 1], tx), tz);
            return h < -6f ? -1000f : h; // (the deep sea round it left as the place's own)
        } // (its structures' own choices drawn apart from its other lines')
        // its cores (the draft's CORE markers): what stands in them can't be broken or taken down, the ground can't be
        // dug; building stays free (the user's, 2026-12-18). x, z in its space, and the radius.
        internal readonly List<Vector3> Cores = new List<Vector3>();

        internal bool InCore(float x, float z)
        {
            foreach (Vector3 c in Cores) if ((x - c.x) * (x - c.x) + (z - c.y) * (z - c.y) <= c.z * c.z) return true;
            return false;
        }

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
            // 1. The fishing camp (the idea list's first): a low rocky islet, a strip of sand on its south-east side where the boat
            // was beached, a cliff to the west. The fishermen left in haste: nets still hang, the hearth still smoulders, their boat
            // lies overturned on the beach with their sea chest under it; greydwarfs pick over what's left.
            Isles.Add(new IsleDesign { Tier = meadows, Number = 1, Radius = 17f, Plateau = 7.5f, Height = 2.6f, StretchX = 1.12f, StretchZ = 0.92f, CliffDeg = 200f, CoveDeg = 20f });
            // 2. The eagle pillar (the idea list's sixth): a lone, slender, sheer stone pillar out of the sea on a low reef, a
            // great nest on its top; the climb up to it, and in the nest what the birds have gathered (coins, amber).
            Isles.Add(new IsleDesign { Tier = meadows, Number = 2, Radius = 19f, Plateau = 9f, Height = 1.6f, StretchX = 1.1f, StretchZ = 0.95f, CliffDeg = 165f, CoveDeg = 340f });
            // 3.0.0's Meadows slice (KT1, Fable's plan of 2026-12-20): each isle's shape is its draft's SHAPE line, so it
            // is shaped live with the rest (iov_reload); not placed by world generation until finished (Ready).
            // 3. The lighthouse isle; 4. ruin and guards; 5. the hidden treasure (a wreck); 9. a lab, never placed: the
            // game's structures laid out on it to be seen side by side.
            Isles.Add(new IsleDesign { Tier = meadows, Number = 3, Radius = 26f, Plateau = 12f, Height = 3f });
            Isles.Add(new IsleDesign { Tier = meadows, Number = 4, Radius = 26f, Plateau = 12f, Height = 3f });
            Isles.Add(new IsleDesign { Tier = meadows, Number = 5, Radius = 26f, Plateau = 12f, Height = 3f });
            // and every other isle that has a draft (Isle_<Land>_<n>: one built in the game and saved with iov_ada), in the dll
            // and, in development, in the drafts folder; not placed by world generation until it is finished (Ready)
            List<string> ids = new List<string>();
            foreach (string res in typeof(IsletBuilder).Assembly.GetManifestResourceNames())
                if (res.StartsWith("IoV.Drafts.Isle_") && res.EndsWith(".json")) ids.Add(res.Substring("IoV.Drafts.".Length, res.Length - "IoV.Drafts.".Length - 5));
#if IOV_DEV
            if (System.IO.Directory.Exists(DevDrafts.Folder))
                foreach (string file in System.IO.Directory.GetFiles(DevDrafts.Folder, "Isle_*.json")) ids.Add(System.IO.Path.GetFileNameWithoutExtension(file));
#endif
            foreach (string id in ids)
            {
                string[] parts = id.Split('_');
                int number;
                if (parts.Length != 3 || !int.TryParse(parts[2], out number)) continue;
                IsletTier land = null;
                foreach (IsletTier t in IsletTier.All) if (t.Name == parts[1]) land = t;
                if (land == null || Isles.Exists(i => i.Tier == land && i.Number == number)) continue;
                Isles.Add(new IsleDesign { Tier = land, Number = number });
            }
            // (the shape's angles from +x towards +z, as the old islets': its cliff on the west-north-west, its bay on the
            // east-south-east; the pillar's from +z towards +x, as a compass)
            // (its pillar: the game's HeathRockPillar, 0.7, 0.55, 0.7; its walkway and nest our model fitted to it, measured in
            // the game: models/eaglepillar.py)
        }

        // The isles' own things that are prefabs (made with the items and creatures, when the game takes its networked
        // prefabs: made with the places, later, the game never knew them, and the eagle pillar's nest stood empty, tour 12):
        // what lies about to pick up, and the sea chest (after the islets' chests, before their loot multiplier).
        internal static void RegisterIsleThings()
        {
            RegisterFind("IoV_Pickable_NestCoins", "Coins", 25);
            RegisterFind("IoV_Pickable_NestAmber", "Amber", 1);
            RegisterFind("IoV_Pickable_NestAmberPearl", "AmberPearl", 1);
            RegisterFind("IoV_Pickable_Feathers", "Feathers", 3);
            RegisterOwnChest(SeaChest, "seachest", "IoV_TreasureHoard_Meadows");   // (hidden: worth more, the hoard's loot)
            RegisterOwnChest(HallChest, "hallchest", "IoV_TreasureChest_Meadows"); // (guarded, in the open: the common loot)
            // the ruin's leader (Fable's plan: "a starred chief" among the guards): a greydwarf brute with two stars, once
            IsletPrefabs.AddSpawner("Greydwarf_Elite", LeaderSpawner, 3, 3, 0f, 0f, true, 40f);
        }

        // Something the birds (or anyone) left lying, to pick up once: the item itself with its loose-item parts taken off,
        // so it looks and glints the same (the story's fragments' way, Story.RegisterStoryPickable): the eagle pillar's
        // nest's coins and amber.
        static void RegisterFind(string name, string item, int amount)
        {
            if (PrefabManager.Instance.GetPrefab(name) != null) return;
            GameObject itemPrefab = PrefabManager.Instance.GetPrefab(item);
            if (itemPrefab == null) { Plugin.Log.LogWarning("Isle find " + name + ": no " + item + " in the game"); return; }
            GameObject go = PrefabManager.Instance.CreateClonedPrefab(name, item);
            foreach (Floating floating in go.GetComponentsInChildren<Floating>(true)) Object.DestroyImmediate(floating);
            foreach (ItemDrop drop in go.GetComponentsInChildren<ItemDrop>(true)) Object.DestroyImmediate(drop);
            foreach (ZSyncTransform sync in go.GetComponentsInChildren<ZSyncTransform>(true)) Object.DestroyImmediate(sync);
            foreach (Rigidbody body in go.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(body);
            ZNetView nview = go.GetComponent<ZNetView>();
            if (nview != null) nview.m_persistent = true;
            Pickable pickable = go.AddComponent<Pickable>();
            pickable.m_itemPrefab = itemPrefab;
            pickable.m_amount = amount;
            pickable.m_dontScale = true;
            pickable.m_respawnTimeMinutes = 0f;
            pickable.m_defaultEnabled = true;
            pickable.m_useInteractAnimation = true;
            GameObject source = PrefabManager.Instance.GetPrefab("Pickable_Flint");
            Pickable vanilla = source != null ? source.GetComponent<Pickable>() : null;
            if (vanilla != null) pickable.m_pickEffector = vanilla.m_pickEffector;
            PrefabManager.Instance.AddPrefab(new CustomPrefab(go, false));
        }

        // The sea chest ("Deniz sandığı", models/seachest.py; the user's choice for the hidden treasure, 2026-12-17): the
        // game's treasure chest as the islets have it (IoV's Meadows copy: its loot, its opening) in our look, the game's
        // look and what you bumped into of it taken off, a box of ours to bump into and to look at it by. Its loot is the
        // Meadows treasure's for now: the lists are the user's choice, after the designs.
        internal const string SeaChest = "IoV_SeaChest_Meadows";
        // The hall chest ("Hol sandığı", models/hallchest.py; the user's choice for the ruins' guarded chest, 2026-12-17):
        // the same way, its roof the lid. (Its loot the Meadows treasure's too until the lists are chosen: KT5.)
        internal const string HallChest = "IoV_HallChest_Meadows";
        internal const string LeaderSpawner = "IoV_Spawner_Greydwarf_Elite_Leader";
        static void RegisterOwnChest(string name, string model, string from)
        {
            if (PrefabManager.Instance.GetPrefab(name) != null) return;
            GameObject basis = PrefabManager.Instance.GetPrefab(from);
            GameObject look = Models.Placed(model);
            if (basis == null || look == null) { Plugin.Log.LogWarning(name + ": no " + (basis == null ? from : model + " model in the bundle") + "; the isles keep the game's chest"); return; }
            GameObject go = PrefabManager.Instance.CreateClonedPrefab(name, basis);
            int layer = go.layer;
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) if (!c.isTrigger) { layer = c.gameObject.layer; break; }
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true)) if (r is MeshRenderer || r is SkinnedMeshRenderer) Object.DestroyImmediate(r);
            foreach (MeshFilter f in go.GetComponentsInChildren<MeshFilter>(true)) Object.DestroyImmediate(f);
            foreach (LODGroup lod in go.GetComponentsInChildren<LODGroup>(true)) Object.DestroyImmediate(lod);
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) if (!c.isTrigger) Object.DestroyImmediate(c);
            GameObject made = Object.Instantiate(look, go.transform, false);
            made.name = "IoV_Model_" + model;
            IsleProps.Prepare(made, model, name, layer);
            Bounds b = new Bounds();
            bool any = false;
            foreach (MeshFilter f in made.GetComponentsInChildren<MeshFilter>(true))
            {
                if (f.sharedMesh == null) continue;
                Bounds mb = f.sharedMesh.bounds;
                foreach (Vector3 corner in new[] { mb.min, mb.max, new Vector3(mb.min.x, mb.min.y, mb.max.z), new Vector3(mb.max.x, mb.max.y, mb.min.z) })
                {
                    Vector3 p = go.transform.InverseTransformPoint(f.transform.TransformPoint(corner));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                }
            }
            BoxCollider box = made.AddComponent<BoxCollider>();
            box.center = made.transform.InverseTransformPoint(go.transform.TransformPoint(b.center));
            box.size = b.size;
            IsleChestLid.Setup(go, made.transform); // (its lid on its hinge: it opens while the chest is in use)
            // (nothing to break: a chest of ours stands on a floor of static copies too, the ruin's, which the game's support
            // rules don't count; with its WearNTear it fell apart there and spilt its loot, the live tour of 2026-12-21)
            foreach (WearNTear wear in go.GetComponentsInChildren<WearNTear>(true)) Object.DestroyImmediate(wear);
            PrefabManager.Instance.AddPrefab(new CustomPrefab(go, false));
            Plugin.Debug(name + ": " + b.size.ToString("F2") + " on layer " + LayerMask.LayerToName(layer));
        }

        // How many islets a world gets, in percent of the designs' own counts (the server's; read when a world is made).
        internal static BepInEx.Configuration.ConfigEntry<int> IsletAmount;

        internal static int QuantityOf(IsleDesign d)
        {
            if (!d.Ready) return 0;
            int amount = IsletAmount != null ? IsletAmount.Value : 100;
            if (amount <= 0) return 0;
            return Mathf.Max(1, Mathf.RoundToInt(d.Count * amount / 100f));
        }

        // Every design's location: its baked ground and its builder, nothing else.
        internal static void RegisterIsles()
        {
            DefineIsles();
            if (IsletAmount == null)
                IsletAmount = Plugin.Instance.Config.Bind("1 - World generation", "IsletAmount", 100,
                    new BepInEx.Configuration.ConfigDescription("How many islets a new world gets, in percent: 100 is each design as often as it is meant to be, 0 none, 300 three times as many. Only for ocean nobody has visited yet. The server's setting.",
                        new BepInEx.Configuration.AcceptableValueRange<int>(0, 300), new ConfigurationManagerAttributes { IsAdminOnly = true }));
            foreach (IsleDesign d in Isles)
            {
                try { RegisterIsle(d, QuantityOf(d)); }
                catch (System.Exception e) { Plugin.Log.LogWarning("Isle " + d.Name + " couldn't be made: " + e); }
            }
        }

        static void RegisterIsle(IsleDesign d, int quantity)
        {
            ReadIsleDraft(d); // (first: its SHAPE and land lines shape the ground)
            root = ZoneManager.Instance.CreateLocationContainer(d.Name);
            parent = root.transform;
            GameObject ground = new GameObject("IoV_BakedGround");
            ground.transform.SetParent(root.transform, false);
            BakeIsle(d, ground);
            d.Ground = ground.GetComponent<BakedGround>();
            root.AddComponent<IsleBuilder>().Design = d.Name;
            Location location = root.AddComponent<Location>();
            location.m_applyRandomDamage = false;
            location.m_exteriorRadius = Mathf.Max(d.Reach, 28f);
            location.m_noBuild = false; // building is free on every islet (its core is kept apart: step 1)

            LocationConfig config = new LocationConfig();
            config.Biome = Heightmap.Biome.Ocean;
            config.BiomeArea = Heightmap.BiomeArea.Median;
            config.Quantity = quantity;
            config.Priotized = true;
            config.SnapToWater = true;
            config.RandomRotation = true;
            config.ClearArea = true; // (the game's own vegetation kept off it: the design is all of it; on real terrain the coast's rocks came up on its shore, the test of 2026-12-20)
            config.ExteriorRadius = Mathf.Max(d.Reach, 28f); // (the game puts a location 32 m less this from its zone's middle: 28 keeps an islet's middle within 4 m of it, so walking round it rarely crosses a zone's border)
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

        // The isle's ground: its shape (the old islets' height function, set from the design) with its land lines on it,
        // baked into the ground's grid.
        internal static void BakeIsle(IsleDesign d, GameObject on)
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
            if (d.Grid != null)
            {
                // (an isle built in the game: its own ground, as saved; its land lines on it as on any)
                try { BakedGround.Bake(on, d.GridHalf, d.Radius * 1.05f, tier.Biome, (x, z) => IsleHeight(d, x, z)); }
                finally { PlateauHeight = SmallPlateau; }
                BakeWorn(d, on.GetComponent<BakedGround>());
                return;
            }
            try { BakedGround.Bake(on, maxRadius, shoreRadius * Mathf.Max(stretchX, stretchZ) * 1.1f, tier.Biome, (x, z) => IsleHeight(d, x, z)); }
            finally { PlateauHeight = SmallPlateau; }
            BakeWorn(d, on.GetComponent<BakedGround>());
        }

        // Its worn ground: each "paint" line a spot (x, z, radius) or a path (to x2, z2), of dirt, paved or cultivate, its
        // edge broken up so it reads as trodden, not drawn.
        static void BakeWorn(IsleDesign d, BakedGround ground)
        {
            if (ground == null || d.Worn.Count == 0) return;
            Color32[] paint = new Color32[ground.heights.Length];
            foreach (DraftEntry e in d.Worn)
            {
                float radius = e.Radius > 0f ? e.Radius : 1.2f;
                Vector2 a = new Vector2(e.X, e.Z), b = float.IsNaN(e.X2) || float.IsNaN(e.Z2) ? a : new Vector2(e.X2, e.Z2), ab = b - a;
                for (int iz = 0; iz < ground.size; iz++)
                    for (int ix = 0; ix < ground.size; ix++)
                    {
                        Vector2 p = new Vector2(-ground.half + ix * ground.step, -ground.half + iz * ground.step);
                        float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
                        float dist = Vector2.Distance(p, a + ab * t);
                        if (dist > radius + 1.5f) continue;
                        float edge = (Mathf.PerlinNoise(p.x * 0.45f + 71f, p.y * 0.45f + 37f) - 0.5f) * 1.3f;
                        byte k = (byte)(255f * Mathf.Clamp01((radius + edge - dist) / 0.9f + 0.35f));
                        if (dist > radius * 0.6f + 0.4f && edge < -0.4f) k = (byte)(k / 2);
                        int i = iz * ground.size + ix;
                        if (e.Prefab == "paved") { if (k > paint[i].b) paint[i].b = k; }
                        else if (e.Prefab == "cultivate") { if (k > paint[i].g) paint[i].g = k; }
                        else if (k > paint[i].r) paint[i].r = k;
                    }
            }
            ground.paint = paint;
        }

        // Its land lines on the shape: hills and ridges (round rises, height aboveGround, footprint radius), then level
        // places (FLAT: radius, at aboveSea, eased over fade), so a level place stays level whatever rises round it.
        static float IsleHeight(IsleDesign d, float x, float z)
        {
            float h = d.Grid != null ? d.GridHeight(x, z) : Height(x, z);
            if (d.Land.Count == 0) return h;
            foreach (DraftEntry e in d.Land)
            {
                if (e.Prefab != "HILL" && e.Prefab != "RIDGE") continue;
                float dist;
                if (e.Prefab == "RIDGE" && !float.IsNaN(e.X2) && !float.IsNaN(e.Z2))
                {
                    Vector2 a = new Vector2(e.X, e.Z), b = new Vector2(e.X2, e.Z2), p = new Vector2(x, z);
                    Vector2 ab = b - a;
                    float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
                    dist = Vector2.Distance(p, a + ab * t);
                }
                else dist = Mathf.Sqrt((x - e.X) * (x - e.X) + (z - e.Z) * (z - e.Z));
                float sigma = Mathf.Max(0.5f, (e.Radius > 0f ? e.Radius : 6f) * 0.5f);
                h += e.Above * Mathf.Exp(-dist * dist / (2f * sigma * sigma));
            }
            foreach (DraftEntry e in d.Land)
            {
                if (e.Prefab != "FLAT" || float.IsNaN(e.AboveSea)) continue;
                float dist = Mathf.Sqrt((x - e.X) * (x - e.X) + (z - e.Z) * (z - e.Z));
                float w = 1f - Mathf.SmoothStep(0f, 1f, (dist - e.Radius) / Mathf.Max(0.5f, e.Fade));
                if (w > 0f) h = Mathf.Lerp(h, e.AboveSea, w);
            }
            return h;
        }

        // (development: the nearest isle's ground baked again from its draft as it is now, into the design and into the
        // loaded isle's own ground; the heightmaps under it built again)
        internal static void Rebake(IsleDesign d, IsleBuilder loaded)
        {
            GameObject temp = new GameObject("IoV_Rebake");
            temp.SetActive(false);
            try
            {
                BakeIsle(d, temp);
                BakedGround fresh = temp.GetComponent<BakedGround>();
                List<BakedGround> grounds = new List<BakedGround>();
                if (d.Ground != null) grounds.Add(d.Ground);
                if (loaded != null)
                    foreach (BakedGround g in loaded.GetComponentsInChildren<BakedGround>(true)) if (!grounds.Contains(g)) grounds.Add(g);
                foreach (BakedGround g in grounds)
                {
                    bool on = g.isActiveAndEnabled;
                    if (on) g.enabled = false;
                    g.heights = fresh.heights;
                    g.size = fresh.size;
                    g.half = fresh.half;
                    g.land = fresh.land;
                    g.paint = fresh.paint;
                    if (on) g.enabled = true;
                }
            }
            finally { Object.Destroy(temp); }
        }

        // An isle's ground saved from the game (iov_ada): its heights, and its size from where it is land (spacing, reach).
        static void ReadGround(IsleDesign d, DraftEntry e)
        {
            string[] cells = e.Text.Split(',');
            int size = Mathf.RoundToInt(Mathf.Sqrt(cells.Length));
            if (size < 3 || size * size != cells.Length) { Plugin.Log.LogWarning("Isle " + d.Name + ": its ground isn't square (" + cells.Length + " heights)"); return; }
            d.Grid = new float[cells.Length];
            for (int i = 0; i < cells.Length; i++) float.TryParse(cells[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out d.Grid[i]);
            d.GridSize = size;
            d.GridStep = e.Radius > 0f ? e.Radius : 1f; // ("radius" holds the step)
            d.GridHalf = (size - 1) * d.GridStep * 0.5f;
            float land = 0f;
            for (int iz = 0; iz < size; iz++)
                for (int ix = 0; ix < size; ix++)
                    if (d.Grid[iz * size + ix] > 0f)
                    {
                        float x = -d.GridHalf + ix * d.GridStep, z = -d.GridHalf + iz * d.GridStep;
                        land = Mathf.Max(land, Mathf.Sqrt(x * x + z * z));
                    }
            d.Radius = Mathf.Max(6f, land);
            d.StretchX = d.StretchZ = 1f;
        }

        // The draft split into what the server makes once (a prefab with a ZNetView) and what each load builds.
        internal static void ReadIsleDraft(IsleDesign d)
        {
            d.Networked.Clear();
            d.Static.Clear();
            d.Cores.Clear();
            d.Vanilla.Clear();
            d.Land.Clear();
            d.Worn.Clear();
            List<DraftEntry> draft = ReadDraft(d.DraftId);
            if (draft == null) { Plugin.Log.LogWarning("Isle " + d.Name + ": no draft " + d.DraftId); return; }
            foreach (DraftEntry e in draft)
                if (e.Kind == "marker" && e.Prefab == "CORE") d.Cores.Add(new Vector3(e.X, e.Z, e.Radius > 0f ? e.Radius : 8f));
            int unknown = 0, kept = 0;
            foreach (DraftEntry e in draft)
            {
                if (e.Kind == "vanilla") { d.Vanilla.Add(e); continue; }
                if (e.Kind == "ground" && e.Text.Length > 0) { ReadGround(d, e); continue; }
                if (e.Kind == "land")
                {
                    if (e.Prefab == "SHAPE")
                    {
                        // the design's shape from its draft (so it is shaped live, as the rest: iov_reload)
                        if (e.Radius > 0f) d.Radius = e.Radius;
                        if (!float.IsNaN(e.Plateau)) d.Plateau = e.Plateau;
                        if (!float.IsNaN(e.Height)) d.Height = e.Height;
                        d.StretchX = e.Scale.x;
                        d.StretchZ = e.Scale.z;
                        if (!float.IsNaN(e.Cliff)) d.CliffDeg = e.Cliff;
                        d.CoveDeg = e.Cove;
                        d.HillDeg = e.Hill;
                    }
                    else d.Land.Add(e);
                    continue;
                }
                if (e.Kind == "paint") { d.Worn.Add(e); continue; }
                if (e.Kind == "marker" || e.Kind == "creature" || e.Kind == "level") continue;
                if (IsleProps.Is(e.Prefab) || e.Kind == "static") { d.Static.Add(e); continue; } // (a model of ours, or one the draft says: always static)
                GameObject prefab = PrefabManager.Instance.GetPrefab(e.Prefab);
                if (prefab == null) { unknown++; continue; }
                bool networked = prefab.GetComponent<ZNetView>() != null;
                // a building piece in a core: a static copy, its scripts off (nothing to break, take down or sync); what
                // is used (a chest, a door, a fire, a pickable, a spawner) stays itself
                // (kind "real": itself even in a core: what looks as if it breaks does, 12-22)
                if (networked && e.Kind != "real" && d.InCore(e.X, e.Z) && IsStructure(prefab)) { networked = false; kept++; }
                (networked ? d.Networked : d.Static).Add(e);
            }
            if (unknown > 0) Plugin.Log.LogWarning("Isle " + d.Name + ": " + unknown + " draft entries name no prefab the game knows");
            if (d.Cores.Count > 0) Plugin.Debug("Isle " + d.Name + ": " + d.Cores.Count + " cores, " + kept + " pieces in them kept as static copies");
        }

        internal static bool IsStructurePart(GameObject go) { return IsStructure(go); }

        // A building piece and nothing more (no container, door, fire, bed, station, sign, portal...).
        static bool IsStructure(GameObject prefab)
        {
            if (prefab.GetComponent<WearNTear>() == null && prefab.GetComponent<Piece>() == null) return false;
            return prefab.GetComponentInChildren<Container>(true) == null && prefab.GetComponentInChildren<Door>(true) == null && prefab.GetComponentInChildren<Fireplace>(true) == null &&
                prefab.GetComponentInChildren<Bed>(true) == null && prefab.GetComponentInChildren<CraftingStation>(true) == null && prefab.GetComponentInChildren<Sign>(true) == null &&
                prefab.GetComponentInChildren<TeleportWorld>(true) == null && prefab.GetComponentInChildren<ItemStand>(true) == null && prefab.GetComponentInChildren<Pickable>(true) == null &&
                prefab.GetComponentInChildren<CreatureSpawner>(true) == null && prefab.GetComponentInChildren<Smelter>(true) == null && prefab.GetComponentInChildren<CookingStation>(true) == null &&
                prefab.GetComponentInChildren<Fermenter>(true) == null && prefab.GetComponentInChildren<Beehive>(true) == null && prefab.GetComponentInChildren<IsletBeacon>(true) == null;
        }

        // A static copy of one of the game's things: made under a parent that is off (so none of its scripts wake),
        // stripped, then put in place.
        static Transform asleep;
        internal static GameObject StaticCopy(GameObject prefab, Vector3 at, Quaternion turn, Transform under)
        {
            if (asleep == null)
            {
                GameObject holder = new GameObject("IoV_IsleAsleep");
                holder.SetActive(false);
                Object.DontDestroyOnLoad(holder);
                asleep = holder.transform;
            }
            GameObject go = Object.Instantiate(prefab, at, turn, asleep);
            go.name = prefab.name;
            Strip(go);
            go.transform.SetParent(under, true);
            return go;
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
        // (a design dressed more than once: one of its dressings, by the seed, the rest of its lines with it; a draft with
        // none draws nothing for it, so the old drafts' choices stay as they were)
        internal static int ForcedVariant; // (development: the live tour's "variant", to look at each)
        internal static List<IsletBuilder.DraftEntry> Chosen(List<IsletBuilder.DraftEntry> entries, int seed)
        {
            System.Random r = new System.Random(seed);
            int variants = 0;
            foreach (IsletBuilder.DraftEntry e in entries) variants = Mathf.Max(variants, e.Variant);
            int variant = variants > 0 ? (ForcedVariant > 0 ? Mathf.Min(ForcedVariant, variants) : 1 + r.Next(variants)) : 0;
            if (variants > 0) entries = entries.FindAll(e => e.Variant == 0 || e.Variant == variant);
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
            p.y = float.IsNaN(e.AboveSea) ? pos.y + d.GroundAt(e.X, e.Z) + e.Above : pos.y + e.AboveSea; // (the location's height is the sea's)
            return p;
        }

        // Where a thing stands and how it is turned: with "fit" it lies on the ground as the ground lies there (a log, a bench,
        // a wood pile on a slope: level, one end of it hung in the air, the user's visit of 2026-12-22).
        internal static void Stand(IsleDesign d, IsletBuilder.DraftEntry e, Vector3 pos, Quaternion rot, out Vector3 at, out Quaternion turn)
        {
            at = At(d, e, pos, rot);
            turn = rot * e.Rot;
            if (e.Fit <= 0f || !float.IsNaN(e.AboveSea)) return;
            Vector3 side = e.Rot * Vector3.right, ahead = e.Rot * Vector3.forward;
            float a = d.GroundAt(e.X + side.x * e.Fit, e.Z + side.z * e.Fit), b = d.GroundAt(e.X - side.x * e.Fit, e.Z - side.z * e.Fit);
            float c = d.GroundAt(e.X + ahead.x * e.Fit, e.Z + ahead.z * e.Fit), f = d.GroundAt(e.X - ahead.x * e.Fit, e.Z - ahead.z * e.Fit);
            Vector3 along = side * (2f * e.Fit) + Vector3.up * (a - b), across = ahead * (2f * e.Fit) + Vector3.up * (c - f);
            Vector3 up = Vector3.Cross(across, along).normalized;
            if (up.y < 0f) up = -up;
            at.y = pos.y + (a + b + c + f) * 0.25f + e.Above;
            turn = rot * Quaternion.FromToRotation(Vector3.up, up) * e.Rot;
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
                    Vector3 at;
                    Quaternion turn;
                    Stand(d, e, pos, rot, out at, out turn);
                    GameObject go = Object.Instantiate(prefab, at, turn);
                    ZNetView view = go.GetComponent<ZNetView>();
                    ZDO zdo = view != null ? view.GetZDO() : null;
                    if (zdo != null)
                    {
                        zdo.Set(Key, place);
                        if (go.GetComponent<WearNTear>() != null) zdo.Set(ZDOVars.s_preSnow, true);
                        if (e.Fuel >= 0f && go.GetComponent<Fireplace>() != null) zdo.Set(ZDOVars.s_fuel, e.Fuel);
                        if (e.Scale != Vector3.one && view.m_syncInitialScale) view.SetLocalScale(Vector3.Scale(go.transform.localScale, e.Scale)); // (a tree's size, kept as the game keeps its own)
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
            foreach (IsletBuilder.DraftEntry e in Chosen(d.Vanilla, seed ^ IsleDesign.VanillaSeed))
                made += IsleVanilla.MakeNetworked(d, e, seed, pos, rot, ghost, ghosts, cheated, place);
            Plugin.Debug("Isle " + d.Name + " at " + pos.ToString("F0") + (ghost ? " (ghost)" : "") + ": " + made + " networked things made");
            return made;
        }
    }

    // On the location's instance (each load, each peer): its cores registered (no digging there), its static things
    // built a few at a time (IsleQueue).
    class IsleBuilder : MonoBehaviour
    {
        public string Design;
        internal readonly List<GameObject> Built = new List<GameObject>();
        internal IsleDesign design;
        List<IsletBuilder.DraftEntry> todo, structures;
        int next, nextStructure, seed;
        IsleVanilla.Work work;

        void Start()
        {
            design = IsletBuilder.IsleNamed(Design);
            if (design == null) return;
            IsleCores.Add(this);
            if (design.Static.Count == 0 && design.Vanilla.Count == 0) return;
            seed = 0;
            LocationProxy proxy = GetComponentInParent<LocationProxy>();
            ZNetView view = proxy != null ? proxy.GetComponent<ZNetView>() : null;
            if (view != null && view.GetZDO() != null) seed = view.GetZDO().GetInt(ZDOVars.s_seed, 0);
            todo = IsleWork.Chosen(design.Static, seed);
            structures = IsleWork.Chosen(design.Vanilla, seed ^ IsleDesign.VanillaSeed);
            next = 0;
            nextStructure = 0;
            IsleQueue.Add(this);
        }

        // One static thing; false when there are none left.
        internal bool Loading { get { return work != null && work.Loading; } }

        internal bool Step()
        {
            if (design == null || todo == null) return false;
            if (next >= todo.Count) return StepStructure();
            IsletBuilder.DraftEntry e = todo[next++];
            GameObject prefab = IsleProps.Is(e.Prefab) ? IsleProps.Get(e.Prefab) : PrefabManager.Instance.GetPrefab(e.Prefab);
            if (prefab != null)
            {
                Transform t = transform;
                Vector3 at;
                Quaternion turn;
                IsleWork.Stand(design, e, t.position, t.rotation, out at, out turn);
                GameObject go = prefab.GetComponent<ZNetView>() != null ? IsletBuilder.StaticCopy(prefab, at, turn, t) : Object.Instantiate(prefab, at, turn, t);
                if (e.Scale != Vector3.one) go.transform.localScale = Vector3.Scale(go.transform.localScale, e.Scale);
                Built.Add(go);
            }
            return next < todo.Count || (structures != null && nextStructure < structures.Count);
        }

        // The game's whole structures on it, after its own things: one step each (or a wait while one's asset loads).
        bool StepStructure()
        {
            while (structures != null && nextStructure < structures.Count)
            {
                if (work == null) work = IsleVanilla.Begin(structures[nextStructure]);
                if (IsleVanilla.Step(work, design, transform, seed, Built)) return true;
                work = null;
                nextStructure++;
            }
            return false;
        }

        // (dev's iov_reload: everything built taken away and built again from the design as it is now)
        internal void Rebuild()
        {
            foreach (GameObject go in Built) if (go != null) Object.Destroy(go);
            Built.Clear();
            IsleVanilla.End(work);
            work = null;
            IsleCores.Remove(this);
            Start();
        }

        void OnDestroy()
        {
            IsleVanilla.End(work); // (an isle gone while a structure was coming in: its asset let go)
            work = null;
            IsleQueue.Remove(this);
            IsleCores.Remove(this);
        }
    }

    // The cores of the islets loaded here, in the world: no digging in them (the pickaxe's and any blow's dig, the
    // hoe's and the cultivator's work), building free (tools-research.md 6c: the game's own no-build check also stops
    // building, which we don't want).
    static class IsleCores
    {
        static readonly List<IsleBuilder> loaded = new List<IsleBuilder>();

        internal static void Add(IsleBuilder b) { if (b.design != null && b.design.Cores.Count > 0 && !loaded.Contains(b)) loaded.Add(b); }
        internal static void Remove(IsleBuilder b) { loaded.Remove(b); }

        internal static bool Inside(Vector3 p)
        {
            for (int i = loaded.Count - 1; i >= 0; i--)
            {
                IsleBuilder b = loaded[i];
                if (b == null) { loaded.RemoveAt(i); continue; }
                Vector3 local = Quaternion.Inverse(b.transform.rotation) * (p - b.transform.position);
                if (b.design.InCore(local.x, local.z)) return true;
            }
            return false;
        }

        [HarmonyPatch(typeof(Attack), "SpawnOnHitTerrain")]
        static class NoDig
        {
            static bool Prefix(Vector3 hitPoint, ref GameObject __result)
            {
                if (loaded.Count == 0 || !Inside(hitPoint)) return true;
                __result = null;
                return false;
            }
        }

        static readonly System.Reflection.FieldInfo ghostOf = AccessTools.Field(typeof(Player), "m_placementGhost"); // (the old compiler has no ref returns)
        static readonly System.Reflection.FieldInfo statusOf = AccessTools.Field(typeof(Player), "m_placementStatus");

        [HarmonyPatch(typeof(Player), "UpdatePlacementGhost")]
        static class NoHoe
        {
            static void Postfix(Player __instance)
            {
                if (loaded.Count == 0) return;
                GameObject ghost = ghostOf != null ? ghostOf.GetValue(__instance) as GameObject : null;
                if (ghost == null || ghost.GetComponentInChildren<TerrainOp>(true) == null) return;
                if (statusOf != null && Inside(ghost.transform.position)) statusOf.SetValue(__instance, Player.PlacementStatus.NoBuildZone);
            }
        }
    }

    // Things of our own for the isles, from our models (the game has no fishing net): made once from the bundle, kept
    // asleep, copied by the builders as static things. Their parts drawn in their model's painted picture if it has one
    // (models/_paint.py), else in the plain colours their model gives them; a part named Col or Col_* is what you bump
    // into (a box), never drawn; a part named *_col is bumped into as its own mesh, never drawn; a part named *_hit is drawn and bumped into as it is (its own mesh: the boat's hull, open
    // underneath, so the chest under it can be reached).
    static class IsleProps
    {
        static readonly Dictionary<string, string> models = new Dictionary<string, string>
        {
            { "IoV_Prop_FishNet", "fishnet" },
            { "IoV_Prop_Rowboat", "rowboat" },     // (overturned, propped on a log, an oar by it: the sea chest goes under its raised side)
            { "IoV_Prop_FishRack", "fishrack" },
            { "IoV_Prop_EaglePillar", "eaglepillar" },
            { "IoV_Prop_EggBasket", "eggbasket" },    // (the egg-gatherers' basket of the eagle's eggs)
            { "IoV_Prop_RopeCoil", "ropecoil" }, // (the eagle pillar's walkway and nest, fitted to its rock: placed at its axis, at the sea)
        };
        static readonly Dictionary<string, GameObject> made = new Dictionary<string, GameObject>();
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static Transform asleep;

        internal static bool Is(string name) { return name != null && models.ContainsKey(name); }

        // A part named Wood*: the game's own wood (wood_pole2's material) with our wood picture (the lighthouse's
        // timbers'), 2 m to it, tiled, its own flatness for the game's bumps; tinted by the part's colour against the
        // planks' (models/eaglepillar.py: its wood unwrapped in metres). Null if the game's wood can't be had.
        static Material woodBase;
        static Material Wood(string model, string part, Models.Look look)
        {
            if (woodBase == null)
            {
                GameObject piece = PrefabManager.Instance.GetPrefab("wood_pole2");
                Material from = null;
                if (piece != null)
                    foreach (MeshRenderer pr in piece.GetComponentsInChildren<MeshRenderer>(true))
                        if (pr.sharedMaterial != null && pr.sharedMaterial.mainTexture != null && !pr.name.ToLowerInvariant().Contains("snow")) { from = pr.sharedMaterial; break; }
                if (from == null) { Plugin.Log.LogWarning("Isle props: no wood material on wood_pole2; plain colours"); return null; }
                woodBase = new Material(from);
                woodBase.name = "IoV_IsleWood";
                Texture2D own = Models.Texture("lighthouse_wood_tex");
                if (own != null)
                {
                    woodBase.mainTexture = own;
                    woodBase.mainTextureScale = new Vector2(0.5f, 0.5f);
                    woodBase.mainTextureOffset = Vector2.zero;
                    if (woodBase.HasProperty("_BumpMap")) woodBase.SetTexture("_BumpMap", Texture2D.normalTexture);
                    woodBase.DisableKeyword("_NORMALMAP");
                    woodBase.DisableKeyword("_PARALLAXMAP");
                }
                if (woodBase.HasProperty("_Cutoff")) woodBase.SetFloat("_Cutoff", 0f);
                woodBase.DisableKeyword("_ALPHATEST_ON");
            }
            Material m = new Material(woodBase);
            m.name = "IoV_" + model + "_" + part;
            Color tint = new Color(Mathf.Clamp(look.Colour.r / 0.47f, 0.5f, 1.3f), Mathf.Clamp(look.Colour.g / 0.37f, 0.5f, 1.3f), Mathf.Clamp(look.Colour.b / 0.26f, 0.5f, 1.3f));
            if (m.HasProperty("_Color")) m.SetColor("_Color", m.GetColor("_Color") * tint);
            return m;
        }

        // A model's parts made ready (as for the isles' props, above): their materials, what stops you, every part on
        // the layer given. The sea chest's look on the game's chest too.
        internal static void Prepare(GameObject go, string model, string name, int layer)
        {
            Dictionary<string, Models.Look> looks = Models.LooksOf(model);
            Texture2D painted = Models.Texture(model + "_tex");
            foreach (MeshRenderer r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                string part = r.gameObject.name;
                MeshFilter filter = r.GetComponent<MeshFilter>();
                if (part.EndsWith("Mark") && filter != null && filter.sharedMesh != null)
                {
                    // (a place the game needs, never drawn: the eagle pillar's nest; an empty there, by its name)
                    Vector3 at = go.transform.InverseTransformPoint(r.transform.TransformPoint(filter.sharedMesh.bounds.center));
                    GameObject mark = new GameObject(part);
                    mark.transform.SetParent(go.transform, false);
                    mark.transform.localPosition = at;
                    Object.DestroyImmediate(r.gameObject);
                    continue;
                }
                if (part.EndsWith("_col") && filter != null && filter.sharedMesh != null)
                {
                    // (a shape you walk on or bump into as it is, never drawn: the eagle pillar's walkway, its railing)
                    if (!filter.sharedMesh.isReadable) Plugin.Log.LogWarning("Isle prop " + name + ": its part " + part + " is not readable; nothing stops you at it");
                    r.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                    Object.DestroyImmediate(r);
                    Object.DestroyImmediate(filter);
                    continue;
                }
                if (part == "Col" || part.StartsWith("Col_"))
                {
                    if (filter != null && filter.sharedMesh != null)
                    {
                        BoxCollider box = r.gameObject.AddComponent<BoxCollider>();
                        box.center = filter.sharedMesh.bounds.center;
                        box.size = filter.sharedMesh.bounds.size;
                    }
                    Object.DestroyImmediate(r);
                    if (filter != null) Object.DestroyImmediate(filter);
                    continue;
                }
                string key = model + "/" + part;
                Material m;
                if (!materials.TryGetValue(key, out m))
                {
                    Models.Look look;
                    if (!looks.TryGetValue(part, out look)) { look.Colour = new Color(0.5f, 0.45f, 0.4f); look.Gloss = 0.05f; }
                    m = part.StartsWith("Wood") ? Wood(model, part, look) : null;
                    if (m != null) { materials[key] = m; r.sharedMaterial = m; continue; }
                    m = Models.PlainMaterial("IoV_" + model + "_" + part, look);
                    if (painted != null)
                    {
                        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", painted);
                        if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
                    }
                    materials[key] = m;
                }
                if (part.EndsWith("_hit") && filter != null && filter.sharedMesh != null && r.GetComponent<Collider>() == null)
                {
                    // (the game makes no collider of an unreadable mesh, and says nothing: models/unity/IoVBuild.cs keeps
                    // these readable; told here if one isn't, the rowboat's hull was passed through unnoticed)
                    if (!filter.sharedMesh.isReadable) Plugin.Log.LogWarning("Isle prop " + name + ": its part " + part + " is not readable; nothing stops you at it");
                    r.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                }
                r.sharedMaterial = m;
            }
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }

        internal static GameObject Get(string name)
        {
            GameObject go;
            if (made.TryGetValue(name, out go)) return go;
            made[name] = null;
            string model = models[name];
            GameObject source = Models.Placed(model);
            if (source == null) { Plugin.Log.LogWarning("Isle prop " + name + ": no model " + model + " in the bundle"); return null; }
            if (asleep == null)
            {
                GameObject holder = new GameObject("IoV_IsleProps");
                holder.SetActive(false);
                Object.DontDestroyOnLoad(holder);
                asleep = holder.transform;
            }
            go = Object.Instantiate(source, asleep, false);
            go.name = name;
            Prepare(go, model, name, LayerMask.NameToLayer("static_solid"));
            Transform nest = go.transform.Find("NestMark");
            if (nest != null) go.AddComponent<IsleEagleEye>().Nest = nest.localPosition;
            made[name] = go;
            return go;
        }
    }
    // The eagle's eye (the user's choice, 2026-12-20): who comes into the eagle pillar's nest sees far over the sea from
    // up there: their map's fog lifts 500 m round it, and they're told so. Each player for themselves (the map is
    // theirs); once a visit. On the pillar's walkway-and-nest prop, its nest at Nest (the model's NestMark).
    class IsleEagleEye : MonoBehaviour
    {
        internal Vector3 Nest;
        const float Radius = 500f;
        static readonly System.Reflection.MethodInfo explore = AccessTools.Method(typeof(Minimap), "Explore", new[] { typeof(Vector3), typeof(float) });
        float next;
        bool inside;

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + 0.5f;
            Player me = Player.m_localPlayer;
            if (me == null || Minimap.instance == null) return;
            Vector3 n = transform.TransformPoint(Nest), p = me.transform.position;
            bool now = Utils.DistanceXZ(p, n) < 2.2f && p.y > n.y - 0.7f && p.y < n.y + 3f;
            if (now && !inside)
            {
                if (explore != null) explore.Invoke(Minimap.instance, new object[] { n, Radius });
                me.Message(MessageHud.MessageType.Center, "$iov_eagle_eye");
                Plugin.Debug("The eagle's eye: the map round " + n.ToString("F0") + " opened, " + Radius + " m");
            }
            inside = now;
        }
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
            int idle = 0; // (builders in a row only waiting for a structure's asset: passed over, not spun on)
            while (waiting.Count > 0 && idle < waiting.Count && watch.Elapsed.TotalMilliseconds < BudgetMs)
            {
                IsleBuilder b = waiting[0];
                if (b == null || !b.Step()) { waiting.RemoveAt(0); idle = 0; continue; }
                if (b.Loading) { waiting.RemoveAt(0); waiting.Add(b); idle++; }
                else idle = 0;
            }
        }
    }
}
