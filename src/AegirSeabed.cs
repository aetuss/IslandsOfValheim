using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;

namespace IslandsOfValheim
{
    // Ægir's hall stands on the bottom of the sea (2.1.41, the user's: "a place under the sea you can walk", not
    // 2.1.37-2.1.40's box). The game lets nobody dive, so the sea floor is a land of our own, as Valhalla's rock is,
    // and the sea about it is made to be felt: thick sea-green murk (the hall's weather), light falling in shafts
    // from the surface far overhead, motes drifting and bubbles rising, the whirlpool turning up there where you
    // came down, sea plants swaying in the current. From under the whirlpool a stone path lined with glowing
    // stones leads north to where the hall will stand; about it wrecks, their spilled gold, the drowned, sea
    // serpents in the murk.
    static partial class IsletBuilder
    {
        internal const float SeabedRim = 95f;    // where its ground ends, up the slope into the murk
        const float SeabedFlat = 62f;            // out to here it's walked on: low dunes; past it the slope rises
        internal const float SurfaceUp = 48f;    // the sea's surface, seen from below
        static readonly Vector2 HallSite = new Vector2(0f, 30f);
        const float HallPadX = 14f, HallPadZ = 10f;
        static readonly Vector2 ExitAt = new Vector2(0f, -48f);

        // ---- the ground ----

        static float SNoise(float x, float z) { return Mathf.PerlinNoise(x + 4242f, z + 4242f * 0.61f) * 2f - 1f; }

        // How far a point is from the path (from the way up to the hall's front).
        static float FromPath(float x, float z)
        {
            Vector2 a = new Vector2(ExitAt.x, ExitAt.y - 2f), b = new Vector2(HallSite.x, HallSite.y - HallPadZ), p = new Vector2(x, z);
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - (a + ab * t)).magnitude;
        }

        static float FromPad(float x, float z)
        {
            return Mathf.Max(Mathf.Abs(x - HallSite.x) - HallPadX, Mathf.Abs(z - HallSite.y) - HallPadZ);
        }

        // The sea floor's height at (x, z), as its mesh has it: low dunes, level along the path and where the hall
        // goes, rising at the edge into a ragged slope lost in the murk.
        // Past the rim (not walked: you're set back if you go over it) it falls away again, out and down into the
        // murk, so what's seen beyond is sea floor fading, not nothing (2.1.41 ended at the rim: black beyond, the
        // user showed).
        internal const float SeabedFar = 175f;

        internal static float SeabedAt(float x, float z)
        {
            float dunes = 0.9f * SNoise(x * 0.025f + 3f, z * 0.025f + 7f) + 0.35f * SNoise(x * 0.08f + 11f, z * 0.08f + 2f) + 0.08f * SNoise(x * 0.5f, z * 0.5f);
            float level = Mathf.Max(1f - Mathf.SmoothStep(0f, 1f, (FromPath(x, z) - 2.5f) / 4f), 1f - Mathf.SmoothStep(0f, 1f, FromPad(x, z) / 5f));
            float r = Mathf.Sqrt(x * x + z * z);
            float rise = Mathf.SmoothStep(0f, 1f, (r - SeabedFlat) / (SeabedRim - SeabedFlat));
            float fall = Mathf.SmoothStep(0f, 1f, (r - SeabedRim) / (SeabedFar - SeabedRim));
            float near = dunes * (1f - level) + rise * 16f * (0.8f + 0.4f * SNoise(x * 0.04f + 30f, z * 0.04f + 30f));
            return near * (1f - fall) - fall * 40f;
        }

