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
            try { AegirShell(); AegirFurnish(); }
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
        // face: nothing to turn wrong), lit by cold sea-green lights along the walls. Through openings in the walls
        // the sea outside is seen (2.1.37, the user asked: we're under the sea), each held back by a pane of
        // water; the south one, tall, behind where you come down, is the way back up (AegirExit; 2.1.36's small
        // whirlpool on the floor the user didn't like, there or as it looked).
        static void AegirShell()
        {
            float hw = AegirHalfWidth, hl = AegirHalfLength, h = AegirWallHeight;
            const float t = 1f;
            Slab(-hw, hw, -hl, hl, -t, t);                     // the floor, its top at 0
            Slab(-hw - t, hw + t, -hl - t, hl + t, h, t);      // the roof
            // (tiles along each wall, three rows up; the openings are tiles left out: {from, to, lowest row, highest row})
            TiledWall(-hw - t, hw + t, hl, hl + t, h, 8, 3, new[] { new[] { 3, 4, 1, 1 } }, -1);           // north: a wide window
            TiledWall(-hw - t, hw + t, -hl - t, -hl, h, 8, 3, new[] { new[] { 3, 4, 0, 1 } }, 0);          // south: the sea door
            TiledWall(hw, hw + t, -hl, hl, h, 10, 3, new[] { new[] { 2, 2, 1, 1 }, new[] { 4, 5, 1, 1 }, new[] { 7, 7, 1, 1 } }, -1); // east
            TiledWall(-hw - t, -hw, -hl, hl, h, 10, 3, new[] { new[] { 2, 2, 1, 1 }, new[] { 4, 5, 1, 1 }, new[] { 7, 7, 1, 1 } }, -1); // west
            Color sea = new Color(0.25f, 0.85f, 0.8f);
            foreach (float z in new[] { -12f, 0f, 12f })
                foreach (float side in new[] { -1f, 1f })
                    HallLight(new Vector3(side * (hw - 2f), 6f, z), sea, 16f, 1.3f);
            HallLight(new Vector3(0f, h - 2f, 0f), new Color(0.2f, 0.5f, 0.6f), 26f, 0.6f);
            HallLight(new Vector3(0f, 3.5f, -hl + 1.2f), sea, 8f, 1.2f); // (on the sea door)
            SeaBeyond(hw + t, hl + t, h);
        }

        // A wall in n tiles along it and rows up to its height, some left open (filled with a water pane): the
        // opening numbered `door` is the way out.
        static void TiledWall(float x0, float x1, float z0, float z1, float height, int n, int rows, int[][] open, int door)
        {
            bool alongX = x1 - x0 > z1 - z0;
            float from = alongX ? x0 : z0, len = alongX ? x1 - x0 : z1 - z0, step = len / n, rh = height / rows;
            float mid = alongX ? (z0 + z1) * 0.5f : (x0 + x1) * 0.5f, thick = alongX ? z1 - z0 : x1 - x0;
            for (int i = 0; i < n; i++)
                for (int r = 0; r < rows; r++)
                {
                    bool gap = false;
                    foreach (int[] o in open) if (i >= o[0] && i <= o[1] && r >= o[2] && r <= o[3]) gap = true;
                    if (gap) continue;
                    float c = from + step * (i + 0.5f);
                    Block(alongX ? new Vector3(c, r * rh, mid) : new Vector3(mid, r * rh, c), alongX ? step : thick, rh, alongX ? thick : step);
                }
            for (int k = 0; k < open.Length; k++)
            {
                int[] o = open[k];
                float c = from + step * (o[0] + o[1] + 1) * 0.5f, w = step * (o[1] - o[0] + 1), y0 = o[2] * rh, y1 = (o[3] + 1) * rh;
                SeaPane(alongX ? new Vector3(c, (y0 + y1) * 0.5f, mid) : new Vector3(mid, (y0 + y1) * 0.5f, c), w, y1 - y0, thick, alongX, k == door);
            }
        }

        // A pane of the sea standing in an opening: moving water you see through, solid to the touch.
        static void SeaPane(Vector3 centre, float width, float height, float thick, bool alongX, bool door)
        {
            GameObject go = new GameObject(door ? "IoV_SeaDoor" : "IoV_SeaWindow");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = centre;
            go.transform.localRotation = alongX ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f);
            BoxCollider solid = go.AddComponent<BoxCollider>();
            solid.size = new Vector3(width, height, Mathf.Max(0.3f, thick * 0.5f));
            go.layer = LayerMask.NameToLayer("static_solid");
            // (two layers of moving water, crossing: SeaGlass moves them)
            for (int layer = 0; layer < 2; layer++)
            {
                GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = "IoV_Water" + layer;
                Object.DestroyImmediate(quad.GetComponent<Collider>());
                quad.transform.SetParent(go.transform, false);
                quad.transform.localPosition = new Vector3(0f, 0f, layer * 0.04f);
                quad.transform.localScale = new Vector3(width, height, 1f);
                Renderer r = quad.GetComponent<Renderer>();
                r.sharedMaterial = SeaGlass.Material(door);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            SeaGlass glass = go.AddComponent<SeaGlass>();
            glass.width = width;
            glass.height = height;
            if (door) go.AddComponent<AegirExit>();
            built++;
        }

        // The sea outside: deep water all round, well off the walls (lighter above, dark below, a sandy bed), drawn
        // behind everything; between, fish going round the hall close by, two sea serpents further out (Rán's
        // hounds), and far off, now and then, a leviathan passing in the murk (2.1.38, the user asked for the sea's
        // great beasts out there).
        static void SeaBeyond(float outX, float outZ, float h)
        {
            const float gap = 40f;
            float x = outX + gap, z = outZ + gap, low = -14f, high = h + 16f;
            Texture2D deep = SeaGlass.Deep();
            Backdrop(new Vector3(0f, (low + high) * 0.5f, z), new Vector3(0f, 180f, 0f), x * 2f, high - low, deep);
            Backdrop(new Vector3(0f, (low + high) * 0.5f, -z), Vector3.zero, x * 2f, high - low, deep);
            Backdrop(new Vector3(x, (low + high) * 0.5f, 0f), new Vector3(0f, -90f, 0f), z * 2f, high - low, deep);
            Backdrop(new Vector3(-x, (low + high) * 0.5f, 0f), new Vector3(0f, 90f, 0f), z * 2f, high - low, deep);
            Backdrop(new Vector3(0f, low, 0f), new Vector3(-90f, 0f, 0f), x * 2f, z * 2f, SeaGlass.Bed());
            Backdrop(new Vector3(0f, high, 0f), new Vector3(90f, 0f, 0f), x * 2f, z * 2f, SeaGlass.Above());
            string[] kinds = { "Fish1", "Fish2", "Fish3", "Fish5", "Fish6", "Fish8" };
            for (int i = 0; i < 9; i++)
                Swimmer(kinds[i % kinds.Length], null, 2.5f, outX + 2.5f + (i % 3) * 1.5f, outZ + 2.5f + (i % 3) * 1.5f, 1.5f + (i * 1.3f) % 8f,
                    (0.05f + (i % 4) * 0.015f) * (i % 2 == 0 ? 1f : -1f), i * 0.7f, 0.25f, 0.8f, 8f);
            // (2.1.39, the user's: two sea serpents and two of the burning sea's bone-mawed ones, each its own look,
            // near enough to be seen from inside, in the windows' height; 2.1.38's leviathan cut through the hall)
            Swimmer("Serpent", null, 1f, outX + 6f, outZ + 6f, 5f, 0.03f, 0f, 0.6f, 1.5f, 12f);
            Swimmer("Serpent", new HafgufaLooks.Palette { who = "IoV_HallSerpentRust", dark = new Color(0.05f, 0.02f, 0.015f), mid = new Color(0.32f, 0.12f, 0.06f),
                pale = new Color(0.85f, 0.58f, 0.36f), glow = new Color(1f, 0.55f, 0.25f), gloss = 0.5f, glowParts = false }, 1f, outX + 8.5f, outZ + 8.5f, 3f, -0.026f, 2.2f, 0.6f, 1.8f, 12f);
            Swimmer("BonemawSerpent", null, 0.8f, outX + 12f, outZ + 12f, 7f, -0.02f, 1.1f, 0.6f, 1.6f, 9f);
            Swimmer("BonemawSerpent", new HafgufaLooks.Palette { who = "IoV_HallBonemawSea", dark = new Color(0.015f, 0.07f, 0.055f), mid = new Color(0.12f, 0.38f, 0.3f),
                pale = new Color(0.7f, 0.95f, 0.85f), glow = new Color(0.5f, 1f, 0.8f), gloss = 0.55f }, 0.8f, outX + 16f, outZ + 16f, 2.5f, 0.017f, 3.4f, 0.6f, 2f, 9f);
        }

        // One of the game's creatures, still (its workings out), going round the hall on a rounded rectangle (an
        // ellipse cut the walls' corners: 2.1.37's fish swam in through them), in colours of its own if given.
        static void Swimmer(string name, HafgufaLooks.Palette look, float scale, float rx, float rz, float y, float speed, float phase, float round, float bob, float sway)
        {
            GameObject go = SkyProp(name, Vector3.zero, Vector3.zero);
            if (go == null) return;
            go.transform.localScale *= scale;
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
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

        // ---- 4b: what's in it (2.1.40, my draft: the user can't fill it, only set it right) ----
        //
        // Down the middle, between two rows of black marble pillars, the empty hook on its chain where the light
        // hung, a cold light falling on it from above. At the north end, on a dais, Ægir's great cauldron of ale,
        // lit from within by the brew, his fermenters and barrels about it. Along the walls what the sea has taken:
        // the wrecks of ships, their gold and silver spilled, the bones of the drowned. Cold blue fires.
        internal static readonly Vector3 HookAt = new Vector3(0f, 0f, 2f);
        const float HookLow = 2.7f; // (the hook's bottom, above the floor: within reach)
        static readonly Vector3 DaisAt = new Vector3(0f, 0f, 15.5f);
        const float DaisTop = 0.6f;

        static void AegirFurnish()
        {
            int before = built;
            float h = AegirWallHeight;
            // the pillars: a base, a shaft, a head, each a block (2.1.36's walls' marble; nothing to turn wrong)
            foreach (float x in new[] { -7.5f, 7.5f })
                foreach (float z in new[] { -10f, -3.5f, 3f, 9.5f })
                {
                    Block(new Vector3(x, 0f, z), 1.8f, 0.5f, 1.8f);
                    Block(new Vector3(x, 0.5f, z), 1.15f, h - 1.1f, 1.15f);
                    Block(new Vector3(x, h - 0.6f, z), 1.8f, 0.6f, 1.8f);
                }
            // cold blue fire along the aisle
            foreach (float side in new[] { -1f, 1f })
                foreach (float z in new[] { -6.75f, 6.25f })
                    Lamp("piece_brazierfloor02", "piece_brazierfloor01", new Vector3(side * 5.4f, 0f, z));

            Hook();

            // Ægir's dais, a step up to it, his cauldron in the middle, glowing with the brew
            Block(DaisAt, 14f, DaisTop, 6f);
            Block(new Vector3(0f, 0f, DaisAt.z - 3.5f), 6f, DaisTop * 0.5f, 1f);
            Vector3 top = new Vector3(0f, DaisTop, DaisAt.z);
            GameObject pot = SkyProp("piece_cauldron", top, Vector3.zero, false, go => go.transform.localScale *= 2.2f);
            if (pot != null)
            {
                foreach (ParticleSystem p in pot.GetComponentsInChildren<ParticleSystem>(true)) p.gameObject.SetActive(false);
                HallLight(new Vector3(0f, SkyBounds(pot).max.y - 0.4f, DaisAt.z), new Color(0.45f, 0.95f, 0.7f), 7f, 1.5f);
            }
            foreach (float side in new[] { -1f, 1f })
            {
                if (First("fermenter") != null) SkyProp("fermenter", new Vector3(side * 4.6f, DaisTop, DaisAt.z + 1.7f), new Vector3(0f, 180f, 0f));
                SkyProp("barrell", new Vector3(side * 6f, DaisTop, DaisAt.z - 1.2f), new Vector3(0f, side * 25f, 0f));
                SkyProp("barrell", new Vector3(side * 5.1f, DaisTop, DaisAt.z - 2f), new Vector3(0f, side * 70f, 0f));
                SkyProp("barrell", new Vector3(side * 6.2f, DaisTop, DaisAt.z + 0.1f), new Vector3(0f, side * 130f, 0f));
            }

            // what the sea has taken, along the walls (each kept inside the walls, whatever its size)
            Inside(SkyProp("shipwreck_vikingship_front", new Vector3(-10.2f, 0f, -9f), new Vector3(0f, 65f, 0f)));
            Inside(SkyProp("shipwreck_karve_bow", new Vector3(10.4f, 0f, -9.5f), new Vector3(0f, -35f, 0f)));
            Inside(SkyProp("shipwreck_karve_stern", new Vector3(10.6f, 0f, 4.5f), new Vector3(0f, 200f, 0f)));
            Inside(SkyProp("shipwreck_karve_bottomboards", new Vector3(-10.4f, 0f, 5f), new Vector3(0f, 8f, 0f)));
            Inside(SkyProp("shipwreck_karve_dragonhead", new Vector3(-10f, 0f, 12.2f), new Vector3(0f, 120f, 0f)));
            Inside(SkyProp("shipwreck_vikingship_mast1", new Vector3(11f, 0f, 14.5f), new Vector3(0f, 30f, 0f)));
            Spill(new Vector3(9.2f, 0f, -6.6f), 1.3f, 11);
            Spill(new Vector3(-9.4f, 0f, 2.4f), 1.1f, 8);
            Spill(new Vector3(-9.6f, 0f, -13f), 0.9f, 5);
            // the drowned
            Inside(SkyProp("crypt_skeleton_laying", new Vector3(-11.6f, 0f, -15f), new Vector3(0f, 90f, 0f)));
            Inside(SkyProp("Pickable_ForestCryptRemains01", new Vector3(8f, 0f, -16.8f), new Vector3(0f, 30f, 0f)));
            Inside(SkyProp("Pickable_ForestCryptRemains03", new Vector3(-11.2f, 0f, 8.6f), new Vector3(0f, 200f, 0f)));
            Inside(SkyProp("Pickable_ForestCryptRemains02", new Vector3(11.4f, 0f, -0.5f), new Vector3(0f, 110f, 0f)));
            Inside(SkyProp("skull_pile", new Vector3(11.6f, 0f, -14.5f), new Vector3(0f, 15f, 0f)));
            Inside(SkyProp("bone_stack", new Vector3(-11.6f, 0f, -4f), new Vector3(0f, 60f, 0f)));
            Inside(SkyProp("blackmarble_pile", new Vector3(11.4f, 0f, 9.5f), new Vector3(0f, 140f, 0f)));
            Inside(SkyProp("blackmarble_pile", new Vector3(-6.2f, 0f, -17.6f), new Vector3(0f, 20f, 0f)));
            Plugin.Log.LogInfo("Ægir's hall: " + (built - before) + " things in it");
        }

        // A thing kept within the walls (pushed in, if its size took it past them), and where it ended up logged.
        static void Inside(GameObject go)
        {
            if (go == null) return;
            const float margin = 0.3f;
            Bounds b = SkyBounds(go);
            float hx = AegirHalfWidth - margin, hz = AegirHalfLength - margin, dx = 0f, dz = 0f;
            if (b.max.x > hx) dx = hx - b.max.x;
            if (b.min.x < -hx) dx = -hx - b.min.x;
            if (b.max.z > hz) dz = hz - b.max.z;
            if (b.min.z < -hz) dz = -hz - b.min.z;
            if (dx != 0f || dz != 0f) go.transform.localPosition += new Vector3(dx, 0f, dz);
            b = SkyBounds(go);
            Plugin.Debug("Ægir's hall: " + go.name + " spans x " + b.min.x.ToString("F1") + ".." + b.max.x.ToString("F1") + ", z " + b.min.z.ToString("F1") + ".." + b.max.z.ToString("F1") +
                ", up to " + b.max.y.ToString("F1") + (dx != 0f || dz != 0f ? " (pushed in " + dx.ToString("F1") + ", " + dz.ToString("F1") + ")" : ""));
        }

        // The ships' gold and silver, spilled on the floor about a spot.
        static readonly string[] Riches = { "Coins", "Coins", "Coins", "Ruby", "AmberPearl", "Coins", "SilverNecklace", "Coins", "Amber", "Coins", "Ruby" };

        static void Spill(Vector3 at, float reach, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float a = i * 2.39996f, r = reach * Mathf.Sqrt((i + 0.5f) / count); // (a sunflower's spread)
                string name = Riches[i % Riches.Length];
                if (PrefabManager.Instance.GetPrefab(name) == null) continue;
                SkyProp(name, at + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), new Vector3(0f, i * 47f, 0f));
            }
        }

        // The empty hook where the light hung: a chain of iron links from the roof, a hook at its end within reach,
        // and a cold light falling on it from above. Made of shapes (links and the hook's curve), in the iron of
        // one of the game's pieces.
        static void Hook()
        {
            GameObject hook = new GameObject("IoV_Hook");
            hook.transform.SetParent(parent, false);
            hook.transform.localPosition = HookAt;
            Material iron = null;
            foreach (string source in new[] { "iron_grate", "piece_cauldron" })
            {
                GameObject prefab = PrefabManager.Instance.GetPrefab(source);
                Renderer r = prefab != null ? prefab.GetComponentInChildren<Renderer>(true) : null;
                if (r != null && r.sharedMaterial != null) { iron = r.sharedMaterial; break; }
            }
            // the links, from the roof down, each turned across the one before
            float roof = AegirWallHeight, end = HookLow + 0.75f;
            int n = 0;
            for (float y = roof - 0.08f; y > end; y -= 0.15f, n++)
                Shape(hook.transform, PrimitiveType.Capsule, new Vector3(0f, y, 0f), Quaternion.Euler(0f, n % 2 == 0 ? 0f : 90f, 0f), new Vector3(0.075f, 0.095f, 0.03f), iron);
            // the hook: a shank, then a curve round and up to its point
            Vector3 shankTop = new Vector3(0f, end, 0f), shankFoot = new Vector3(0f, HookLow + 0.3f, 0f);
            Segment(hook.transform, shankTop, shankFoot, 0.07f, iron);
            Vector3 centre = shankFoot + new Vector3(0.17f, 0f, 0f);
            Vector3 last = shankFoot;
            for (int i = 1; i <= 8; i++)
            {
                float a = (180f + i * 25f) * Mathf.Deg2Rad;
                Vector3 p = centre + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.17f;
                Segment(hook.transform, last, p, i < 8 ? 0.065f : 0.045f, iron);
                last = p;
            }
            // the light on it
            GameObject spot = new GameObject("IoV_HookLight");
            spot.transform.SetParent(hook.transform, false);
            spot.transform.localPosition = new Vector3(0f, roof - 0.5f, 0f);
            spot.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Light light = spot.AddComponent<Light>();
            light.type = LightType.Spot;
            light.spotAngle = 32f;
            light.range = 14f;
            light.intensity = 2.4f;
            light.color = new Color(0.75f, 0.95f, 1f);
            light.shadows = LightShadows.None;
            Plugin.Debug("Ægir's hall: the hook on " + n + " links, in " + (iron != null ? iron.name : "plain white (no iron found)"));
        }

        static void Segment(Transform under, Vector3 from, Vector3 to, float thick, Material material)
        {
            Vector3 d = to - from;
            Shape(under, PrimitiveType.Capsule, (from + to) * 0.5f, Quaternion.FromToRotation(Vector3.up, d), new Vector3(thick, d.magnitude * 0.5f + thick * 0.25f, thick), material);
        }

        static void Shape(Transform under, PrimitiveType kind, Vector3 at, Quaternion turn, Vector3 scale, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(kind);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(under, false);
            go.transform.localPosition = at;
            go.transform.localRotation = turn;
            go.transform.localScale = scale;
            Renderer r = go.GetComponent<Renderer>();
            if (material != null) r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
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
        float nextCheck, nameAt = -1f;
        const string NamedKey = "iovp3hallnamed"; // (+ the world's id: this player has been shown its name)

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

    // A water pane in one of the hall's openings: its two layers of water move, crossing, each by its own mesh's
    // texture coordinates (the see-through shader takes no texture offset: 2.1.37's stood still). Its textures
    // are made here too, with the sea beyond's.
    class SeaGlass : MonoBehaviour
    {
        public float width = 4f, height = 4f; // (public: the hall's copy keeps them)
        const float Tile = 3.5f;              // metres of water to one texture
        static Material window, door;
        static Texture2D ripple, deep, bed, above;
        Mesh[] meshes;
        readonly Vector2[] uv = new Vector2[4];
        static readonly Vector2[] Corners = { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };

        void Start()
        {
            MeshFilter[] filters = GetComponentsInChildren<MeshFilter>(true);
            meshes = new Mesh[filters.Length];
            for (int i = 0; i < filters.Length; i++) meshes[i] = filters[i].mesh; // (each its own copy)
        }

        void Update()
        {
            if (meshes == null) return;
            float t = Time.time;
            for (int i = 0; i < meshes.Length; i++)
            {
                Mesh m = meshes[i];
                if (m == null || m.vertexCount != 4) continue;
                // the back layer drifts up slowly, the front one sways across and up a little quicker, finer
                float scale = i == 0 ? 1f : 1.6f;
                Vector2 drift = i == 0 ? new Vector2(Mathf.Sin(t * 0.21f) * 0.08f, t * 0.06f) : new Vector2(t * 0.05f, t * 0.035f + Mathf.Sin(t * 0.33f) * 0.05f);
                Vector3[] v = m.vertices;
                for (int k = 0; k < 4; k++)
                {
                    // (the quad's own corners, -0.5..0.5, to metres of this pane)
                    Vector2 c = new Vector2((v[k].x + 0.5f) * width, (v[k].y + 0.5f) * height);
                    uv[k] = c / Tile * scale + drift;
                }
                m.uv = uv;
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
            Shader shader = ValhallaClouds.Find("Sprites/Default");
            Material m = new Material(shader);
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
    }

    // A creature of the game's going round the hall outside, in the sea (its fields public: the hall's copy keeps
    // them). Alive about it (2.1.38's serpents slid round stiff, "as if brainless", the user said): its own swimming
    // played, its pace waxing and waning, rising and sinking slowly, its head swinging side to side and dipping
    // as it climbs or dives.
    class HallSwimmer : MonoBehaviour
    {
        public float rx, rz, y, speed, phase, round = 0.25f, bob = 0.8f, sway = 8f;
        Animator[] animators;
        string[] speedParams;
        bool logged;

        void Start()
        {
            animators = GetComponentsInChildren<Animator>(true);
            speedParams = new string[animators.Length];
            List<string> seen = new List<string>();
            for (int i = 0; i < animators.Length; i++)
            {
                Animator an = animators[i];
                if (an == null || an.runtimeAnimatorController == null) continue;
                foreach (AnimatorControllerParameter p in an.parameters)
                {
                    seen.Add(p.name + ":" + p.type);
                    if (p.type == AnimatorControllerParameterType.Float && (p.name == "forward_speed" || (speedParams[i] == null && p.name.IndexOf("speed", System.StringComparison.OrdinalIgnoreCase) >= 0 && p.name.IndexOf("side", System.StringComparison.OrdinalIgnoreCase) < 0 && p.name.IndexOf("turn", System.StringComparison.OrdinalIgnoreCase) < 0)))
                        speedParams[i] = p.name;
                    if (p.type == AnimatorControllerParameterType.Bool && (p.name == "inWater" || p.name == "swimming" || p.name == "underwater")) an.SetBool(p.name, true);
                }
            }
            if (!logged)
            {
                logged = true;
                Plugin.Debug("Ægir's hall: " + name + " swims by " + string.Join(", ", System.Array.ConvertAll(speedParams, s => s ?? "-")) + " (its animator has " + string.Join(", ", seen.ToArray()) + ")");
            }
        }

        void Update()
        {
            float t = Time.time;
            // (the pace: its own, sometimes half again as quick, sometimes half as slow)
            float a = phase + speed * (t + 4f * Mathf.Sin(t * 0.12f + phase));
            float pace = 1f + 0.48f * Mathf.Cos(t * 0.12f + phase);
            Vector3 at = Path(a, t), ahead = Path(a + 0.015f * Mathf.Sign(speed), t + 0.5f);
            transform.localPosition = at;
            Vector3 way = ahead - at;
            float flat = new Vector2(way.x, way.z).magnitude;
            if (flat > 0.0001f)
            {
                float yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg + sway * Mathf.Sin(t * 1.1f + phase * 3f);
                float pitch = -Mathf.Atan2(way.y, flat) * Mathf.Rad2Deg * 0.7f;
                transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
            }
            if (animators != null)
                for (int i = 0; i < animators.Length; i++)
                    if (animators[i] != null && speedParams[i] != null) animators[i].SetFloat(speedParams[i], 0.6f + 0.6f * pace);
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
                        float cx = seg == 1 || seg == 7 ? a : -a, cz = seg == 1 || seg == 3 ? b : -b;
                        x = cx + Mathf.Cos(angle) * r;
                        z = cz + Mathf.Sin(angle) * r;
                        break;
                    }
            }
            return new Vector3(x, y + Mathf.Sin(t * 0.17f + phase * 2f) * bob + Mathf.Sin(turn * 3.1f) * 0.3f, z);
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
