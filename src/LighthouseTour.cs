#if IOV_DEV
using System.Collections;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using UnityEngine;

namespace IslandsOfValheim
{
    // Development only (AutoTour's "lighthouse", "lighthouse_inside"): the lighthouse of the game's pieces
    // (IsletLighthouses, 2026-12-18) on its test islet. Before any picture, a check by rays for any opening in its
    // walls, landings, deck and core that the eye could see through (none may be there but the door and the hatch).
    // Then: walked up as a player (in by the door, round and up the stair, up the ladder onto the deck), with the game's
    // own camera's pictures on the way; fixed pictures inside; the brazier lit as a player lights it; outside by day and
    // night, unlit and lit, close and from the sea. A watchdog quits the game should the tour fall silent.
    static class LighthouseTour
    {
        static System.Action<string> say;
        static string dir;
        internal static bool insideOnly, perfOnly;
        static float lastWord;
        static bool over;
        const float Silence = 120f;

        static void Note(string what)
        {
            lastWord = Time.realtimeSinceStartup;
            say(what);
        }

        internal static IEnumerator Run(string toDir, System.Action<string> toNote)
        {
            dir = toDir;
            say = toNote;
            over = false;
            lastWord = Time.realtimeSinceStartup;
            Plugin.Instance.StartCoroutine(Watchdog());
            try
            {
                IEnumerator body = Body();
                while (true)
                {
                    object current;
                    try
                    {
                        if (!body.MoveNext()) break;
                        current = body.Current;
                    }
                    catch (System.Exception e) { Note("the tour threw: " + e); break; }
                    yield return current;
                }
            }
            finally { over = true; }
        }

        static IEnumerator Watchdog()
        {
            while (!over)
            {
                yield return new WaitForSecondsRealtime(10f);
                if (!over && Time.realtimeSinceStartup - lastWord > Silence)
                {
                    say("stuck: no word from the tour for " + Silence.ToString("F0") + " s, quitting");
                    AutoTour.Quit();
                    yield break;
                }
            }
        }

        static Player player;
        static Vector3 at, start;
        static IsletBeacon beacon;
        static float water;

