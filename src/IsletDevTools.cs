#if IOV_DEV
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using HarmonyLib;
using UnityEngine;

namespace IslandsOfValheim
{
    // Development only (3.0.0's step 0, the user's ask of 2026-12-18: an easier process, never at the cost of
    // quality). The drafts read from a folder on disk instead of the dll, so a design changes with a restart and no
    // build; and a design laid out in the game (with Infinity Hammer) written to a draft by iov_capture.
    // The folder: the first line of BepInEx/config/IoV_drafts.txt (the worktree's drafts folder), else
    // BepInEx/config/IoV_drafts. Release builds never read or write it.
    static class DevDrafts
    {
        internal static string Folder
        {
            get
            {
                string pointer = Path.Combine(BepInEx.Paths.ConfigPath, "IoV_drafts.txt");
                if (File.Exists(pointer))
                {
                    foreach (string line in File.ReadAllLines(pointer))
                        if (line.Trim() != "" && Directory.Exists(line.Trim())) return line.Trim();
                }
                return Path.Combine(BepInEx.Paths.ConfigPath, "IoV_drafts");
            }
        }

        // The draft's file on disk, or null (then the embedded one).
        internal static string FileOf(string id)
        {
            string f = Path.Combine(Folder, id + ".json");
            return File.Exists(f) ? f : null;
        }

        // The tour's test of the capture ("capture <location> <name>"): the test location placed near, the character
        // stood on it, the islet loaded, then captured as a player would type it.
        internal static System.Collections.IEnumerator CaptureTour(System.Action<string> note, string only)
        {
            string[] w = only.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            string location = w.Length > 1 ? w[1] : "IoVTest_Small_Meadows_1", name = w.Length > 2 ? w[2] : "capture_test";
            float turn = 0f;
            if (w.Length > 3) float.TryParse(w[3], NumberStyles.Float, CultureInfo.InvariantCulture, out turn);
            Player me = Player.m_localPlayer;
            if (me == null) { note("no player"); yield break; }
            Vector3 spot;
            string problem;
            if (!TerrainIsletTest.Place(location, 50f, 300f, turn, out spot, out problem)) { note("not placed: " + problem); yield break; }
            note(location + " at " + spot.ToString("F0") + "; drafts from " + Folder);
            me.SetGodMode(true);
            me.TeleportTo(spot + Vector3.up * 40f, me.transform.rotation, true);
            float by = Time.realtimeSinceStartup + 90f;
            LocationProxy found = null;
            while (found == null && Time.realtimeSinceStartup < by)
            {
                yield return new WaitForSecondsRealtime(1f);
                foreach (LocationProxy p in Object.FindObjectsByType<LocationProxy>(FindObjectsSortMode.None))
                    if (Utils.DistanceXZ(p.transform.position, spot) < 1f) found = p;
            }
            if (found == null) { note("the islet didn't load"); yield break; }
            yield return new WaitForSecondsRealtime(8f); // (its networked things spawned)
            me.TeleportTo(spot + Vector3.up * 6f, me.transform.rotation, true);
            yield return new WaitForSecondsRealtime(6f);
            Capture(name, 40f, false, Console.instance);
            note("captured into " + Path.Combine(Folder, name + ".json"));
        }

