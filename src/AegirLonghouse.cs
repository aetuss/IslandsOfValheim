using Jotunn.Managers;
using UnityEngine;

namespace IslandsOfValheim
{
    // Ægir's hall itself (2.1.58, the user's: "uzun ev gibi olsun", as their sea-floor picture had it): an old
    // longhouse sunk at the path's end, its door to the path (south), long walls of weathered planks between dark
    // posts, a steep shingle roof with carved dragons at the gable ends, kelp grown up round its foot.
    // Inside, as the tale has it (the hall dark since its light was lost): a long cold fire down the middle, the
    // drowned's tables either side, the empty hook on its chain before Ægir's high seat at the far end, his great
    // brewing cauldron by it. (The people, Ægir, Rán and Kólga come in the next step; the choice after.)
    static partial class IsletBuilder
    {
        // its walls' line: x ±LongW, from its front (z LongStart, the door) to its back (LongEnd)
        const float LongW = 6f, LongStart = 26f, LongEnd = 48f, LongWall = 4f;
        internal static float LongFloor; // the top of its plank floor

        static void AegirLonghouse()
        {
            int before = built;
            // The floor: old planks over the stone, two metres to a board.
            float top = 0f;
            for (float x = -LongW + 1f; x < LongW; x += 2f)
                for (float z = LongStart + 1f; z < LongEnd; z += 2f)
                {
                    GameObject plank = SkyProp("wood_floor", new Vector3(x, 0f, z), Vector3.zero);
                    if (plank == null) continue;
                    // (mostly sunk: its top a little over the stone, nothing to step up onto at the door)
                    float thick = SkyBounds(plank).size.y;
                    if (thick > 0.12f) Put(plank, new Vector3(x, 0.1f - thick, z), false);
                    top = Mathf.Max(top, SkyBounds(plank).max.y);
                }
            LongFloor = top;
            float eave = top + LongWall;

            // The long walls: planks two high between dark posts every 4 m, a beam along the top.
            float beamTop = eave + 0.3f, beamOuter = LongW + 0.15f;
            foreach (float side in new[] { -1f, 1f })
            {
                for (float z = LongStart + 1f; z < LongEnd; z += 2f)
                    for (float y = top; y < eave - 0.2f; y += 2f)
                        Plank(side * LongW, y, z, side > 0f ? 90f : -90f);
                for (float z = LongStart; z < LongEnd - 1f; z += 4f) Pillar(new Vector3(side * LongW, top, z), LongWall);
                Pillar(new Vector3(side * LongW, top, LongEnd), LongWall); // (the back corners: 22 m isn't a whole number of 4s)
                for (float z = LongStart + 2f; z < LongEnd; z += 4f)
                {
                    Vector3 at = new Vector3(side * LongW, eave, z);
                    GameObject beam = SkyProp("darkwood_beam4x4", at, Vector3.zero);
                    AlongZ(beam, at);
                    if (beam == null || side < 0f) continue;
                    Bounds bb = SkyBounds(beam);
                    beamTop = bb.max.y;
                    beamOuter = bb.max.x;
                }
            }
            // The ends: planks across, the door (4 m wide, the wall's height) in the front's middle between two
            // posts; a beam across each end's top, the door's lintel among them.
            foreach (float z in new[] { LongStart, LongEnd })
            {
                bool front = z == LongStart;
                for (float x = -LongW + 1f; x < LongW; x += 2f)
                {
                    if (front && Mathf.Abs(x) < 2f) continue;
                    for (float y = top; y < eave - 0.2f; y += 2f) Plank(x, y, z, 0f);
                }
                if (front) foreach (float x in new[] { -2f, 2f }) Pillar(new Vector3(x, top, z), LongWall);
                foreach (float x in new[] { -4f, 0f, 4f })
                {
                    Vector3 at = new Vector3(x, eave, z);
                    GameObject beam = SkyProp("darkwood_beam4x4", at, Vector3.zero);
                    AlongX(beam, at);
                }
                LongGable(z, beamTop - 0.12f);
            }
            float ridge = Roof(beamTop, beamOuter, LongStart, LongEnd, "darkwood_roof_45", "darkwood_roof_top_45", 0f);
            if (float.IsNaN(ridge)) ridge = beamTop + beamOuter;
            // carved dragons at the gable ends, looking out
            foreach (float z in new[] { LongStart - 0.9f, LongEnd + 0.9f })
            {
                GameObject dragon = SkyProp("wood_dragon1", new Vector3(0f, ridge - 1.2f, z), new Vector3(0f, z < LongStart ? 180f : 0f, 0f));
                if (dragon != null) Plugin.Debug("Ægir's hall: a dragon at the " + (z < LongStart ? "front" : "back") + ", spans z " + SkyBounds(dragon).min.z.ToString("F1") + ".." + SkyBounds(dragon).max.z.ToString("F1"));
            }

            LongInside(top, ridge);
            LongOvergrown();
            Plugin.Log.LogInfo("Ægir's hall: the longhouse, " + (built - before) + " pieces; floor " + top.ToString("F2") + ", eaves " + eave.ToString("F1") + ", ridge " + ridge.ToString("F1") +
                ", walls x ±" + LongW + " z " + LongStart + ".." + LongEnd);
        }