        static IEnumerator Body()
        {
            player = Player.m_localPlayer;
            if (player == null || ZoneSystem.instance == null) { Note("no player"); yield break; }
            start = player.transform.position;
            water = ZoneSystem.instance.m_waterLevel;
            string problem;
            if (!TerrainIsletTest.Place(IsletBuilder.LighthouseTestName, 50f, 300f, 0f, out at, out problem)) { Note("not placed: " + problem); yield break; }
            at.y = water;
            Note("the test islet at " + at.ToString("F0"));

            player.SetGodMode(true);
            player.SetGhostMode(true);
            Traverse.Create(player).Field("m_debugFly").SetValue(true);
            SetTime(0.5f);
            if (Hud.instance != null)
            {
                Traverse.Create(Hud.instance).Field("m_userHidden").SetValue(true);
                GameObject root = Traverse.Create(Hud.instance).Field("m_rootObject").GetValue<GameObject>();
                if (root != null) root.SetActive(false);
            }
            ShowPlayer(false);

            yield return Go(Hover());
            float by = Realtime + 90f;
            while ((beacon = Find()) == null && Realtime < by) yield return Wait(1f);
            if (beacon == null) { Note("no lighthouse came on the islet"); yield break; }
            yield return Wait(6f);
            Note("the lighthouse at " + beacon.transform.position.ToString("F1") + ", turned " + beacon.transform.eulerAngles.y.ToString("F0"));
            SetLit(false);

            if (perfOnly) yield return Perf();
            else Openings();

            if (!insideOnly && !perfOnly)
            {
                string[] states = { "day_unlit", "day_lit", "night_lit", "night_unlit" };
                foreach (string state in states)
                {
                    yield return State(state);
                    yield return Shoot(state + "_1_front", Around(0f, 18f, 3f), Base(6f));
                    yield return Shoot(state + "_2_three_quarter", Around(40f, 24f, 8f), Base(7f));
                    if (state == "day_unlit")
                    {
                        yield return Shoot(state + "_3_door", Around(0f, 7f, 1.8f), Base(1.4f));
                        yield return Shoot(state + "_4_back", Around(180f, 18f, 4f), Base(6f));
                        yield return Shoot(state + "_5_top", Around(60f, 10f, 19f), Base(11f));
                        yield return Shoot(state + "_6_wall_close", Around(90f, 4.5f, 4f), Base(5f) + beacon.transform.rotation * new Vector3(2.4f, 0f, 0.8f));
                        yield return Shoot(state + "_7_lantern_close", Around(45f, 6.5f, 12f), Base(11f));
                    }
                }
                Vector3 way = OpenSea();
                foreach (float d in new[] { 60f, 150f })
                {
                    Vector3 eye = new Vector3(at.x, water + 4f, at.z) + way * d;
                    yield return Go(eye + Vector3.up * 2f);
                    yield return Wait(6f);
                    beacon = Find();
                    Note("at " + d.ToString("F0") + " m: the lighthouse " + (beacon != null ? "loaded" : "NOT loaded"));
                    if (beacon == null) continue;
                    foreach (string state in new[] { "night_lit", "day_unlit" })
                    {
                        yield return State(state);
                        yield return Shoot("far" + d.ToString("000") + "_" + state, eye, Base(8f));
                    }
                }
                yield return Go(Hover());
                by = Realtime + 60f;
                while ((beacon = Find()) == null && Realtime < by) yield return Wait(1f);
                yield return Wait(3f);
            }
            if (beacon != null && !perfOnly) yield return InsidePictures();
            if (beacon != null && !perfOnly) yield return Climb();
            if (beacon != null && !perfOnly) yield return Light();

            SetTime(-1f);
            ShowPlayer(true);
            if (GameCamera.instance != null) GameCamera.instance.enabled = true;
            Traverse.Create(player).Field("m_debugFly").SetValue(false);
            player.TeleportTo(start, player.transform.rotation, true);
            yield return Wait(12f);
            if (Game.instance != null) Traverse.Create(Game.instance).Method("SavePlayerProfile", new object[] { false }).GetValue();
            Note("the character back at " + player.transform.position.ToString("F0") + " and saved");
        }

        // ---- the check by rays: from all along the way up, every way round and up and down; a ray that gets out of the
        // tower without meeting anything is an opening (but the doorway's and the hatch's) ----

        static void Openings()
        {
            int mask = ~LayerMask.GetMask("character", "character_net", "character_ghost", "character_noenv", "viewblock", "UI", "item", "Water", "WaterVolume");
            int rays = 0, out_ = 0;
            List<Vector3> points = new List<Vector3>();
            // all up the shaft, round the pillar (in the stair's way: some points are inside a step, their rays start
            // in stone and are simply stopped), and on the deck
            for (float y = IsletLighthouses.Floor + 0.3f; y < IsletLighthouses.Deck + 2.6f; y += 0.5f)
                for (int k = 0; k < 8; k++)
                    foreach (float r in y < IsletLighthouses.Deck ? new[] { 0.8f, 1.3f } : new[] { 0.8f, 1.3f, 2.2f })
                        points.Add(Pol(k * 45f + 22.5f, r, y));
            List<string> found = new List<string>();
            foreach (Vector3 p0 in points)
            {
                Vector3 from = beacon.transform.TransformPoint(p0);
                if (Physics.CheckSphere(from, 0.05f, mask, QueryTriggerInteraction.Ignore)) continue; // (inside a step)
                for (int k = 0; k < 36; k++)
                    foreach (float pitch in new[] { -50f, -20f, 0f, 20f, 50f })
                    {
                        Vector3 local = Quaternion.Euler(-pitch, k * 10f, 0f) * Vector3.forward;
                        Vector3 d = beacon.transform.TransformDirection(local);
                        rays++;
                        RaycastHit hit;
                        if (Physics.Raycast(from, d, out hit, 14f, mask, QueryTriggerInteraction.Ignore)) continue;
                        if (Exits(p0, local)) continue;
                        out_++;
                        Vector3 end = p0 + local * 14f;
                        if (found.Count < 25) found.Add("from " + p0.ToString("F1") + " toward " + local.ToString("F2") + " (end " + end.ToString("F0") + ")");
                    }
            }
            Note("openings check: " + rays + " rays from the way up, " + out_ + " got out where nothing should let them" + (out_ == 0 ? " - OK" : ":"));
            foreach (string s in found) Note("  " + s);
        }

