using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;

namespace IslandsOfValheim
{
    // What the old tales put about Ægir's hall (2.1.50, the user's pick of three): the nine wave-daughters of Ægir
    // and Rán standing in a ring across the way to the hall; Rán's own net, that the drowned are gathered in, torn
    // (the tear the wanderer made at Hafgufa) and still holding many of them; and the drowned themselves, whom Rán
    // keeps here, not in Valhalla: about the wrecks and the great bones, walking round the daughters' ring, waiting
    // before the hall's door, and by the net one who wasn't freed when it tore (the mourner's brother, at the
    // village's memorial).
    // (2.1.51: the user found 2.1.50's net poor, pale and with one soul in it; the stones plain; the shades few, and
    // one seen through the kelp in front of it.)
    static partial class IsletBuilder
    {
        // ---- the wave-daughters' ring ----

        internal static readonly Vector2 RingAt = new Vector2(0f, 4f);
        internal const float RingR = 11f;
        internal static readonly string[] DaughterNames = { "Himinglæva", "Dúfa", "Blóðughadda", "Hefring", "Uðr", "Hrönn", "Bylgja", "Dröfn", "Kólga" };
        // where each stands round the ring (degrees from north, clockwise): a gap where the path comes in and goes
        // on (nine can't stand evenly with both), Kólga in the middle of the western five
        static readonly float[] DaughterAt = { 342f, 22f, 67f, 112f, 158f, 198f, 234f, 306f, 270f };
        internal const int KolgaStone = 8;

        static void SeaDaughters()
        {
            // nothing else within the ring, nor close round it
            taken.Add(new Vector3(RingAt.x, RingAt.y, RingR + 1.5f));
            for (int i = 0; i < DaughterNames.Length; i++)
            {
                float a = DaughterAt[i] * Mathf.Deg2Rad;
                float x = RingAt.x + Mathf.Sin(a) * RingR, z = RingAt.y + Mathf.Cos(a) * RingR;
                bool kolga = i == KolgaStone;
                GameObject go = Copy(new[] { i % 2 == 0 ? "rock4_coast" : "Rock_3", "Rock_3" }, Vector3.zero, 0f, true);
                if (go == null) continue;
                // a rough standing stone: the sea's rock drawn up tall and narrow, each its own height
                Bounds b = LocalBounds(go);
                float tall = kolga ? 5.6f : 3.9f + (i * 7 % 5) * 0.3f, wide = kolga ? 1.9f : 1.5f, deep = kolga ? 1.2f : 1f;
                go.transform.localScale = Vector3.Scale(go.transform.localScale, new Vector3(wide / Mathf.Max(0.1f, b.size.x), tall / Mathf.Max(0.1f, b.size.y), deep / Mathf.Max(0.1f, b.size.z)));
                // its face to the ring's middle, a little out of true, as old stones lean
                float face = Mathf.Atan2(RingAt.x - x, RingAt.y - z) * Mathf.Rad2Deg;
                go.transform.localRotation = Quaternion.Euler(SNoise(i, 5f) * 5f, face + SNoise(i, 6f) * 8f, SNoise(i, 7f) * 5f);
                Seat(go, x, z, 0.1f);
                go.AddComponent<WaveDaughter>().which = i;
                // her name cut down its face in the old runes, glowing (and its light at her foot) as a slow wave goes
                // round the ring (DaughterRunes: made as the hall's copy wakes, on the stone as it is there)
                Vector2 inward = new Vector2(RingAt.x - x, RingAt.y - z).normalized;
                DaughterRunes runes = go.AddComponent<DaughterRunes>();
                runes.which = i;
                runes.angle = DaughterAt[i];
                runes.inward = new Vector3(inward.x, 0f, inward.y);
                // and what's been left for her at her foot by those who sail: a little gold, amber, a ruby
                for (int k = 0; k < 3; k++)
                {
                    float side = (k - 1) * 0.55f, ox = x + inward.x * (1.25f + (k % 2) * 0.25f) - inward.y * side, oz = z + inward.y * (1.25f + (k % 2) * 0.25f) + inward.x * side;
                    string gift = Riches[(i * 3 + k) % Riches.Length];
                    if (PrefabManager.Instance.GetPrefab(gift) != null) SkyProp(gift, new Vector3(ox, SeabedAt(ox, oz), oz), new Vector3(0f, i * 40f + k * 70f, 0f));
                }
            }
        }

        // (the path's glowing stones stop at the ring: the ring's own lights take over)
        static bool InRing(float x, float z) { return new Vector2(x - RingAt.x, z - RingAt.y).magnitude < RingR + 1.5f; }

        // ---- Rán's net ----

        // (2.1.52: 2.1.50-2.1.51 stood it up as a wall, a fence the user found poor both times, the drowned in it
        // worse. Now it lies as a lost net lies on the sea floor: fallen over a rock, a wreck's boards and the dead,
        // tented over them and sagging between, a ragged hole torn through it, its floats lying on the sand by its
        // edge. (2.1.53's floats held it up in peaks; the user wanted them down on the ground.)
        const float NetA = 4.2f, NetB = 3.3f, NetGrid = 0.175f;
        static Vector3 netCentre;
        static Quaternion netTurn;
        static readonly List<Bounds> netOver = new List<Bounds>();
        static Material netMaterial;
        internal static readonly Color NetStrand = new Color(0.17f, 0.16f, 0.11f, 0.88f);
        // where its floats are tied on: (along, across), by its edge
        static readonly Vector2[] NetFloats = { new Vector2(-3.6f, 2.8f), new Vector2(3.5f, 2.5f), new Vector2(0.7f, -3f) };

        static Vector3 NetAt(float a, float b) { return netCentre + netTurn * new Vector3(a, 0f, b); }

