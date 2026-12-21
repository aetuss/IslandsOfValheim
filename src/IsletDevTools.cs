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
            //   = sea deeper than 2.5 m   - 1 to 2.5 m deep   ~ shallows   . beach (to 0.5 m)   , 0.5-1   : 1-1.8   + 1.8-2.6   # higher   O the middle
            for (int zz = 20; zz >= -20; zz -= 2)
            {
                StringBuilder row = new StringBuilder(zz.ToString().PadLeft(4) + " ");
                for (int xx = -20; xx <= 20; xx += 2)
                {
                    if (xx == 0 && zz == 0) { row.Append('O'); continue; }
                    float h = GroundY(isle.position + isle.rotation * new Vector3(xx, 0f, zz), sea) - sea;
                    row.Append(h < -2.5f ? '=' : h < -1f ? '-' : h < 0f ? '~' : h < 0.5f ? '.' : h < 1f ? ',' : h < 1.8f ? ':' : h < 2.6f ? '+' : '#');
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
                        row.Append(Mathf.RoundToInt(h * 10f).ToString().PadLeft(4)); // (below the sea: its depth, minus)
                    }
                    note(row.ToString());
                }
            }
            // A rock's shape measured ("probe:x:z:top"), for our models to be fitted to it (the eagle pillar's climb):
            // round the up axis at (x, z), every 5 degrees and every half metre up to top (above the sea), how far out
            // its face is (rays in from 20 m out; static things only, not the ground); and its top's heights on a
            // half-metre grid 8 m round. To <drafts folder>/probe_<location>.tsv, in the isle's own space.
            for (int i = 3; i < w.Length; i++)
            {
                string[] q = w[i].Split(':');
                float px, pz, ptop;
                if (q.Length < 4 || q[0] != "probe" || !float.TryParse(q[1], NumberStyles.Float, CultureInfo.InvariantCulture, out px) || !float.TryParse(q[2], NumberStyles.Float, CultureInfo.InvariantCulture, out pz) || !float.TryParse(q[3], NumberStyles.Float, CultureInfo.InvariantCulture, out ptop)) continue;
                int solid = LayerMask.GetMask("static_solid", "Default", "piece");
                StringBuilder tsv = new StringBuilder("# kind\th or x\tangle or z\tr or y (the isle's space, heights above the sea)\n");
                int faces = 0;
                for (float h = 0f; h <= ptop + 0.01f; h += 0.5f)
                    for (int a = 0; a < 360; a += 5)
                    {
                        Vector3 dirL = new Vector3(Mathf.Sin(a * Mathf.Deg2Rad), 0f, Mathf.Cos(a * Mathf.Deg2Rad));
                        Vector3 from = L(px, h, pz) + isle.rotation * dirL * 20f;
                        float r = 0f;
                        RaycastHit[] hits = Physics.RaycastAll(from, -(isle.rotation * dirL), 20f, solid, QueryTriggerInteraction.Ignore);
                        System.Array.Sort(hits, (h1, h2) => h1.distance.CompareTo(h2.distance));
                        foreach (RaycastHit hh in hits)
                        {
                            if (hh.collider.GetComponentInParent<Heightmap>() != null || hh.collider.name.StartsWith("IoV_BakedGround") || hh.collider.GetComponentInParent<Character>() != null) continue;
                            r = 20f - hh.distance;
                            break;
                        }
                        tsv.Append("face\t").Append(h.ToString("0.0", CultureInfo.InvariantCulture)).Append('\t').Append(a).Append('\t').Append(r.ToString("0.000", CultureInfo.InvariantCulture)).Append('\n');
                        if (r > 0f) faces++;
                    }
                for (float gx = -8f; gx <= 8.01f; gx += 0.5f)
                    for (float gz = -8f; gz <= 8.01f; gz += 0.5f)
                    {
                        Vector3 from = L(px + gx, ptop + 30f, pz + gz);
                        RaycastHit hh;
                        if (Physics.Raycast(from, Vector3.down, out hh, ptop + 40f, solid, QueryTriggerInteraction.Ignore) && hh.collider.GetComponentInParent<Heightmap>() == null && !hh.collider.name.StartsWith("IoV_BakedGround"))
                            tsv.Append("top\t").Append(gx.ToString("0.0", CultureInfo.InvariantCulture)).Append('\t').Append(gz.ToString("0.0", CultureInfo.InvariantCulture)).Append('\t').Append((hh.point.y - sea).ToString("0.000", CultureInfo.InvariantCulture)).Append('\n');
                    }
                string probeFile = Path.Combine(DevDrafts.Folder ?? dir, "probe_" + location + ".tsv");
                File.WriteAllText(probeFile, tsv.ToString());
                note("probe: " + faces + " face points; to " + probeFile);
            }
            Gaps(isle.position, 26f, sea, note); // (always: what hangs, and where the tall things stand)
            bool shots = !only.Contains(" noshots"); // (only the real use, for a quick look at it)
            if (shots)
            {
            SetTime(0.5f);
            yield return new WaitForSecondsRealtime(3f);
            note("the isle at " + spot.ToString("F0") + ", turned " + isle.eulerAngles.y.ToString("F0") + "; " + builder.Built.Count + " static things");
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
                if (q.Length < 3 || q[0] == "open" || q[0] == "solid" || q[0] == "grid" || q[0] == "probe" || q[0] == "walk" || q[0] == "leap" || !float.TryParse(q[1], NumberStyles.Float, CultureInfo.InvariantCulture, out x) || !float.TryParse(q[2], NumberStyles.Float, CultureInfo.InvariantCulture, out z)) continue;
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
            // Real use (the checklist), the climb ("walk:<file>", models/data/<file>.tsv: x, height over the sea, z in the
            // isle's space): the player walks it on their own feet, the game's walking, from one point to the next, no
            // flying, no teleport; told how far they got, how long it took, and any fall (a point's height lost by
            // more than 2 m). Pictures at the start, halfway and the end.
            for (int i = 3; i < w.Length; i++)
            {
                string[] q = w[i].Split(':');
                if (q.Length < 2 || q[0] != "walk") continue;
                string file = Path.Combine(Path.Combine(Path.Combine(Path.Combine(DevDrafts.Folder, ".."), "models"), "data"), q[1] + ".tsv");
                if (!File.Exists(file)) { note("walk: no " + file); continue; }
                List<Vector3> pts = new List<Vector3>();
                List<bool> jumpAt = new List<bool>();
                float wox = 0f, woz = 0f; // ("walk:file:x:z": its line drawn round a thing standing at x, z)
                if (q.Length >= 4) { float.TryParse(q[2], NumberStyles.Float, CultureInfo.InvariantCulture, out wox); float.TryParse(q[3], NumberStyles.Float, CultureInfo.InvariantCulture, out woz); }
                foreach (string line in File.ReadAllLines(file))
                {
                    string[] c = line.Split('\t');
                    float x, y, z;
                    if (c.Length >= 3 && float.TryParse(c[0], NumberStyles.Float, CultureInfo.InvariantCulture, out x) && float.TryParse(c[1], NumberStyles.Float, CultureInfo.InvariantCulture, out y) && float.TryParse(c[2], NumberStyles.Float, CultureInfo.InvariantCulture, out z))
                    {
                        pts.Add(L(x + wox, y, z + woz));
                        jumpAt.Add(c.Length >= 4 && c[3].Trim() == "jump"); // (a ladder or a step a player jumps up, as players do)
                    }
                }
                // (an isle's guards fought first, as a player would before climbing to their chest: they're taken away, so
                // the walk tests the way, not the fight; the ruin's greydwarfs blocked the first walk, 2026-12-21)
                int cleared = 0;
                foreach (Character c in Object.FindObjectsByType<Character>(FindObjectsSortMode.None))
                    if (c != null && !c.IsPlayer() && Vector3.Distance(c.transform.position, isle.position) < 60f && c.GetComponent<ZNetView>() != null) { c.GetComponent<ZNetView>().ClaimOwnership(); ZNetScene.instance.Destroy(c.gameObject); cleared++; }
                if (cleared > 0) note("walk: " + cleared + " creatures on the isle cleared first (as after the fight)");
                Traverse.Create(me).Field("m_debugFly").SetValue(false);
                me.SetGhostMode(false);
                if (GameCamera.instance != null) GameCamera.instance.enabled = true;
                foreach (Renderer r in me.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
                PlayerController pc = me.GetComponent<PlayerController>();
                if (pc != null) pc.enabled = false; // (its own feet, steered here: the controller would set them still with no keys pressed)
                Vector3 start = pts[0];
                start.y = Mathf.Max(GroundY(start, sea), sea) + 0.2f;
                me.TeleportTo(start, Quaternion.LookRotation(pts[1] - pts[0]), false);
                yield return new WaitForSecondsRealtime(5f);
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, "h_walk_start.png"));
                float began = Time.time, highest = me.transform.position.y;
                int reached = 0, falls = 0;
                bool stuck = false;
                for (int k = 1; k < pts.Count && !stuck; k++)
                {
                    float until = Time.time + 9f, lastMoved = Time.time;
                    Vector3 lastPos = me.transform.position;
                    while (true)
                    {
                        if ((me.transform.position - lastPos).magnitude > 0.15f) { lastPos = me.transform.position; lastMoved = Time.time; }
                        Vector3 to = pts[k] - me.transform.position;
                        Vector3 flat = new Vector3(to.x, 0f, to.z);
                        if (flat.magnitude < 0.7f && Mathf.Abs(to.y) < 1.6f) break;
                        if (Time.time > until) { stuck = true; break; }
                        // (the game's own walking: "forward held", the way its controller says it, every physics step;
                        // the move direction set straight was overwritten, tour 3 of the pillar stood still)
                        me.SetLookDir(flat.normalized, 0f);
                        Drive(me, new Vector3(0f, 0f, 1f), jumpAt[k] && Time.time - lastMoved > 0.4f);
                        highest = Mathf.Max(highest, me.transform.position.y);
                        if (highest - me.transform.position.y > 2f) { falls++; highest = me.transform.position.y; note("walk: FELL at point " + k + ", now " + (me.transform.position.y - sea).ToString("F1") + " m over the sea"); }
                        yield return new WaitForFixedUpdate();
                    }
                    if (!stuck) reached = k;
                    if (k == pts.Count / 2) ScreenCapture.CaptureScreenshot(Path.Combine(dir, "h_walk_half.png"));
                }
                Drive(me, Vector3.zero);
                yield return new WaitForSecondsRealtime(1.5f);
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, "h_walk_end.png"));
                note("walk: " + reached + " of " + (pts.Count - 1) + " points in " + (Time.time - began).ToString("F0") + " s" + (stuck ? ", STUCK before point " + (reached + 1) + " at " + (me.transform.position.y - sea).ToString("F1") + " m over the sea, " + Utils.DistanceXZ(me.transform.position, pts[reached + 1]).ToString("F1") + " m from it" : ", all the way") + "; " + falls + " falls; ends " + (me.transform.position.y - sea).ToString("F1") + " m over the sea");
                yield return new WaitForSecondsRealtime(1f);
                // what lies there to pick up, picked as a player does: looked at (the first thing on the line from the
                // eyes), then the game's own use
                int interactMask = Traverse.Create(me).Field("m_interactMask").GetValue<int>();
                foreach (Pickable p in Object.FindObjectsByType<Pickable>(FindObjectsSortMode.None))
                {
                    if (Vector3.Distance(p.transform.position, me.transform.position) > 3.5f) continue;
                    Vector3 eye = me.GetEyePoint(), aim = p.transform.position + Vector3.up * 0.05f;
                    me.SetLookDir((aim - eye).normalized, 0f);
                    yield return new WaitForSecondsRealtime(0.5f);
                    RaycastHit[] hits = Physics.RaycastAll(eye, (aim - eye).normalized, 4f, interactMask, QueryTriggerInteraction.Ignore);
                    System.Array.Sort(hits, (h1, h2) => h1.distance.CompareTo(h2.distance));
                    GameObject first = null;
                    foreach (RaycastHit h in hits) if (h.collider.GetComponentInParent<Player>() == null) { first = h.collider.gameObject; break; }
                    bool seen = first != null && first.GetComponentInParent<Pickable>() == p;
                    int before = me.GetInventory().CountItems(null);
                    if (seen) Traverse.Create(me).Method("Interact", new[] { typeof(GameObject), typeof(bool), typeof(bool) }).GetValue(first, false, false);
                    yield return new WaitForSecondsRealtime(1.5f);
                    note("pick: " + Utils.GetPrefabName(p.gameObject) + " " + Vector3.Distance(p.transform.position, me.transform.position).ToString("F1") + " m off: " + (seen ? "looked at" : "the line meets " + (first != null ? first.transform.root.name + "/" + first.name : "nothing")) + "; " + (me.GetInventory().CountItems(null) > before ? "picked, the inventory " + before + " -> " + me.GetInventory().CountItems(null) : "NOT picked"));
                }
                // and a chest there, opened as a player opens one: looked at, the game's use
                foreach (Container k in Object.FindObjectsByType<Container>(FindObjectsSortMode.None))
                {
                    if (Vector3.Distance(k.transform.position, me.transform.position) > 3.5f) continue;
                    Vector3 eye = me.GetEyePoint(), aim = k.transform.position + Vector3.up * 0.35f;
                    me.SetLookDir((aim - eye).normalized, 0f);
                    yield return new WaitForSecondsRealtime(0.5f);
                    RaycastHit[] hits = Physics.RaycastAll(eye, (aim - eye).normalized, 4f, interactMask, QueryTriggerInteraction.Ignore);
                    System.Array.Sort(hits, (h1, h2) => h1.distance.CompareTo(h2.distance));
                    GameObject first = null;
                    foreach (RaycastHit h in hits) if (h.collider.GetComponentInParent<Player>() == null) { first = h.collider.gameObject; break; }
                    bool seen = first != null && first.GetComponentInParent<Container>() == k;
                    if (seen) Traverse.Create(me).Method("Interact", new[] { typeof(GameObject), typeof(bool), typeof(bool) }).GetValue(first, false, false);
                    yield return new WaitForSecondsRealtime(1.5f);
                    bool opened = InventoryGui.IsVisible();
                    if (opened) ScreenCapture.CaptureScreenshot(Path.Combine(dir, "h_chest_open.png"));
                    yield return new WaitForSecondsRealtime(0.8f);
                    note("chest: " + Utils.GetPrefabName(k.gameObject) + " " + Vector3.Distance(k.transform.position, me.transform.position).ToString("F1") + " m off: " + (seen ? "looked at" : "the line meets " + (first != null ? first.transform.root.name + "/" + first.name : "nothing")) + "; " + (opened ? "opened, " + k.GetInventory().NrOfItems() + " things in it" : "NOT opened"));
                    if (InventoryGui.instance != null) InventoryGui.instance.Hide();
                }
                // and the nest from beside it, where the player stands
                if (GameCamera.instance != null) GameCamera.instance.enabled = false;
                Vector3 nest = pts[pts.Count - 1];
                yield return Shot(dir, note, "h_nest_a", nest + new Vector3(3.5f, 2.6f, 2.5f), nest);
                yield return Shot(dir, note, "h_nest_b", nest + new Vector3(-3f, 1.8f, -3.2f), nest);
                yield return Shot(dir, note, "h_view_down", nest + new Vector3(0.5f, 1.5f, 0.5f), nest + new Vector3(8f, -20f, 8f));
                if (pc != null) pc.enabled = true;
            }
            // The leap (the user's choice: from the top into the sea, 2026-12-20): "leap:x:y:z:deg" - the player set down at
            // (x, height over the sea, z), no god's protection, walks on the way deg (a compass's) off whatever they stand
            // on and down: their health before and after, where they come down (in the water?), how far they fell.
            for (int i = 3; i < w.Length; i++)
            {
                string[] q = w[i].Split(':');
                float lx, ly, lz, ldeg;
                if (q.Length < 5 || q[0] != "leap" || !float.TryParse(q[1], NumberStyles.Float, CultureInfo.InvariantCulture, out lx) || !float.TryParse(q[2], NumberStyles.Float, CultureInfo.InvariantCulture, out ly) || !float.TryParse(q[3], NumberStyles.Float, CultureInfo.InvariantCulture, out lz) || !float.TryParse(q[4], NumberStyles.Float, CultureInfo.InvariantCulture, out ldeg)) continue;
                Traverse.Create(me).Field("m_debugFly").SetValue(false);
                me.SetGhostMode(false);
                if (GameCamera.instance != null) GameCamera.instance.enabled = true;
                foreach (Renderer r in me.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
                PlayerController lpc = me.GetComponent<PlayerController>();
                if (lpc != null) lpc.enabled = false;
                Vector3 way = isle.rotation * new Vector3(Mathf.Sin(ldeg * Mathf.Deg2Rad), 0f, Mathf.Cos(ldeg * Mathf.Deg2Rad));
                me.TeleportTo(L(lx, ly + 0.2f, lz), Quaternion.LookRotation(way), false);
                yield return new WaitForSecondsRealtime(5f);
                me.SetGodMode(false);
                me.SetHealth(me.GetMaxHealth());
                yield return new WaitForSecondsRealtime(0.5f);
                float hp0 = me.GetHealth(), top = me.transform.position.y;
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, "i_leap_before.png"));
                float until = Time.time + 12f;
                bool wet = false;
                while (Time.time < until && !wet)
                {
                    me.SetLookDir(way, 0f);
                    Drive(me, new Vector3(0f, 0f, 1f));
                    if (me.InWater()) wet = true;
                    yield return new WaitForFixedUpdate();
                }
                Drive(me, Vector3.zero);
                yield return new WaitForSecondsRealtime(2.5f);
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, "i_leap_after.png"));
                float depth = sea - GroundY(me.transform.position, sea - 50f);
                note("leap: from " + (top - sea).ToString("F1") + " m over the sea; " + (wet ? "came down in the water, " + depth.ToString("F1") + " m deep there" : "did NOT reach the water") + "; health " + hp0.ToString("F0") + " -> " + me.GetHealth().ToString("F0") + (me.GetHealth() < hp0 - 0.5f ? " (HURT)" : " (unhurt)") + "; " + Utils.DistanceXZ(me.transform.position, L(lx, 0f, lz)).ToString("F1") + " m out from where it started");
                me.SetGodMode(true);
                me.SetHealth(me.GetMaxHealth());
                if (lpc != null) lpc.enabled = true;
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

        // The player's controls as its controller gives them (Player.SetControls: the move as keys held, relative to where
        // it looks; nothing else pressed).
        static System.Reflection.MethodInfo setControls;
        static void Drive(Player me, Vector3 move, bool jump = false)
        {
            if (setControls == null) setControls = AccessTools.Method(typeof(Player), "SetControls");
            System.Reflection.ParameterInfo[] ps = setControls.GetParameters();
            object[] args = new object[ps.Length];
            for (int i = 0; i < ps.Length; i++) args[i] = ps[i].ParameterType == typeof(Vector3) ? (object)move : ps[i].ParameterType == typeof(bool) ? (object)(jump && ps[i].Name == "jump") : null;
            setControls.Invoke(me, args);
        }

        // The ground (the game's terrain or our isle's mesh, not a piece) under a point; below the sea if none.
        static float GroundY(Vector3 p, float none)
        {
            float best = float.MinValue;
            foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(p.x, p.y + 200f, p.z), Vector3.down, 600f, LayerMask.GetMask("terrain", "static_solid"), QueryTriggerInteraction.Ignore))
            {
                bool isGround = hit.collider.GetComponentInParent<Heightmap>() != null || hit.collider.name.StartsWith("IoV_Ground") || hit.collider.name.StartsWith("IoV_BakedGround") || hit.collider.name.StartsWith("IoV_Islet");
                if (isGround && hit.point.y > best) best = hit.point.y;
            }
            return best == float.MinValue ? none - 5f : best;
        }

        // Anything standing on the isle that hangs in the air: the ground under its drawn box's foot corners and middle,
        // against the box's bottom (more than 0.35 m below it at any of them: told, with how much).
        static void Gaps(Vector3 centre, float radius, float sea, System.Action<string> note, Quaternion turn = default(Quaternion))
        {
            if (turn.w == 0f && turn.x == 0f && turn.y == 0f && turn.z == 0f) turn = Quaternion.identity;
            int bad = 0, seen = 0, leaning = 0;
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
                if (b.size.y > 12f) continue; // (a tree, a pillar)
                seen++;
                float worst = 0f;
                Vector3 ex = b.extents * 0.8f;
                // (a plant by its stem only: a bush's or a sapling's leaves over a slope are higher on its low side, as
                // they grow; the first gaps on the dressed isles were those)
                string what = Utils.GetPrefabName(top.gameObject);
                bool plant = System.Text.RegularExpressions.Regex.IsMatch(what, "Bush|shrub|Beech|Birch|Oak|Pine|Fir|Raspberry|Blueberry|Pickable");
                foreach (Vector3 c in plant ? new[] { b.center } : new[] { b.center, b.center + new Vector3(ex.x, 0, ex.z), b.center + new Vector3(-ex.x, 0, ex.z), b.center + new Vector3(ex.x, 0, -ex.z), b.center + new Vector3(-ex.x, 0, -ex.z) })
                {
                    float g = Mathf.Max(GroundY(c, sea), sea - 0.3f);
                    worst = Mathf.Max(worst, b.min.y - g);
                }
                // (12-22: touching something at one corner had passed for standing: the user found the bench, the wood and the
                // net that hung by the other end. Each foot corner of a thing of ours is felt for what is under it.)
                if (!IsleVanilla.Made.Contains(top.gameObject) && !System.Text.RegularExpressions.Regex.IsMatch(what, "Bush|shrub|Beech|Birch|Oak|Fir|Rasp|Pickable|^[Rr]ock|stone$|highstone|widestone|wood_floor|wood_pole2|SmokeBall|Seagal|Crow|Fishing|Spawner"))
                {
                    float hang = Corners(top, sea);
                    if (hang > 0.22f) { bad++; note("  HANGS " + hang.ToString("F2") + " m at a corner: " + what + " at " + (Quaternion.Inverse(turn) * (b.center - centre)).ToString("F1")); continue; }
                }
                if (worst <= 0.12f || what == "SmokeBall") continue;
                // (over the ground, but does it touch anything? a stone in a wall, a crate on planks: held. Nothing of
                // another's within 6 cm of its box: it floats, as the hall chest did, 12-21)
                bool held = false;
                foreach (Collider c in Physics.OverlapBox(b.center, b.extents + Vector3.one * 0.06f, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                    if (!c.transform.IsChildOf(top) && c.GetComponentInParent<Character>() == null) { held = true; break; }
                if (held) { leaning++; continue; }
                bad++;
                note("  FLOATS " + worst.ToString("F2") + " m: " + what + " at " + (Quaternion.Inverse(turn) * (b.center - centre)).ToString("F1"));
            }
            note("gaps: " + bad + " of " + seen + " things float; " + leaning + " more off the ground stand on or against something");
        }

        // The most any foot corner of a thing hangs over what is under it (ground or anything solid not its own).
        static float Corners(Transform top, float sea)
        {
            Bounds b = new Bounds();
            bool any = false;
            foreach (MeshFilter f in top.GetComponentsInChildren<MeshFilter>())
            {
                Renderer r = f.GetComponent<Renderer>();
                if (f.sharedMesh == null || r == null || !r.enabled) continue;
                Bounds m = f.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 p = top.InverseTransformPoint(f.transform.TransformPoint(m.center + Vector3.Scale(m.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1))));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                }
            }
            if (!any) return 0f;
            float most = 0f;
            for (int i = 0; i < 4; i++)
            {
                Vector3 foot = top.TransformPoint(new Vector3(b.center.x + b.extents.x * ((i & 1) == 0 ? -0.8f : 0.8f), b.min.y, b.center.z + b.extents.z * ((i & 2) == 0 ? -0.8f : 0.8f)));
                float under = GroundY(foot, sea - 3f); // (a foot sunk in the ground: the ground over it)
                foreach (RaycastHit h in Physics.RaycastAll(foot + Vector3.up * 0.6f, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore))
                    if (!h.collider.transform.IsChildOf(top) && h.collider.GetComponentInParent<Character>() == null) under = Mathf.Max(under, h.point.y);
                most = Mathf.Max(most, foot.y - under);
            }
            return most;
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
            // (the textures stream in: at 1.5 s close looks were still blurred, at 3 s some still showed big pixels, 12-21;
            // so until nothing is waited for, for 0.6 s on end, 7 s at most)
            yield return new WaitForSecondsRealtime(1.6f);
            float by = Time.realtimeSinceStartup + 5.4f, still = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup < by && Time.realtimeSinceStartup - still < 0.6f)
            {
                if (Texture.streamingTexturePendingLoadCount > 0 || Texture.streamingTextureLoadingCount > 0) still = Time.realtimeSinceStartup;
                yield return null;
            }
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
            yield return new WaitForSecondsRealtime(0.3f);
            note("  " + name);
        }

        // The live tour ("live"): the game stays open, in the world, flying; it does what <config>/IoV_live/cmd.txt asks
        // (written from outside: vhm/tools/live.ps1), one line a command, and answers in out.txt, each done command
        // answered "ok <it>". So an isle is laid out and tuned in seconds, not a game's start a change (the user's
        // process, 2026-12-18; the night of 2026-12-20 spent its hours on full tours). Commands:
        //   place <location> [turn]     an isle put in the sea nearby, the player above it
        //   dress [seed] [count]        the isle dressed by the rules (IsleDresser, dress.txt), count dressings, rebuilt
        //   variant <n | 0>             each isle shows its dressing n (0: its own, by its seed), rebuilt
        //   gaps                        what hangs over the ground on it
        //   reload                      the isle rebuilt from its draft on disk
        //   capture <location> <draft> [radius]   an old islet placed, loaded and captured into a draft
        //   shots <name>                pictures all round it (30 m), close (12 m), from above, from the sea (60 m)
        //   shot <name> x y z  tx ty tz a picture from (x, height over the sea, z) towards (tx, ty, tz), the isle's space
        //   time <0..1 | off>           the time of day held (0.5 noon), or let go
        //   quit
        internal static System.Collections.IEnumerator Live(System.Action<string> note)
        {
            string home = Path.Combine(BepInEx.Paths.ConfigPath, "IoV_live");
            Directory.CreateDirectory(home);
            string cmdFile = Path.Combine(home, "cmd.txt"), outFile = Path.Combine(home, "out.txt");
            System.Action<string> say = s => { try { File.AppendAllText(outFile, s + "\n"); } catch { } note(s); };
            Player me = Player.m_localPlayer;
            if (me == null) { say("live: no player"); yield break; }
            me.SetGodMode(true);
            me.SetGhostMode(true);
            Traverse.Create(me).Field("m_debugFly").SetValue(true);
            IsleBuilder current = null;
            Transform curT = null; // the placed isle or old islet
            float curReach = 30f;
            SetTime(0.5f);
            say("live: ready");
            while (true)
            {
                yield return new WaitForSecondsRealtime(0.3f);
                if (!File.Exists(cmdFile)) continue;
                string[] cmds;
                try { cmds = File.ReadAllLines(cmdFile); File.Delete(cmdFile); } catch { continue; }
                foreach (string raw in cmds)
                {
                    string c = raw.Trim();
                    if (c == "") continue;
                    string[] w = c.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                    if (w[0] == "quit") { say("ok quit"); yield break; }
                    if (w[0] == "place" && w.Length > 1)
                    {
                        float turn = 0f;
                        if (w.Length > 2) float.TryParse(w[2], NumberStyles.Float, CultureInfo.InvariantCulture, out turn);
                        Vector3 spot;
                        string problem;
                        if (!TerrainIsletTest.Place(w[1], 50f, 300f, turn, out spot, out problem)) say("not placed: " + problem);
                        else
                        {
                            me.TeleportTo(spot + Vector3.up * 40f, me.transform.rotation, true);
                            current = null;
                            curT = null;
                            // a 3.0.0 isle comes with its builder; an old islet (2.x, built whole) only with its location's
                            // proxy, its size from its registered exterior (the old islets photographed for Fable, 12-21)
                            LocationProxy proxy = null;
                            float by = Time.realtimeSinceStartup + 90f, proxySeen = -1f;
                            while (current == null && Time.realtimeSinceStartup < by && (proxySeen < 0f || Time.realtimeSinceStartup < proxySeen + 8f))
                            {
                                yield return new WaitForSecondsRealtime(1f);
                                foreach (IsleBuilder b in Object.FindObjectsByType<IsleBuilder>(FindObjectsSortMode.None))
                                    if (Utils.DistanceXZ(b.transform.position, spot) < 1f) current = b;
                                if (proxy == null)
                                    foreach (LocationProxy lp in Object.FindObjectsByType<LocationProxy>(FindObjectsSortMode.None))
                                        if (Utils.DistanceXZ(lp.transform.position, spot) < 1f) { proxy = lp; proxySeen = Time.realtimeSinceStartup; }
                            }
                            if (current != null) { curT = current.transform; curReach = current.design != null ? current.design.Reach : 30f; }
                            else if (proxy != null)
                            {
                                curT = proxy.transform;
                                Location loc = proxy.GetComponentInChildren<Location>(true);
                                curReach = loc != null ? Mathf.Clamp(loc.m_exteriorRadius, 12f, 90f) : 30f;
                            }
                            yield return new WaitForSecondsRealtime(4f);
                            say(curT != null ? "placed " + w[1] + " at " + spot.ToString("F0") + ", turned " + curT.eulerAngles.y.ToString("F0") + ", reach " + curReach.ToString("F0") + (current == null ? " (old islet)" : "") : "placed, but it never came");
                        }
                    }
                    else if (w[0] == "capture" && w.Length > 2)
                    {
                        // an old islet into a new isle's draft: it placed nearby, loaded, everything networked on it within the
                        // radius written as a draft (its place and turn in its own space, its height over its ground)
                        float radius = 40f;
                        if (w.Length > 3) float.TryParse(w[3], NumberStyles.Float, CultureInfo.InvariantCulture, out radius);
                        Vector3 spot;
                        string problem;
                        if (!TerrainIsletTest.Place(w[1], 50f, 300f, 0f, out spot, out problem)) say("not placed: " + problem);
                        else
                        {
                            me.TeleportTo(spot + Vector3.up * 40f, me.transform.rotation, true);
                            LocationProxy found = null;
                            float by = Time.realtimeSinceStartup + 90f;
                            while (found == null && Time.realtimeSinceStartup < by)
                            {
                                yield return new WaitForSecondsRealtime(1f);
                                foreach (LocationProxy lp in Object.FindObjectsByType<LocationProxy>(FindObjectsSortMode.None))
                                    if (Utils.DistanceXZ(lp.transform.position, spot) < 1f) found = lp;
                            }
                            if (found == null) say("capture: " + w[1] + " didn't load");
                            else
                            {
                                yield return new WaitForSecondsRealtime(8f);
                                me.TeleportTo(spot + Vector3.up * 6f, me.transform.rotation, true);
                                yield return new WaitForSecondsRealtime(6f);
                                try { Capture(w[2], radius, false, Console.instance); say("captured " + w[1] + " into " + Path.Combine(Folder, w[2] + ".json")); }
                                catch (System.Exception e) { say("capture failed: " + e.Message); }
                            }
                        }
                    }
                    else if (w[0] == "dress")
                    {
                        if (current == null || current.design == null) say("dress: no isle");
                        else
                        {
                            int seed = 1, count = 1;
                            if (w.Length > 1) int.TryParse(w[1], out seed);
                            if (w.Length > 2) int.TryParse(w[2], out count);
                            // (a fault here told, the live tour going on: a thrown error ended it, the first try)
                            try { say(IsleDresser.Dress(current.design, seed, count)); Reload(say); } catch (System.Exception e) { say("dress failed: " + e.Message); }
                            yield return new WaitForSecondsRealtime(4f);
                        }
                    }
                    else if (w[0] == "variant" && w.Length > 1)
                    {
                        int.TryParse(w[1], out IsleWork.ForcedVariant);
                        try { Reload(say); } catch (System.Exception e) { say("reload failed: " + e.Message); }
                        yield return new WaitForSecondsRealtime(4f);
                    }
                    else if (w[0] == "light")
                    {
                        // the nearest beacon lit the player's way: its fuel put in the bag, then the game's use of it (the
                        // lighthouse's brazier, as a player at it would); the wave comes as it does
                        IsletBeacon beacon = null;
                        foreach (IsletBeacon b in Object.FindObjectsByType<IsletBeacon>(FindObjectsSortMode.None))
                            if (beacon == null || Utils.DistanceXZ(b.transform.position, me.transform.position) < Utils.DistanceXZ(beacon.transform.position, me.transform.position)) beacon = b;
                        if (beacon == null) say("light: no beacon near");
                        else
                        {
                            foreach (string fuel in new[] { "Wood", "Resin" })
                            {
                                GameObject item = ObjectDB.instance.GetItemPrefab(fuel);
                                ItemDrop drop = item != null ? item.GetComponent<ItemDrop>() : null;
                                if (drop == null) continue;
                                ItemDrop.ItemData data = drop.m_itemData.Clone();
                                data.m_dropPrefab = item;
                                data.m_stack = 10;
                                bool added = me.GetInventory().AddItem(data);
                                say("light: " + fuel + " x10 " + (added ? "into the bag" : "NOT into the bag") + ", now " + me.GetInventory().CountItems(drop.m_itemData.m_shared.m_name));
                            }
                            say("light: " + Utils.GetPrefabName(beacon.gameObject) + " " + Utils.DistanceXZ(beacon.transform.position, me.transform.position).ToString("F0") + " m off: " + (beacon.Use(me, false) ? "used" : "NOT used"));
                            yield return new WaitForSecondsRealtime(3f);
                            ZNetView bv = beacon.GetComponent<ZNetView>();
                            Transform fl = null;
                            foreach (Transform tt in beacon.GetComponentsInChildren<Transform>(true)) if (tt.name == IsletBeacons.FlamesName) fl = tt;
                            int ps = fl != null ? fl.GetComponentsInChildren<ParticleSystem>(true).Length : 0;
                            if (fl != null)
                            {
                                say("light: flames at " + beacon.transform.InverseTransformPoint(fl.position).ToString("F2") + " in the beacon's space, active " + fl.gameObject.activeInHierarchy);
                                foreach (ParticleSystem p in fl.GetComponentsInChildren<ParticleSystem>(true))
                                {
                                    ParticleSystemRenderer pr0 = p.GetComponent<ParticleSystemRenderer>();
                                    Texture tex = pr0 != null && pr0.sharedMaterial != null ? pr0.sharedMaterial.mainTexture : null;
                                    ParticleSystem.TextureSheetAnimationModule sheet = p.textureSheetAnimation;
                                    say("  ps " + p.name + " emission " + p.emission.enabled + " rate " + p.emission.rateOverTimeMultiplier + " distance-rate " + p.emission.rateOverDistanceMultiplier + " bursts " + p.emission.burstCount + " loop " + p.main.loop + " duration " + p.main.duration + " playOnAwake " + p.main.playOnAwake + " sheet " + sheet.enabled + " " + sheet.numTilesX + "x" + sheet.numTilesY + " tex " + (tex != null ? tex.name + " " + tex.width + "x" + tex.height : "none") + " shader " + (pr0 != null && pr0.sharedMaterial != null ? pr0.sharedMaterial.shader.name : "?") + " renderer visible " + (pr0 != null && pr0.isVisible));
                                }
                                foreach (ParticleSystem p in fl.GetComponentsInChildren<ParticleSystem>(true)) say("  ps " + p.name + " playing " + p.isPlaying + " particles " + p.particleCount + " at " + beacon.transform.InverseTransformPoint(p.transform.position).ToString("F2") + " renderer " + (p.GetComponent<ParticleSystemRenderer>() != null && p.GetComponent<ParticleSystemRenderer>().enabled) + " material " + (p.GetComponent<ParticleSystemRenderer>() != null && p.GetComponent<ParticleSystemRenderer>().sharedMaterial != null ? p.GetComponent<ParticleSystemRenderer>().sharedMaterial.name : "none"));
                                foreach (Light lt in fl.GetComponentsInChildren<Light>(true)) say("  light " + lt.name + " enabled " + lt.enabled + " range " + lt.range + " intensity " + lt.intensity);
                                foreach (Renderer rr in fl.GetComponentsInChildren<Renderer>(true)) say("  renderer " + rr.name + " " + rr.GetType().Name + " enabled " + rr.enabled);
                            }
                            say("light: lit " + (bv != null && bv.GetZDO() != null && bv.GetZDO().GetBool(IsletBeacons.LitKey, false)) + ", flames " + (fl == null ? "NONE" : fl.gameObject.activeInHierarchy ? "on" : "off") + ", " + ps + " particle systems under them, smoke " + (fl != null && fl.Find("IoV_BeaconSmoke") != null) + ", owner " + (bv != null && bv.IsOwner()));
                        }
                    }
                    else if (w[0] == "spawn" && w.Length >= 4 && current != null)
                    {
                        // one of the game's things put by the current isle (its space; on the sea if over it): a boat at the jetty
                        float sx, sz;
                        float.TryParse(w[2], NumberStyles.Float, CultureInfo.InvariantCulture, out sx);
                        float.TryParse(w[3], NumberStyles.Float, CultureInfo.InvariantCulture, out sz);
                        GameObject prefab = ZNetScene.instance.GetPrefab(w[1]);
                        if (prefab == null) say("spawn: no " + w[1]);
                        else
                        {
                            Vector3 at = current.transform.position + current.transform.rotation * new Vector3(sx, 0f, sz);
                            at.y = Mathf.Max(GroundY(at, ZoneSystem.instance.m_waterLevel), ZoneSystem.instance.m_waterLevel) + 0.5f;
                            Object.Instantiate(prefab, at, current.transform.rotation);
                            say("spawn: " + w[1] + " at " + at.ToString("F0"));
                        }
                    }
                    else if (w[0] == "use" && w.Length >= 4 && current != null)
                    {
                        // the chest nearest (x, z) of the current isle shown in use (open: its lid up) and then let go, with a picture
                        // of each: our chests' lids (IsleChestLid) checked by eye
                        float ux, uz;
                        float.TryParse(w[1], NumberStyles.Float, CultureInfo.InvariantCulture, out ux);
                        float.TryParse(w[2], NumberStyles.Float, CultureInfo.InvariantCulture, out uz);
                        Vector3 near = current.transform.position + current.transform.rotation * new Vector3(ux, 0f, uz);
                        Container box = null;
                        foreach (Container k in Object.FindObjectsByType<Container>(FindObjectsSortMode.None))
                            if (box == null || Utils.DistanceXZ(k.transform.position, near) < Utils.DistanceXZ(box.transform.position, near)) box = k;
                        if (box == null || Utils.DistanceXZ(box.transform.position, near) > 4f) say("use: no chest near");
                        else
                        {
                            Vector3 eye = box.transform.position + box.transform.rotation * new Vector3(0f, 1.2f, 2.2f); // (before its front: +z, its hinge at the back)
                            box.GetComponent<ZNetView>().ClaimOwnership();
                            box.SetInUse(true);
                            yield return new WaitForSecondsRealtime(1.5f);
                            yield return Shot(home, say, w[3] + "_open", eye, box.transform.position + Vector3.up * 0.4f);
                            if (box == null) { say("use: the chest is GONE (broken?)"); continue; }
                            box.SetInUse(false);
                            yield return new WaitForSecondsRealtime(1.5f);
                            if (box == null) { say("use: the chest is GONE (broken?)"); continue; }
                            yield return Shot(home, say, w[3] + "_shut", eye, box.transform.position + Vector3.up * 0.4f);
                            say("use: " + Utils.GetPrefabName(box.gameObject) + " lid " + (box.GetComponentInChildren<IsleChestLid>() != null ? "yes" : "none"));
                        }
                    }
                    else if (w[0] == "ada" && w.Length >= 3)
                    {
                        int an;
                        int.TryParse(w[2], out an);
                        float ar = 30f;
                        if (w.Length > 3) float.TryParse(w[3], NumberStyles.Float, CultureInfo.InvariantCulture, out ar);
                        IsleSave.Save(w[1], an, ar, Console.instance);
                        say("ada: saved Isle_" + w[1] + "_" + an + " round " + me.transform.position.ToString("F0"));
                    }
                    else if (w[0] == "beacon")
                    {
                        // (development) how the nearest lit beacon shows from where the camera is now: its far glow, its chimney, the smoke about
                        IsletBeacon beacon = null;
                        foreach (IsletBeacon b in Object.FindObjectsByType<IsletBeacon>(FindObjectsSortMode.None))
                            if (beacon == null || Utils.DistanceXZ(b.transform.position, me.transform.position) < Utils.DistanceXZ(beacon.transform.position, me.transform.position)) beacon = b;
                        Camera cam = Utils.GetMainCamera();
                        if (beacon == null) say("beacon: none");
                        else
                        {
                            say("beacon: camera " + (cam != null ? Vector3.Distance(cam.transform.position, beacon.transform.position).ToString("F0") : "?") + " m off");
                            foreach (Transform tt in beacon.GetComponentsInChildren<Transform>(true))
                            {
                                if (tt.name == "IoV_BeaconFarGlow") { ParticleSystemRenderer pr = tt.GetComponent<ParticleSystemRenderer>(); say("  far glow active " + tt.gameObject.activeInHierarchy + " renderer " + (pr != null && pr.enabled) + " visible " + (pr != null && pr.isVisible) + " particles " + tt.GetComponent<ParticleSystem>().particleCount); }
                                if (tt.name == "IoV_BeaconChimney") { SmokeSpawner sp = tt.GetComponent<SmokeSpawner>(); say("  chimney active " + tt.gameObject.activeInHierarchy + " spawner " + (sp != null ? sp.enabled + " every " + sp.m_interval : "none") + " at " + beacon.transform.InverseTransformPoint(tt.position).ToString("F1")); }
                            }
                            int puffs = 0;
                            float top = -1000f;
                            foreach (Smoke sm in Object.FindObjectsByType<Smoke>(FindObjectsSortMode.None))
                                if (Utils.DistanceXZ(sm.transform.position, beacon.transform.position) < 60f) { puffs++; top = Mathf.Max(top, sm.transform.position.y - beacon.transform.position.y); }
                            say("  smoke puffs within 60 m: " + puffs + (puffs > 0 ? ", the highest " + top.ToString("F1") + " m over the beacon's foot" : ""));
                        }
                    }
                    else if (w[0] == "locations")
                    {
                        // the game's structures (its locations) by name and land, to choose an isle's heart from:
                        // locations [part of a name or a land]
                        string filter = w.Length > 1 ? w[1].ToLowerInvariant() : "";
                        int listed = 0;
                        foreach (ZoneSystem.ZoneLocation l in ZoneSystem.instance.m_locations)
                        {
                            if (l == null || !l.m_enable || l.m_prefabName.StartsWith("IoV")) continue;
                            string line = l.m_prefabName + "\t" + l.m_biome + "\t" + l.m_biomeArea + "\tquantity " + l.m_quantity + "\texterior " + l.m_exteriorRadius.ToString("F0");
                            if (filter != "" && !line.ToLowerInvariant().Contains(filter)) continue;
                            say(line);
                            listed++;
                        }
                        say(listed + " structures");
                    }
                    else if (w[0] == "gaps")
                    {
                        if (curT == null) say("gaps: no isle");
                        else Gaps(curT.position, curReach, ZoneSystem.instance.m_waterLevel, say, curT.rotation);
                    }
                    else if (w[0] == "reload") { try { Reload(say); } catch (System.Exception e) { say("reload failed: " + e.Message); } yield return new WaitForSecondsRealtime(4f); }
                    else if (w[0] == "time" && w.Length > 1)
                    {
                        float t;
                        SetTime(w[1] == "off" ? -1f : float.TryParse(w[1], NumberStyles.Float, CultureInfo.InvariantCulture, out t) ? t : 0.5f);
                        yield return new WaitForSecondsRealtime(2f);
                    }
                    else if (w[0] == "console" && w.Length > 1)
                    {
                        // one of the game's console commands (devcommands on): "console env Clear"
                        Console.instance.TryRunCommand(c.Substring(8).Trim(), true, true);
                        yield return new WaitForSecondsRealtime(1f);
                    }
                    else if (w[0] == "oldlist")
                    {
                        // every islet the mod registers that isn't a 3.0.0 isle: name, land, quantity, exterior
                        int listed = 0;
                        foreach (ZoneSystem.ZoneLocation l in ZoneSystem.instance.m_locations)
                        {
                            if (l == null || !l.m_prefabName.StartsWith("IoV_") || l.m_prefabName.StartsWith("IoV_Isle_")) continue;
                            say("old\t" + l.m_prefabName + "\t" + l.m_biome + "\tquantity " + l.m_quantity + "\texterior " + l.m_exteriorRadius.ToString("F0") + "\tenabled " + l.m_enable);
                            listed++;
                        }
                        say(listed + " old places");
                    }
                    else if (w[0] == "photos")
                    {
                        // the review set for any placed isle or old islet: three all round from the sea, the approach from 150 m,
                        // one standing on it, one from above
                        if (curT == null) say("photos: nothing placed");
                        else
                        {
                            string name = w.Length > 1 ? w[1] : "isle";
                            Transform isle = curT;
                            float sea = ZoneSystem.instance.m_waterLevel, far = curReach + 22f;
                            System.Func<float, float, float, Vector3> L = (x, y, z) => { Vector3 p = isle.position + isle.rotation * new Vector3(x, 0f, z); p.y = sea + y; return p; };
                            Vector3 mid = L(0f, 3f, 0f);
                            for (int k = 0; k < 3; k++)
                            {
                                float a = (k * 120f + 20f) * Mathf.Deg2Rad;
                                yield return Shot(home, say, name + "_" + (k + 1), L(far * Mathf.Sin(a), 7f, far * Mathf.Cos(a)), mid);
                            }
                            yield return Shot(home, say, name + "_4far", L(150f * Mathf.Sin(200f * Mathf.Deg2Rad), 4f, 150f * Mathf.Cos(200f * Mathf.Deg2Rad)), mid);
                            Vector3 stand = L(curReach * 0.35f, 0f, -curReach * 0.35f);
                            stand.y = Mathf.Max(GroundY(stand, sea), sea) + 1.8f;
                            Vector3 look = L(-curReach * 0.3f, 0f, curReach * 0.3f);
                            look.y = Mathf.Max(GroundY(look, sea), sea) + 1.5f;
                            yield return Shot(home, say, name + "_5on", stand, look);
                            yield return Shot(home, say, name + "_6top", L(-far * 0.15f, far * 1.5f, -far * 0.15f), L(0f, 1f, 0f));
                        }
                    }
                    else if ((w[0] == "shots" && current == null) || (w[0] == "shot" && curT == null)) say(w[0] + ": no isle");
                    else if (w[0] == "shots")
                    {
                        string name = w.Length > 1 ? w[1] : "isle";
                        Transform isle = current.transform;
                        float sea = ZoneSystem.instance.m_waterLevel;
                        System.Func<float, float, float, Vector3> L = (x, y, z) => { Vector3 p = isle.position + isle.rotation * new Vector3(x, 0f, z); p.y = sea + y; return p; };
                        float far = current.design != null ? current.design.Reach + 14f : 30f;
                        Vector3 mid = L(0f, 2.5f, 0f);
                        for (int k = 0; k < 4; k++)
                        {
                            float a = (k * 90f + 30f) * Mathf.Deg2Rad;
                            yield return Shot(home, say, name + "_a" + k, L(far * Mathf.Sin(a), 8f, far * Mathf.Cos(a)), mid);
                        }
                        for (int k = 0; k < 2; k++)
                        {
                            float a = (k * 180f + 75f) * Mathf.Deg2Rad;
                            yield return Shot(home, say, name + "_b" + k, L(far * 0.45f * Mathf.Sin(a), 4f, far * 0.45f * Mathf.Cos(a)), L(0f, 3f, 0f));
                        }
                        yield return Shot(home, say, name + "_top", L(-far * 0.15f, far * 1.6f, -far * 0.15f), L(0f, 1f, 0f));
                        yield return Shot(home, say, name + "_sea", L(42f, 4f, 48f), mid);
                    }
                    else if (w[0] == "shot" && w.Length >= 8)
                    {
                        float[] v = new float[6];
                        for (int i = 0; i < 6; i++) float.TryParse(w[2 + i], NumberStyles.Float, CultureInfo.InvariantCulture, out v[i]);
                        Transform isle = curT;
                        float sea = ZoneSystem.instance.m_waterLevel;
                        Vector3 from = isle.position + isle.rotation * new Vector3(v[0], 0f, v[2]), at = isle.position + isle.rotation * new Vector3(v[3], 0f, v[5]);
                        from.y = sea + v[1];
                        at.y = sea + v[4];
                        yield return Shot(home, say, w[1], from, at);
                    }
                    else say("? " + c);
                    say("ok " + c);
                }
            }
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
        internal static void Reload(Terminal context) { Reload(s => context.AddString(s)); }

        internal static void Reload(System.Action<string> say)
        {
            Player me = Player.m_localPlayer;
            if (me == null || ZNetScene.instance == null) { say("no player"); return; }
            LocationProxy nearest = null;
            IsleBuilder builder = null;
            float best = 150f;
            foreach (IsleBuilder b in Object.FindObjectsByType<IsleBuilder>(FindObjectsSortMode.None))
            {
                float d = Utils.DistanceXZ(b.transform.position, me.transform.position);
                if (d < best) { best = d; builder = b; nearest = b.GetComponentInParent<LocationProxy>(); }
            }
            if (builder == null || nearest == null || builder.design == null) { say("no isle within 150 m"); return; }
            IsleDesign design = builder.design;
            IsletBuilder.ReadIsleDraft(design);
            IsletBuilder.Rebake(design, builder); // (its ground too: the draft's SHAPE and land lines)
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
            say("Reloaded " + design.Name + ": " + gone + " networked things removed, " + made + " made; " + design.Static.Count + " static ones rebuilding; " + design.Cores.Count + " cores");
            Plugin.Log.LogInfo("iov_reload " + design.Name + ": " + gone + " removed, " + made + " made, " + design.Static.Count + " static");
        }

        static string N(float v) { return (Mathf.Abs(v) < 0.0005f ? 0f : v).ToString("0.###", CultureInfo.InvariantCulture); }

        // Everything networked within the radius of the islet you stand on (or of you, if none), as a draft: its place
        // and turn in the islet's own space, its height above the ground under it. Creatures, players, dropped items,
        // ships and the islet's own proxy are left out; "mine" keeps only what a player built (Infinity Hammer sets the
        // creator unless its "No creator" is on).
        // (iov_ada's: round a given point, no islet looked for, nothing left out but what passes)
        internal static void CaptureAround(string name, Vector3 centre, float radius, Terminal context) { Capture(name, radius, false, context, centre); }

        internal static void Capture(string name, float radius, bool mineOnly, Terminal context) { Capture(name, radius, mineOnly, context, null); }

        static void Capture(string name, float radius, bool mineOnly, Terminal context, Vector3? at)
        {
            Player me = Player.m_localPlayer;
            if (me == null || ZNetScene.instance == null || ZoneSystem.instance == null) { context.AddString("no player"); return; }
            Vector3 centre = at.HasValue ? at.Value : me.transform.position;
            Quaternion turn = Quaternion.identity;
            string islet = "(none: around you)";
            float best = at.HasValue ? 0f : 80f;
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

    // An isle built in the game by hand (World Edit, Infinity Hammer, the game's own tools; the user's way, 2026-12-21: "if I
    // could build islets like you, I'd make them all myself"), saved as a design: everything networked within the radius
    // of where you stand (as iov_capture) and the ground itself, its heights over the sea every metre, as the draft
    // Isle_<Land>_<n>. The design is known at the next start (IsletBuilder.DefineIsles) and placed with iov_place.
    static class IsleSave
    {
        internal static void Save(string land, int number, float radius, Terminal context)
        {
            Player me = Player.m_localPlayer;
            if (me == null || ZoneSystem.instance == null) { context.AddString("no player"); return; }
            IsletTier tier = null;
            foreach (IsletTier t in IsletTier.All) if (string.Equals(t.Name, land, System.StringComparison.OrdinalIgnoreCase)) tier = t;
            if (tier == null) { context.AddString("no land " + land + " (Meadows, Swamp, Plains, Mistlands, Dvergr, Ashlands, DeepNorth)"); return; }
            string id = "Isle_" + tier.Name + "_" + number;
            Vector3 centre = me.transform.position;
            float sea = ZoneSystem.instance.m_waterLevel;
            centre.y = sea;
            int half = Mathf.CeilToInt(radius);
            int size = half * 2 + 1;
            StringBuilder heights = new StringBuilder();
            float top = -1000f;
            int landCells = 0;
            for (int iz = 0; iz < size; iz++)
                for (int ix = 0; ix < size; ix++)
                {
                    Vector3 p = new Vector3(centre.x - half + ix, 0f, centre.z - half + iz);
                    float h = ZoneSystem.instance.GetGroundHeight(p) - sea; // (the terrain as it is now: every edit on it)
                    if (h > 0f) landCells++;
                    top = Mathf.Max(top, h);
                    if (heights.Length > 0) heights.Append(',');
                    heights.Append(Mathf.Max(-40f, h).ToString("0.##", CultureInfo.InvariantCulture));
                }
            // its things: as iov_capture writes them, round you
            string file = Path.Combine(DevDrafts.Folder, id + ".json");
            DevDrafts.CaptureAround(id, centre, radius, context);
            if (!File.Exists(file)) { context.AddString("iov_ada: nothing written"); return; }
            List<string> lines = new List<string>(File.ReadAllLines(file));
            int at = lines.FindIndex(l => l.Contains("\"objects\": ["));
            string ground = "    {\"kind\": \"ground\", \"prefab\": \"GRID\", \"x\": 0, \"z\": 0, \"radius\": 1, \"heights\": \"" + heights + "\"}" + (lines.Count > at + 1 && lines[at + 1].TrimStart().StartsWith("{") ? "," : "");
            lines.Insert(at + 1, ground);
            File.WriteAllLines(file, lines.ToArray(), new UTF8Encoding(false));
            context.AddString(id + " saved: ground " + size + " x " + size + " m (" + landCells + " m2 of land, highest " + top.ToString("0.0", CultureInfo.InvariantCulture) + " m over the sea), things round you within " + radius + " m. Restart the game, then iov_place IoV_" + id);
            Plugin.Log.LogInfo("iov_ada: " + id + " saved to " + file);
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

            new Terminal.ConsoleCommand("iov_ada",
                "<land> <number> [radius 40] - IslandsOfValheim (development): save the isle you built round you (its things and its ground) as the design Isle_<land>_<number>; known after a restart, placed with iov_place",
                args =>
                {
                    int n;
                    if (args.Length < 3 || !int.TryParse(args[2], out n)) { args.Context.AddString("iov_ada <Meadows|Swamp|Plains|Mistlands|Dvergr|Ashlands|DeepNorth> <number> [radius]"); return; }
                    float r = 40f;
                    if (args.Length > 3) float.TryParse(args[3], NumberStyles.Float, CultureInfo.InvariantCulture, out r);
                    IsleSave.Save(args[1], n, Mathf.Clamp(r, 8f, 90f), args.Context);
                }, true);

            new Terminal.ConsoleCommand("iov_place",
                "<location> - IslandsOfValheim (development, test worlds only): an isle put in the open sea nearby, you over it",
                args =>
                {
                    if (args.Length < 2 || Player.m_localPlayer == null) { args.Context.AddString("iov_place IoV_Isle_Meadows_10"); return; }
                    Vector3 spot;
                    string problem;
                    if (!TerrainIsletTest.Place(args[1], 50f, 300f, 0f, out spot, out problem)) { args.Context.AddString("not placed: " + problem); return; }
                    Player.m_localPlayer.TeleportTo(spot + Vector3.up * 40f, Player.m_localPlayer.transform.rotation, true);
                    args.Context.AddString("placed " + args[1] + " at " + spot.ToString("F0"));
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
