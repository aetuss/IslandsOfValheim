using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using Jotunn.Configs;
using Jotunn.Managers;
using Jotunn.Utils;

// Thunderstore asks mods made with AI to say so here and in the README.
[assembly: System.Reflection.AssemblyMetadata("AI_Assisted_Creation", "This assembly was fully created with the assistance of Generative AI: the code was written by Claude (Anthropic) through Claude Code.")]
[assembly: System.Reflection.AssemblyMetadata("AI_Model_Vendor", "Anthropic")]

namespace IslandsOfValheim
{
    [BepInPlugin(Guid, ModName, Version)]
    [BepInDependency("com.jotunn.jotunn")]
    [NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.Patch)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "IslandsOfValheim";
        public const string ModName = "IslandsOfValheim";
        public const string Version = "2.4.2";

        internal static ConfigEntry<string> GroundStyle;
        internal static ConfigEntry<int> SeaTraderIslets;
        internal static ConfigEntry<bool> PlaceInExistingWorlds;
        internal static ConfigEntry<int> LargeIslets;
        internal static ConfigEntry<bool> DebugLog;
        internal static ConfigEntry<string> RestlessSeaMode;
        internal static ConfigEntry<float> SerpentMinutes, LootMultiplier;
        internal const string RestlessFull = "Full", RestlessStormOnly = "StormOnly", RestlessOff = "Off";

        internal const string GroundTerrain = "Terrain";
        internal const string GroundRock = "Rock";

        internal static BepInEx.Logging.ManualLogSource Log;
        internal static Plugin Instance;