        static void RansNet()
        {
            float x = -18f, z = 8f;
            if (!FreeSpot(ref x, ref z, 5f, 1.5f, 14f)) { Plugin.Debug("Ægir's hall: no room for Rán's net"); return; }
            netCentre = new Vector3(x, 0f, z);
            netTurn = Quaternion.Euler(0f, 25f, 0f);
            netOver.Clear();
            // what it fell over: a rock, a wreck's bottom boards, the drowned and their bones
            GameObject rock = Copy(new[] { "Rock_3", "rock4_coast" }, new Vector3(0f, 40f, 0f), 2.4f, true);
            if (rock != null) { Vector3 r = NetAt(0.9f, 0.7f); Seat(rock, r.x, r.z, 0.35f); netOver.Add(SkyBounds(rock)); }
            NetBody("shipwreck_karve_bottomboards", -1.7f, -1f, 55f, 0.05f);
            NetBody("crypt_skeleton_laying", 2f, -1.5f, 10f, 0.02f);
            NetBody("Pickable_ForestCryptRemains01", -2.3f, 1.7f, 95f, 0.02f);
            NetBody("Pickable_ForestCryptRemains03", 2.8f, 1.5f, 200f, 0.02f);
            NetBody("bone_stack", 0.3f, -2.3f, 30f, 0.05f);

            // How it lies: a sheet of knots settling under its own weight onto what's under it (each knot again and
            // again to the middle of its neighbours, a little lower, never below what's under it).
            int na = Mathf.RoundToInt(NetA * 2f / NetGrid) + 1, nb = Mathf.RoundToInt(NetB * 2f / NetGrid) + 1;
            float[,] h = new float[na, nb], under = new float[na, nb];
            for (int i = 0; i < na; i++)
                for (int k = 0; k < nb; k++)
                {
                    Vector3 p = NetAt(-NetA + i * NetGrid, -NetB + k * NetGrid);
                    under[i, k] = NetUnder(p.x, p.z);
                    h[i, k] = under[i, k];
                }
            for (int pass = 0; pass < 400; pass++)
                for (int i = 0; i < na; i++)
                    for (int k = 0; k < nb; k++)
                    {
                        float sum = 0f;
                        int count = 0;
                        if (i > 0) { sum += h[i - 1, k]; count++; }
                        if (i < na - 1) { sum += h[i + 1, k]; count++; }
                        if (k > 0) { sum += h[i, k - 1]; count++; }
                        if (k < nb - 1) { sum += h[i, k + 1]; count++; }
                        h[i, k] = Mathf.Max(under[i, k], sum / count - 0.004f);
                    }

            List<Vector3> v = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>(), sway = new List<Vector2>();
            List<int> t = new List<int>();
            System.Random dice = new System.Random(77);
            Quaternion back = Quaternion.Inverse(netTurn);
            System.Func<int, int, Vector3> knot = (i, k) =>
            {
                Vector3 p = NetAt(-NetA + i * NetGrid, -NetB + k * NetGrid);
                p.y = h[i, k];
                return back * (p - netCentre);
            };
            System.Func<int, int, float> lifted = (i, k) => Mathf.Clamp01((h[i, k] - under[i, k]) / 1.2f);
            // the mesh: diamonds, strands crossing slantwise from knot to knot
            for (int i = 0; i < na - 1; i++)
                for (int k = 0; k < nb; k++)
                {
                    if ((i + k) % 2 != 0) continue;
                    for (int dir = -1; dir <= 1; dir += 2)
                    {
                        int k2 = k + dir;
                        if (k2 < 0 || k2 >= nb) continue;
                        double roll = dice.NextDouble();
                        if (roll < 0.03) continue; // (worn through here and there)
                        int colour = roll < 0.22 ? PalWeed : PalStrand; // (and weed grown on some)
                        bool out0 = NetGone(i, k, na, nb), out1 = NetGone(i + 1, k2, na, nb);
                        if (out0 && out1) continue;
                        Vector3 a = knot(i, k), b = knot(i + 1, k2);
                        if (out0 || out1)
                        {
                            // a strand the tear cut: its loose end lifting in the water
                            if (roll > 0.6) continue;
                            Vector3 from = out0 ? b : a, toward = (out0 ? a : b) - from;
                            Vector3 end = from + new Vector3(toward.x * 0.6f, Vector3.Distance(a, b) * 0.8f, toward.z * 0.6f);
                            Strand(v, uv, sway, t, from, end, back * Vector3.right, 0.028f, colour, 0.2f, 1.2f, (i + k) * 0.37f);
                            continue;
                        }
                        Vector3 n = NetNormal(h, i, k, na, nb);
                        Strand(v, uv, sway, t, a, b, n, 0.03f, colour, lifted(i, k), lifted(i + 1, k2), (i + k) * 0.37f);
                    }
                }
            // its floats lying on the sand just off its edge, each on a short slack line from the net
            const float FloatR = 0.22f;
            foreach (Vector2 f in NetFloats)
            {
                int i = Mathf.Clamp(Mathf.RoundToInt((f.x + NetA) / NetGrid), 0, na - 1), k = Mathf.Clamp(Mathf.RoundToInt((f.y + NetB) / NetGrid), 0, nb - 1);
                Vector3 tie = knot(i, k);
                Vector3 outward = new Vector3(f.x, 0f, f.y).normalized;
                Vector3 rest = tie + outward * 0.7f;
                Vector3 world = netCentre + netTurn * rest;
                rest.y = NetUnder(world.x, world.z);
                // (the line along the sand to the ball's foot; the ball a little sunk in)
                Strand(v, uv, sway, t, tie + Vector3.up * 0.02f, rest + Vector3.up * 0.03f, Vector3.up, 0.035f, PalRope, 0f, 0f, (i + k) * 0.37f);
                Float(v, uv, sway, t, rest + outward * FloatR + Vector3.up * (FloatR * 0.7f), FloatR, 0f, (i + k) * 0.37f);
            }
            // (both faces)
            int n0 = t.Count;
            for (int i = 0; i < n0; i += 3) { t.Add(t[i]); t.Add(t[i + 2]); t.Add(t[i + 1]); }

            Mesh mesh = new Mesh();
            mesh.name = "IoV_RansNet";
            mesh.indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, sway);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            if (netMaterial == null)
            {
                // its colours from a little picture of them (2.1.50 gave them by the mesh's own colours, which the
                // shader here doesn't take: the net came out white), drawn among the drowned, each in the order of
                // how far it is, so one behind it is behind it
                netMaterial = new Material(ValhallaClouds.Find("Sprites/Default"));
                netMaterial.mainTexture = NetPalette();
                netMaterial.renderQueue = SeaDrowned.Queue;
            }
            GameObject go = Solid("IoV_RansNet", mesh, netMaterial, netCentre, netTurn);
            go.AddComponent<RansNetSway>();
            // what tells you what it is (not solid: you walk over it)
            BoxCollider over = go.AddComponent<BoxCollider>();
            float mid = SeabedAt(netCentre.x, netCentre.z);
            // (its middle only: 2.1.52's covered all of it, and the brother knelt at its edge could hardly be
            // pointed at through it, the user said)
            over.center = new Vector3(0f, mid + 0.8f, 0f);
            over.size = new Vector3(NetA * 1.1f, 1.6f, NetB * 1.1f);
            go.layer = LayerMask.NameToLayer("piece_nonsolid");
            go.AddComponent<RansNetHover>();
            built++;
            Plugin.Debug("Ægir's hall: Rán's net at " + x.ToString("F0") + ", " + z.ToString("F0") + " (" + v.Count + " points)");
            // the one who wasn't freed when it tore: knelt at its edge on the path's side, his hands on it, looking
            // at those still under it
            Vector3 toPath = new Vector3(-netCentre.x, 0f, 0f).normalized;
            Vector3 by = netCentre + toPath * 5.6f;
            AddDrowned(by.x, by.z, Yaw(-toPath), SeaDrowned.Brother, "kneel");
        }

