using System.Collections.Generic;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace IslandsOfValheim
{
    // The old lighthouse (the islet rework, 2026-12-16): a round stone tower with a closed lantern room on top, our own
    // model (models/lighthouse.py). It is a beacon like the old brazier on its pillar (IsletBeacons): pay the land's
    // fuel at its door and it burns for good, for everyone, the same lit state in its ZDO, the same pins, fog and wave.
    // Lit, the brazier in its lantern room burns and the room glows through its windows; unlit, the windows are dark.
    //
    // One shape for every land: its stone, timber and roof are drawn with the game's own building materials, so a
    // land's lighthouse is a palette (Palette below), not a model. Only the Meadows' is made for now; the islets get it
    // when their rework does (until then only the development build places one, on its test islet).
    static class IsletLighthouses
    {
        internal const string Model = "lighthouse";

        // A land's look: for its stone, its timber (beams, posts, the gallery), its door and its roof, a game's piece
        // whose material draws it, and where on that material's picture our unwrapping goes (its texture's scale and
        // offset, x y scale, z w offset). The game's building pictures are atlases: the Meadows stone is only the lower
        // left of its picture, the rest blank (the first try tiled it all and the tower came out in white blocks,
        // 2026-12-16). Our model's stone is unwrapped in metres within windows of 3.75 x 2 m and its roof within 1.9 x 5 m
        // (models/lighthouse.py), so a palette maps those windows onto the part of its picture it uses, at the game's
        // own density (the game's piece measured by the lighthouse tour's probe). Its timber and door are plain metres,
        // the grain along u: Own keeps the piece's own scale (its planks as the game has them).
        internal class Look
        {
            internal string Piece;
            internal Vector4 Place;
            internal bool Own;
            internal Color Tint = Color.white; // (times the material's own colour)
            internal Look(string piece, Vector4 place) { Piece = piece; Place = place; }
            internal Look(string piece) { Piece = piece; Own = true; }
        }

        internal class Palette
        {
            internal Look Stone, Timber, Door, Roof;
        }

        static readonly Dictionary<string, Palette> palettes = new Dictionary<string, Palette>
        {
            // the grey stone of the game's stone walls (5.3 m to its picture, its lower left 0.72 x 0.39); the pole's
            // planks, the wooden door's; the dark wood's picture, its dark half, for the shingles (5.1 m to it)
            { "Meadows", new Palette {
                Stone = new Look("stone_wall_4x2", new Vector4(1f / 5.3f, 1f / 5.3f, 0.004f, 0.012f)),
                Timber = new Look("wood_pole2"),
                Door = new Look("wood_door") { Tint = new Color(0.72f, 0.64f, 0.56f) }, // (the plain door too orange and clean beside the stone, Fable's review)
                Roof = new Look("darkwood_roof", new Vector4(1f / 5.08f, 1f / 5.08f, 0.02f, 0f)) } },
        };

        // The lantern room's measures in the prefab's space (y up, the door at +z): from models/lighthouse.py.
        internal const float BowlTop = 8.42f, FlamesY = 8.62f, RoomMiddle = 9.15f, EaveY = 10.09f, ApexY = 12.05f;

        internal static string Name(IsletTier tier) { return "IoV_Lighthouse_" + tier.Name; }

        internal static bool Has(IsletTier tier) { return tier != null && palettes.ContainsKey(tier.Name); }

        internal static void Register()
        {
            foreach (IsletTier tier in IsletTier.All)
            {
                Palette palette;
                if (!palettes.TryGetValue(tier.Name, out palette)) continue;
                // (whatever goes wrong, the rest of the mod still loads; this land has no lighthouse)
                try { Make(tier, palette); }
                catch (System.Exception e) { Plugin.Log.LogWarning("The " + tier.Name + " lighthouse couldn't be made: " + e.Message); }
            }
        }

        static void Make(IsletTier tier, Palette palette)
        {
            GameObject model = Models.Placed(Model);
            if (model == null) { Plugin.Log.LogWarning("No lighthouse model in the bundle: no lighthouses"); return; }
            GameObject go = PrefabManager.Instance.CreateEmptyPrefab(Name(tier), true);
            Object.DestroyImmediate(go.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(go.GetComponent<MeshFilter>());
            Object.DestroyImmediate(go.GetComponent<Collider>());
            ZNetView view = go.GetComponent<ZNetView>();
            view.m_persistent = true;
            view.m_distant = true; // (seen from afar, like the trees: islets load from afar since 2.4.0)
            int solid = LayerMask.NameToLayer("static_solid");
            go.layer = solid;

            GameObject made = Object.Instantiate(model, go.transform, false);
            made.name = "IoV_Model_" + Model;
            Stand(go.transform, made.transform);
            foreach (Transform t in made.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = solid;

            // the lit things together, on only while it burns (IsletBeacon turns IoV_Flames on and off)
            GameObject lit = new GameObject(IsletBeacons.FlamesName);
            lit.transform.SetParent(go.transform, false);
            lit.SetActive(false);

            Dictionary<string, Models.Look> looks = Models.LooksOf(Model);
            Material glow = GlowMaterial();
            List<Renderer> near = new List<Renderer>(), far = new List<Renderer>(), glowing = new List<Renderer>();
            foreach (MeshRenderer r in made.GetComponentsInChildren<MeshRenderer>(true))
            {
                string part = r.gameObject.name;
                bool isFar = part.StartsWith("Far");
                string role = isFar ? part.Substring(3) : part;
                Material m = role == "Glow" ? glow : MaterialFor(role, palette, looks, part);
                r.sharedMaterial = m;
                r.shadowCastingMode = role == "Glow" || role == "Soot" ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
                if (role == "Glow")
                {
                    r.transform.SetParent(lit.transform, true);
                    glowing.Add(r);
                }
                (isFar ? far : near).Add(r);
            }
            // near, then a few hundred triangles out to about 3 km (a light on the sea at night)
            LODGroup lod = go.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(0.08f, near.ToArray()), new LOD(0.003f, far.ToArray()) });
            lod.RecalculateBounds();

            Fire(lit.transform);
            lit.AddComponent<LighthouseFlicker>().renderers = glowing.ToArray();

            Solid(go, solid);
            Door(go);
            go.AddComponent<IsletBeacon>();
            PrefabManager.Instance.AddPrefab(new CustomPrefab(go, false));
            Plugin.Log.LogInfo("Lighthouse " + go.name + ": " + near.Count + " near parts, " + far.Count + " far, " + glowing.Count + " glowing");
        }

        // The model stood up: its foot's middle at the prefab's origin (the ground; its foundation goes 0.6 m under it),
        // turned so its door faces +z (whatever the axes the bundle brought it in).
        static void Stand(Transform root, Transform made)
        {
            Bounds all, door;
            if (!Models.PartBounds(root, made, "FarStone", out all)) return;
            made.localPosition -= new Vector3(all.center.x, all.min.y + 0.6f, all.center.z);
            if (Models.PartBounds(root, made, "Door", out door))
            {
                float angle = Mathf.Atan2(door.center.x, door.center.z) * Mathf.Rad2Deg; // the door's way, from +z
                made.RotateAround(root.position, Vector3.up, -angle);
            }
            Models.PartBounds(root, made, "FarStone", out all);
            Models.PartBounds(root, made, "Door", out door);
            Plugin.Debug("Lighthouse stood: the tower " + all.min.ToString("F2") + ".." + all.max.ToString("F2") + ", its door at " + door.center.ToString("F2"));
        }

        // ---- materials ----

        static readonly Dictionary<string, Material> borrowed = new Dictionary<string, Material>();

        // A part's material: the land's building material for stone, timber, door and roof (a copy, its picture's scale
        // set to our unwrapping), else our own plain colour on the game's Standard shader. The plain one too if the
        // game's piece isn't there.
        static Material MaterialFor(string role, Palette palette, Dictionary<string, Models.Look> looks, string part)
        {
            Look source = null;
            switch (role)
            {
                case "Stone": source = palette.Stone; break;
                case "Timber": source = palette.Timber; break;
                case "Door": source = palette.Door; break;
                case "Roof": source = palette.Roof; break;
            }
            Material m = source != null ? Borrow(source, role) : null;
            if (m != null) return m;
            string key = "plain_" + role;
            if (borrowed.TryGetValue(key, out m)) return m;
            Models.Look look;
            if (!looks.TryGetValue(part, out look) && !looks.TryGetValue(role, out look)) { look.Colour = new Color(0.5f, 0.5f, 0.5f); look.Gloss = 0.1f; }
            m = Models.PlainMaterial("IoV_Lighthouse_" + role, look);
            borrowed[key] = m;
            return m;
        }

        static Material Borrow(Look look, string role)
        {
            string key = look.Piece + "/" + role;
            Material m;
            if (borrowed.TryGetValue(key, out m)) return m;
            GameObject piece = PrefabManager.Instance.GetPrefab(look.Piece);
            Material from = null;
            // (its own look: not the snow some pieces carry for the cold lands, nor anything without a picture)
            if (piece != null)
                foreach (MeshRenderer r in piece.GetComponentsInChildren<MeshRenderer>(true))
                    if (r.sharedMaterial != null && r.sharedMaterial.mainTexture != null && !r.name.ToLowerInvariant().Contains("snow")) { from = r.sharedMaterial; break; }
            if (from == null) { Plugin.Log.LogWarning("Lighthouse: no material on " + look.Piece + " for its " + role.ToLowerInvariant() + "; a plain one"); borrowed[key] = null; return null; }
            m = new Material(from);
            m.name = "IoV_Lighthouse_" + role + "_" + from.name;
            if (!look.Own)
            {
                m.mainTextureScale = new Vector2(look.Place.x, look.Place.y);
                m.mainTextureOffset = new Vector2(look.Place.z, look.Place.w);
            }
            if (m.HasProperty("_Color")) m.SetColor("_Color", m.GetColor("_Color") * look.Tint);
            borrowed[key] = m;
            Plugin.Debug("Lighthouse " + role + ": " + from.name + " (" + from.shader.name + ") from " + look.Piece + ", its picture at " + m.GetVector("_MainTex_ST").ToString("F3"));
            return m;
        }

        // The lit room's inside: warm light, brightest low down by the fire and fading up to the ceiling (its v runs up
        // the room). Its colour LighthouseFlicker sets each frame.
        static Material glowMaterial;
        static Material GlowMaterial()
        {
            if (glowMaterial != null) return glowMaterial;
            Texture2D ramp = new Texture2D(2, 32, TextureFormat.RGBA32, false);
            ramp.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < 32; y++)
            {
                // (v 0 the room's floor, 0.25 the bowl, 0.88 the head beam: full by the fire, a quarter up at the beam and
                // redder, so the windows aren't an even cream card, Fable's review)
                float t = y / 31f;
                float k = Mathf.Lerp(1f, 0.22f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.9f, t)));
                Color c = new Color(k, k * Mathf.Lerp(1f, 0.7f, t), k * Mathf.Lerp(1f, 0.55f, t));
                ramp.SetPixel(0, y, c);
                ramp.SetPixel(1, y, c);
            }
            ramp.Apply(false, true);
            Models.Look look = new Models.Look { Colour = new Color(0.35f, 0.22f, 0.12f), Gloss = 0.05f, Glow = LighthouseFlicker.Warm };
            glowMaterial = Models.PlainMaterial("IoV_Lighthouse_Glow", look);
            if (glowMaterial.HasProperty("_EmissionMap")) glowMaterial.SetTexture("_EmissionMap", ramp);
            glowMaterial.EnableKeyword("_EMISSION");
            glowMaterial.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            return glowMaterial;
        }

        // ---- fire, solidity, the door ----

        // The game's brazier flames on the bowl, and a light to carry its glow over the gallery and the roof (no shadows;
        // the game's light-lod dims it with distance, as its fires'). Lit from inside: the windows show it.
        static void Fire(Transform lit)
        {
            // the game's brazier's: its glowing coals, its flames and their flare (the soft glow round a fire that
            // shows it from afar: bigger here, a lighthouse's), and its crackle
            GameObject brazier = PrefabManager.Instance.GetPrefab("piece_brazierfloor01");
            Fireplace fire = brazier != null ? brazier.GetComponent<Fireplace>() : null;
            Transform high = fire != null && fire.m_enabledObjectHigh != null ? fire.m_enabledObjectHigh.transform : null;
            Part(fire != null ? fire.m_enabledObject : null, lit, "IoV_LighthouseCoals", BowlTop);
            GameObject flames = Part(high != null && high.Find("fx_Brazier_flames") != null ? high.Find("fx_Brazier_flames").gameObject : null, lit, "IoV_LighthouseFlames", FlamesY); // (up over the bowl's rim, to show over the sill)
            Part(high != null && high.Find("sfx_fire_loop") != null ? high.Find("sfx_fire_loop").gameObject : null, lit, "IoV_LighthouseCrackle", BowlTop + 0.6f);
            if (flames != null)
                foreach (ParticleSystem p in flames.GetComponentsInChildren<ParticleSystem>(true))
                {
                    ParticleSystem.MainModule main = p.main;
                    if (p.name == "flare") p.gameObject.SetActive(false); // (its soft flare stood above the roof as a pink puff, the tour saw; LighthouseHalo is the light seen from afar)
                    // (the brazier's flames rise some 3 m: here they'd go out through the roof as smoke, the tour saw)
                    else main.startLifetimeMultiplier *= FlameLife;
                }
            if (flames == null) Plugin.Log.LogWarning("Lighthouse: no brazier flames found; its lantern room only glows");
            Halo(lit, flames);
            GameObject glow = new GameObject("IoV_LighthouseGlow");
            glow.transform.SetParent(lit, false);
            glow.transform.localPosition = new Vector3(0f, RoomMiddle, 0f);
            Light light = glow.AddComponent<Light>();
            light.type = LightType.Point;
            // (mid-window, wide: the soffit, the rafter ends and the rail catch its orange, so it reads lit from the ground,
            // Fable's review)
            light.range = 22f;
            light.intensity = 2.2f;
            light.color = new Color(1f, 0.55f, 0.25f);
            light.shadows = LightShadows.None;
            LightLod lod = glow.AddComponent<LightLod>();
            lod.m_lightDistance = 120f;
            lod.m_shadowLod = false;
            LightFlicker flicker = glow.AddComponent<LightFlicker>();
            flicker.m_flickerIntensity = 0.12f;
            flicker.m_flickerSpeed = 6f;
            flicker.m_movement = 0.05f;
        }

        // How long the lantern room's flames live, of the brazier's (so they stay in the room).
        internal static float FlameLife = 0.8f;

        // The light seen from the sea: a soft warm glow drawn over the lantern room, facing the camera, that grows
        // with distance so it stays a point of light far out, and shows only at dusk and night (LighthouseHalo).
        static void Halo(Transform lit, GameObject flames)
        {
            Shader additive = null;
            if (flames != null)
                foreach (ParticleSystemRenderer r in flames.GetComponentsInChildren<ParticleSystemRenderer>(true))
                    if (r.sharedMaterial != null && r.sharedMaterial.shader.name.Contains("Additive")) additive = r.sharedMaterial.shader;
            if (additive == null)
            {
                GameObject brazier = PrefabManager.Instance.GetPrefab("piece_brazierfloor01");
                if (brazier != null)
                    foreach (ParticleSystemRenderer r in brazier.GetComponentsInChildren<ParticleSystemRenderer>(true))
                        if (r.sharedMaterial != null && r.sharedMaterial.shader.name.Contains("Additive")) { additive = r.sharedMaterial.shader; break; }
            }
            if (additive == null) { Plugin.Log.LogWarning("Lighthouse: no additive shader of the game's: no glow seen from afar"); return; }
            const int n = 64;
            Texture2D spot = new Texture2D(n, n, TextureFormat.RGBA32, false);
            spot.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float k = Mathf.Clamp01(1f - r);
                    k = k * k * (0.35f + 0.65f * k * k); // (a bright core, a soft wide edge)
                    spot.SetPixel(x, y, new Color(k, k * 0.72f, k * 0.42f, k));
                }
            spot.Apply(false, true);
            Material m = new Material(additive);
            m.name = "IoV_LighthouseHalo";
            m.mainTexture = spot;
            if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));
            Mesh quad = new Mesh();
            quad.name = "IoV_LighthouseHalo";
            quad.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) };
            quad.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
            quad.colors = new[] { Color.white, Color.white, Color.white, Color.white }; // (the game's particle shaders take their colour from the vertices: without, nothing showed, the tour saw)
            quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            quad.RecalculateBounds();
            quad.bounds = new Bounds(Vector3.zero, Vector3.one * 60f); // (never culled for its small mesh: it's moved and sized each frame)
            GameObject halo = new GameObject("IoV_LighthouseHalo");
            halo.transform.SetParent(lit, false);
            halo.transform.localPosition = new Vector3(0f, RoomMiddle, 0f);
            GameObject disc = new GameObject("IoV_LighthouseHaloDisc");
            disc.transform.SetParent(halo.transform, false);
            disc.AddComponent<MeshFilter>().sharedMesh = quad;
            MeshRenderer drawn = disc.AddComponent<MeshRenderer>();
            drawn.sharedMaterial = m;
            drawn.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            drawn.receiveShadows = false;
            // and the game's own flare, the glow its fires show from afar, a metre big here (the halo scales it)
            Transform flare = null;
            if (flames != null)
                foreach (Transform t in flames.GetComponentsInChildren<Transform>(true)) if (t.name == "flare") flare = t;
            if (flare != null)
            {
                GameObject copy = Object.Instantiate(flare.gameObject, halo.transform, false);
                copy.name = "IoV_LighthouseHaloFlare";
                copy.SetActive(true);
                copy.transform.localPosition = Vector3.zero;
                ParticleSystem p = copy.GetComponent<ParticleSystem>();
                if (p != null)
                {
                    ParticleSystem.MainModule main = p.main;
                    main.startSize = new ParticleSystem.MinMaxCurve(1f);
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                }
            }            halo.AddComponent<LighthouseHalo>();
        }

        // A copy of a part of the game's fire, at that height in the lantern room, on.
        static GameObject Part(GameObject from, Transform lit, string name, float y)
        {
            if (from == null) return null;
            GameObject part = Object.Instantiate(from, lit, false);
            part.name = name;
            part.SetActive(true);
            part.transform.localPosition = new Vector3(0f, y, 0f);
            part.transform.localRotation = Quaternion.identity;
            foreach (Light l in part.GetComponentsInChildren<Light>(true)) l.shadows = LightShadows.None;
            return part;
        }

        // What you bump into: the tower's rough shape as one mesh of its own (our model's meshes can't be read for
        // colliding), and the steps; from models/lighthouse.py's measures (y up, the door at +z).
        static void Solid(GameObject go, int layer)
        {
            List<Vector3> v = new List<Vector3>();
            List<int> t = new List<int>();
            Prism(v, t, 2.36f, 2.36f, -0.6f, 0.55f);  // the plinth
            Prism(v, t, 1.90f, 1.56f, 0.55f, 7.1f);   // the tower
            Prism(v, t, 1.70f, 1.70f, 7.1f, 7.7f);    // the corbels' course
            Prism(v, t, 2.24f, 2.24f, 7.7f, 7.88f);   // the gallery
            Prism(v, t, 1.42f, 1.42f, 7.88f, EaveY);  // the lantern room
            Prism(v, t, 1.84f, 0.05f, EaveY, ApexY);  // the roof
            Mesh mesh = new Mesh();
            mesh.name = "IoV_LighthouseSolid";
            mesh.SetVertices(v);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            GameObject solid = new GameObject("IoV_LighthouseSolid");
            solid.layer = layer;
            solid.transform.SetParent(go.transform, false);
            solid.AddComponent<MeshCollider>().sharedMesh = mesh;
            // the steps up to the door
            BoxCollider steps = solid.AddComponent<BoxCollider>();
            steps.center = new Vector3(0f, -0.1f, 2.36f + 0.39f);
            steps.size = new Vector3(1.6f, 1.0f, 0.8f);
        }

        // A closed prism of 12 sides round the up axis, from radius r0 at y0 to r1 at y1.
        static void Prism(List<Vector3> v, List<int> t, float r0, float r1, float y0, float y1)
        {
            const int n = 12;
            int b = v.Count;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                v.Add(new Vector3(Mathf.Cos(a) * r0, y0, Mathf.Sin(a) * r0));
                v.Add(new Vector3(Mathf.Cos(a) * r1, y1, Mathf.Sin(a) * r1));
            }
            v.Add(new Vector3(0f, y0, 0f));
            v.Add(new Vector3(0f, y1, 0f));
            int bottom = b + 2 * n, top = bottom + 1;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                int a0 = b + 2 * i, a1 = a0 + 1, c0 = b + 2 * j, c1 = c0 + 1;
                t.Add(a0); t.Add(a1); t.Add(c1);
                t.Add(a0); t.Add(c1); t.Add(c0);
                t.Add(bottom); t.Add(a0); t.Add(c0);
                t.Add(top); t.Add(c1); t.Add(a1);
            }
        }

        // Where it's lit: at its door, a box over the door (nobody has to climb), which hands it to the beacon.
        static void Door(GameObject go)
        {
            GameObject door = new GameObject("IoV_LighthouseDoor");
            door.layer = LayerMask.NameToLayer("piece");
            door.transform.SetParent(go.transform, false);
            door.transform.localPosition = new Vector3(0f, 1.6f, 1.92f + 0.12f);
            BoxCollider box = door.AddComponent<BoxCollider>();
            box.size = new Vector3(1.2f, 2.2f, 0.3f);
            door.AddComponent<LighthouseDoor>();
        }
    }

    // The lighthouse's door: hovering it and using it are the beacon's (on the prefab's root).
    class LighthouseDoor : MonoBehaviour, Hoverable, Interactable
    {
        IsletBeacon beacon;

        IsletBeacon Beacon
        {
            get
            {
                if (beacon == null) beacon = GetComponentInParent<IsletBeacon>();
                return beacon;
            }
        }

        public string GetHoverText() { return Beacon != null ? Beacon.HoverText() : ""; }

        public string GetHoverName() { return Beacon != null ? Beacon.HoverName() : ""; }

        public float GetHoverOffset() { return 0f; }

        public bool Interact(Humanoid user, bool hold, bool alt) { return Beacon != null && Beacon.Use(user, hold); }

        public bool UseItem(Humanoid user, ItemDrop.ItemData item) { return false; }
    }

    // The lit lantern room's glow, flickering with the fire (only while it burns: it's on IoV_Flames).
    class LighthouseFlicker : MonoBehaviour
    {
        internal static readonly Color Warm = new Color(1f, 0.42f, 0.12f) * 1.3f; // (2.6 bloomed to white, Fable's review: the point light lights the room, this is a fill)
        internal Renderer[] renderers;
        MaterialPropertyBlock block;
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        float seed;

        void Awake()
        {
            block = new MaterialPropertyBlock();
            seed = Random.Range(0f, 100f);
        }

        void Update()
        {
            if (renderers == null) return;
            float t = Time.time * 2.2f + seed;
            float k = 0.86f + 0.10f * Mathf.PerlinNoise(t, 0.3f) + 0.06f * Mathf.PerlinNoise(t * 3.1f, 1.7f);
            block.SetColor(Emission, Warm * k);
            foreach (Renderer r in renderers)
                if (r != null && r.isVisible) r.SetPropertyBlock(block);
        }
    }

    // The lit lighthouse's light seen from afar: faces the camera from just in front of the lantern room, nothing
    // close by (there the windows and the fire are its light), growing in from 30 m and bigger with distance (a point
    // of light out at sea, as the game's fires are); full at night, little by day.
    class LighthouseHalo : MonoBehaviour
    {
        internal static float Near = 30f, Full = 90f, Angle = 0.022f, Biggest = 16f, Out = 2.7f;
        Renderer[] drawn;
        Material[] own;
        Color[] tints;
        static readonly int Tint = Shader.PropertyToID("_TintColor");

        void Awake()
        {
            // (each its own copy of its material: each lighthouse fades its own)
            drawn = GetComponentsInChildren<Renderer>(true);
            own = new Material[drawn.Length];
            tints = new Color[drawn.Length];
            for (int i = 0; i < drawn.Length; i++)
            {
                own[i] = drawn[i].material;
                tints[i] = own[i].HasProperty(Tint) ? own[i].GetColor(Tint) : Color.white;
            }
        }

        void LateUpdate()
        {
            Camera cam = Utils.GetMainCamera();
            if (cam == null || drawn == null) return;
            Transform room = transform.parent;
            Vector3 middle = room.TransformPoint(new Vector3(0f, IsletLighthouses.RoomMiddle, 0f));
            Vector3 toCam = cam.transform.position - middle;
            float d = toCam.magnitude;
            float dark = 1f;
            if (EnvMan.instance != null)
            {
                float f = EnvMan.instance.GetDayFraction();
                dark = Mathf.Lerp(0.15f, 1f, Mathf.Clamp01((Mathf.Abs(f - 0.5f) - 0.18f) / 0.1f));
            }
            float k = Mathf.Clamp01((d - Near) / (Full - Near)) * dark;
            bool on = k > 0.01f && d > Out + 0.5f;
            for (int i = 0; i < drawn.Length; i++) if (drawn[i] != null) drawn[i].enabled = on;
            if (!on) return;
            transform.position = middle + toCam / d * Out; // (out past the eave and the rail, so nothing of the lighthouse hides it)
            transform.rotation = cam.transform.rotation;
            float size = Mathf.Clamp(d * Angle, 3f, Biggest);
            transform.localScale = new Vector3(size, size, size);
            for (int i = 0; i < own.Length; i++)
                if (own[i] != null && own[i].HasProperty(Tint)) own[i].SetColor(Tint, tints[i] * k);
        }

        void OnDestroy()
        {
            if (own != null) foreach (Material m in own) if (m != null) Destroy(m);
        }
    }
    // The models' side of it: one of our models from the bundle as it is (for a thing that's ours through and through,
    // not a game's thing dressed: the lighthouse), its parts' looks, their bounds, a plain material.
    static partial class Models
    {
        internal static GameObject Placed(string model)
        {
            return Bundle != null ? Bundle.LoadAsset<GameObject>(model) : null;
        }

        internal static Dictionary<string, Look> LooksOf(string model) { return Looks(model); }

        // One part's bounds (its mesh's), in root's space.
        internal static bool PartBounds(Transform root, Transform made, string part, out Bounds bounds)
        {
            List<Renderer> found = new List<Renderer>();
            foreach (MeshRenderer r in made.GetComponentsInChildren<MeshRenderer>(true))
                if (r.gameObject.name == part) found.Add(r);
            return LocalBounds(root, found, out bounds);
        }

        // Our own plain colour on the game's Standard shader, solid, its light if it has one.
        internal static Material PlainMaterial(string name, Look look)
        {
            Shader shader = StandardShader();
            Material m = new Material(shader != null ? shader : Shader.Find("Standard"));
            m.name = name;
            if (m.HasProperty("_Color")) m.SetColor("_Color", look.Colour);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", look.Gloss);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", look.Metallic);
            Glow(m, look, null);
            Opaque(m);
            return m;
        }
    }

