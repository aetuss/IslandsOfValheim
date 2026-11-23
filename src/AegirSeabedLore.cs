using System.Collections.Generic;
using UnityEngine;

namespace IslandsOfValheim
{
    // What the old tales put about Ægir's hall (2.1.50, the user's pick of three): the nine wave-daughters of Ægir
    // and Rán standing in a ring across the way to the hall; Rán's own net, that the drowned are gathered in, torn
    // (the tear the wanderer made at Hafgufa) and fallen over some of them; and the drowned themselves, whom Rán
    // keeps here, not in Valhalla: pale shades about the wrecks, one walking round the daughters' ring, and by the
    // net one who wasn't freed when it tore (the mourner's brother, at the village's memorial).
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
                // a rough standing stone: the sea's rock drawn up tall and narrow
                Bounds b = LocalBounds(go);
                float tall = kolga ? 4.8f : 3.7f + (i % 3) * 0.35f, wide = kolga ? 1.8f : 1.45f, deep = kolga ? 1.15f : 0.95f;
                go.transform.localScale = Vector3.Scale(go.transform.localScale, new Vector3(wide / Mathf.Max(0.1f, b.size.x), tall / Mathf.Max(0.1f, b.size.y), deep / Mathf.Max(0.1f, b.size.z)));
                // its face to the ring's middle, a little out of true, as old stones lean
                float face = Mathf.Atan2(RingAt.x - x, RingAt.y - z) * Mathf.Rad2Deg;
                go.transform.localRotation = Quaternion.Euler(SNoise(i, 5f) * 4f, face + SNoise(i, 6f) * 10f, SNoise(i, 7f) * 4f);
                Seat(go, x, z, 0.12f);
                go.AddComponent<WaveDaughter>().which = i;
                // a cold glow at its foot, on the ring's side; Kólga's ice-blue and brighter (you've met her)
                Vector2 inward = new Vector2(RingAt.x - x, RingAt.y - z).normalized * 1.1f;
                float gx = x + inward.x, gz = z + inward.y;
                if (kolga) HallLight(new Vector3(gx, SeabedAt(gx, gz) + 1.2f, gz), new Color(0.6f, 0.85f, 1f), 8f, 1.9f);
                else HallLight(new Vector3(gx, SeabedAt(gx, gz) + 0.7f, gz), new Color(0.3f, 0.95f, 0.85f), 5f, 0.9f);
            }
        }

        // (the path's glowing stones stop at the ring: the ring's own lights take over)
        static bool InRing(float x, float z) { return new Vector2(x - RingAt.x, z - RingAt.y).magnitude < RingR + 1.5f; }

        // ---- Rán's net ----

        const float NetLength = 16f, NetStand = 5f, NetSkirt = 1.6f, NetStep = 0.5f;
        static Vector3 netStart, netAlong, netFront;
        static float netTear;
        static readonly List<Bounds> netOver = new List<Bounds>();
        static Material netMaterial;
        internal static readonly Color NetStrand = new Color(0.2f, 0.17f, 0.11f, 1f);

        // A great net standing on the sand as a fishing net stands in the sea (floats along its top, its foot on the
        // ground), its lowest part lying spread on the sand before it over three of the drowned; torn from the top
        // half-way down, the torn sides hanging. Its face to the path, west of it.
        static void RansNet()
        {
            float x = -21f, z = 9f;
            if (!FreeSpot(ref x, ref z, NetLength * 0.5f + 0.5f, 2f, 14f)) { Plugin.Debug("Ægir's hall: no room for Rán's net"); return; }
            netAlong = Vector3.forward;
            netFront = x < 0f ? Vector3.right : Vector3.left;
            netStart = new Vector3(x, 0f, z) - netAlong * NetLength * 0.5f;
            netTear = NetLength * 0.56f;
            netOver.Clear();
            // the drowned it fell over, lying along it on the sand before it
            NetBody("crypt_skeleton_laying", netTear - 2.4f, 0.85f, 10f);
            NetBody("Pickable_ForestCryptRemains01", netTear + 1.6f, 0.9f, 95f);
            NetBody("Pickable_ForestCryptRemains03", 3.2f, 0.8f, 40f);

            List<Vector3> v = new List<Vector3>();
            List<Color> c = new List<Color>();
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
                        if (dice.NextDouble() < 0.02) continue; // (worn through here and there)
                        bool in0 = NetTorn(u0, v0), in1 = NetTorn(u1, v1);
                        if (in0 && in1) continue;
                        Vector3 a = NetPoint(u0, v0), b = NetPoint(u1, v1);
                        float wa = NetSway(u0, v0), wb = NetSway(u1, v1);
                        if (in0 || in1)
                        {
                            // a strand the tear cut: hanging loose from its knot
                            Vector3 knot = in0 ? b : a;
                            float hang = Vector3.Distance(a, b) * 0.95f;
                            Vector3 end = knot + Vector3.down * hang + netFront * 0.06f;
                            float w = in0 ? wb : wa;
                            Strand(v, c, uv, sway, t, knot, end, netFront, 0.03f, NetStrand, w, w + 0.6f, (in0 ? u1 : u0) * 0.35f);
                            continue;
                        }
                        Strand(v, c, uv, sway, t, a, b, NetNormal((u0 + u1) * 0.5f, (v0 + v1) * 0.5f), 0.032f, NetStrand, wa, wb, (u0 + u1) * 0.175f);
                    }
                }
            // its ropes: along the top (where the floats hold it up), its foot, and the far edge of what lies spread
            Color rope = new Color(0.24f, 0.2f, 0.13f, 1f);
            foreach (float rv in new[] { top, NetSkirt, 0f })
                for (float u = 0f; u < NetLength - 0.01f; u += h)
                {
                    if (NetTorn(u, rv) || NetTorn(u + h, rv)) continue;
                    Strand(v, c, uv, sway, t, NetPoint(u, rv), NetPoint(u + h, rv), NetNormal(u + h * 0.5f, rv), 0.07f, rope, NetSway(u, rv), NetSway(u + h, rv), (u + h * 0.5f) * 0.35f);
                }
            // and its floats, pale with the sea, one every short way along the top (none over the tear)
            Color cork = new Color(0.45f, 0.52f, 0.4f, 1f);
            for (float u = 0.4f; u < NetLength; u += 0.8f)
            {
                if (NetTorn(u, top - 0.3f) || Mathf.Abs(u - netTear) < 1.6f) continue;
                Float(v, c, uv, sway, t, NetPoint(u, top) + Vector3.up * 0.1f, 0.15f, cork, NetSway(u, top), u * 0.35f);
            }

            Mesh mesh = new Mesh();
            mesh.name = "IoV_RansNet";
            mesh.indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(v);
            mesh.SetColors(c);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, sway);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            if (netMaterial == null)
            {
                // its own colours, drawn as given (as the kelp: Sprites, both its faces), after the murk
                netMaterial = new Material(ValhallaClouds.Find("Sprites/Default"));
                netMaterial.mainTexture = Texture2D.whiteTexture;
                netMaterial.renderQueue = 2700;
            }
            GameObject go = Solid("IoV_RansNet", mesh, netMaterial, netStart, Quaternion.identity);
            RansNetSway swayer = go.AddComponent<RansNetSway>();
            swayer.front = netFront;
            // its standing part solid (not walked through), and what tells you what it is
            float mid = SeabedAt(netStart.x + netAlong.x * NetLength * 0.5f, netStart.z + netAlong.z * NetLength * 0.5f);
            BoxCollider wall = go.AddComponent<BoxCollider>();
            wall.center = netAlong * NetLength * 0.5f + Vector3.up * (mid + NetStand * 0.5f);
            wall.size = new Vector3(Mathf.Abs(netAlong.x) * NetLength + Mathf.Abs(netFront.x) * 0.4f, NetStand, Mathf.Abs(netAlong.z) * NetLength + Mathf.Abs(netFront.z) * 0.4f);
            go.layer = LayerMask.NameToLayer("static_solid");
            go.AddComponent<RansNetHover>();
            built++;
            Plugin.Debug("Ægir's hall: Rán's net at " + x.ToString("F0") + ", " + z.ToString("F0") + " (" + v.Count + " points)");
            // the one who wasn't freed when it tore, standing before it, by the tear
            Vector3 by = netStart + netAlong * (netTear + 0.6f) + netFront * (NetSkirt + 1.3f);
            drowned.Add(new Vector4(by.x, by.z, Yaw(netFront), SeaDrowned.Brother));
        }

        static void NetBody(string name, float u, float out_, float yaw)
        {
            Vector3 at = netStart + netAlong * u + netFront * out_;
            GameObject go = SkyProp(name, Vector3.zero, new Vector3(0f, yaw, 0f));
            if (go == null) return;
            Seat(go, at.x, at.z, 0.02f);
            netOver.Add(SkyBounds(go));
        }

        // Where the net is torn: from its top half-way down, ragged, widest at the top; and a smaller hole elsewhere.
        static bool NetTorn(float u, float v)
        {
            float hgt = v - NetSkirt;
            if (hgt > 1.7f)
            {
                float w = 0.3f + 1.6f * Mathf.Clamp01((hgt - 1.7f) / (NetStand - 1.7f)) + 0.4f * Mathf.PerlinNoise(hgt * 1.7f, 3.1f);
                if (Mathf.Abs(u - netTear + 0.35f * Mathf.Sin(hgt * 1.3f)) < w) return true;
            }
            float du = (u - 4.2f) / 0.9f, dv = (hgt - 3.1f) / 0.65f;
            return du * du + dv * dv < 1f;
        }

        // A point of the net (u along it, v up it from the far edge of what lies spread) in the floor's space: lying on
        // the sand, over the drowned under it; then standing, bellied a little by the current, its torn sides
        // hanging out and down.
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
            float hang = 1.8f * Mathf.Exp(-Sq((u - netTear) / 2.4f)) * k * k;
            Vector3 q = foot + netFront * (0.3f * Mathf.Sin(u * 0.45f + 0.7f) * k + hang * 0.75f);
            q.y = SeabedAt(foot.x, foot.z) + 0.05f + hgt - hang;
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

        // How much the current moves a point of it (none where it lies on the sand; most at the top and by the tear).
        static float NetSway(float u, float v)
        {
            if (v <= NetSkirt) return 0f;
            float k = (v - NetSkirt) / NetStand;
            return Mathf.Pow(k, 1.3f) + 0.8f * Mathf.Exp(-Sq((u - netTear) / 2f)) * k;
        }

        // One strand: a thin ribbon from a to b lying in the net's face.
        static void Strand(List<Vector3> v, List<Color> c, List<Vector2> uv, List<Vector2> sway, List<int> t, Vector3 a, Vector3 b, Vector3 normal, float width, Color colour, float wa, float wb, float phase)
        {
            Vector3 side = Vector3.Cross(b - a, normal);
            if (side.sqrMagnitude < 1e-8f) side = Vector3.Cross(b - a, Vector3.up);
            if (side.sqrMagnitude < 1e-8f) side = Vector3.right;
            side = side.normalized * width * 0.5f;
            int s = v.Count;
            v.Add(a - side - netStart); v.Add(a + side - netStart); v.Add(b - side - netStart); v.Add(b + side - netStart);
            for (int i = 0; i < 4; i++) { c.Add(colour); uv.Add(new Vector2(i % 2, i / 2)); }
            sway.Add(new Vector2(wa, phase)); sway.Add(new Vector2(wa, phase)); sway.Add(new Vector2(wb, phase)); sway.Add(new Vector2(wb, phase));
            t.Add(s); t.Add(s + 2); t.Add(s + 1); t.Add(s + 1); t.Add(s + 2); t.Add(s + 3);
        }

        // A float: a small ball, lit a little from above (its colours drawn as given, so shaded here).
        static void Float(List<Vector3> v, List<Color> c, List<Vector2> uv, List<Vector2> sway, List<int> t, Vector3 at, float r, Color colour, float w, float phase)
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
                    float lit = 0.55f + 0.45f * (y * 0.5f + 0.5f);
                    c.Add(new Color(colour.r * lit, colour.g * lit, colour.b * lit, 1f));
                    uv.Add(new Vector2((float)j / segs, (float)i / rings));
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

        // (x, z, which way they look, what they are) of each, gathered as the floor is laid
        static readonly List<Vector4> drowned = new List<Vector4>();

        static float Yaw(Vector3 dir) { return Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg; }

        // One of the drowned by what drowned them: a little way off the body by its wreck, looking at it.
        static void DrownedBy(Vector3 body, Vector3 wreck)
        {
            Vector2 away = new Vector2(body.x - wreck.x, body.y - wreck.y);
            away = away.sqrMagnitude > 0.01f ? away.normalized : Vector2.left;
            Vector2 side = new Vector2(-away.y, away.x);
            float x = body.x + side.x * (body.z + 1.4f), z = body.y + side.y * (body.z + 1.4f);
            if (FromPath(x, z) < 3f) return;
            drowned.Add(new Vector4(x, z, Yaw(new Vector3(wreck.x - x, 0f, wreck.y - z)), SeaDrowned.Standing));
        }

        static void SeaDrownedHere()
        {
            // and one walking slowly round the daughters' ring, outside it
            drowned.Add(new Vector4(RingAt.x, RingAt.y, 0f, SeaDrowned.Walking));
            GameObject go = new GameObject("IoV_SeaDrowned");
            go.transform.SetParent(parent, false);
            SeaDrowned souls = go.AddComponent<SeaDrowned>();
            souls.spots = drowned.ToArray();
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

    // Rán's net, what it is.
    class RansNetHover : MonoBehaviour, Hoverable
    {
        public string GetHoverName() { return Localization.instance.Localize("$iov_p3_net"); }

        public string GetHoverText() { return Localization.instance.Localize("$iov_p3_net\n<color=#9FE8DC><i>$iov_p3_net_desc</i></color>"); }

        public float GetHoverOffset() { return 0f; }
    }

    // The net moved by the current (most at its top and its torn sides, the loose strands most of all), and faded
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
            float far = Vector3.Distance(cam.transform.position, drawn != null ? drawn.bounds.center : transform.position);
            if (look == null) { look = new MaterialPropertyBlock(); drawn = GetComponent<Renderer>(); }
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
                now[i] = rest[i] + front * (Mathf.Sin(t * 0.7f + p) * 0.22f * w) + Vector3.up * (Mathf.Cos(t * 0.45f + p * 1.3f) * 0.06f * w)
                    + Vector3.forward * (Mathf.Sin(t * 0.38f + p * 0.7f) * 0.05f * w);
            }
            mesh.vertices = now;
        }

        void OnDestroy() { if (mesh != null) Destroy(mesh); }
    }

    // The drowned Rán keeps, on each client while its player is on the sea floor: pale shades, nothing of them
    // saved or sent. Standing ones drift a little above the sand, as if the water held them; one walks round the
    // daughters' ring by the world's clock; one, by the net, can be spoken to.
    class SeaDrowned : MonoBehaviour
    {
        internal const int Standing = 0, Brother = 1, Walking = 2;
        public Vector4[] spots; // x, z, yaw, kind (the floor's space)

        static readonly Color Tint = new Color(0.62f, 0.86f, 0.9f, 0.38f);
        static readonly string[] BrotherTalk = { "$iov_p3_brother1", "$iov_p3_brother2", "$iov_p3_brother3" };

        class One { internal SpiritHuman who; internal Vector4 spot; internal int index; }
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
                if ((int)o.spot.w == Walking)
                {
                    // round the ring, outside it, slowly, the way the sun goes
                    const float speed = 0.55f;
                    float r = IsletBuilder.RingR + 2.8f, a = (float)(now * speed / r % (System.Math.PI * 2.0));
                    float x = o.spot.x + Mathf.Sin(a) * r, z = o.spot.y + Mathf.Cos(a) * r;
                    at = new Vector3(x, IsletBuilder.SeabedAt(x, z), z);
                    turn = Quaternion.Euler(0f, a * Mathf.Rad2Deg + 90f, 0f);
                    o.who.walking = speed;
                }
                else
                {
                    // held by the water: a hand's breadth over the sand, rising and settling, turning a little
                    float x = o.spot.x, z = o.spot.y;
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
                // the folk of the sea's coasts, as the Brim Folk are dressed; the brother one of them (a man)
                SpiritHuman.Look look = ValhallaPeople.BrimFolk(kind == Brother ? 40 : 21 + i * 3);
                SpiritHuman.NextTint = Tint;
                SpiritHuman who = SpiritHuman.MakeLocal(look, SpiritHuman.Stand, "", SpiritHuman.GhostSoft, transform,
                    transform.TransformPoint(new Vector3(s.x, IsletBuilder.SeabedAt(s.x, s.y), s.y)), transform.rotation * Quaternion.Euler(0f, s.z, 0f));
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
                made.Add(new One { who = who, spot = s, index = i });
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