        // The ground under the net, or what lies on it (each a dome over its own bounds).
        static float NetUnder(float x, float z)
        {
            float ground = SeabedAt(x, z) + 0.04f, top = ground;
            foreach (Bounds b in netOver)
            {
                float ex = (x - b.center.x) / (b.extents.x + 0.15f), ez = (z - b.center.z) / (b.extents.z + 0.15f), e = ex * ex + ez * ez;
                if (e >= 1f) continue;
                top = Mathf.Max(top, ground + (b.max.y + 0.04f - ground) * Mathf.Pow(1f - e, 0.3f));
            }
            return top;
        }

        // Not there: past its ragged edge, or in the hole torn through it.
        static bool NetGone(int i, int k, int na, int nb)
        {
            float a = -NetA + i * NetGrid, b = -NetB + k * NetGrid;
            float edge = Mathf.Max(Mathf.Abs(a) / NetA, Mathf.Abs(b) / NetB);
            if (edge > 0.9f + 0.1f * Mathf.PerlinNoise(a * 0.9f + 5f, b * 0.9f + 1f)) return true;
            float du = (a + 1.4f) / 1.25f, dv = (b - 0.2f) / 0.9f;
            return du * du + dv * dv < 0.7f + 0.6f * Mathf.PerlinNoise(a * 1.4f + 3f, b * 1.4f + 9f);
        }

        static Vector3 NetNormal(float[,] h, int i, int k, int na, int nb)
        {
            float da = (h[Mathf.Min(i + 1, na - 1), k] - h[Mathf.Max(i - 1, 0), k]) / (2f * NetGrid);
            float db = (h[i, Mathf.Min(k + 1, nb - 1)] - h[i, Mathf.Max(k - 1, 0)]) / (2f * NetGrid);
            return new Vector3(-da, 1f, -db).normalized;
        }

        const int PalStrand = 0, PalWeed = 1, PalRope = 2, PalFloatDark = 3, PalFloatLit = 4;
        static Texture2D netPalette;

        static Texture2D NetPalette()
        {
            if (netPalette != null) return netPalette;
            Color[] colours = { NetStrand, new Color(0.17f, 0.24f, 0.11f, 0.88f), new Color(0.2f, 0.17f, 0.11f, 1f), new Color(0.12f, 0.14f, 0.1f, 1f), new Color(0.36f, 0.4f, 0.3f, 1f), Color.black, Color.black, Color.black };
            netPalette = new Texture2D(8, 1, TextureFormat.RGBA32, false);
            netPalette.wrapMode = TextureWrapMode.Clamp;
            netPalette.filterMode = FilterMode.Bilinear;
            for (int i = 0; i < 8; i++) netPalette.SetPixel(i, 0, colours[i]);
            netPalette.Apply();
            return netPalette;
        }

        static Vector2 Pal(float at) { return new Vector2((at + 0.5f) / 8f, 0.5f); }

        static void NetBody(string name, float a, float b, float yaw, float sink)
        {
            Vector3 at = NetAt(a, b);
            GameObject go = SkyProp(name, Vector3.zero, new Vector3(0f, yaw, 0f));
            if (go == null) return;
            Seat(go, at.x, at.z, sink);
            netOver.Add(SkyBounds(go));
        }

        // One strand: a thin ribbon from a to b lying in the net's face, its colour from the palette.
        static void Strand(List<Vector3> v, List<Vector2> uv, List<Vector2> sway, List<int> t, Vector3 a, Vector3 b, Vector3 normal, float width, int colour, float wa, float wb, float phase)
        {
            Vector3 side = Vector3.Cross(b - a, normal);
            if (side.sqrMagnitude < 1e-8f) side = Vector3.Cross(b - a, Vector3.up);
            if (side.sqrMagnitude < 1e-8f) side = Vector3.right;
            side = side.normalized * width * 0.5f;
            int s = v.Count;
            v.Add(a - side); v.Add(a + side); v.Add(b - side); v.Add(b + side);
            for (int i = 0; i < 4; i++) uv.Add(Pal(colour));
            sway.Add(new Vector2(wa, phase)); sway.Add(new Vector2(wa, phase)); sway.Add(new Vector2(wb, phase)); sway.Add(new Vector2(wb, phase));
            t.Add(s); t.Add(s + 2); t.Add(s + 1); t.Add(s + 1); t.Add(s + 2); t.Add(s + 3);
        }

