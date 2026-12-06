using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;

namespace IslandsOfValheim
{
    // Ægir's hall as a tall stave hall (2.1.62, the user's pick after the ships and stone walls: "kaleye benziyor,
    // kaba"; and "çok basık olmamalı"): in tiers as the old stave churches stand. On a plinth of the Ashlands' grey
    // stone with steps up to it, a high middle hall (nave) on an arcade of ash-wood posts and beams, its walls rising
    // above the side aisles' lean-to roofs with a row of carved windows, under a steep roof of grey stone slates; the
    // aisles either side lower, under their own slates. Of the game's own pieces, none of them Valhalla's (its black
    // marble, dark-wood roofs and posts): ash wood, grey stone. Put together on the 2.24 m of the ash-wood walls.
    // (The hall's look checked on the development photo tour, AutoTour.)
    static partial class IsletBuilder
    {
        const float Bay = 2.24f;                       // an ash-wood wall's width: the hall's grid
        const int Bays = 9;                            // along the hall
        const float StaveFront = 26f;                  // the nave's front wall (the door), z
        const float NaveHalf = 2.5f * Bay;             // 5.6: the nave's walls, x ±
        const float AisleOut = NaveHalf + 2f * Bay;    // 10.08: the aisles' outer walls, x ±
        const float AisleHigh = 2f * 2.04f;            // the aisles' walls and the arcade, two wall heights
        static float StaveEnd { get { return StaveFront + Bays * Bay; } }
        static readonly Color Ash = new Color(1f, 1.05f, 1f), Grey = new Color(0.95f, 1.02f, 1f); // (barely darkened: soaked darker, under the sea's blue it read as a black shape, the tour saw)

        static void StaveHall()
        {
            int before = built;
            // The plinth: two courses of the grey stone's 4 by 4 floor, a little wider and longer than the hall.
            float plinth = 0f;
            for (int layer = 0; layer < 2; layer++)
            {
                float y = layer == 0 ? plinth : plinth - 0.15f; // (into the course under it: edge on edge, their bevels made a groove)
                for (int i = -2; i <= 2; i++)
                    for (int k = 0; k < 5; k++)
                    {
                        Vector3 at = new Vector3(i * 4.53f, y, 24f + 2.27f + k * 4.53f);
                        GameObject tile = SkyProp("Piece_grausten_floor_4x4", at, Vector3.zero);
                        if (tile == null) continue;
                        // (larger than its square, so they overlap past their bevelled edges: edge to edge, a dark slit
                        // showed at each joint down the plinth's face, the user saw, and at 4% over still a groove)
                        tile.transform.localScale = Vector3.Scale(tile.transform.localScale, new Vector3(1.12f, 1f, 1.12f));
                        Put(tile, at, false);
                        Soaked(tile, Grey);
                        plinth = Mathf.Max(plinth, SkyBounds(tile).max.y);
                    }
            }
            float p = plinth;
            LongFloor = p;
            // its steps up at the front, three wide, the stone's own stair stretched to the plinth's height
            for (int i = -1; i <= 1; i++)
            {
                Vector3 at = new Vector3(i * 2.4f, 0f, 24f - 1.15f);
                GameObject stair = SkyProp("piece_grausten_stonestair", at, new Vector3(0f, 180f, 0f));
                if (stair == null) continue;
                Bounds sb = SkyBounds(stair);
                // (and a little wider than their spacing, as one flight: side by side, slits showed between them)
                stair.transform.localScale = Vector3.Scale(stair.transform.localScale, new Vector3(2.4f * 1.08f / Mathf.Max(0.1f, sb.size.x), p / Mathf.Max(0.1f, sb.size.y), 1f));
                Put(stair, at, false);
                Soaked(stair, Grey);
                if (i == 0) Plugin.Debug("Ægir's hall: the steps " + SkyBounds(stair).size.ToString("F2") + " at " + SkyBounds(stair).center.ToString("F1"));
            }

            float zEnd = StaveEnd;
            backFace = float.MaxValue;
            // The aisles' outer walls, two high, along both sides.
            foreach (float side in new[] { -1f, 1f })
                for (int k = 0; k < Bays; k++)
                    for (int row = 0; row < 2; row++)
                        AshWall("ashwood_wall_2x2", side * AisleOut, p + row * 2.04f, StaveFront + Bay * (k + 0.5f), true, new Vector3(-side, 0f, 0f));
            // The arcade between the nave and the aisles: posts between the bays, a plain beam over each bay under
            // the nave's wall. (Not at the ends, where the end walls stand: there the post stood out of the wall as a
            // dark strip; and no arches: their carved braces looked bad, the user saw.)
            foreach (float side in new[] { -1f, 1f })
                for (int k = 0; k <= Bays; k++)
                {
                    float z = StaveFront + Bay * k;
                    // (none at the open bays, where the cauldron and the mead stand: Open)
                    if (k > 0 && k < Bays && !Open(k))
                        for (int n = 0; n < 2; n++)
                        {
                            GameObject post = SkyProp("ashwood_pole_2m", new Vector3(side * NaveHalf, p + n * 2.04f, z), Vector3.zero);
                            Soaked(post, Ash);
                        }
                    if (k == Bays) continue;
                    Vector3 at = new Vector3(side * NaveHalf, p + AisleHigh, z + Bay * 0.5f);
                    GameObject beam = SkyProp("ashwood_beam_2m", at, Vector3.zero, true);
                    if (beam == null) continue;
                    Bounds bb = SkyBounds(beam);
                    beam.transform.localScale = Vector3.Scale(beam.transform.localScale, new Vector3(Bay * 1.04f / Mathf.Max(0.1f, Mathf.Max(bb.size.x, bb.size.z)), 1f, 1f));
                    AlongZ(beam, at);
                    Put(beam, at, true);
                    Soaked(beam, Ash);
                }
            // The nave's walls above the arcade, up over the aisles' roofs: plain, then a row of carved windows
            // (a half wall under each), then plain to the eaves.
            float naveTop = p + AisleHigh;
            foreach (float side in new[] { -1f, 1f })
                for (int k = 0; k < Bays; k++)
                {
                    // (the windows over where the aisles' roofs meet these walls, p + 8.6: under it they looked into
                    // the roofs, the tour saw)
                    float z = StaveFront + Bay * (k + 0.5f), y = p + AisleHigh;
                    Vector3 inside = new Vector3(-side, 0f, 0f);
                    y = AshWall("ashwood_wall_2x2", side * NaveHalf, y, z, true, inside);
                    y = AshWall("ashwood_wall_2x2", side * NaveHalf, y, z, true, inside);
                    y = AshWall("ashwood_halfwall_1x2", side * NaveHalf, y, z, true, inside);
                    y = AshWall("ashwood_decowall_tree", side * NaveHalf, y, z, true, inside);
                    naveTop = Mathf.Max(naveTop, y);
                }
            // The ends: the nave's front and back walls up to its eaves (the door in the front's middle, under the
            // aisles' eaves: its own walls, HallDoors), the aisles' ends up to their eaves.
            foreach (float z in new[] { StaveFront, zEnd })
            {
                bool front = z == StaveFront;
                Vector3 inside = new Vector3(0f, 0f, front ? 1f : -1f);
                if (front) HallDoors(p, z, inside);
                for (int i = -2; i <= 2; i++)
                {
                    float x = i * Bay, y = p;
                    while (y < naveTop - 0.05f)
                    {
                        bool door = front && Mathf.Abs(i) <= 1 && y < p + AisleHigh - 0.2f;
                        if (door) { y += 2.04f; continue; }
                        // (the last row stretched to the nave's eaves exactly: a row short, a slit showed under the
                        // gable, the user saw)
                        float tall = y + 2.04f > naveTop - 0.2f ? naveTop + 0.02f - y : 0f;
                        y = AshWall("ashwood_wall_2x2", x, y, z, false, inside, tall);
                    }
                }
                foreach (float side in new[] { -1f, 1f })
                    for (int i = 0; i < 2; i++)
                        for (int row = 0; row < 2; row++)
                            AshWall("ashwood_wall_2x2", side * (NaveHalf + Bay * (i + 0.5f)), p + row * 2.04f, z, false, inside);
            }

            // The roofs: the aisles' lean-tos from their walls' tops up to the nave's walls, the nave's steep roof.
            float aisleEave = p + AisleHigh;
            foreach (float side in new[] { -1f, 1f }) LeanTo("piece_grausten_roof_45", side, AisleOut + 0.25f, aisleEave, AisleOut + 0.25f - NaveHalf - 0.05f, StaveFront, zEnd);
            float ridge = Roof(naveTop, NaveHalf + 0.25f, StaveFront, zEnd, "piece_grausten_roof_45", "darkwood_roof_top_45", 0f);
            if (float.IsNaN(ridge)) ridge = naveTop + NaveHalf;
            // the gables: the nave's above its eaves, the aisles' above theirs, ash wood
            foreach (float z in new[] { StaveFront, zEnd })
            {
                // (from a little below the walls' tops, so they overlap: from above them, a slit showed at the foot)
                StaveGable(z, naveTop - 0.08f, NaveHalf, 0f, 0);
                foreach (float side in new[] { -1f, 1f }) StaveGable(z, aisleEave - 0.08f, Bay * 2f, side * (NaveHalf + Bay), (int)side);
            }
            // carved dragons at the nave's gable peaks, looking out
            foreach (bool front in new[] { true, false })
            {
                // (larger than made: as made they were a speck on the ridge from the path; all of it outside the
                // gable, from the wall out: set into the ridge, a third of it showed in the nave's roof, the user saw)
                GameObject dragon = SkyProp("wood_dragon1", new Vector3(0f, ridge, front ? StaveFront - 3f : zEnd + 3f), new Vector3(0f, front ? 180f : 0f, 0f));
                if (dragon == null) continue;
                dragon.transform.localScale *= 1.6f;
                float length = SkyBounds(dragon).size.z;
                Put(dragon, new Vector3(0f, ridge - 1.4f, front ? StaveFront - 0.2f - length * 0.5f : zEnd + 0.2f + length * 0.5f), false);
                Soaked(dragon, Ash);
                Plugin.Debug("Ægir's hall: a dragon " + SkyBounds(dragon).size.ToString("F1") + " at " + SkyBounds(dragon).center.ToString("F1"));
            }

            // dim cold light down the nave and the aisles (no fire: the hall's light is what was lost)
            for (int k = 1; k < Bays; k += 3)
            {
                float z = StaveFront + Bay * (k + 0.5f);
                HallLight(new Vector3(0f, p + 6f, z), new Color(0.35f, 0.75f, 0.85f), 14f, 1.2f);
                foreach (float side in new[] { -1f, 1f }) HallLight(new Vector3(side * (NaveHalf + Bay), p + 2.5f, z), new Color(0.3f, 0.65f, 1f), 8f, 1.1f);
            }
            // and outside, a cold glow washing up its front and sides from the plinth, so it isn't a black shape
            foreach (float x in new[] { -AisleOut - 1.2f, AisleOut + 1.2f })
                foreach (float z in new[] { StaveFront + 3f, StaveFront + 10f, zEnd - 3f })
                    HallLight(new Vector3(x, p + 0.6f, z), new Color(0.3f, 0.8f, 0.85f), 9f, 1.1f);
            foreach (float x in new[] { -3.5f, 3.5f }) HallLight(new Vector3(x, p + 1f, StaveFront - 2.2f), new Color(0.3f, 0.8f, 0.85f), 10f, 1.2f);
            // (no hook: the Heart is given to Rán herself, and hangs in the air over the seat once it is: the user's,
            // 2.1.75; 2.1.64-2.1.75 hung an empty hook on a chain from the ridge before the seat)
            StaveInside(p, zEnd);
            FrontDressed(p);
            Plugin.Log.LogInfo("Ægir's hall: the stave hall, " + (built - before) + " pieces; plinth " + p.ToString("F2") + ", aisles' eaves " + aisleEave.ToString("F1") +
                ", nave's eaves " + naveTop.ToString("F1") + ", ridge " + ridge.ToString("F1") + "; z " + StaveFront + ".." + zEnd.ToString("F1"));
        }

