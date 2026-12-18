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
                // (the outside on the game's own grey stone, as the user approved it on the first lighthouse)
                Stone = new Look("stone_wall_4x2", new Vector4(1f / 5.3f, 1f / 5.3f, 0.004f, 0.012f)),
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
        internal const float PlinthR = 2.9f, InsideR = 1.65f, PillarR = 0.4f;
        internal const float Deck = 9f, Parapet = 10f, Ceiling = 11.95f, Apex = 15.21f;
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
            // the model's marks (where the brazier and the torches go, two points on the stair), each its foot's middle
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

            Brazier(go, brazierAt);
            Vector3 torch;
            if (marks.TryGetValue("TorchMarkA", out torch)) Standing(torch);
            if (marks.TryGetValue("TorchMarkB", out torch)) Standing(torch);
            StairLight();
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
            if (fire != null)
            {
                foreach (GameObject state in new[] { fire.m_enabledObjectLow, fire.m_enabledObjectHigh, fire.m_halfObject, fire.m_emptyObject })
                    if (state != null && state != fire.m_enabledObject) state.SetActive(false);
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
            GameObject bowl = new GameObject("IoV_LighthouseBrazier");
            bowl.layer = LayerMask.NameToLayer("piece");
            bowl.transform.SetParent(root.transform, false);
            bowl.transform.localPosition = new Vector3(at.x, at.y + b.size.y * 0.6f, at.z);
            SphereCollider reach = bowl.AddComponent<SphereCollider>();
            reach.radius = 0.6f;
            reach.isTrigger = true;
            bowl.AddComponent<LighthouseBrazier>();
        }

        // ---- light inside: standing torches where the model marks them (on the ground floor left of the doorway, out of
        // the stair's way; on the deck against the parapet), and a warm light half way up (the stair has no room for a
        // torch) ----

        static void StairLight()
        {
            GameObject mid = new GameObject("IoV_LighthouseStairLight");
            mid.transform.SetParent(parent, false);
            mid.transform.localPosition = new Vector3(0f, 5f, 0f);
            Light light = mid.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.62f, 0.32f);
            light.range = 6.5f;
            light.intensity = 1.1f;
            light.shadows = LightShadows.None;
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

        static void Standing(Vector3 at)
        {
            GameObject prefab = PrefabManager.Instance.GetPrefab("piece_groundtorch_wood");
            if (prefab == null) { Plugin.Log.LogWarning("Lighthouse: no piece_groundtorch_wood in the game"); return; }
            GameObject go = Object.Instantiate(prefab, parent, false);
            go.name = prefab.name;
            Fireplace fire = go.GetComponent<Fireplace>();
            if (fire != null)
            {
                foreach (GameObject state in new[] { fire.m_enabledObjectLow, fire.m_enabledObjectHigh, fire.m_halfObject, fire.m_emptyObject })
                    if (state != null && state != fire.m_enabledObject) state.SetActive(false);
                if (fire.m_enabledObject != null) fire.m_enabledObject.SetActive(true);
                if (fire.m_playerBaseObject != null) Object.DestroyImmediate(fire.m_playerBaseObject);
            }
            Strip(go);
            Bounds b = Bounds(go);
            go.transform.localPosition = new Vector3(at.x, at.y - b.min.y, at.z);
        }

        // ---- the game's pieces as static copies: their scripts off, nothing to break or take ----

        static void Strip(GameObject go)
        {
            for (int pass = 0; pass < 4; pass++)
            {
                MonoBehaviour[] scripts = go.GetComponentsInChildren<MonoBehaviour>(true);
                int gone = 0;
                for (int i = scripts.Length - 1; i >= 0; i--)
                {
                    if (scripts[i] is LightLod) continue;
                    Object.DestroyImmediate(scripts[i]);
                    gone++;
                }
                if (gone == 0) break;
            }
            foreach (Rigidbody body in go.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(body);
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