        // A wall plank (the game's 2 by 2 m wood wall), its middle at (x, z), its foot at y, turned to run along
        // the wall (yaw 0: across, x; 90: along, z).
        static void Plank(float x, float y, float z, float yaw)
        {
            GameObject go = SkyProp("woodwall", new Vector3(x, y, z), new Vector3(0f, yaw, 0f));
            if (go == null) return;
            // (old, sodden: darker than new wood)
            Soaked(go, new Color(0.42f, 0.46f, 0.42f));
        }

        // (one darkened copy of each of the game's materials, per shade: a property block wouldn't last, the hall
        // being copied from its prefab)
        static readonly System.Collections.Generic.Dictionary<string, Material> soaked = new System.Collections.Generic.Dictionary<string, Material>();

        // Darkened as wood long under the sea (the colour setting of the game's own shader on it, if it has one).
        static void Soaked(GameObject go, Color shade)
        {
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material m = mats[i];
                    if (m == null || !m.HasProperty("_Color")) continue;
                    string key = m.GetInstanceID() + ":" + shade;
                    Material dark;
                    if (!soaked.TryGetValue(key, out dark) || dark == null)
                    {
                        dark = new Material(m) { name = m.name + " (soaked)" };
                        dark.color = m.color * shade;
                        soaked[key] = dark;
                    }
                    mats[i] = dark;
                    changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        // The triangle of wall under the roof at one end, from its foot (y) up to the ridge: rows of the game's
        // half-gable piece (a right triangle, 2 by 2 m) at the slope's edge either side, tall edge inwards, and
        // whole planks between them. (As the trader's house's gable, IsletHarbour.Gable, but for a wide end.)
        static void LongGable(float z, float foot)
        {
            GameObject prefab = PrefabManager.Instance.GetPrefab("wood_wall_roof_45");
            int tall = prefab != null ? TallSide(prefab) : 1;
            for (int k = 0; ; k++)
            {
                float half = LongW - 2f * k, y = foot + 2f * k;
                if (half < 1.5f) break;
                foreach (float s in new[] { -1f, 1f })
                {
                    if (prefab == null) break;
                    GameObject tri = SkyProp("wood_wall_roof_45", new Vector3(s * (half - 1f), y, z), Vector3.zero);
                    if (tri == null) continue;
                    // (the tall edge to the middle: away from s)
                    if (tall != -(int)s) { tri.transform.localScale = new Vector3(-1f, 1f, 1f); Put(tri, new Vector3(s * (half - 1f), y, z), false); }
                    Soaked(tri, new Color(0.42f, 0.46f, 0.42f));
                }
                for (float x = -half + 3f; x < half - 2f; x += 2f) Plank(x, y, z, 0f);
            }
        }

        // ---- inside ----

        static void LongInside(float top, float ridge)
        {
            // The long fire down the middle, burning cold: the sea's own fire, since the hall's light was lost.
            foreach (float z in new[] { 32.5f, 38f })
            {
                GameObject hearth = SkyProp("hearth", new Vector3(0f, top, z), new Vector3(0f, 90f, 0f));
                ColdFire(hearth);
                HallLight(new Vector3(0f, top + 1.6f, z), new Color(0.35f, 0.9f, 1f), 9f, 1.3f);
            }
            // The drowned's tables either side, their benches facing them (the drowned themselves: the next step).
            foreach (float side in new[] { -1f, 1f })
                foreach (float z in new[] { 30.5f, 35.5f, 40.5f })
                {
                    Vector3 table = new Vector3(side * 3.6f, top, z);
                    GameObject t = SkyProp("piece_table_oak", table, Vector3.zero);
                    AlongZ(t, table);
                    if (t != null) Soaked(t, new Color(0.55f, 0.6f, 0.55f));
                    foreach (float off in new[] { -1.35f, 1.35f })
                    {
                        GameObject bench = SkySeat("piece_bench01", new Vector3(side * 3.6f + off, top, z), new Vector3(-Mathf.Sign(off), 0f, 0f));
                        if (bench != null) Soaked(bench, new Color(0.55f, 0.6f, 0.55f));
                    }
                }
            // The empty hook on its chain, before the high seat, where the light hung.
            Hook(new Vector3(0f, top, 43f), ridge - 0.7f - top);
            // Ægir's high seat at the far end on a dais of black stone, looking down the hall at the door; his great
            // cauldron by it (he brews for the gods), cold blue fires either side.
            float dais = Block(new Vector3(0f, top, 46.2f), 6f, 0.5f, 3.2f);
            SkySeat("piece_throne01", new Vector3(0f, dais, 46.7f), Vector3.back);
            foreach (float x in new[] { -2.8f, 2.8f }) Lamp("piece_groundtorch_blue", "piece_groundtorch", new Vector3(x, dais, 45.3f));
            GameObject cauldron = SkyProp("piece_cauldron", new Vector3(4.5f, top, 44.8f), new Vector3(0f, -30f, 0f));
            if (cauldron != null)
            {
                cauldron.transform.localScale *= 2f;
                Put(cauldron, new Vector3(4.5f, top, 44.8f), false);
                HallLight(new Vector3(4.5f, SkyBounds(cauldron).max.y + 0.3f, 44.8f), new Color(0.45f, 1f, 0.7f), 5f, 1.1f);
            }
            string fermenter = First("fermenter");
            if (fermenter != null) SkyProp(fermenter, new Vector3(-4.6f, top, 46f), new Vector3(0f, 90f, 0f));
            string barrel = First("barrell", "piece_barrel", "piece_chest_barrel");
            if (barrel != null)
            {
                SkyProp(barrel, new Vector3(-4.7f, top, 44.2f), new Vector3(0f, 20f, 0f));
                SkyProp(barrel, new Vector3(-3.8f, top, 44.0f), new Vector3(0f, 75f, 0f));
            }
            // a dim cold light through the whole hall, so its length is seen in the dark
            HallLight(new Vector3(0f, top + 5f, 30f), new Color(0.3f, 0.7f, 0.8f), 12f, 0.6f);
            HallLight(new Vector3(0f, top + 5f, 42f), new Color(0.3f, 0.7f, 0.8f), 12f, 0.6f);
        }

        // A fire's flames and light turned the cold blue-green of the sea's glow (its colour over its life made
        // white, keeping how it fades, so the start colour shows).
        static void ColdFire(GameObject go)
        {
            if (go == null) return;
            Color cold = new Color(0.45f, 0.95f, 1f);
            int n = 0;
            foreach (ParticleSystem p in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.MainModule main = p.main;
                main.startColor = new ParticleSystem.MinMaxGradient(cold);
                ParticleSystem.ColorOverLifetimeModule life = p.colorOverLifetime;
                if (life.enabled)
                {
                    ParticleSystem.MinMaxGradient was = life.color;
                    Gradient old = was.mode == ParticleSystemGradientMode.TwoGradients ? was.gradientMax : was.gradient;
                    GradientAlphaKey[] alpha = old != null ? old.alphaKeys : new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) };
                    Gradient white = new Gradient();
                    white.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, alpha);
                    life.color = new ParticleSystem.MinMaxGradient(white);
                }
                n++;
            }
            foreach (Light l in go.GetComponentsInChildren<Light>(true)) l.color = cold;
            Plugin.Debug("Ægir's hall: " + go.name + " burns cold (" + n + " particle systems)");
        }

        // ---- outside: grown over ----

        static void LongOvergrown()
        {
            // kelp up round its foot along both sides and at the back corners (none before the door)
            int seed = 300;
            foreach (float side in new[] { -1f, 1f })
                for (float z = LongStart + 2.5f; z < LongEnd; z += 5.5f)
                    KelpBed(side * (LongW + 1.1f), z + side * 0.8f, 4 + seed % 3, seed++);
            foreach (float x in new[] { -4.5f, 3.5f }) KelpBed(x, LongEnd + 1.2f, 5, seed++);
            KelpBed(-5f, LongStart - 1.2f, 3, seed++);
            KelpBed(5.2f, LongStart - 1.4f, 4, seed++);
            // and the mist's shoots, grown tall by its back corners
            string[] coral = { "YggaShoot2", "YggaShoot1" };
            int i = 0;
            foreach (float x in new[] { -LongW - 3f, LongW + 3f })
            {
                GameObject go = Copy(new[] { coral[i % 2] }, new Vector3(0f, i * 140f + 20f, 0f), 0f, true);
                if (go == null) continue;
                go.transform.localScale *= 0.7f + i * 0.1f;
                Seat(go, x, LongEnd - 1f + i * 1.5f, 0.03f);
                i++;
            }
        }
    }
}