        // An ash-wood wall piece, its middle at (x, z), its foot at y, along z (or x); gives back its top.
        // (a little wider than its bay, so neighbours overlap: set edge to edge, the sea showed in a slit at every
        // joint, the tour saw; and, in a gable, as tall as a bay, so its rows climb as a 45° roof does)
        // Its braced face (the X of crossed boards; its own forward) turned to inside, the hall's: every wall alike, X
        // within, plain planks without (as it came, half the walls showed the X inside and half the plain side).
        // (and a little taller than its row, from a little below it: row on row edge to edge, a slit showed at every
        // row's joint all round the hall, the user saw; it gives back its row's top, not its own, so rows overlap)
        // `width` other than a bay's: the door's sides and the wall over it.
        // The back wall's face within (its braces' front) and how thick it is, as built; and where a thing hung on
        // it puts its back: a little into the braces, so it lies on the boards behind them (with its back at the
        // braces' front, every thing hung there stood off the wall, the user saw, 2.1.78).
        static float backFace = float.MaxValue, backThick;
        static float WallFace(float otherwise) { return backFace < float.MaxValue ? backFace + Mathf.Clamp(backThick * 0.35f, 0.04f, 0.12f) : otherwise; }
        static float AshWall(string name, float x, float y, float z, bool alongZ, Vector3 inside, float tall = 0f, float width = 0f)
        {
            Vector3 at = new Vector3(x, y - 0.05f, z);
            GameObject go = SkyProp(name, at, Vector3.zero);
            if (go == null) return y + 2.04f;
            Bounds own = SkyBounds(go);
            float wide = Mathf.Max(own.size.x, own.size.z), row = tall > 0f ? tall : own.size.y;
            go.transform.localScale = Vector3.Scale(go.transform.localScale, new Vector3((width > 0f ? width : Bay * 1.07f) / Mathf.Max(0.1f, wide), (row + 0.1f) / Mathf.Max(0.1f, own.size.y), 1f));
            Put(go, at, false);
            if (alongZ) AlongZ(go, at); else AlongX(go, at);
            FaceInside(go, at, inside);
            Soaked(go, Ash);
            // (the back wall's face within, where the things hung on it go: WallFace)
            if (inside.z < -0.5f && z > StaveFront + 1f)
            {
                Bounds wb = SkyBounds(go);
                if (wb.min.z < backFace) { backFace = wb.min.z; backThick = wb.size.z; }
            }
            return y + Mathf.Max(row, 0.5f); // (2.3.2: never nothing: a piece measured flat would have stalled the rows for good)
        }

        // Within (the user's pick of the sketch, 2.1.64): Ægir's stone seat on a dais of the grey stone at the far
        // end, with steps up; his gold heaped about it, the hall's only warm light (in the tale his hall is lit by
        // shining gold, not fire); his ale cauldron in the nave, as large as a man's, a cold glow in it and no fire
        // under; the drowned's feast down both aisles, long carved tables and benches with the sea's food on them;
        // blue banners on the arcade's posts. Of the game's pieces none of Valhalla's (its oak tables, benches,
        // hearths, raven throne, marble).
        static readonly Color Gold = new Color(1f, 0.78f, 0.38f);

        // The arcade opened either side halfway down (its posts there, their banner and the feast's middle table
        // taken out: the user's, 2.1.77): on the left Ægir's cauldron over its sea-fire, on the right his mead, a
        // fermenter and small barrels. Open(k): no post between the nave and the aisles at k.
        const int OpenFrom = 4, OpenTo = 5;
        static bool Open(int k) { return k >= OpenFrom && k <= OpenTo; }
        static float OpenZ { get { return StaveFront + Bay * (OpenFrom + OpenTo) * 0.5f; } }
        // (the sea's catch and what's made of it, and some bread and drink; whole fish laid out as caught. Five
        // kinds over and over looked the same on every table, the user saw)
        static readonly string[] SeaFood = { "FishCooked", "Fish1", "SerpentStew", "Fish6", "FishWraps", "Bread", "SerpentMeatCooked", "Fish2",
            "FishAndBread", "Fish8", "MeatPlatter", "Fish5", "Honey", "Fish3", "CookedEgg", "Fish9", "Salad", "Fish12", "QueensJam", "Fish4_cave" };
        static readonly string[] HotFood = { "FishCooked", "SerpentStew", "FishWraps", "SerpentMeatCooked", "FishAndBread", "MeatPlatter", "CookedEgg" };

