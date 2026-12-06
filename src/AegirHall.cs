using System.Collections.Generic;
using HarmonyLib;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace IslandsOfValheim
{
    // Rán's price, step 4 (the user's, 2026-11-23: our own, built piece by piece): Ægir's hall under the
    // whirlpool where Kólga went down. A place like Valhalla (a location out at sea, its root on the water), but
    // all of it hangs HallHeight metres above it, past 3000 m, where the game counts a place as indoors, as its
    // dungeons do: no sun, no rain. A sea floor of our own (AegirSeabed), its own murky weather
    // (AegirHallWeather) while you're on it.
    //
    // The way in and out: drink Rán's Blessing and swim into the whirlpool's heart, and you're taken down
    // (the game's own long-way teleport, its dark screen); without the mead the whirlpool throws you back. Below,
    // the bubbles rising under the whirlpool take you back up, beside your ship. (2.1.36-2.1.40 had a hall of
    // black marble walls here; the user found it a box, and wanted a sea floor to walk, the hall on it.)
    static partial class IsletBuilder
    {
        internal const string AegirHallName = "IoV_AegirHall";
        internal const float HallHeight = 4000f;          // its floor, above the sea (past 3000 m: indoors)
        internal const string HallFloorName = "IoV_HallFloor";
        // where you come down: on the path, a little north of the way up, looking north along it to the hall
        internal static Vector3 AegirArrival { get { return new Vector3(0f, SeabedAt(0f, -42f) + 0.3f, -42f); } }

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
            try { Seabed(); SeaAbout(); SeabedThings(); StaveHall(); SeaLife(); }
            finally { floorHeight = SkyHeight; }
            floor.AddComponent<AegirHallHere>();
            // (its saved pieces' kinds, for ClearOldHall)
            hallKinds.Clear();
            foreach (ZNetView view in root.GetComponentsInChildren<ZNetView>(true))
                if (view != null) hallKinds.Add(Utils.GetPrefabName(view.gameObject.name).GetStableHashCode());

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

        // One of the game's creatures, still (its workings out), going round the hall on a rounded rectangle (an
        // ellipse cut the walls' corners: 2.1.37's fish swam in through them), in colours of its own if given.
        static GameObject Swimmer(string name, HafgufaLooks.Palette look, float scale, float rx, float rz, float y, float speed, float phase, float round, float bob, float sway, Vector2 centre, float clearance = 1.5f, float wiggle = 1.1f, float animSpeed = 1f, bool overFloor = false)
        {
            GameObject go = SkyProp(name, Vector3.zero, Vector3.zero);
            if (go == null) return null;
            go.transform.localScale *= scale;
            // its own body kept, solid, on the creatures' layer (2.1.42 made one of its look: the bone-mawed ones'
            // came out wrong and could be walked through); triggers (a creature's senses) out
            int creature = LayerMask.NameToLayer("character");
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
            {
                if (c.isTrigger) { Object.DestroyImmediate(c); continue; }
                c.gameObject.layer = creature;
            }
            foreach (Animator a in go.GetComponentsInChildren<Animator>(true)) a.applyRootMotion = false;
            if (look != null)
            {
                // (named its own first: the repaint keeps the colours by the body's name, and the sea's own serpents
                // mustn't fall in these)
                go.name = look.who;
                try { HafgufaLooks.Repaint(go, look); }
                catch (System.Exception e) { Plugin.Log.LogWarning("Ægir's hall: " + look.who + "'s colours: " + e.Message); }
            }
            HallSwimmer swim = go.AddComponent<HallSwimmer>();
            swim.rx = rx;
            swim.rz = rz;
            swim.y = y;
            swim.speed = speed;
            swim.phase = phase;
            swim.round = round;
            swim.bob = bob;
            swim.sway = sway;
            swim.cx = centre.x;
            swim.cz = centre.y;
            swim.clearance = clearance;
            swim.wiggle = wiggle;
            swim.animSpeed = animSpeed;
            swim.overFloor = overFloor;
            return go;
        }

        static void Backdrop(Vector3 at, Vector3 euler, float width, float height, Texture2D texture)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "IoV_SeaBeyond";
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = at;
            quad.transform.localRotation = Quaternion.Euler(euler);
            quad.transform.localScale = new Vector3(width, height, 1f);
            Renderer r = quad.GetComponent<Renderer>();
            Shader shader = ValhallaClouds.Find("Sprites/Default");
            if (shader != null)
            {
                Material m = new Material(shader);
                m.mainTexture = texture;
                m.renderQueue = 2600; // (after the sky, which would cover it; hidden by the walls, seen through the panes)
                r.sharedMaterial = m;
            }
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        const float HookLow = 2.7f; // (the hook's bottom, above the floor: within reach)
        // The ships' gold and silver, spilled on the floor about a spot (AegirSeabed.Spill).
        static readonly string[] Riches = { "Coins", "Coins", "Coins", "Ruby", "AmberPearl", "Coins", "SilverNecklace", "Coins", "Amber", "Coins", "Ruby" };

        static GameObject HallLight(Vector3 at, Color colour, float range, float intensity)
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
            return go;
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

        // (the game's list keeps one place to a zone)
        internal static bool ZoneTaken(Vector3 p)
        {
            return ZoneSystem.instance != null && ZoneSystem.instance.m_locationInstances.ContainsKey(ZoneSystem.GetZone(p));
        }

        // The nearest open, deep sea with a zone of its own, at most three zones off (where the whirlpool can be).
        static bool FreeSeaNear(Vector3 p, out Vector3 free)
        {
            free = p;
            if (WorldGenerator.instance == null || ZoneSystem.instance == null) return false;
            float water = ZoneSystem.instance.m_waterLevel, best = float.MaxValue;
            for (int dx = -3; dx <= 3; dx++)
                for (int dz = -3; dz <= 3; dz++)
                {
                    if (dx == 0 && dz == 0) continue;
                    Vector3 q = new Vector3(p.x + dx * 64f, water, p.z + dz * 64f);
                    float d = dx * dx + dz * dz;
                    if (d >= best || ZoneTaken(q)) continue;
                    if (WorldGenerator.instance.GetBiome(q) != Heightmap.Biome.Ocean || RanPrice.SeaFloor(q.x, q.z) > water - 12f) continue;
                    bool clear = true; // (and not close by the place that took the first zone, nor any other)
                    foreach (ZoneSystem.LocationInstance other in ZoneSystem.instance.GetLocationList())
                        if (Utils.DistanceXZ(other.m_position, q) < 100f) { clear = false; break; }
                    if (!clear) continue;
                    best = d;
                    free = q;
                }
            return best < float.MaxValue;
        }

        // What 2.3.1 left up there, over the whirlpool's old place, where its zone was taken: the hall's own saved
        // pieces, made again every 10 seconds (never listed, so never found). Those of the hall's own kinds go,
        // unless something's kept in them; what players dropped or left in it (things on the floor, a grave, a
        // chest with things in it) goes along to the hall's new place. Anything else is left alone.
        static readonly HashSet<int> hallKinds = new HashSet<int>();

        // (a chest with something in it)
        static bool Holds(GameObject prefab, ZDO zdo)
        {
            if (prefab.GetComponent<Container>() == null) return false;
            byte[] items = zdo.GetByteArray("items", null);
            if (items == null || items.Length == 0) return false;
            try { Inventory look = new Inventory("", null, 8, 8); look.Load(new ZPackage(items)); return look.NrOfItems() > 0; }
            catch (System.Exception) { return true; } // (can't tell: as if there's something)
        }

        static void ClearOldHall(Vector3 old, Vector3 to)
        {
            if (ZDOMan.instance == null || ZNetScene.instance == null) return;
            List<ZDO> there = new List<ZDO>();
            foreach (ZDO zdo in SeaChart.AllZdos())
            {
                Vector3 p = zdo.GetPosition();
                if (p.y < HallHeight - 150f || p.y > HallHeight + 400f || Utils.DistanceXZ(p, old) > 400f) continue;
                there.Add(zdo);
            }
            Vector3 shift = new Vector3(to.x - old.x, 0f, to.z - old.z);
            int moved = 0, cleared = 0;
            foreach (ZDO zdo in there)
            {
                GameObject prefab = ZNetScene.instance.GetPrefab(zdo.GetPrefab());
                if (prefab == null || zdo.GetLong(ZDOVars.s_creator, 0L) != 0L) continue;
                bool kept = prefab.GetComponent<ItemDrop>() != null || prefab.GetComponent<TombStone>() != null || Holds(prefab, zdo);
                if (kept && prefab.GetComponent<Character>() == null) { zdo.SetOwner(ZDOMan.GetSessionID()); zdo.SetPosition(zdo.GetPosition() + shift); moved++; }
                else if (hallKinds.Contains(zdo.GetPrefab())) { zdo.SetOwner(ZDOMan.GetSessionID()); ZDOMan.instance.DestroyZDO(zdo); cleared++; }
            }
            if (moved + cleared > 0) Plugin.Log.LogInfo("Rán's price: over the whirlpool's old place, " + cleared + " pieces of halls made twice cleared, " + moved + " things left there moved to the new one");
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
            // (2.3.2: the game keeps one place to a zone. Where something else already stood in the whirlpool's
            // zone, the hall was built but never listed, so it was built again every 10 seconds, one over another.
            // Now the whirlpool moves to the nearest open sea with a zone of its own, and the hall goes there.)
            if (ZoneTaken(spot))
            {
                Vector3 free;
                if (!FreeSeaNear(spot, out free)) { Plugin.Log.LogWarning("Ægir's hall: no free open sea near the whirlpool at " + spot.ToString("F0")); aegirWait = 600f; return; }
                ClearOldHall(spot, free);
                Kolga.MovePool(free);
                Plugin.Log.LogInfo("Rán's price: the whirlpool's zone at " + spot.ToString("F0") + " has another place in it; the whirlpool moved to " + free.ToString("F0"));
                return; // (the hall goes there next time round)
            }
            HashSet<Vector2s> generated = generatedZonesV != null ? generatedZonesV.GetValue(zones) as HashSet<Vector2s> : null;
            bool now = generated != null && generated.Contains(ZoneSystem.GetZone(spot));
            if (now) { if (!BuildLocationNow(location, 4242, spot, Quaternion.identity)) { aegirWait = 120f; return; } }
            else registerValhalla.Invoke(zones, new object[] { location, spot, false });
            Plugin.Log.LogInfo("Rán's price: Ægir's hall placed under the whirlpool at " + spot.ToString("F0") + (now ? " (built now)" : " (built when its zone is)"));
        }
    }

    // The hall's own weathers: the game's sunken crypt's (its dripping), or its clear weather's, made sea-green,
    // no music of their own. Three, turning by the world's clock, the same for everyone there, each melting into
    // the next over most of a minute (2.1.44, the user's wish: weathers of the hall's own):
    // - the deep's usual murk;
    // - a murky current: thicker, darker, the weed swaying harder;
    // - still, clear water: thinner, brighter, the light reaching further;
    // - the glowing dark (2.1.47): near black, the light from above all but gone, the motes in the water glowing.
    // (2.1.47: the user saw little difference between them at first; SeaMood makes the water itself change too)
    [HarmonyPatch(typeof(EnvMan), "Awake")]
    static class AegirHallWeather
    {
        internal const string Name = "IoV_AegirHall";
        internal const string Murk = "IoV_AegirHall_Murk";
        internal const string Clear = "IoV_AegirHall_Clear";
        internal const string Glow = "IoV_AegirHall_Glow";
        // the Heart given back (the user's, 2026-11-27): the light come back down to the sea floor, for good: clear
        // water, the light from above warm and gold
        internal const string Lit = "IoV_AegirHall_Lit";

        // (each turn's weather, and for how long, seconds: about nineteen minutes round)
        static readonly string[] Turns = { Name, Murk, Name, Clear, Name, Glow };
        static readonly float[] Takes = { 300f, 200f, 200f, 240f, 180f, 240f };

        // iov_p3 weather (development): one held, to look at, till let go (auto); with nothing, the next one in turn
        static string held;

        internal static void Hold(string which, Terminal context)
        {
            string[] all = { Name, Murk, Clear, Glow, Lit };
            switch (which)
            {
                case "usual": held = Name; break;
                case "murk": held = Murk; break;
                case "clear": held = Clear; break;
                case "glow": held = Glow; break;
                case "lit": held = Lit; break;
                case "auto": held = null; break;
                default: held = all[(System.Array.IndexOf(all, held ?? Now()) + 1) % all.Length]; break;
            }
            context.AddString(held == null ? "Ægir's hall: its weather turns by the clock again (now " + Now() + ")." : "Ægir's hall: weather held at " + held + " (iov_p3 weather auto to let it turn).");
        }

        internal static string Now()
        {
            if (held != null) return held;
            if (RanPrice.Gave) return Lit; // (no more turning: the light is back)
            double now = ZNet.instance != null ? ZNet.instance.GetTimeSeconds() : Time.time;
            float total = 0f;
            foreach (float s in Takes) total += s;
            float into = (float)(now % total);
            for (int i = 0; i < Turns.Length; i++)
            {
                if (into < Takes[i]) return Turns[i];
                into -= Takes[i];
            }
            return Name;
        }

        internal static bool Mine(string name) { return name == Name || name == Murk || name == Clear || name == Glow || name == Lit; }

        static void Postfix(EnvMan __instance)
        {
            Made(__instance, Name, 0.022f, new Color(0.15f, 0.32f, 0.33f), 0.6f, 0.1f, 0.25f);
            Made(__instance, Murk, 0.048f, new Color(0.08f, 0.18f, 0.18f), 0.35f, 0.35f, 0.6f);
            Made(__instance, Clear, 0.009f, new Color(0.24f, 0.46f, 0.46f), 0.95f, 0.03f, 0.1f);
            Made(__instance, Glow, 0.03f, new Color(0.04f, 0.09f, 0.11f), 0.18f, 0.08f, 0.18f);
            Made(__instance, Lit, 0.008f, new Color(0.34f, 0.42f, 0.32f), 1.1f, 0.03f, 0.1f, new Color(1f, 0.88f, 0.6f));
        }

        static void Made(EnvMan __instance, string Name, float density, Color amb, float intensity, float windMin, float windMax, Color? sun = null)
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
            env.m_alwaysDark = false; // (2.1.41: a sea floor you walk on, seen some way off; the box was lit by its lamps)
            env.m_snowBuildup = 0f;
            Color fog = SeaGlass.FogColour, light = sun ?? new Color(0.45f, 0.8f, 0.8f); // (one fog colour: the murk all round is painted in it)
            env.m_ambColorDay = env.m_ambColorNight = amb;
            env.m_sunColorMorning = env.m_sunColorDay = env.m_sunColorEvening = env.m_sunColorNight = light;
            env.m_lightIntensityDay = env.m_lightIntensityNight = intensity;
            env.m_fogColorMorning = env.m_fogColorDay = env.m_fogColorEvening = env.m_fogColorNight = fog;
            env.m_fogColorSunMorning = env.m_fogColorSunDay = env.m_fogColorSunEvening = env.m_fogColorSunNight = fog;
            env.m_fogDensityMorning = env.m_fogDensityDay = env.m_fogDensityEvening = env.m_fogDensityNight = density;
            env.m_windMin = windMin; env.m_windMax = windMax; // (the current: the plants sway in it)
            env.m_psystems = new GameObject[0];
            env.m_envObject = null;
            env.m_rainCloudAlpha = 0f;
            env.m_ambientList = "";
            if (from == null) env.m_ambientLoop = null; // (the clear sky's own sounds don't belong down here)
            env.m_musicMorning = env.m_musicDay = env.m_musicEvening = env.m_musicNight = "";
            __instance.AppendEnvironment(env);
            Plugin.Debug("Ægir's hall: weather " + Name + " made from " + source.m_name + ", its sound " + (env.m_ambientLoop != null ? env.m_ambientLoop.name : "none") +
                (Name == AegirHallWeather.Name ? "; the game's weathers: " + string.Join(", ", names.ToArray()) : ""));
        }
    }

    // On the hall's floor (each client's copy): while this client's player is in the hall, its weather, the hall's
    // name as they come in, and a fall caught; nothing built in it.
    class AegirHallHere : MonoBehaviour
    {
        static readonly List<AegirHallHere> all = new List<AegirHallHere>();
        bool inside;
        float nextCheck, nameAt = -1f;
        const string NamedKey = "iovp3hallnamed"; // (+ the world's id: this player has been shown its name)

        void OnEnable() { if (!all.Contains(this)) all.Add(this); }

        // (any hall floor this client has loaded: the development photo tour's)
        internal static Transform AnyFloor() { foreach (AegirHallHere h in all) if (h != null) return h.transform; return null; }
        void OnDisable() { all.Remove(this); }

        bool Within(Vector3 world, float margin)
        {
            Vector3 p = transform.InverseTransformPoint(world);
            return new Vector2(p.x, p.z).magnitude < IsletBuilder.SeabedRim + margin &&
                p.y > -30f && p.y < IsletBuilder.SurfaceUp + 10f;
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
            bool now = Within(player.transform.position, 30f); // (well past the floor's edge: one who walks off it is still caught)
            if (now && !inside)
            {
                inside = true;
                nameAt = -1f;
                Apply(true);
                Plugin.Debug("Ægir's hall: in");
            }
            else if (!now && inside)
            {
                inside = false;
                Apply(false);
                Plugin.Debug("Ægir's hall: out");
            }
            if (!inside) return;
            // the hall's name, once you're there (2.1.36 showed it on the dark screen of the way down, and again each
            // time: now once the screen has cleared, and the first time only, as the game names a land)
            if (!player.IsTeleporting() && !RanPrice.Seen(player, NamedKey))
            {
                if (nameAt < 0f) nameAt = Time.time + 1.5f;
                else if (Time.time >= nameAt)
                {
                    RanPrice.See(player, NamedKey);
                    if (MessageHud.instance != null) MessageHud.instance.ShowBiomeFoundMsg(Localization.instance.Localize("$iov_p3_hall"), true);
                }
            }
            Vector3 here = transform.InverseTransformPoint(player.transform.position);
            // off the floor's edge up its slope, or fallen through: back where you came down
            if ((here.y < -12f || new Vector2(here.x, here.z).magnitude > IsletBuilder.SeabedRim - 3f) && !player.IsTeleporting()) Catch(player);
            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + 1f;
                Apply(true); // (again now and then: other things may set the weather meanwhile)
            }
        }

        // While here: the hall's weather of the moment (melting slowly from one to the next once you've arrived),
        // its music (RanMusic: the deep's own, looped, soft in and out), its name on the map. All put back on leaving.
        internal static bool Here;
        float arrivedAt, savedTransition = -1f;
        bool playing;

        void Apply(bool on)
        {
            EnvMan env = EnvMan.instance;
            Here = on;
            if (env != null)
            {
                if (on)
                {
                    if (savedTransition < 0f) { savedTransition = env.m_transitionDuration; arrivedAt = Time.time; }
                    if (Time.time > arrivedAt + 10f) env.m_transitionDuration = 50f;
                    env.SetForceEnvironment(AegirHallWeather.Now());
                }
                else
                {
                    env.SetForceEnvironment("");
                    if (savedTransition >= 0f) { env.m_transitionDuration = savedTransition; savedTransition = -1f; }
                }
            }
            // (the hall's own till the choice is made there; then the end's, RanMusic: Want does nothing for the same)
            if (on) { RanMusic.Want(RanPrice.Gave ? RanMusic.AegirGave : RanPrice.Kept ? RanMusic.AegirKept : RanMusic.AegirHall); playing = true; }
            else if (playing) { RanMusic.Want(null); playing = false; }
        }

        // the hall's name on the map (as Valhalla's), not the land's over it
        [HarmonyPatch(typeof(Minimap), "UpdateBiome")]
        static class MinimapName
        {
            static bool named;
            static readonly System.Reflection.FieldInfo shown = AccessTools.Field(typeof(Minimap), "m_biome");

            // (here, the game's own naming isn't run at all: the land far below changes under you as you walk, and
            // each change set the small name pulsing, so it moved about, the user saw in 2.1.46)
            static bool Prefix(Minimap __instance)
            {
                if (Here)
                {
                    string name = Localization.instance != null ? Localization.instance.Localize("$iov_p3_hall") : "Ægir's Hall";
                    if (__instance.m_biomeNameSmall != null && __instance.m_biomeNameSmall.text != name) __instance.m_biomeNameSmall.text = name;
                    if (__instance.m_biomeNameLarge != null && __instance.m_biomeNameLarge.text != name) __instance.m_biomeNameLarge.text = name;
                    named = true;
                    return false;
                }
                if (named)
                {
                    named = false;
                    if (shown != null) shown.SetValue(__instance, shown.FieldType.IsValueType ? System.Activator.CreateInstance(shown.FieldType) : null);
                }
                return true;
            }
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

    // A water pane in one of the hall's openings: its two layers of water move, crossing, each by its own mesh's
    // texture coordinates (the see-through shader takes no texture offset: 2.1.37's stood still). Its textures
    // are made here too, with the sea beyond's.
    class SeaGlass : MonoBehaviour
    {
        public float width = 4f, height = 4f; // (public: the hall's copy keeps them)
        public float tile = 3.5f;             // metres of water to one texture
        static Material window, door;
        static Texture2D ripple, deep, bed, above;
        Mesh[] meshes;
        Vector3[][] corners;
        Vector2[][] uvs;

        void Start()
        {
            MeshFilter[] filters = GetComponentsInChildren<MeshFilter>(true);
            meshes = new Mesh[filters.Length];
            corners = new Vector3[filters.Length][];
            uvs = new Vector2[filters.Length][];
            for (int i = 0; i < filters.Length; i++)
            {
                meshes[i] = filters[i].mesh; // (each its own copy)
                corners[i] = meshes[i].vertices;
                uvs[i] = new Vector2[corners[i].Length];
            }
        }

        void Update()
        {
            if (meshes == null) return;
            float t = Time.time;
            for (int i = 0; i < meshes.Length; i++)
            {
                Mesh m = meshes[i];
                if (m == null) continue;
                // the back layer drifts up slowly, the front one sways across and up a little quicker, finer
                float scale = i == 0 ? 1f : 1.6f;
                Vector2 drift = i == 0 ? new Vector2(Mathf.Sin(t * 0.21f) * 0.08f, t * 0.06f) : new Vector2(t * 0.05f, t * 0.035f + Mathf.Sin(t * 0.33f) * 0.05f);
                Vector3[] v = corners[i];
                Vector2[] u = uvs[i];
                for (int k = 0; k < v.Length; k++)
                {
                    // a quad's own corners (-0.5..0.5) to metres of this pane; any other mesh (the sea's surface, a
                    // disc flat in x and z) is in metres already
                    Vector2 c = v.Length == 4 ? new Vector2((v[k].x + 0.5f) * width, (v[k].y + 0.5f) * height) : new Vector2(v[k].x, v[k].z);
                    u[k] = c / tile * scale + drift;
                }
                m.uv = u;
            }
        }

        void OnDestroy()
        {
            if (meshes != null) foreach (Mesh m in meshes) if (m != null) Destroy(m);
        }

        internal static Material Material(bool isDoor)
        {
            if (isDoor && door != null) return door;
            if (!isDoor && window != null) return window;
            Material m = new Material(ValhallaClouds.Sprite());
            m.mainTexture = Ripple();
            // (clearer than 2.1.37's, so the sea and what swims in it show through; the way out a little brighter)
            m.color = isDoor ? new Color(0.5f, 0.9f, 0.95f, 0.5f) : new Color(0.4f, 0.8f, 0.85f, 0.32f);
            m.renderQueue = 3050;
            if (isDoor) door = m; else window = m;
            return m;
        }

        static Texture2D Make(int size, System.Func<float, float, Color> pixel, TextureWrapMode wrap)
        {
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++) px[y * size + x] = pixel((x + 0.5f) / size, (y + 0.5f) / size);
            t.SetPixels(px);
            t.Apply(true, false);
            t.wrapMode = wrap;
            return t;
        }

        // (tiling noise: the same at both edges)
        static float Tiling(float u, float v, float scale, float seed)
        {
            float a = Mathf.PerlinNoise(u * scale + seed, v * scale + seed), b = Mathf.PerlinNoise((u - 1f) * scale + seed, v * scale + seed);
            float c = Mathf.PerlinNoise(u * scale + seed, (v - 1f) * scale + seed), d = Mathf.PerlinNoise((u - 1f) * scale + seed, (v - 1f) * scale + seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        // Moving water: soft light bands and darker swirls, mostly clear.
        static Texture2D Ripple()
        {
            if (ripple != null) return ripple;
            ripple = Make(256, (u, v) =>
            {
                float n = Tiling(u, v, 6f, 3.3f), m = Tiling(u, v, 14f, 8.1f);
                float band = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(n - 0.5f) * 6f), 2f);
                float shade = Mathf.Lerp(0.6f, 1f, m);
                return new Color(shade, shade, shade, Mathf.Clamp01(0.35f + band * 0.5f + (m - 0.5f) * 0.3f));
            }, TextureWrapMode.Repeat);
            return ripple;
        }

        // The sea seen through: lighter toward the surface, dark below, faint drifting light.
        internal static Texture2D Deep()
        {
            if (deep != null) return deep;
            deep = Make(128, (u, v) =>
            {
                float n = Tiling(u, v, 5f, 1.7f);
                Color c = Color.Lerp(new Color(0.01f, 0.06f, 0.08f), new Color(0.07f, 0.3f, 0.34f), Mathf.Pow(v, 1.4f));
                return c * (0.85f + 0.3f * n);
            }, TextureWrapMode.Clamp);
            return deep;
        }

        internal static Texture2D Bed()
        {
            if (bed != null) return bed;
            bed = Make(128, (u, v) =>
            {
                float n = Tiling(u, v, 9f, 5.2f);
                return Color.Lerp(new Color(0.03f, 0.07f, 0.07f), new Color(0.09f, 0.14f, 0.12f), n);
            }, TextureWrapMode.Clamp);
            return bed;
        }

        internal static Texture2D Above()
        {
            if (above != null) return above;
            above = Make(128, (u, v) =>
            {
                float n = Tiling(u, v, 4f, 9.4f), r = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f));
                return Color.Lerp(new Color(0.06f, 0.26f, 0.3f), new Color(0.16f, 0.48f, 0.5f), Mathf.Clamp01((1f - r * 1.6f) * 0.6f + n * 0.4f));
            }, TextureWrapMode.Clamp);
            return above;
        }

        // ---- the sea floor's (AegirSeabed) ----

        static Material surface;
        static readonly Dictionary<int, Material> shafts = new Dictionary<int, Material>();
        static Texture2D shaftTex, bubbleTex;

        // The surface seen from below: bright moving water, drawn over the murk.
        internal static Material Surface()
        {
            if (surface != null) return surface;
            surface = new Material(ValhallaClouds.Sprite());
            surface.mainTexture = Ripple();
            surface.color = new Color(0.55f, 0.92f, 0.95f, 0.55f);
            surface.renderQueue = 2650; // (after the murk beyond, before the shafts)
            return surface;
        }

        // The murk all round: dark below, the fog's own colour (AegirHallWeather) at the floor's height, lighter up
        // to the surface; and the lid over it, in the surface's light.
        internal static readonly Color FogColour = new Color(0.025f, 0.12f, 0.14f), LidColour = new Color(0.13f, 0.4f, 0.44f);

        internal static Material Murk(float low, float high)
        {
            Texture2D t = new Texture2D(4, 256, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            Color dark = new Color(0.008f, 0.04f, 0.05f), top = new Color(0.12f, 0.38f, 0.42f);
            for (int y = 0; y < 256; y++)
            {
                float h = Mathf.Lerp(low, high, (y + 0.5f) / 256f);
                Color c = h < 0f ? Color.Lerp(dark, FogColour, Mathf.SmoothStep(0f, 1f, (h - low) / -low)) : Color.Lerp(FogColour, top, Mathf.Pow(h / high, 1.3f));
                for (int x = 0; x < 4; x++) t.SetPixel(x, y, c);
            }
            t.Apply();
            Material m = new Material(ValhallaClouds.Sprite());
            m.mainTexture = t;
            m.renderQueue = 2600;
            return m;
        }

        internal static Material Lid()
        {
            Material m = new Material(ValhallaClouds.Sprite());
            m.mainTexture = Texture2D.whiteTexture;
            m.color = LidColour;
            m.renderQueue = 2600;
            return m;
        }

        // A shaft of light: bright at its top, fading downwards, soft at both sides.
        internal static Material Shaft(float strength)
        {
            int key = Mathf.RoundToInt(strength * 100f);
            Material m;
            if (shafts.TryGetValue(key, out m)) return m;
            if (shaftTex == null)
                shaftTex = Make(64, (u, v) =>
                {
                    float side = Mathf.Sin(u * Mathf.PI);
                    float down = Mathf.Pow(v, 1.6f) * Mathf.SmoothStep(0f, 0.25f, v);
                    return new Color(1f, 1f, 1f, side * side * down);
                }, TextureWrapMode.Clamp);
            m = new Material(ValhallaClouds.Sprite());
            m.mainTexture = shaftTex;
            m.color = new Color(ShaftColour.r, ShaftColour.g, ShaftColour.b, strength);
            m.renderQueue = 3000;
            shafts[key] = m;
            return m;
        }

        internal static readonly Color ShaftColour = new Color(0.7f, 0.95f, 1f), ShaftGold = new Color(1f, 0.86f, 0.5f);

        // Every shaft's light at a share of its own, in a colour (the weather's: SeaMood).
        internal static void ShaftsAt(float share, Color? tint = null)
        {
            Color t = tint ?? ShaftColour;
            foreach (KeyValuePair<int, Material> kv in shafts)
                if (kv.Value != null) kv.Value.color = new Color(t.r, t.g, t.b, Mathf.Clamp01(kv.Key / 100f * share));
        }

        // A bubble: a bright rim, a clear middle, a glint.
        internal static Texture2D Bubble()
        {
            if (bubbleTex != null) return bubbleTex;
            bubbleTex = Make(32, (u, v) =>
            {
                float r = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
                float rim = Mathf.Clamp01(1f - Mathf.Abs(r - 0.8f) * 6f);
                float glint = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(u, v), new Vector2(0.36f, 0.64f)) * 9f);
                return new Color(1f, 1f, 1f, r > 1f ? 0f : Mathf.Max(Mathf.Max(rim, glint), 0.12f));
            }, TextureWrapMode.Clamp);
            return bubbleTex;
        }
    }

    // A creature of the game's going round the hall outside, in the sea (its fields public: the hall's copy keeps
    // them). Alive about it (2.1.38's serpents slid round stiff, "as if brainless", the user said): its own swimming
    // played, its pace waxing and waning, rising and sinking slowly, its head swinging side to side and dipping
    // as it climbs or dives.
    class HallSwimmer : MonoBehaviour
    {
        public float rx, rz, y, speed, phase, round = 0.25f, bob = 0.8f, sway = 8f, cx, cz;
        public float clearance = 1.5f, wiggle = 1.1f; // (above whatever's under it; how quick its body swings)
        public float animSpeed = 1f;                  // (its swimming played at this speed: the game's own blends by it)
        public bool overFloor;                        // (a small one low down: keeps over the floor's own smooth rise and fall only, not every rock and weed)
        Animator[] animators;
        string[] speedParams;
        bool logged;
        float height = float.NaN, halfLength = 1f, below, rising;
        static int groundMask;

        void Start()
        {
            // its body: the game's own (kept, solid: Swimmer), or, for one without, a capsule along its length as it
            // stands now; on the creatures' layer (not the ground's, which its own look down is for). And how far
            // its body hangs below its middle (2.1.42 kept the bone-mawed ones' middle clear of the floor while
            // their bodies, hanging under it, went through)
            List<Collider> own = new List<Collider>();
            foreach (Collider c in GetComponentsInChildren<Collider>(true)) if (!c.isTrigger) own.Add(c);
            Bounds b = new Bounds(transform.position, Vector3.zero);
            bool any = false;
            if (own.Count > 0)
                foreach (Collider c in own) { if (!any) { b = c.bounds; any = true; } else b.Encapsulate(c.bounds); }
            Bounds look = b;
            bool seen = false;
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                if (!seen) { look = r.bounds; seen = true; } else look.Encapsulate(r.bounds);
            }
            if (!any) b = look;
            if (seen) b.Encapsulate(look); // (how far it reaches, drawn or solid)
            Vector3 size = Quaternion.Inverse(transform.rotation) * b.size;
            size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            halfLength = Mathf.Max(0.3f, Mathf.Max(size.x, size.z) * 0.5f);
            below = Mathf.Max(0f, transform.position.y - b.min.y);
            if (own.Count == 0 && seen)
            {
                CapsuleCollider body = gameObject.AddComponent<CapsuleCollider>();
                body.direction = size.z >= size.x ? 2 : 0;
                body.height = halfLength * 2f / Mathf.Max(0.01f, transform.lossyScale.x);
                body.radius = Mathf.Max(0.15f, Mathf.Min(size.y, Mathf.Min(size.x, size.z)) * 0.45f) / Mathf.Max(0.01f, transform.lossyScale.x);
                body.center = transform.InverseTransformPoint(look.center);
                gameObject.layer = LayerMask.NameToLayer("character");
            }
            if (GetComponent<Rigidbody>() == null)
            {
                Rigidbody rb = gameObject.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.useGravity = false;
            }
            if (groundMask == 0) groundMask = LayerMask.GetMask("static_solid", "Default", "piece", "terrain");
            animators = GetComponentsInChildren<Animator>(true);
            speedParams = new string[animators.Length];
            List<string> names = new List<string>();
            for (int i = 0; i < animators.Length; i++)
            {
                Animator an = animators[i];
                if (an == null || an.runtimeAnimatorController == null) continue;
                foreach (AnimatorControllerParameter p in an.parameters)
                {
                    names.Add(p.name + ":" + p.type);
                    if (p.type == AnimatorControllerParameterType.Float && (p.name == "forward_speed" || (speedParams[i] == null && p.name.IndexOf("speed", System.StringComparison.OrdinalIgnoreCase) >= 0 && p.name.IndexOf("side", System.StringComparison.OrdinalIgnoreCase) < 0 && p.name.IndexOf("turn", System.StringComparison.OrdinalIgnoreCase) < 0)))
                        speedParams[i] = p.name;
                    // (not the bone-mawed ones' "underwater": with it, slow, they tossed their heads, 2.1.42)
                    if (p.type == AnimatorControllerParameterType.Bool && (p.name == "inWater" || p.name == "swimming")) an.SetBool(p.name, true);
                }
            }
            if (!logged)
            {
                logged = true;
                Plugin.Debug("Ægir's hall: " + name + " swims by " + string.Join(", ", System.Array.ConvertAll(speedParams, s => s ?? "-")) + " (its animator has " + string.Join(", ", names.ToArray()) +
                    "); " + halfLength.ToString("F1") + " m to either end, " + below.ToString("F1") + " m hanging below, its own body " + (own.Count > 0 ? "kept" : "made"));
            }
        }

        void Update()
        {
            float t = Time.time;
            // (the pace: its own, sometimes half again as quick, sometimes half as slow)
            float a = phase + speed * (t + 4f * Mathf.Sin(t * 0.12f + phase));
            float pace = 1f + 0.48f * Mathf.Cos(t * 0.12f + phase);
            Vector3 at = Path(a, t), ahead = Path(a + 0.015f * Mathf.Sign(speed), t + 0.5f);
            // never into the floor or what stands on it (2.1.41's went through the ground and the rocks): the
            // highest thing under its head, middle and tail, and it keeps its clearance over that, rising and
            // sinking smoothly
            Vector3 way = ahead - at;
            Vector3 dir = new Vector3(way.x, 0f, way.z).normalized, along = dir * halfLength;
            // (and well ahead, so it rises before a rock, not at it: 2.1.42 jumped up at the last moment, and the
            // user felt the swimmers "start over" now and then)
            float floor = Mathf.Max(Mathf.Max(Under(at), Under(at + along)), Mathf.Max(Under(at - along), Under(at + along * 2f + dir * 4f))) + clearance + below;
            float want = Mathf.Max(at.y, floor);
            float before = float.IsNaN(height) ? want : height;
            height = float.IsNaN(height) ? want : Mathf.Lerp(height, want, Mathf.Clamp01(Time.deltaTime * 0.9f));
            if (height < floor - clearance * 0.8f) height = floor - clearance * 0.8f;
            // (its nose up as it climbs and down as it sinks, by how fast, eased: no jerks)
            float dt = Mathf.Max(0.001f, Time.deltaTime);
            rising = Mathf.Lerp(rising, (height - before) / dt, Mathf.Clamp01(dt * 2f));
            at.y = height;
            transform.localPosition = at;
            float flat = new Vector2(way.x, way.z).magnitude / 0.5f; // (metres a second, about: the ahead point is half a second on)
            if (flat > 0.0001f)
            {
                // (its body swinging side to side as it swims: a fish's quick, a serpent's slow)
                float yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg + sway * Mathf.Sin(t * wiggle + phase * 3f);
                float pitch = Mathf.Clamp(-Mathf.Atan2(rising, flat) * Mathf.Rad2Deg * 0.7f, -25f, 25f);
                transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
            }
            if (animators != null)
                for (int i = 0; i < animators.Length; i++)
                    if (animators[i] != null && speedParams[i] != null) animators[i].SetFloat(speedParams[i], animSpeed * (0.6f + 0.6f * pace));
        }

        // The height (in the hall's space) of the highest solid thing under a point, or far down if none.
        float Under(Vector3 local)
        {
            // (2.1.46's fish bobbed up and down over every weed bed and tree they passed: the small ones go by the floor itself)
            if (overFloor) return IsletBuilder.SeabedAt(local.x, local.z);
            Transform frame = transform.parent;
            if (frame == null) return -100f;
            Vector3 world = frame.TransformPoint(new Vector3(local.x, 80f, local.z));
            RaycastHit hit;
            if (Physics.Raycast(world, Vector3.down, out hit, 200f, groundMask, QueryTriggerInteraction.Ignore))
                return frame.InverseTransformPoint(hit.point).y;
            return -100f;
        }

        // A rounded rectangle about the hall, walked at an even pace (a turn, 2π, once round): straight along the
        // sides, a quarter circle at each corner, out past the walls' corners as along them.
        Vector3 Path(float turn, float t)
        {
            float r = Mathf.Min(rx, rz) * round, a = rx - r, b = rz - r;
            float[] lengths = { 2f * b, Mathf.PI * r * 0.5f, 2f * a, Mathf.PI * r * 0.5f, 2f * b, Mathf.PI * r * 0.5f, 2f * a, Mathf.PI * r * 0.5f };
            float total = 0f;
            foreach (float l in lengths) total += l;
            float d = Mathf.Repeat(turn / (Mathf.PI * 2f), 1f) * total;
            int seg = 0;
            while (seg < 7 && d > lengths[seg]) { d -= lengths[seg]; seg++; }
            float f = lengths[seg] > 0f ? d / lengths[seg] : 0f;
            float x, z;
            switch (seg)
            {
                case 0: x = rx; z = Mathf.Lerp(-b, b, f); break;
                case 2: x = Mathf.Lerp(a, -a, f); z = rz; break;
                case 4: x = -rx; z = Mathf.Lerp(b, -b, f); break;
                case 6: x = Mathf.Lerp(-a, a, f); z = -rz; break;
                default:
                    {
                        // corners: about (±a, ±b), from the side before to the side after
                        float start = (seg / 2) * 90f, angle = (start + f * 90f) * Mathf.Deg2Rad;
                        float ox = seg == 1 || seg == 7 ? a : -a, oz = seg == 1 || seg == 3 ? b : -b;
                        x = ox + Mathf.Cos(angle) * r;
                        z = oz + Mathf.Sin(angle) * r;
                        break;
                    }
            }
            return new Vector3(cx + x, y + Mathf.Sin(t * 0.17f + phase * 2f) * bob + Mathf.Sin(turn * 3.1f) * 0.3f, cz + z);
        }
    }

    // The way back up: the sea door in the hall's south wall. Used, it takes you up beside your ship.
    class AegirExit : MonoBehaviour, Hoverable, Interactable
    {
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