        // A float: a small ball, lighter on top (its shade from the palette's dark to its light).
        static void Float(List<Vector3> v, List<Vector2> uv, List<Vector2> sway, List<int> t, Vector3 at, float r, float w, float phase)
        {
            const int rings = 5, segs = 8;
            int s = v.Count;
            for (int i = 0; i <= rings; i++)
            {
                float lat = Mathf.PI * i / rings, y = Mathf.Cos(lat), ring = Mathf.Sin(lat);
                for (int j = 0; j <= segs; j++)
                {
                    float lon = Mathf.PI * 2f * j / segs;
                    v.Add(at + new Vector3(Mathf.Cos(lon) * ring, y * 0.85f, Mathf.Sin(lon) * ring) * r);
                    uv.Add(Pal(Mathf.Lerp(PalFloatDark, PalFloatLit, y * 0.5f + 0.5f)));
                    sway.Add(new Vector2(w, phase));
                }
            }
            for (int i = 0; i < rings; i++)
                for (int j = 0; j < segs; j++)
                {
                    int a = s + i * (segs + 1) + j, b = a + segs + 1;
                    t.Add(a); t.Add(b); t.Add(a + 1); t.Add(a + 1); t.Add(b); t.Add(b + 1);
                }
        }

        // ---- the drowned ----

        // (2.1.52: 2.1.51's stood about doing nothing, all dressed alike, the user said; five waiting before the hall's
        // door taken out, as the user marked them. Now each about something: kneeling by their dead, sitting by
        // their wreck, in despair by the great bones, kneeling and bowing to the daughters, walking round their ring,
        // one going from wreck to wreck looking for someone; dressed each their own way.)
        static readonly List<Vector4> drowned = new List<Vector4>();
        static readonly List<string> drownedActs = new List<string>();
        static readonly List<Vector3> wrecksAt = new List<Vector3>();

        static float Yaw(Vector3 dir) { return Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg; }

        static void AddDrowned(float x, float z, float yaw, int kind, string act = "")
        {
            drowned.Add(new Vector4(x, z, yaw, kind));
            drownedActs.Add(act ?? "");
            // (kept clear: no kelp or tree grown up through one: 2.1.50-2.1.51 had one standing in a bed of kelp)
            if (kind != SeaDrowned.Walking && kind != SeaDrowned.Searching) taken.Add(new Vector3(x, z, 0.8f));
        }

        // By what drowned them: one kneeling by the body, one sitting on the sand a little off, looking at the wreck.
        static void DrownedBy(Vector3 body, Vector3 wreck)
        {
            wrecksAt.Add(new Vector3(wreck.x, 0f, wreck.y));
            Vector2 away = new Vector2(body.x - wreck.x, body.y - wreck.y);
            away = away.sqrMagnitude > 0.01f ? away.normalized : Vector2.left;
            Vector2 side = new Vector2(-away.y, away.x);
            // (a step off them both: 2.1.52's knelt and sat right up against the bones, the user showed)
            float kx = body.x + side.x * (body.z + 1.1f), kz = body.y + side.y * (body.z + 1.1f);
            if (FromPath(kx, kz) > 3f) AddDrowned(kx, kz, Yaw(new Vector3(body.x - kx, 0f, body.y - kz)), SeaDrowned.Acting, "kneel");
            float sx = body.x - side.x * (body.z + 2f) + away.x * 1.6f, sz = body.y - side.y * (body.z + 2f) + away.y * 1.6f;
            if (FromPath(sx, sz) > 3f) AddDrowned(sx, sz, Yaw(new Vector3(wreck.x - sx, 0f, wreck.y - sz)), SeaDrowned.Acting, "sit");
        }

        // One by a great beast's bones, on its side towards the path, facing them.
        static void DrownedNear(Bounds b, string act)
        {
            Vector2 toward = new Vector2(-b.center.x, -b.center.z);
            toward = toward.sqrMagnitude > 0.01f ? toward.normalized : Vector2.down;
            float reach = Mathf.Max(b.extents.x, b.extents.z) + 1.5f;
            float x = b.center.x + toward.x * reach, z = b.center.z + toward.y * reach;
            if (FromPath(x, z) < 3f || InRing(x, z)) return;
            AddDrowned(x, z, Yaw(new Vector3(-toward.x, 0f, -toward.y)), SeaDrowned.Acting, act);
        }