        static void StaveInside(float p, float zEnd)
        {
            int before = built;
            float back = zEnd - 0.25f; // (the back wall's inside face)
            // the dais: one slab of the grey stone, lower than made, from the back wall forward, and its step
            Vector3 daisAt = new Vector3(0f, p - 0.2f, back - 1.75f);
            GameObject dais = SkyProp("Piece_grausten_floor_4x4", daisAt, Vector3.zero);
            float top = p;
            if (dais != null)
            {
                Bounds db = SkyBounds(dais);
                dais.transform.localScale = Vector3.Scale(dais.transform.localScale, new Vector3(DaisHalf * 2f / db.size.x, 0.65f / db.size.y, 3.5f / db.size.z));
                Put(dais, daisAt, false);
                Soaked(dais, Grey);
                top = SkyBounds(dais).max.y;
            }
            float front = back - 3.5f;
            Vector3 stepAt = new Vector3(0f, p - 0.02f, front - 0.55f);
            GameObject step = SkyProp("piece_grausten_stonestair", stepAt, new Vector3(0f, 180f, 0f));
            if (step != null)
            {
                Bounds sb = SkyBounds(step);
                step.transform.localScale = Vector3.Scale(step.transform.localScale, new Vector3(2.6f / sb.size.x, (top - p + 0.02f) / sb.size.y, 1.1f / sb.size.z));
                Put(step, stepAt, false);
                Soaked(step, Grey);
            }
            // his seat, looking down the hall to the door
            GameObject seat = SkySeat(First("piece_throne02", "piece_bone_throne") ?? "piece_throne02", new Vector3(0f, top, back - 1.1f), Vector3.back);
            Soaked(seat, Grey);
            if (seat != null) seat.AddComponent<HallThrone>(); // (where Ægir sits, once his hall's scene is past: AegirScene)
            // his gold: stacks of it on the dais either side of the seat and on the floor before it, coins and
            // stones spilled about them, each lit warm from within
            int k = 0;
            foreach (Vector3 at in new[] { new Vector3(-2.1f, top, back - 1.0f), new Vector3(2.1f, top, back - 1.0f), new Vector3(-3.6f, p, front + 0.3f), new Vector3(3.6f, p, front + 0.3f) })
            {
                SkyProp("bar_gold_stack", at, new Vector3(0f, 20f + k * 70f, 0f));
                for (int n = 0; n < 7; n++)
                {
                    float a = (k * 7 + n) * 2.39996f, r = 0.75f + 0.45f * Mathf.Sqrt((n + 0.5f) / 7f);
                    Vector3 spot = OnDaisOrFloor(at + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r * 0.6f), p, top, front, back);
                    SkyProp(Riches[(k * 7 + n) % Riches.Length], spot, new Vector3(0f, n * 47f, 0f));
                }
                HallLight(at + new Vector3(0f, 1.3f, -0.4f), Gold, 6f, 1.5f);
                k++;
            }
            HallLight(new Vector3(0f, top + 2.6f, back - 2.2f), Gold, 7f, 0.9f); // (and on him)

            // his ale cauldron, a cold glow over the brew and its steam rising; under it a fire of the sea's own,
            // sea-green, not the warm light that was lost (2.1.69's hung over nothing: "its underside is empty", the
            // user said)
            // (in the left aisle's open bay: the user's, 2.1.77; 2.1.75-2.1.76 before the left arcade, toward the
            // door, and before that in the nave's middle, in the way of the seat from the door)
            // (2.1.78, the user's picture: a stone hearth, the iron cooking rack over it with meat on its hooks, a
            // pot on its legs at one end and the cauldron on its tripod at the other; 2.1.77's was the cauldron alone
            // over a fire pit)
            float aisle = (NaveHalf + AisleOut) * 0.5f;
            Vector3 potAt = new Vector3(-aisle, p, OpenZ);
            AegirKitchen(potAt);
            // his mead in the right aisle's open bay: a fermenter, its tap to the nave, working (the user's, 2.1.78),
            // barrels either side of it, one stacked on another, a tankard on the front ones
            string fermenter = First("fermenter");
            GameObject brew = null;
            if (fermenter != null)
                brew = SkyProp(fermenter, new Vector3(aisle + 0.35f, p, OpenZ), new Vector3(0f, -90f, 0f), false, go =>
                {
                    Fermenter f = go.GetComponent<Fermenter>();
                    if (f == null) return;
                    if (f.m_readyObject != null) f.m_readyObject.SetActive(false);
                    if (f.m_fermentingObject != null) f.m_fermentingObject.SetActive(true);
                    if (f.m_topObject != null) f.m_topObject.SetActive(true);
                    Plugin.Debug("Ægir's hall: the fermenter working (" + (f.m_fermentingObject != null ? f.m_fermentingObject.name : "none") + ")");
                });
            // (its brewing's smoke softer than made: full, it stood about it as a glowing green fog, 2.1.77's tour saw)
            if (brew != null)
                foreach (ParticleSystem ps in brew.GetComponentsInChildren<ParticleSystem>(true))
                {
                    if (ps.name.ToLowerInvariant().Contains("smok"))
                    {
                        ParticleSystem.MainModule main = ps.main;
                        main.startSizeMultiplier *= 0.6f;
                        main.maxParticles = Mathf.Max(4, main.maxParticles / 2);
                        ParticleSystem.EmissionModule emission = ps.emission;
                        emission.rateOverTimeMultiplier *= 0.5f;
                    }
                    Plugin.Debug("Ægir's hall: the fermenter's " + ps.name + (ps.gameObject.activeInHierarchy ? " on" : " off"));
                }
            Living(brew);
            string cask = First("piece_chest_barrel", "barrell");
            if (cask != null)
                foreach (float s in new[] { -1f, 1f })
                {
                    // (as large as made: at 0.72, 2.1.77's, they looked too small, the user said)
                    float z = OpenZ + s * 1.5f;
                    GameObject under = SkyProp(cask, new Vector3(aisle + 1.05f, p, z), new Vector3(0f, 20f * s, 0f));
                    if (under != null) SkyProp(cask, new Vector3(aisle + 1.05f, SkyBounds(under).max.y, z), new Vector3(0f, 75f * s, 0f));
                    GameObject fore = SkyProp(cask, new Vector3(aisle - 0.05f, p, z + s * 0.15f), new Vector3(0f, -40f * s, 0f));
                    if (fore != null) SkyProp("Tankard", new Vector3(aisle - 0.05f, SkyBounds(fore).max.y, z + s * 0.15f), new Vector3(0f, 90f + 30f * s, 0f));
                }

            // the feast down both aisles: two long tables in each (the middle one's bay opened, above), a bench
            // either side of each table's two halves
            string table = First("piece_table_runed", "piece_table");
            string bench = First("piece_bench_runed", "piece_logbench01");
            List<string> foods = new List<string>();
            foreach (string food in SeaFood) if (PrefabManager.Instance.GetPrefab(food) != null) foods.Add(food);
            Plugin.Debug("Ægir's hall: on the tables " + string.Join(", ", foods.ToArray()));
            int dish = 0;
            foreach (float side in new[] { -1f, 1f })
                for (int t = 0; t < 3; t++)
                {
                    if (t == 1) continue; // (its bay opened: the user's, 2.1.77)
                    float z = StaveFront + 3.2f + t * 6.6f;
                    Vector3 at = new Vector3(side * aisle, p, z);
                    if (table == null) break;
                    // a wolf's fur under it (the user's pick, 2.1.77)
                    Rug("rug_wolf", new Vector3(at.x, p, z), 0f);
                    GameObject board = SkyProp(table, at, Vector3.zero);
                    if (board == null) continue;
                    AlongZ(board, at);
                    Soaked(board, Ash);
                    Bounds tb = SkyBounds(board);
                    float surface = SkySolid(board).max.y, half = tb.size.x * 0.5f;
                    foreach (float across in new[] { -1f, 1f })
                        foreach (float along in new[] { -1.07f, 1.07f })
                        {
                            if (bench == null) break;
                            GameObject b = SkySeat(bench, new Vector3(at.x + across * (half + 0.55f), p, z + along), new Vector3(-across, 0f, 0f));
                            Soaked(b, Ash);
                            if (b != null) b.AddComponent<FeastBench>(); // (where the drowned sit at the feast: AegirScene)
                        }
                    // the sea's food down the middle, zigzag, six dishes each other than the rest on the table (the
                    // list's next six, on round from the last table), a tankard by each place
                    for (int n = 0; n < 6; n++)
                    {
                        float along = -1.6f + n * 0.64f, across = (n % 2 == 0 ? -1f : 1f) * 0.16f;
                        Vector3 on = new Vector3(at.x + across, surface, z + along);
                        // (a long one, a whole fish, laid along the table: turned any way, it hung over the edge)
                        GameObject meal = foods.Count > 0 ? SkyProp(foods[dish % foods.Count], on, new Vector3(0f, (dish % 2) * 180f + (n % 3 - 1) * 12f, 0f)) : null;
                        if (meal != null)
                        {
                            Bounds mb = SkyBounds(meal);
                            if (Mathf.Max(mb.size.x, mb.size.z) > 0.45f) AlongZ(meal, on);
                            // (a hot one steaming a little: the user's, 2.1.77)
                            if (System.Array.IndexOf(HotFood, meal.name) >= 0) Steam(new Vector3(SkyBounds(meal).center.x, SkyBounds(meal).max.y, SkyBounds(meal).center.z), 0.3f);
                        }
                        dish++;
                    }
                    foreach (float along in new[] { -1.4f, 0f, 1.4f })
                        foreach (float across in new[] { -1f, 1f })
                            SkyProp("Tankard", new Vector3(at.x + across * (half - 0.22f), surface, z + along + across * 0.35f), new Vector3(0f, dish * 31f + along * 40f, 0f));
                }

