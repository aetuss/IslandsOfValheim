using UnityEngine;

namespace IslandsOfValheim
{
    // The lighthouse's own fire (2026-12-18; the user approved our own on 2026-12-17): soft warm flames in the brazier's
    // basket, a bright core, sparks rising and drifting, and a smoke column out of the roof's top that shows the lit
    // tower from afar by day. Our own soft pictures, drawn here (no low flipbook, no gradient map: the game's brazier
    // flames were a blocky pink and blue blob by night, the check of 2026-12-18). On IoV_Flames: only while it burns.
    // Farther off it does less (LighthouseFireLod): no sparks past 45 m, fewer flames past 45 m and none past 120 m,
    // where the far look's glowing windows are the light; the smoke stays.
    static class LighthouseFire
    {
        static Material flameMaterial, smokeMaterial;

        internal static void Make(Transform lit, Vector3 fireAt, Vector3 smokeAt)
        {
            Materials();
            GameObject fire = new GameObject("IoV_LighthouseFire");
            fire.transform.SetParent(lit, false);
            fire.transform.localPosition = fireAt;
            ParticleSystem flames = Flames(fire.transform, "IoV_Flames_Body", 60f, new Vector2(0.50f, 0.80f), new Vector2(0.20f, 0.36f), new Vector2(0.6f, 1.0f), 0.19f, false);
            ParticleSystem core = Flames(fire.transform, "IoV_Flames_Core", 36f, new Vector2(0.30f, 0.50f), new Vector2(0.13f, 0.22f), new Vector2(0.45f, 0.75f), 0.12f, true);
            ParticleSystem sparks = Sparks(fire.transform);
            GameObject smokeGo = new GameObject("IoV_LighthouseSmoke");
            smokeGo.transform.SetParent(lit, false);
            smokeGo.transform.localPosition = smokeAt;
            ParticleSystem smoke = Smoke(smokeGo.transform);
            GameObject haloGo = new GameObject("IoV_LighthouseHalo");
            haloGo.transform.SetParent(lit, false);
            haloGo.transform.localPosition = new Vector3(fireAt.x * 0.5f, IsletLighthouses.RoomMiddle - 0.2f, fireAt.z * 0.5f);
            ParticleSystem halo = Halo(haloGo.transform);
            LighthouseFireLod lod = fire.AddComponent<LighthouseFireLod>();
            lod.m_flames = flames;
            lod.m_core = core;
            lod.m_sparks = sparks;
            lod.m_smoke = smoke;
            lod.m_halo = halo.GetComponent<ParticleSystemRenderer>();
        }

        // The glow round the fire that shows it from afar, as the game's own fires have (their flare): one soft sprite,
        // still, wider than the lantern room, seen through its windows and round its edge; drawn only past 45 m, where
        // the flames themselves are too small to read (2026-12-18: from the sea at 60 m by night the lit tower was
        // dark).
        static ParticleSystem Halo(Transform parent)
        {
            ParticleSystem p = NewSystem(parent, "IoV_Halo", flameMaterial, 1);
            ParticleSystem.MainModule main = p.main;
            main.startLifetime = Mathf.Infinity;
            main.startSpeed = 0f;
            main.startSize = 4.2f;
            main.startColor = new Color(1f, 0.62f, 0.28f, 0.75f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            ParticleSystem.EmissionModule emission = p.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
            ParticleSystem.ShapeModule shape = p.shape;
            shape.enabled = false;
            p.GetComponent<ParticleSystemRenderer>().enabled = false; // (LighthouseFireLod shows it, past 45 m)
            return p;
        }

        // A sconce's torch flame: the same, small, always burning (not on IoV_Flames).
        internal static void Sconce(Transform at)
        {
            Materials();
            Flames(at, "IoV_SconceFlame", 22f, new Vector2(0.35f, 0.55f), new Vector2(0.07f, 0.13f), new Vector2(0.25f, 0.45f), 0.035f, false);
            Flames(at, "IoV_SconceCore", 14f, new Vector2(0.22f, 0.35f), new Vector2(0.05f, 0.09f), new Vector2(0.2f, 0.35f), 0.02f, true);
        }

        // ---- the systems ----

        static ParticleSystem NewSystem(Transform parent, string name, Material material, int max)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            ParticleSystem p = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = p.main;
            main.loop = true;
            main.playOnAwake = true;
            main.prewarm = true; // (already burning, its smoke already a column, when it comes into view or is lit)
            main.maxParticles = max;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.startColor = Color.white;
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortingFudge = 0f;
            return p;
        }

