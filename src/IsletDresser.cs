#if IOV_DEV
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace IslandsOfValheim
{
    // 3.0.0's simple isles (the user's choice, 2026-12-20: simple, beautiful islets, many of them, made fast; no scenes,
    // no models of our own): an isle dressed in the game's own plants and rocks by rules over its own ground. Where
    // it is sand, where steep, where a grove; the draft written to disk, the isle rebuilt in place (the live tour),
    // the rules' numbers read from <drafts folder>/dress.txt each time, so they are tuned with the game open.
    // Development only: what it writes is an ordinary draft, built by the isles' builder as any other.
    static class IsleDresser
    {
        // the rules' numbers, as dress.txt gives them (key = value, # for notes); these when it doesn't
        static readonly Dictionary<string, float> defaults = new Dictionary<string, float>
        {
            { "step", 3.2f },          // the sample grid, metres (each point jittered within it)
            { "beach", 0.75f },        // sand: lower than this over the sea...
            { "beachSlope", 20f },     // ...and flatter than this, degrees
            { "cliffSlope", 33f },     // rock: steeper than this
            { "groveScale", 0.075f },  // the groves' noise: its size (smaller, bigger groves)
            { "grove", 0.56f },        // where the noise is over this, a grove
            { "bigTree", 0.20f },      // in a grove: a big tree's chance at a point...
            { "bigTreeGap", 8f },      // ...none closer to another than this
            { "smallTree", 0.16f },
            { "groveBush", 0.18f },
            { "openBush", 0.05f },
            { "berries", 0.025f },
            { "flowers", 0.03f },
            { "openRock", 0.015f },
            { "cliffRock", 0.14f },
            { "drift", 0.05f },        // on the sand: driftwood...
            { "shoreStone", 0.035f },  // ...a stone or flint...
            { "shoreRock", 0.045f },   // ...a boulder
            { "edgeTree", 0.6f },      // no big tree within this of the sand's edge (metres up)
        };

        static Dictionary<string, float> Read()
        {
            Dictionary<string, float> p = new Dictionary<string, float>(defaults);
            string file = Path.Combine(DevDrafts.Folder, "dress.txt");
            if (!File.Exists(file)) return p;
            foreach (string raw in File.ReadAllLines(file))
            {
                string line = raw.Split('#')[0].Trim();
                int eq = line.IndexOf('=');
                float v;
                if (eq > 0 && float.TryParse(line.Substring(eq + 1).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v)) p[line.Substring(0, eq).Trim()] = v;
            }
            return p;
        }

        // what grows and lies where (the Meadows; the other lands' lists come with them)
        static readonly string[] bigTrees = { "Beech1", "Beech1", "Birch1", "Birch2" };
        static readonly string[] smallTrees = { "IoV_Beech_small1", "IoV_Beech_small2", "IoV_Beech_small1" };
        static readonly string[] bushes = { "IoV_Bush01", "IoV_Bush01", "IoV_shrub_2", "IoV_Bush02_en" };
        static readonly string[] berries = { "IoV_RaspberryBush" };
        static readonly string[] flowers = { "IoV_Pickable_Dandelion", "IoV_Pickable_Mushroom" };
        static readonly string[] rocks = { "Rock_3", "Rock_4", "Rock_3" };
        static readonly string[] shoreStones = { "IoV_Pickable_Stone", "IoV_Pickable_Flint" };

        struct Spot { public float X, Z, R; }

        // The isle's draft, dressed: written over its file in the drafts folder. Its CORE markers and anything marked
        // "keep" in the old draft are kept (a hand-placed feature stays where it is).
        // count over 1: that many dressings (seeds seed, seed+1...), each line marked with its "variant"; each isle of the
        // design gets one of them by its own seed (IsleWork.Chosen): the same design not the same twice (the rules' page, 2-3
        // of each).
        internal static string Dress(IsleDesign d, int seed, int count = 1)
        {
            Dictionary<string, float> p = Read();
            List<string> lines = new List<string>();
            List<Spot> keepSpots = new List<Spot>();
            string file = DevDrafts.FileOf(d.DraftId) ?? Path.Combine(DevDrafts.Folder, d.DraftId + ".json"); // (a new isle: no draft yet)
            if (File.Exists(file))
                foreach (string line in File.ReadAllLines(file))
                    if (line.TrimStart().StartsWith("{\"kind\"") && !line.Contains("\"dressed\": 1")) // (everything not the dresser's own: placed by hand, captured from an old islet, a core)
                    {
                        lines.Add(line.Trim().TrimEnd(','));
                        float kx, kz;
                        if (Field(line, "x", out kx) && Field(line, "z", out kz)) keepSpots.Add(new Spot { X = kx, Z = kz, R = line.Contains("CORE") ? 0f : 2f });
                    }
            int kept = lines.Count;
            // (KT1, 2026-12-21) the hand-placed hints: GROVE markers (a grove there, whatever the noise says: trees where the
            // isle's heart should be hidden from the shore) and CLEAR markers (nothing grows there: a path, a landing)
            groves.Clear();
            clears.Clear();
            noBig.Clear(); // (NOBIG: no big tree there, so the heart stands over the trees round it)
            foreach (string line in lines)
            {
                bool g = line.Contains("\"prefab\": \"GROVE\""), c = line.Contains("\"prefab\": \"CLEAR\""), nb = line.Contains("\"prefab\": \"NOBIG\"");
                if (!g && !c && !nb) continue;
                float mx, mz, mr;
                if (!Field(line, "x", out mx) || !Field(line, "z", out mz)) continue;
                if (!Field(line, "radius", out mr)) mr = 6f;
                (g ? groves : c ? clears : noBig).Add(new Spot { X = mx, Z = mz, R = mr });
            }
            int before = lines.Count;
            int features = Features(d, p, lines, keepSpots);
            for (int i = before; i < lines.Count; i++) lines[i] = lines[i].TrimEnd('}') + ", \"dressed\": 1}"; // (its features too: made again each time)
            int counts = 0;
            for (int v = 1; v <= Mathf.Max(1, count); v++) counts += Generate(d, p, seed + v - 1, keepSpots, count > 1 ? v : 0, lines);
            StringBuilder b = new StringBuilder();
            b.Append("{\n  \"name\": \"").Append(d.DraftId).Append("\",\n  \"islet\": \"").Append(d.DraftId).Append("\",\n  \"rev\": 1,\n  \"tool\": \"iov dress (seed ").Append(seed).Append(", ").Append(Mathf.Max(1, count)).Append(" dressings)\",\n  \"count\": ").Append(lines.Count).Append(",\n  \"objects\": [\n");
            for (int i = 0; i < lines.Count; i++) b.Append("    ").Append(lines[i]).Append(i < lines.Count - 1 ? ",\n" : "\n");
            b.Append("  ]\n}\n");
            File.WriteAllText(file, b.ToString());
            return d.DraftId + ": " + Mathf.Max(1, count) + " dressings, " + counts + " things in all (seed " + seed + "), " + features + " feature lines, " + kept + " kept; to " + file;
        }

        static readonly List<Spot> groves = new List<Spot>(), clears = new List<Spot>(), noBig = new List<Spot>();

        static bool In(List<Spot> spots, float x, float z)
        {
            foreach (Spot s in spots) if ((s.X - x) * (s.X - x) + (s.Z - z) * (s.Z - z) < s.R * s.R) return true;
            return false;
        }

        static int Generate(IsleDesign d, Dictionary<string, float> p, int seed, List<Spot> keepSpots, int variant, List<string> lines)
        {
            System.Random r = new System.Random(seed);
            float ox = (float)r.NextDouble() * 500f, oz = (float)r.NextDouble() * 500f;
            List<Spot> taken = new List<Spot>(keepSpots);
            List<Spot> bigOnes = new List<Spot>();
            float step = p["step"], reach = d.Reach;
            int counts = 0;
            for (float gx = -reach; gx <= reach; gx += step)
                for (float gz = -reach; gz <= reach; gz += step)
                {
                    float x = gx + ((float)r.NextDouble() - 0.5f) * step * 0.9f, z = gz + ((float)r.NextDouble() - 0.5f) * step * 0.9f;
                    float h = d.GroundAt(x, z);
                    if (h < 0.12f) continue;   // (the sea, or off the isle)
                    float hx = (d.GroundAt(x + 0.7f, z) - d.GroundAt(x - 0.7f, z)) / 1.4f, hz = (d.GroundAt(x, z + 0.7f) - d.GroundAt(x, z - 0.7f)) / 1.4f;
                    float slope = Mathf.Atan(Mathf.Sqrt(hx * hx + hz * hz)) * Mathf.Rad2Deg;
                    float roll = (float)r.NextDouble();
                    float yaw = (float)r.NextDouble() * 360f;
                    string prefab = null;
                    float gap = 1.5f, above = 0f;
                    if (h < p["beach"] && slope < p["beachSlope"])
                    {
                        if ((roll -= p["drift"]) < 0f) { prefab = "IoV_Pickable_Branch"; gap = 2f; }
                        else if ((roll -= p["shoreStone"]) < 0f) { prefab = Pick(shoreStones, r); gap = 1.5f; }
                        else if ((roll -= p["shoreRock"]) < 0f) { prefab = Pick(rocks, r); gap = 2.5f; above = -0.45f; }
                    }
                    else if (slope > p["cliffSlope"])
                    {
                        if (slope < 48f && (roll -= p["cliffRock"]) < 0f) { prefab = Pick(rocks, r); gap = 2.5f; above = -0.55f; }
                    }
                    else
                    {
                        bool grove = In(groves, x, z) || Mathf.PerlinNoise(ox + x * p["groveScale"], oz + z * p["groveScale"]) > p["grove"];
                        if (grove)
                        {
                            if ((roll -= p["bigTree"]) < 0f && h > p["beach"] + p["edgeTree"] && Clear(bigOnes, x, z, p["bigTreeGap"]) && !In(noBig, x, z)) { prefab = Pick(bigTrees, r); gap = 3f; above = -0.1f; }
                            else if ((roll -= p["smallTree"]) < 0f) { prefab = Pick(smallTrees, r); gap = 2f; above = -0.05f; }
                            else if ((roll -= p["groveBush"]) < 0f) { prefab = Pick(bushes, r); gap = 1.8f; }
                        }
                        else
                        {
                            if ((roll -= p["openBush"]) < 0f) { prefab = Pick(bushes, r); gap = 1.8f; }
                            else if ((roll -= p["berries"]) < 0f) { prefab = Pick(berries, r); gap = 2f; }
                            else if ((roll -= p["flowers"]) < 0f) { prefab = Pick(flowers, r); gap = 1f; }
                            else if ((roll -= p["openRock"]) < 0f) { prefab = Pick(rocks, r); gap = 2.5f; above = -0.45f; }
                        }
                    }
                    if (prefab == null || !Clear(taken, x, z, gap) || d.InCore(x, z) || In(clears, x, z)) continue;
                    // (a boulder sunk the more the steeper the ground under it, its low side in the slope, not over it: on the
                    // cliffs the first ones stood out up to 1.8 m on their low side)
                    if (System.Array.IndexOf(rocks, prefab) >= 0) above = Mathf.Max(-1.8f, above - Mathf.Tan(slope * Mathf.Deg2Rad) * 1.1f);
                    taken.Add(new Spot { X = x, Z = z, R = gap });
                    if (System.Array.IndexOf(bigTrees, prefab) >= 0) bigOnes.Add(new Spot { X = x, Z = z, R = 0f });
                    string l = Line(prefab.StartsWith("IoV_Pickable") || prefab.StartsWith("Pickable") ? "pickable" : "prop", prefab, x, z, yaw, above).TrimEnd('}') + ", \"dressed\": 1}";
                    lines.Add(variant > 0 ? l.TrimEnd('}') + ", \"variant\": " + variant + "}" : l);
                    counts++;
                }
            return counts;
        }

        // What each design has besides its dressing (the Meadows; one or two each, so the isles differ in what they hold,
        // not only in their look): the game's own things and ours already made, placed by its ground.
        static readonly Dictionary<int, string[]> meadowsFeatures = new Dictionary<int, string[]>(); // (none now: the isles' content is placed by hand or captured; the kinds below stay for use)

        static int Features(IsleDesign d, Dictionary<string, float> p, List<string> lines, List<Spot> spots)
        {
            string[] kinds;
            if (d.Tier == null || d.Tier.Name != "Meadows" || !meadowsFeatures.TryGetValue(d.Number, out kinds)) return 0;
            int before = lines.Count;
            float reach = d.Reach;
            foreach (string kind in kinds)
            {
                if (kind == "fishing") { lines.Add(Line("prop", "IoV_FishingGround_Meadows", 0f, 0f, 0f, 0f)); continue; }
                if (kind == "lighthouse")
                {
                    // on the highest flat ground, 3 m round it flat enough for its foot; its core, nothing grows by it
                    float bx, bz;
                    if (Best(d, reach, 3f, 9f, (x, z, h) => h, out bx, out bz))
                    {
                        lines.Add("{\"kind\": \"marker\", \"prefab\": \"CORE\", \"x\": " + F(bx) + ", \"y\": 0, \"z\": " + F(bz) + ", \"yaw\": 0, \"qx\": 0, \"qy\": 0, \"qz\": 0, \"qw\": 1, \"aboveGround\": 0, \"radius\": 4.5}");
                        lines.Add(Line("prop", "IoV_Lighthouse_Meadows", bx, bz, Yaw(bx, bz), 0f));
                        spots.Add(new Spot { X = bx, Z = bz, R = 5.5f });
                    }
                    continue;
                }
                if (kind == "nest")
                {
                    // the greydwarfs' nest on flat ground towards the middle
                    float bx, bz;
                    if (Best(d, reach, 2.5f, 12f, (x, z, h) => -Mathf.Sqrt(x * x + z * z), out bx, out bz))
                    {
                        lines.Add(Line("prop", "IoV_Spawner_GreydwarfNest", bx, bz, Yaw(bx, bz), -0.2f));
                        spots.Add(new Spot { X = bx, Z = bz, R = 5f });
                    }
                    continue;
                }
                if (kind == "guards")
                {
                    // two greydwarfs and a shaman about the high ground, apart
                    string[] who = { "IoV_Spawner_Greydwarf", "IoV_Spawner_Greydwarf", "IoV_Spawner_Greydwarf_Shaman" };
                    foreach (string g in who)
                    {
                        float bx, bz;
                        List<Spot> held = spots;
                        if (Best(d, reach, 1.5f, 15f, (x, z, h) => h + (Clear(held, x, z, 6f) ? 0f : -100f), out bx, out bz))
                        {
                            lines.Add(Line("prop", g, bx, bz, 0f, 0f));
                            spots.Add(new Spot { X = bx, Z = bz, R = 3f });
                        }
                    }
                    continue;
                }
                if (kind == "chest")
                {
                    // the sea chest hidden by the shore (the user's choice for it: among rocks, coins round it): low, flat,
                    // furthest out, facing the sea; two boulders either side of it, a coin pile in front
                    float bx, bz;
                    if (Best(d, reach, 1.2f, 14f, (x, z, h) => (h > 0.5f && h < 1.6f ? Mathf.Sqrt(x * x + z * z) : -100f), out bx, out bz))
                    {
                        float yaw = Yaw(bx, bz), a = yaw * Mathf.Deg2Rad;
                        Vector3 fwd = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)), side = new Vector3(fwd.z, 0f, -fwd.x);
                        lines.Add(Line("prop", IsletBuilder.SeaChest, bx, bz, yaw, 0f));
                        lines.Add(Line("prop", "Rock_4", bx + side.x * 1.7f - fwd.x * 0.4f, bz + side.z * 1.7f - fwd.z * 0.4f, yaw + 40f, -0.4f));
                        lines.Add(Line("prop", "Rock_3", bx - side.x * 1.8f - fwd.x * 0.2f, bz - side.z * 1.8f - fwd.z * 0.2f, yaw - 70f, -0.5f));
                        lines.Add(Line("pickable", "IoV_Pickable_NestCoins", bx + fwd.x * 0.9f, bz + fwd.z * 0.9f, yaw, 0f));
                        spots.Add(new Spot { X = bx, Z = bz, R = 4f });
                    }
                    continue;
                }
            }
            return lines.Count - before;
        }

        // facing out from the isle's middle (a compass's degrees)
        static float Yaw(float x, float z) { return Mathf.Atan2(x, z) * Mathf.Rad2Deg; }

        // The best point (by score) on the isle that is land, no steeper than maxSlope, and land round it for radius.
        static bool Best(IsleDesign d, float reach, float radius, float maxSlope, System.Func<float, float, float, float> score, out float bx, out float bz)
        {
            bx = bz = 0f;
            float best = float.MinValue;
            for (float x = -reach; x <= reach; x += 1f)
                for (float z = -reach; z <= reach; z += 1f)
                {
                    float h = d.GroundAt(x, z);
                    if (h < 0.4f) continue;
                    bool ok = true;
                    float lo = h, hi = h;
                    for (int k = 0; k < 8 && ok; k++)
                    {
                        float a = k * 45f * Mathf.Deg2Rad, hk = d.GroundAt(x + radius * Mathf.Sin(a), z + radius * Mathf.Cos(a));
                        if (hk < 0.3f) ok = false;
                        lo = Mathf.Min(lo, hk);
                        hi = Mathf.Max(hi, hk);
                    }
                    if (!ok || Mathf.Atan2(hi - lo, 2f * radius) * Mathf.Rad2Deg > maxSlope) continue;
                    float s = score(x, z, h);
                    if (s > best) { best = s; bx = x; bz = z; }
                }
            return best > -50f;
        }

        static string Pick(string[] from, System.Random r) { return from[r.Next(from.Length)]; }

        static bool Clear(List<Spot> spots, float x, float z, float gap)
        {
            foreach (Spot s in spots)
            {
                float need = Mathf.Max(gap, s.R);
                if ((s.X - x) * (s.X - x) + (s.Z - z) * (s.Z - z) < need * need) return false;
            }
            return true;
        }

        static string F(float v) { return (Mathf.Abs(v) < 0.0005f ? 0f : v).ToString("0.###", CultureInfo.InvariantCulture); }

        static string Line(string kind, string prefab, float x, float z, float yaw, float above)
        {
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            return "{\"kind\": \"" + kind + "\", \"prefab\": \"" + prefab + "\", \"x\": " + F(x) + ", \"y\": 0, \"z\": " + F(z) + ", \"yaw\": " + F(yaw) +
                ", \"qx\": " + F(q.x) + ", \"qy\": " + F(q.y) + ", \"qz\": " + F(q.z) + ", \"qw\": " + F(q.w) + ", \"aboveGround\": " + F(above) + "}";
        }

        static bool Field(string line, string key, out float v)
        {
            v = 0f;
            int i = line.IndexOf("\"" + key + "\":");
            if (i < 0) return false;
            int s = i + key.Length + 3, e = s;
            while (e < line.Length && (char.IsDigit(line[e]) || line[e] == '-' || line[e] == '.' || line[e] == ' ')) e++;
            return float.TryParse(line.Substring(s, e - s).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v);
        }
    }
}
#endif