            // blue banners on the arcade's posts, facing into the nave, narrower than made so the bays stay open
            // (on every post: the user's, 2.1.78; till then on every other one)
            int banner = 0;
            foreach (float side in new[] { -1f, 1f })
                for (int post = 1; post < Bays; post++)
                {
                    if (Open(post)) continue; // (its post gone: the open bays)
                    float z = StaveFront + Bay * post;
                    if (post == 1) banner = side < 0f ? 0 : 1; // (each side's own turn of the two kinds)
                    Vector3 at = new Vector3(side * (NaveHalf - 0.32f), p + AisleHigh - 0.45f, z);
                    GameObject cloth = SkyProp(First(banner % 2 == 0 ? "piece_banner06" : "piece_banner07", "piece_banner02") ?? "piece_banner02", at, Vector3.zero, true);
                    banner++;
                    if (cloth == null) continue;
                    AlongZ(cloth, at);
                    cloth.transform.localScale = Vector3.Scale(cloth.transform.localScale, new Vector3(0.6f, 0.8f, 0.6f));
                    Put(cloth, at, true);
                }

            // who is in it, and what's said there (each client its own: AegirScene)
            GameObject scene = new GameObject("IoV_AegirScene");
            scene.transform.SetParent(parent, false);
            AegirScene cast = scene.AddComponent<AegirScene>();
            cast.plinth = p;
            cast.hookZ = zEnd - 6f; // (as StaveHall hangs it)
            cast.hookLow = HookLow;
            cast.potZ = potAt.z;
            cast.potX = potAt.x;
            cast.seatZ = back - 1.1f;
            cast.wallZ = WallFace(back);
            Plugin.Debug("Ægir's hall: the back wall's face within at z " + backFace.ToString("F2") + ", " + backThick.ToString("F2") + " thick; things hung on it at " + WallFace(back).ToString("F2"));

            // rugs all over the hall (the user's pick, 2.1.77: seal skins and wolf furs; 2.1.76's was a runner of round
            // blue jute): seal skins down the nave from the door to the dais' step, wolf furs either side of them and
            // under the feast's tables (Rug, there)
            for (int i = 0; i < 6; i++) Rug("rug_seal", new Vector3(0f, p, StaveFront + 2.2f + i * 2.4f), i % 2 == 0 ? 0f : 180f);
            foreach (float side in new[] { -1f, 1f })
                foreach (float z in new[] { StaveFront + 3.6f, StaveFront + 8.8f, StaveFront + 14f })
                    Rug("rug_wolf", new Vector3(side * 3.3f, p, z), side < 0f ? 0f : 180f);
            TrophyWall(p, WallFace(back));
            Plugin.Log.LogInfo("Ægir's hall: within, " + (built - before) + " pieces; the dais' top " + top.ToString("F2") + ", the seat at z " + (back - 1.1f).ToString("F1"));
        }

        // The hall's front dressed (its bare gable and the walls either side of its door, the user marked, 2.1.75;
        // the game's own things, as the user asked): blue banners hung on the walls either side of the door and
        // three across the gable, and a blue-burning torch on the plinth either side of the door, beyond the guards.
        static void FrontDressed(float p)
        {
            float face = StaveFront - 0.22f; // (just out from the front wall)
            foreach (float side in new[] { -1f, 1f })
            {
                Banner(side < 0f ? "piece_banner07" : "piece_banner06", new Vector3(side * 5.3f, p + AisleHigh - 0.25f, face), 1f);
                Banner(side < 0f ? "piece_banner06" : "piece_banner07", new Vector3(side * 7.5f, p + AisleHigh - 0.25f, face), 1f);
                SkyProp(First("piece_groundtorch_blue", "piece_groundtorch") ?? "piece_groundtorch", new Vector3(side * 4.3f, p, StaveFront - 1f), Vector3.zero);
            }
            float gable = p + AisleHigh + 5.3f;
            Banner("piece_banner02", new Vector3(-2.2f, gable, face), 1.1f);
            Banner("piece_banner07", new Vector3(0f, gable + 0.4f, face), 1.25f);
            Banner("piece_banner02", new Vector3(2.2f, gable, face), 1.1f);
        }

        // A banner hung by its top at a spot on the front wall, its cloth across the wall, looking out; tall as given.
        static void Banner(string name, Vector3 top, float tall)
        {
            GameObject cloth = SkyProp(First(name, "piece_banner02") ?? "piece_banner02", top, Vector3.zero, true);
            if (cloth == null) return;
            AlongX(cloth, top);
            cloth.transform.localScale = Vector3.Scale(cloth.transform.localScale, new Vector3(1f, tall, 1f));
            Put(cloth, top, true);
        }

        // A rug of the game's on the hall's floor, its long side along the hall, turned (yaw) half round or not.
        static void Rug(string name, Vector3 at, float yaw)
        {
            string rug = First(name, "rug_deer");
            if (rug == null) return;
            Vector3 on = new Vector3(at.x, at.y + 0.01f, at.z);
            AlongZ(SkyProp(rug, on, new Vector3(0f, yaw, 0f)), on);
        }