        // A point in the tower's space: its angle round from the doorway's way (+z), its distance from the middle.
        static Vector3 Pol(float deg, float r, float y)
        {
            return new Vector3(r * Mathf.Sin(deg * Mathf.Deg2Rad), y, r * Mathf.Cos(deg * Mathf.Deg2Rad));
        }

        // Where a ray from p (the tower's space, inside the round of radius R) leaves that round, or null.
        static Vector3? Leaves(Vector3 p, Vector3 d, float R)
        {
            float a = d.x * d.x + d.z * d.z, b = 2f * (p.x * d.x + p.z * d.z), c = p.x * p.x + p.z * p.z - R * R;
            if (a < 1e-6f || c > 0f) return null;
            float t = (-b + Mathf.Sqrt(b * b - 4f * a * c)) / (2f * a);
            return p + d * t;
        }

        // Whether a ray from p going d leaves by the doorway (through the wall's middle within the doorway) or between
        // the lantern's posts (over the parapet, under the ceiling).
        static bool Exits(Vector3 p, Vector3 d)
        {
            Vector3? door = Leaves(p, d, 2.05f);
            if (door.HasValue && door.Value.z > 0f && Mathf.Abs(door.Value.x) < IsletLighthouses.DoorHalf + 0.02f && door.Value.y > IsletLighthouses.Floor - 0.05f && door.Value.y < IsletLighthouses.Floor + IsletLighthouses.DoorTop + 0.05f) return true;
            Vector3? lantern = Leaves(p, d, 3.0f);
            return lantern.HasValue && lantern.Value.y > IsletLighthouses.Parapet - 0.05f && lantern.Value.y < IsletLighthouses.Ceiling + 0.05f;
        }
        // ---- fixed pictures inside ----

        static IEnumerator InsidePictures()
        {
            yield return State("day_unlit");
            float deck = IsletLighthouses.Deck;
            yield return Shoot("i1_in_by_the_door", L(0f, 1.7f, 1.3f), L(0f, 3.0f, -1.2f));
            yield return Shoot("i2_up_the_well_from_the_floor", L(-0.9f, 1.4f, 0.6f), L(0f, 8f, 0f));
            yield return Shoot("i3_the_stair_low", S(7f, 1.1f, 1.6f), S(11f, 1.1f, 0.8f));
            yield return Shoot("i4_the_doorway_from_the_stair", S(5f, 1.1f, 1.6f), L(0f, 1.2f, 2.2f));
            yield return Shoot("i5_down_from_halfway", S(18f, 1.1f, 1.6f), S(12f, 1.0f, 0f));
            yield return Shoot("i6_up_from_halfway", S(18f, 1.1f, 1.6f), S(23f, 1.0f, 1.0f));
            yield return Shoot("i7_the_head_of_the_stair", S(30f, 1.1f, 1.6f), S(34f, 1.4f, 0.8f));
            yield return Shoot("i8_the_deck_and_brazier", L(Pol(200f, 2.4f, deck + 1.6f)), L(0f, deck + 0.8f, 0f));
            yield return Shoot("i9_the_deck_to_the_sea", L(Pol(30f, 1.9f, deck + 1.6f)), L(Pol(150f, 6f, deck + 1.2f)));
            yield return Shoot("i10_down_the_well_from_the_deck", L(Pol(100f, 2.1f, deck + 1.7f)), L(0f, deck - 3f, 0f));
            yield return Shoot("i11_the_ceiling_and_posts", L(Pol(300f, 2.2f, deck + 1.4f)), L(Pol(120f, 2.6f, deck + 2.9f)));
            yield return State("night_unlit");
            yield return Shoot("i12_night_in_by_the_door", L(0f, 1.7f, 1.3f), L(0f, 3.0f, -1.2f));
            yield return Shoot("i13_night_halfway", S(18f, 1.1f, 1.6f), S(23f, 1.0f, 1.0f));
            yield return Shoot("i14_night_deck", L(Pol(200f, 2.4f, deck + 1.6f)), L(0f, deck + 0.8f, 0f));
            yield return State("day_unlit");
        }
        static Vector3 L(float x, float y, float z) { return beacon.transform.TransformPoint(new Vector3(x, y, z)); }
        static Vector3 L(Vector3 p) { return beacon.transform.TransformPoint(p); }
        // a point over a step (k its tread's middle; r from the middle; up from its tread)
        static Vector3 S(float k, float r, float up) { return L(IsletLighthouses.StairPoint(k, r) + Vector3.up * up); }

