using System.Collections.Generic;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace IslandsOfValheim
{
    // The lighthouse (the islet rework; made again simple, 2026-12-19: the user wants no showpiece, only that it reads
    // as a lighthouse, the player goes in and out easily and can light it). Our model (models/lighthouse.py): a round
    // stone tower on a plinth with an open arched doorway; inside, a stone stair winding up round a middle pillar to
    // the deck; on top an open lantern, a stone parapet, eight timber posts, a ceiling and a conical roof. The fire is
    // the game's own floor brazier on the pillar's head, seen between the posts from afar. It is a beacon like the old
    // brazier on its pillar (IsletBeacons): pay the land's fuel at its brazier and it burns for good, for everyone.
    //
    // Every stone part of the model is one closed solid (the earlier model's seams came of many open sheets meeting);
    // the model's script checks it before it is built (models/lighthouse.py, its audit). Nothing in it to break or
    // take apart; the prefab's root is networked (the lit state, IsletBeacon).
    static class IsletLighthouses
    {
        internal const string Model = "lighthouse";

        // A land's look: for its stone, floors, timber and roof, a game's piece whose material draws it, and where on
        // that material's picture our unwrapping goes (its texture's scale and offset, x y scale, z w offset). The
        // game's building pictures are atlases: the Meadows stone is only the lower left of its picture, so the model's
        // outside stone is unwrapped in metres within windows of 3.75 x 2 m, and the palette maps those windows onto the
        // part of the picture it uses. Picture: our own tiled picture in the bundle instead (plain metres, 2 m to it).
        internal class Look
        {
            internal string Piece;
            internal Vector4 Place;
            internal bool Own;
            internal Color Tint = Color.white;
            internal string Picture;
            internal Look(string piece, Vector4 place) { Piece = piece; Place = place; }
            internal Look(string piece) { Piece = piece; Own = true; }
        }

        internal class Palette
        {
            internal Look Stone, Inner, Flag, Timber, Roof;
        }

        static readonly Dictionary<string, Palette> palettes = new Dictionary<string, Palette>
        {
            { "Meadows", new Palette {
                // (the outside on our masonry too, as the inside: the user's choice, 2026-12-19, "the wall inside by the
                // torch looks nicer"; the game's stone outside was dark, blotchy and coarse beside it)
                Stone = new Look("stone_wall_4x2", new Vector4(0.5f, 0.5f, 0f, 0f)) { Picture = Model + "_tex" },
                Inner = new Look("stone_wall_4x2", new Vector4(0.5f, 0.5f, 0f, 0f)) { Picture = Model + "_tex" },
                // (the floors on our masonry too, a little darker: the game's stone floor's picture is cut into black
                // holes where its alpha is low, on the treads and the deck, the in-game check of 2026-12-19)
                Flag = new Look("stone_wall_4x2", new Vector4(0.5f, 0.5f, 0f, 0f)) { Picture = Model + "_tex", Tint = new Color(0.85f, 0.85f, 0.85f) },
                Timber = new Look("wood_pole2") { Picture = Model + "_wood_tex" },
                Roof = new Look("darkwood_roof", new Vector4(1f / 5.08f, 1f / 5.08f, 0.02f, 0f)) { Picture = Model + "_shingle_tex" } } },
        };

        // The measures in the prefab's space (y up, the doorway at +z): models/lighthouse.py's.
        internal const float Foundation = 1.5f;   // its foot under the ground line (FOUND)
        internal const float Floor = 0.25f;       // the floor inside and the doorway's sill
        internal const float PlinthR = 2.9f, InsideR = 1.65f;
        internal const float Deck = 9f, Parapet = 10f, Ceiling = 11.95f;
        internal const float DoorHalf = 0.65f, DoorTop = 2.5f;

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
                catch (System.Exception e) { Plugin.Log.LogWarning("The " + tier.Name + " lighthouse couldn't be made: " + e); }
            }
        }

        static Transform parent;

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
            parent = go.transform;

            GameObject made = Object.Instantiate(model, go.transform, false);
            made.name = "IoV_Model_" + Model;
            Stand(go.transform, made.transform);
            foreach (Transform t in made.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = solid;

            Dictionary<string, Models.Look> looks = Models.LooksOf(Model);
            List<Renderer> near = new List<Renderer>(), far = new List<Renderer>();
            // the model's marks (where the brazier goes, two points on the stair), each its foot's middle
            Dictionary<string, Vector3> marks = new Dictionary<string, Vector3>();
            foreach (MeshRenderer r in made.GetComponentsInChildren<MeshRenderer>(true))
            {
                Bounds b;
                if (r.gameObject.name.Contains("Mark") && Models.PartBounds(go.transform, made.transform, r.gameObject.name, out b))
                    marks[r.gameObject.name] = new Vector3(b.center.x, b.min.y, b.center.z);
            }
            Vector3 brazierAt;
            if (!marks.TryGetValue("BrazierMark", out brazierAt)) brazierAt = new Vector3(0f, Deck + 0.4f, 0f);
            marks.TryGetValue("StairMarkA", out StairA);
            marks.TryGetValue("StairMarkB", out StairB);
            bool hasCol = false;
            foreach (MeshRenderer r in made.GetComponentsInChildren<MeshRenderer>(true))
            {
                string part = r.gameObject.name;
                MeshFilter filter = r.GetComponent<MeshFilter>();
                if (part == "Col" || part.Contains("Mark"))
                {
                    // what you walk on and bump into: the model's Col part, never drawn (closed solids; kept readable
                    // by models/unity/IoVBuild.cs, or the game couldn't collide with it)
                    if (part == "Col" && filter != null && filter.sharedMesh != null && filter.sharedMesh.isReadable)
                    {
                        r.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                        hasCol = true;
                    }
                    Object.DestroyImmediate(r);
                    if (part != "Col" && filter != null) Object.DestroyImmediate(filter);
                    continue;
                }
                bool isFar = part.StartsWith("Far");
                string role = isFar ? part.Substring(3) : part;
                r.sharedMaterial = MaterialFor(role, palette, looks, part);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                (isFar ? far : near).Add(r);
            }
            // near, then a few hundred triangles out to about 3 km (a light on the sea at night)
            LODGroup lod = go.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(0.12f, near.ToArray()), new LOD(0.003f, far.ToArray()) });
            lod.RecalculateBounds();
            if (!hasCol) Plugin.Log.LogWarning("Lighthouse: its collider mesh isn't readable; nothing to walk on (rebuild the bundle)");

            Bounds roofBounds;
            roofTop = Models.PartBounds(go.transform, made.transform, "Roof", out roofBounds) ? roofBounds.max.y : Ceiling + 3f;
            Brazier(go, brazierAt);
            // (no light of its own but the brazier's, lit: no torches and no unseen lights, the user's wish of 2026-12-19,
            // "the player comes to the islet, lights it and goes")
            go.AddComponent<IsletBeacon>();
            PrefabManager.Instance.AddPrefab(new CustomPrefab(go, false));
            Plugin.Log.LogInfo("Lighthouse " + go.name + ": " + near.Count + " near parts, " + far.Count + " far, collider " + hasCol + ", the brazier at " + brazierAt.ToString("F2"));
        }

        // The model stood up: its foot's middle at the prefab's origin (the ground; its foundation under it), turned so
        // its doorway faces +z (whatever the axes the bundle brought it in).
        static void Stand(Transform root, Transform made)
        {
            Bounds all, door;
            if (!Models.PartBounds(root, made, "FarStone", out all)) return;
            made.localPosition -= new Vector3(all.center.x, all.min.y + Foundation, all.center.z);
            if (Models.PartBounds(root, made, "DoorMark", out door))
            {
                float angle = Mathf.Atan2(door.center.x, door.center.z) * Mathf.Rad2Deg; // the doorway's way, from +z
                made.RotateAround(root.position, Vector3.up, -angle);
            }
            Models.PartBounds(root, made, "FarStone", out all);
            Models.PartBounds(root, made, "DoorMark", out door);
            Plugin.Debug("Lighthouse stood: the tower " + all.min.ToString("F2") + ".." + all.max.ToString("F2") + ", its doorway at " + door.center.ToString("F2"));
        }

        // ---- materials ----

        static readonly Dictionary<string, Material> borrowed = new Dictionary<string, Material>();

        // A part's material: the land's building material (a copy, its picture's scale set to our unwrapping), else our
        // own plain colour on the game's Standard shader.
        static Material MaterialFor(string role, Palette palette, Dictionary<string, Models.Look> looks, string part)
        {
            Look source = null;
            switch (role)
            {
                case "Stone": source = palette.Stone; break;
                case "Inner": source = palette.Inner; break;
                case "Flag": source = palette.Flag; break;
                case "Timber": source = palette.Timber; break;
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
            // (no holes cut where the picture's alpha is low: the stone floor's flags are cut at their worn edges, and
            // on the steps they showed as torn holes, 2026-12-18)
            if (m.HasProperty("_Cutoff")) m.SetFloat("_Cutoff", 0f);
            m.DisableKeyword("_ALPHATEST_ON");
            // on our own picture (the inside's masonry, the wood, the shingles): 2 m to it, tiled, its own flatness for
            // the game's bumps, which were drawn for the game's picture
            Texture2D own = look.Picture != null ? Models.Texture(look.Picture) : null;
            if (look.Picture != null && own == null) Plugin.Log.LogWarning("Lighthouse: no " + look.Picture + " in the bundle; its " + role.ToLowerInvariant() + " on the game's picture");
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

        // ---- the game's floor brazier on the pillar's head; lit, it burns (IsletBeacon turns IoV_Flames on and off) ----

        static void Brazier(GameObject root, Vector3 at)
        {
            GameObject prefab = PrefabManager.Instance.GetPrefab("piece_brazierfloor01");
            if (prefab == null) { Plugin.Log.LogWarning("Lighthouse: no piece_brazierfloor01 in the game"); return; }
            GameObject go = Object.Instantiate(prefab, parent, false);
            go.name = "IoV_LighthouseBrazierStand";
            Fireplace fire = go.GetComponent<Fireplace>();
            GameObject flames = fire != null ? fire.m_enabledObject : null; // (kept: Strip takes the Fireplace itself away)
            if (fire != null)
            {
                // (3.0.0, KT1) the brazier's own "lit" is only its glowing coals, and its high flames burn blue-white: the
                // beacon's fire is the game's campfire's, warm orange (the user's 2026-12-17: "sıcak turuncu alev"), set on
                // the coals (FireBasket), so lit and out are told apart from afar (Fable)
                foreach (GameObject state in new[] { fire.m_enabledObjectLow, fire.m_enabledObjectHigh, fire.m_halfObject, fire.m_emptyObject })
                    if (state != null && state != fire.m_enabledObject) state.SetActive(false);
                GameObject pit = PrefabManager.Instance.GetPrefab("fire_pit");
                Fireplace pitFire = pit != null ? pit.GetComponent<Fireplace>() : null;
                GameObject pitFlames = null;
                if (pitFire != null)
                    foreach (GameObject state in new[] { pitFire.m_enabledObjectHigh, pitFire.m_enabledObject, pitFire.m_enabledObjectLow })
                        if (state != null && state.GetComponentsInChildren<ParticleSystem>(true).Length > 0) { pitFlames = state; break; } // (its flames: whichever of its lit states has them)
                if (pitFlames != null && fire.m_enabledObject != null)
                {
                    GameObject campfire = Object.Instantiate(pitFlames, fire.m_enabledObject.transform, false);
                    campfire.AddComponent<PlayOnEnable>();
                    campfire.name = "IoV_BeaconFire";
                    campfire.SetActive(true);
                    foreach (Transform tr in campfire.GetComponentsInChildren<Transform>(true)) if (tr.name.ToLowerInvariant().Contains("smoke")) tr.gameObject.SetActive(false); // (its own small smoke: the beacon's column comes out of the roof)
                }
                if (fire.m_enabledObject != null)
                {
                    fire.m_enabledObject.name = IsletBeacons.FlamesName;
                    fire.m_enabledObject.SetActive(false);
                    IsletBeacons.AddGlow(fire.m_enabledObject);
                }
                if (fire.m_playerBaseObject != null) Object.DestroyImmediate(fire.m_playerBaseObject);
            }
            Strip(go);
            Bounds b = Bounds(go);
            go.transform.localPosition = new Vector3(at.x - b.center.x, at.y - b.min.y, at.z - b.center.z);
            float reachY = at.y + b.size.y * 0.6f;
            // (3.0.0) our own fire basket in the brazier's place (Fable's plan's closed list: "fener ateşi"); the game's
            // flames, light and sound burn on it
            float flameY;
            if (flames != null && FireBasket(root, go, flames, at, out flameY)) reachY = flameY;
            GameObject bowl = new GameObject("IoV_LighthouseBrazier");
            bowl.layer = LayerMask.NameToLayer("piece");
            bowl.transform.SetParent(root.transform, false);
            bowl.transform.localPosition = new Vector3(at.x, reachY, at.z);
            SphereCollider reach = bowl.AddComponent<SphereCollider>();
            reach.radius = 0.6f;
            reach.isTrigger = true;
            bowl.AddComponent<LighthouseBrazier>();
        }

        static float roofTop; // (the roof's peak, in the prefab's space: where the beacon's smoke comes out)

        // Our fire basket (models/firebasket.py) where the brazier stood: the brazier's own drawn parts and what you bump
        // into of it taken away, its flames (with their light and sound) moved onto the basket's logs. False if the
        // bundle has no basket (the brazier stays as it was).
        static bool FireBasket(GameObject root, GameObject brazier, GameObject flames, Vector3 at, out float flameY)
        {
            flameY = 0f;
            GameObject model = Models.Placed("firebasket");
            if (model == null) { Plugin.Log.LogWarning("Lighthouse: no fire basket model in the bundle; the game's brazier stays"); return false; }
            foreach (Renderer r in brazier.GetComponentsInChildren<Renderer>(true))
            {
                if (r.transform.IsChildOf(flames.transform) || r is ParticleSystemRenderer) continue;
                MeshFilter f = r.GetComponent<MeshFilter>();
                Object.DestroyImmediate(r);
                if (f != null) Object.DestroyImmediate(f);
            }
            foreach (Collider c in brazier.GetComponentsInChildren<Collider>(true)) if (!c.isTrigger && !c.transform.IsChildOf(flames.transform)) Object.DestroyImmediate(c);
            foreach (LODGroup g in brazier.GetComponentsInChildren<LODGroup>(true)) Object.DestroyImmediate(g);
            GameObject made = Object.Instantiate(model, root.transform, false);
            made.name = "IoV_Model_firebasket";
            made.transform.localPosition = at;
            IsleProps.Prepare(made, "firebasket", root.name, LayerMask.NameToLayer("static_solid"));
            Transform mark = made.transform.Find("FlameMark");
            Vector3 flame = mark != null ? root.transform.InverseTransformPoint(mark.position) : at + new Vector3(0f, 0.86f, 0f);
            flames.transform.position = root.transform.TransformPoint(flame);
            flameY = flame.y;
            BeaconSigns(root, flames);
            Plugin.Debug("Lighthouse: the fire basket at " + at.ToString("F2") + ", its flames at " + flame.ToString("F2"));
            return true;
        }

        // What says from afar that the beacon burns (Fable's plan: "smoke is the cheapest, strongest sign; a light at
        // night"): a column of smoke out of the roof's peak, and, seen from afar at night, the fire's glow. Both under
        // the flames, so they show only while it burns (IsletBeacon turns the flames on and off).
        static void BeaconSigns(GameObject root, GameObject flames)
        {
            // the game's own chimney smoke: the puffs its hearths and bonfires send up, seen from afar over a player's base
            // (Valheim's players read smoke as "somebody is there"), out of the roof's peak
            SmokeSpawner spawner = SpawnerSource();
            if (spawner != null)
            {
                GameObject chimney = Object.Instantiate(spawner.gameObject, flames.transform, false);
                chimney.name = "IoV_BeaconChimney";
                chimney.SetActive(true);
                chimney.transform.position = root.transform.TransformPoint(new Vector3(0f, roofTop + 0.3f, 0f));
                chimney.transform.rotation = root.transform.rotation;
                foreach (Transform tr in chimney.transform) tr.gameObject.SetActive(true);
                // a beacon's, not a hearth's: puffs more often and bigger, so the column reads from the sea (the game's own
                // were there, 16 of them up to 34 m, and not seen from 100 m)
                SmokeSpawner own = chimney.GetComponent<SmokeSpawner>();
                if (own != null)
                {
                    own.m_interval = Mathf.Min(own.m_interval, 0.2f);
                    GameObject puff = BigPuff(own.m_smokePrefab);
                    if (puff != null) own.m_smokePrefab = puff;
                }
            }
            ParticleSystem source = spawner == null ? SmokeSource() : null;
            if (source != null)
            {
                // the game's own fire smoke (its picture, its flipbook, its shading), copied and made a beacon's: longer
                // lived, bigger, thicker, rising out of the roof's peak
                GameObject column = Object.Instantiate(source.gameObject, flames.transform, false);
                column.name = "IoV_BeaconSmoke";
                column.SetActive(true); // (the game's is kept off in its prefab and turned on by its fire's script)
                column.AddComponent<PlayOnEnable>();
                column.transform.position = root.transform.TransformPoint(new Vector3(0f, roofTop - 0.2f, 0f));
                foreach (ParticleSystem ps in column.GetComponentsInChildren<ParticleSystem>(true))
                {
                    ParticleSystem.MainModule main = ps.main;
                    main.startLifetimeMultiplier = Mathf.Max(8f, main.startLifetimeMultiplier * 3f);
                    main.startSizeMultiplier = Mathf.Max(2.4f, main.startSizeMultiplier * 3.5f);
                    main.startSpeedMultiplier = Mathf.Max(1.6f, main.startSpeedMultiplier * 1.5f);
                    main.maxParticles = Mathf.Max(160, main.maxParticles * 3);
                    main.simulationSpace = ParticleSystemSimulationSpace.World;
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                    main.prewarm = true;
                    main.playOnAwake = true; // (the game's own is started by its fire's script, gone here)
                    main.loop = true;
                    ParticleSystem.EmissionModule emission = ps.emission;
                    emission.enabled = true;
                    emission.rateOverTimeMultiplier = Mathf.Max(6f, emission.rateOverTimeMultiplier * 2.5f);
                    ParticleSystemRenderer pr = ps.GetComponent<ParticleSystemRenderer>();
                    if (pr != null) pr.maxParticleSize = 4f; // (of the screen: a column seen from 300 m stays a column)
                }
                Plugin.Debug("Lighthouse smoke: a copy of " + source.name + " (" + column.GetComponentsInChildren<ParticleSystem>(true).Length + " particle systems)");
            }            else if (spawner == null) Plugin.Log.LogWarning("Lighthouse: no smoke found in the game; the beacon burns without its column");
            ParticleSystemRenderer fire = null;
            foreach (ParticleSystemRenderer r in flames.GetComponentsInChildren<ParticleSystemRenderer>(true))
                if (r.sharedMaterial != null && r.sharedMaterial.name.ToLowerInvariant().Contains("glow")) { fire = r; break; } // (a soft glow's picture: a flame's is a flipbook, faint as one sprite)
            if (fire == null)
                foreach (ParticleSystemRenderer r in flames.GetComponentsInChildren<ParticleSystemRenderer>(true))
                    if (r.sharedMaterial != null && !r.name.StartsWith("IoV_") && !r.sharedMaterial.name.ToLowerInvariant().Contains("smoke")) { fire = r; break; }
            if (fire != null)
            {
                GameObject glow = new GameObject("IoV_BeaconFarGlow");
                glow.transform.SetParent(flames.transform, false);
                glow.transform.localPosition = new Vector3(0f, 0.6f, 0f);
                ParticleSystem ps = glow.AddComponent<ParticleSystem>();
                ParticleSystem.MainModule main = ps.main;
                main.loop = true;
                main.duration = 1f;
                main.startLifetime = 1.2f;
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(8f, 10f); // (a light on the sea from 300 m: 4 m was a speck)
                main.startColor = new Color(1f, 0.62f, 0.28f, 1f);
                main.maxParticles = 4;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.prewarm = true;
                ParticleSystem.EmissionModule emission = ps.emission;
                emission.rateOverTime = 3f;
                ParticleSystem.ShapeModule shape = ps.shape;
                shape.enabled = false;
                ParticleSystemRenderer pr = glow.GetComponent<ParticleSystemRenderer>();
                // (added light, not painted over: the game's glow picture on its additive particle shader, so it shines in
                // the dark; its own alpha-blended one showed nothing at night from 60 m)
                Material glowMat = fire.sharedMaterial;
                Material additive = null;
                foreach (ParticleSystemRenderer r in flames.GetComponentsInChildren<ParticleSystemRenderer>(true))
                    if (r.sharedMaterial != null && r.sharedMaterial.shader != null && r.sharedMaterial.shader.name.Contains("Additive")) { additive = r.sharedMaterial; break; }
                if (additive != null && fire.sharedMaterial.mainTexture != null)
                {
                    glowMat = new Material(additive);
                    glowMat.name = "IoV_BeaconFarGlow";
                    glowMat.mainTexture = fire.sharedMaterial.mainTexture;
                    if (glowMat.HasProperty("_TintColor")) glowMat.SetColor("_TintColor", new Color(1f, 0.55f, 0.2f, 0.9f));
                }
                pr.sharedMaterial = glowMat;
                pr.renderMode = ParticleSystemRenderMode.Billboard;
                pr.minParticleSize = 0.004f; // (never smaller than a dot on the screen, from afar)
                pr.enabled = false;
                glow.AddComponent<BeaconFarGlow>().Glow = pr;
            }
        }

        // A smoke picture of the game's own, from one of its fires' particles (the first one found, kept).
        // The game's smoke puff made a beacon's: the same puff, twice and a half its size (a copy, kept asleep).
        static GameObject bigPuff;
        static GameObject BigPuff(GameObject puff)
        {
            if (bigPuff != null || puff == null) return bigPuff;
            GameObject holder = new GameObject("IoV_BeaconPuffs");
            holder.SetActive(false);
            Object.DontDestroyOnLoad(holder);
            bigPuff = Object.Instantiate(puff, holder.transform, false);
            bigPuff.name = puff.name; // (the game may know it by name)
            bigPuff.transform.localScale = puff.transform.localScale * 2.5f;
            return bigPuff;
        }

        // A chimney smoke maker of the game's (a hearth's or a bonfire's), the first one found.
        static SmokeSpawner spawnerSource;
        static SmokeSpawner SpawnerSource()
        {
            if (spawnerSource != null) return spawnerSource;
            foreach (string name in new[] { "bonfire", "hearth", "fire_pit", "charcoal_kiln", "smelter" })
            {
                GameObject p = PrefabManager.Instance.GetPrefab(name);
                SmokeSpawner s = p != null ? p.GetComponentInChildren<SmokeSpawner>(true) : null;
                if (s == null) continue;
                spawnerSource = s;
#if IOV_DEV
                Plugin.Log.LogInfo("Lighthouse chimney: " + name + "/" + s.name + ", every " + s.m_interval + " s");
#endif
                return s;
            }
            return null;
        }

        static ParticleSystem smokeSource;
        static ParticleSystem SmokeSource()
        {
            if (smokeSource != null) return smokeSource;
            foreach (string name in new[] { "fire_pit", "hearth", "bonfire", "piece_brazierfloor01", "piece_brazierceiling01", "piece_groundtorch", "smelter", "charcoal_kiln", "blastfurnace" })
            {
                GameObject p = PrefabManager.Instance.GetPrefab(name);
                if (p == null) continue;
                foreach (ParticleSystemRenderer r in p.GetComponentsInChildren<ParticleSystemRenderer>(true))
                {
                    Material m = r.sharedMaterial;
                    if (m == null) continue;
                    string n = (m.name + " " + r.name).ToLowerInvariant();
                    if (!n.Contains("smoke")) continue;
                    ParticleSystem ps = r.GetComponent<ParticleSystem>();
                    if (ps == null) continue;
                    smokeSource = ps;
                    Plugin.Debug("Lighthouse smoke: " + m.name + " (" + (m.shader != null ? m.shader.name : "?") + ") from " + name + "/" + r.name);
                    return ps;
                }
            }
            return null;
        }

        // The stair, for the tour: two points the model marks (on its first tread and its fourth, 1 m out from the
        // middle) give its way round; then any step's middle (k from 1, its tread's middle, 1 m out).
        internal static Vector3 StairA, StairB;
        internal const int Steps = 34;
        internal const float StepRise = (Deck - Floor) / Steps;

        internal static Vector3 StairPoint(float k, float radius = 1f)
        {
            float a0 = Mathf.Atan2(StairA.z, StairA.x), a1 = Mathf.Atan2(StairB.z, StairB.x);
            float d = Mathf.DeltaAngle(a0 * Mathf.Rad2Deg, a1 * Mathf.Rad2Deg) * Mathf.Deg2Rad / 3f; // a step's turn, its sign the way round
            float a = a0 + d * (k - 1f);
            return new Vector3(radius * Mathf.Cos(a), Floor + k * StepRise, radius * Mathf.Sin(a));
        }

        // ---- the game's brazier as a static copy: its scripts off, nothing to break or take; but its fire's sound and
        // its light's flicker kept, as the islets' old beacons keep them (Fable's review, 2026-12-19: lit, it was silent
        // and its light steady). Its smoke (under the roof) and its player-base area (guards keep away) go. ----

        static void Strip(GameObject go)
        {
            int kept = 0;
            for (int pass = 0; pass < 4; pass++)
            {
                MonoBehaviour[] scripts = go.GetComponentsInChildren<MonoBehaviour>(true);
                int gone = 0;
                for (int i = scripts.Length - 1; i >= 0; i--)
                {
                    if (scripts[i] is LightLod || scripts[i] is LightFlicker || scripts[i] is ZSFX || scripts[i] is PlayOnEnable) { if (pass == 0) kept++; continue; }
                    Object.DestroyImmediate(scripts[i]);
                    gone++;
                }
                if (gone == 0) break;
            }
            foreach (Rigidbody body in go.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(body);
            Plugin.Debug("Lighthouse brazier: " + kept + " of its sound, flicker and light-distance scripts kept");
        }

        // Its drawn parts' bounds, relative to its own position, in the prefab's axes (unturned pieces only).
        static Bounds Bounds(GameObject go)
        {
            Bounds b = new Bounds();
            bool any = false;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (!(r is MeshRenderer) || !r.gameObject.activeSelf) continue;
                MeshFilter f = r.GetComponent<MeshFilter>();
                if (f == null || f.sharedMesh == null) continue;
                Bounds m = f.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 c = m.center + Vector3.Scale(m.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 p = parent.InverseTransformPoint(f.transform.TransformPoint(c)) - go.transform.localPosition;
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                }
            }
            return b;
        }
    }

    // Particles copied from a fire whose own script started them: started here whenever they come on (the beacon lit).
    class PlayOnEnable : MonoBehaviour
    {
        void OnEnable()
        {
            foreach (ParticleSystem ps in GetComponentsInChildren<ParticleSystem>(true)) ps.Play(true);
        }
    }

    // The beacon's glow seen from afar at night: drawn only when the camera is far (close by, the flames themselves).
    class BeaconFarGlow : MonoBehaviour
    {
        public ParticleSystemRenderer Glow; // (public: kept when the prefab is copied into the world; an internal one came back empty)
        float next;

        void Update()
        {
            if (Time.time < next || Glow == null) return;
            next = Time.time + 0.5f;
            Camera cam = Utils.GetMainCamera();
            bool far = cam != null && (cam.transform.position - transform.position).sqrMagnitude > 70f * 70f;
            if (Glow.enabled != far) Glow.enabled = far;
        }
    }

    // The brazier on the pillar's head: hovering it and lighting it are the beacon's (on the prefab's root).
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

    // The models' side of it: one of our models from the bundle as it is (a thing of ours through and through: the
    // lighthouse), its parts' looks, their bounds, a plain material.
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
            // a level pad for it, wider than the plinth: the ground raised (never dug) to the plateau's highest, eased
            // into the plateau over 2 m (the user's wish: it stands on flat ground)
            riseAt = Vector2.zero;
            riseRadius = IsletLighthouses.PlinthR + 1.5f;
            riseFade = 2f;
            riseTo = PlateauHeight + 0.12f;
            root = ZoneManager.Instance.CreateLocationContainer(locationName);
            parent = root.transform;
            built = 0;
            missing = 0;
            BuildGround();
            PlaceRocks();
            PlacePlants();
            // in the middle, its ground line at the pad's height (its foundation in the ground); its doorway north
            Transform lighthouse = At(IsletLighthouses.Name(meadows), new Vector3(0f, riseTo, 0f), new Vector3(0f, 0f, 0f), true).transform;
            lighthouse.localPosition = new Vector3(0f, riseTo, 0f);
            ClearPlants(Vector2.zero, IsletLighthouses.PlinthR + 1.5f);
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