        // Steam rising a little from something hot (a dish, the cauldron: the user's, 2.1.77): the game's own, from
        // its cooking spit (or, without one, its fire's smoke), made soft and white, sized by `size` (1: the
        // cauldron's). Played wherever the hall is put up.
        static ParticleSystem steamFrom;
        static bool steamLooked;
        static void Steam(Vector3 at, float size)
        {
            if (!steamLooked)
            {
                steamLooked = true;
                foreach (string from in new[] { "piece_cookingstation", "piece_cauldron", "fire_pit" })
                {
                    GameObject prefab = PrefabManager.Instance.GetPrefab(from);
                    if (prefab == null) continue;
                    List<string> names = new List<string>();
                    foreach (ParticleSystem ps in prefab.GetComponentsInChildren<ParticleSystem>(true))
                    {
                        names.Add(ps.name);
                        string n = ps.name.ToLowerInvariant();
                        if (steamFrom == null && (n.Contains("steam") || (from == "fire_pit" && n.Contains("smok")))) steamFrom = ps;
                    }
                    Plugin.Debug("Ægir's hall: the particles of " + from + ": " + string.Join(", ", names.ToArray()));
                    if (steamFrom != null) { Plugin.Debug("Ægir's hall: steam from " + from + "'s " + steamFrom.name); break; }
                }
            }
            if (steamFrom == null) return;
            GameObject go = Object.Instantiate(steamFrom.gameObject, parent, false);
            go.name = "IoV_Steam";
            for (int i = go.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(go.transform.GetChild(i).gameObject);
            Strip(go);
            // (steaming only once the Heart is given: AegirScene.Lively; marked after Strip, which takes every script
            // off: 2.1.81 marked it before, and the steam rose in the dead hall, the user saw)
            go.AddComponent<HallLife>();
            go.SetActive(true);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            ParticleSystem steam = go.GetComponent<ParticleSystem>();
            if (steam == null) { Object.Destroy(go); return; }
            ParticleSystem.MainModule main = steam.main;
            main.playOnAwake = true;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f + size * 1.4f, 2.2f + size * 1.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f + size * 0.5f, 0.3f + size * 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f + size * 0.2f, 0.3f + size * 0.3f);
            main.startColor = new Color(0.92f, 0.97f, 1f, 0.16f + size * 0.1f);
            main.gravityModifier = -0.02f;
            main.maxParticles = size >= 1f ? 40 : 12;
            ParticleSystem.EmissionModule emission = steam.emission;
            emission.enabled = true;
            emission.rateOverTime = size >= 1f ? 7f : 2.2f;
            ParticleSystem.ShapeModule shape = steam.shape;
            if (shape.enabled) { shape.radius = 0.05f + size * 0.35f; shape.rotation = new Vector3(-90f, 0f, 0f); shape.angle = 8f; }
            ParticleSystem.ColorOverLifetimeModule over = steam.colorOverLifetime;
            over.enabled = true;
            Gradient fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0.5f, 0.6f), new GradientAlphaKey(0f, 1f) });
            over.color = new ParticleSystem.MinMaxGradient(fade);
            built++;
        }

        // Ægir's kitchen in the left aisle's open bay, about `at` (the user's picture, 2.1.78): a stone hearth along
        // the aisle, its fire the sea's; the iron cooking rack over it, meat on its hooks but none over the pots;
        // the pot on its legs at the door's end and the cauldron on its tripod at the seat's, both steaming.
        static readonly string[] RackMeat = { "RawMeat", "FishRaw" }; // (2.1.78's first, lox meat, hung as a great slab)

        // Whether a part is on as far up as the thing it's in (the hall's container itself is off while it's built).
        static bool OnBelow(Transform part, Transform top)
        {
            for (Transform t = part; t != null; t = t.parent)
            {
                if (!t.gameObject.activeSelf) return false;
                if (t == top) return true;
            }
            return true;
        }

        // A thing's living parts (its particles and its lights, not the thing itself) marked as the hall's life, on
        // only once the Heart is given (HallLife, AegirScene.Lively).
        static void Living(GameObject go)
        {
            if (go == null) return;
            int n = 0;
            // (only those on as built: one off by design, the fermenter's "ready", would have come on with the rest,
            // the Fable review of 2026-11-25)
            foreach (ParticleSystem ps in go.GetComponentsInChildren<ParticleSystem>(true))
                if (ps.gameObject != go && OnBelow(ps.transform, go.transform) && ps.GetComponent<HallLife>() == null) { ps.gameObject.AddComponent<HallLife>(); n++; }
            foreach (Light light in go.GetComponentsInChildren<Light>(true))
                if (light.gameObject != go && OnBelow(light.transform, go.transform) && light.GetComponent<HallLife>() == null) { light.gameObject.AddComponent<HallLife>(); n++; }
            Plugin.Debug("Ægir's hall: " + go.name + "'s " + n + " living parts");
        }

        // A pot shown with something in it, as the game shows one over a fire (its "have fire" part, and any part of
        // it named for what's in it, on). Its parts named in the log, to see what it has.
        static void Filled(GameObject go)
        {
            CraftingStation station = go.GetComponent<CraftingStation>();
            if (station != null && station.m_haveFireObject != null) station.m_haveFireObject.SetActive(true);
            List<string> parts = new List<string>();
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            {
                if (t == go.transform) continue;
                string n = t.name.ToLowerInvariant();
                bool content = n.Contains("liquid") || n.Contains("soup") || n.Contains("content") || n.Contains("fill") || n.Contains("water") || n.Contains("stew") || n.Contains("brew");
                if (content) t.gameObject.SetActive(true);
                parts.Add(t.name + (t.gameObject.activeSelf ? "" : " (off)"));
            }
            Plugin.Debug("Ægir's hall: " + go.name + " filled (" + (station != null && station.m_haveFireObject != null ? station.m_haveFireObject.name : "no fire part") + "); its parts: " + string.Join(", ", parts.ToArray()));
        }
        static void AegirKitchen(Vector3 at)
        {
            GameObject hearth = SkyProp(First("hearth", "fire_pit") ?? "fire_pit", at, Vector3.zero);
            AlongZ(hearth, at);
            SeaFire(hearth);
            float top = hearth != null ? SkySolid(hearth).max.y : at.y;
            Plugin.Debug("Ægir's hall: the hearth " + (hearth != null ? SkyBounds(hearth).size.ToString("F2") : "none") + ", its top " + top.ToString("F2"));
            // (the pots toward the nave, before the rack's line, so meat hangs on every hook, none in a pot: the user's,
            // 2.1.80; 2.1.78-2.1.79 had them behind it, toward the aisle's wall), something cooking in each
            float before = at.x + (at.x < 0f ? 0.8f : -0.8f);
            Vector3 potA = new Vector3(before, top, at.z - 1.35f), potB = new Vector3(before, top, at.z + 1.3f);
            GameObject pot = SkyProp(First("piece_MeadCauldron", "piece_cauldron") ?? "piece_cauldron", potA, Vector3.zero, false, Filled);
            if (pot != null) Steam(new Vector3(potA.x, SkyBounds(pot).max.y - 0.1f, potA.z), 0.7f);
            GameObject cauldron = SkyProp("piece_cauldron", potB, new Vector3(0f, 30f, 0f), false, Filled);
            if (cauldron != null) Steam(new Vector3(potB.x, top + 1.25f, potB.z), 1f);
            // the rack, its slots read before its workings go
            Transform[] slots = null;
            Vector3 rackAt = new Vector3(at.x, top, at.z);
            GameObject rack = SkyProp(First("piece_cookingstation_iron", "piece_cookingstation") ?? "piece_cookingstation", rackAt, Vector3.zero, false, go =>
            {
                CookingStation cooking = go.GetComponent<CookingStation>();
                if (cooking != null) slots = cooking.m_slots;
            });
            AlongZ(rack, rackAt);
            // (the fire, the pots' bubbling and steam, the rack's: the hall's life, from the Heart given)
            Living(hearth);
            Living(pot);
            Living(cauldron);
            Living(rack);
            if (rack != null && slots != null)
            {
                int hung = 0;
                for (int i = 0; i < slots.Length; i++)
                {
                    if (slots[i] == null) continue;
                    // (none over a pot: hung there, it went through the pot, the user said)
                    Vector3 hook = parent.InverseTransformPoint(slots[i].position);
                    if (new Vector2(hook.x - potA.x, hook.z - potA.z).magnitude < 0.75f || new Vector2(hook.x - potB.x, hook.z - potB.z).magnitude < 0.75f) continue;
                    GameObject item = PrefabManager.Instance.GetPrefab(RackMeat[(i + hung) % RackMeat.Length]);
                    Transform look = item != null ? item.transform.Find("attach_cook") : null;
                    if (look == null && item != null) look = item.transform.Find("attach");
                    if (look == null) continue;
                    GameObject meat = Object.Instantiate(look.gameObject, slots[i], false);
                    meat.transform.localPosition = Vector3.zero;
                    meat.transform.localRotation = Quaternion.identity;
                    meat.SetActive(true);
                    Strip(meat);
                    foreach (ParticleSystem ps in meat.GetComponentsInChildren<ParticleSystem>(true))
                    {
                        if (ps.gameObject != meat) { ps.gameObject.SetActive(false); continue; }
                        ParticleSystem.EmissionModule emission = ps.emission;
                        emission.enabled = false;
                        ParticleSystemRenderer drawn = ps.GetComponent<ParticleSystemRenderer>();
                        if (drawn != null) drawn.enabled = false;
                    }
                    hung++;
                }
                Plugin.Debug("Ægir's hall: the rack's " + slots.Length + " hooks, meat on " + hung);
            }
            if (hearth != null)
            {
                HallLight(new Vector3(at.x, top + 1.6f, at.z), new Color(0.45f, 1f, 0.75f), 5f, 1.1f);
                // (the fire's light: lit with it)
                Transform glow = parent.GetChild(parent.childCount - 1);
                if (glow.name == "IoV_HallLight") glow.gameObject.AddComponent<HallLife>();
            }
        }

        // The back wall either side of the seat, high, over the gold (the user marked, 2.1.77; the Heart between,
        // once given: AegirScene), hung with the sea's own on the game's wall item stands, the same either side: a
        // serpent's head in the middle, a serpent-scale shield over it, two fish of the deep under it.
        static void TrophyWall(float p, float back)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                // (the head smaller than made: at 1.5 the two of them filled the end of the hall, the tour saw)
                Mount(new[] { "TrophySerpent" }, new Vector3(s * 2.8f, p + 7.2f, back), 0.55f);
                // (the shield beside it, outward: over it, the head's crest hid it, the tour saw)
                Mount(new[] { "ShieldSerpentscale", "ShieldBronzeBuckler" }, new Vector3(s * 4.85f, p + 7.4f, back), 1.4f); // (at 4.5 the head's fins covered its edge)
                // two fish under them, each right under the head and the shield, every one as long as the others
                // though no two alike (the user's, 2.1.79: 2.1.78's hung between them, and one side's were longer)
                Mount(s < 0f ? new[] { "Fish3", "Fish1" } : new[] { "Fish6", "Fish1" }, new Vector3(s * 2.8f, p + 5.45f, back), 1.7f, FishLong);
                Mount(s < 0f ? new[] { "Fish8", "Fish1" } : new[] { "Fish10", "Fish9", "Fish1" }, new Vector3(s * 4.85f, p + 5.45f, back), 1.7f, FishLong);
                // (a cold light on them, so they're seen from below in the dark hall)
                HallLight(new Vector3(s * 2.8f, p + 7f, back - 2.2f), new Color(0.55f, 0.8f, 0.9f), 6f, 0.9f);
            }
        }

        // A wall item stand, its middle at (at.x, at.y), its back to the back wall (at.z, the wall's inside face),
        // `scale` as large as made, with the first of `names` the game will show on one, the way the game's own stand
        // shows it (the item's "attach" part on the stand's attach point).
        // (`tall`, if given: made that tall, whatever it is, so things side by side match)
        const float FishLong = 1.8f; // (at 1.1 they looked small beside the heads, 2.1.80's tour saw)
        static void Mount(string[] names, Vector3 at, float scale, float tall = 0f)
        {
            Transform look = null;
            string kind = "";
            foreach (string name in names)
            {
                GameObject item = PrefabManager.Instance.GetPrefab(name);
                look = item != null ? item.transform.Find("attach") : null;
                kind = name;
                if (look != null) break;
            }
            if (look == null) { Plugin.Debug("Ægir's hall: nothing to hang of " + string.Join(", ", names)); return; }
            Transform attach = null;
            GameObject stand = SkyProp("itemstand", at, Vector3.zero, false, go =>
            {
                ItemStand s = go.GetComponent<ItemStand>();
                if (s != null) attach = s.m_attachOther;
            });
            if (stand == null) return;
            stand.transform.localScale *= scale;
            // flat against the wall (thin along the hall), its face (the attach point) to the door
            if (SkyBounds(stand).size.z > SkyBounds(stand).size.x) stand.transform.localRotation = Quaternion.Euler(0f, 90f, 0f) * stand.transform.localRotation;
            Put(stand, at, false);
            if (attach != null && parent.InverseTransformPoint(attach.position).z > SkyBounds(stand).center.z)
            {
                stand.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * stand.transform.localRotation;
                Put(stand, at, false);
            }
            // the stand's own board out, the thing alone on the wall (its board showed beside the fish, the user
            // saw, 2.1.77)
            foreach (MeshFilter board in stand.GetComponentsInChildren<MeshFilter>(true))
            {
                Renderer drawn = board.GetComponent<Renderer>();
                if (drawn != null) Object.DestroyImmediate(drawn);
                Object.DestroyImmediate(board);
            }
            Transform holder = attach != null ? attach : stand.transform;
            GameObject trophy = Object.Instantiate(look.gameObject, holder, false);
            trophy.transform.localPosition = attach != null ? look.localPosition : new Vector3(0f, 0f, 0.15f);
            trophy.transform.localRotation = look.localRotation;
            trophy.transform.localScale = look.localScale;
            Strip(trophy);
            foreach (ParticleSystem shine in trophy.GetComponentsInChildren<ParticleSystem>(true))
                if (shine.gameObject != trophy) shine.gameObject.SetActive(false);
            trophy.name = "IoV_HallTrophy:" + kind;
            if (tall > 0f)
            {
                Bounds own = SkyBounds(stand);
                if (own.size.y > 0.01f) stand.transform.localScale *= tall / own.size.y;
                List<string> meshes = new List<string>();
                foreach (MeshFilter mf in trophy.GetComponentsInChildren<MeshFilter>(true))
                    meshes.Add(mf.name + (mf.sharedMesh != null ? " " + mf.sharedMesh.bounds.size.ToString("F2") : "") + (mf.gameObject.activeInHierarchy ? "" : " off") + (mf.GetComponent<Renderer>() != null && mf.GetComponent<Renderer>().enabled ? "" : " undrawn"));
                Plugin.Debug("Ægir's hall: " + kind + " measured " + own.size.ToString("F2") + " (" + string.Join("; ", meshes.ToArray()) + "), made " + SkyBounds(stand).size.ToString("F2"));
            }
            // its middle where it's wanted, its back at the wall
            Bounds tb = SkyBounds(stand);
            if (tb.size.sqrMagnitude > 0.0001f) stand.transform.localPosition += new Vector3(at.x - tb.center.x, at.y - tb.center.y, at.z - tb.max.z);
            else Plugin.Debug("Ægir's hall: " + kind + " not measured, left as hung");
            built++;
            Plugin.Debug("Ægir's hall: " + kind + " hung at " + SkyBounds(stand).center.ToString("F1"));
        }

        // A fire of the game's made the sea's: its flames, sparks and smoke drawn in sea-green and the pale of foam
        // (their own colours over their lives taken out, so the green is theirs from first to last, fading out as
        // they did), its light the same.
        static void SeaFire(GameObject fire)
        {
            if (fire == null) return;
            int n = 0;
            List<string> names = new List<string>();
            foreach (ParticleSystem ps in fire.GetComponentsInChildren<ParticleSystem>(true))
            {
                names.Add(ps.name);
                // (its smoke left as it is: made sea-green and pale, it stood over the fire as a great bright cloud
                // and hid Ægir behind it, 2.1.70's tour saw)
                // (the game's own names: "smoke (1)", "smok_small")
                bool smoke = false;
                for (Transform t = ps.transform; t != null && t != fire.transform.parent; t = t.parent) if (t.name.ToLowerInvariant().Contains("smok")) smoke = true;
                if (smoke) continue;
                ParticleSystem.MainModule main = ps.main;
                // (its flare, the soft glow about it, faint: full, it was a pale cloud over the whole fire)
                if (ps.name.ToLowerInvariant().Contains("flare")) main.startColor = new Color(0.2f, 0.85f, 0.65f, 0.22f);
                else main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.3f, 1f, 0.78f, 1f), new Color(0.55f, 0.95f, 1f, 1f));
                ParticleSystem.ColorOverLifetimeModule over = ps.colorOverLifetime;
                if (over.enabled)
                {
                    Gradient fade = new Gradient();
                    fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                                 new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.7f, 0.6f), new GradientAlphaKey(0f, 1f) });
                    over.color = new ParticleSystem.MinMaxGradient(fade);
                }
                n++;
            }
            foreach (Light light in fire.GetComponentsInChildren<Light>(true)) light.color = new Color(0.35f, 1f, 0.8f);
            Plugin.Debug("Ægir's hall: the sea-fire under the cauldron, " + n + " of its particle systems made green (" + string.Join(", ", names.ToArray()) + ")");
        }

        // A spot for a coin or a stone about the gold: on the dais if it falls on it, else on the floor, never at its
        // edge or in its step (spilled at the height of the stack they're about, those off the dais hung in the air
        // at its height, the user saw).
        const float DaisHalf = 3f;
        static Vector3 OnDaisOrFloor(Vector3 spot, float floor, float top, float front, float back)
        {
            spot.z = Mathf.Min(spot.z, back - 0.2f);
            float side = spot.x < 0f ? -1f : 1f;
            if (Mathf.Abs(spot.x) <= DaisHalf && spot.z >= front)
            {
                spot.x = side * Mathf.Min(Mathf.Abs(spot.x), DaisHalf - 0.25f);
                spot.z = Mathf.Max(spot.z, front + 0.25f);
                spot.y = top;
                return spot;
            }
            if (Mathf.Abs(spot.x) > DaisHalf && Mathf.Abs(spot.x) < DaisHalf + 0.25f && spot.z > front - 0.25f) spot.x = side * (DaisHalf + 0.25f); // (beside it)
            else if (Mathf.Abs(spot.x) <= DaisHalf && spot.z > front - 0.25f) spot.z = front - 0.25f; // (before it)
            if (Mathf.Abs(spot.x) < 1.6f && spot.z > front - 1.35f) spot.z = front - 1.35f; // (not in the step)
            spot.y = floor;
            return spot;
        }

        // The hall's door (the user's: two leaves, symmetric, like the game's arched gates but not one of them): two
        // ash-wood doors as a pair, the left one the right one mirrored, in a frame of posts and a beam; walls of their
        // own either side and over it, up to where the front's rows go on, at the aisles' eaves.
        const float LeafWide = 1.7f, LeafHigh = 3.3f;
        static void HallDoors(float p, float z, Vector3 inside)
        {
            GameObject made = PrefabManager.Instance.GetPrefab("ashwood_door");
            Door asMade = made != null ? made.GetComponent<Door>() : null;
            Piece piece = made != null ? made.GetComponent<Piece>() : null;
            HallDoor[] pair = new HallDoor[2];
            for (int n = 0; n < 2; n++)
            {
                float side = n == 0 ? -1f : 1f;
                // (its hinge is its own origin, the leaf running from it toward −x; the left one mirrored, so they meet in the middle)
                GameObject leaf = SkyPivot("ashwood_door", new Vector3(side * LeafWide, p, z), Quaternion.identity, g =>
                {
                    Vector3 s = g.transform.localScale;
                    g.transform.localScale = new Vector3(s.x * LeafWide / 2.01f * (side < 0f ? -1f : 1f), s.y * LeafHigh / 3.01f, s.z);
                });
                if (leaf == null) continue;
                LeafOnly(leaf, n == 0);
                Soaked(leaf, Ash);
                // Fitted by the leaf itself (the piece's size was its frame's): from the middle, where the two meet, to
                // the post, and so tall its arched top's shoulders are up behind the beams over the opening. (Fitted by
                // the frame, a hand's gap showed between them; and, arched, the sea showed above at its corners, the
                // user saw.) Its arch, behind the beams, is only seen as it swings.
                Bounds kb = KeptBounds(leaf);
                if (kb.size.x > 0.1f && kb.size.y > 0.1f)
                {
                    Vector3 s = leaf.transform.localScale;
                    leaf.transform.localScale = new Vector3(s.x * (LeafWide + 0.03f) / kb.size.x, s.y * (LeafHigh + 0.06f + LeafWide * 0.5f) / kb.size.y, s.z);
                    kb = KeptBounds(leaf);
                    float inner = side > 0f ? kb.min.x + 0.015f : kb.max.x - 0.015f;
                    leaf.transform.localPosition += new Vector3(-inner, p - kb.min.y, 0f);
                    if (n == 0) Plugin.Debug("Ægir's hall: a door leaf " + KeptBounds(leaf).size.ToString("F2") + " from " + KeptBounds(leaf).min.ToString("F2"));
                }
                HallDoor door = leaf.AddComponent<HallDoor>();
                door.title = piece != null ? piece.m_name : "$piece_door";
                if (asMade != null) { door.openFx = asMade.m_openEffects; door.closeFx = asMade.m_closeEffects; }
                door.animator = leaf.GetComponentInChildren<Animator>(true);
                pair[n] = door;
                // its frame's post
                GameObject post = SkyProp("ashwood_pole_2m", new Vector3(side * (LeafWide + 0.12f), p, z), Vector3.zero);
                if (post != null)
                {
                    Bounds pb = SkyBounds(post);
                    post.transform.localScale = Vector3.Scale(post.transform.localScale, new Vector3(1.25f, (LeafHigh + 0.2f) / Mathf.Max(0.1f, pb.size.y), 1.25f));
                    Put(post, new Vector3(side * (LeafWide + 0.12f), p, z), false);
                    Soaked(post, Ash);
                }
                // the wall from the post out to the front's next bay, two rows
                float from = LeafWide - 0.05f, to = Bay * 1.5f + 0.04f;
                for (int row = 0; row < 2; row++)
                    AshWall("ashwood_wall_2x2", side * (from + to) * 0.5f, p + row * 2.04f, z, false, inside, 0f, to - from);
            }
            if (pair[0] != null && pair[1] != null) { pair[0].other = pair[1]; pair[1].other = pair[0]; }
            // beams over it, one on another, up to the front's rows (a wall squashed into that strip showed its
            // crossed boards inside as a sagging V, the tour saw)
            for (float y = p + LeafHigh; y < p + AisleHigh - 0.02f; )
            {
                Vector3 at = new Vector3(0f, y, z);
                GameObject beam = SkyProp("ashwood_beam_2m", at, Vector3.zero);
                if (beam == null) break;
                Bounds bb = SkyBounds(beam);
                beam.transform.localScale = Vector3.Scale(beam.transform.localScale, new Vector3((LeafWide + 0.4f) * 2f / Mathf.Max(0.1f, bb.size.x), 1.05f, 1.2f));
                Put(beam, at, false);
                Soaked(beam, Ash);
                y += Mathf.Max(0.2f, bb.size.y);
            }
        }

        // The door without its own frame: what swings (the game's door turns its leaf by its animator) kept, the rest
        // (its arched frame) not drawn or solid. Two doors side by side, their frames met in the
        // middle as a post, and their arches let the sea show at the corners above, the user saw; our posts and
        // beams are its frame. (say: the parts written to the log, once)
        static void LeafOnly(GameObject door, bool say)
        {
            // (what the animator turns: its child named door; beside it Frame, Worn and the pieces it breaks into)
            Transform keep = null;
            foreach (Transform child in door.GetComponentsInChildren<Transform>(true))
                if (child != door.transform && child.name.ToLowerInvariant().Contains("door") && !child.name.ToLowerInvariant().Contains("destruction") && child.GetComponentInChildren<Renderer>(true) != null) { keep = child; break; }
            int gone = 0;
            foreach (Renderer r in door.GetComponentsInChildren<Renderer>(true))
            {
                bool frame = keep != null ? !r.transform.IsChildOf(keep) : r.name.ToLowerInvariant().Contains("frame");
                if (say) Plugin.Debug("Ægir's hall: the door's " + Path(r.transform, door.transform) + (frame ? " (frame: left out)" : " (kept)"));
                if (frame) { r.enabled = false; gone++; }
            }
            foreach (Collider c in door.GetComponentsInChildren<Collider>(true))
                if (keep != null ? !c.transform.IsChildOf(keep) : c.name.ToLowerInvariant().Contains("frame")) c.enabled = false;
            if (say) Plugin.Debug("Ægir's hall: the door leaf " + (keep != null ? keep.name : "(none found)") + ", " + gone + " of its frame's parts left out");
        }

        // The bounds (the floor's space) of what's still drawn of it.
        static Bounds KeptBounds(GameObject go)
        {
            bool any = false;
            Bounds result = new Bounds();
            foreach (MeshFilter filter in go.GetComponentsInChildren<MeshFilter>(true))
            {
                Renderer r = filter.GetComponent<Renderer>();
                if (filter.sharedMesh == null || r == null || !r.enabled || !filter.gameObject.activeSelf) continue;
                Bounds mb = filter.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 p = parent.InverseTransformPoint(filter.transform.TransformPoint(corner));
                    if (!any) { result = new Bounds(p, Vector3.zero); any = true; }
                    else result.Encapsulate(p);
                }
            }
            return result;
        }

        static string Path(Transform t, Transform top)
        {
            string path = "";
            for (; t != null && t != top; t = t.parent) path = path.Length == 0 ? t.name : t.name + "/" + path;
            return path;
        }

        // Turned half round if its own forward looks away from inside; says whether it was.
        static bool FaceInside(GameObject go, Vector3 at, Vector3 inside)
        {
            if (go == null || Vector3.Dot(go.transform.localRotation * Vector3.forward, inside) >= 0f) return false;
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * go.transform.localRotation;
            Put(go, at, false);
            return true;
        }

        // A roof sloping one way only, from its low edge (x = side · outer, at eave) up and in by run, along the
        // hall: the shingles put as Roof puts them, by their snap points, on that side only.
        static void LeanTo(string shingle, float side, float outer, float eave, float run, float start, float end)
        {
            GameObject prefab = PrefabManager.Instance.GetPrefab(shingle);
            if (prefab == null) return;
            List<Vector3> snaps = SnapPoints(prefab);
            if (snaps.Count < 4) { Plugin.Log.LogWarning("Ægir's hall: " + shingle + " has no snap points to lay by"); return; }
            Vector3 down = Downhill(prefab), bySnaps = SnapDownhill(snaps);
            if (bySnaps != Vector3.zero && (down == Vector3.zero || Vector3.Dot(down, bySnaps) < 0.7f)) down = bySnaps;
            float yaw = down != Vector3.zero ? YawFor(down, side < 0f ? Vector3.left : Vector3.right) : (side < 0f ? 90f : -90f);
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 lower, upper;
            float width;
            Edges(snaps, turn, out lower, out upper, out width);
            Vector3 step = upper - lower;
            float across = Mathf.Abs(step.x), rise = step.y;
            if (across < 0.2f || rise < 0.2f || width < 0.2f) return;
            // (the shingles scaled so their rows end exactly at run, into the wall they lean on: as made, two rows
            // stopped short of the nave's wall and from inside the sea showed between, the user saw)
            int rows = Mathf.Max(1, Mathf.RoundToInt(run / across));
            float k = run / (rows * across);
            across *= k; rise *= k; width *= k;
            Vector3 mid = Mid(snaps, true) * k;
            // (as many along as reach past both gables by the same, set from the middle out, each by where it's drawn:
            // laid from the front on, the back's ended short of its gable, no eave over it as the front had, the user saw)
            const float over = 0.9f;
            int count = Mathf.CeilToInt((end - start + 2f * over) / width);
            float first = (start + end) * 0.5f - (count - 1) * width * 0.5f;
            for (int r = 0; r < rows; r++)
                for (int n = 0; n < count; n++)
                {
                    float z = first + n * width;
                    Vector3 edge = new Vector3(side * outer, eave, z) + new Vector3(-side * across, rise, 0f) * r;
                    GameObject go = SkyPivot(shingle, edge - turn * mid, turn, g => g.transform.localScale *= k);
                    if (go == null) continue;
                    go.transform.localPosition += new Vector3(0f, 0f, z - SkyBounds(go).center.z);
                    Soaked(go, Grey);
                }
        }

        // A gable of ash wood: the triangle under a 45° roof at one end, from its foot up, over half-width half
        // about x centre. Both slopes (lean = 0), or only rising toward the middle from the outer side (lean ±1: an
        // aisle's, its tall edge toward the nave). Rows of the half-gable piece at the slope's edge, whole walls inside.
        static void StaveGable(float z, float foot, float half, float centre, int lean)
        {
            GameObject prefab = PrefabManager.Instance.GetPrefab("ashwood_wall_roof_45");
            int tall = prefab != null ? TallSide(prefab) : 1;
            Vector3 inside = new Vector3(0f, 0f, z <= StaveFront + 0.1f ? 1f : -1f);
            // (the rows' walls a little taller than a bay and set a little lower, so the rows overlap: row on row, a
            // slit showed between them, the user saw)
            if (lean == 0)
            {
                for (int k = 0; ; k++)
                {
                    float h = half - Bay * k, y = foot + Bay * k;
                    if (h < Bay * 0.5f) break;
                    foreach (float s in new[] { -1f, 1f }) Half(prefab, tall, centre + s * (h - Bay * 0.5f), y, z, -(int)s, inside);
                    for (float x = -h + Bay * 1.5f; x < h - Bay; x += Bay) AshWall("ashwood_wall_2x2", centre + x, y - 0.08f, z, false, inside, Bay + 0.16f);
                }
                return;
            }
            // (an aisle's: from its outer wall (lean's side) rising toward the nave)
            for (int k = 0; k < 2; k++)
            {
                float y = foot + Bay * k;
                float outerX = centre + lean * (half * 0.5f - Bay * (k + 0.5f));
                Half(prefab, tall, outerX, y, z, -lean, inside);
                if (k == 0) AshWall("ashwood_wall_2x2", centre - lean * Bay * 0.5f, y - 0.08f, z, false, inside, Bay + 0.16f);
            }
        }

        // One half-gable piece at (x, y foot, z) across the end, its tall edge toward `toward` (−1: −x, +1: +x),
        // its braced face inside as the walls'.
        static void Half(GameObject prefab, int tall, float x, float y, float z, int toward, Vector3 inside)
        {
            if (prefab == null) return;
            // (set well down into the row under it: its foot as drawn sits above its bounds' foot, and at 0.2 down a
            // slit still showed at each step, the user saw; it's thicker than a wall, so where they overlap it covers)
            Vector3 at = new Vector3(x, y - 0.4f, z);
            GameObject tri = SkyProp("ashwood_wall_roof_45", at, Vector3.zero);
            if (tri == null) return;
            AlongX(tri, at);
            // (fitted to a bay each way and over: as made it's 2.64 by 2.53, and its slope ran off the roof's)
            Bounds own = SkyBounds(tri);
            tri.transform.localScale = Vector3.Scale(tri.transform.localScale, new Vector3(Bay * 1.22f / Mathf.Max(0.1f, own.size.x), (Bay * 1.22f + 0.2f) / Mathf.Max(0.1f, own.size.y), 1f));
            Put(tri, at, false);
            // (turned to face inside, its tall edge goes the other way)
            int now = FaceInside(tri, at, inside) ? -tall : tall;
            if (now != toward) { tri.transform.localScale = new Vector3(-tri.transform.localScale.x, tri.transform.localScale.y, tri.transform.localScale.z); Put(tri, at, false); }
            Soaked(tri, Ash);
        }
    }

    // A leaf of the hall's door, opened and shut as the game's doors are (its own swing, played by the door's
    // animator; the game's Door can't be kept: it lives on the world's network, the hall's pieces don't), and its
    // pair with it. Each player's own: the hall is built on each machine alike, and a door open on one stays shut on
    // another, which only matters to who walks through it. (Public fields: the hall is a prefab, copied as such.)
    public class HallDoor : MonoBehaviour, Hoverable, Interactable
    {
        public HallDoor other;
        public string title;
        public Animator animator;
        public EffectList openFx, closeFx;
        bool open;
        static readonly List<HallDoor> all = new List<HallDoor>();

        void OnEnable() { all.Add(this); }
        void OnDisable() { all.Remove(this); }

        public string GetHoverName() { return Localization.instance.Localize(title); }
        public float GetHoverOffset() { return 0f; }
        public string GetHoverText()
        {
            return Localization.instance.Localize(title + "\n[<color=yellow><b>$KEY_Use</b></color>] " + (open ? "$piece_door_close" : "$piece_door_open"));
        }

        // (away from who opens it, as the game's doors: from outside into the hall, from inside out; it always went
        // in, the user said. Its forward is the hall's inside, both leaves' alike: the left one is mirrored across.)
        public bool Interact(Humanoid user, bool hold, bool alt)
        {
            if (hold) return false;
            int way = user != null && Vector3.Dot(transform.forward, user.transform.position - transform.position) > 0f ? -1 : 1;
            // (going out, from inside, once the hall's scene is seen and with the Heart on you: will you take it with
            // you? Rán's price, the keeping: RanChoice, the user's place for it; answered no, it stays shut)
            if (!open && way < 0 && RanChoice.AskKeep(user as Player)) return true;
            Set(!open, true, way);
            if (other != null) other.Set(open, false, way);
            return true;
        }

        public bool UseItem(Humanoid user, ItemDrop.ItemData item) { return false; }

        internal bool IsOpen { get { return open; } }

        // (Hafdís, coming in at the scene, opens it as anyone would: AegirScene; and shuts it again behind her)
        internal void Swing(bool to, bool sound, int way = 1)
        {
            Set(to, sound, way);
            if (other != null) other.Set(to, false, way);
        }

        // (state 1 swings it into the hall, -1 out of it; 0 shut)
        void Set(bool to, bool sound, int way = 1)
        {
            open = to;
            if (animator != null) animator.SetInteger("state", to ? way : 0);
            EffectList fx = to ? openFx : closeFx;
            if (sound && fx != null) fx.Create(transform.position, transform.rotation);
        }

#if IOV_DEV
        // (the photo tour's: every door of the hall open)
        internal static void OpenAll(int way)
        {
            foreach (HallDoor door in all.ToArray()) door.Set(true, false, way);
        }
#endif
    }
}
