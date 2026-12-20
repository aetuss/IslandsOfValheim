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
        internal static string Dress(IsleDesign d, int seed)
        {
            Dictionary<string, float> p = Read();
            System.Random r = new System.Random(seed);
            float ox = (float)r.NextDouble() * 500f, oz = (float)r.NextDouble() * 500f;
            List<string> lines = new List<string>();
            List<Spot> taken = new List<Spot>();
            List<Spot> bigOnes = new List<Spot>();
            string file = DevDrafts.FileOf(d.DraftId) ?? Path.Combine(DevDrafts.Folder, d.DraftId + ".json"); // (a new isle: no draft yet)
            if (File.Exists(file))
                foreach (string line in File.ReadAllLines(file))
                    if (line.Contains("\"CORE\"") || line.Contains("\"keep\": 1"))
                    {
                        lines.Add(line.Trim().TrimEnd(','));
                        float kx, kz;
                        if (Field(line, "x", out kx) && Field(line, "z", out kz)) taken.Add(new Spot { X = kx, Z = kz, R = line.Contains("CORE") ? 0f : 2f });
                    }
            int kept = lines.Count;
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
                        if ((roll -= p["cliffRock"]) < 0f) { prefab = Pick(rocks, r); gap = 2.5f; above = -0.55f; }
                    }
                    else
                    {
                        bool grove = Mathf.PerlinNoise(ox + x * p["groveScale"], oz + z * p["groveScale"]) > p["grove"];
                        if (grove)
                        {
                            if ((roll -= p["bigTree"]) < 0f && h > p["beach"] + p["edgeTree"] && Clear(bigOnes, x, z, p["bigTreeGap"])) { prefab = Pick(bigTrees, r); gap = 3f; above = -0.1f; }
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
                    if (prefab == null || !Clear(taken, x, z, gap) || d.InCore(x, z)) continue;
                    taken.Add(new Spot { X = x, Z = z, R = gap });
                    if (System.Array.IndexOf(bigTrees, prefab) >= 0) bigOnes.Add(new Spot { X = x, Z = z, R = 0f });
                    lines.Add(Line(prefab.StartsWith("IoV_Pickable") || prefab.StartsWith("Pickable") ? "pickable" : "prop", prefab, x, z, yaw, above));
                    counts++;
                }
            StringBuilder b = new StringBuilder();
            b.Append("{\n  \"name\": \"").Append(d.DraftId).Append("\",\n  \"islet\": \"").Append(d.DraftId).Append("\",\n  \"rev\": 1,\n  \"tool\": \"iov dress (seed ").Append(seed).Append(")\",\n  \"count\": ").Append(lines.Count).Append(",\n  \"objects\": [\n");
            for (int i = 0; i < lines.Count; i++) b.Append("    ").Append(lines[i]).Append(i < lines.Count - 1 ? ",\n" : "\n");
            b.Append("  ]\n}\n");
            File.WriteAllText(file, b.ToString());
            return d.DraftId + ": " + counts + " things dressed (seed " + seed + "), " + kept + " kept; to " + file;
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
