using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;

namespace IslandsOfValheim
{
    // Ægir's hall as a tall stave hall (2.1.62, the user's pick after the ships and stone walls: "kaleye benziyor,
    // kaba"; and "çok basık olmamalı"): in tiers as the old stave churches stand. On a plinth of the Ashlands' grey
    // stone with steps up to it, a high middle hall (nave) on an arcade of ash-wood posts and arches, its walls rising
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
                float y = plinth;
                for (int i = -2; i <= 2; i++)
                    for (int k = 0; k < 5; k++)
                    {
                        GameObject tile = SkyProp("Piece_grausten_floor_4x4", new Vector3(i * 4.53f, y, 24f + 2.27f + k * 4.53f), Vector3.zero);
                        if (tile == null) continue;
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
                stair.transform.localScale = Vector3.Scale(stair.transform.localScale, new Vector3(1f, p / Mathf.Max(0.1f, sb.size.y), 1f));
                Put(stair, at, false);
                Soaked(stair, Grey);
                if (i == 0) Plugin.Debug("Ægir's hall: the steps " + SkyBounds(stair).size.ToString("F2") + " at " + SkyBounds(stair).center.ToString("F1"));
            }

            float zEnd = StaveEnd;
            // The aisles' outer walls, two high, along both sides.
            foreach (float side in new[] { -1f, 1f })
                for (int k = 0; k < Bays; k++)
                    for (int row = 0; row < 2; row++)
                        AshWall("ashwood_wall_2x2", side * AisleOut, p + row * 2.04f, StaveFront + Bay * (k + 0.5f), true);
            // The arcade between the nave and the aisles: posts at each bay's end, an arch over each bay.
            foreach (float side in new[] { -1f, 1f })
                for (int k = 0; k <= Bays; k++)
                {
                    float z = StaveFront + Bay * k;
                    for (int n = 0; n < 2; n++)
                    {
                        GameObject post = SkyProp("ashwood_pole_2m", new Vector3(side * NaveHalf, p + n * 2.04f, z), Vector3.zero);
                        Soaked(post, Ash);
                    }
                    if (k == Bays) continue;
                    Vector3 at = new Vector3(side * NaveHalf, p + AisleHigh, z + Bay * 0.5f);
                    GameObject arch = SkyProp("ashwood_arch_big", at, Vector3.zero, true);
                    if (arch != null) { AlongZ(arch, at); Put(arch, at, true); Soaked(arch, Ash); }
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
                    y = AshWall("ashwood_wall_2x2", side * NaveHalf, y, z, true);
                    y = AshWall("ashwood_wall_2x2", side * NaveHalf, y, z, true);
                    y = AshWall("ashwood_halfwall_1x2", side * NaveHalf, y, z, true);
                    y = AshWall("ashwood_decowall_tree", side * NaveHalf, y, z, true);
                    naveTop = Mathf.Max(naveTop, y);
                }
            // The ends: the nave's front and back walls up to its eaves (the door in the front's middle bay, two walls
            // high, posts either side of it and an arch over it), the aisles' ends up to their eaves.
            foreach (float z in new[] { StaveFront, zEnd })
            {
                bool front = z == StaveFront;
                for (int i = -2; i <= 2; i++)
                {
                    float x = i * Bay, y = p;
                    while (y < naveTop - 0.2f)
                    {
                        bool door = front && i == 0 && y < p + AisleHigh - 0.2f;
                        if (door) { y += 2.04f; continue; }
                        y = AshWall("ashwood_wall_2x2", x, y, z, false);
                    }
                }
                foreach (float side in new[] { -1f, 1f })
                    for (int i = 0; i < 2; i++)
                        for (int row = 0; row < 2; row++)
                            AshWall("ashwood_wall_2x2", side * (NaveHalf + Bay * (i + 0.5f)), p + row * 2.04f, z, false);
            }