        void Awake()
        {
            Log = Logger;
            Instance = this;
#if IOV_DEV
            AutoTour.Begin(this); // (development only: a photo tour of Ægir's hall, if asked for)
#endif

            IsletTier.BindConfig(Config);
            GroundStyle = Config.Bind("1 - World generation", "GroundStyle", GroundTerrain,
                new ConfigDescription("How the islet ground looks: Terrain (like the game's own land: grass, sand, cliff rock) or Rock (bare stone)." + Settings.Restart + Settings.Yours,
                    new AcceptableValueList<string>(GroundTerrain, GroundRock)));
            SeaTraderIslets = Config.Bind("1 - World generation", "SeaTraderIslets", 6,
                new ConfigDescription("How many possible spots the game picks for the sea trader's harbour islet, in the Swamp and Plains waters. Like Haldor, only the first one somebody comes near is built; the others vanish. 0: no sea trader." + Settings.NewPlaces + Settings.Restart,
                    new AcceptableValueRange<int>(0, 30)));
            LargeIslets = Config.Bind("1 - World generation", "LargeIsletsPerKind", 3,
                new ConfigDescription("How many large islets of each kind the game tries to place, in the same ring as that kind's small islets. 0 places no new ones (those already in a world stay)." + Settings.NewPlaces + Settings.Restart,
                    new AcceptableValueRange<int>(0, 10)));
            PlaceInExistingWorlds = Config.Bind("1 - World generation", "PlaceInExistingWorlds", true,
                "Once per world, the server (or the host) adds the islets an existing world is missing (one made before the mod, or before a kind of islet came out): " +
                "where nobody has sailed yet, they appear when somebody gets there; if there's no room left there, a few are built in sailed ocean, away from anything players built. " +
                "Sævar's harbour and the islets of his tale are added too. The console command iov_placeislets (devcommands) runs it again.\n\nLooked at each time a world is loaded, about ten seconds in.\nThe world's own server (or host) decides, by its own config file: in somebody else's world your value changes nothing.");
            DebugLog = Config.Bind("2 - Debug", "DebugLog", false,
                "Writes how the islands were built and where they are to the BepInEx log. Useful when reporting a problem." + Settings.Now + Settings.Yours);
            // (2.2.1, the Fable review of 2026-11-28: the gameplay's own knobs. The server's values are everyone's:
            // Jötunn sends them to whoever joins, and only an admin may change them in game.)
            ConfigurationManagerAttributes adminOnly = new ConfigurationManagerAttributes { IsAdminOnly = true };
            RestlessSeaMode = Config.Bind("3 - Gameplay", "RestlessSea", RestlessFull,
                new ConfigDescription("While you carry a fragment of Sævar's tale the sea turns against you. Full: a storm over you and serpents that come looking. StormOnly: the storm, no serpents. Off: neither." + Settings.Now + Settings.Server,
                    new AcceptableValueList<string>(RestlessFull, RestlessStormOnly, RestlessOff), adminOnly));
            SerpentMinutes = Config.Bind("3 - Gameplay", "RestlessSeaSerpentMinutes", 2f,
                new ConfigDescription("With RestlessSea on Full: how often, in minutes, the sea may send a serpent after you while you sail (each time, one in two)." + Settings.Now + Settings.Server,
                    new AcceptableValueRange<float>(1f, 30f), adminOnly));
            LootMultiplier = Config.Bind("3 - Gameplay", "ChestLootMultiplier", 1f,
                new ConfigDescription("How much the islets' chests give: the stacks of every chest, small, hidden and large, times this. Only chests on islets nobody has come near yet (a chest's treasure is put in when its islet is first reached)." + Settings.Now + Settings.Server,
                    new AcceptableValueRange<float>(0.25f, 4f), adminOnly));
            LootMultiplier.SettingChanged += (s, e) => IsletPrefabs.ApplyLootMultiplier();
            BossHealth.Bind(Config, adminOnly);

#if IOV_DEV
            Log.LogInfo("Memory: managed at IoV's start " + (System.GC.GetTotalMemory(true) / 1048576) + " MB");
#endif
            Texts.LoadOwn();
            gameObject.AddComponent<RestlessSea>();
            gameObject.AddComponent<SeaBoonsTicker>(); // kept waters (2.2.1)
            gameObject.AddComponent<ValhallaCall>(); // Odin's call after the tale (the Valhalla tale)
            gameObject.AddComponent<ValhallaGifts>(); // the champion's oath, the drowned's debt (the Valhalla tale's rewards)
            gameObject.AddComponent<RanPrice>(); // the tale's third part, Rán's price: Kólga's call at sea
            PrefabManager.OnVanillaPrefabsAvailable += OnVanillaPrefabs;
            ZoneManager.OnVanillaLocationsAvailable += OnVanillaLocations;

            // Each patch on its own (2.3.2): one that can't be put in, say where another mod's broken patch is in
            // the way, used to stop all those after it, and half the mod's patches were missing.
            Harmony harmony = new Harmony(Guid);
            foreach (System.Type type in AccessTools.GetTypesFromAssembly(typeof(Plugin).Assembly))
            {
                try { harmony.CreateClassProcessor(type).Patch(); }
                catch (System.Exception e) { Log.LogError("Couldn't patch " + type.FullName + " (another mod in the way?): " + (e.InnerException ?? e).Message); }
            }
        }

        // One part of the mod made; should it fail, the others are made all the same (2.3.2). How long each took is
        // kept (by its name: steps of one name add up), for one line in the log when the stage is done (2.3.3: what the
        // mod's part of a long loading screen is, the user's question).
        static readonly System.Collections.Generic.Dictionary<string, double> took = new System.Collections.Generic.Dictionary<string, double>();

        static void Step(string what, System.Action make)
        {
#if IOV_DEV
            string skipFile = System.IO.Path.Combine(BepInEx.Paths.ConfigPath, "IoV_skip.txt");
            if (System.IO.File.Exists(skipFile) && System.Array.IndexOf(System.IO.File.ReadAllLines(skipFile), what) >= 0) { Log.LogWarning("Stutter hunt: skipped " + what); return; }
            long memBefore = System.GC.GetTotalMemory(true);
#endif
            System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
            try { make(); }
            catch (System.Exception e) { Log.LogError("Couldn't make " + what + ": " + e); }
#if IOV_DEV
            // (development only, 2026-12-18: the memory each step keeps, after a full collection: the stutter hunt)
            long kept = System.GC.GetTotalMemory(true) - memBefore;
            if (kept > 2L * 1024 * 1024) Log.LogInfo("Memory: " + what + " keeps " + (kept / 1048576) + " MB (managed now " + (System.GC.GetTotalMemory(false) / 1048576) + " MB)");
#endif
            double had;
            took.TryGetValue(what, out had);
            took[what] = had + watch.Elapsed.TotalSeconds;
        }

