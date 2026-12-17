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
            internal Look Stone, Inner, Flag, Timber, Door, Roof;
        }

        static readonly Dictionary<string, Palette> palettes = new Dictionary<string, Palette>
        {
            // the grey stone of the game's stone walls (5.3 m to its picture, its lower left 0.72 x 0.39); the pole's
            // planks, the wooden door's; the dark wood's picture, its dark half, for the shingles (5.1 m to it)
            { "Meadows", new Palette {
                Stone = new Look("stone_wall_4x2", new Vector4(1f / 5.3f, 1f / 5.3f, 0.004f, 0.012f)),
                // (inside, close by: the same stone at twice the density (the model's inside window half the size), and
                // the steps and floors the game's stone floor's flags, its own sharper picture, 2 m to it; the game's low
                // pictures were blocks on the stair, 2026-12-18)
                Inner = new Look("stone_wall_4x2", new Vector4(2f / 5.3f, 2f / 5.3f, 0.004f, 0.012f)),
                Flag = new Look("stone_floor_2x2", new Vector4(0.5f, 0.5f, 0f, 0f)),
                Timber = new Look("wood_pole2"),
                Door = new Look("wood_door") { Tint = new Color(0.72f, 0.64f, 0.56f) }, // (the plain door too orange and clean beside the stone, Fable's review)
                Roof = new Look("darkwood_roof", new Vector4(1f / 5.08f, 1f / 5.08f, 0.02f, 0f)) } },
        };

        // The lantern room's measures in the prefab's space (y up, the door at +z): from models/lighthouse.py.
        // How deep its foundation goes under the ground line (models/lighthouse.py's FOUND): on a slight slope it never
        // floats (the user's wish, 2026-12-17).
        internal const float Foundation = 1.8f;

        internal const float BowlZ = 11.63f, BowlTop = 11.75f, FlamesY = 11.85f, RoomMiddle = 12.55f, EaveY = 14.01f, ApexY = 17.09f, LandingY = 11.03f;
        internal const float PlinthR = 3.40f, InsideR = 2.00f, WellR = 0.85f; // (2026-12-18: the tower 1.45 times the first's size; the stair round the wall about an open well)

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
            List<Renderer> near = new List<Renderer>(), far = new List<Renderer>(), glowing = new List<Renderer>(), farGlowing = new List<Renderer>();
            // what you walk on and bump into: the model's Col part, never drawn (models/lighthouse.py; kept readable by
            // models/unity/IoVBuild.cs, or the game couldn't collide with it)
            Vector3 hinge = Vector3.zero, brazierAt = Vector3.zero;
            bool hasHinge = false, hasCol = false;
            List<Vector3> sconces = new List<Vector3>();
            foreach (MeshRenderer r in made.GetComponentsInChildren<MeshRenderer>(true))
            {
                string part = r.gameObject.name;
                MeshFilter filter = r.GetComponent<MeshFilter>();
                if (part == "Col" || part == "Hinge" || part == "BrazierMark" || part == "SconceMarks")
                {
                    if (part == "SconceMarks" && filter != null && filter.sharedMesh != null && filter.sharedMesh.isReadable) sconces = Marks(go.transform, r.transform, filter.sharedMesh);
                    if (part == "Col" && filter != null && filter.sharedMesh != null && filter.sharedMesh.isReadable)
                    {
                        r.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                        hasCol = true;
                    }
                    Bounds b;
                    if (part == "Hinge" && Models.PartBounds(go.transform, made.transform, "Hinge", out b)) { hinge = b.center; hasHinge = true; }
                    if (part == "BrazierMark" && Models.PartBounds(go.transform, made.transform, "BrazierMark", out b)) brazierAt = new Vector3(b.center.x, 0f, b.center.z); // (on the floor at the side: the well's middle is open, 2026-12-18)
                    Object.DestroyImmediate(r);
                    if (part != "Col" && filter != null) Object.DestroyImmediate(filter);
                    continue;
                }
                bool isFar = part.StartsWith("Far");
                string role = isFar ? part.Substring(3) : part;
                Material m = role == "Glow" ? glow : MaterialFor(role, palette, looks, part);
                r.sharedMaterial = m;
                r.shadowCastingMode = role == "Glow" || role == "Soot" ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
                if (role == "Glow")
                {
                    r.transform.SetParent(lit.transform, true);
                    (isFar ? farGlowing : glowing).Add(r);
                }
                (isFar ? far : near).Add(r);
            }
            Sconces(go, sconces, near);
            // near, then a few hundred triangles out to about 3 km (a light on the sea at night)
            LODGroup lod = go.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(0.25f, near.ToArray()), new LOD(0.003f, far.ToArray()) }); // (the far look, with its glowing window band, from some 50 m: the near look's windows are open, lit only by the fire)
            lod.RecalculateBounds();

            Fire(lit.transform, brazierAt);
            lit.AddComponent<LighthouseFlicker>(); // (it finds the Glow and FarGlow parts itself)

            if (!hasCol) Plugin.Log.LogWarning("Lighthouse: its collider mesh isn't readable; nothing to walk on (rebuild the bundle)");
            if (hasHinge) Door(go, made.transform, hinge);
            else Plugin.Log.LogWarning("Lighthouse: no hinge marker; its door won't open");
            Brazier(go, brazierAt);
            go.AddComponent<IsletBeacon>();
            PrefabManager.Instance.AddPrefab(new CustomPrefab(go, false));
            Plugin.Log.LogInfo("Lighthouse " + go.name + ": " + near.Count + " near parts, " + far.Count + " far, " + glowing.Count + " glowing, collider " + hasCol + ", hinge " + hasHinge);
        }

        // The model stood up: its foot's middle at the prefab's origin (the ground; its foundation goes 0.6 m under it),
        // turned so its door faces +z (whatever the axes the bundle brought it in).
        static void Stand(Transform root, Transform made)
        {
            Bounds all, door;
            if (!Models.PartBounds(root, made, "FarStone", out all)) return;
            made.localPosition -= new Vector3(all.center.x, all.min.y + Foundation, all.center.z);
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
                case "Inner": source = palette.Inner; break;
                case "Flag": source = palette.Flag; break;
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
            // (no holes cut where the picture's alpha is low: the stone floor's flags are cut at their worn edges, and on
            // the steps they showed as torn holes, the user's try, 2026-12-18)
            if (role == "Flag" || role == "Inner" || role == "Stone")
            {
                if (m.HasProperty("_Cutoff")) m.SetFloat("_Cutoff", 0f);
                m.DisableKeyword("_ALPHATEST_ON");
            }
            // the inside on our own masonry picture (models/_masonry.py, in the bundle as lighthouse_tex): 512 px a metre,
            // smooth, opaque; its own flatness for the game's stone's bumps (2026-12-18: the game's 128 px stone was
            // coarse blocks close by, and holes where its alpha was low)
            Texture2D own = role == "Inner" ? Models.Texture(Model + "_tex") : null;
            if (own != null)
            {
                m.mainTexture = own;
                m.mainTextureScale = new Vector2(0.5f, 0.5f);
                m.mainTextureOffset = Vector2.zero;
                if (m.HasProperty("_BumpMap")) m.SetTexture("_BumpMap", Texture2D.normalTexture);
                m.DisableKeyword("_NORMALMAP");
                m.DisableKeyword("_PARALLAXMAP");
            }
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
        static void Fire(Transform lit, Vector3 at)
        {
            // the game's brazier's: its glowing coals, its flames and their flare (the soft glow round a fire that
            // shows it from afar: bigger here, a lighthouse's), and its crackle
            GameObject brazier = PrefabManager.Instance.GetPrefab("piece_brazierfloor01");
            Fireplace fire = brazier != null ? brazier.GetComponent<Fireplace>() : null;
            Transform high = fire != null && fire.m_enabledObjectHigh != null ? fire.m_enabledObjectHigh.transform : null;
            Part(fire != null ? fire.m_enabledObject : null, lit, "IoV_LighthouseCoals", at, BowlTop);
            // (the brazier's flames as the game burns them, blue at their foot; its older, plain ones only if those are gone:
            // they washed out as badly against the lit room, the tour's side by side with the game's brazier, 2026-12-17)
            Transform flameSource = high != null ? (high.Find("fx_Brazier_flames") ?? high.Find("Particles")) : null;
            GameObject flames = Part(flameSource != null ? flameSource.gameObject : null, lit, "IoV_LighthouseFlames", at, FlamesY); // (up over the bowl's rim, to show over the sill)
            Part(high != null && high.Find("sfx_fire_loop") != null ? high.Find("sfx_fire_loop").gameObject : null, lit, "IoV_LighthouseCrackle", at, BowlTop + 0.6f);
            if (flames != null)
                foreach (ParticleSystem p in flames.GetComponentsInChildren<ParticleSystem>(true))
                {
                    ParticleSystem.MainModule main = p.main;
                    if (p.name == "flare") p.gameObject.SetActive(false); // (its flare is hidden in the room anyway; the far glow is the far look's, LighthouseFlicker)
                    else
                    {
                        p.gameObject.SetActive(true); // (the older ones are off in the game's brazier)
                        main.startLifetimeMultiplier *= FlameLife;
                    }
                }
            if (flames == null) Plugin.Log.LogWarning("Lighthouse: no brazier flames found; its lantern room only glows");
            GameObject glow = new GameObject("IoV_LighthouseGlow");
            glow.transform.SetParent(lit, false);
            glow.transform.localPosition = new Vector3(at.x * 0.5f, RoomMiddle, at.z * 0.5f); // (between the fire and the room's middle)
            Light light = glow.AddComponent<Light>();
            light.type = LightType.Point;
            // (mid-window, wide: the soffit, the rafter ends and the rail catch its orange, so it reads lit from the ground,
            // Fable's review)
            light.range = 22f;
            light.intensity = 1.8f; // (2.2 washed the flames out against the walls, seen from the landing)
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

        // The marker boxes' middles (the model's SconceMarks: one small box at each), in the prefab's space: the part's
        // points gathered into lumps (its bounds alone can't tell them apart, and a part this high is skipped by them).
        static List<Vector3> Marks(Transform root, Transform part, Mesh mesh)
        {
            List<Vector3> sums = new List<Vector3>();
            List<int> counts = new List<int>();
            foreach (Vector3 v in mesh.vertices)
            {
                Vector3 p = root.InverseTransformPoint(part.TransformPoint(v));
                int i = 0;
                while (i < sums.Count && (sums[i] / counts[i] - p).sqrMagnitude > 0.25f * 0.25f) i++;
                if (i == sums.Count) { sums.Add(p); counts.Add(1); }
                else { sums[i] += p; counts[i]++; }
            }
            List<Vector3> marks = new List<Vector3>();
            for (int i = 0; i < sums.Count; i++) marks.Add(sums[i] / counts[i]);
            return marks;
        }

        // Light inside: the game's wall torch (its iron and torch, its flame, its light) at each marker on the inside wall,
        // facing the tower's axis, always burning and wanting no fuel (2026-12-18: the climb was a dim blue). Its look
        // only: no piece, no warmth to rest by, no collider to catch the player or the camera; a soft light that stops
        // short of the outside (its walls lit from inside only face in). The one up in the lantern room without its flare,
        // so the tower doesn't look lit out at sea when it isn't.
        static void Sconces(GameObject go, List<Vector3> marks, List<Renderer> near)
        {
            if (marks.Count == 0) { Plugin.Log.LogWarning("Lighthouse: no sconce markers; its inside unlit"); return; }
            GameObject torch = PrefabManager.Instance.GetPrefab("piece_walltorch");
            Fireplace fire = torch != null ? torch.GetComponent<Fireplace>() : null;
            Transform body = torch != null ? torch.transform.Find("New") : null;
            if (fire == null || fire.m_enabledObject == null || body == null) { Plugin.Log.LogWarning("Lighthouse: no wall torch in the game to borrow; its inside unlit"); return; }
            MeshFilter bodyMesh = body.GetComponent<MeshFilter>();
            MeshRenderer bodyLook = body.GetComponent<MeshRenderer>();
            int n = 0;
            foreach (Vector3 at in marks)
            {
                bool high = at.y > LandingY;
                Vector3 inward = new Vector3(-at.x, 0f, -at.z).normalized;
                GameObject holder = new GameObject("IoV_LighthouseSconce" + n++);
                holder.transform.SetParent(go.transform, false);
                holder.transform.localPosition = at;
                holder.transform.localRotation = Quaternion.LookRotation(inward) * Quaternion.Euler(0f, -90f, 0f); // (the torch leans out along its +x)
                if (bodyMesh != null && bodyLook != null)
                {
                    GameObject look = new GameObject("New");
                    look.layer = go.layer;
                    look.transform.SetParent(holder.transform, false);
                    look.transform.localPosition = body.localPosition;
                    look.transform.localRotation = body.localRotation;
                    look.transform.localScale = body.localScale;
                    look.AddComponent<MeshFilter>().sharedMesh = bodyMesh.sharedMesh;
                    MeshRenderer r = look.AddComponent<MeshRenderer>();
                    r.sharedMaterials = bodyLook.sharedMaterials;
                    near.Add(r);
                }
                GameObject flame = Object.Instantiate(fire.m_enabledObject, holder.transform, false);
                flame.name = "IoV_SconceFlame";
                flame.SetActive(true);
                foreach (EffectArea warmth in flame.GetComponentsInChildren<EffectArea>(true)) Object.DestroyImmediate(warmth.gameObject);
                foreach (Collider c in flame.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                foreach (Light l in flame.GetComponentsInChildren<Light>(true))
                {
                    l.shadows = LightShadows.None;
                    l.range = high ? SconceRange * 0.8f : SconceRange;
                    l.intensity = SconceIntensity;
                }
                if (high)
                    foreach (ParticleSystem p in flame.GetComponentsInChildren<ParticleSystem>(true))
                        if (p.name == "flare") p.gameObject.SetActive(false);
                // (one crackle in two: six at once was a bonfire)
                if (n % 2 == 0)
                    foreach (ZSFX sound in flame.GetComponentsInChildren<ZSFX>(true)) Object.DestroyImmediate(sound.gameObject);
            }
            Plugin.Debug("Lighthouse: " + marks.Count + " sconces, at " + string.Join(" ", marks.ConvertAll(m => m.ToString("F1")).ToArray()));
        }

        internal static float SconceRange = 7.5f, SconceIntensity = 1.4f; // (6.5 and 1.3 left the stair between two of them a dim purple by night)

        // How long the lantern room's flames live, of the brazier's (so they stay in the room).
        internal static float FlameLife = 1f;

        // A copy of a part of the game's fire, at that height in the lantern room, on.
        static GameObject Part(GameObject from, Transform lit, string name, Vector3 at, float y)
        {
            if (from == null) return null;
            GameObject part = Object.Instantiate(from, lit, false);
            part.name = name;
            part.SetActive(true);
            part.transform.localPosition = new Vector3(at.x, y, at.z);
            part.transform.localRotation = Quaternion.identity;
            foreach (Light l in part.GetComponentsInChildren<Light>(true)) l.shadows = LightShadows.None;
            return part;
        }

        // The door: its planks and iron swing on the model's hinge (inward, the way away from the tower's middle being
        // wrong), a box to bump into and use on it; open or shut in the lighthouse's ZDO, for everyone (LighthouseDoor).
        static void Door(GameObject go, Transform made, Vector3 hinge)
        {
            Bounds leaf;
            if (!Models.PartBounds(go.transform, made, "Door", out leaf)) return;
            GameObject pivot = new GameObject("IoV_LighthouseDoor");
            pivot.layer = LayerMask.NameToLayer("piece");
            pivot.transform.SetParent(go.transform, false);
            pivot.transform.localPosition = new Vector3(hinge.x, 0f, hinge.z);
            foreach (MeshRenderer r in made.GetComponentsInChildren<MeshRenderer>(true))
                if (r.name == "Door" || r.name == "DoorIron") r.transform.SetParent(pivot.transform, true);
            BoxCollider box = pivot.AddComponent<BoxCollider>();
            box.center = leaf.center - pivot.transform.localPosition;
            box.size = new Vector3(Mathf.Max(leaf.size.x, 0.12f), leaf.size.y, Mathf.Max(leaf.size.z, 0.12f));
            LighthouseDoor door = pivot.AddComponent<LighthouseDoor>();
            // inward: the way that brings its free edge nearer the tower's middle
            Vector3 edge = new Vector3(leaf.center.x - hinge.x, 0f, leaf.center.z - hinge.z);
            Vector3 plus = Quaternion.Euler(0f, 88f, 0f) * edge + new Vector3(hinge.x, 0f, hinge.z);
            Vector3 minus = Quaternion.Euler(0f, -88f, 0f) * edge + new Vector3(hinge.x, 0f, hinge.z);
            door.m_openAngle = plus.sqrMagnitude < minus.sqrMagnitude ? 88f : -88f;
            if (doorOpen == null)
            {
                GameObject wooden = PrefabManager.Instance.GetPrefab("wood_door");
                global::Door vanilla = wooden != null ? wooden.GetComponent<global::Door>() : null;
                if (vanilla != null) { doorOpen = vanilla.m_openEffects; doorClose = vanilla.m_closeEffects; }
            }
            Plugin.Debug("Lighthouse door: hinge at " + hinge.ToString("F2") + ", the leaf " + leaf.center.ToString("F2") + " " + leaf.size.ToString("F2") + ", opens " + door.m_openAngle);
        }

        // the game's wooden door's sounds
        internal static EffectList doorOpen, doorClose;

        // Where it's lit: the brazier on its stand in the lantern room's middle (you climb the stair to it).
        static void Brazier(GameObject go, Vector3 at)
        {
            GameObject bowl = new GameObject("IoV_LighthouseBrazier");
            bowl.layer = LayerMask.NameToLayer("piece");
            bowl.transform.SetParent(go.transform, false);
            bowl.transform.localPosition = new Vector3(at.x, BowlZ + 0.12f, at.z);
            SphereCollider reach = bowl.AddComponent<SphereCollider>();
            reach.radius = 0.45f;
            reach.isTrigger = true; // (to hover and use only, the game's hover ray meets triggers (the tour, aiming at it as a player does, 2026-12-18); solid, it caught the climber's head when it stood over the well, 2026-12-17)
            bowl.AddComponent<LighthouseBrazier>();
        }
    }

    // The lighthouse's door: opens and shuts for everyone (its state in the lighthouse's ZDO, set by its owner).
    class LighthouseDoor : MonoBehaviour, Hoverable, Interactable
    {
        internal const string OpenKey = "IoV_LighthouseDoorOpen", SetRpc = "IoV_LighthouseDoorSet";
        public float m_openAngle = 88f; // (public: a copy of the prefab carries it)
        ZNetView nview;
        float angle;
        bool shown, ready;

        void Start()
        {
            nview = GetComponentInParent<ZNetView>();
            if (nview == null || !nview.IsValid()) return;
            nview.Register<bool>(SetRpc, RPC_Set);
            shown = Open;
            angle = shown ? m_openAngle : 0f;
            transform.localRotation = Quaternion.Euler(0f, angle, 0f);
            ready = true;
        }

        bool Open { get { return nview != null && nview.IsValid() && nview.GetZDO().GetBool(OpenKey, false); } }

        void Update()
        {
            if (!ready || nview == null || !nview.IsValid()) return;
            bool open = Open;
            if (open != shown)
            {
                shown = open;
                EffectList sound = open ? IsletLighthouses.doorOpen : IsletLighthouses.doorClose;
                if (sound != null) sound.Create(transform.position, transform.rotation);
            }
            float want = open ? m_openAngle : 0f;
            if (Mathf.Abs(want - angle) < 0.01f) return;
            angle = Mathf.MoveTowards(angle, want, 160f * Time.deltaTime);
            transform.localRotation = Quaternion.Euler(0f, angle, 0f);
        }

        // On the owner: open or shut it.
        void RPC_Set(long sender, bool open)
        {
            if (nview.IsOwner()) nview.GetZDO().Set(OpenKey, open);
        }

        public bool Interact(Humanoid user, bool hold, bool alt)
        {
            if (hold || !ready || !(user is Player)) return false;
            nview.InvokeRPC(SetRpc, !Open);
            return true;
        }

        public bool UseItem(Humanoid user, ItemDrop.ItemData item) { return false; }

        public string GetHoverText()
        {
            return Localization.instance.Localize("$iov_lighthouse\n[<color=yellow><b>$KEY_Use</b></color>] " + (Open ? "$piece_door_close" : "$piece_door_open"));
        }

        public string GetHoverName() { return Texts.Get("iov_lighthouse"); }

        public float GetHoverOffset() { return 0f; }
    }

    // The brazier in the lantern room: hovering it and lighting it are the beacon's (on the prefab's root).
    class LighthouseBrazier : MonoBehaviour, Hoverable, Interactable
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
        // (the far look's window band far brighter: the bloom makes it a point of light out at sea, as the game's fires
        // are; a glow sprite of our own never drew in the tours, 2026-12-16)
        internal static float FarBoost = 8f;
        internal static readonly Color FarWarm = new Color(1f, 0.62f, 0.28f) * 1.3f;
        internal Renderer[] renderers, far; // (found again in Awake: a copy of the prefab doesn't carry these)
        MaterialPropertyBlock block, farBlock;
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        float seed;

        void Awake()
        {
            block = new MaterialPropertyBlock();
            farBlock = new MaterialPropertyBlock();
            seed = Random.Range(0f, 100f);
            List<Renderer> near = new List<Renderer>(), away = new List<Renderer>();
            foreach (MeshRenderer r in GetComponentsInChildren<MeshRenderer>(true))
                if (r.name == "Glow") near.Add(r);
                else if (r.name == "FarGlow") away.Add(r);
            renderers = near.ToArray();
            far = away.ToArray();
        }

        void Update()
        {
            float t = Time.time * 2.2f + seed;
            float k = 0.86f + 0.10f * Mathf.PerlinNoise(t, 0.3f) + 0.06f * Mathf.PerlinNoise(t * 3.1f, 1.7f);
            // (brighter and yellower with distance, whichever look is drawn: the game's own lod bias keeps the near look
            // out past 150 m, where the windows were a dim red speck beside a campfire, the tour saw)
            Camera cam = Utils.GetMainCamera();
            float d = cam != null ? Vector3.Distance(cam.transform.position, transform.position) : 0f;
            float away = Mathf.Clamp01((d - 40f) / 110f);
            Color c = Color.Lerp(Warm, FarWarm, away) * Mathf.Lerp(1f, FarBoost, away) * k;
            block.SetColor(Emission, c);
            farBlock.SetColor(Emission, c);
            foreach (Renderer r in renderers)
                if (r != null && r.isVisible) r.SetPropertyBlock(block);
            foreach (Renderer r in far)
                if (r != null && r.isVisible) r.SetPropertyBlock(farBlock);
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

        internal static Texture2D Texture(string name) { return Bundle != null ? Bundle.LoadAsset<Texture2D>(name) : null; }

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
            // a level pad for it, a little wider than its plinth: the ground raised (never dug) to the plateau's highest
            // within 4.6 m of the middle, eased into the plateau over 2 m (the user's wish: it stands on flat ground)
            riseAt = Vector2.zero;
            riseRadius = IsletLighthouses.PlinthR + 1.2f; // (its steps out of the door too)
            riseFade = 2f;
            riseTo = PlateauHeight + 0.12f;
            root = ZoneManager.Instance.CreateLocationContainer(locationName);
            parent = root.transform;
            built = 0;
            missing = 0;
            BuildGround();
            PlaceRocks();
            PlacePlants();
            // in the middle, its foundation 1.8 m in the ground (At leaves a piece placed this low where it is); nothing
            // else stands within 8 m of it (the rocks are on the slopes and the shore, the bushes past the plateau's edge)
            At(IsletLighthouses.Name(meadows), new Vector3(0f, GroundMin(0f, 0f, IsletLighthouses.PlinthR) - IsletLighthouses.Foundation, 0f), new Vector3(0f, 180f, 0f), false); // (its door to the noon sun, for the pictures)
            riseRadius = 0f; // (none for the next islet built)
            riseFade = 3f;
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
