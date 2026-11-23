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

        const float NetLength = 16f, NetStand = 5f, NetSkirt = 1.4f, NetStep = 0.5f, HoleU = 4.6f, HoleH = 2.9f;
        static Vector3 netStart, netAlong, netFront;
        static readonly List<Bounds> netOver = new List<Bounds>();
        static Material netMaterial;
        internal static readonly Color NetStrand = new Color(0.13f, 0.12f, 0.08f, 1f);
        // the drowned it still holds: how far along it, and how high off the sand the water holds them in it
        static readonly Vector2[] NetHolds = { new Vector2(1.8f, 0.15f), new Vector2(7.6f, 1.2f), new Vector2(8.9f, 0.25f), new Vector2(10.3f, 1.7f), new Vector2(11.6f, 0.45f), new Vector2(13.1f, 1.05f), new Vector2(14.5f, 0.1f) };

        // A great net standing on the sand as a fishing net stands in the sea: floats along its top, its foot on the
        // ground, its lowest part lying spread before it over three of the drowned. Behind it, pressed against it and
        // held in it, more of the drowned, the net bellied out over each; a ragged hole torn through it where others
        // got free (Hafgufa's fight), loose ends hanging from it. Dark, old rope, weed-grown here and there. Its face
        // to the path, west of it.
        static void RansNet()
        {
            float x = -21f, z = 9f;
            if (!FreeSpot(ref x, ref z, NetLength * 0.5f + 0.5f, 2f, 14f)) { Plugin.Debug("Ægir's hall: no room for Rán's net"); return; }
            netAlong = Vector3.forward;
            netFront = x < 0f ? Vector3.right : Vector3.left;
            netStart = new Vector3(x, 0f, z) - netAlong * NetLength * 0.5f;
            netOver.Clear();
            // the drowned it fell over, lying along it on the sand before it
            NetBody("crypt_skeleton_laying", HoleU + 2.6f, 0.8f, 10f);
            NetBody("Pickable_ForestCryptRemains01", 11.8f, 0.85f, 95f);
            NetBody("Pickable_ForestCryptRemains03", 2.4f, 0.75f, 40f);

            List<Vector3> v = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>(), sway = new List<Vector2>();
            List<int> t = new List<int>();
            // the mesh: diamonds, strands crossing each other slantwise, knots every half step
            float h = NetStep * 0.5f, top = NetSkirt + NetStand;
            int across = Mathf.RoundToInt(NetLength / h), up = Mathf.RoundToInt(top / h);
            System.Random dice = new System.Random(77);
            for (int i = 0; i < across; i++)
                for (int k = 0; k <= up; k++)
                {
                    if ((i + k) % 2 != 0) continue;
                    for (int dir = -1; dir <= 1; dir += 2)
                    {
                        int k2 = k + dir;
                        if (k2 < 0 || k2 > up) continue;
                        float u0 = i * h, v0 = k * h, u1 = (i + 1) * h, v1 = k2 * h;
                        double roll = dice.NextDouble();
                        if (roll < 0.025) continue; // (worn through here and there)
                        int colour = roll < 0.2 ? PalWeed : PalStrand; // (and weed grown on some)
                        bool in0 = NetTorn(u0, v0), in1 = NetTorn(u1, v1);
                        if (in0 && in1) continue;
                        Vector3 a = NetPoint(u0, v0), b = NetPoint(u1, v1);
                        float wa = NetSway(u0, v0), wb = NetSway(u1, v1);
                        if (in0 || in1)
                        {
                            // a strand the tear cut: hanging loose from its knot
                            Vector3 knot = in0 ? b : a;
                            float hang = Vector3.Distance(a, b) * (0.8f + (float)dice.NextDouble() * 0.6f);
                            Vector3 end = knot + Vector3.down * hang + netFront * 0.08f;
                            float w = in0 ? wb : wa;
                            Strand(v, uv, sway, t, knot, end, netFront, 0.04f, colour, w, w + 0.9f, (in0 ? u1 : u0) * 0.35f);
                            continue;
                        }
                        Strand(v, uv, sway, t, a, b, NetNormal((u0 + u1) * 0.5f, (v0 + v1) * 0.5f), 0.045f, colour, wa, wb, (u0 + u1) * 0.175f);
                    }
                }
            // its ropes: along the top (where the floats hold it up), its foot, and the far edge of what lies spread
            foreach (float rv in new[] { top, NetSkirt, 0f })
                for (float u = 0f; u < NetLength - 0.01f; u += h)
                {
                    if (NetTorn(u, rv) || NetTorn(u + h, rv)) continue;
                    Strand(v, uv, sway, t, NetPoint(u, rv), NetPoint(u + h, rv), NetNormal(u + h * 0.5f, rv), 0.08f, PalRope, NetSway(u, rv), NetSway(u + h, rv), (u + h * 0.5f) * 0.35f);
                }
            // and its floats, dark with the sea, one every short way along the top
            for (float u = 0.4f; u < NetLength; u += 0.8f)
            {
                if (NetTorn(u, top - 0.3f)) continue;
                Float(v, uv, sway, t, NetPoint(u, top) + Vector3.up * 0.11f, 0.16f, NetSway(u, top), u * 0.35f);
            }
            // (both faces: the colour's shader draws either, the depth's only one)
            int n = t.Count;
            for (int i = 0; i < n; i += 3) { t.Add(t[i]); t.Add(t[i + 2]); t.Add(t[i + 1]); }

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
                // shader here doesn't take: the net came out white, the user saw), after the murk
                netMaterial = new Material(ValhallaClouds.Find("Sprites/Default"));
                netMaterial.mainTexture = NetPalette();
                netMaterial.renderQueue = 2700;
            }
            GameObject go = Solid("IoV_RansNet", mesh, netMaterial, netStart, Quaternion.identity);
            RansNetSway swayer = go.AddComponent<RansNetSway>();
            swayer.front = netFront;
            // its depth, so what's behind its strands (the drowned in it) is hidden by them
            SeaDepth.Add(go, mesh);
            // its standing part solid (not walked through), and what tells you what it is
            float mid = SeabedAt(netStart.x + netAlong.x * NetLength * 0.5f, netStart.z + netAlong.z * NetLength * 0.5f);
            BoxCollider wall = go.AddComponent<BoxCollider>();
            wall.center = netAlong * NetLength * 0.5f + netFront * 0.25f + Vector3.up * (mid + NetStand * 0.5f);
            wall.size = new Vector3(Mathf.Abs(netAlong.x) * NetLength + Mathf.Abs(netFront.x) * 0.5f, NetStand, Mathf.Abs(netAlong.z) * NetLength + Mathf.Abs(netFront.z) * 0.5f);
            go.layer = LayerMask.NameToLayer("static_solid");
            go.AddComponent<RansNetHover>();
            built++;
            Plugin.Debug("Ægir's hall: Rán's net at " + x.ToString("F0") + ", " + z.ToString("F0") + " (" + v.Count + " points)");
            // the drowned it holds, behind it, pressed into it, facing out (to the path)
            foreach (Vector2 hold in NetHolds)
            {
                Vector3 at = netStart + netAlong * hold.x - netFront * 0.15f;
                drowned.Add(new Vector4(at.x, at.z, Yaw(netFront), SeaDrowned.Caught));
                drownedLift.Add(hold.y);
            }
            // and the one who wasn't freed when it tore, standing before it, by the hole
            Vector3 by = netStart + netAlong * (HoleU + 0.4f) + netFront * (NetSkirt + 1.3f);
            AddDrowned(by.x, by.z, Yaw(netFront), SeaDrowned.Brother);
        }

        const int PalStrand = 0, PalWeed = 1, PalRope = 2, PalFloatDark = 3, PalFloatLit = 4;
        static Texture2D netPalette;

        static Texture2D NetPalette()
        {
            if (netPalette != null) return netPalette;
            Color[] colours = { NetStrand, new Color(0.15f, 0.21f, 0.1f), new Color(0.16f, 0.14f, 0.09f), new Color(0.12f, 0.14f, 0.1f), new Color(0.34f, 0.38f, 0.28f), Color.black, Color.black, Color.black };
            netPalette = new Texture2D(8, 1, TextureFormat.RGBA32, false);
            netPalette.wrapMode = TextureWrapMode.Clamp;
            netPalette.filterMode = FilterMode.Bilinear;
            for (int i = 0; i < 8; i++) netPalette.SetPixel(i, 0, colours[i]);
            netPalette.Apply();
            return netPalette;
        }

        static Vector2 Pal(float at) { return new Vector2((at + 0.5f) / 8f, 0.5f); }

        static void NetBody(string name, float u, float out_, float yaw)
        {
            Vector3 at = netStart + netAlong * u + netFront * out_;
            GameObject go = SkyProp(name, Vector3.zero, new Vector3(0f, yaw, 0f));
            if (go == null) return;
            Seat(go, at.x, at.z, 0.02f);
            netOver.Add(SkyBounds(go));
        }

        // Where the net is torn through: a ragged hole in its upper half.
        static bool NetTorn(float u, float v)
        {
            float hgt = v - NetSkirt;
            if (hgt <= 0f) return false;
            float du = (u - HoleU) / 1.6f, dv = (hgt - HoleH) / 1.25f;
            return du * du + dv * dv < 0.7f + 0.6f * Mathf.PerlinNoise(u * 1.4f + 3f, hgt * 1.4f + 9f);
        }

        // A point of the net (u along it, v up it from the far edge of what lies spread) in the floor's space: lying on
        // the sand, over the drowned under it; then standing, bellied out by the current and over each of the drowned
        // held in it, its knots a little out of line, sagging about the hole.
        static Vector3 NetPoint(float u, float v)
        {
            Vector3 foot = netStart + netAlong * u;
            if (v <= NetSkirt)
            {
                Vector3 p = foot + netFront * (NetSkirt - v);
                p.y = SeabedAt(p.x, p.z) + 0.05f + NetOver(p);
                return p;
            }
            float hgt = v - NetSkirt, k = hgt / NetStand;
            float sag = 0.9f * Mathf.Exp(-Sq((u - HoleU) / 2.2f)) * k * k;
            float belly = (0.25f + 0.2f * Mathf.Sin(u * 0.45f + 0.7f)) * k;
            foreach (Vector2 hold in NetHolds)
                belly += 0.5f * Mathf.Exp(-Sq((u - hold.x) / 0.65f) - Sq((hgt - hold.y - 1f) / 1.05f));
            float jx = (Mathf.PerlinNoise(u * 3.1f, v * 3.1f) - 0.5f) * 0.1f, jy = (Mathf.PerlinNoise(u * 2.7f + 7f, v * 2.7f) - 0.5f) * 0.08f;
            Vector3 q = foot + netFront * (belly + sag * 0.5f + jx * k);
            q.y = SeabedAt(foot.x, foot.z) + 0.05f + hgt - sag + jy * k;
            return q;
        }

        static float Sq(float x) { return x * x; }

        // How far the spread net is lifted at p by the drowned under it.
        static float NetOver(Vector3 p)
        {
            float lift = 0f;
            foreach (Bounds b in netOver)
            {
                float ex = (p.x - b.center.x) / (b.extents.x + 0.35f), ez = (p.z - b.center.z) / (b.extents.z + 0.35f), e = ex * ex + ez * ez;
                if (e >= 1f) continue;
                float tall = Mathf.Clamp(b.max.y - SeabedAt(b.center.x, b.center.z), 0f, 0.6f);
                lift = Mathf.Max(lift, tall * 0.95f * Mathf.Sqrt(1f - e));
            }
            return lift;
        }

        static Vector3 NetNormal(float u, float v)
        {
            const float e = 0.05f;
            Vector3 n = Vector3.Cross(NetPoint(u + e, v) - NetPoint(u - e, v), NetPoint(u, v + e) - NetPoint(u, v - e));
            return n.sqrMagnitude > 1e-6f ? n.normalized : netFront;
        }

        // How much the current moves a point of it (none where it lies on the sand; most at the top and by the hole).
        static float NetSway(float u, float v)
        {
            if (v <= NetSkirt) return 0f;
            float k = (v - NetSkirt) / NetStand;
            return Mathf.Pow(k, 1.3f) + 0.6f * Mathf.Exp(-Sq((u - HoleU) / 2f)) * k;
        }

        // One strand: a thin ribbon from a to b lying in the net's face, its colour from the palette.
        static void Strand(List<Vector3> v, List<Vector2> uv, List<Vector2> sway, List<int> t, Vector3 a, Vector3 b, Vector3 normal, float width, int colour, float wa, float wb, float phase)
        {
            Vector3 side = Vector3.Cross(b - a, normal);
            if (side.sqrMagnitude < 1e-8f) side = Vector3.Cross(b - a, Vector3.up);
            if (side.sqrMagnitude < 1e-8f) side = Vector3.right;
            side = side.normalized * width * 0.5f;
            int s = v.Count;
            v.Add(a - side - netStart); v.Add(a + side - netStart); v.Add(b - side - netStart); v.Add(b + side - netStart);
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
                    v.Add(at + new Vector3(Mathf.Cos(lon) * ring, y * 0.85f, Mathf.Sin(lon) * ring) * r - netStart);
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

        // (x, z, which way they look, what they are) of each, gathered as the floor is laid; and how high the water
        // holds each (those in the net)
        static readonly List<Vector4> drowned = new List<Vector4>();
        static readonly List<float> drownedLift = new List<float>();

        static float Yaw(Vector3 dir) { return Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg; }

        static void AddDrowned(float x, float z, float yaw, int kind)
        {
            drowned.Add(new Vector4(x, z, yaw, kind));
            drownedLift.Add(0f);
        }

        // Two of the drowned by what drowned them: either side of the body by its wreck, looking at it.
        static void DrownedBy(Vector3 body, Vector3 wreck)
        {
            Vector2 away = new Vector2(body.x - wreck.x, body.y - wreck.y);
            away = away.sqrMagnitude > 0.01f ? away.normalized : Vector2.left;
            Vector2 side = new Vector2(-away.y, away.x);
            foreach (float s in new[] { 1f, -1f })
            {
                float x = body.x + side.x * s * (body.z + 1.4f) + away.x * 0.6f, z = body.y + side.y * s * (body.z + 1.4f) + away.y * 0.6f;
                if (FromPath(x, z) < 3f) continue;
                AddDrowned(x, z, Yaw(new Vector3(wreck.x - x, 0f, wreck.y - z)), SeaDrowned.Standing);
            }
        }

        // One by a great beast's bones, on its side towards the path, looking at them.
        static void DrownedNear(Bounds b)
        {
            Vector2 toward = new Vector2(-b.center.x, -b.center.z);
            toward = toward.sqrMagnitude > 0.01f ? toward.normalized : Vector2.down;
            float reach = Mathf.Max(b.extents.x, b.extents.z) * 0.8f + 1.2f;
            float x = b.center.x + toward.x * reach, z = b.center.z + toward.y * reach;
            if (FromPath(x, z) < 3f || InRing(x, z)) return;
            AddDrowned(x, z, Yaw(new Vector3(-toward.x, 0f, -toward.y)), SeaDrowned.Standing);
        }

        static void SeaDrownedHere()
        {
            // three walking slowly round the daughters' ring, outside it, a third of the way apart
            for (int i = 0; i < 3; i++) AddDrowned(RingAt.x, RingAt.y, i * 120f, SeaDrowned.Walking);
            // and a few waiting before where the hall's door will be, looking to it
            Vector2[] door = { new Vector2(-6.5f, 16.6f), new Vector2(-4f, 18.2f), new Vector2(-1.6f, 19.3f), new Vector2(3.9f, 17.6f), new Vector2(6.3f, 16.2f) };
            for (int i = 0; i < door.Length; i++) AddDrowned(door[i].x, door[i].y, SNoise(i, 11f) * 25f, SeaDrowned.Standing);
            GameObject go = new GameObject("IoV_SeaDrowned");
            go.transform.SetParent(parent, false);
            SeaDrowned souls = go.AddComponent<SeaDrowned>();
            souls.spots = drowned.ToArray();
            souls.lifts = drownedLift.ToArray();
            Plugin.Debug("Ægir's hall: " + drowned.Count + " of the drowned");
        }
    }

    // What's drawn into the depth only, after the sea's own see-through things (kelp, the net), so what's drawn
    // after them (the drowned, light shafts, motes) is hidden behind them as it should be. (2.1.50: a shade stood out
    // in front of the kelp it was behind, the user showed.)
    static class SeaDepth
    {
        static Material depth;
        const string Name = "IoV_Depth";

        internal static void Add(GameObject go, Mesh mesh)
        {
            if (depth == null)
            {
                Shader invisible = ValhallaClouds.Find("Unlit/Invis");
                if (invisible == null) { Plugin.Debug("Ægir's hall: no depth shader"); return; }
                depth = new Material(invisible);
                depth.renderQueue = 2701;
            }
            GameObject twin = new GameObject(Name);
            twin.transform.SetParent(go.transform, false);
            twin.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = twin.AddComponent<MeshRenderer>();
            r.sharedMaterial = depth;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        // (its moving copy of the mesh, once it has one)
        internal static void Follow(GameObject go, Mesh mesh)
        {
            Transform twin = go.transform.Find(Name);
            MeshFilter f = twin != null ? twin.GetComponent<MeshFilter>() : null;
            if (f != null) f.sharedMesh = mesh;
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

    // The net moved by the current (most at its top and about the hole, the loose ends most of all), and faded
    // into the murk with distance as the kelp is. Only while someone's near enough to see it move.
    class RansNetSway : MonoBehaviour
    {
        public Vector3 front = Vector3.right;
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
            SeaDepth.Follow(gameObject, mesh);
            rest = mesh.vertices;
            now = new Vector3[rest.Length];
            List<Vector2> s = new List<Vector2>();
            mesh.GetUVs(1, s);
            sway = s.ToArray();
            mesh.bounds = new Bounds(mesh.bounds.center, mesh.bounds.size + new Vector3(2f, 1f, 2f));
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
                if (w <= 0f) { now[i] = rest[i]; continue; }
                now[i] = rest[i] + front * (Mathf.Sin(t * 0.7f + p) * 0.16f * w) + Vector3.up * (Mathf.Cos(t * 0.45f + p * 1.3f) * 0.05f * w)
                    + Vector3.forward * (Mathf.Sin(t * 0.38f + p * 0.7f) * 0.04f * w);
            }
            mesh.vertices = now;
        }

        void OnDestroy() { if (mesh != null) Destroy(mesh); }
    }

    // The drowned Rán keeps, on each client while its player is on the sea floor: pale shades, nothing of them
    // saved or sent. Standing ones drift a little above the sand, as if the water held them; those in the net are
    // held in it, leaning into it; three walk round the daughters' ring by the world's clock; one, by the net, can
    // be spoken to.
    class SeaDrowned : MonoBehaviour
    {
        internal const int Standing = 0, Brother = 1, Walking = 2, Caught = 3;
        public Vector4[] spots; // x, z, yaw (a walker's: where round the ring), kind (the floor's space)
        public float[] lifts;   // how high the water holds each off the sand

        static readonly Color Tint = new Color(0.62f, 0.86f, 0.9f, 0.42f);
        static readonly string[] BrotherTalk = { "$iov_p3_brother1", "$iov_p3_brother2", "$iov_p3_brother3" };

        class One { internal SpiritHuman who; internal Vector4 spot; internal float lift; internal int index; }
        readonly List<One> made = new List<One>();
        float nextCheck, nextDetail;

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
                else if (kind == Caught)
                {
                    // held in the net, leaning into it, stirring a little with it
                    at = new Vector3(x, IsletBuilder.SeabedAt(x, z) + o.lift + Mathf.Sin(t * 0.45f + o.index) * 0.04f, z);
                    turn = Quaternion.Euler(0f, o.spot.z + Mathf.Sin(t * 0.3f + o.index * 2f) * 4f, 0f) * Quaternion.Euler(9f + (o.index % 3) * 3f, 0f, (o.index % 2 == 0 ? 1f : -1f) * 4f);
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

        void Make()
        {
            if (spots == null) return;
            for (int i = 0; i < spots.Length; i++)
            {
                Vector4 s = spots[i];
                int kind = (int)s.w;
                float lift = lifts != null && i < lifts.Length ? lifts[i] : 0f;
                // the folk of the sea's coasts, as the Brim Folk are dressed; the brother one of them (a man)
                SpiritHuman.Look look = ValhallaPeople.BrimFolk(kind == Brother ? 40 : 21 + i * 3);
                SpiritHuman.NextTint = Tint;
                SpiritHuman who = SpiritHuman.MakeLocal(look, SpiritHuman.Stand, "", SpiritHuman.GhostSoft, transform,
                    transform.TransformPoint(new Vector3(s.x, IsletBuilder.SeabedAt(s.x, s.y) + lift, s.y)), transform.rotation * Quaternion.Euler(0f, s.z, 0f));
                SpiritHuman.NextTint = null;
                if (who == null) continue;
                if (kind == Walking) who.keepMoving = true;
                if (kind == Brother)
                {
                    // a body to point at and talk to (a ghost has none of its own)
                    CapsuleCollider body = who.gameObject.AddComponent<CapsuleCollider>();
                    body.center = new Vector3(0f, 0.95f, 0f);
                    body.height = 1.9f;
                    body.radius = 0.33f;
                    who.gameObject.layer = LayerMask.NameToLayer("character");
                    ValhallaSpeaker speaker = who.gameObject.AddComponent<ValhallaSpeaker>();
                    speaker.who = ValhallaSpeaker.Drowned;
                    speaker.lines = BrotherTalk;
                }
                made.Add(new One { who = who, spot = s, lift = lift, index = i });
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
