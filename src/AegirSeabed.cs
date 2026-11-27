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
        // (2.1.58: a longhouse along the path, 22 m long, on a pad made deeper for it and moved north so that its
        // front stays clear of the daughters' ring and the drowned walking round it; was (0, 30) and ±14 by ±10)
        static readonly Vector2 HallSite = new Vector2(0f, 36f);
        const float HallPadX = 14f, HallPadZ = 14f;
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
            // (and, the Heart given back, broad ones more over the wrecks, the stones and the way to the hall:
            // SeaGiven, on only then)
            Vector3[] givenShafts = { new Vector3(-24f, 0f, -8f), new Vector3(20f, 0f, -22f), new Vector3(34f, 0f, 12f), new Vector3(0f, 0f, 6f), new Vector3(-6f, 0f, 16f), new Vector3(-36f, 0f, 20f) };
            for (int i = 0; i < givenShafts.Length; i++)
                SeaGiven.Mark(SeaShaft(givenShafts[i], 6f + (i % 3) * 1.5f, (i % 2 == 0 ? 1f : -1f) * (4f + i % 3 * 2f), 0.16f));
            Motes();
            SeabedLight();
            parent.gameObject.AddComponent<SeaMood>();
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
        static GameObject SeaShaft(Vector3 foot, float width, float lean, float strength)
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
            return go;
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
            main.maxParticles = 3000; // (the murky current's silt is thick: SeaMood)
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
            // (named, so SeaMood warms them once the Heart is given back)
            HallLight(new Vector3(0f, 18f, -20f), sea, 45f, 0.7f).name = SeaMood.Warmed;
            HallLight(new Vector3(0f, 18f, 20f), sea, 45f, 0.7f).name = SeaMood.Warmed;
            HallLight(new Vector3(-30f, 18f, 0f), sea, 40f, 0.5f).name = SeaMood.Warmed;
            HallLight(new Vector3(30f, 18f, 0f), sea, 40f, 0.5f).name = SeaMood.Warmed;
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
                    if (InRing(x, z)) continue;
                    GameObject stone = SkyProp((int)z % 2 == 0 ? "marker01" : "marker02", new Vector3(x, SeabedAt(x, z) - 0.15f, z), new Vector3(0f, side * 90f + z * 3f, 0f));
                    if (stone != null) HallLight(new Vector3(x, SkyBounds(stone).max.y + 0.4f, z), new Color(0.3f, 0.95f, 0.85f), 6f, 1.1f);
                }
            // Everything else takes a place of its own (2.1.44's were set where I said, whatever their size: the skull
            // in the ribs, wrecks in the bones, a rib cage's foot in the air, the user showed): measured as made, moved
            // to the nearest free spot off the path and the hall's ground, and set down by the lowest ground under it.
            // The biggest first.
            taken.Clear();
            drowned.Clear();
            drownedActs.Clear();
            drownedTalk.Clear();
            drownedBeats.Clear();
            wrecksAt.Clear();
            // Ægir's guards first, so nothing else is set down where they stand (AegirSeabedLore)
            HallGuards();
            // the nine wave-daughters standing in a ring across the way (AegirSeabedLore)
            SeaDaughters();
            // the bones of great sea beasts
            // (each with one of the drowned by it: sitting against one, in despair by another, kneeling by the skull)
            SeaBones("giant_ribs", 24f, 14f, 70f, "sit");
            SeaBones("giant_ribs", -38f, -24f, -20f, "despair");
            SeaBones("giant_skull", 40f, -14f, 160f, "kneel");
            // (no loose bones, no broken mast with its skulls: they stood up like sticks and looked poor, the user said)
            // what the sea has taken: wrecks, a little sunk and leaning, their riches spilled and the drowned by them
            // (each wreck with one of its drowned by it, their gold by them; no dragon's head: it stood up like a
            // post, the user had it out)
            Vector3 w, body;
            // (and a shade of each standing by: AegirSeabedLore)
            if (SeaWreck("shipwreck_vikingship_front", -24f, -8f, 40f, out w) && SeaLaid("crypt_skeleton_laying", w, 70f, out body)) { SeaSpill(body, w, 10); DrownedBy(body, w); }
            if (SeaWreck("shipwreck_karve_bow", 20f, -22f, -60f, out w) && SeaLaid("Pickable_ForestCryptRemains01", w, 30f, out body)) { SeaSpill(body, w, 8); DrownedBy(body, w); }
            if (SeaWreck("shipwreck_karve_stern", 34f, 12f, 200f, out w) && SeaLaid("Pickable_ForestCryptRemains03", w, 200f, out body)) { SeaSpill(body, w, 5); DrownedBy(body, w); }
            // Rán's net, torn, over some of the drowned, west of the path
            RansNet();
            // odds and ends strewn about
            System.Random dice = new System.Random(4242);
            Strewn("shipwreck_karve_bottomboards", 2, dice);
            Strewn("bone_stack", 3, dice);
            Strewn("Pickable_ForestCryptRemains02", 2, dice);
            // rocks about the floor
            for (int i = 0; i < 26; i++)
            {
                float a = i * 2.39996f, r = 12f + 46f * Mathf.Sqrt((i + 0.5f) / 26f);
                SeaRock(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 2f + (i % 5) * 1.2f, i, true);
            }
            // sea plants: the mist's shoots (as trees: the user likes them), kelp in beds, glowing caps in clusters
            string[] coral = { "YggaShoot1", "YggaShoot2", "YggaShoot3", "YggaShoot_small1" };
            for (int i = 0; i < 22; i++)
            {
                float a = i * 2.39996f + 1.3f, r = 9f + 50f * Mathf.Sqrt((i + 0.5f) / 22f);
                GameObject go = Copy(new[] { coral[i % coral.Length] }, new Vector3(0f, i * 53f, 0f), 0f, true);
                if (go == null) continue;
                go.transform.localScale *= 0.45f + (i % 4) * 0.12f;
                // (its crown may reach over things; its trunk's place is what's kept clear: a third of its spread)
                if (!Place(go, Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0.03f, 1f, 0.33f)) Object.DestroyImmediate(go);
            }
            for (int i = 0; i < 26; i++)
            {
                float a = i * 2.39996f + 2.6f, r = 10f + 46f * Mathf.Sqrt((i + 0.5f) / 26f);
                float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                if (FreeSpot(ref x, ref z, 1.2f, 1f)) KelpBed(x, z, 5 + i % 4, i);
            }
            for (int i = 0; i < 16; i++)
            {
                float a = i * 2.39996f + 0.4f, r = 7f + 48f * Mathf.Sqrt((i + 0.5f) / 16f);
                float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                if (!FreeSpot(ref x, ref z, 1.4f, 0.5f)) continue;
                for (int k = 0; k < 5; k++)
                {
                    float px = x + Mathf.Cos(k * 2.4f) * (0.4f + k * 0.25f), pz = z + Mathf.Sin(k * 2.4f) * (0.4f + k * 0.25f);
                    SkyProp("Pickable_Mushroom_Magecap", new Vector3(px, SeabedAt(px, pz) - 0.05f, pz), new Vector3(0f, k * 70f, 0f));
                }
            }
            // and big rocks on the slopes all round (past the floor that's walked: no place to keep)
            for (int i = 0; i < 40; i++)
            {
                float a = i * Mathf.PI * 2f / 40f + 0.05f * SNoise(i, 3f), r = 70f + (i % 3) * 7f;
                SeaRock(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 10f + (i % 4) * 3f, i + 100, false);
            }
            SeaDrownedHere();
            Plugin.Log.LogInfo("Ægir's hall: " + (built - before) + " things on the sea floor");
        }

        // ---- places on the floor ----

        // (x, z, and how far it reaches) of each thing set down so far
        static readonly List<Vector3> taken = new List<Vector3>();

        // The nearest spot to (x, z), spiralling out, where something reaching r is clear of the path, the hall's
        // ground, the slope, and everything set down so far (with room between); taken for it, if found.
        // (no further from it than reach, if given: what belongs by something stays by it; well off the path,
        // clear of its glowing stones: 2.1.47 had a rock up against one, the user had it out)
        static bool FreeSpot(ref float x, ref float z, float r, float room, float reach = float.MaxValue)
        {
            for (int k = 0; k < 80; k++)
            {
                float a = k * 2.39996f, d = k == 0 ? 0f : 2f * Mathf.Sqrt(k) + r * 0.2f * Mathf.Sqrt(k);
                if (d > reach) break;
                float cx = x + Mathf.Cos(a) * d, cz = z + Mathf.Sin(a) * d;
                if (FromPath(cx, cz) < r + 4.5f || FromPad(cx, cz) < r + 2f || Mathf.Sqrt(cx * cx + cz * cz) > SeabedFlat - r - 2f) continue;
                bool clear = true;
                foreach (Vector3 t in taken)
                    if (new Vector2(cx - t.x, cz - t.y).magnitude < r + t.z + room) { clear = false; break; }
                if (!clear) continue;
                x = cx;
                z = cz;
                taken.Add(new Vector3(cx, cz, r));
                return true;
            }
            Plugin.Debug("Ægir's hall: no room for something " + r.ToString("F1") + " m across near " + x.ToString("F0") + ", " + z.ToString("F0"));
            return false;
        }

        // Down on the sand at (x, z): its foot at the lowest ground under its footprint, sunk by part of its height.
        static void Seat(GameObject go, float x, float z, float sink)
        {
            Bounds b = SkyBounds(go);
            float hx = b.extents.x * 0.8f, hz = b.extents.z * 0.8f, low = SeabedAt(x, z);
            for (int i = -1; i <= 1; i++)
                for (int j = -1; j <= 1; j++)
                    low = Mathf.Min(low, SeabedAt(x + i * hx, z + j * hz));
            Move(go, b, new Vector3(x, low - b.size.y * sink, z), false);
        }

        // A thing already made, given the nearest free place to (x, z) by its own size (or part of it) and set down.
        static bool Place(GameObject go, float x, float z, float sink, float room, float reachPart = 1f)
        {
            if (go == null) return false;
            Bounds b = SkyBounds(go);
            float r = Mathf.Max(b.extents.x, b.extents.z) * reachPart;
            if (!FreeSpot(ref x, ref z, r, room)) return false;
            Seat(go, x, z, sink);
            return true;
        }

        static void SeaRock(float x, float z, float size, int i, bool keepClear)
        {
            if (!keepClear && (FromPath(x, z) < size * 0.6f + 3f || FromPad(x, z) < size * 0.5f + 3f)) return;
            GameObject go = Copy(new[] { SeaRocks[i % SeaRocks.Length] }, new Vector3(SNoise(i, 1f) * 10f, i * 67f, SNoise(i, 2f) * 10f), size, true);
            if (go == null) return;
            // well down in the sand (2.1.42's sat on it, half their undersides showing, the user showed)
            if (keepClear)
            {
                if (!Place(go, x, z, 0.45f, 1f)) { Object.DestroyImmediate(go); return; }
                // no rocks by the path at all: one that lands near it goes, not elsewhere (2.1.47-2.1.48 kept moving a
                // rock the user wanted gone, by the path's right side; and one by the way up)
                Bounds b = SkyBounds(go);
                if (FromPath(b.center.x, b.center.z) < 9f)
                {
                    Plugin.Debug("Ægir's hall: a rock by the path left out, at " + b.center.x.ToString("F0") + ", " + b.center.z.ToString("F0"));
                    taken.RemoveAt(taken.Count - 1);
                    Object.DestroyImmediate(go);
                }
            }
            else Seat(go, x, z, 0.45f);
        }

        // A great beast's bones, sunk a little into the sand.
        static void SeaBones(string name, float x, float z, float yaw, string act)
        {
            GameObject go = SkyProp(name, Vector3.zero, new Vector3(0f, yaw, 0f));
            if (go == null) return;
            if (!Place(go, x, z, 0.08f, 2f)) { Object.DestroyImmediate(go); Plugin.Debug("Ægir's hall: " + name + " left out, no room"); return; }
            Plugin.Debug("Ægir's hall: " + name + " " + SkyBounds(go).size.ToString("F1") + " at " + SkyBounds(go).center.ToString("F0"));
            DrownedNear(SkyBounds(go), act); // (one of the drowned by them: AegirSeabedLore)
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
            List<Color> shade = new List<Color>();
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
                        // (its two faces a little apart in light, as if lit from one side)
                        Color lit = side == 0 ? Color.white : new Color(0.72f, 0.72f, 0.72f, 1f);
                        shade.Add(lit); shade.Add(lit);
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
            mesh.SetColors(shade);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            if (kelpMaterial == null)
            {
                // Its own colours, as they are (2.1.43-2.1.44's Unity Standard took none of this place's light and
                // stood black; 2.1.45's borrowed wooden piece's shader cut its blades away below as a worn piece's,
                // leaving shards in the air, the user showed): olive dark at the foot, lighter up to the tip, faded
                // into the murk with distance by KelpSway, as the fog does everything else. Drawn after the murk all
                // round (which would cover it) and after everything solid (which hides it where in front).
                kelpMaterial = new Material(ValhallaClouds.Find("Sprites/Default"));
                Texture2D tex = new Texture2D(2, 64, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                for (int y = 0; y < 64; y++)
                {
                    float h = y / 63f;
                    Color c = Color.Lerp(new Color(0.05f, 0.1f, 0.05f), new Color(0.2f, 0.3f, 0.12f), Mathf.Pow(h, 0.8f));
                    tex.SetPixel(0, y, c); tex.SetPixel(1, y, c);
                }
                tex.Apply();
                kelpMaterial.mainTexture = tex;
                // (drawn among the drowned, each in order of how far it is, so one behind a bed is hidden by it:
                // 2.1.50-2.1.51 drew them over it, the user showed)
                kelpMaterial.renderQueue = SeaDrowned.Queue;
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

        // A wreck, leaning a little, set down in its own place; where it lies (x, z, its reach) given back.
        static bool SeaWreck(string name, float x, float z, float yaw, out Vector3 at)
        {
            at = Vector3.zero;
            GameObject go = SkyProp(name, Vector3.zero, new Vector3(4f, yaw, -6f));
            if (go == null) return false;
            if (!Place(go, x, z, 0.12f, 2f)) { Object.DestroyImmediate(go); Plugin.Debug("Ægir's hall: " + name + " left out, no room"); return false; }
            Bounds b = SkyBounds(go);
            at = new Vector3(b.center.x, b.center.z, Mathf.Max(b.extents.x, b.extents.z));
            Plugin.Debug("Ægir's hall: " + name + " " + b.size.ToString("F1") + " at " + at.x.ToString("F0") + ", " + at.y.ToString("F0"));
            return true;
        }

        // The gold and silver a drowned one held, spilled on the sand right by them (2.1.46's lay about on their own,
        // far from anything: the user said put them by what makes sense of them); none if there's no room close by.
        // (2.1.47 looked for a free spot for them, counted the body itself as in the way, and found none within
        // reach by any wreck: no gold at all, the user saw. Now simply on the body's far side from its wreck.)
        static void SeaSpill(Vector3 by, Vector3 wreck, int count)
        {
            Vector2 away = new Vector2(by.x - wreck.x, by.y - wreck.y);
            away = away.sqrMagnitude > 0.01f ? away.normalized : new Vector2(-1f, 0f);
            float x = by.x + away.x * (by.z + 1.1f), z = by.y + away.y * (by.z + 1.1f);
            if (FromPath(x, z) < 3f || FromPad(x, z) < 2f) return;
            taken.Add(new Vector3(x, z, 1f));
            for (int i = 0; i < count; i++)
            {
                float a = i * 2.39996f, r = 0.95f * Mathf.Sqrt((i + 0.5f) / count);
                float px = x + Mathf.Cos(a) * r, pz = z + Mathf.Sin(a) * r;
                string name = Riches[i % Riches.Length];
                if (PrefabManager.Instance.GetPrefab(name) == null) continue;
                SkyProp(name, new Vector3(px, SeabedAt(px, pz), pz), new Vector3(0f, i * 47f, 0f));
            }
        }

        // One of the drowned, lying close by the wreck; where they lie (x, z, reach) given back.
        static bool SeaLaid(string name, Vector3 wreck, float yaw, out Vector3 at)
        {
            at = Vector3.zero;
            GameObject go = SkyProp(name, Vector3.zero, new Vector3(0f, yaw, 0f));
            if (go == null) return false;
            Bounds b = SkyBounds(go);
            float r = Mathf.Max(b.extents.x, b.extents.z), x = wreck.x - wreck.z - r - 0.6f, z = wreck.y;
            if (!FreeSpot(ref x, ref z, r, 0.2f, 5f)) { Object.DestroyImmediate(go); return false; }
            Seat(go, x, z, 0.02f);
            at = new Vector3(x, z, r);
            return true;
        }

        // Odds and ends of wrecks and the drowned strewn about the floor, here and there (2.1.46 had them by one
        // wreck each, where they made no sense, the user said: strew them).
        static void Strewn(string name, int count, System.Random dice)
        {
            for (int i = 0; i < count; i++)
            {
                float a = (float)dice.NextDouble() * Mathf.PI * 2f, r = 12f + 44f * Mathf.Sqrt((float)dice.NextDouble());
                GameObject go = SkyProp(name, Vector3.zero, new Vector3(0f, (float)dice.NextDouble() * 360f, 0f));
                if (go != null && !Place(go, Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0.05f, 3f)) Object.DestroyImmediate(go);
            }
        }

        // Fish in shoals about the path, the hall and a wreck; two sea serpents and two bone-mawed ones going
        // round the whole floor, further out and higher, half lost in the murk.
        static void SeaLife()
        {
            string[] kinds = { "Fish1", "Fish2", "Fish3", "Fish5", "Fish6", "Fish8" };
            // (none by the hall: 2.1.57's shoal went round its pad, through where its walls are now, and 2.1.58's
            // inside it the user didn't want: none in it, none coming into it. That shoal swims west of the path now.)
            Vector2[] shoals = { new Vector2(0f, -12f), new Vector2(-34f, 22f), new Vector2(-26f, -12f), new Vector2(24f, 2f) };
            for (int i = 0; i < 14; i++)
            {
                Vector2 c = shoals[i % shoals.Length];
                float reach = 7f + (i % 3) * 2f;
                // (a fish's body swings quick and small)
                Swimmer(kinds[i % kinds.Length], null, 2f, reach, reach * 0.8f, 4.5f + (i * 1.1f) % 4f, (0.07f + (i % 4) * 0.02f) * (i % 2 == 0 ? 1f : -1f), i * 0.9f, 0.5f, 0.6f, 9f, c, 3.5f, 3.6f, 1f, true);
            }
            // The Heart given back (the user's, 2026-11-27): the sea alive again, twice the fish, about the wrecks and
            // Rán's net too, every other one gold (SeaGiven: only then). Still none by the hall.
            Vector2[] givenShoals = { new Vector2(-24f, -8f), new Vector2(20f, -22f), new Vector2(34f, 12f), new Vector2(-18f, 8f), new Vector2(-8f, -24f), new Vector2(12f, -6f) };
            HafgufaLooks.Palette goldFish = new HafgufaLooks.Palette
            {
                who = "IoV_HallFishGold", dark = new Color(0.22f, 0.12f, 0.02f), mid = new Color(0.82f, 0.56f, 0.12f), pale = new Color(1f, 0.88f, 0.5f),
                glow = new Color(1f, 0.8f, 0.35f), gloss = 0.7f, low = 0.05f, high = 0.98f, smooth = false, glowParts = false, keepLight = true, brightness = 1.15f, saturation = 1.3f,
            };
            for (int i = 0; i < 14; i++)
            {
                Vector2 c = givenShoals[i % givenShoals.Length];
                float reach = 6f + (i % 3) * 2f;
                SeaGiven.Mark(Swimmer(kinds[(i + 2) % kinds.Length], i % 2 == 0 ? goldFish : null, 2f, reach, reach * 0.8f, 3.5f + (i * 1.3f) % 4f,
                    (0.07f + (i % 4) * 0.02f) * (i % 2 == 0 ? -1f : 1f), i * 1.3f + 0.4f, 0.5f, 0.6f, 9f, c, 3.5f, 3.6f, 1f, true));
            }
            // (the great ones over the level floor, short of the rim's slope and its big rocks; slow, long swings)
            // (those whose round went over the longhouse's north end kept further out, clear of its roof: 2.1.58.
            // A body is 30-35 m long and stiff, lying along its way, so at a corner it reaches far past the round:
            // each round either goes all about the hall or stays wholly in front of it, at least 5 m clear even so.
            // The rust one's went straight over the stave hall and the user saw it through the roof, 2.1.67: it
            // goes over the stones and the path now, 8 m short of the hall's front.)
            Swimmer("Serpent", null, 1f, 45f, 56f, 14f, 0.014f, 0f, 0.6f, 3f, 5f, Vector2.zero, 4f, 0.7f);
            Swimmer("Serpent", new HafgufaLooks.Palette { who = "IoV_HallSerpentRust", dark = new Color(0.05f, 0.02f, 0.015f), mid = new Color(0.32f, 0.12f, 0.06f),
                pale = new Color(0.85f, 0.58f, 0.36f), glow = new Color(1f, 0.55f, 0.25f), gloss = 0.5f, glowParts = false }, 1f, 40f, 28f, 18f, -0.018f, 2.2f, 0.6f, 3f, 5f, new Vector2(0f, -20f), 4f, 0.75f);
            Swimmer("BonemawSerpent", null, 0.9f, 52f, 56f, 13f, -0.02f, 1.1f, 0.6f, 3f, 3f, Vector2.zero, 3f, 0.5f, 6f); // (quicker, their swimming played as quick: slow, they stood tossing their heads)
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
            mesh.bounds = new Bounds(mesh.bounds.center, mesh.bounds.size + new Vector3(3f, 0f, 3f));
        }

        void Update()
        {
            if (mesh == null || sway == null || sway.Length != rest.Length) return;
            Camera cam = Utils.GetMainCamera();
            if (cam == null) return;
            float far = Vector3.Distance(cam.transform.position, transform.position);
            // (into the murk with distance: its colours drawn as they are take no fog, so it's given here, near
            // enough as the game's own does it: the weed's colour towards the fog's)
            if (look == null) { look = new MaterialPropertyBlock(); drawn = GetComponent<Renderer>(); }
            float density = RenderSettings.fog && RenderSettings.fogDensity > 0f ? RenderSettings.fogDensity : 0.022f;
            float fogged = 1f - Mathf.Exp(-density * far);
            Color toward = new Color(SeaGlass.FogColour.r / 0.13f, SeaGlass.FogColour.g / 0.2f, SeaGlass.FogColour.b / 0.09f, 1f);
            if (drawn != null) { look.SetColor("_Color", Color.Lerp(Color.white, toward, fogged)); drawn.SetPropertyBlock(look); }
            if (far > 70f) return;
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

    // The water itself with the weather (2.1.47: fog alone showed too little, the user said): how thick the motes
    // drift and what colour, how strong the light from above. Eased from one to the next over half a minute.
    class SeaMood : MonoBehaviour
    {
        internal const string Warmed = "IoV_SeabedLight"; // (the floor's great soft lights: warmed once the Heart is given)
        ParticleSystem motes;
        float rate = 36f, size = 1f, shafts = 1f, baseSize = -1f, gold;
        Color colour = new Color(0.55f, 0.9f, 0.85f, 0.6f);
        readonly List<Light> warmed = new List<Light>();
        readonly List<Color> cold = new List<Color>();
        float nextGiven;

        void Start()
        {
            foreach (ParticleSystem p in GetComponentsInChildren<ParticleSystem>(true)) if (p.name == "IoV_SeaMotes") { motes = p; break; }
            if (motes != null) baseSize = motes.main.startSizeMultiplier;
            foreach (Light l in GetComponentsInChildren<Light>(true)) if (l.name == Warmed) { warmed.Add(l); cold.Add(l.color); }
            given.AddRange(GetComponentsInChildren<SeaGiven>(true));
            Given(RanPrice.Gave);
        }

        readonly List<SeaGiven> given = new List<SeaGiven>();
        bool givenOn;

        void Given(bool on)
        {
            givenOn = on;
            foreach (SeaGiven part in given) if (part != null && part.gameObject.activeSelf != on) part.gameObject.SetActive(on);
        }

        void Update()
        {
            if (!AegirHallHere.Here) return;
            // what's there only once the Heart is given back (SeaGiven: more shafts, more fish), looked at now and then
            if (Time.time >= nextGiven) { nextGiven = Time.time + 1f; if (RanPrice.Gave != givenOn) Given(RanPrice.Gave); }
            string w = AegirHallWeather.Now();
            float wantRate = 36f, wantSize = 1f, wantShafts = 1f, wantGold = 0f;
            Color wantColour = new Color(0.55f, 0.9f, 0.85f, 0.6f);
            if (w == AegirHallWeather.Murk) { wantRate = 170f; wantSize = 1.7f; wantShafts = 0.3f; wantColour = new Color(0.55f, 0.55f, 0.42f, 0.75f); } // (silt)
            else if (w == AegirHallWeather.Clear) { wantRate = 12f; wantSize = 0.8f; wantShafts = 1.7f; wantColour = new Color(0.7f, 0.95f, 1f, 0.4f); }
            else if (w == AegirHallWeather.Glow) { wantRate = 95f; wantSize = 1.6f; wantShafts = 0.12f; wantColour = new Color(0.3f, 0.95f, 1f, 1f); } // (glowing)
            else if (w == AegirHallWeather.Lit) { wantRate = 14f; wantSize = 0.8f; wantShafts = 2.2f; wantGold = 1f; wantColour = new Color(1f, 0.9f, 0.6f, 0.45f); } // (the light back: gold)
            float k = Mathf.Clamp01(Time.deltaTime / 6f);
            rate = Mathf.Lerp(rate, wantRate, k);
            size = Mathf.Lerp(size, wantSize, k);
            shafts = Mathf.Lerp(shafts, wantShafts, k);
            gold = Mathf.Lerp(gold, wantGold, k);
            colour = Color.Lerp(colour, wantColour, k);
            SeaGlass.ShaftsAt(shafts, Color.Lerp(SeaGlass.ShaftColour, SeaGlass.ShaftGold, gold));
            for (int i = 0; i < warmed.Count; i++) if (warmed[i] != null) warmed[i].color = Color.Lerp(cold[i], new Color(1f, 0.82f, 0.5f), gold);
            if (motes == null) return;
            ParticleSystem.EmissionModule em = motes.emission;
            em.rateOverTime = rate;
            ParticleSystem.MainModule main = motes.main;
            main.startColor = colour;
            if (baseSize > 0f) main.startSizeMultiplier = baseSize * size;
        }

        void OnDestroy() { SeaGlass.ShaftsAt(1f); }
    }

    // A part of the sea floor there only once the Heart is given back to Rán (the user's, 2026-11-27: the light
    // come back down to the sea, seen all about it): set down off, turned on and off by SeaMood.
    class SeaGiven : MonoBehaviour
    {
        internal static void Mark(GameObject go)
        {
            if (go == null) return;
            go.AddComponent<SeaGiven>();
            go.SetActive(false);
        }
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
