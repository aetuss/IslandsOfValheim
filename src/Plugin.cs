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
    [NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.Minor)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "IslandsOfValheim";
        public const string ModName = "IslandsOfValheim";
        public const string Version = "2.3.0";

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
                new ConfigDescription("How the islet ground looks: Terrain (like the game's own land: grass, sand, cliff rock) or Rock (bare stone). Needs a restart.",
                    new AcceptableValueList<string>(GroundTerrain, GroundRock)));
            SeaTraderIslets = Config.Bind("1 - World generation", "SeaTraderIslets", 6,
                new ConfigDescription("How many possible spots the game picks for the sea trader's harbour islet, in the Swamp and Plains waters. Like Haldor, only the first one somebody comes near is built; the others vanish. 0: no sea trader. Only used when locations are generated (new world or genloc).",
                    new AcceptableValueRange<int>(0, 30)));
            LargeIslets = Config.Bind("1 - World generation", "LargeIsletsPerKind", 3,
                new ConfigDescription("How many large islets of each kind the game tries to place, in the same ring as that kind's small islets. 0 turns them off. Only used when locations are generated (a new world, genloc, or the existing-world pass). Needs a restart.",
                    new AcceptableValueRange<int>(0, 10)));
            PlaceInExistingWorlds = Config.Bind("1 - World generation", "PlaceInExistingWorlds", true,
                "Once per world, the server (or the host) adds the islets an existing world is missing (one made before the mod, or before a kind of islet came out): " +
                "where nobody has sailed yet, they appear when somebody gets there; if there's no room left there, a few are built in sailed ocean, away from anything players built. " +
                "Sævar's harbour and the islets of his tale are added too. The console command iov_placeislets (devcommands) runs it again.");
            DebugLog = Config.Bind("2 - Debug", "DebugLog", false,
                "Writes how the islands were built and where they are to the BepInEx log. Useful when reporting a problem.");
            // (2.2.1, the Fable review of 2026-11-28: the gameplay's own knobs. The server's values are everyone's:
            // Jötunn sends them to whoever joins, and only an admin may change them in game.)
            ConfigurationManagerAttributes adminOnly = new ConfigurationManagerAttributes { IsAdminOnly = true };
            RestlessSeaMode = Config.Bind("3 - Gameplay", "RestlessSea", RestlessFull,
                new ConfigDescription("While you carry a fragment of Sævar's tale the sea turns against you. Full: a storm over you and serpents that come looking. StormOnly: the storm, no serpents. Off: neither.",
                    new AcceptableValueList<string>(RestlessFull, RestlessStormOnly, RestlessOff), adminOnly));
            SerpentMinutes = Config.Bind("3 - Gameplay", "RestlessSeaSerpentMinutes", 2f,
                new ConfigDescription("With RestlessSea on Full: how often, in minutes, the sea may send a serpent after you while you sail (each time, one in two).",
                    new AcceptableValueRange<float>(1f, 30f), adminOnly));
            LootMultiplier = Config.Bind("3 - Gameplay", "ChestLootMultiplier", 1f,
                new ConfigDescription("How much the islets' chests give: the stacks of every chest, small, hidden and large, times this. Only chests on islets nobody has come near yet (a chest's treasure is put in when its islet is first reached).",
                    new AcceptableValueRange<float>(0.25f, 4f), adminOnly));
            LootMultiplier.SettingChanged += (s, e) => IsletPrefabs.ApplyLootMultiplier();

            Texts.LoadOwn();
            gameObject.AddComponent<RestlessSea>();
            gameObject.AddComponent<SeaBoonsTicker>(); // kept waters (2.2.1)
            gameObject.AddComponent<ValhallaCall>(); // Odin's call after the tale (the Valhalla tale)
            gameObject.AddComponent<ValhallaGifts>(); // the champion's oath, the drowned's debt (the Valhalla tale's rewards)
            gameObject.AddComponent<RanPrice>(); // the tale's third part, Rán's price: Kólga's call at sea
            PrefabManager.OnVanillaPrefabsAvailable += OnVanillaPrefabs;
            ZoneManager.OnVanillaLocationsAvailable += OnVanillaLocations;

            new Harmony(Guid).PatchAll(typeof(Plugin).Assembly);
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
            SeaChart.Register(); // before the chests, whose loot includes it
            SeafarerGear.Register();
            Hermod.Register(); // Hermóðr's goods (Rán's price), sold in Valhalla
            Story.Register(); // before the trader, who sells some of its goods
            SeaTrader.Register(); // after the goods he sells
            SeaBoons.Register(); // kept waters and Njörðr's boons (after the goods whose icons they take)
            IsletPrefabs.Register();
            IsletBeacons.Register();
            IsletFishing.Register();
            IsletBuilder.RegisterLargePrefabs(); // after the beacons and chests
            IsletPrefabs.ApplyLootMultiplier(); // (every chest made: ChestLootMultiplier on them all)
            SpiritHuman.Register(); // the Brim Folk's spirits in human form (Valhalla arc, work in progress)
            EinherjarFighter.Register(); // the einherjar of the ring's duels (Valhalla arc, work in progress)
            RanNet.Register(); // Hafgufa, Rán's knots, the drowned and the graveyard's marker (Valhalla arc, T3)
            Kolga.Register(); // Kólga, Rán's daughter, at sea (Rán's price, step 3)
            SpiritsIslet.Register(); // the Brim village's altar (Valhalla arc, T4)
            ValhallaGifts.Register(); // the rewards' resting icons (Valhalla arc)
            ValhallaFeast.Register(); // Sæhrímnir's meat, Andhrímnir's plate for each of you once a day (Valhalla)
            DwarfWork.Register(); // Eitri's dwarf-work, once a day (Valhalla)
        }

        void OnVanillaLocations()
        {
            ZoneManager.OnVanillaLocationsAvailable -= OnVanillaLocations;
            foreach (IsletTier tier in IsletTier.All)
                for (int variant = 0; variant < IsletBuilder.Variants * 2; variant++) IsletBuilder.Register(tier, variant);
#if IOV_DEV
            IsletBuilder.RegisterSmallTests(); // design work: each small design on its own (iov_goto small_meadows_2)
#endif
            if (SeaTraderIslets.Value > 0)
            {
                IsletBuilder.RegisterHarbour(SeaTraderIslets.Value);
                IsletBuilder.RegisterStoryIslets(); // the tale is his to tell
                IsletBuilder.RegisterSpiritsIslet(); // the Brim village, near his harbour (Valhalla arc, T4)
            }
            IsletBuilder.RegisterLargeIslets();
            IsletBuilder.RegisterValhallaBase(); // Valhalla (the Valhalla tale), placed when the way to it opens
            IsletBuilder.RegisterAegirHall(); // Ægir's hall (Rán's price, step 4), placed under Kólga's whirlpool
#if IOV_DEV
            TerrainIsletTest.Register(); // research prototype (branch iov-terrain-test)
#endif
        }

        internal static void Debug(string message)
        {
            if (DebugLog.Value) Log.LogInfo(message);
        }
    }
}