        // "Locations made in 31.2 s (Valhalla 9.1 s, the Brim village 6.0 s, ...)": the slowest few, then forgotten.
        static void Took(string stage)
        {
            double total = 0;
            var all = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, double>>(took);
            foreach (var step in all) total += step.Value;
            all.Sort((a, b) => b.Value.CompareTo(a.Value));
            var slowest = new System.Collections.Generic.List<string>();
            for (int i = 0; i < all.Count && i < 8; i++)
                slowest.Add(all[i].Key + " " + all[i].Value.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + " s");
            Log.LogInfo(stage + " made in " + total.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + " s (" + string.Join(", ", slowest.ToArray()) + ")");
            took.Clear();
            if (inside.Count == 0) return;
            var parts = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, double>>(inside);
            parts.Sort((a, b) => b.Value.CompareTo(a.Value));
            var most = new System.Collections.Generic.List<string>();
            for (int i = 0; i < parts.Count && i < 14; i++)
                most.Add(parts[i].Key + " " + parts[i].Value.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + " s");
            Log.LogInfo(stage + ", the slowest work in them: " + string.Join(", ", most.ToArray()));
            inside.Clear();
        }

        // Time spent on one kind of work within the steps (copying a game's structure, a dungeon...), added up.
        static readonly System.Collections.Generic.Dictionary<string, double> inside = new System.Collections.Generic.Dictionary<string, double>();

        internal static void Spent(string what, System.Diagnostics.Stopwatch watch)
        {
            double had;
            inside.TryGetValue(what, out had);
            inside[what] = had + watch.Elapsed.TotalSeconds;
        }

        void Update()
        {
            ExistingWorlds.Tick();
            SpiritsIslet.Tick();
            IsletBuilder.ValhallaTick();
            IsletBuilder.AegirTick(); // Ægir's hall under Kólga's whirlpool (Rán's price, step 4)
            DwarfWork.Tick();
        }

        // Spawners and chests are networked objects, so they need prefabs of their own in ZNetScene.
        void OnVanillaPrefabs()
        {
            PrefabManager.OnVanillaPrefabsAvailable -= OnVanillaPrefabs;
            Step("the sea chart", SeaChart.Register); // before the chests, whose loot includes it
            Step("the seafarer's gear", SeafarerGear.Register);
            Step("Hermóðr's goods", Hermod.Register); // (Rán's price), sold in Valhalla
            Step("Brokkr's goods", BrokkrGoods.Register); // the Einherjar's and the Raven's sets, sold in Valhalla after Starkaðr
            Step("the tale's goods", Story.Register); // before the trader, who sells some of its goods
            Step("the sea trader", SeaTrader.Register); // after the goods he sells
            Step("the kept waters", SeaBoons.Register); // and Njörðr's boons (after the goods whose icons they take)
            Step("the islets' prefabs", IsletPrefabs.Register);
            Step("the beacons", IsletBeacons.Register);
            Step("the lighthouses", IsletLighthouses.Register); // (the islet rework: the beacon as a lighthouse of our own)
            Step("the fishing grounds", IsletFishing.Register);
            Step("the large islets' prefabs", IsletBuilder.RegisterLargePrefabs); // after the beacons and chests
            Step("the isles' things (3.0.0)", IsletBuilder.RegisterIsleThings); // finds to pick up, the sea chest (after the islets' chests)
            Step("the chests' loot", IsletPrefabs.ApplyLootMultiplier); // (every chest made: ChestLootMultiplier on them all)
            Step("the Brim Folk's spirits", SpiritHuman.Register); // in human form (Valhalla arc)
            Step("the einherjar", EinherjarFighter.Register); // of the ring's duels (Valhalla arc)
            Step("Rán's net", RanNet.Register); // Hafgufa, Rán's knots, the drowned and the graveyard's marker (Valhalla arc, T3)
            Step("Kólga", Kolga.Register); // Rán's daughter, at sea (Rán's price, step 3)
            Step("the Brim village's altar", SpiritsIslet.Register); // (Valhalla arc, T4)
            Step("the rewards' icons", ValhallaGifts.Register); // (Valhalla arc)
            Step("Valhalla's feast", ValhallaFeast.Register); // Sæhrímnir's meat, Andhrímnir's plate for each of you once a day
            Step("the dwarf-work", DwarfWork.Register); // Eitri's, once a day (Valhalla)
#if IOV_DEV
            Step("the game's skeletons, written out", RigDump.Run); // (DebugLog only: for making our own armour and bosses; development builds only)
#endif
#if IOV_DEV
            Log.LogInfo("Memory: managed after items and creatures " + (System.GC.GetTotalMemory(true) / 1048576) + " MB");
#endif
            Took("Items and creatures");
        }