        static void Seabed()
        {
            const int inside = 72, outside = 18, segs = 180;
            int rings = inside + outside;
            int per = segs + 1;
            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<Color32> colors = new List<Color32>();
            List<int> tris = new List<int>();
            Color32 sand = Heightmap.GetBiomeColor(Heightmap.Biome.Ocean);
            float span = SeabedRim * 2.1f;
            for (int ring = 0; ring <= rings; ring++)
            {
                float r = ring <= inside ? SeabedRim * ring / inside : SeabedRim + (SeabedFar - SeabedRim) * (ring - inside) / outside;
                for (int s = 0; s < per; s++)
                {
                    float a = s * Mathf.PI * 2f / segs;
                    float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                    verts.Add(new Vector3(x, SeabedAt(x, z), z));
                    uvs.Add(new Vector2(x / span + 0.5f, z / span + 0.5f));
                    colors.Add(sand);
                }
            }
            for (int ring = 0; ring < rings; ring++)
            {
                int inner = ring * per, outer = (ring + 1) * per;
                for (int s = 0; s < segs; s++)
                {
                    tris.Add(inner + s); tris.Add(inner + s + 1); tris.Add(outer + s);
                    tris.Add(inner + s + 1); tris.Add(outer + s + 1); tris.Add(outer + s);
                }
            }
            Mesh mesh = new Mesh();
            mesh.name = "IoV_Seabed";
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            GameObject ground = new GameObject("IoV_Seabed");
            ground.layer = LayerMask.NameToLayer("static_solid");
            ground.transform.SetParent(parent, false);
            ground.AddComponent<MeshFilter>().sharedMesh = mesh;
            ground.AddComponent<MeshRenderer>().sharedMaterial = SeabedMaterial(span);
            ground.AddComponent<MeshCollider>().sharedMesh = mesh;
            Plugin.Debug("Ægir's hall: the sea floor has " + verts.Count + " points");
        }

        // The game's own ground (as Valhalla's meadow), in the sea's sand, paved along the path and under the hall.
        static Material SeabedMaterial(float span)
        {
            Heightmap terrain = ZoneSystem.instance != null && ZoneSystem.instance.m_zonePrefab != null
                ? ZoneSystem.instance.m_zonePrefab.GetComponentInChildren<Heightmap>(true) : null;
            if (terrain == null || terrain.m_material == null) return UndersideMaterial();
            Material material = new Material(terrain.m_material);
            material.name = "IoV_Seabed";
            const int size = 512;
            Texture2D mask = new Texture2D(size, size, TextureFormat.RGBA32, false);
            mask.name = "IoV_SeabedPaint";
            mask.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[size * size];
            for (int j = 0; j < size; j++)
                for (int i = 0; i < size; i++)
                {
                    float x = ((i + 0.5f) / size - 0.5f) * span, z = ((j + 0.5f) / size - 0.5f) * span;
                    float paved = Mathf.Max(Soft(FromPath(x, z) - 1.6f), Soft(FromPad(x, z) + 0.5f));
                    float earth = Mathf.Clamp01((SNoise(x * 0.06f + 50f, z * 0.06f + 50f) - 0.2f) * 1.5f) * 0.6f;
                    px[j * size + i] = new Color(earth, 0f, paved, 1f);
                }
            mask.SetPixels(px);
            mask.Apply();
            material.SetTexture("_ClearedMaskTex", mask);
            material.SetFloat("_LodHideDistance", 10000f);
            return material;
        }

        // ---- the sea about it ----

        static void SeaAbout()
        {
            // The murk beyond (the weather's fog does the near; this is what's seen past it): a round wall all about,
            // dark below, the fog's own colour at the floor's height, lighter up to the surface, and a plain
            // lid over it all in the surface's light. Round and seamless: 2.1.41's four walls and flat top showed
            // their corners, the user showed. The surface itself is a disc of moving water fading out towards its
            // edge, so it ends nowhere to be seen.
            float far = SeabedFar + 25f, low = -70f, high = SurfaceUp + 0.6f;
            Material murk = SeaGlass.Murk(low, high);
            Solid("IoV_SeaMurk", Cylinder(far, low, high, 72), murk, Vector3.zero, Quaternion.identity);
            Solid("IoV_SeaLid", Disc(far, 1, 72, false), SeaGlass.Lid(), new Vector3(0f, high, 0f), Quaternion.identity);
            GameObject surface = new GameObject("IoV_SeaSurface");
            surface.transform.SetParent(parent, false);
            surface.transform.localPosition = new Vector3(0f, SurfaceUp, 0f);
            for (int layer = 0; layer < 2; layer++)
                Solid("IoV_Water" + layer, Disc(far, 24, 72, true), SeaGlass.Surface(), new Vector3(0f, -layer * 0.3f, 0f), Quaternion.identity).transform.SetParent(surface.transform, false);
            SeaGlass glass = surface.AddComponent<SeaGlass>();
            glass.tile = 14f;
            // the whirlpool up there, where you came down (made as the hall's copy wakes: SeaOverhead)
            GameObject swirl = new GameObject("IoV_WhirlpoolOverhead");
            swirl.transform.SetParent(parent, false);
            swirl.transform.localPosition = new Vector3(ExitAt.x, SurfaceUp - 0.6f, ExitAt.y + 6f);
            swirl.AddComponent<SeaOverhead>();
            // light falling from it, and from the surface here and there
            SeaShaft(new Vector3(ExitAt.x, 0f, ExitAt.y + 6f), 9f, 0f, 0.22f);
            for (int i = 0; i < 16; i++)
            {
                float a = i * 2.39996f + 0.7f, r = 10f + 50f * Mathf.Sqrt((i + 0.5f) / 16f);
                Vector3 at = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                SeaShaft(at, 2.5f + (i % 4) * 1.2f, (i % 2 == 0 ? 1f : -1f) * (5f + i % 3 * 3f), 0.1f + (i % 3) * 0.03f);
            }
            Motes();
            SeabedLight();
        }

