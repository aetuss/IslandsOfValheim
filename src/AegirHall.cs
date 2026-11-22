using System.Collections.Generic;
using HarmonyLib;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace IslandsOfValheim
{
    // Rán's price, step 4 (the user's, 2026-11-23: our own hall, built piece by piece): Ægir's hall under the
    // whirlpool where Kólga went down. A place like Valhalla (a location out at sea, its root on the water), but
    // its hall hangs HallHeight metres above it, past 3000 m, where the game counts a place as indoors, as its
    // dungeons do: no sun, no rain. Dark blue-green, its own weather (AegirHallWeather) while you're in it.
    //
    // 4a, the way in and out: drink Rán's Blessing and swim into the whirlpool's heart, and you're taken down
    // (the game's own long-way teleport, its dark screen); without the mead the whirlpool throws you back. In the
    // hall a small whirlpool on the floor takes you back up, beside your ship. The hall is a bare shell of black
    // marble for now; its furnishing (4b) and its people (4c) come next.
    static partial class IsletBuilder
    {
        internal const string AegirHallName = "IoV_AegirHall";
        internal const float HallHeight = 4000f;          // its floor, above the sea (past 3000 m: indoors)
        internal const string HallFloorName = "IoV_HallFloor";
        internal const float AegirHalfWidth = 13f, AegirHalfLength = 19f, AegirWallHeight = 11f;
        internal static readonly Vector3 AegirArrival = new Vector3(0f, 0f, -15f); // (looking north, up the hall)
        static readonly Vector3 AegirExitAt = new Vector3(-8.5f, 0f, -15.5f);

        internal static void RegisterAegirHall()
        {
            locationName = AegirHallName;
            root = ZoneManager.Instance.CreateLocationContainer(AegirHallName);
            GameObject floor = new GameObject(HallFloorName);
            floor.transform.SetParent(root.transform, false);
            floor.transform.localPosition = new Vector3(0f, HallHeight, 0f);
            parent = floor.transform;
            built = 0;
            missing = 0;
            floorHeight = HallHeight;
            try { AegirShell(); }
            finally { floorHeight = SkyHeight; }
            floor.AddComponent<AegirHallHere>();

            Location location = root.AddComponent<Location>();
            location.m_applyRandomDamage = false;
            location.m_noBuild = false; // (on the sea over it you may build; in the hall you may not: AegirHallHere.Covers)
            location.m_exteriorRadius = 20f;

            LocationConfig config = new LocationConfig();
            config.Biome = Heightmap.Biome.Ocean;
            config.Quantity = 0; // placed where Kólga went down (AegirTick), not as the world is made
            config.SnapToWater = true;
            config.ClearArea = false;
            config.RandomRotation = false;
            config.ExteriorRadius = 20f;
            config.Group = AegirHallName;
            ZoneManager.Instance.AddCustomLocation(new CustomLocation(root, false, config));
            Plugin.Log.LogInfo("Registered location " + AegirHallName + " (Ægir's hall, " + HallHeight + " m up: " + built + " pieces, " + missing + " not found)");
        }

        // The shell: a floor, four walls and a roof of black marble blocks, each about 4 m (blocks have no way they
        // face: nothing to turn wrong), lit by cold sea-green lights along the walls.
        static void AegirShell()
        {
            float hw = AegirHalfWidth, hl = AegirHalfLength, h = AegirWallHeight;
            const float t = 1f;
            Slab(-hw, hw, -hl, hl, -t, t);                     // the floor, its top at 0
            Slab(-hw - t, hw + t, -hl - t, hl + t, h, t);      // the roof
            Wall(-hw - t, hw + t, hl, hl + t, h);              // north
            Wall(-hw - t, hw + t, -hl - t, -hl, h);            // south
            Wall(hw, hw + t, -hl, hl, h);                      // east
            Wall(-hw - t, -hw, -hl, hl, h);                    // west
            Color sea = new Color(0.25f, 0.85f, 0.8f);
            foreach (float z in new[] { -12f, 0f, 12f })
                foreach (float side in new[] { -1f, 1f })
                    HallLight(new Vector3(side * (hw - 2f), 6f, z), sea, 16f, 1.3f);
            HallLight(new Vector3(0f, h - 2f, 0f), new Color(0.2f, 0.5f, 0.6f), 26f, 0.6f);

            // the way back up: a small whirlpool on the floor (AegirExit), lit
            GameObject exit = new GameObject("IoV_HallExit");
            exit.transform.SetParent(parent, false);
            exit.transform.localPosition = AegirExitAt;
            BoxCollider pad = exit.AddComponent<BoxCollider>();
            pad.size = new Vector3(3.2f, 0.2f, 3.2f);
            pad.center = new Vector3(0f, 0.1f, 0f);
            exit.layer = LayerMask.NameToLayer("piece_nonsolid");
            exit.AddComponent<AegirExit>();
            HallLight(AegirExitAt + new Vector3(0f, 1.4f, 0f), sea, 7f, 1.6f);
        }

        // Blocks over a rectangle, foot at y, as thick as asked.
        static void Slab(float x0, float x1, float z0, float z1, float y, float thick)
        {
            int nx = Mathf.Max(1, Mathf.CeilToInt((x1 - x0) / 4f - 0.01f)), nz = Mathf.Max(1, Mathf.CeilToInt((z1 - z0) / 4f - 0.01f));
            float sx = (x1 - x0) / nx, sz = (z1 - z0) / nz;
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                    Block(new Vector3(x0 + sx * (i + 0.5f), y, z0 + sz * (j + 0.5f)), sx, thick, sz);
        }

        // A wall in rows of blocks up to its height.
        static void Wall(float x0, float x1, float z0, float z1, float height)
        {
            int rows = Mathf.Max(1, Mathf.CeilToInt(height / 4f - 0.01f));
            float rh = height / rows;
            for (int r = 0; r < rows; r++) Slab(x0, x1, z0, z1, r * rh, rh);
        }

        static void HallLight(Vector3 at, Color colour, float range, float intensity)
        {
            GameObject go = new GameObject("IoV_HallLight");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            Light light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = colour;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
        }

        // ---- where it is: under the whirlpool ----

        internal static bool FindAegirHall(Vector3 near, out Vector3 at)
        {
            at = Vector3.zero;
            if (ZoneSystem.instance == null) return false;
            foreach (ZoneSystem.LocationInstance instance in ZoneSystem.instance.GetLocationList())
                if (instance.m_location != null && instance.m_location.m_prefabName == AegirHallName && Utils.DistanceXZ(instance.m_position, near) < 5f)
                { at = instance.m_position; return true; }
            return false;
        }

        static float aegirWait = 12f;

        // On the server (or the host): once Kólga has gone down, the hall under her whirlpool (as Valhalla is
        // placed when its way opens; built at once, the whirlpool's sea having been sailed).
        internal static void AegirTick()
        {
            if (ZNet.instance == null || !ZNet.instance.IsServer() || ZoneSystem.instance == null || !ZoneSystem.instance.LocationsGenerated) return;
            aegirWait -= Time.deltaTime;
            if (aegirWait > 0f) return;
            aegirWait = 10f;
            Vector3 pool, at;
            if (!Kolga.Done || !Kolga.PoolAt(out pool) || FindAegirHall(pool, out at)) return;
            ZoneSystem zones = ZoneSystem.instance;
            ZoneSystem.ZoneLocation location = null;
            foreach (ZoneSystem.ZoneLocation l in zones.m_locations)
                if (l != null && l.m_prefabName == AegirHallName) { location = l; break; }
            if (location == null || registerValhalla == null) { Plugin.Log.LogWarning("Ægir's hall isn't registered"); aegirWait = 600f; return; }
            Vector3 spot = new Vector3(pool.x, zones.m_waterLevel, pool.z);
            HashSet<Vector2s> generated = generatedZonesV != null ? generatedZonesV.GetValue(zones) as HashSet<Vector2s> : null;
            bool now = generated != null && generated.Contains(ZoneSystem.GetZone(spot));
            if (now) { if (!BuildLocationNow(location, 4242, spot, Quaternion.identity)) { aegirWait = 120f; return; } }
            else registerValhalla.Invoke(zones, new object[] { location, spot, false });
            Plugin.Log.LogInfo("Rán's price: Ægir's hall placed under the whirlpool at " + spot.ToString("F0") + (now ? " (built now)" : " (built when its zone is)"));
        }
    }

    // The hall's own weather: the game's sunken crypt's (its dripping), or its clear weather's, made dark and
    // sea-green, no wind, no music of its own.
    [HarmonyPatch(typeof(EnvMan), "Awake")]
    static class AegirHallWeather
    {
        internal const string Name = "IoV_AegirHall";

        static void Postfix(EnvMan __instance)
        {
            EnvSetup from = null, clear = null;
            List<string> names = new List<string>();
            foreach (EnvSetup e in __instance.m_environments)
            {
                if (e == null) continue;
                names.Add(e.m_name);
                if (e.m_name == "Clear") clear = e;
                if (e.m_name == "SunkenCrypt" || (from == null && e.m_name == "Crypt")) from = e;
            }
            EnvSetup source = from ?? clear;
            if (source == null) { Plugin.Log.LogWarning("Ægir's hall: no weather of the game's to make its own from"); return; }
            EnvSetup env = source.Clone();
            env.m_name = Name;
            env.m_default = false;
            env.m_isWet = env.m_isFreezing = env.m_isFreezingAtNight = env.m_isCold = env.m_isColdAtNight = false;
            env.m_alwaysDark = true;
            env.m_snowBuildup = 0f;
            Color amb = new Color(0.07f, 0.18f, 0.19f), fog = new Color(0.02f, 0.09f, 0.1f), light = new Color(0.15f, 0.4f, 0.42f);
            env.m_ambColorDay = env.m_ambColorNight = amb;
            env.m_sunColorMorning = env.m_sunColorDay = env.m_sunColorEvening = env.m_sunColorNight = light;
            env.m_lightIntensityDay = env.m_lightIntensityNight = 0.25f;
            env.m_fogColorMorning = env.m_fogColorDay = env.m_fogColorEvening = env.m_fogColorNight = fog;
            env.m_fogColorSunMorning = env.m_fogColorSunDay = env.m_fogColorSunEvening = env.m_fogColorSunNight = fog;
            env.m_fogDensityMorning = env.m_fogDensityDay = env.m_fogDensityEvening = env.m_fogDensityNight = 0.03f;
            env.m_windMin = env.m_windMax = 0f;
            env.m_psystems = new GameObject[0];
            env.m_envObject = null;
            env.m_rainCloudAlpha = 0f;
            env.m_ambientList = "";
            if (from == null) env.m_ambientLoop = null; // (the clear sky's own sounds don't belong down here)
            env.m_musicMorning = env.m_musicDay = env.m_musicEvening = env.m_musicNight = "";
            __instance.AppendEnvironment(env);
            Plugin.Debug("Ægir's hall: weather " + Name + " made from " + source.m_name + ", its sound " + (env.m_ambientLoop != null ? env.m_ambientLoop.name : "none") +
                "; the game's weathers: " + string.Join(", ", names.ToArray()));
        }
    }

    // On the hall's floor (each client's copy): while this client's player is in the hall, its weather, the hall's
    // name as they come in, and a fall caught; nothing built in it.
    class AegirHallHere : MonoBehaviour
    {
        static readonly List<AegirHallHere> all = new List<AegirHallHere>();
        bool inside;
        float nextCheck;

        void OnEnable() { if (!all.Contains(this)) all.Add(this); }
        void OnDisable() { all.Remove(this); }

        bool Within(Vector3 world, float margin)
        {
            Vector3 p = transform.InverseTransformPoint(world);
            return Mathf.Abs(p.x) < IsletBuilder.AegirHalfWidth + margin && Mathf.Abs(p.z) < IsletBuilder.AegirHalfLength + margin &&
                p.y > -20f && p.y < IsletBuilder.AegirWallHeight + 4f;
        }

        internal static bool Covers(Vector3 p)
        {
            foreach (AegirHallHere h in all) if (h != null && h.Within(p, 3f)) return true;
            return false;
        }

        // (this client has the hall under a whirlpool loaded: the way down can be taken)
        internal static bool Under(Vector3 pool)
        {
            foreach (AegirHallHere h in all) if (h != null && Utils.DistanceXZ(h.transform.position, pool) < 5f) return true;
            return false;
        }

        void Update()
        {
            Player player = Player.m_localPlayer;
            if (player == null) return;
            bool now = Within(player.transform.position, 2f);
            if (now && !inside)
            {
                inside = true;
                Apply(true);
                if (MessageHud.instance != null) MessageHud.instance.ShowBiomeFoundMsg(Localization.instance.Localize("$iov_p3_hall"), true);
                Plugin.Debug("Ægir's hall: in");
            }
            else if (!now && inside)
            {
                inside = false;
                Apply(false);
                Plugin.Debug("Ægir's hall: out");
            }
            if (!inside) return;
            if (transform.InverseTransformPoint(player.transform.position).y < -8f && !player.IsTeleporting()) Catch(player);
            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + 1f;
                Apply(true); // (again now and then: other things may set the weather meanwhile)
            }
        }

        void Apply(bool on)
        {
            if (EnvMan.instance != null) EnvMan.instance.SetForceEnvironment(on ? AegirHallWeather.Name : "");
        }

        void Catch(Player player)
        {
            Vector3 back = transform.TransformPoint(IsletBuilder.AegirArrival + Vector3.up * 0.5f);
            player.TeleportTo(back, transform.rotation, false);
            Traverse.Create(player).Field("m_maxAirAltitude").SetValue(back.y);
            Plugin.Debug("Ægir's hall: caught a fall");
        }

        void OnDestroy()
        {
            if (!inside) return;
            try { Apply(false); }
            catch (System.Exception e) { Plugin.Debug("Ægir's hall: weather not put back on the way out (" + e.GetType().Name + ")"); }
        }

        [HarmonyPatch(typeof(Location), "IsInsideNoBuildLocation")]
        static class NoBuilding
        {
            static void Postfix(Vector3 point, ref bool __result)
            {
                if (!__result && Covers(point)) __result = true;
            }
        }
    }

    // The way back up: a small whirlpool on the hall's floor. Used, it takes you up beside your ship.
    class AegirExit : MonoBehaviour, Hoverable, Interactable
    {
        void Start()
        {
            Whirlpool swirl = Whirlpool.Make(transform.position + Vector3.up * 0.02f, 0.16f, true);
            swirl.transform.SetParent(transform, true);
        }

        public string GetHoverName() { return Localization.instance.Localize("$iov_p3_hall_exit"); }

        public float GetHoverOffset() { return 0f; }

        public string GetHoverText() { return Localization.instance.Localize("[<color=yellow><b>$KEY_Use</b></color>] $iov_p3_hall_exit"); }

        public bool Interact(Humanoid user, bool hold, bool alt)
        {
            Player player = user as Player;
            if (hold || player == null || player != Player.m_localPlayer || player.IsTeleporting()) return false;
            Vector3 pool;
            if (!Kolga.PoolAt(out pool)) pool = new Vector3(transform.position.x, ZoneSystem.instance != null ? ZoneSystem.instance.m_waterLevel : 30f, transform.position.z);
            AegirWay.Surface(player, pool);
            return true;
        }

        public bool UseItem(Humanoid user, ItemDrop.ItemData item) { return false; }
    }

    // Down through the whirlpool and back up (each client for its own player).
    static class AegirWay
    {
        const float DiveReach = 4f;
        static float nextTry;
        static readonly int Blessing = "IoV_SE_RansBlessing".GetStableHashCode();

        // Each frame near the whirlpool (RanPrice.Pool): swimming into its heart.
        internal static void Watch(Player player, Vector3 pool)
        {
            if (Time.time < nextTry || player.IsDead() || player.IsTeleporting() || !player.IsSwimming()) return;
            if (Utils.DistanceXZ(player.transform.position, pool) > DiveReach) return;
            nextTry = Time.time + 4f;
            if (!player.GetSEMan().HaveStatusEffect(Blessing)) { Throw(player, pool); return; }
            if (!AegirHallHere.Under(pool)) { nextTry = Time.time + 2f; return; } // (the hall not here yet: a moment)
            Dive(player, pool);
        }

        internal static void Dive(Player player, Vector3 pool)
        {
            float water = ZoneSystem.instance != null ? ZoneSystem.instance.m_waterLevel : pool.y;
            Vector3 p = player.transform.position;
            BossKit.Effect("vfx_WaterImpact_VikingShip", new Vector3(p.x, water, p.z));
            BossKit.Effect("sfx_land_water", p);
            Vector3 target = new Vector3(pool.x, water + IsletBuilder.HallHeight, pool.z) + IsletBuilder.AegirArrival + Vector3.up * 0.3f;
            player.TeleportTo(target, Quaternion.identity, true);
            nextTry = Time.time + 10f;
            Plugin.Log.LogInfo("Rán's price: down into Ægir's hall");
        }

        // Without Rán's Blessing: thrown back out of it.
        static void Throw(Player player, Vector3 pool)
        {
            float water = ZoneSystem.instance != null ? ZoneSystem.instance.m_waterLevel : pool.y;
            Vector3 p = player.transform.position;
            Vector3 away = p - pool;
            away.y = 0f;
            away = away.sqrMagnitude > 0.04f ? away.normalized : -player.transform.forward;
            BossKit.Effect("vfx_WaterImpact_VikingShip", new Vector3(p.x, water, p.z));
            BossKit.Effect("vfx_WaterImpact_Karve", new Vector3(pool.x, water, pool.z));
            Traverse.Create(player).Field("m_pushForce").SetValue(away * 18f);
            player.Message(MessageHud.MessageType.Center, "$iov_p3_pool_thrown");
            Plugin.Debug("Rán's price: thrown back out of the whirlpool (no Rán's Blessing)");
        }

        // Back up, beside your ship if it's by the whirlpool (else on the sea a way off its heart).
        internal static void Surface(Player player, Vector3 pool)
        {
            float water = ZoneSystem.instance != null ? ZoneSystem.instance.m_waterLevel : pool.y;
            Vector3 at = pool + new Vector3(0f, 0f, -22f);
            Ship best = null;
            float closest = 80f;
            foreach (Ship s in Object.FindObjectsByType<Ship>(FindObjectsSortMode.None))
            {
                float d = s != null ? Utils.DistanceXZ(s.transform.position, pool) : float.MaxValue;
                if (d < closest) { closest = d; best = s; }
            }
            if (best != null) at = best.transform.position + best.transform.right * 5f;
            at.y = water + 0.3f;
            Vector3 look = pool - at;
            look.y = 0f;
            player.TeleportTo(at, look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : Quaternion.identity, true);
            nextTry = Time.time + 10f;
            Plugin.Log.LogInfo("Rán's price: back up out of Ægir's hall" + (best != null ? ", beside the ship" : ""));
        }
    }
}