        // The tour's test of iov_reload and the core ("reloadtest"): the isle placed from its draft on disk (written
        // before the game started), captured; its draft changed and reloaded in place, captured again (no thing twice,
        // the change there); then a dig tried in its core and outside it.
        internal static System.Collections.IEnumerator ReloadTour(System.Action<string> note)
        {
            Player me = Player.m_localPlayer;
            if (me == null) { note("no player"); yield break; }
            Vector3 spot;
            string problem;
            if (!TerrainIsletTest.Place("IoV_Isle_Meadows_1", 50f, 300f, 23f, out spot, out problem)) { note("not placed: " + problem); yield break; }
            me.SetGodMode(true);
            me.TeleportTo(spot + Vector3.up * 40f, me.transform.rotation, true);
            IsleBuilder builder = null;
            float by = Time.realtimeSinceStartup + 90f;
            while (builder == null && Time.realtimeSinceStartup < by)
            {
                yield return new WaitForSecondsRealtime(1f);
                foreach (IsleBuilder b in Object.FindObjectsByType<IsleBuilder>(FindObjectsSortMode.None))
                    if (Utils.DistanceXZ(b.transform.position, spot) < 1f) builder = b;
            }
            if (builder == null) { note("the isle didn't load"); yield break; }
            me.TeleportTo(spot + Vector3.up * 8f, me.transform.rotation, true);
            yield return new WaitForSecondsRealtime(8f);
            note("v1: " + builder.Built.Count + " static things built, " + (builder.design != null ? builder.design.Cores.Count : 0) + " cores");
            Capture("rt_v1", 40f, false, Console.instance);
            // the draft changed: a tree moved, the branch gone
            string file = Path.Combine(Folder, "Isle_Meadows_1.json");
            string text = File.ReadAllText(file);
            text = text.Replace("\"x\": 4, \"y\": 0, \"z\": 3,", "\"x\": 6, \"y\": 0, \"z\": 7,");
            List<string> keep = new List<string>();
            foreach (string line in text.Split('\n')) if (!line.Contains("Pickable_Branch")) keep.Add(line);
            File.WriteAllText(file, string.Join("\n", keep.ToArray()), new UTF8Encoding(false));
            Reload(Console.instance);
            yield return new WaitForSecondsRealtime(5f);
            note("v2: " + builder.Built.Count + " static things built");
            Capture("rt_v2", 40f, false, Console.instance);
            // a dig in the core and one outside it
            GameObject digg = ZNetScene.instance.GetPrefab("digg_v2");
            Vector3 core = spot + builder.transform.rotation * new Vector3(-2f, 0f, -4f);
            core.y = spot.y + 3f;
            Vector3 outside = spot + builder.transform.rotation * new Vector3(14f, 0f, 8f);
            outside.y = spot.y + 1f;
            GameObject inCore = Attack.SpawnOnHitTerrain(core, digg, me, 0f, null, null, false);
            GameObject outCore = Attack.SpawnOnHitTerrain(outside, digg, me, 0f, null, null, false);
            note("dig in the core: " + (inCore == null ? "refused - OK" : "DUG") + "; dig outside it: " + (outCore != null ? "dug - OK" : "refused"));
            yield return new WaitForSecondsRealtime(2f);
        }