        // A still mesh of ours in the sea, drawn as given.
        static GameObject Solid(string name, Mesh mesh, Material material, Vector3 at, Quaternion turn)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localRotation = turn;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        // A round wall from low to high (its picture's v from bottom to top).
        static Mesh Cylinder(float radius, float low, float high, int segs)
        {
            List<Vector3> v = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> t = new List<int>();
            for (int s = 0; s <= segs; s++)
            {
                float a = s * Mathf.PI * 2f / segs;
                v.Add(new Vector3(Mathf.Cos(a) * radius, low, Mathf.Sin(a) * radius)); uv.Add(new Vector2((float)s / segs, 0f));
                v.Add(new Vector3(Mathf.Cos(a) * radius, high, Mathf.Sin(a) * radius)); uv.Add(new Vector2((float)s / segs, 1f));
            }
            for (int s = 0; s < segs; s++)
            {
                int i = s * 2;
                t.Add(i); t.Add(i + 1); t.Add(i + 2);
                t.Add(i + 1); t.Add(i + 3); t.Add(i + 2);
            }
            Mesh m = new Mesh();
            m.name = "IoV_SeaMurk";
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        // A flat disc (in rings, so its colour can fade out towards its edge, if asked).
        static Mesh Disc(float radius, int rings, int segs, bool fade)
        {
            List<Vector3> v = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<Color> c = new List<Color>();
            List<int> t = new List<int>();
            int per = segs + 1;
            for (int ring = 0; ring <= rings; ring++)
            {
                float r = radius * ring / rings;
                float alpha = fade ? 1f - Mathf.SmoothStep(0f, 1f, (r / radius - 0.45f) / 0.55f) : 1f;
                for (int s = 0; s < per; s++)
                {
                    float a = s * Mathf.PI * 2f / segs;
                    v.Add(new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
                    uv.Add(new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r));
                    c.Add(new Color(1f, 1f, 1f, alpha));
                }
            }
            for (int ring = 0; ring < rings; ring++)
            {
                int inner = ring * per, outer = (ring + 1) * per;
                for (int s = 0; s < segs; s++)
                {
                    t.Add(inner + s); t.Add(outer + s); t.Add(inner + s + 1);
                    t.Add(inner + s + 1); t.Add(outer + s); t.Add(outer + s + 1);
                }
            }
            Mesh m = new Mesh();
            m.name = "IoV_SeaDisc";
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetColors(c);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        // A shaft of light from the surface down to the floor: two crossed sheets, bright at the top, fading out
        // before the ground, leaning a little.
        static void SeaShaft(Vector3 foot, float width, float lean, float strength)
        {
            float top = SurfaceUp, bottom = SeabedAt(foot.x, foot.z) + 1f, height = top - bottom;
            GameObject go = new GameObject("IoV_LightShaft");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(foot.x, bottom + height * 0.5f, foot.z);
            go.transform.localRotation = Quaternion.Euler(lean * 0.4f, lean * 7f, lean);
            Material m = SeaGlass.Shaft(strength);
            for (int k = 0; k < 2; k++)
            {
                GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(quad.GetComponent<Collider>());
                quad.transform.SetParent(go.transform, false);
                quad.transform.localRotation = Quaternion.Euler(0f, k * 90f, 0f);
                quad.transform.localScale = new Vector3(width, height, 1f);
                Renderer r = quad.GetComponent<Renderer>();
                r.sharedMaterial = m;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }

        // Motes drifting in the water everywhere, and bubbles rising from vents in the floor.
        static void Motes()
        {
            Shader shader = ValhallaClouds.Find("Legacy Shaders/Particles/Additive");
            bool additive = shader != null;
            if (shader == null) shader = ValhallaClouds.Find("Sprites/Default");
            if (shader == null) return;
            ParticleSystem drift = Particles("IoV_SeaMotes", new Vector3(0f, 14f, 0f), shader, additive, ValhallaClouds.Dot(), new Color(0.55f, 0.9f, 0.85f, 0.6f));
            ParticleSystem.MainModule main = drift.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(12f, 20f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.12f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.11f);
            main.maxParticles = 600;
            ParticleSystem.EmissionModule em = drift.emission;
            em.rateOverTime = 36f;
            ParticleSystem.ShapeModule shape = drift.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(140f, 30f, 140f);
            ParticleSystem.VelocityOverLifetimeModule v = drift.velocityOverLifetime;
            v.enabled = true;
            v.space = ParticleSystemSimulationSpace.Local;
            v.x = new ParticleSystem.MinMaxCurve(0.05f, 0.25f); // (a slow current, east)
            v.y = new ParticleSystem.MinMaxCurve(-0.03f, 0.05f);
            v.z = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);
            // bubbles: from the way up (many) and from vents about the floor
            SeaBubbles(new Vector3(ExitAt.x, SeabedAt(ExitAt.x, ExitAt.y), ExitAt.y), 9f, 1.2f, shader, additive);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 2.39996f + 2.1f, r = 14f + 40f * Mathf.Sqrt((i + 0.5f) / 8f);
                float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                if (FromPath(x, z) < 5f || FromPad(x, z) < 3f) continue;
                SeaBubbles(new Vector3(x, SeabedAt(x, z), z), 1.6f, 0.3f, shader, additive);
            }
        }

        static void SeaBubbles(Vector3 at, float rate, float spread, Shader shader, bool additive)
        {
            ParticleSystem ps = Particles("IoV_Bubbles", at, shader, additive, SeaGlass.Bubble(), new Color(0.75f, 0.95f, 1f, 0.8f));
            ParticleSystem.MainModule main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(8f, 13f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.22f);
            main.maxParticles = 200;
            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = rate;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = spread;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            ParticleSystem.VelocityOverLifetimeModule v = ps.velocityOverLifetime;
            v.enabled = true;
            v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
            v.y = new ParticleSystem.MinMaxCurve(2.2f, 3.6f); // (rising, quickening a little)
            v.z = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
        }

        static ParticleSystem Particles(string name, Vector3 at, Shader shader, bool additive, Texture2D texture, Color colour)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.duration = 10f;
            main.loop = true;
            main.prewarm = true;
            main.startColor = colour;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.playOnAwake = true;
            main.cullingMode = ParticleSystemCullingMode.PauseAndCatchup;
            ParticleSystem.ColorOverLifetimeModule fade = ps.colorOverLifetime;
            fade.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            fade.color = g;
            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            Material m = new Material(shader);
            m.mainTexture = texture;
            if (additive) m.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));
            renderer.sharedMaterial = m;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return ps;
        }

        // A few soft lights high up, so the floor isn't black away from the glowing things (the weather's own
        // light does the rest).
        static void SeabedLight()
        {
            Color sea = new Color(0.35f, 0.8f, 0.8f);
            HallLight(new Vector3(0f, 18f, -20f), sea, 45f, 0.7f);
            HallLight(new Vector3(0f, 18f, 20f), sea, 45f, 0.7f);
            HallLight(new Vector3(-30f, 18f, 0f), sea, 40f, 0.5f);
            HallLight(new Vector3(30f, 18f, 0f), sea, 40f, 0.5f);
        }

        // ---- what lies on it ----

        static readonly string[] SeaRocks = { "rock4_coast", "Rock_7", "rock1_mountain", "Rock_3" };

        static void SeabedThings()
        {
            int before = built;
            // the way up: bubbles rising thick under the whirlpool (Bubbles), and a cold light there; you use it
            GameObject exit = new GameObject("IoV_SeaDoor");
            exit.transform.SetParent(parent, false);
            exit.transform.localPosition = new Vector3(ExitAt.x, SeabedAt(ExitAt.x, ExitAt.y), ExitAt.y);
            CapsuleCollider column = exit.AddComponent<CapsuleCollider>();
            column.radius = 1.4f;
            column.height = 5f;
            column.center = new Vector3(0f, 2.5f, 0f);
            exit.layer = LayerMask.NameToLayer("piece_nonsolid");
            exit.AddComponent<AegirExit>();
            HallLight(exit.transform.localPosition + new Vector3(0f, 2f, 0f), new Color(0.6f, 0.95f, 1f), 9f, 1.8f);
            // the path north: stones either side, each with a cold glow
            for (float z = ExitAt.y + 8f; z < HallSite.y - HallPadZ - 1f; z += 9f)
                foreach (float side in new[] { -1f, 1f })
                {
                    float x = side * 2.9f;
                    GameObject stone = SkyProp((int)z % 2 == 0 ? "marker01" : "marker02", new Vector3(x, SeabedAt(x, z) - 0.15f, z), new Vector3(0f, side * 90f + z * 3f, 0f));
                    if (stone != null) HallLight(new Vector3(x, SkyBounds(stone).max.y + 0.4f, z), new Color(0.3f, 0.95f, 0.85f), 6f, 1.1f);
                }
            // rocks, about the floor and big on the slopes
            for (int i = 0; i < 26; i++)
            {
                float a = i * 2.39996f, r = 12f + 50f * Mathf.Sqrt((i + 0.5f) / 26f);
                SeaRock(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 2f + (i % 5) * 1.2f, i);
            }
            for (int i = 0; i < 40; i++)
            {
                float a = i * Mathf.PI * 2f / 40f + 0.05f * SNoise(i, 3f), r = 70f + (i % 3) * 7f;
                SeaRock(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 10f + (i % 4) * 3f, i + 100);
            }
            // sea plants: the mist's glowing shoots for coral, glowing caps in clusters
            string[] coral = { "YggaShoot1", "YggaShoot2", "YggaShoot3", "YggaShoot_small1" };
            for (int i = 0; i < 22; i++)
            {
                float a = i * 2.39996f + 1.3f, r = 9f + 52f * Mathf.Sqrt((i + 0.5f) / 22f);
                float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                if (FromPath(x, z) < 4.5f || FromPad(x, z) < 4f) continue;
                GameObject go = Copy(new[] { coral[i % coral.Length] }, new Vector3(0f, i * 53f, 0f), 0f, true);
                if (go == null) continue;
                go.transform.localScale *= 0.45f + (i % 4) * 0.12f;
                go.transform.localPosition = new Vector3(x, SeabedAt(x, z) - 0.3f, z);
            }
            for (int i = 0; i < 16; i++)
            {
                float a = i * 2.39996f + 0.4f, r = 7f + 50f * Mathf.Sqrt((i + 0.5f) / 16f);
                float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                if (FromPath(x, z) < 3.5f || FromPad(x, z) < 3f) continue;
                for (int k = 0; k < 5; k++)
                {
                    float px = x + Mathf.Cos(k * 2.4f) * (0.4f + k * 0.25f), pz = z + Mathf.Sin(k * 2.4f) * (0.4f + k * 0.25f);
                    SkyProp("Pickable_Mushroom_Magecap", new Vector3(px, SeabedAt(px, pz), pz), new Vector3(0f, k * 70f, 0f));
                }
            }
            // kelp in beds, swaying (2.1.43: with the trees, the user's wish), and the bones of great sea beasts
            for (int i = 0; i < 26; i++)
            {
                float a = i * 2.39996f + 2.6f, r = 10f + 48f * Mathf.Sqrt((i + 0.5f) / 26f);
                float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                if (FromPath(x, z) < 4.5f || FromPad(x, z) < 4f) continue;
                KelpBed(x, z, 5 + i % 4, i);
            }
            SeaBones("giant_ribs", 22f, 12f, 70f, 0.7f);
            SeaBones("giant_skull", 40f, -12f, 160f, 0.4f); // (15-19 m: 2.1.43 had it in the 24 m ribs, the user showed)
            SeaBones("LargeBone", 18f, 20f, 20f, 0.2f);
            SeaBones("giant_ribs", -38f, -24f, -20f, 0.8f);
            SeaBones("LargeBone_half01", -31f, 27f, 110f, 0.2f);
            SeaBones("LargeBone_half02", -35f, 22f, 40f, 0.2f);
            // what the sea has taken: wrecks, a little sunk and leaning, their riches spilled, the drowned by them
            SeaWreck("shipwreck_vikingship_front", -26f, -12f, 40f);
            SeaWreck("shipwreck_karve_bow", 22f, -20f, -60f);
            SeaWreck("shipwreck_karve_stern", 30f, 8f, 200f);
            SeaWreck("shipwreck_karve_bottomboards", -22f, 16f, 15f);
            SeaWreck("shipwreck_karve_dragonhead", -12f, -30f, 120f);
            SeaWreck("shipwreck_vikingship_mast1", 19f, 33f, 30f);
            SeaSpill(-23f, -8f, 1.4f, 10);
            SeaSpill(20f, -16f, 1.2f, 8);
            SeaSpill(-19f, 19f, 1f, 6);
            SeaLaid("crypt_skeleton_laying", -21f, -5f, 70f);
            SeaLaid("Pickable_ForestCryptRemains01", 24f, -15f, 30f);
            SeaLaid("Pickable_ForestCryptRemains03", 27f, 11f, 200f);
            SeaLaid("Pickable_ForestCryptRemains02", -9f, -27f, 110f);
            SeaLaid("skull_pile", 33f, 4f, 15f);
            SeaLaid("bone_stack", -25f, 20f, 60f);
            Plugin.Log.LogInfo("Ægir's hall: " + (built - before) + " things on the sea floor");
        }

        static void SeaRock(float x, float z, float size, int i)
        {
            if (FromPath(x, z) < size * 0.6f + 3f || FromPad(x, z) < size * 0.5f + 3f) return;
            GameObject go = Copy(new[] { SeaRocks[i % SeaRocks.Length] }, new Vector3(SNoise(i, 1f) * 10f, i * 67f, SNoise(i, 2f) * 10f), size, true);
            if (go == null) return;
            // well down in the sand (2.1.42's sat on it, half their undersides showing, the user showed): its foot
            // by the lowest ground under it, nearly half its height under that
            Bounds b = SkyBounds(go);
            float hx = b.extents.x * 0.8f, hz = b.extents.z * 0.8f, low = SeabedAt(x, z);
            low = Mathf.Min(low, Mathf.Min(Mathf.Min(SeabedAt(x - hx, z - hz), SeabedAt(x + hx, z - hz)), Mathf.Min(SeabedAt(x - hx, z + hz), SeabedAt(x + hx, z + hz))));
            Move(go, b, new Vector3(x, low - b.size.y * 0.45f, z), false);
        }

        // A great beast's bones, sunk a little into the sand.
        static void SeaBones(string name, float x, float z, float yaw, float sink)
        {
            if (FromPath(x, z) < 4f || FromPad(x, z) < 3f) { Plugin.Debug("Ægir's hall: " + name + " left out, on the way"); return; }
            GameObject go = SkyProp(name, new Vector3(x, SeabedAt(x, z) - sink, z), new Vector3(0f, yaw, 0f));
            if (go != null) Plugin.Debug("Ægir's hall: " + name + " " + SkyBounds(go).size.ToString("F1"));
        }

        // A bed of kelp: blades of our own making, each a ribbon narrowing to its tip, its edges waving, in the
        // dark olive of the sea's weed, from a few metres to twice a man's height and more; swaying in the current
        // (KelpSway). One mesh to a bed.
        static Material kelpMaterial;

        static void KelpBed(float x, float z, int blades, int seedIndex)
        {
            List<Vector3> v = new List<Vector3>();
            List<Vector3> n = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>(), sway = new List<Vector2>();
            List<int> t = new List<int>();
            const int segs = 10;
            for (int k = 0; k < blades; k++)
            {
                float ka = k * 2.39996f + seedIndex, kr = 0.3f + 0.45f * Mathf.Sqrt((k + 0.5f) / blades);
                Vector3 foot = new Vector3(Mathf.Cos(ka) * kr, 0f, Mathf.Sin(ka) * kr);
                float tall = 3f + 6f * Mathf.PerlinNoise(seedIndex * 0.37f + k * 0.71f, 3.3f), wide = 0.22f + 0.14f * Mathf.PerlinNoise(k * 1.3f, seedIndex * 0.5f);
                float turn = k * 63f + seedIndex * 17f, phase = k * 1.7f + seedIndex * 0.9f;
                for (int side = 0; side < 2; side++) // (both faces: the blade is seen from either side)
                {
                    int start = v.Count;
                    for (int s = 0; s <= segs; s++)
                    {
                        float h = (float)s / segs;
                        float half = wide * (1f - Mathf.Pow(h, 2.2f)) * (0.85f + 0.15f * Mathf.Sin(h * 31f + k));
                        float twist = (turn + h * 70f) * Mathf.Deg2Rad;
                        Vector3 across = new Vector3(Mathf.Cos(twist), 0f, Mathf.Sin(twist)) * Mathf.Max(0.01f, half);
                        Vector3 face = new Vector3(-Mathf.Sin(twist), 0f, Mathf.Cos(twist)) * (side == 0 ? 1f : -1f);
                        Vector3 mid = foot + new Vector3(0f, h * tall, 0f) + face * Mathf.Sin(h * 3f) * 0.15f;
                        v.Add(mid - across); v.Add(mid + across);
                        n.Add(face); n.Add(face);
                        uv.Add(new Vector2(0f, h)); uv.Add(new Vector2(1f, h));
                        sway.Add(new Vector2(h * tall, phase)); sway.Add(new Vector2(h * tall, phase));
                    }
                    for (int s = 0; s < segs; s++)
                    {
                        int i0 = start + s * 2;
                        if (side == 0) { t.Add(i0); t.Add(i0 + 2); t.Add(i0 + 1); t.Add(i0 + 1); t.Add(i0 + 2); t.Add(i0 + 3); }
                        else { t.Add(i0); t.Add(i0 + 1); t.Add(i0 + 2); t.Add(i0 + 1); t.Add(i0 + 3); t.Add(i0 + 2); }
                    }
                }
            }
            Mesh mesh = new Mesh();
            mesh.name = "IoV_Kelp";
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, sway);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            if (kelpMaterial == null)
            {
                Shader shader = ValhallaClouds.Find("Standard");
                kelpMaterial = new Material(shader != null ? shader : ValhallaClouds.Find("Sprites/Default"));
                Texture2D tex = new Texture2D(2, 64, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                for (int y = 0; y < 64; y++)
                {
                    float h = y / 63f;
                    Color c = Color.Lerp(new Color(0.2f, 0.3f, 0.1f), new Color(0.5f, 0.62f, 0.24f), Mathf.Pow(h, 0.8f)); // (2.1.43's came out near black down here)
                    tex.SetPixel(0, y, c); tex.SetPixel(1, y, c);
                }
                tex.Apply();
                kelpMaterial.mainTexture = tex;
                if (shader == null) kelpMaterial.color = new Color(0.5f, 0.6f, 0.45f);
                if (kelpMaterial.HasProperty("_Glossiness")) kelpMaterial.SetFloat("_Glossiness", 0.35f);
                Plugin.Debug("Ægir's hall: kelp drawn with " + kelpMaterial.shader.name);
            }
            GameObject go = Solid("IoV_KelpBed", mesh, kelpMaterial, new Vector3(x, SeabedAt(x, z) - 0.1f, z), Quaternion.identity);
            go.AddComponent<KelpSway>();
            // solid: you go round a bed, not through it (2.1.43's were walked through)
            go.layer = LayerMask.NameToLayer("static_solid");
            CapsuleCollider stalks = go.AddComponent<CapsuleCollider>();
            stalks.radius = 0.75f;
            stalks.height = 4f;
            stalks.center = new Vector3(0f, 2f, 0f);
            built++;
        }

        static void SeaWreck(string name, float x, float z, float yaw)
        {
            GameObject go = SkyProp(name, new Vector3(x, SeabedAt(x, z) - 0.35f, z), new Vector3(4f, yaw, -6f));
            if (go == null) return;
            Bounds b = SkyBounds(go);
            Plugin.Debug("Ægir's hall: " + name + " " + b.size.ToString("F1") + " at " + x.ToString("F0") + ", " + z.ToString("F0"));
        }

        static void SeaSpill(float x, float z, float reach, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float a = i * 2.39996f, r = reach * Mathf.Sqrt((i + 0.5f) / count);
                float px = x + Mathf.Cos(a) * r, pz = z + Mathf.Sin(a) * r;
                string name = Riches[i % Riches.Length];
                if (PrefabManager.Instance.GetPrefab(name) == null) continue;
                SkyProp(name, new Vector3(px, SeabedAt(px, pz), pz), new Vector3(0f, i * 47f, 0f));
            }
        }

        static void SeaLaid(string name, float x, float z, float yaw)
        {
            SkyProp(name, new Vector3(x, SeabedAt(x, z) - 0.05f, z), new Vector3(0f, yaw, 0f));
        }

        // Fish in shoals about the path, the hall and a wreck; two sea serpents and two bone-mawed ones going
        // round the whole floor, further out and higher, half lost in the murk.
        static void SeaLife()
        {
            string[] kinds = { "Fish1", "Fish2", "Fish3", "Fish5", "Fish6", "Fish8" };
            Vector2[] shoals = { new Vector2(0f, -12f), new Vector2(0f, HallSite.y), new Vector2(-26f, -12f), new Vector2(24f, 2f) };
            for (int i = 0; i < 14; i++)
            {
                Vector2 c = shoals[i % shoals.Length];
                float reach = i % shoals.Length == 1 ? 18f : 7f + (i % 3) * 2f;
                // (a fish's body swings quick and small)
                Swimmer(kinds[i % kinds.Length], null, 2f, reach, reach * 0.8f, 3f + (i * 1.1f) % 5f, (0.07f + (i % 4) * 0.02f) * (i % 2 == 0 ? 1f : -1f), i * 0.9f, 0.5f, 1f, 9f, c, 1.4f, 3.6f);
            }
            // (the great ones over the level floor, short of the rim's slope and its big rocks; slow, long swings)
            Swimmer("Serpent", null, 1f, 45f, 50f, 14f, 0.014f, 0f, 0.6f, 3f, 5f, Vector2.zero, 4f, 0.7f);
            Swimmer("Serpent", new HafgufaLooks.Palette { who = "IoV_HallSerpentRust", dark = new Color(0.05f, 0.02f, 0.015f), mid = new Color(0.32f, 0.12f, 0.06f),
                pale = new Color(0.85f, 0.58f, 0.36f), glow = new Color(1f, 0.55f, 0.25f), gloss = 0.5f, glowParts = false }, 1f, 38f, 34f, 18f, -0.018f, 2.2f, 0.6f, 3f, 5f, Vector2.zero, 4f, 0.75f);
            Swimmer("BonemawSerpent", null, 0.9f, 52f, 48f, 13f, -0.02f, 1.1f, 0.6f, 3f, 3f, Vector2.zero, 3f, 0.5f, 6f); // (quicker, their swimming played as quick: slow, they stood tossing their heads)
            Swimmer("BonemawSerpent", new HafgufaLooks.Palette { who = "IoV_HallBonemawSea", dark = new Color(0.015f, 0.07f, 0.055f), mid = new Color(0.12f, 0.38f, 0.3f),
                pale = new Color(0.7f, 0.95f, 0.85f), glow = new Color(0.5f, 1f, 0.8f), gloss = 0.55f }, 0.9f, 46f, 55f, 22f, 0.018f, 3.4f, 0.6f, 3f, 3f, Vector2.zero, 3f, 0.45f, 6f);
        }
    }

    // A kelp bed swaying in the current: each blade bent more the higher up, each at its own time (its height and
    // phase are in the mesh's second coordinates). Only while someone's near enough to see it.
    class KelpSway : MonoBehaviour
    {
        Mesh mesh;
        Vector3[] rest, now;
        Vector2[] sway;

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
            mesh.bounds = new Bounds(mesh.bounds.center, mesh.bounds.size + new Vector3(3f, 0f, 3f));
        }

        void Update()
        {
            if (mesh == null || sway == null || sway.Length != rest.Length) return;
            Camera cam = Utils.GetMainCamera();
            if (cam == null || Vector3.Distance(cam.transform.position, transform.position) > 70f) return;
            float t = Time.time;
            for (int i = 0; i < rest.Length; i++)
            {
                float h = sway[i].x, p = sway[i].y, bend = h * h * 0.035f;
                now[i] = rest[i] + new Vector3(Mathf.Sin(t * 0.8f + p + h * 0.25f) * bend + bend * 0.6f, 0f, Mathf.Cos(t * 0.6f + p * 1.3f + h * 0.2f) * bend * 0.6f);
            }
            mesh.vertices = now;
        }

        void OnDestroy() { if (mesh != null) Destroy(mesh); }
    }

    // The whirlpool seen from below, turning at the surface over where you came down (made when the hall's copy
    // wakes: a Whirlpool's own workings don't carry over into a place's copy).
    class SeaOverhead : MonoBehaviour
    {
        void Start()
        {
            Whirlpool swirl = Whirlpool.Make(transform.position, 0.9f, true);
            swirl.transform.SetParent(transform, true);
        }
    }
}