            // The roofs: the aisles' lean-tos from their walls' tops up to the nave's walls, the nave's steep roof.
            float aisleEave = p + AisleHigh;
            foreach (float side in new[] { -1f, 1f }) LeanTo("piece_grausten_roof_45", side, AisleOut + 0.25f, aisleEave, 2f * Bay, StaveFront, zEnd);
            float ridge = Roof(naveTop, NaveHalf + 0.25f, StaveFront, zEnd, "piece_grausten_roof_45", "darkwood_roof_top_45", 0f);
            if (float.IsNaN(ridge)) ridge = naveTop + NaveHalf;
            // the gables: the nave's above its eaves, the aisles' above theirs, ash wood
            foreach (float z in new[] { StaveFront, zEnd })
            {
                StaveGable(z, naveTop + 0.05f, NaveHalf, 0f, 0);
                foreach (float side in new[] { -1f, 1f }) StaveGable(z, aisleEave + 0.05f, Bay * 2f, side * (NaveHalf + Bay), (int)side);
            }
            // carved dragons at the nave's gable peaks, looking out
            foreach (float z in new[] { StaveFront - 0.7f, zEnd + 0.7f })
                {
                    // (twice their size: as made they were a speck on the ridge from the path)
                    GameObject dragon = SkyProp("wood_dragon1", new Vector3(0f, ridge - 2.2f, z), new Vector3(0f, z < StaveFront ? 180f : 0f, 0f));
                    if (dragon != null) { dragon.transform.localScale *= 2.2f; Put(dragon, new Vector3(0f, ridge - 2.6f, z), false); Soaked(dragon, Ash); Plugin.Debug("Ægir's hall: a dragon " + SkyBounds(dragon).size.ToString("F1") + " at " + SkyBounds(dragon).center.ToString("F1")); }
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
            // the empty hook on its chain from the ridge, before where Ægir's seat will be
            Hook(new Vector3(0f, p, zEnd - 6f), ridge - 1.2f - p);
            Plugin.Log.LogInfo("Ægir's hall: the stave hall, " + (built - before) + " pieces; plinth " + p.ToString("F2") + ", aisles' eaves " + aisleEave.ToString("F1") +
                ", nave's eaves " + naveTop.ToString("F1") + ", ridge " + ridge.ToString("F1") + "; z " + StaveFront + ".." + zEnd.ToString("F1"));
        }

        // An ash-wood wall piece, its middle at (x, z), its foot at y, along z (or x); gives back its top.
        // (a little wider than its bay, so neighbours overlap: set edge to edge, the sea showed in a slit at every
        // joint, the tour saw; and, in a gable, as tall as a bay, so its rows climb as a 45° roof does)
        static float AshWall(string name, float x, float y, float z, bool alongZ, float tall = 0f)
        {
            Vector3 at = new Vector3(x, y, z);
            GameObject go = SkyProp(name, at, Vector3.zero);
            if (go == null) return y + 2.04f;
            Bounds own = SkyBounds(go);
            float wide = Mathf.Max(own.size.x, own.size.z);
            go.transform.localScale = Vector3.Scale(go.transform.localScale, new Vector3(Bay * 1.07f / Mathf.Max(0.1f, wide), tall > 0f ? tall / Mathf.Max(0.1f, own.size.y) : 1f, 1f));
            Put(go, at, false);
            if (alongZ) AlongZ(go, at); else AlongX(go, at);
            Soaked(go, Ash);
            return SkyBounds(go).max.y;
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
            int rows = Mathf.Max(1, Mathf.RoundToInt(run / across));
            for (int k = 0; k < rows; k++)
                for (float z = start - 1f + width * 0.5f; z < end + 1f; z += width)
                {
                    Vector3 edge = new Vector3(side * outer, eave, z) + new Vector3(-side * across, rise, 0f) * k;
                    GameObject go = SkyPivot(shingle, edge - turn * Mid(snaps, true), turn);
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
            if (lean == 0)
            {
                for (int k = 0; ; k++)
                {
                    float h = half - Bay * k, y = foot + Bay * k;
                    if (h < Bay * 0.5f) break;
                    foreach (float s in new[] { -1f, 1f }) Half(prefab, tall, centre + s * (h - Bay * 0.5f), y, z, -(int)s);
                    for (float x = -h + Bay * 1.5f; x < h - Bay; x += Bay) AshWall("ashwood_wall_2x2", centre + x, y, z, false, Bay);
                }
                return;
            }
            // (an aisle's: from its outer wall (lean's side) rising toward the nave)
            for (int k = 0; k < 2; k++)
            {
                float y = foot + Bay * k;
                float outerX = centre + lean * (half * 0.5f - Bay * (k + 0.5f));
                Half(prefab, tall, outerX, y, z, -lean);
                if (k == 0) AshWall("ashwood_wall_2x2", centre - lean * Bay * 0.5f, y, z, false, Bay);
            }
        }

        // One half-gable piece at (x, y foot, z) across the end, its tall edge toward `toward` (−1: −x, +1: +x).
        static void Half(GameObject prefab, int tall, float x, float y, float z, int toward)
        {
            if (prefab == null) return;
            GameObject tri = SkyProp("ashwood_wall_roof_45", new Vector3(x, y, z), Vector3.zero);
            if (tri == null) return;
            AlongX(tri, new Vector3(x, y, z));
            // (fitted to a bay each way: as made it's 2.64 by 2.53, and its slope ran off the roof's)
            Bounds own = SkyBounds(tri);
            tri.transform.localScale = Vector3.Scale(tri.transform.localScale, new Vector3(Bay * 1.22f / Mathf.Max(0.1f, own.size.x), Bay * 1.22f / Mathf.Max(0.1f, own.size.y), 1f)); // (over: at a bay each, slits showed at its steps)
            Put(tri, new Vector3(x, y - 0.2f, z), false);
            if (tall != toward) { tri.transform.localScale = new Vector3(-tri.transform.localScale.x, tri.transform.localScale.y, tri.transform.localScale.z); Put(tri, new Vector3(x, y - 0.2f, z), false); }
            Soaked(tri, Ash);
        }
    }
}