        void OnVanillaLocations()
        {
            ZoneManager.OnVanillaLocationsAvailable -= OnVanillaLocations;
#if IOV_DEV
            if (System.IO.File.Exists(System.IO.Path.Combine(BepInEx.Paths.ConfigPath, "IoV_noplaces.txt"))) { Log.LogWarning("Stutter hunt: no places registered"); return; }
#endif
            foreach (IsletTier tier in IsletTier.All)
                for (int variant = 0; variant < IsletBuilder.Variants * 2; variant++)
                {
                    IsletTier t = tier;
                    int v = variant;
                    Step("the small " + t.Name + " islets", () => IsletBuilder.Register(t, v)); // (a tier's designs together)
                }
#if IOV_DEV
            Step("the small test islets", IsletBuilder.RegisterSmallTests); // design work: each small design on its own (iov_goto small_meadows_2)
            Step("the lighthouse test islet", IsletBuilder.RegisterLighthouseTest); // (iov_goto lighthouse_meadows; the lighthouse tour)
#endif
            // (2.3.2: always made, whatever SeaTraderIslets says; it only decides how many are placed. Every
            // client builds a place's looks from its own copy, so one that hadn't made them saw nothing there.)
            Step("the sea trader's harbour", () => IsletBuilder.RegisterHarbour(SeaTraderIslets.Value));
            Step("the tale's islets", IsletBuilder.RegisterStoryIslets); // the tale is his to tell
            Step("the Brim village", IsletBuilder.RegisterSpiritsIslet); // near his harbour (Valhalla arc, T4)
            Step("the large islets", IsletBuilder.RegisterLargeIslets);
            Step("the isles (3.0.0)", IsletBuilder.RegisterIsles); // (built lazily: only their ground and builder here)
            Step("Valhalla", IsletBuilder.RegisterValhallaBase); // (the Valhalla tale), placed when the way to it opens
            Step("Ægir's hall", IsletBuilder.RegisterAegirHall); // (Rán's price, step 4), placed under Kólga's whirlpool
#if IOV_DEV
            Step("the terrain test islet", TerrainIsletTest.Register); // research prototype (branch iov-terrain-test)
#endif
            IsletBuilder.ForgetVanillaTemplates(); // (the first copies of the game's structures, done with)
#if IOV_DEV
            Log.LogInfo("Memory: managed after places " + (System.GC.GetTotalMemory(true) / 1048576) + " MB");
#endif
            Took("Places");
        }

        internal static void Debug(string message)
        {
            if (DebugLog.Value) Log.LogInfo(message);
        }
    }
}