        static ParticleSystem Flames(Transform parent, string name, float rate, Vector2 life, Vector2 size, Vector2 speed, float radius, bool core)
        {
            ParticleSystem p = NewSystem(parent, name, flameMaterial, 90);
            ParticleSystem.MainModule main = p.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.gravityModifier = -0.04f;
            ParticleSystem.EmissionModule emission = p.emission;
            emission.rateOverTime = rate;
            ParticleSystem.ShapeModule shape = p.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = core ? 4f : 8f;
            shape.radius = radius;
            shape.rotation = new Vector3(-90f, 0f, 0f); // (its cone up)
            ParticleSystem.ColorOverLifetimeModule colour = p.colorOverLifetime;
            colour.enabled = true;
            Gradient g = new Gradient();
            if (core)
                g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.93f, 0.70f), 0f), new GradientColorKey(new Color(1f, 0.78f, 0.36f), 0.5f), new GradientColorKey(new Color(1f, 0.52f, 0.14f), 1f) },
                          new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.15f), new GradientAlphaKey(0.5f, 0.6f), new GradientAlphaKey(0f, 1f) });
            else
                g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.80f, 0.42f), 0f), new GradientColorKey(new Color(1f, 0.55f, 0.16f), 0.3f), new GradientColorKey(new Color(0.92f, 0.30f, 0.06f), 0.65f), new GradientColorKey(new Color(0.45f, 0.10f, 0.02f), 1f) },
                          new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.75f, 0.12f), new GradientAlphaKey(0.45f, 0.6f), new GradientAlphaKey(0f, 1f) });
            colour.color = g;
            ParticleSystem.SizeOverLifetimeModule grow = p.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.65f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.2f)));
            ParticleSystem.RotationOverLifetimeModule turn = p.rotationOverLifetime;
            turn.enabled = true;
            turn.z = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f);
            ParticleSystem.NoiseModule noise = p.noise;
            noise.enabled = true;
            noise.strength = core ? 0.15f : 0.28f;
            noise.frequency = 1.6f;
            noise.scrollSpeed = 1.2f;
            noise.quality = ParticleSystemNoiseQuality.Low;
            // (drawn out along their rise: tongues of flame, not a round glow, the tour's first look, 2026-12-18)
            ParticleSystemRenderer r = p.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.lengthScale = core ? 1.6f : 2.0f;
            r.velocityScale = 0.2f;
            r.cameraVelocityScale = 0f;
            return p;
        }

        static ParticleSystem Sparks(Transform parent)
        {
            ParticleSystem p = NewSystem(parent, "IoV_Sparks", flameMaterial, 40);
            ParticleSystem.MainModule main = p.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.05f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.1f, 2.4f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.12f;
            main.startColor = new Color(1f, 0.82f, 0.45f);
            ParticleSystem.EmissionModule emission = p.emission;
            emission.rateOverTime = 7f;
            ParticleSystem.ShapeModule shape = p.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 22f;
            shape.radius = 0.16f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            ParticleSystem.ColorOverLifetimeModule colour = p.colorOverLifetime;
            colour.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.9f, 0.6f), 0f), new GradientColorKey(new Color(1f, 0.45f, 0.08f), 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.5f), new GradientAlphaKey(0f, 1f) });
            colour.color = g;
            ParticleSystem.NoiseModule noise = p.noise;
            noise.enabled = true;
            noise.strength = 0.9f;
            noise.frequency = 1.8f;
            noise.quality = ParticleSystemNoiseQuality.Low;
            ParticleSystem.VelocityOverLifetimeModule drag = p.velocityOverLifetime;
            drag.enabled = true;
            drag.space = ParticleSystemSimulationSpace.World;
            drag.speedModifier = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.35f)));
            return p;
        }

        static ParticleSystem Smoke(Transform parent)
        {
            ParticleSystem p = NewSystem(parent, "IoV_SmokeColumn", smokeMaterial, 70);
            ParticleSystem.MainModule main = p.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 10f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.9f, 1.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.55f, 0.85f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.01f;
            main.startColor = new Color(0.34f, 0.32f, 0.31f);
            ParticleSystem.EmissionModule emission = p.emission;
            emission.rateOverTime = 3.6f; // (thicker: 2.6, pale, didn't show against the sky from the sea, the tour's first look)
            ParticleSystem.ShapeModule shape = p.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 6f;
            shape.radius = 0.15f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            ParticleSystem.ColorOverLifetimeModule colour = p.colorOverLifetime;
            colour.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(0.36f, 0.33f, 0.31f), 0f), new GradientColorKey(new Color(0.58f, 0.57f, 0.56f), 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.62f, 0.1f), new GradientAlphaKey(0.35f, 0.6f), new GradientAlphaKey(0f, 1f) });
            colour.color = g;
            ParticleSystem.SizeOverLifetimeModule grow = p.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(1f, 4.2f)));
            ParticleSystem.RotationOverLifetimeModule turn = p.rotationOverLifetime;
            turn.enabled = true;
            turn.z = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
            ParticleSystem.ForceOverLifetimeModule wind = p.forceOverLifetime; // (a little drift, as the game's smoke leans)
            wind.enabled = true;
            wind.space = ParticleSystemSimulationSpace.World;
            wind.x = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
            wind.z = new ParticleSystem.MinMaxCurve(0.01f, 0.04f);
            ParticleSystem.NoiseModule noise = p.noise;
            noise.enabled = true;
            noise.strength = 0.2f;
            noise.frequency = 0.35f;
            noise.quality = ParticleSystemNoiseQuality.Low;
            return p;
        }

        // ---- the materials: our own soft pictures on the game's particle shaders ----

        static void Materials()
        {
            if (flameMaterial != null) return;
            Shader additive = FindShader("Legacy Shaders/Particles/Additive", "Particles/Additive", "Mobile/Particles/Additive");
            Shader blended = FindShader("Legacy Shaders/Particles/Alpha Blended", "Particles/Alpha Blended", "Mobile/Particles/Alpha Blended");
            if (blended == null) blended = GameParticleShader();
            if (additive == null) additive = blended;
            flameMaterial = new Material(additive) { name = "IoV_LighthouseFlame" };
            flameMaterial.mainTexture = Soft(64, 1.6f, 0f, 1);
            if (flameMaterial.HasProperty("_TintColor")) flameMaterial.SetColor("_TintColor", additive == blended ? new Color(0.9f, 0.75f, 0.6f, 0.9f) : new Color(0.55f, 0.5f, 0.45f, 0.5f));
            smokeMaterial = new Material(blended) { name = "IoV_LighthouseSmoke" };
            smokeMaterial.mainTexture = Soft(128, 1.6f, 0.45f, 2);
            if (smokeMaterial.HasProperty("_TintColor")) smokeMaterial.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));
            Plugin.Debug("Lighthouse fire: flames on " + (additive != null ? additive.name : "none") + ", smoke on " + (blended != null ? blended.name : "none"));
        }

        static Shader FindShader(params string[] names)
        {
            foreach (string n in names)
            {
                Shader s = Shader.Find(n);
                if (s != null) return s;
            }
            return null;
        }

        // The shader of the game's own torch flare (Legacy Shaders/Particles/Alpha Blended), should Shader.Find not
        // reach it.
        static Shader GameParticleShader()
        {
            GameObject torch = Jotunn.Managers.PrefabManager.Instance.GetPrefab("piece_walltorch");
            if (torch == null) return null;
            foreach (ParticleSystemRenderer r in torch.GetComponentsInChildren<ParticleSystemRenderer>(true))
                if (r.sharedMaterial != null && r.sharedMaterial.shader.name.Contains("Alpha Blended")) return r.sharedMaterial.shader;
            return null;
        }

        // A soft round puff, white, its alpha falling off from the middle (power: how sharply); lumpy: how much value
        // noise breaks it up (smoke), at that many cells across.
        static Texture2D Soft(int n, float power, float lumpy, int cells)
        {
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, true);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Trilinear;
            System.Random rng = new System.Random(77 + n);
            int g = cells * 4 + 2;
            float[,] lattice = new float[g, g];
            for (int i = 0; i < g; i++) for (int j = 0; j < g; j++) lattice[i, j] = (float)rng.NextDouble();
            Color32[] px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - r), power);
                    if (lumpy > 0f)
                    {
                        float fx = (x + 0.5f) / n * (g - 2), fy = (y + 0.5f) / n * (g - 2);
                        int ix = (int)fx, iy = (int)fy;
                        float tx = Mathf.SmoothStep(0f, 1f, fx - ix), ty = Mathf.SmoothStep(0f, 1f, fy - iy);
                        float v = Mathf.Lerp(Mathf.Lerp(lattice[ix, iy], lattice[ix + 1, iy], tx), Mathf.Lerp(lattice[ix, iy + 1], lattice[ix + 1, iy + 1], tx), ty);
                        a *= Mathf.Lerp(1f, 0.35f + 0.9f * v, lumpy);
                    }
                    px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
                }
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }
    }

    // Less of the fire farther off (checked twice a second): the sparks only within 45 m, the flames thinned past 45 m
    // and gone past 120 m (the far look's glowing windows are its light there); the smoke column always.
    class LighthouseFireLod : MonoBehaviour
    {
        public ParticleSystem m_flames, m_core, m_sparks, m_smoke; // (public: a copy of the prefab carries them)
        public ParticleSystemRenderer m_halo;
        float next;
        int band = -1;

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + 0.5f;
            Camera cam = Utils.GetMainCamera();
            float d = cam != null ? Vector3.Distance(cam.transform.position, transform.position) : 0f;
            int now = d < 45f ? 0 : d < 120f ? 1 : 2;
            if (now == band) return;
            band = now;
            Rate(m_flames, now == 0 ? 60f : now == 1 ? 30f : 0f);
            Rate(m_core, now == 0 ? 36f : now == 1 ? 16f : 0f);
            Rate(m_sparks, now == 0 ? 7f : 0f);
            if (m_halo != null) m_halo.enabled = now > 0;
        }

        static void Rate(ParticleSystem p, float rate)
        {
            if (p == null) return;
            ParticleSystem.EmissionModule e = p.emission;
            e.rateOverTime = rate;
        }
    }
}