        // The tour's pictures of an isle ("isle <location> [turn] [name:x:z ...]"): placed, then seen all round from 30 m and
        // 12 m, from above, from the sea at 60 m and 150 m, by day and by night, and close up at the named places (x, z in
        // its own space).
        internal static System.Collections.IEnumerator IsleTour(string dir, System.Action<string> note, string only)
        {
            string[] w = only.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            string location = w.Length > 1 ? w[1] : "IoV_Isle_Meadows_1";
            float turn = 0f;
            if (w.Length > 2) float.TryParse(w[2], NumberStyles.Float, CultureInfo.InvariantCulture, out turn);
            Player me = Player.m_localPlayer;
            if (me == null) { note("no player"); yield break; }
            Vector3 spot;
            string problem;
            if (!TerrainIsletTest.Place(location, 50f, 300f, turn, out spot, out problem)) { note("not placed: " + problem); yield break; }
            me.SetGodMode(true);
            me.SetGhostMode(true);
            Traverse.Create(me).Field("m_debugFly").SetValue(true);
            me.TeleportTo(spot + Vector3.up * 30f, me.transform.rotation, true);
            IsleBuilder builder = null;
            float by = Time.realtimeSinceStartup + 90f;
            while (builder == null && Time.realtimeSinceStartup < by)
            {
                yield return new WaitForSecondsRealtime(1f);
                foreach (IsleBuilder b in Object.FindObjectsByType<IsleBuilder>(FindObjectsSortMode.None))
                    if (Utils.DistanceXZ(b.transform.position, spot) < 1f) builder = b;
            }
            if (builder == null) { note("the isle didn't load"); yield break; }
            yield return new WaitForSecondsRealtime(10f);
            foreach (Renderer r in me.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            Transform isle = builder.transform;
            float sea = ZoneSystem.instance.m_waterLevel;
            System.Func<float, float, float, Vector3> L = (x, y, z) => { Vector3 p = isle.position + isle.rotation * new Vector3(x, 0f, z); p.y = sea + y; return p; };
            // (and above the ground there: the close looks stand on it)
            System.Func<float, float, float, Vector3> G = (x, y, z) => { Vector3 p = L(x, 0f, z); p.y = Mathf.Max(GroundY(p, sea), sea) + y; return p; };
            Vector3 middle = L(0f, 2.5f, 0f);
            // the isle's ground in its own space, every 2 m (north up, x east): for placing things on it
            //   ~ sea   . beach (to 0.5 m)   , 0.5-1   : 1-1.8   + 1.8-2.6   # higher   O the middle
            for (int zz = 20; zz >= -20; zz -= 2)
            {
                StringBuilder row = new StringBuilder(zz.ToString().PadLeft(4) + " ");
                for (int xx = -20; xx <= 20; xx += 2)
                {
                    if (xx == 0 && zz == 0) { row.Append('O'); continue; }
                    float h = GroundY(isle.position + isle.rotation * new Vector3(xx, 0f, zz), sea) - sea;
                    row.Append(h < 0f ? '~' : h < 0.5f ? '.' : h < 1f ? ',' : h < 1.8f ? ':' : h < 2.6f ? '+' : '#');
                }
                note(row.ToString());
            }
            // and finer where asked ("grid:x:z"): the ground's height above the sea in tenths of a metre, every metre, 12 m
            // round (x, z), north up
            for (int i = 3; i < w.Length; i++)
            {
                string[] q = w[i].Split(':');
                float gx, gz;
                if (q.Length < 3 || q[0] != "grid" || !float.TryParse(q[1], NumberStyles.Float, CultureInfo.InvariantCulture, out gx) || !float.TryParse(q[2], NumberStyles.Float, CultureInfo.InvariantCulture, out gz)) continue;
                StringBuilder head = new StringBuilder("grid x:");
                for (int dx = -6; dx <= 6; dx++) head.Append((gx + dx).ToString("0", CultureInfo.InvariantCulture).PadLeft(4));
                note(head.ToString());
                for (int dz = 6; dz >= -6; dz--)
                {
                    StringBuilder row = new StringBuilder("z" + (gz + dz).ToString("0", CultureInfo.InvariantCulture).PadLeft(5) + " ");
                    for (int dx = -6; dx <= 6; dx++)
                    {
                        float h = GroundY(isle.position + isle.rotation * new Vector3(gx + dx, 0f, gz + dz), sea) - sea;
                        row.Append(h < 0f ? "   ~" : Mathf.RoundToInt(h * 10f).ToString().PadLeft(4));
                    }
                    note(row.ToString());
                }
            }
            bool shots = !only.Contains(" noshots"); // (only the real use, for a quick look at it)
            if (shots)
            {
            SetTime(0.5f);
            yield return new WaitForSecondsRealtime(3f);
            note("the isle at " + spot.ToString("F0") + ", turned " + isle.eulerAngles.y.ToString("F0") + "; " + builder.Built.Count + " static things");
            Gaps(isle.position, 26f, sea, note);
            for (int k = 0; k < 6; k++)
            {
                float a = k * 60f * Mathf.Deg2Rad;
                yield return Shot(dir, note, "a" + k + "_30m_" + (k * 60), L(30f * Mathf.Sin(a), 7f, 30f * Mathf.Cos(a)), middle);
            }
            for (int k = 0; k < 4; k++)
            {
                float a = (k * 90f + 45f) * Mathf.Deg2Rad;
                yield return Shot(dir, note, "b" + k + "_12m_" + (k * 90 + 45), L(12f * Mathf.Sin(a), 3.5f, 12f * Mathf.Cos(a)), L(0f, 2.8f, 0f));
            }
            yield return Shot(dir, note, "c_top", L(-6f, 40f, -6f), L(0f, 2f, 0f));
            for (int i = 3; i < w.Length; i++)
            {
                string[] q = w[i].Split(':');
                float x, z;
                if (q.Length < 3 || q[0] == "open" || q[0] == "solid" || q[0] == "grid" || !float.TryParse(q[1], NumberStyles.Float, CultureInfo.InvariantCulture, out x) || !float.TryParse(q[2], NumberStyles.Float, CultureInfo.InvariantCulture, out z)) continue;
                Vector3 at = L(x, 0f, z);
                Vector3 away = (at - L(0f, 0f, 0f));
                away.y = 0f;
                away = away.sqrMagnitude > 1f ? away.normalized : Vector3.forward;
                Vector3 side = Vector3.Cross(away, Vector3.up);
                Vector3 la = isle.InverseTransformDirection(away), ls = isle.InverseTransformDirection(side);
                Vector3 a1 = new Vector3(x, 0f, z) + la * 4.5f + ls * 2f, b1 = new Vector3(x, 0f, z) - la * 4f - ls * 1.5f;
                yield return Shot(dir, note, "d_" + q[0] + "_a", G(a1.x, 1.8f, a1.z), G(x, 0.7f, z));
                yield return Shot(dir, note, "d_" + q[0] + "_b", G(b1.x, 1.6f, b1.z), G(x, 0.7f, z));
                // and close, as a player stands by it (the checklist: sharp up close), from the inland side and the sea's
                Vector3 c1 = new Vector3(x, 0f, z) - la * 2f + ls * 0.5f, c2 = new Vector3(x, 0f, z) + la * 1.8f - ls * 0.6f;
                yield return Shot(dir, note, "d_" + q[0] + "_c", G(c1.x, 1.5f, c1.z), G(x, 0.4f, z));
                yield return Shot(dir, note, "d_" + q[0] + "_d", G(c2.x, 1.6f, c2.z), G(x, 0.5f, z));
            }
            foreach (float d in new[] { 60f, 150f })
                yield return Shot(dir, note, "e_sea_" + d.ToString("0"), L(d * 0.6f, 4f, d * 0.8f), middle);
            SetTime(0.02f);
            yield return new WaitForSecondsRealtime(3f);
            yield return Shot(dir, note, "f_night_30m", L(-18f, 6f, 24f), middle);
            yield return Shot(dir, note, "f_night_sea_60", L(36f, 4f, 48f), middle);
            }
            SetTime(-1f);
            // What stops a body at a thing ("solid:x:z"): its colliders, and a creature-sized body (a greydwarf's capsule,
            // 0.4 thick, 1.6 tall) pushed across it from four sides, low and high, from 5 m out: what it meets. (The user
            // saw a greydwarf in the boat's hull, tour 7.)
            for (int i = 3; i < w.Length; i++)
            {
                string[] q = w[i].Split(':');
                float x, z;
                if (q.Length < 3 || q[0] != "solid" || !float.TryParse(q[1], NumberStyles.Float, CultureInfo.InvariantCulture, out x) || !float.TryParse(q[2], NumberStyles.Float, CultureInfo.InvariantCulture, out z)) continue;
                Vector3 at = G(x, 0f, z);
                foreach (Collider k in Physics.OverlapSphere(at, 3f, ~0, QueryTriggerInteraction.Collide))
                {
                    if (k.GetComponentInParent<Character>() != null || k.GetComponentInParent<Heightmap>() != null || k.name.StartsWith("IoV_BakedGround")) continue;
                    MeshCollider mc = k as MeshCollider;
                    note("solid: " + k.transform.root.name + "/" + k.name + " " + k.GetType().Name + (mc != null ? (mc.sharedMesh != null ? " mesh " + mc.sharedMesh.vertexCount + " verts" + (mc.convex ? " convex" : "") : " NO MESH") : "") + " layer " + LayerMask.LayerToName(k.gameObject.layer) + (k.isTrigger ? " trigger" : "") + (k.enabled ? "" : " OFF"));
                }
                int mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");
                for (int s = 0; s < 4; s++)
                {
                    float a = s * 90f * Mathf.Deg2Rad;
                    Vector3 from = at + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 5f;
                    foreach (float lift in new[] { 0.45f, 1.0f })
                    {
                        Vector3 p0 = from + Vector3.up * (lift + 0.2f), p1 = from + Vector3.up * (lift + 1.2f);
                        RaycastHit hit;
                        Vector3 way = (at - from).normalized;
                        bool met = Physics.CapsuleCast(p0, p1, 0.2f, way, out hit, 10f, mask, QueryTriggerInteraction.Ignore);
                        note("solid: from " + (s * 90) + " deg, its feet " + lift.ToString("F2") + " m up: " + (met ? "stopped " + hit.distance.ToString("F1") + " m on by " + hit.collider.transform.root.name + "/" + hit.collider.name : "passed through"));
                    }
                }
            }
            // Real use (the checklist): "open:x:z" - the player walks up to the container nearest (x, z) from the isle's
            // middle, as one would, and stands there looking at it: what the game offers under the crosshair, and opening it.
            for (int i = 3; i < w.Length; i++)
            {
                string[] q = w[i].Split(':');
                float x, z;
                if (q.Length < 3 || q[0] != "open" || !float.TryParse(q[1], NumberStyles.Float, CultureInfo.InvariantCulture, out x) || !float.TryParse(q[2], NumberStyles.Float, CultureInfo.InvariantCulture, out z)) continue;
                Container box = null;
                foreach (Container k in Object.FindObjectsByType<Container>(FindObjectsSortMode.None))
                    if (box == null || Utils.DistanceXZ(k.transform.position, L(x, 0f, z)) < Utils.DistanceXZ(box.transform.position, L(x, 0f, z))) box = k;
                if (box == null || Utils.DistanceXZ(box.transform.position, L(x, 0f, z)) > 3f) { note("open: no container near " + x + ", " + z); continue; }
                // (from the isle's middle, or "open:x:z:out" from the sea: the boat's chest is reached from the beach)
                Vector3 toward = (q.Length > 3 && q[3] == "out" ? -1f : 1f) * (L(0f, 0f, 0f) - box.transform.position);
                toward.y = 0f;
                toward.Normalize();
                Vector3 stand = box.transform.position + toward * 1.7f;
                stand.y = Mathf.Max(GroundY(stand, sea), sea) + 0.1f;
                Traverse.Create(me).Field("m_debugFly").SetValue(false);
                me.SetGhostMode(false);
                if (GameCamera.instance != null) GameCamera.instance.enabled = true;
                me.TeleportTo(stand, Quaternion.LookRotation(-toward), false); // (a step, not a journey: the far one's loading screen was still up when it looked, tour 5)
                yield return new WaitForSecondsRealtime(6f);
                foreach (Renderer r in me.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
                Vector3 eye = me.GetEyePoint();
                me.SetLookDir((box.transform.position + toward * 0.45f + Vector3.up * 0.45f - eye).normalized, 0f); // (at its front, the part a player sees)
                yield return new WaitForSecondsRealtime(2f);
                // (the tour can't tilt the game's camera, so what the crosshair would meet is asked as the game asks it:
                // along the line from the player's eyes, and from the camera over the shoulder, to the chest's front,
                // the first thing the game's interact mask meets; tour 10's camera looked over it at the hill)
                int interact = Traverse.Create(me).Field("m_interactMask").GetValue<int>();
                Vector3 front = box.transform.position + toward * 0.45f + Vector3.up * 0.45f;
                GameObject hover = null;
                Vector3[] froms = { me.GetEyePoint(), me.GetEyePoint() + toward * 1.6f + Vector3.up * 0.7f };
                for (int f = 0; f < froms.Length; f++)
                {
                    Vector3 from = froms[f];
                    RaycastHit[] hits = Physics.RaycastAll(from, (front - from).normalized, 6f, interact, QueryTriggerInteraction.Ignore);
                    System.Array.Sort(hits, (h1, h2) => h1.distance.CompareTo(h2.distance));
                    GameObject first = null;
                    foreach (RaycastHit h in hits) if (h.collider.GetComponentInParent<Player>() == null) { first = h.collider.gameObject; break; }
                    note("open: from " + (f == 0 ? "the eyes" : "over the shoulder") + " the line meets " + (first != null ? first.transform.root.name + "/" + first.name : "nothing"));
                    if (first != null && first.GetComponentInParent<Container>() == box && hover == null) hover = first;
                }
                Container hovered = hover != null ? hover.GetComponentInParent<Container>() : null;
                note("open: standing " + Utils.DistanceXZ(me.transform.position, box.transform.position).ToString("F1") + " m from " + Utils.GetPrefabName(box.gameObject) + "; under the crosshair: " + (hover != null ? Utils.GetPrefabName(hover.transform.root.gameObject) + "/" + hover.name : "nothing") + (hovered == box ? " (the chest)" : " (NOT the chest)"));
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, "g_open_look.png"));
                yield return new WaitForSecondsRealtime(1f);
                if (hovered == box) Traverse.Create(me).Method("Interact", new[] { typeof(GameObject), typeof(bool), typeof(bool) }).GetValue(hover, false, false); // (the game's own, as the use key does)
                yield return new WaitForSecondsRealtime(1.5f);
                note("open: the chest " + (InventoryGui.IsVisible() ? "opened" : "did NOT open"));
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, "g_open_after.png"));
                yield return new WaitForSecondsRealtime(1f);
                if (InventoryGui.instance != null) InventoryGui.instance.Hide();
            }
        }

        // The ground (the game's terrain or our isle's mesh, not a piece) under a point; below the sea if none.
        static float GroundY(Vector3 p, float none)
        {
            float best = float.MinValue;
            foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(p.x, p.y + 200f, p.z), Vector3.down, 600f, LayerMask.GetMask("terrain", "static_solid"), QueryTriggerInteraction.Ignore))
            {
                bool isGround = hit.collider.GetComponentInParent<Heightmap>() != null || hit.collider.name.StartsWith("IoV_Ground") || hit.collider.name.StartsWith("IoV_BakedGround");
                if (isGround && hit.point.y > best) best = hit.point.y;
            }
            return best == float.MinValue ? none - 5f : best;
        }

        // Anything standing on the isle that hangs in the air: the ground under its drawn box's foot corners and middle,
        // against the box's bottom (more than 0.35 m below it at any of them: told, with how much).
        static void Gaps(Vector3 centre, float radius, float sea, System.Action<string> note)
        {
            int bad = 0, seen = 0;
            HashSet<GameObject> done = new HashSet<GameObject>();
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || r is ParticleSystemRenderer || r.GetComponentInParent<Character>() != null) continue;
                if (Utils.DistanceXZ(r.bounds.center, centre) > radius) continue;
                Transform top = r.transform;
                while (top.parent != null && top.parent.GetComponent<IsleBuilder>() == null && top.parent.name != "IoV_IsleStatic" && top.GetComponent<ZNetView>() == null) top = top.parent;
                if (top.name.StartsWith("IoV_BakedGround") || top.name.StartsWith("IoV_Ground") || r.GetComponentInParent<Heightmap>() != null) continue;
                if (!done.Add(top.gameObject)) continue;
                Bounds b = new Bounds(r.bounds.center, Vector3.zero);
                foreach (Renderer o in top.GetComponentsInChildren<Renderer>()) if (o.enabled && !(o is ParticleSystemRenderer)) b.Encapsulate(o.bounds);
                if (b.size.y > 12f) continue; // (a tree)
                seen++;
                float worst = 0f;
                Vector3 ex = b.extents * 0.8f;
                foreach (Vector3 c in new[] { b.center, b.center + new Vector3(ex.x, 0, ex.z), b.center + new Vector3(-ex.x, 0, ex.z), b.center + new Vector3(ex.x, 0, -ex.z), b.center + new Vector3(-ex.x, 0, -ex.z) })
                {
                    float g = Mathf.Max(GroundY(c, sea), sea - 0.3f);
                    worst = Mathf.Max(worst, b.min.y - g);
                }
                if (worst > 0.35f) { bad++; note("  hangs " + worst.ToString("F2") + " m: " + Utils.GetPrefabName(top.gameObject) + " at " + (b.center - centre).ToString("F1")); }
            }
            note("gaps: " + bad + " of " + seen + " things hang over the ground");
        }

        static void SetTime(float t)
        {
            if (EnvMan.instance == null) return;
            EnvMan.instance.m_debugTimeOfDay = t >= 0f;
            EnvMan.instance.m_debugTime = Mathf.Max(0f, t);
            EnvMan.instance.m_debugEnv = t >= 0f ? "Clear" : "";
        }

        static System.Collections.IEnumerator Shot(string dir, System.Action<string> note, string name, Vector3 from, Vector3 at)
        {
            if (GameCamera.instance != null) GameCamera.instance.enabled = false;
            Camera cam = Utils.GetMainCamera();
            if (cam == null) yield break;
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
            yield return new WaitForSecondsRealtime(3f); // (the textures stream in: at 1.5 s close looks were still blurred)
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
            yield return new WaitForSecondsRealtime(0.8f);
            note("  " + name);
        }

        // Every prefab the game knows, with what it is and how big (designing isles from the game's own things):
        // name, networked, piece, building (WearNTear), pickable, container, light, its drawn size, its location if a part
        // of none; to <drafts folder>/prefabs.tsv.
        internal static void DumpPrefabs(System.Action<string> note)
        {
            if (ZNetScene.instance == null) { note("no ZNetScene"); return; }
            List<string> rows = new List<string> { "name\tnetworked\tpiece\twearntear\tpickable\tcontainer\tlight\tsize_x\tsize_y\tsize_z" };
            foreach (GameObject p in ZNetScene.instance.m_prefabs)
            {
                if (p == null) continue;
                Bounds b = new Bounds(Vector3.zero, Vector3.zero);
                bool any = false;
                foreach (Renderer r in p.GetComponentsInChildren<Renderer>(true))
                {
                    if (r is ParticleSystemRenderer) continue;
                    MeshFilter f = r.GetComponent<MeshFilter>();
                    Bounds m = f != null && f.sharedMesh != null ? f.sharedMesh.bounds : r.localBounds;
                    Vector3 c = p.transform.InverseTransformPoint(r.transform.TransformPoint(m.center));
                    Vector3 s = Vector3.Scale(m.size, r.transform.lossyScale);
                    Bounds w = new Bounds(c, s);
                    if (!any) { b = w; any = true; } else b.Encapsulate(w);
                }
                rows.Add(p.name + "\t" + (p.GetComponent<ZNetView>() != null ? 1 : 0) + "\t" + (p.GetComponent<Piece>() != null ? 1 : 0) + "\t" + (p.GetComponent<WearNTear>() != null ? 1 : 0) + "\t" +
                    (p.GetComponentInChildren<Pickable>(true) != null ? 1 : 0) + "\t" + (p.GetComponentInChildren<Container>(true) != null ? 1 : 0) + "\t" + (p.GetComponentInChildren<Light>(true) != null ? 1 : 0) + "\t" +
                    N(b.size.x) + "\t" + N(b.size.y) + "\t" + N(b.size.z));
            }
            rows.Sort(System.StringComparer.OrdinalIgnoreCase);
            Directory.CreateDirectory(Folder);
            string to = Path.Combine(Folder, "prefabs.tsv");
            File.WriteAllLines(to, rows.ToArray(), new UTF8Encoding(false));
            note(rows.Count - 1 + " prefabs into " + to);
        }

        // The nearest isle (3.0.0's) rebuilt from its draft as it is on disk now: its networked things (marked with its
        // place) destroyed and made again as the server would, its builder's static things rebuilt.
        internal static void Reload(Terminal context)
        {
            Player me = Player.m_localPlayer;
            if (me == null || ZNetScene.instance == null) { context.AddString("no player"); return; }
            LocationProxy nearest = null;
            IsleBuilder builder = null;
            float best = 150f;
            foreach (IsleBuilder b in Object.FindObjectsByType<IsleBuilder>(FindObjectsSortMode.None))
            {
                float d = Utils.DistanceXZ(b.transform.position, me.transform.position);
                if (d < best) { best = d; builder = b; nearest = b.GetComponentInParent<LocationProxy>(); }
            }
            if (builder == null || nearest == null || builder.design == null) { context.AddString("no isle within 150 m"); return; }
            IsleDesign design = builder.design;
            IsletBuilder.ReadIsleDraft(design);
            Vector3 pos = nearest.transform.position;
            Quaternion rot = nearest.transform.rotation;
            ZNetView proxyView = nearest.GetComponent<ZNetView>();
            int seed = proxyView != null && proxyView.GetZDO() != null ? proxyView.GetZDO().GetInt(ZDOVars.s_seed, 0) : 0;
            int place = IsleWork.Place(pos), gone = 0;
            foreach (ZNetView view in Object.FindObjectsByType<ZNetView>(FindObjectsSortMode.None))
            {
                ZDO zdo = view != null ? view.GetZDO() : null;
                if (zdo == null || zdo.GetInt(IsleWork.Key, 0) != place) continue;
                view.ClaimOwnership();
                ZNetScene.instance.Destroy(view.gameObject);
                gone++;
            }
            int made = IsleWork.MakeNetworked(design, seed, pos, rot, false, null, false);
            builder.Rebuild();
            context.AddString("Reloaded " + design.Name + ": " + gone + " networked things removed, " + made + " made; " + design.Static.Count + " static ones rebuilding; " + design.Cores.Count + " cores");
            Plugin.Log.LogInfo("iov_reload " + design.Name + ": " + gone + " removed, " + made + " made, " + design.Static.Count + " static");
        }

        static string N(float v) { return (Mathf.Abs(v) < 0.0005f ? 0f : v).ToString("0.###", CultureInfo.InvariantCulture); }

        // Everything networked within the radius of the islet you stand on (or of you, if none), as a draft: its place
        // and turn in the islet's own space, its height above the ground under it. Creatures, players, dropped items,
        // ships and the islet's own proxy are left out; "mine" keeps only what a player built (Infinity Hammer sets the
        // creator unless its "No creator" is on).
        internal static void Capture(string name, float radius, bool mineOnly, Terminal context)
        {
            Player me = Player.m_localPlayer;
            if (me == null || ZNetScene.instance == null || ZoneSystem.instance == null) { context.AddString("no player"); return; }
            Vector3 centre = me.transform.position;
            Quaternion turn = Quaternion.identity;
            string islet = "(none: around you)";
            float best = 80f;
            foreach (ZoneSystem.LocationInstance i in ZoneSystem.instance.GetLocationList())
            {
                if (i.m_location == null || !i.m_location.m_prefabName.StartsWith("IoV")) continue;
                float d = Utils.DistanceXZ(i.m_position, me.transform.position);
                if (d < best) { best = d; centre = i.m_position; islet = i.m_location.m_prefabName; }
            }
            foreach (LocationProxy proxy in Object.FindObjectsByType<LocationProxy>(FindObjectsSortMode.None))
                if (Utils.DistanceXZ(proxy.transform.position, centre) < 1f) { turn = proxy.transform.rotation; break; }
            Quaternion back = Quaternion.Inverse(turn);
            int ground = LayerMask.GetMask("terrain", "static_solid");
            List<string> lines = new List<string>();
            int left = 0;
            foreach (ZNetView view in Object.FindObjectsByType<ZNetView>(FindObjectsSortMode.None))
            {
                if (view == null || !view.IsValid()) continue;
                GameObject go = view.gameObject;
                Vector3 p = go.transform.position;
                if (Utils.DistanceXZ(p, centre) > radius) continue;
                if (go.GetComponent<Character>() != null || go.GetComponent<ItemDrop>() != null || go.GetComponent<Ship>() != null || go.GetComponent<LocationProxy>() != null) { left++; continue; }
                // (and what only passes: a sound, a spark, a bird, anything that destroys itself; the first try caught a
                // fight's 34 hit sounds and sparks)
                string pn = Utils.GetPrefabName(go).ToLowerInvariant();
                if (pn.StartsWith("_") || pn.StartsWith("sfx_") || pn.StartsWith("vfx_") || pn.StartsWith("fx_") || go.GetComponent<TimedDestruction>() != null || go.GetComponent<RandomFlyingBird>() != null || go.GetComponent<ZSFX>() != null) { left++; continue; }
                if (mineOnly)
                {
                    Piece piece = go.GetComponent<Piece>();
                    if (piece == null || piece.GetCreator() == 0L) { left++; continue; }
                }
                string prefab = Utils.GetPrefabName(go);
                // the ground under it: the highest hit that is ground (the game's terrain or our islet's mesh), not a piece
                float groundY = centre.y;
                foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(p.x, p.y + 200f, p.z), Vector3.down, 600f, ground, QueryTriggerInteraction.Ignore))
                {
                    bool isGround = hit.collider.GetComponentInParent<Heightmap>() != null || hit.collider.name.StartsWith("IoV_Ground") || hit.collider.name.StartsWith("IoV_BakedGround");
                    if (isGround && (groundY == centre.y || hit.point.y > groundY)) groundY = hit.point.y;
                }
                Vector3 local = back * (p - centre);
                Quaternion rot = back * go.transform.rotation;
                Vector3 s = go.transform.localScale;
                string kind = go.GetComponent<Pickable>() != null ? "pickable" : "prop";
                StringBuilder b = new StringBuilder();
                b.Append("    {\"kind\": \"").Append(kind).Append("\", \"prefab\": \"").Append(prefab).Append("\", \"x\": ").Append(N(local.x)).Append(", \"y\": 0, \"z\": ").Append(N(local.z));
                b.Append(", \"yaw\": ").Append(N(rot.eulerAngles.y)).Append(", \"qx\": ").Append(N(rot.x)).Append(", \"qy\": ").Append(N(rot.y)).Append(", \"qz\": ").Append(N(rot.z)).Append(", \"qw\": ").Append(N(rot.w));
                b.Append(", \"aboveGround\": ").Append(N(p.y - groundY));
                if ((s - Vector3.one).sqrMagnitude > 1e-6f) b.Append(", \"sx\": ").Append(N(s.x)).Append(", \"sy\": ").Append(N(s.y)).Append(", \"sz\": ").Append(N(s.z));
                b.Append("}");
                lines.Add(b.ToString());
            }
            lines.Sort(System.StringComparer.Ordinal); // (the same layout writes the same file: diffs show what changed)
            StringBuilder file = new StringBuilder();
            file.Append("{\n  \"name\": \"").Append(name).Append("\",\n  \"islet\": \"").Append(name).Append("\",\n  \"rev\": 1,\n  \"tool\": \"iov_capture\",\n");
            file.Append("  \"captured\": \"").Append(islet).Append(" r ").Append(N(radius)).Append(mineOnly ? " mine" : " all").Append("\",\n");
            file.Append("  \"count\": ").Append(lines.Count).Append(",\n  \"objects\": [\n");
            for (int i = 0; i < lines.Count; i++) file.Append(lines[i]).Append(i < lines.Count - 1 ? ",\n" : "\n");
            file.Append("  ]\n}\n");
            Directory.CreateDirectory(Folder);
            string to = Path.Combine(Folder, name + ".json");
            File.WriteAllText(to, file.ToString(), new UTF8Encoding(false));
            context.AddString("Captured " + lines.Count + " objects (" + left + " left out) around " + islet + " into " + to);
            Plugin.Log.LogInfo("iov_capture: " + lines.Count + " objects around " + islet + " (r " + N(radius) + (mineOnly ? ", mine" : "") + ") into " + to);
        }
    }

    [HarmonyPatch(typeof(Terminal), "InitTerminal")]
    static class DevDraftCommands
    {
        static void Postfix()
        {
            new Terminal.ConsoleCommand("iov_capture",
                "<name> [radius 40] [mine] - IslandsOfValheim (development): write what stands on the islet you're on (in its own space) to a draft on disk; mine: only what a player built",
                args =>
                {
                    if (args.Length < 2) { args.Context.AddString("iov_capture <name> [radius] [mine]"); return; }
                    float r = 40f;
                    if (args.Length > 2) float.TryParse(args[2], NumberStyles.Float, CultureInfo.InvariantCulture, out r);
                    bool mine = args.Length > 3 && args[3].ToLowerInvariant() == "mine";
                    DevDrafts.Capture(args[1], Mathf.Clamp(r, 2f, 300f), mine, args.Context);
                }, true);

            new Terminal.ConsoleCommand("iov_reload",
                "- IslandsOfValheim (development, test worlds only): the nearest isle built again from its draft on disk, in place: its networked things removed and made again, its static ones rebuilt (its ground needs a restart)",
                args => DevDrafts.Reload(args.Context), true);

            new Terminal.ConsoleCommand("iov_drafts",
                "- IslandsOfValheim (development): where the drafts are read from and written to",
                args => args.Context.AddString("Drafts folder: " + DevDrafts.Folder + " (set by the first line of BepInEx/config/IoV_drafts.txt)"), true);
        }
    }
}
#endif