        static void SeaDrownedHere()
        {
            // three walking slowly round the daughters' ring, outside it, a third of the way apart
            for (int i = 0; i < 3; i++) AddDrowned(RingAt.x, RingAt.y, i * 120f, SeaDrowned.Walking);
            // one kneeling before Kólga's stone, one bowing to Blóðughadda's, inside the ring
            foreach (int stone in new[] { KolgaStone, 2 })
            {
                float a = DaughterAt[stone] * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
                // (back from her gifts at her foot: 2.1.52's knelt and bowed on them, the user showed)
                Vector2 at = RingAt + dir * (RingR - 3.3f);
                AddDrowned(at.x, at.y, Yaw(new Vector3(dir.x, 0f, dir.y)), SeaDrowned.Acting, stone == KolgaStone ? "kneel" : "bow");
            }
            // and one going from wreck to wreck, looking
            if (wrecksAt.Count >= 2) AddDrowned(0f, 0f, 0f, SeaDrowned.Searching);
            GameObject go = new GameObject("IoV_SeaDrowned");
            go.transform.SetParent(parent, false);
            SeaDrowned souls = go.AddComponent<SeaDrowned>();
            souls.spots = drowned.ToArray();
            souls.acts = drownedActs.ToArray();
            souls.route = wrecksAt.ToArray();
            Plugin.Debug("Ægir's hall: " + drowned.Count + " of the drowned");
        }
    }

    // One of the wave-daughters' stones: her name, what she is, whose daughter.
    class WaveDaughter : MonoBehaviour, Hoverable
    {
        public int which;
        static readonly string[] What = { "$iov_p3_daughter1", "$iov_p3_daughter2", "$iov_p3_daughter3", "$iov_p3_daughter4", "$iov_p3_daughter5",
            "$iov_p3_daughter6", "$iov_p3_daughter7", "$iov_p3_daughter8", "$iov_p3_daughter9" };

        public string GetHoverName() { return IsletBuilder.DaughterNames[Mathf.Clamp(which, 0, IsletBuilder.DaughterNames.Length - 1)]; }

        public string GetHoverText()
        {
            return GetHoverName() + "\n<color=#9FE8DC><i>" + Localization.instance.Localize(What[Mathf.Clamp(which, 0, What.Length - 1)]) + "</i></color>\n" +
                Localization.instance.Localize("$iov_p3_daughters");
        }

        public float GetHoverOffset() { return 0f; }
    }

    // Her name cut down the stone's face in the younger runes, glowing, one rune under the next, each set on the
    // stone where it is (found by casting at it, as the hall's copy wakes); a light at her foot. Glow and light rise
    // and fall slowly, one stone after the next, so a wave goes round the ring (by the world's clock: the same for
    // everyone). Kólga's ice-blue.
    class DaughterRunes : MonoBehaviour
    {
        public int which;
        public float angle;
        public Vector3 inward;

        // her name as the runes spell it (the younger futhark has no letter for many sounds: d as t, g as k, o as u)
        static readonly string[] Spelt = { "himinklaua", "tufa", "bluþukhata", "hifrink", "uþr", "hrun", "bulkia", "trufn", "kulka" };
        const string Runes = "himnklautfbþr";
        // each rune's strokes in a cell one wide and two high (x0, y0, x1, y1 ...)
        static readonly float[][] Strokes =
        {
            new[] { 0.5f, 0f, 0.5f, 2f, 0.15f, 1.45f, 0.85f, 0.75f, 0.15f, 0.75f, 0.85f, 1.45f },             // h
            new[] { 0.5f, 0f, 0.5f, 2f },                                                                     // i
            new[] { 0.5f, 0f, 0.5f, 2f, 0.5f, 1.35f, 0.12f, 1.85f, 0.5f, 1.35f, 0.88f, 1.85f },               // m
            new[] { 0.5f, 0f, 0.5f, 2f, 0.2f, 1.25f, 0.8f, 0.8f },                                           // n
            new[] { 0.5f, 0f, 0.5f, 2f, 0.5f, 1.1f, 0.88f, 1.65f },                                          // k
            new[] { 0.5f, 0f, 0.5f, 2f, 0.5f, 2f, 0.88f, 1.5f },                                             // l
            new[] { 0.5f, 0f, 0.5f, 2f, 0.2f, 0.8f, 0.8f, 1.25f },                                           // a
            new[] { 0.25f, 0f, 0.25f, 2f, 0.25f, 2f, 0.8f, 1.3f, 0.8f, 1.3f, 0.8f, 0f },                       // u
            new[] { 0.5f, 0f, 0.5f, 2f, 0.5f, 2f, 0.12f, 1.5f, 0.5f, 2f, 0.88f, 1.5f },                       // t
            new[] { 0.3f, 0f, 0.3f, 2f, 0.3f, 1.1f, 0.85f, 1.55f, 0.3f, 1.55f, 0.85f, 2f },                   // f
            new[] { 0.3f, 0f, 0.3f, 2f, 0.3f, 2f, 0.8f, 1.5f, 0.8f, 1.5f, 0.3f, 1f, 0.3f, 1f, 0.8f, 0.5f, 0.8f, 0.5f, 0.3f, 0f }, // b
            new[] { 0.3f, 0f, 0.3f, 2f, 0.3f, 1.45f, 0.8f, 1f, 0.8f, 1f, 0.3f, 0.55f },                       // þ
            new[] { 0.3f, 0f, 0.3f, 2f, 0.3f, 2f, 0.8f, 1.5f, 0.8f, 1.5f, 0.3f, 1f, 0.3f, 1f, 0.85f, 0f },     // r
        };
        const int CellW = 40, CellH = 72;
        static Texture2D atlas;
        static Material material;

        MeshRenderer drawn;
        MaterialPropertyBlock block;
        Light glow;
        Color colour;
        GameObject made;

        static Texture2D Atlas()
        {
            if (atlas != null) return atlas;
            atlas = new Texture2D(CellW * Runes.Length, CellH, TextureFormat.RGBA32, false);
            atlas.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[atlas.width * atlas.height];
            for (int r = 0; r < Runes.Length; r++)
            {
                float[] s = Strokes[r];
                for (int y = 0; y < CellH; y++)
                    for (int x = 0; x < CellW; x++)
                    {
                        // (in the cell's units: 28 px across, 30 px up, a margin round it)
                        Vector2 p = new Vector2((x + 0.5f - 6f) / 28f, (y + 0.5f - 6f) / 30f);
                        float d = float.MaxValue;
                        for (int k = 0; k + 3 < s.Length; k += 4)
                        {
                            Vector2 a = new Vector2(s[k], s[k + 1]), b = new Vector2(s[k + 2], s[k + 3]), ab = b - a;
                            float tt = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-5f, ab.sqrMagnitude));
                            Vector2 q = a + ab * tt - p;
                            d = Mathf.Min(d, new Vector2(q.x * 28f, q.y * 30f).magnitude);
                        }
                        float alpha = d < 2.2f ? 1f : Mathf.Pow(Mathf.Max(0f, 1f - (d - 2.2f) / 4.5f), 2f) * 0.55f;
                        px[y * atlas.width + r * CellW + x] = new Color(1f, 1f, 1f, alpha);
                    }
            }
            atlas.SetPixels(px);
            atlas.Apply();
            return atlas;
        }

        void Start()
        {
            bool kolga = which == IsletBuilder.KolgaStone;
            colour = kolga ? new Color(0.55f, 0.82f, 1f, 1f) : new Color(0.3f, 1f, 0.82f, 1f);
            Bounds b = new Bounds();
            bool any = false;
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (!any || transform.parent == null) return;
            Transform floor = transform.parent;
            Vector3 inn = floor.TransformDirection(inward);
            inn.y = 0f;
            inn = inn.sqrMagnitude > 1e-4f ? inn.normalized : Vector3.forward;
            Collider[] solid = GetComponentsInChildren<Collider>();
            Physics.SyncTransforms();
            string word = Spelt[Mathf.Clamp(which, 0, Spelt.Length - 1)];
            float topY = b.max.y - b.size.y * 0.16f, lowY = b.min.y + b.size.y * 0.24f;
            float cell = Mathf.Min(0.36f, (topY - lowY) / word.Length);
            List<Vector3> v = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> t = new List<int>();
            for (int k = 0; k < word.Length; k++)
            {
                int rune = Runes.IndexOf(word[k]);
                if (rune < 0) continue;
                float y = topY - cell * (k + 0.5f);
                Ray ray = new Ray(new Vector3(b.center.x, y, b.center.z) + inn * (b.extents.magnitude + 1f), -inn);
                RaycastHit hit, best = new RaycastHit();
                float nearest = float.MaxValue;
                foreach (Collider c in solid)
                    if (c != null && !c.isTrigger && c.Raycast(ray, out hit, 30f) && hit.distance < nearest) { nearest = hit.distance; best = hit; }
                if (nearest == float.MaxValue) continue;
                Vector3 n = (best.normal * 0.5f + inn).normalized;
                Vector3 upv = Vector3.ProjectOnPlane(Vector3.up, n).normalized, right = Vector3.Cross(upv, n);
                Vector3 c0 = best.point + n * 0.04f;
                float hw = cell * 0.3f, hh = cell * 0.5f;
                int s = v.Count;
                v.Add(floor.InverseTransformPoint(c0 - right * hw - upv * hh));
                v.Add(floor.InverseTransformPoint(c0 + right * hw - upv * hh));
                v.Add(floor.InverseTransformPoint(c0 - right * hw + upv * hh));
                v.Add(floor.InverseTransformPoint(c0 + right * hw + upv * hh));
                float u0 = (float)rune / Runes.Length, u1 = (float)(rune + 1) / Runes.Length;
                uv.Add(new Vector2(u0, 0f)); uv.Add(new Vector2(u1, 0f)); uv.Add(new Vector2(u0, 1f)); uv.Add(new Vector2(u1, 1f));
                t.Add(s); t.Add(s + 2); t.Add(s + 1); t.Add(s + 1); t.Add(s + 2); t.Add(s + 3);
                t.Add(s); t.Add(s + 1); t.Add(s + 2); t.Add(s + 1); t.Add(s + 3); t.Add(s + 2);
            }
            made = new GameObject("IoV_DaughterRunes");
            made.transform.SetParent(floor, false);
            if (v.Count > 0)
            {
                if (material == null)
                {
                    Shader additive = ValhallaClouds.Find("Legacy Shaders/Particles/Additive");
                    material = new Material(additive != null ? additive : ValhallaClouds.Find("Sprites/Default"));
                    material.mainTexture = Atlas();
                    material.renderQueue = 2710;
                }
                Mesh mesh = new Mesh();
                mesh.name = "IoV_Runes";
                mesh.SetVertices(v);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(t, 0);
                mesh.RecalculateBounds();
                made.AddComponent<MeshFilter>().sharedMesh = mesh;
                drawn = made.AddComponent<MeshRenderer>();
                drawn.sharedMaterial = material;
                drawn.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                drawn.receiveShadows = false;
                block = new MaterialPropertyBlock();
            }
            else Plugin.Debug("Ægir's hall: " + IsletBuilder.DaughterNames[which] + "'s stone took no runes");
            GameObject light = new GameObject("IoV_DaughterLight");
            light.transform.SetParent(made.transform, false);
            light.transform.position = new Vector3(b.center.x, b.min.y + b.size.y * 0.2f, b.center.z) + inn * (Mathf.Max(b.extents.x, b.extents.z) + 0.9f);
            glow = light.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = colour;
            glow.range = kolga ? 8f : 5.5f;
            glow.shadows = LightShadows.None;
        }

        void Update()
        {
            if (glow == null) return;
            double now = ZNet.instance != null ? ZNet.instance.GetTimeSeconds() : Time.time;
            float k = 0.55f + 0.45f * Mathf.Sin((float)(now * 0.9 % (System.Math.PI * 2.0)) - angle * Mathf.Deg2Rad);
            bool kolga = which == IsletBuilder.KolgaStone;
            glow.intensity = (kolga ? 1.9f : 1.0f) * (0.5f + 0.5f * k);
            if (drawn != null)
            {
                block.SetColor("_TintColor", new Color(colour.r * 0.5f, colour.g * 0.5f, colour.b * 0.5f, 0.35f + 0.55f * k));
                block.SetColor("_Color", new Color(colour.r, colour.g, colour.b, 0.4f + 0.6f * k));
                drawn.SetPropertyBlock(block);
            }
        }

        void OnDestroy() { if (made != null) Destroy(made); }
    }

    // Rán's net, what it is.
    class RansNetHover : MonoBehaviour, Hoverable
    {
        public string GetHoverName() { return Localization.instance.Localize("$iov_p3_net"); }

        public string GetHoverText() { return Localization.instance.Localize("$iov_p3_net\n<color=#9FE8DC><i>$iov_p3_net_desc</i></color>"); }

        public float GetHoverOffset() { return 0f; }
    }

    // The net moved by the current where it's lifted off what it lies on (where it spans between what it's fallen over, its loose ends), and
    // faded into the murk with distance as the kelp is. Only while someone's near enough to see it move.
    class RansNetSway : MonoBehaviour
    {
        Mesh mesh;
        Vector3[] rest, now;
        Vector2[] sway;
        MaterialPropertyBlock look;
        Renderer drawn;

        void Start()
        {
            MeshFilter f = GetComponent<MeshFilter>();
            if (f == null) return;
            mesh = f.mesh; // (its own copy)
            rest = mesh.vertices;
            now = new Vector3[rest.Length];
            List<Vector2> s = new List<Vector2>();
            mesh.GetUVs(1, s);
            sway = s.ToArray();
            mesh.bounds = new Bounds(mesh.bounds.center, mesh.bounds.size + new Vector3(1f, 1f, 1f));
        }

        void Update()
        {
            if (mesh == null || sway == null || sway.Length != rest.Length) return;
            Camera cam = Utils.GetMainCamera();
            if (cam == null) return;
            if (look == null) { look = new MaterialPropertyBlock(); drawn = GetComponent<Renderer>(); }
            float far = Vector3.Distance(cam.transform.position, drawn != null ? drawn.bounds.center : transform.position);
            float density = RenderSettings.fog && RenderSettings.fogDensity > 0f ? RenderSettings.fogDensity : 0.022f;
            float fogged = 1f - Mathf.Exp(-density * far);
            Color s = IsletBuilder.NetStrand;
            Color toward = new Color(SeaGlass.FogColour.r / s.r, SeaGlass.FogColour.g / s.g, SeaGlass.FogColour.b / s.b, 1f);
            if (drawn != null) { look.SetColor("_Color", Color.Lerp(Color.white, toward, fogged)); drawn.SetPropertyBlock(look); }
            if (far > 70f) return;
            float t = Time.time;
            for (int i = 0; i < rest.Length; i++)
            {
                float w = sway[i].x, p = sway[i].y;
                if (w <= 0.01f) { now[i] = rest[i]; continue; }
                now[i] = rest[i] + new Vector3(Mathf.Sin(t * 0.7f + p) * 0.12f * w, Mathf.Cos(t * 0.45f + p * 1.3f) * 0.06f * w, Mathf.Sin(t * 0.5f + p * 0.7f) * 0.08f * w);
            }
            mesh.vertices = now;
        }

        void OnDestroy() { if (mesh != null) Destroy(mesh); }
    }

    // The drowned Rán keeps, on each client while its player is on the sea floor: pale shades, nothing of them
    // saved or sent, each dressed their own way. Some stand, drifting a little above the sand as if the water held
    // them; some kneel, sit, bow or despair (the player's own emotes); three walk round the daughters' ring by the
    // world's clock, one from wreck to wreck; one, by the net, can be spoken to.
    class SeaDrowned : MonoBehaviour
    {
        internal const int Standing = 0, Brother = 1, Walking = 2, Acting = 3, Searching = 4;
        // (drawn with the see-through things of the sea floor that hide them, each in order of how far it is: the
        // kelp, the net. 2.1.51 hid them by depth, which didn't take here: one still showed through the kelp.)
        internal const int Queue = 3501;
        public Vector4[] spots; // x, z, yaw (a ring walker's: where round the ring), kind (the floor's space)
        public string[] acts;   // what each is doing (an emote), if anything
        public Vector3[] route; // the wrecks, for the one looking

        static readonly Color Tint = new Color(0.62f, 0.86f, 0.9f, 0.42f);
        static readonly string[] BrotherTalk = { "$iov_p3_brother1", "$iov_p3_brother2", "$iov_p3_brother3" };

        class One { internal SpiritHuman who; internal Vector4 spot; internal int index; internal Quaternion facing = Quaternion.identity; }
        readonly List<One> made = new List<One>();
        float nextCheck, nextDetail;

        // How each is dressed: sailors, fishers, warriors who went down in their gear, the poor in rags; men and women,
        // young and grey.
        static readonly string[] MenHair = { "Hair1", "Hair2", "Hair3", "Hair5", "Hair6", "Hair7", "Hair9", "Hair10" };
        static readonly string[] WomenHair = { "Hair12", "Hair14", "Hair16", "Hair18", "Hair20" };
        static readonly string[] Beards = { "Beard1", "Beard2", "Beard3", "Beard5", "Beard6", "Beard7", "Beard9", "Beard10", "", "" };
        static readonly Vector3[] HairColours = { new Vector3(0.85f, 0.7f, 0.45f), new Vector3(0.65f, 0.3f, 0.15f), new Vector3(0.4f, 0.27f, 0.17f), new Vector3(0.12f, 0.1f, 0.09f), new Vector3(0.62f, 0.6f, 0.58f), new Vector3(0.8f, 0.8f, 0.78f) };
        static readonly string[][] Gear =
        {
            new[] { SeafarerGear.Vest, SeafarerGear.Trousers, "", "" },
            new[] { "ArmorRagsChest", "ArmorRagsLegs", "", "" },
            new[] { "ArmorLeatherChest", "ArmorLeatherLegs", "HelmetLeather", "" },
            new[] { "ArmorBronzeChest", "ArmorBronzeLegs", "HelmetBronze", "" },
            new[] { "ArmorTrollLeatherChest", "ArmorTrollLeatherLegs", "", "CapeTrollHide" },
            new[] { SeafarerGear.Vest, "ArmorRagsLegs", SeafarerGear.Hat, "CapeDeerHide" },
            new[] { "ArmorRagsChest", "ArmorLeatherLegs", "", "CapeLinen" },
        };

        static SpiritHuman.Look Dressed(int i)
        {
            bool woman = i % 3 == 2;
            string[] gear = Gear[(i * 5 + 1) % Gear.Length];
            return new SpiritHuman.Look
            {
                Model = woman ? 1 : 0,
                Hair = woman ? WomenHair[i % WomenHair.Length] : MenHair[(i * 3) % MenHair.Length],
                Beard = woman ? "" : Beards[(i * 7) % Beards.Length],
                HairColor = HairColours[(i * 5 + 2) % HairColours.Length],
                Chest = gear[0], Legs = gear[1], Helmet = woman ? "" : gear[2], Shoulder = gear[3],
                // (their hair in its own colour, as Hafdís's: washed pale, some read as bald, the user said)
                GhostHairColour = true,
                // (but not so plain: their own colour stood out too much, 2.1.53; seen, and still ghostly)
                GhostHairPale = 0.62f, GhostHairAlpha = 0.46f,
            };
        }

        void Update()
        {
            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + 1f;
                Player player = Player.m_localPlayer;
                bool want = player != null && AegirHallHere.Here && Vector3.Distance(player.transform.position, transform.position) < 250f;
                if (want && made.Count == 0) Make();
                else if (!want && made.Count > 0) Clear();
            }
            if (made.Count == 0) return;
            double now = ZNet.instance != null ? ZNet.instance.GetTimeSeconds() : Time.time;
            float t = Time.time;
            foreach (One o in made)
            {
                if (o.who == null) continue;
                Vector3 at;
                Quaternion turn;
                int kind = (int)o.spot.w;
                float x = o.spot.x, z = o.spot.y;
                if (kind == Walking)
                {
                    // round the ring, outside it, slowly, the way the sun goes
                    const float speed = 0.55f;
                    float r = IsletBuilder.RingR + 2.8f, a = (float)(now * speed / r % (System.Math.PI * 2.0)) + o.spot.z * Mathf.Deg2Rad;
                    x += Mathf.Sin(a) * r;
                    z += Mathf.Cos(a) * r;
                    at = new Vector3(x, IsletBuilder.SeabedAt(x, z), z);
                    turn = Quaternion.Euler(0f, a * Mathf.Rad2Deg + 90f, 0f);
                    o.who.walking = speed;
                }
                else if (kind == Searching)
                {
                    Vector3 heading;
                    at = Along(now, out heading);
                    if (heading != Vector3.zero) o.facing = Quaternion.Slerp(o.facing, Quaternion.LookRotation(heading), Time.deltaTime * 3f);
                    turn = o.facing;
                    o.who.walking = heading != Vector3.zero ? SearchSpeed : 0f;
                }
                else if (kind == Acting || kind == Brother)
                {
                    // on the sand, at it
                    at = new Vector3(x, IsletBuilder.SeabedAt(x, z) + 0.02f, z);
                    turn = Quaternion.Euler(0f, o.spot.z, 0f);
                }
                else
                {
                    // held by the water: a hand's breadth over the sand, rising and settling, turning a little
                    at = new Vector3(x, IsletBuilder.SeabedAt(x, z) + 0.18f + Mathf.Sin(t * 0.5f + o.index * 1.7f) * 0.12f, z);
                    turn = Quaternion.Euler(0f, o.spot.z + Mathf.Sin(t * 0.21f + o.index) * 6f, 0f);
                }
                o.who.transform.SetPositionAndRotation(transform.TransformPoint(at), transform.rotation * turn);
            }
            if (Time.time < nextDetail) return;
            nextDetail = Time.time + 0.25f;
            Camera cam = Utils.GetMainCamera();
            if (cam == null) return;
            foreach (One o in made) if (o.who != null) o.who.Detail(Vector3.Distance(cam.transform.position, o.who.transform.position));
        }

        // The one looking: from wreck to wreck and round again by the world's clock, a while at each.
        const float SearchSpeed = 0.7f, SearchRest = 9f;

        Vector3 Along(double now, out Vector3 heading)
        {
            heading = Vector3.zero;
            if (route == null || route.Length < 2) return Vector3.zero;
            // (stopping short of each wreck, on its near side)
            int n = route.Length;
            float cycle = 0f;
            for (int i = 0; i < n; i++) cycle += Leg(i).magnitude / SearchSpeed + SearchRest;
            float clock = (float)(now % cycle);
            for (int i = 0; i < n; i++)
            {
                Vector3 from = Stop(i), leg = Leg(i);
                if (clock < SearchRest) return Ground(from);
                clock -= SearchRest;
                float walk = leg.magnitude / SearchSpeed;
                if (clock < walk) { heading = leg.normalized; return Ground(from + leg * (clock / walk)); }
                clock -= walk;
            }
            return Ground(Stop(0));
        }

        Vector3 Stop(int i)
        {
            Vector3 w = route[i % route.Length];
            Vector3 toward = new Vector3(-w.x, 0f, -w.z).normalized;
            return w + toward * 6f;
        }

        Vector3 Leg(int i) { return Stop(i + 1) - Stop(i); }

        static Vector3 Ground(Vector3 p) { p.y = IsletBuilder.SeabedAt(p.x, p.z); return p; }

        void Make()
        {
            if (spots == null) return;
            for (int i = 0; i < spots.Length; i++)
            {
                Vector4 s = spots[i];
                int kind = (int)s.w;
                // the brother one of the Brim Folk, as the mourner at their memorial is (a man)
                SpiritHuman.Look look = kind == Brother ? ValhallaPeople.BrimFolk(40) : Dressed(i);
                SpiritHuman.NextTint = Tint;
                SpiritHuman who = SpiritHuman.MakeLocal(look, SpiritHuman.Stand, "", SpiritHuman.GhostSoft, transform,
                    transform.TransformPoint(new Vector3(s.x, IsletBuilder.SeabedAt(s.x, s.y), s.y)), transform.rotation * Quaternion.Euler(0f, s.z, 0f));
                SpiritHuman.NextTint = null;
                if (who == null) continue;
                // (those at something kept moving further off too: an animator stilled and woken again starts from
                // standing, and they were seen to sit and get up again quickly, the user showed)
                if (kind == Walking || kind == Searching || kind == Acting || kind == Brother) who.keepMoving = true;
                if (acts != null && i < acts.Length) who.emote = acts[i] ?? "";
                if (kind == Brother)
                {
                    // a body to point at and talk to (a ghost has none of its own): kneeling, low
                    CapsuleCollider body = who.gameObject.AddComponent<CapsuleCollider>();
                    body.center = new Vector3(0f, 0.65f, 0.15f);
                    body.height = 1.3f;
                    body.radius = 0.35f;
                    who.gameObject.layer = LayerMask.NameToLayer("character");
                    ValhallaSpeaker speaker = who.gameObject.AddComponent<ValhallaSpeaker>();
                    speaker.who = ValhallaSpeaker.Drowned;
                    speaker.lines = BrotherTalk;
                    speaker.height = 1.6f;
                }
                made.Add(new One { who = who, spot = s, index = i, facing = Quaternion.Euler(0f, s.z, 0f) });
            }
        }

        void Clear()
        {
            foreach (One o in made) if (o.who != null) Destroy(o.who.gameObject);
            made.Clear();
        }

        void OnDisable() { Clear(); }
    }
}