#if IOV_DEV
    // Development only: a Meadows islet with the lighthouse on it and nothing else of a design (iov_goto
    // lighthouse_meadows; the lighthouse tour). Not placed by world generation.
    static partial class IsletBuilder
    {
        internal const string LighthouseTestName = "IoVTest_Lighthouse_Meadows";

        internal static void RegisterLighthouseTest()
        {
            IsletTier meadows = null;
            foreach (IsletTier t in IsletTier.All) if (t.Name == "Meadows") meadows = t;
            if (meadows == null || PrefabManager.Instance.GetPrefab(IsletLighthouses.Name(meadows)) == null) { Plugin.Log.LogWarning("No Meadows lighthouse: no lighthouse test islet"); return; }
            tier = meadows;
            locationName = LighthouseTestName;
            SetVariant(0);
            root = ZoneManager.Instance.CreateLocationContainer(locationName);
            parent = root.transform;
            built = 0;
            missing = 0;
            BuildGround();
            PlaceRocks();
            PlacePlants();
            // in the middle, its foundation's 0.6 m in the ground (At leaves a piece placed this low where it is)
            At(IsletLighthouses.Name(meadows), new Vector3(0f, GroundMin(0f, 0f, 2.4f) - 0.6f, 0f), new Vector3(0f, 180f, 0f), false); // (its door to the noon sun, for the pictures)
            root.AddComponent<Location>().m_applyRandomDamage = false;
            LocationConfig config = new LocationConfig();
            config.Biome = Heightmap.Biome.Ocean;
            config.Quantity = 0;
            config.SnapToWater = true;
            config.RandomRotation = false;
            config.ClearArea = false;
            config.ExteriorRadius = 30f;
            config.Group = LighthouseTestName;
            IsletFar.Mark(root);
            ZoneManager.Instance.AddCustomLocation(new CustomLocation(root, false, config));
            Plugin.Log.LogInfo("Registered test location " + locationName + " (" + built + " parts)");
        }
    }
#endif
}