        // ---- the way up, walked as a player: in by the door, round the core three times, up the ladder ----

        static IEnumerator Climb()
        {
            yield return State("day_unlit");
            // in by the doorway, onto the first step, up every step a metre out from the middle, and off the head of the
            // stair out onto the deck
            List<Vector3> path = new List<Vector3> { new Vector3(0f, 0f, 3.2f), new Vector3(0f, 0f, 1.25f) };
            for (int k = 1; k <= IsletLighthouses.Steps; k++) path.Add(IsletLighthouses.StairPoint(k, 1.05f));
            path.Add(IsletLighthouses.StairPoint(IsletLighthouses.Steps, 2.2f));
            PlayerController control = player.GetComponent<PlayerController>();
            GameCamera gc = GameCamera.instance;
            Traverse.Create(player).Field("m_debugFly").SetValue(false);
            ShowPlayer(true);
            yield return Go(L(0f, 0.5f, 5.5f));
            yield return Wait(2f);
            if (control != null) control.enabled = false;
            if (gc != null) { gc.enabled = true; Traverse.Create(gc).Field("m_distance").SetValue(4f); }
            float started = Realtime, lastNote = 0f, lastMoved = Realtime, camWorst = 0f;
            Vector3 lastPos = Vector3.zero;
            int i = 0, jumps = 0, shots = 0;
            int[] shootAt = { 4, 12, 20, 28, 34 };
            bool up = false;
            while (Realtime - started < 150f)
            {
                Vector3 p = beacon.transform.InverseTransformPoint(player.transform.position);
                Vector3 to = path[i] - new Vector3(p.x, 0f, p.z);
                to.y = 0f;
                if (to.magnitude < 0.45f)
                {
                    if (shots < shootAt.Length && i == shootAt[shots])
                    {
                        ScreenCapture.CaptureScreenshot(Path.Combine(dir, "w" + (shots + 1) + "_walking_up_" + p.y.ToString("F0") + "m.png"));
                        Note("  w" + (shots + 1) + " at " + p.ToString("F1"));
                        shots++;
                    }
                    i++;
                    if (i >= path.Count) { up = p.y > IsletLighthouses.Deck - 0.4f; break; }
                    continue;
                }
                player.SetLookDir(beacon.transform.TransformDirection(to.normalized), 0f);
                bool jump = false;
                if ((p - lastPos).magnitude > 0.25f) { lastPos = p; lastMoved = Realtime; }
                else if (Realtime - lastMoved > 4f) { jump = true; jumps++; lastMoved = Realtime; Note("  stuck at " + p.ToString("F2") + " going to " + path[i].ToString("F1") + " (waypoint " + i + "): a jump"); }
                player.SetControls(Vector3.forward, false, false, false, false, false, false, jump, false, false, false, false);
                Camera cam = Utils.GetMainCamera();
                if (cam != null && i >= 1 && p.y > 0.2f)
                {
                    Vector3 cl = beacon.transform.InverseTransformPoint(cam.transform.position);
                    if (cl.y < IsletLighthouses.Deck && new Vector2(cl.x, cl.z).magnitude < 3f) camWorst = Mathf.Max(camWorst, new Vector2(cl.x, cl.z).magnitude);
                }
                if (Realtime - lastNote > 4f)
                {
                    lastNote = Realtime;
                    Note("  climbing " + (Realtime - started).ToString("F0") + " s: at " + p.ToString("F2") + ", to waypoint " + i + " " + path[i].ToString("F1") + ", on the ground " + player.IsOnGround() + ", jumps " + jumps);
                }
                yield return null;
            }
            player.SetControls(Vector3.zero, false, false, false, false, false, false, false, false, false, false, false);
            yield return Wait(1f);
            Vector3 end = beacon.transform.InverseTransformPoint(player.transform.position);
            Note("the climb: " + (up ? "UP in the lantern room" : "NOT up (waypoint " + i + " of " + path.Count + ")") + " after " + (Realtime - started).ToString("F0") + " s, " + jumps + " jumps, at " + end.ToString("F2") +
                 "; the camera at most " + camWorst.ToString("F2") + " m from the middle inside (the walls' inside at " + IsletLighthouses.InsideR.ToString("F2") + ")" + (camWorst <= IsletLighthouses.InsideR + 0.05f ? " - OK" : " - IN THE WALL"));
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "w6_in_the_lantern_room.png"));
            yield return Wait(0.8f);
            // and down again, the same way back (the first two waypoints of each: a few steps down the ladder and the stair)
            if (gc != null) gc.enabled = false;
            if (control != null) control.enabled = true;
            Traverse.Create(player).Field("m_debugFly").SetValue(true);
            ShowPlayer(false);
        }

        // ---- the frame times on the islet (AutoTour's "lighthouse_perf"; the user felt stutter there, 2026-12-19): as a
        // player, standing, walking round the tower and up and down its stair, every frame's time kept; the same again with
        // the warm lights off, and with the whole lighthouse hidden, so what it costs shows by the difference ----

        static IEnumerator Perf()
        {
            yield return State("day_unlit");
            PlayerController control = player.GetComponent<PlayerController>();
            GameCamera gc = GameCamera.instance;
            Traverse.Create(player).Field("m_debugFly").SetValue(false);
            ShowPlayer(true);
            if (gc != null) { gc.enabled = true; Traverse.Create(gc).Field("m_distance").SetValue(4f); }
            List<Vector3> round = new List<Vector3>();
            for (int r = 0; r < 2; r++) for (int k = 0; k < 12; k++) round.Add(Pol(k * 30f, 6.2f, 0f));
            List<Vector3> up = new List<Vector3> { new Vector3(0f, 0f, 3.4f), new Vector3(0f, 0f, 1.25f) };
            for (int k = 1; k <= IsletLighthouses.Steps; k++) up.Add(IsletLighthouses.StairPoint(k, 1.05f));
            up.Add(IsletLighthouses.StairPoint(IsletLighthouses.Steps, 2.2f));
            List<Vector3> down = new List<Vector3> { IsletLighthouses.StairPoint(IsletLighthouses.Steps, 1.05f) };
            for (int k = IsletLighthouses.Steps - 1; k >= 1; k--) down.Add(IsletLighthouses.StairPoint(k, 1.05f));
            down.Add(new Vector3(0f, 0f, 1.25f)); down.Add(new Vector3(0f, 0f, 3.6f)); down.Add(new Vector3(0f, 0f, 6.2f));
            Light[] warm = beacon.GetComponentsInChildren<Light>(true);
            string[] cases = { "as built", "warm lights off", "no lighthouse" };
            foreach (string c in cases)
            {
                foreach (Light l in warm) if (l != null && l.name.StartsWith("IoV_Lighthouse")) l.enabled = c == "as built";
                bool hide = c == "no lighthouse";
                foreach (Renderer r in beacon.GetComponentsInChildren<Renderer>(true)) r.enabled = !hide;
                foreach (Collider k in beacon.GetComponentsInChildren<Collider>(true)) k.enabled = !hide;
                foreach (Light l in warm) if (hide && l != null) l.enabled = false;
                if (control != null) control.enabled = true;
                yield return Go(L(0f, 0.6f, 6.2f));
                yield return Wait(4f);
                if (control != null) control.enabled = false;
                yield return Sample(c + ": standing", null, 8f);
                yield return Sample(c + ": walking round", round, 70f);
                if (!hide)
                {
                    yield return Sample(c + ": up the stair", up, 60f);
                    yield return Sample(c + ": down the stair", down, 60f);
                }
            }
            foreach (Light l in warm) if (l != null) l.enabled = true;
            foreach (Renderer r in beacon.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
            foreach (Collider k in beacon.GetComponentsInChildren<Collider>(true)) k.enabled = true;
            player.SetControls(Vector3.zero, false, false, false, false, false, false, false, false, false, false, false);
            if (gc != null) gc.enabled = false;
            if (control != null) control.enabled = true;
            Traverse.Create(player).Field("m_debugFly").SetValue(true);
            ShowPlayer(false);
        }

        // Walks the path (the tower's space, heights ignored) as a player, or stands looking at the tower; every frame's
        // time kept; a summary and the worst frames noted.
        static IEnumerator Sample(string label, List<Vector3> path, float maxSec)
        {
            List<float> times = new List<float>();
            List<string> spikes = new List<string>();
            int gc0 = System.GC.CollectionCount(0), gc1 = System.GC.CollectionCount(1), gc2 = System.GC.CollectionCount(2);
            float started = Realtime, lastMoved = Realtime;
            Vector3 lastPos = Vector3.zero;
            int i = 0, jumps = 0;
            yield return null;
            while (Realtime - started < maxSec)
            {
                float dt = Time.unscaledDeltaTime;
                times.Add(dt);
                Vector3 p = beacon.transform.InverseTransformPoint(player.transform.position);
                if (dt > 0.040f && spikes.Count < 12) spikes.Add((dt * 1000f).ToString("F0") + " ms at " + (Realtime - started).ToString("F1") + " s, " + p.ToString("F1"));
                if (path == null)
                {
                    player.SetLookDir((beacon.transform.position + Vector3.up * 6f - player.transform.position).normalized, 0f);
                    player.SetControls(Vector3.zero, false, false, false, false, false, false, false, false, false, false, false);
                }
                else
                {
                    Vector3 to = path[i] - new Vector3(p.x, 0f, p.z);
                    to.y = 0f;
                    if (to.magnitude < 0.5f) { i++; if (i >= path.Count) break; yield return null; continue; }
                    player.SetLookDir(beacon.transform.TransformDirection(to.normalized), 0f);
                    bool jump = false;
                    if ((p - lastPos).magnitude > 0.25f) { lastPos = p; lastMoved = Realtime; }
                    else if (Realtime - lastMoved > 4f) { jump = true; jumps++; lastMoved = Realtime; }
                    player.SetControls(Vector3.forward, false, false, false, false, false, false, jump, false, false, false, false);
                }
                yield return null;
            }
            player.SetControls(Vector3.zero, false, false, false, false, false, false, false, false, false, false, false);
            if (times.Count == 0) { Note("frames " + label + ": none"); yield break; }
            List<float> sorted = new List<float>(times);
            sorted.Sort();
            float sum = 0f;
            foreach (float t in times) sum += t;
            int over33 = 0, over50 = 0;
            foreach (float t in times) { if (t > 0.0333f) over33++; if (t > 0.050f) over50++; }
            System.Func<float, string> ms = t => (t * 1000f).ToString("F1");
            Note("frames " + label + ": " + times.Count + " in " + sum.ToString("F1") + " s" + (path != null ? " (waypoint " + i + " of " + path.Count + ", jumps " + jumps + ")" : "") +
                 "; mean " + ms(sum / times.Count) + " ms (" + (times.Count / sum).ToString("F0") + " fps), median " + ms(sorted[sorted.Count / 2]) +
                 ", 99% " + ms(sorted[(int)(sorted.Count * 0.99f)]) + ", worst " + ms(sorted[sorted.Count - 1]) +
                 "; over 33 ms " + over33 + ", over 50 ms " + over50 + "; collections " + (System.GC.CollectionCount(0) - gc0) + "/" + (System.GC.CollectionCount(1) - gc1) + "/" + (System.GC.CollectionCount(2) - gc2));
            foreach (string s in spikes) Note("  spike " + s);
        }

        // ---- lighting it, as a player: on the deck by the brazier, looking at it, the game's own hover and use ----

        static IEnumerator Light()
        {
            SetLit(false);
            yield return Wait(2f);
            LighthouseBrazier fire = beacon.GetComponentInChildren<LighthouseBrazier>(true);
            if (fire == null) { Note("the brazier MISSING"); yield break; }
            Note("the tower's own hover (should be empty): '" + beacon.GetHoverText() + "', its own use: " + beacon.Interact(player, false, false));
            Cost[] fuel = null;
            IsletTier tier = IsletBeacons.TierOf(Utils.GetPrefabName(beacon.gameObject));
            if (tier != null && tier.BeaconFuel.Count > 0) fuel = tier.BeaconFuel[0];
            if (fuel == null) { Note("no fuel known"); yield break; }
            Inventory bag = player.GetInventory();
            foreach (Cost c in fuel) bag.AddItem(ZNetScene.instance.GetPrefab(c.Item), c.Amount);
            int before = Creatures();
            PlayerController control = player.GetComponent<PlayerController>();
            GameCamera gc = GameCamera.instance;
            Traverse.Create(player).Field("m_debugFly").SetValue(false);
            ShowPlayer(true);
            yield return Go(L(IsletLighthouses.StairPoint(IsletLighthouses.Steps + 5, 2.1f) + Vector3.up * 0.2f));
            yield return Wait(1.5f);
            if (control != null) control.enabled = false;
            if (gc != null) { gc.enabled = true; Traverse.Create(gc).Field("m_distance").SetValue(3f); }
            GameObject hovered = null;
            float from = Realtime;
            while (Realtime - from < 3f)
            {
                Camera aim = Utils.GetMainCamera();
                Vector3 look = (fire.transform.position - (aim != null ? aim.transform.position : player.transform.position + Vector3.up * 1.6f)).normalized;
                player.SetLookDir(look, 0f);
                Traverse.Create(player).Field("m_lookYaw").SetValue(Quaternion.Euler(0f, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg, 0f));
                Traverse.Create(player).Field("m_lookPitch").SetValue(-Mathf.Asin(Mathf.Clamp(look.y, -1f, 1f)) * Mathf.Rad2Deg);
                player.SetControls(Vector3.zero, false, false, false, false, false, false, false, false, false, false, false);
                hovered = player.GetHoverObject();
                yield return null;
            }
            bool viaHover = hovered != null && hovered.GetComponentInParent<LighthouseBrazier>() != null;
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "zz_1_at_the_brazier_unlit.png"));
            yield return Wait(0.6f);
            Note("on the deck by the brazier: the game's hover finds " + (hovered != null ? hovered.name : "nothing") + (viaHover ? " - the brazier" : " - NOT the brazier"));
            if (viaHover) Traverse.Create(player).Method("Interact", new object[] { hovered, false, false }).GetValue();
            else fire.Interact(player, false, false);
            yield return Wait(4f);
            Note("lit at the brazier" + (viaHover ? " (by the game's use key)" : " (DIRECTLY, not as a player)") + ": lit " + Lit() + ", creatures near " + before + " -> " + Creatures());
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "zz_2_at_the_brazier_lit.png"));
            yield return Wait(0.6f);
            yield return State("night_lit");
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "zz_3_at_the_brazier_lit_night.png"));
            yield return Wait(0.6f);
            if (gc != null) gc.enabled = false;
            if (control != null) control.enabled = true;
            Traverse.Create(player).Field("m_debugFly").SetValue(true);
            ShowPlayer(false);
            yield return State("night_lit");
            yield return Shoot("zz_4_lit_night_outside", Around(30f, 24f, 9f), Base(10f));
            int gone = 0;
            foreach (Character c in Character.GetAllCharacters().ToArray())
                if (c != null && !c.IsPlayer() && Utils.DistanceXZ(c.transform.position, at) < 45f && c.GetComponent<ZNetView>() != null) { ZNetScene.instance.Destroy(c.gameObject); gone++; }
            Note("the wave taken away: " + gone);
            SetLit(false);
            yield return Wait(2f);
            Note("left unlit: " + !Lit());
        }

        static int Creatures()
        {
            int n = 0;
            foreach (Character c in Character.GetAllCharacters())
                if (c != null && !c.IsPlayer() && Utils.DistanceXZ(c.transform.position, at) < 45f) n++;
            return n;
        }

        // ---- what's there ----

        static IsletBeacon Find()
        {
            foreach (IsletBeacon b in Object.FindObjectsOfType<IsletBeacon>())
                if (b != null && Utils.DistanceXZ(b.transform.position, at) < 20f && Utils.GetPrefabName(b.gameObject).StartsWith("IoV_Lighthouse_")) return b;
            return null;
        }

        static bool Lit()
        {
            ZNetView v = beacon != null ? beacon.GetComponent<ZNetView>() : null;
            return v != null && v.IsValid() && v.GetZDO().GetBool(IsletBeacons.LitKey, false);
        }

        static void SetLit(bool lit)
        {
            ZNetView v = beacon != null ? beacon.GetComponent<ZNetView>() : null;
            if (v == null || !v.IsValid()) { Note("  can't set it " + (lit ? "lit" : "unlit") + ": not loaded"); return; }
            if (!v.IsOwner()) v.ClaimOwnership();
            v.GetZDO().Set(IsletBeacons.LitKey, lit);
        }

        static IEnumerator State(string state)
        {
            SetTime(state.StartsWith("night") ? 0.02f : 0.5f);
            if (beacon == null) beacon = Find();
            SetLit(state.EndsWith("_lit"));
            yield return Wait(2.5f);
        }

        static void SetTime(float t)
        {
            if (EnvMan.instance == null) return;
            EnvMan.instance.m_debugTimeOfDay = t >= 0f;
            EnvMan.instance.m_debugTime = Mathf.Max(0f, t);
            EnvMan.instance.m_debugEnv = t >= 0f ? "Clear" : "";
        }

        static void ShowPlayer(bool show)
        {
            foreach (Renderer r in player.GetComponentsInChildren<Renderer>(true)) if (r != null) r.enabled = show;
        }

        // ---- places ----

        static Vector3 Around(float yaw, float distance, float height)
        {
            Vector3 d = beacon.transform.rotation * (Quaternion.Euler(0f, yaw, 0f) * Vector3.forward);
            return beacon.transform.position + d * distance + Vector3.up * height;
        }

        static Vector3 Hover() { return new Vector3(at.x - 30f, water + 34f, at.z - 30f); }

        static Vector3 Base(float height) { return beacon.transform.position + Vector3.up * height; }

        static Vector3 OpenSea()
        {
            Vector3 best = Vector3.back;
            int bestWet = -1;
            for (int k = 0; k < 8; k++)
            {
                Vector3 d = Quaternion.Euler(0f, k * 45f + 20f, 0f) * Vector3.forward;
                int wet = 0;
                for (float f = 40f; f <= 330f; f += 30f)
                {
                    Vector3 p = at + d * f;
                    if (WorldGenerator.instance.GetHeight(p.x, p.z) < water - 2f) wet++;
                }
                if (wet > bestWet) { bestWet = wet; best = d; }
            }
            return best;
        }

        static IEnumerator Go(Vector3 to)
        {
            player.TeleportTo(to, player.transform.rotation, true);
            yield return Wait(1f);
            float by = Realtime + 60f;
            while (player != null && player.IsTeleporting() && Realtime < by) yield return Wait(0.5f);
            Rigidbody body = player != null ? player.GetComponent<Rigidbody>() : null;
            if (body != null) body.linearVelocity = Vector3.zero;
        }

        static IEnumerator Shoot(string name, Vector3 from, Vector3 lookAt)
        {
            if (GameCamera.instance != null) GameCamera.instance.enabled = false;
            Camera cam = Utils.GetMainCamera();
            if (cam == null) { Note("  no camera for " + name); yield break; }
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(lookAt - from));
            yield return Wait(1.5f);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
            yield return Wait(0.8f);
            Note("  " + name);
        }

        static float Realtime { get { return UnityEngine.Time.realtimeSinceStartup; } }

        static IEnumerator Wait(float seconds) { yield return new WaitForSecondsRealtime(seconds); }
    }
}
#endif
