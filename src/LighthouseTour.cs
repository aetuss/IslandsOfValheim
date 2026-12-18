#if IOV_DEV
using System.Collections;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using UnityEngine;

namespace IslandsOfValheim
{
    // Development only (AutoTour's "lighthouse"): the lighthouse on its test islet (IsletBuilder.LighthouseTestName),
    // pictured by day and by night, unlit and lit, close up and from the sea at three distances (the player moved out
    // with the camera, so what loads from afar is what shows). Before the pictures: what the game made of it (its parts'
    // materials, the game's pieces it borrows from) and a vanilla stone wall and wooden wall set beside it for a
    // picture, to match our unwrapping to the game's (both gone before the rest). After them: lighting it at its door
    // as a player does (its fuel given), the fuel taken, the wave come; the wave taken away again.
    // So that it never hangs: every wait has its limit, and a watchdog quits the game should the tour fall silent.
    static class LighthouseTour
    {
        static System.Action<string> say;
        static string dir;
        internal static bool insideOnly; // (the inside and its walls only: no outside pictures)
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
            Probe();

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
            List<Renderer> hidden = new List<Renderer>();
            foreach (Renderer r in player.GetComponentsInChildren<Renderer>(true))
                if (r != null && r.enabled) { r.enabled = false; hidden.Add(r); }

            yield return Go(Hover());
            float by = Realtime + 90f;
            while ((beacon = Find()) == null && Realtime < by) yield return Wait(1f);
            if (beacon == null) { Note("no lighthouse came on the islet"); yield break; }
            yield return Wait(4f);
            // its door to the noon sun (the test islet places it so since the third tour; one placed before is turned)
            ZNetView turnView = beacon.GetComponent<ZNetView>();
            if (Mathf.Abs(Mathf.DeltaAngle(beacon.transform.eulerAngles.y, 180f)) > 1f && turnView != null && turnView.IsValid())
            {
                if (!turnView.IsOwner()) turnView.ClaimOwnership();
                beacon.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                turnView.GetZDO().SetRotation(beacon.transform.rotation);
            }
            Note("the lighthouse at " + beacon.transform.position.ToString("F1") + ", turned " + beacon.transform.eulerAngles.y.ToString("F0"));
            Describe();
            SetLit(false);
            yield return Wait(2f);

            if (!insideOnly) {
            // the unwrapping beside the game's: a stone wall and a wooden wall of the game's, close
            List<GameObject> props = new List<GameObject>();
            props.Add(Prop("stone_wall_4x2", Local(new Vector3(4.6f, 0f, 1.2f)), 90f));
            props.Add(Prop("woodwall", Local(new Vector3(-4.2f, 0f, 1.6f)), 90f));
            yield return Shoot("00_scale_stone", Local(new Vector3(6.5f, 2.2f, 6.5f)), Local(new Vector3(2.5f, 1.8f, 0.8f)));
            yield return Shoot("00_scale_wood", Local(new Vector3(-6.5f, 2.2f, 6.5f)), Local(new Vector3(-2.5f, 1.8f, 1.0f)));
            foreach (GameObject p in props) if (p != null) Object.Destroy(p);

            // close: by day and night, unlit and lit
            string[] states = { "day_unlit", "day_lit", "night_lit", "night_unlit" };
            foreach (string state in states)
            {
                yield return State(state);
                yield return Shoot(state + "_1_front", Around(0f, 11f, 2.2f), Base(5.5f));
                if (state == "night_lit") yield return MeasureFps(state);
                yield return Shoot(state + "_2_three_quarter", Around(38f, 17f, 6f), Base(6.5f));
                yield return Shoot(state + "_3_door", Around(8f, 4.6f, 1.7f), Base(1.9f));
                yield return Shoot(state + "_4_lantern", Around(-28f, 6.5f, 10.5f), Base(9.2f));
                if (state == "day_unlit") yield return Shoot(state + "_5_back", Around(180f, 15f, 3f), Base(6f));
                if (state == "day_unlit") yield return MeasureFps(state);
            }

            // from the sea, the player out there too
            Vector3 way = OpenSea();
            foreach (float d in new[] { 60f, 150f })
            {
                Vector3 eye = new Vector3(at.x, water + 4f, at.z) + way * d;
                yield return Go(eye + Vector3.up * 2f);
                yield return Wait(6f);
                beacon = Find();
                Note("at " + d.ToString("F0") + " m: the lighthouse " + (beacon != null ? "loaded" : "NOT loaded"));
                foreach (string state in new[] { "night_lit", "night_unlit", "day_unlit", "day_lit" })
                {
                    yield return State(state);
                    yield return Shoot("far" + d.ToString("000") + "_" + state, eye, BaseAt(7f));
                }
            }

            }
            else { yield return State("day_unlit"); yield return Shoot("out_1_day", Around(38f, 30f, 7f), Base(8.5f)); }
            // in by the door, up the stair (the player walking it), the brazier lit as a player lights it
            yield return Go(Hover());
            by = Realtime + 60f;
            while ((beacon = Find()) == null && Realtime < by) yield return Wait(1f);
            yield return Wait(3f);
            if (beacon != null) yield return Inside();
            if (beacon != null) yield return Climb();
            if (beacon != null) yield return Opening();
            if (beacon != null) yield return Walls();
            if (beacon != null) yield return CloseUps();
            if (beacon != null) yield return Light();

            // back
            SetTime(-1f);
            foreach (Renderer r in hidden) if (r != null) r.enabled = true;
            if (GameCamera.instance != null) GameCamera.instance.enabled = true;
            Traverse.Create(player).Field("m_debugFly").SetValue(false);
            player.TeleportTo(start, player.transform.rotation, true);
            yield return Wait(12f);
            if (Game.instance != null) Traverse.Create(Game.instance).Method("SavePlayerProfile", new object[] { false }).GetValue();
            Note("the character back at " + player.transform.position.ToString("F0") + " and saved");
        }

        // ---- inside ----

        // The door opened as a player opens it (the climb starts outside it).
        static IEnumerator Inside()
        {
            yield return State("day_unlit");
            LighthouseDoor door = beacon.GetComponentInChildren<LighthouseDoor>(true);
            if (door == null) { Note("the door: MISSING"); yield break; }
            ZNetView v = beacon.GetComponent<ZNetView>();
            if (v != null && v.IsValid()) { if (!v.IsOwner()) v.ClaimOwnership(); v.GetZDO().Set(LighthouseDoor.OpenKey, false); }
            yield return Wait(1.5f);
            Note("the door shut: hover '" + door.GetHoverText().Replace("\n", " | ") + "', turned " + door.transform.localEulerAngles.y.ToString("F0"));
            bool used = door.Interact(player, false, false);
            yield return Wait(2.5f);
            Note("the door used: " + used + ", open " + (v != null && v.GetZDO().GetBool(LighthouseDoor.OpenKey, false)) + ", turned " + door.transform.localEulerAngles.y.ToString("F0"));
            landing = FindLanding();
            bay = FindBay();
            Note("the floor where the stair comes up: " + (landing > -999f ? "from " + landing.ToString("F0") + " degrees" : "NOT FOUND") + "; the gallery's doorway: " + (bay > -999f ? "at " + bay.ToString("F0") + " degrees" : "NOT FOUND") + " (the tower's own space)");
        }

        static float landing = -1000f; // where the lantern room's floor starts, out from the well, degrees round the tower's axis in its own space
        static float bay = -1000f;     // the middle of the lantern room's doorway onto the gallery

        // A point round the tower's axis (its own space): degrees, radius, height.
        static Vector3 Ring(float degrees, float r, float y)
        {
            float a = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
        }

        // Where the floor is: the run of angles where, 1.45 m out, the ground is the floor's height.
        static float FindLanding()
        {
            float first = -1000f, best = -1000f;
            int run = 0, bestRun = 0;
            for (int i = 0; i < 720; i += 5)
            {
                float y;
                bool on = GroundAt(Ring(i, 1.45f, IsletLighthouses.LandingY + 1.2f), out y) && Mathf.Abs(y - IsletLighthouses.LandingY) < 0.12f;
                if (on) { if (run == 0) first = i; run++; if (run > bestRun) { bestRun = run; best = first; } }
                else run = 0;
            }
            return bestRun >= 6 ? best % 360f : -1000f;
        }

        // The doorway onto the gallery: the run of angles where a ray out from the room, at knee height, goes past the
        // sill wall (2 m) to the gallery's rail.
        static float FindBay()
        {
            int mask = LayerMask.GetMask("Default", "static_solid", "terrain", "piece");
            float sum = 0f;
            int n = 0;
            for (int i = 0; i < 360; i += 5)
            {
                Vector3 o = Local(Ring(i, 1.25f, IsletLighthouses.LandingY + 0.5f), false); // (out past the rail along the floor's edge)
                Vector3 d = (Local(Ring(i, 2f, IsletLighthouses.LandingY + 0.5f), false) - o).normalized;
                RaycastHit hit;
                if (Physics.Raycast(o, d, out hit, 4f, mask) && hit.distance + 1.25f > 3f) { sum += i; n++; }
            }
            return n > 0 ? sum / n : -1000f;
        }

        // The ground under a point of the tower's own space, in its own space's height.
        static bool GroundAt(Vector3 local, out float y)
        {
            y = 0f;
            Vector3 w = beacon.transform.TransformPoint(local);
            RaycastHit hit;
            int mask = LayerMask.GetMask("Default", "static_solid", "terrain", "piece");
            if (!Physics.Raycast(w, Vector3.down, out hit, 3f, mask)) return false;
            y = beacon.transform.InverseTransformPoint(hit.point).y;
            return true;
        }

        // The player walks in by the door, up the stair as a player would (the game's own movement, steered round the
        // well toward the higher ground), up through the floor's opening, and out through the doorway onto the gallery;
        // the game's own camera behind, pictured on the way (2026-12-18: the first was cramped, the gallery out of reach).
        static IEnumerator Climb()
        {
            yield return State("day_unlit");
            CapsuleCollider capsule = player.GetComponent<CapsuleCollider>();
            Note("the player: capsule " + (capsule != null ? capsule.radius.ToString("F2") + " x " + capsule.height.ToString("F2") : "?") + ", slides from " + Traverse.Create(player).Field("m_minSlideDegreesPlayer").GetValue<float>().ToString("F0") + " degrees");
            PlayerController control = player.GetComponent<PlayerController>();
            GameCamera gc = GameCamera.instance;
            Traverse.Create(player).Field("m_debugFly").SetValue(false);
            yield return Go(beacon.transform.TransformPoint(new Vector3(0f, 0.8f, IsletLighthouses.PlinthR + 0.25f))); // out on the threshold step, before the open door
            yield return Wait(2f);
            if (control != null) control.enabled = false;
            foreach (Renderer r in player.GetComponentsInChildren<Renderer>(true)) if (r != null) r.enabled = true;
            if (gc != null) { gc.enabled = true; Traverse.Create(gc).Field("m_distance").SetValue(4f); }
            float started = Realtime, lastNote = 0f, sign = 0f;
            float topY = IsletLighthouses.LandingY - 0.15f;
            bool arrived = false;
            int stage = 0; // 0: in through the door; 1: round and up
            Vector3 lastPos = Vector3.zero;
            float lastMoved = Realtime;
            int jumps = 0, shot = 0;
            float[] shotAt = { 3f, 6f, 9f, IsletLighthouses.LandingY - 1.4f };
            string[] shotName = { "tp_1_stair_low", "tp_2_stair_mid", "tp_3_stair_high", "tp_4_up_through_the_opening" };
            float closest = 9f, camWorst = 0f;
            while (Realtime - started < 90f)
            {
                Vector3 p = beacon.transform.InverseTransformPoint(player.transform.position);
                float r = new Vector2(p.x, p.z).magnitude;
                float ang = Mathf.Atan2(p.z, p.x);
                Vector3 want = Vector3.forward;
                if (stage == 0)
                {
                    want = new Vector3(0f, 0f, 1.5f) - new Vector3(p.x, 0f, p.z); // to just inside the door
                    if (want.magnitude < 0.3f || (p.z < 1.7f && r < 1.9f)) stage = 1;
                }
                if (stage == 1)
                {
                    if (sign == 0f)
                    {
                        float ya, yb;
                        // (either side of the door, 60 degrees round: the stair's start is on one side, 30 degrees from it)
                        bool ha = GroundAt(Ring(90f + 60f, 1.45f, 1.8f), out ya);
                        bool hb = GroundAt(Ring(90f - 60f, 1.45f, 1.8f), out yb);
                        sign = (ha ? ya : -9f) >= (hb ? yb : -9f) ? 1f : -1f;
                        Note("  the stair goes " + (sign > 0 ? "anticlockwise" : "clockwise") + " in its own space (ground " + ya.ToString("F2") + " / " + yb.ToString("F2") + ")");
                    }
                    Vector3 tangent = new Vector3(-Mathf.Sin(ang), 0f, Mathf.Cos(ang)) * sign;
                    Vector3 outward = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                    want = tangent + outward * Mathf.Clamp((1.45f - r) * 3f, -0.8f, 0.8f);
                    if (p.y > 1.5f) closest = Mathf.Min(closest, r);
                }
                Camera climbCam = Utils.GetMainCamera();
                if (climbCam != null && stage == 1 && p.y > 1.2f) // (on the stair: coming in by the door the camera is still outside behind)
                {
                    Vector3 cl = beacon.transform.InverseTransformPoint(climbCam.transform.position);
                    if (cl.y > 0.6f && cl.y < IsletLighthouses.LandingY - 0.3f) camWorst = Mathf.Max(camWorst, new Vector2(cl.x, cl.z).magnitude);
                }
                else want = want.normalized;
                Vector3 dirWorld = beacon.transform.TransformDirection(want.normalized);
                dirWorld.y = 0f;
                player.SetLookDir(dirWorld.normalized, 0f);
                bool jump = false;
                if ((p - lastPos).magnitude > 0.3f) { lastPos = p; lastMoved = Realtime; }
                else if (Realtime - lastMoved > 4f) { jump = true; jumps++; lastMoved = Realtime; }
                player.SetControls(Vector3.forward, false, false, false, false, false, false, jump, false, false, false, false);
                if (shot < shotAt.Length && p.y > shotAt[shot])
                {
                    ScreenCapture.CaptureScreenshot(Path.Combine(dir, shotName[shot] + ".png"));
                    Note("  " + shotName[shot] + " (height " + p.y.ToString("F1") + ", " + r.ToString("F2") + " m out, the camera " + CameraOut() + ")");
                    shot++;
                }
                if (Realtime - lastNote > 3f)
                {
                    lastNote = Realtime;
                    Rigidbody body = player.GetComponent<Rigidbody>();
                    Note("  climbing " + (Realtime - started).ToString("F0") + " s: height " + p.y.ToString("F2") + ", " + r.ToString("F2") + " m out, round " + (ang * Mathf.Rad2Deg).ToString("F0") + ", on the ground " + player.IsOnGround() +
                         ", speed " + (body != null ? body.linearVelocity.magnitude.ToString("F2") : "?") + ", slope " + Traverse.Create(player).Method("GetSlopeAngle").GetValue<float>().ToString("F0") + ", the camera " + CameraOut() + ", jumps " + jumps);
                }
                if (p.y > topY) { arrived = true; break; }
                yield return null;
            }
            // a step on, onto the floor
            float more = Realtime;
            while (arrived && Realtime - more < 0.8f)
            {
                player.SetControls(Vector3.forward, false, false, false, false, false, false, false, false, false, false, false);
                yield return null;
            }
            player.SetControls(Vector3.zero, false, false, false, false, false, false, false, false, false, false, false);
            yield return Wait(0.6f);
            Vector3 end = beacon.transform.InverseTransformPoint(player.transform.position);
            Note("the climb: " + (arrived ? "UP in the lantern room" : "NOT up") + " after " + (Realtime - started).ToString("F0") + " s, " + jumps + " jumps, at height " + end.y.ToString("F2") + ", " + new Vector2(end.x, end.z).magnitude.ToString("F2") + " m out (on the stair never nearer the well than " + closest.ToString("F2") + " m); the camera on the way at most " + camWorst.ToString("F2") + " m from the axis (the wall at " + IsletLighthouses.InsideR.ToString("F2") + ")" + (camWorst < IsletLighthouses.InsideR + 0.01f ? " - OK" : " - IN THE WALL"));
            // looking round the room, to the brazier
            LighthouseBrazier fireAt = beacon.GetComponentInChildren<LighthouseBrazier>(true);
            Vector3 toFire = fireAt != null ? fireAt.transform.position - player.transform.position : beacon.transform.TransformDirection(new Vector3(-end.x, 0f, -end.z));
            toFire.y = 0f;
            player.SetLookDir(toFire.normalized, 0f);
            yield return Wait(1.2f);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "tp_5_lantern_room.png"));
            yield return Wait(0.6f);
            Note("  tp_5_lantern_room (the camera " + CameraOut() + ")");
            // out through the doorway onto the gallery
            bool outside = false;
            if (arrived && bay > -999f)
            {
                float from = Realtime;
                int leg = 0;
                lastMoved = Realtime; lastPos = Vector3.zero;
                while (Realtime - from < 25f)
                {
                    Vector3 p = beacon.transform.InverseTransformPoint(player.transform.position);
                    Vector3 target = leg == 0 ? Ring(bay, 1.25f, p.y) : Ring(bay, 3.0f, p.y);
                    Vector3 to = target - p; to.y = 0f;
                    if (leg == 0 && to.magnitude < 0.35f) leg = 1;
                    float r = new Vector2(p.x, p.z).magnitude;
                    if (leg == 1 && r > 2.75f) { outside = Mathf.Abs(p.y - IsletLighthouses.LandingY) < 0.3f; break; }
                    player.SetLookDir(beacon.transform.TransformDirection(to.normalized), 0f);
                    bool jump = false;
                    if ((p - lastPos).magnitude > 0.3f) { lastPos = p; lastMoved = Realtime; }
                    else if (Realtime - lastMoved > 4f) { jump = true; jumps++; lastMoved = Realtime; }
                    player.SetControls(Vector3.forward, false, false, false, false, false, false, jump, false, false, false, false);
                    yield return null;
                }
                player.SetControls(Vector3.zero, false, false, false, false, false, false, false, false, false, false, false);
                yield return Wait(0.8f);
                Vector3 g = beacon.transform.InverseTransformPoint(player.transform.position);
                Note("the gallery: " + (outside ? "OUT on it" : "NOT out") + " after " + (Realtime - from).ToString("F0") + " s, at " + new Vector2(g.x, g.z).magnitude.ToString("F2") + " m out, height " + g.y.ToString("F2") + ", jumps " + jumps);
                // looking along the gallery, the lantern room's wall on one side, the rail and the sea on the other
                float ga = Mathf.Atan2(g.z, g.x);
                player.SetLookDir(beacon.transform.TransformDirection(new Vector3(-Mathf.Sin(ga), 0f, Mathf.Cos(ga))), 0f);
                yield return Wait(1.2f);
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, "tp_6_gallery.png"));
                yield return Wait(0.6f);
                Note("  tp_6_gallery");
            }
            if (gc != null) gc.enabled = false;
            foreach (Renderer r in player.GetComponentsInChildren<Renderer>(true)) if (r != null) r.enabled = false;
            if (control != null) control.enabled = true;
            Traverse.Create(player).Field("m_debugFly").SetValue(true);
        }

        // The way up into the lantern room seen as the user saw it (2026-12-18: "closed, but you go up and down through
        // it"): from the ground floor straight up the well, from the stair a turn below the top looking up, halfway up
        // through the floor's opening looking up, and from the room down the well.
        static IEnumerator Opening()
        {
            // by day, then by night with only the sconces lighting it (2026-12-18: the inside was a dim blue climb)
            foreach (string state in new[] { "day_unlit", "night_unlit" })
            {
                yield return State(state);
                yield return Opening(state.StartsWith("night") ? "_night" : "");
            }
            yield return State("day_unlit");
        }

        static IEnumerator Opening(string suffix)
        {
            if (landing < -999f) { Note("the opening: the floor not found, no pictures"); yield break; }
            float top = IsletLighthouses.LandingY;
            PlayerController control = player.GetComponent<PlayerController>();
            GameCamera gc = GameCamera.instance;
            Traverse.Create(player).Field("m_debugFly").SetValue(false);
            foreach (Renderer r in player.GetComponentsInChildren<Renderer>(true)) if (r != null) r.enabled = true;
            // the player on the stair under the opening, then a turn lower, then on the floor; the game's camera, looking
            // up (and down from the floor), as the user looked
            float[] degs = { landing + 260f, landing + 260f, landing + 60f, 90f };
            float[] heights = { top - 1.0f, top - 5.6f, top + 0.6f, 1.0f };
            string[] names = { "look_1_up_under_the_opening", "look_2_up_a_turn_lower", "look_3_down_from_the_floor", "look_4_floor_by_the_door" };
            for (int i = 0; i < 4; i++)
            {
                float y;
                if (!GroundAt(Ring(degs[i], i == 3 ? 0.9f : 1.45f, heights[i]), out y)) { Note("  no ground for " + names[i]); continue; }
                yield return Go(Local(Ring(degs[i], i == 3 ? 0.9f : 1.45f, y + 0.1f), false));
                if (control != null) control.enabled = false;
                if (gc != null) { gc.enabled = true; Traverse.Create(gc).Field("m_distance").SetValue(4f); }
                Vector3 at = Ring(degs[i], 1.45f, 0f);
                Vector3 inward = new Vector3(-at.x, 0f, -at.z).normalized;
                Vector3 look = i < 2 ? inward * 0.35f + Vector3.up : i == 2 ? (Ring(landing + 250f, 1.3f, 0f) - at).normalized + Vector3.down * 0.9f : (Ring(90f, 2.4f, 0f) - Ring(90f, 0.9f, 0f)).normalized + Vector3.down * 0.7f;
                float from = Realtime;
                while (Realtime - from < 2f) { player.SetLookDir(beacon.transform.TransformDirection(look.normalized), 0f); player.SetControls(Vector3.zero, false, false, false, false, false, false, false, false, false, false, false); yield return null; }
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, names[i] + suffix + ".png"));
                yield return Wait(0.6f);
                if (i == 0)
                {
                    // (the same, the player hidden: is what shows by the wall the player's own, 2026-12-18's check)
                    List<Renderer> body = new List<Renderer>();
                    foreach (Renderer r in player.GetComponentsInChildren<Renderer>(true)) if (r != null && r.enabled) { r.enabled = false; body.Add(r); }
                    yield return Wait(0.3f);
                    ScreenCapture.CaptureScreenshot(Path.Combine(dir, names[i] + suffix + "_noplayer.png"));
                    yield return Wait(0.6f);
                    foreach (Renderer r in body) r.enabled = true;
                    if (suffix == "")
                    {
                        // whatever is drawn inside the shaft up there, but the lighthouse's own: what showed by the wall
                        List<string> found = new List<string>();
                        foreach (Renderer r in Object.FindObjectsOfType<Renderer>())
                        {
                            if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                            Vector3 c = beacon.transform.InverseTransformPoint(r.bounds.center);
                            if (new Vector2(c.x, c.z).magnitude > 2.3f || c.y < 7f || c.y > 11.5f) continue;
                            Transform root = r.transform;
                            while (root.parent != null) root = root.parent;
                            found.Add(r.GetType().Name + " " + r.name + " of " + root.name + (r.sharedMaterial != null ? " [" + r.sharedMaterial.name + "]" : "") + " at " + c.ToString("F2") + " size " + r.bounds.size.ToString("F2"));
                        }
                        Note("  drawn in the shaft 7 to 11.5 m up: " + found.Count);
                        foreach (string s in found) Note("    " + s);
                    }
                }
                Note("  " + names[i] + suffix + " (standing at " + y.ToString("F1") + ", the camera " + CameraOut() + ")");
            }
            if (gc != null) gc.enabled = false;
            foreach (Renderer r in player.GetComponentsInChildren<Renderer>(true)) if (r != null) r.enabled = false;
            if (control != null) control.enabled = true;
            Traverse.Create(player).Field("m_debugFly").SetValue(true);
        }
        // How far out from the tower's axis the game's camera is, and its height in the tower's space.
        static string CameraOut()
        {
            Camera cam = Utils.GetMainCamera();
            if (cam == null) return "?";
            Vector3 c = beacon.transform.InverseTransformPoint(cam.transform.position);
            return new Vector2(c.x, c.z).magnitude.ToString("F2") + " m out at " + c.y.ToString("F1");
        }

        // ---- what stops you and the camera (the user's try, 2026-12-17: through the wall from the stair, the camera
        // out through it, a closed ceiling overhead that you went through) ----

        static IEnumerator Walls()
        {
            yield return State("day_unlit");
            GameCamera gc = GameCamera.instance;
            int camMask = gc != null ? Traverse.Create(gc).Field("m_blockCameraMask").GetValue<LayerMask>().value : 0;
            if (camMask == 0) camMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");
            // out from the well's middle, all round and up: the inside wall must stop a ray (the door's way left out)
            int outTold = 0, outMissed = 0;
            float farthest = 0f;
            foreach (float h in new[] { 1.2f, 3f, 5f, 7f, 9f, 10.5f })
                for (int deg = 0; deg < 360; deg += 30)
                {
                    if (h < 3f && Mathf.Abs(Mathf.DeltaAngle(deg, 90f)) < 40f) continue;
                    Vector3 o = Local(Ring(deg, 0.1f, h), false);
                    Vector3 d = (Local(Ring(deg, 1f, h), false) - o).normalized;
                    RaycastHit hit;
                    outTold++;
                    if (Physics.Raycast(o, d, out hit, 4f, camMask)) farthest = Mathf.Max(farthest, 0.1f + hit.distance);
                    else { outMissed++; if (outMissed <= 4) Note("  OUT through the wall at " + deg + " degrees, " + h.ToString("F1") + " m up"); }
                }
            Note("the inside wall: " + (outTold - outMissed) + " of " + outTold + " rays out stopped, the farthest " + farthest.ToString("F2") + " m from the axis (the wall at " + IsletLighthouses.InsideR.ToString("F2") + ")");
            // up from over the stair: the turn above (or the floor) must stop a ray
            int upTold = 0, upMissed = 0;
            foreach (float h in new[] { 1.5f, 3f, 4.5f, 6f })
                for (int deg = 0; deg < 360; deg += 30)
                {
                    float y;
                    if (!GroundAt(Ring(deg, 1.45f, h), out y)) continue;
                    upTold++;
                    if (!Physics.Raycast(Local(Ring(deg, 1.45f, y + 0.3f), false), Vector3.up, 5.5f, camMask)) { upMissed++; if (upMissed <= 4) Note("  UP through the stair at " + deg + " degrees, " + y.ToString("F1") + " m up"); }
                }
            Note("over the stair: " + (upTold - upMissed) + " of " + upTold + " rays up stopped");
            int railMissed = 0;
            for (int deg = 0; deg < 360; deg += 30)
                if (!Physics.Raycast(Local(Ring(deg, 2.9f, IsletLighthouses.LandingY + 0.5f), false), (Local(Ring(deg, 4f, IsletLighthouses.LandingY + 0.5f), false) - Local(Ring(deg, 2.9f, IsletLighthouses.LandingY + 0.5f), false)).normalized, 1f, camMask)) railMissed++;
            Note("the gallery's rail: " + (12 - railMissed) + " of 12 rays out stopped");

            // the player on the stair, pushing into the wall, the game's own camera behind
            PlayerController control = player.GetComponent<PlayerController>();
            Traverse.Create(player).Field("m_debugFly").SetValue(false);
            foreach (Renderer r in player.GetComponentsInChildren<Renderer>(true)) if (r != null) r.enabled = true;
            int k = 0;
            float worstPlayer = 0f, worstCam = 0f;
            foreach (float deg in new[] { 200f, 20f, 290f, 110f })
            {
                k++;
                float h = 1.0f + k * 2.2f, y;
                if (!GroundAt(Ring(deg, 1.45f, h), out y)) { Note("  no stair under " + deg + " degrees at " + h.ToString("F1")); continue; }
                yield return Go(Local(Ring(deg, 1.45f, y + 0.15f), false));
                if (control != null) control.enabled = false;
                if (gc != null) { gc.enabled = true; Traverse.Create(gc).Field("m_distance").SetValue(4f); }
                yield return Wait(1f);
                float maxR = 0f, maxCam = 0f;
                for (int phase = 0; phase < 2; phase++)
                {
                    float from = Realtime;
                    while (Realtime - from < (phase == 0 ? 2.5f : 1.5f))
                    {
                        Vector3 pl = beacon.transform.InverseTransformPoint(player.transform.position);
                        Vector3 outW = beacon.transform.TransformDirection(new Vector3(pl.x, 0f, pl.z).normalized);
                        player.SetLookDir(phase == 0 ? outW : -outW, 0f);
                        player.SetControls(phase == 0 ? Vector3.forward : Vector3.zero, false, false, false, false, false, false, false, false, false, false, false);
                        maxR = Mathf.Max(maxR, new Vector2(pl.x, pl.z).magnitude);
                        Camera cam = Utils.GetMainCamera();
                        if (cam != null)
                        {
                            Vector3 cl = beacon.transform.InverseTransformPoint(cam.transform.position);
                            if (cl.y < IsletLighthouses.LandingY - 0.3f) maxCam = Mathf.Max(maxCam, new Vector2(cl.x, cl.z).magnitude);
                        }
                        yield return null;
                    }
                }
                worstPlayer = Mathf.Max(worstPlayer, maxR);
                worstCam = Mathf.Max(worstCam, maxCam);
                Note("  on the stair at " + deg + " degrees, " + y.ToString("F1") + " m up: pushed into the wall the player got " + maxR.ToString("F2") + " m out, the camera " + maxCam.ToString("F2") + " m out");
            }
            Note("the walls held: the player at most " + worstPlayer.ToString("F2") + " m out (the wall " + IsletLighthouses.InsideR.ToString("F2") + ", the player's half-width 0.49), the camera at most " + worstCam.ToString("F2") + " m out" + (worstPlayer < IsletLighthouses.InsideR - 0.44f && worstCam < IsletLighthouses.InsideR + 0.01f ? " - OK" : " - NOT OK"));
            player.SetControls(Vector3.zero, false, false, false, false, false, false, false, false, false, false, false);
            if (gc != null) gc.enabled = false;
            foreach (Renderer r in player.GetComponentsInChildren<Renderer>(true)) if (r != null) r.enabled = false;
            if (control != null) control.enabled = true;
            Traverse.Create(player).Field("m_debugFly").SetValue(true);
        }
        // ---- close by: the wood and the roof at about a metre (2026-12-18's check: the game's wood pictures were coarse
        // blocks there), the door shut, by day ----

        static IEnumerator CloseUps()
        {
            yield return State("day_unlit");
            float top = IsletLighthouses.LandingY;
            float deg = landing > -999f ? landing - 160f : 0f, y;
            // the stair's handrail and its posts, from the stair a little above
            if (GroundAt(Ring(deg, 1.45f, 8f), out y))
                yield return Shoot("cu_1_handrail", Local(Ring(deg - 14f, 1.55f, y + 1.55f), false), Local(Ring(deg, 0.93f, y + 0.85f), false));
            // the gallery's rail and posts, from the gallery
            if (bay > -999f)
            {
                yield return Shoot("cu_2_gallery_rail", Local(Ring(bay + 18f, 2.75f, top + 1.45f), false), Local(Ring(bay + 30f, 3.65f, top + 0.6f), false));
                // a post of the lantern room's doorway and the head beam, from inside
                yield return Shoot("cu_3_lantern_post", Local(Ring(bay - 40f, 1.2f, top + 1.6f), false), Local(Ring(bay - 22.5f, 2.1f, top + 1.7f), false));
                // the roof's eave and shingles, from the gallery looking up and along
                yield return Shoot("cu_6_roof_from_gallery", Local(Ring(bay + 60f, 3.55f, top + 1.7f), false), Local(Ring(bay + 85f, 2.6f, IsletLighthouses.EaveY + 0.5f), false));
                // the soffit boards over the lantern room
                yield return Shoot("cu_7_ceiling", Local(Ring(bay + 180f, 0.6f, top + 1.5f), false), Local(Ring(bay + 120f, 1.4f, IsletLighthouses.EaveY), false));
            }
            // the lantern room's floor, looking down at it
            if (landing > -999f)
                yield return Shoot("cu_4_lantern_floor", Local(Ring(landing + 55f, 1.45f, top + 1.15f), false), Local(Ring(landing + 75f, 1.45f, top), false));
            // the user's five angles (2026-12-18): straight up from the stair's middle; a window from 1 m outside and from
            // inside; the lantern room's level from the stair under the opening; under the gallery from outside, 3 m off.
            // (the tower's own angles are the model's plus 180 degrees: its first sconce, its floor, its doorway agree)
            if (GroundAt(Ring(landing > -999f ? landing - 400f : 0f, 1.45f, 6.5f), out y))
                yield return Shoot("u1_up_from_the_stair", Local(Ring(landing - 400f, 1.45f, y + 1.7f), false), Local(Ring(landing - 400f, 1.1f, y + 9f), false));
            foreach (float[] w in new[] { new[] { 39.375f, 7.05f, 1f }, new[] { 219.375f, 4.55f, 2f } })
            {
                yield return Shoot("u2_window" + w[2] + "_outside_1m", Local(Ring(w[0] + 6f, 3.5f, w[1] + 0.15f), false), Local(Ring(w[0], 2.3f, w[1]), false));
                yield return Shoot("u3_window" + w[2] + "_inside", Local(Ring(w[0] - 28f, 1.25f, w[1] + 0.2f), false), Local(Ring(w[0], 2.2f, w[1]), false));
            }
            if (landing > -999f)
            {
                yield return Shoot("u4_lantern_level_from_the_stair", Local(Ring(landing - 110f, 1.45f, top - 0.9f), false), Local(Ring(landing - 55f, 2f, top + 0.15f), false));
                yield return Shoot("u4b_lantern_level_across", Local(Ring(landing + 40f, 1.2f, top + 1.2f), false), Local(Ring(landing - 120f, 2f, top - 0.1f), false));
            }
            for (int k = 0; k < 2; k++)
                yield return Shoot("u5_under_the_gallery_" + (k + 1), Local(Ring(150f + 120f * k, 5.9f, IsletLighthouses.LandingY - 1.6f), false), Local(Ring(150f + 120f * k + 8f, 2.9f, IsletLighthouses.LandingY - 0.3f), false));
            // the door, shut, from outside
            ZNetView v = beacon.GetComponent<ZNetView>();
            if (v != null && v.IsValid()) { if (!v.IsOwner()) v.ClaimOwnership(); v.GetZDO().Set(LighthouseDoor.OpenKey, false); }
            yield return Wait(1.5f);
            yield return Shoot("cu_5_door", Local(new Vector3(0.35f, 1.65f, IsletLighthouses.PlinthR + 0.6f), false), Local(new Vector3(0f, 1.45f, 2.7f), false));
            if (v != null && v.IsValid()) v.GetZDO().Set(LighthouseDoor.OpenKey, true);
            yield return Wait(1f);
        }

        // ---- lighting it ----

        static IEnumerator Light()
        {
            SetLit(false);
            yield return Wait(2f);
            LighthouseBrazier door = beacon.GetComponentInChildren<LighthouseBrazier>(true);
            Note("the brazier " + (door != null ? "at " + door.transform.position.ToString("F1") + ", hover: " + door.GetHoverText().Replace("\n", " | ") : "MISSING"));
            Note("the tower's own hover (should be empty): '" + beacon.GetHoverText() + "', its own use: " + beacon.Interact(player, false, false));
            if (door == null) yield break;
            Cost[] fuel = null;
            IsletTier tier = IsletBeacons.TierOf(Utils.GetPrefabName(beacon.gameObject));
            if (tier != null && tier.BeaconFuel.Count > 0) fuel = tier.BeaconFuel[0];
            if (fuel == null) { Note("no fuel known"); yield break; }
            Inventory bag = player.GetInventory();
            foreach (Cost c in fuel) bag.AddItem(ZNetScene.instance.GetPrefab(c.Item), c.Amount);
            int before = Creatures();
            string had = Count(bag, fuel);
            // as a player lights it: standing on the lantern room's floor a step from it, looking at it, the game's own
            // hover finding it and the game's own use key's path (Player.Interact) lighting it
            bool took = false, viaHover = false;
            PlayerController control = player.GetComponent<PlayerController>();
            GameCamera gc = GameCamera.instance;
            Vector3 bl = beacon.transform.InverseTransformPoint(door.transform.position);
            float bAng = Mathf.Atan2(bl.z, bl.x) * Mathf.Rad2Deg;
            // (a place on the floor itself, either side of it, 1.1 to 1.3 m from it: the stand's top is ground too)
            float standAng = bAng, sy = 0f;
            bool onFloor = false;
            foreach (float off in new[] { 50f, -50f, 60f, -60f, 70f, -70f })
            {
                float y;
                if (GroundAt(Ring(bAng + off, 1.4f, IsletLighthouses.LandingY + 1f), out y) && Mathf.Abs(y - IsletLighthouses.LandingY) < 0.1f) { standAng = bAng + off; sy = y; onFloor = true; break; }
            }
            if (onFloor)
            {
                Traverse.Create(player).Field("m_debugFly").SetValue(false);
                foreach (Renderer r in player.GetComponentsInChildren<Renderer>(true)) if (r != null) r.enabled = true;
                yield return Go(Local(Ring(standAng, 1.4f, sy + 0.1f), false));
                if (control != null) control.enabled = false;
                if (gc != null) { gc.enabled = true; Traverse.Create(gc).Field("m_distance").SetValue(3f); }
                float from = Realtime;
                GameObject hovered = null;
                while (Realtime - from < 3f)
                {
                    // (the screen's middle on it, as a player aims: the game's hover follows the camera's ray, not the eye's)
                    Camera aim = Utils.GetMainCamera();
                    Vector3 look = (door.transform.position - (aim != null ? aim.transform.position : player.transform.position + Vector3.up * 1.6f)).normalized;
                    player.SetLookDir(look, 0f);
                    // (the mouse's look: its yaw and pitch, which the game's camera follows; SetLookDir alone left it level)
                    Traverse.Create(player).Field("m_lookYaw").SetValue(Quaternion.Euler(0f, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg, 0f));
                    Traverse.Create(player).Field("m_lookPitch").SetValue(-Mathf.Asin(Mathf.Clamp(look.y, -1f, 1f)) * Mathf.Rad2Deg);
                    player.SetControls(Vector3.zero, false, false, false, false, false, false, false, false, false, false, false);
                    hovered = player.GetHoverObject();
                    yield return null;
                }
                viaHover = hovered != null && hovered.GetComponentInParent<LighthouseBrazier>() != null;
                {
                    // what the game's hover ray meets (Player.FindHoverObject: the camera's ray, its interact mask)
                    Camera aim = Utils.GetMainCamera();
                    int mask = Traverse.Create(player).Field("m_interactMask").GetValue<int>();
                    if (aim != null)
                    {
                        RaycastHit[] hits = Physics.RaycastAll(aim.transform.position, aim.transform.forward, 50f, mask);
                        System.Array.Sort(hits, (x, y) => x.distance.CompareTo(y.distance));
                        List<string> met = new List<string>();
                        for (int i = 0; i < hits.Length && i < 4; i++) met.Add(hits[i].collider.name + " (" + LayerMask.LayerToName(hits[i].collider.gameObject.layer) + (hits[i].collider.isTrigger ? ", trigger" : "") + ") at " + hits[i].distance.ToString("F2"));
                        float off = Vector3.Cross(aim.transform.forward, door.transform.position - aim.transform.position).magnitude;
                        Note("  the hover ray (mask " + mask + ", the brazier's layer in it " + ((mask & (1 << door.gameObject.layer)) != 0) + ", triggers hit " + Physics.queriesHitTriggers + ", passing " + off.ToString("F2") + " m from the bowl's middle): " + (met.Count > 0 ? string.Join("; ", met.ToArray()) : "nothing"));
                    }
                }
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, "zz_1_at_the_brazier_unlit.png"));
                yield return Wait(0.6f);
                Note("standing by the brazier (floor height " + sy.ToString("F2") + "): the game's hover finds " + (hovered != null ? hovered.name : "nothing") + (viaHover ? " - the brazier" : " - NOT the brazier") + "; the camera " + CameraOut());
                if (viaHover)
                {
                    Traverse.Create(player).Method("Interact", new object[] { hovered, false, false }).GetValue();
                    took = Lit();
                }
            }
            else Note("no floor to stand on by the brazier at " + standAng.ToString("F0") + " degrees");
            if (!viaHover) took = door.Interact(player, false, false); // (so the rest still runs; the line above says it failed)
            yield return Wait(4f);
            Note("lit at the brazier" + (viaHover ? " (by the game's use key)" : " (DIRECTLY, not as a player)") + ": lit " + Lit() + ", fuel " + had + " -> " + Count(bag, fuel) + ", creatures near " + before + " -> " + Creatures());
            Note("the brazier's hover now: " + door.GetHoverText().Replace("\n", " | "));
            if (viaHover)
            {
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, "zz_2_at_the_brazier_lit.png"));
                yield return Wait(0.6f);
                yield return State("night_lit");
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, "zz_3_at_the_brazier_lit_night.png"));
                yield return Wait(0.6f);
                // the fire itself, close, by night and by day (our own: no blue foot, no blocks)
                Vector3 bowlAt = door.transform.position;
                Vector3 eye = Local(Ring(bAng + 38f, 1.55f, IsletLighthouses.LandingY + 1.45f), false);
                yield return Shoot("zz_4_fire_close_night", eye, bowlAt + Vector3.up * 0.25f);
                yield return State("day_lit");
                yield return Shoot("zz_5_fire_close_day", eye, bowlAt + Vector3.up * 0.25f);
                Note("  zz_1..3 at the brazier; creatures near now " + Creatures());
            }
            if (gc != null) gc.enabled = false;
            foreach (Renderer r in player.GetComponentsInChildren<Renderer>(true)) if (r != null) r.enabled = false;
            if (control != null) control.enabled = true;
            Traverse.Create(player).Field("m_debugFly").SetValue(true);
            Note("took: " + took);
            yield return State("day_lit");
            yield return Shoot("zz_lit_at_brazier", Around(25f, 22f, 8f), Base(4f));
            // the wave taken away again (it stays on the test islet otherwise)
            int gone = 0;
            foreach (Character c in Character.GetAllCharacters().ToArray())
                if (c != null && !c.IsPlayer() && Utils.DistanceXZ(c.transform.position, at) < 45f && c.GetComponent<ZNetView>() != null) { ZNetScene.instance.Destroy(c.gameObject); gone++; }
            Note("the wave taken away: " + gone);
            SetLit(false);
            yield return Wait(2f);
            Note("left unlit: " + !Lit());
        }

        static string Count(Inventory bag, Cost[] fuel)
        {
            List<string> parts = new List<string>();
            foreach (Cost c in fuel) parts.Add(bag.CountItems(IsletBeacons.ItemName(c.Item), -1, true) + " " + c.Item);
            return string.Join(", ", parts.ToArray());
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
            if (state.EndsWith("_lit") && !particlesTold && beacon != null)
            {
                particlesTold = true;
                foreach (ParticleSystem p in beacon.GetComponentsInChildren<ParticleSystem>(true))
                {
                    Renderer r = p.GetComponent<Renderer>();
                    ParticleSystem.Particle[] all = new ParticleSystem.Particle[p.particleCount];
                    int got = p.GetParticles(all);
                    float top = float.MinValue;
                    for (int i = 0; i < got; i++)
                    {
                        Vector3 at3 = p.main.simulationSpace == ParticleSystemSimulationSpace.World ? all[i].position : p.transform.TransformPoint(all[i].position);
                        top = Mathf.Max(top, at3.y);
                    }
                    Note("  particles " + p.name + ": " + (p.isPlaying ? "playing" : "not playing") + ", " + p.particleCount + " now, renderer " + (r != null && r.enabled ? "on" : "off") +
                         (r != null && r.isVisible ? " seen" : "") + ", size " + p.main.startSize.constant.ToString("F1") + ", life " + p.main.startLifetimeMultiplier.ToString("F2") +
                         ", speed " + p.main.startSpeedMultiplier.ToString("F2") + ", space " + p.main.simulationSpace + ", scaling " + p.main.scalingMode + ", gravity " + p.main.gravityModifierMultiplier.ToString("F2") +
                         ", velocity " + p.velocityOverLifetime.enabled + " (y " + p.velocityOverLifetime.y.constant.ToString("F2") + " x" + p.velocityOverLifetime.yMultiplier.ToString("F2") + "), force " + p.forceOverLifetime.enabled +
                         ", from " + p.transform.position.y.ToString("F1") + " up to " + (got > 0 ? top.ToString("F1") : "-") + " (the roof's apex " + (beacon.transform.position.y + IsletLighthouses.ApexY).ToString("F1") + ")");
                }
            }
        }

        static bool particlesTold;

        static void SetTime(float t)
        {
            if (EnvMan.instance == null) return;
            EnvMan.instance.m_debugTimeOfDay = t >= 0f;
            EnvMan.instance.m_debugTime = Mathf.Max(0f, t);
            EnvMan.instance.m_debugEnv = t >= 0f ? "Clear" : "";
        }

        // Only the probe: the game's pieces, its fires' parts.
        internal static IEnumerator ProbeOnly(string toDir, System.Action<string> toNote)
        {
            dir = toDir;
            say = toNote;
            lastWord = Time.realtimeSinceStartup;
            Probe();
            // the pictures of the game's building materials (atlases: which part of each picture a piece uses), and how
            // the game's pieces of each land use them
            HashSet<string> dumped = new HashSet<string>();
            foreach (string name in new[] { "stone_wall_4x2", "stone_wall_2x1", "stone_floor_2x2", "stone_arch", "stone_pillar", "woodwall", "wood_pole2", "wood_door", "darkwood_roof", "wood_roof",
                "blackmarble_2x1x1", "blackmarble_column_1", "blackmarble_floor", "Piece_grausten_wall_1x2", "Piece_grausten_wall_2x2", "Piece_grausten_pillarbase_medium", "Piece_grausten_floor_2x2", "ashwood_wall", "ashwood_roof", "darkwood_beam" })
            {
                GameObject prefab = ZNetScene.instance.GetPrefab(name);
                if (prefab == null) { Note("uv " + name + ": none"); continue; }
                foreach (MeshRenderer r in prefab.GetComponentsInChildren<MeshRenderer>(true))
                {
                    MeshFilter f = r.GetComponent<MeshFilter>();
                    Material m = r.sharedMaterial;
                    if (f == null || f.sharedMesh == null || m == null || m.mainTexture == null || r.name.ToLowerInvariant().Contains("snow")) continue;
                    Mesh mesh = f.sharedMesh;
                    Note("uv " + name + "/" + r.name + ": " + m.name + " (" + m.shader.name + ") tex " + m.mainTexture.name + " ST " + m.GetVector("_MainTex_ST").ToString("F3") + " mesh " + mesh.bounds.size.ToString("F2") +
                         (mesh.isReadable ? " " + Density(mesh, Vector3.one) : " not readable") + " keywords [" + string.Join(" ", m.shaderKeywords) + "]");
                    foreach (string p in new[] { "_MainTex", "_BumpMap" })
                    {
                        Texture t = m.HasProperty(p) ? m.GetTexture(p) : null;
                        if (t != null && dumped.Add(t.name)) Dump(t, p == "_BumpMap");
                    }
                    break;
                }
            }
            foreach (string name in new[] { "piece_brazierfloor01", "piece_groundtorch", "fire_pit", "piece_walltorch" })
                Hierarchy(name);
            yield break;
        }

        // A picture of the game's as a .bmp in the tour's folder (drawn into a render texture and read back: the game's
        // pictures can't be read). A normal map as it is stored.
        static void Dump(Texture t, bool linear)
        {
            try
            {
                RenderTexture rt = RenderTexture.GetTemporary(t.width, t.height, 0, RenderTextureFormat.ARGB32, linear ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB);
                Graphics.Blit(t, rt);
                RenderTexture was = RenderTexture.active;
                RenderTexture.active = rt;
                Texture2D read = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false, linear);
                read.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0);
                read.Apply();
                RenderTexture.active = was;
                RenderTexture.ReleaseTemporary(rt);
                Color32[] px = read.GetPixels32();
                int w = t.width, h = t.height, row = (w * 3 + 3) & ~3;
                using (FileStream fs = File.Create(Path.Combine(dir, "tex_" + t.name + ".bmp")))
                using (BinaryWriter bw = new BinaryWriter(fs))
                {
                    bw.Write((byte)'B'); bw.Write((byte)'M'); bw.Write(54 + row * h); bw.Write(0); bw.Write(54);
                    bw.Write(40); bw.Write(w); bw.Write(h); bw.Write((short)1); bw.Write((short)24); bw.Write(0); bw.Write(row * h); bw.Write(2835); bw.Write(2835); bw.Write(0); bw.Write(0);
                    byte[] line = new byte[row];
                    for (int y = 0; y < h; y++)
                    {
                        for (int x = 0; x < w; x++) { Color32 c = px[y * w + x]; line[x * 3] = c.b; line[x * 3 + 1] = c.g; line[x * 3 + 2] = c.r; }
                        bw.Write(line);
                    }
                }
                Object.Destroy(read);
                Note("dumped " + t.name + " " + w + "x" + h);
            }
            catch (System.Exception e) { Note("couldn't dump " + t.name + ": " + e.Message); }
        }

        // A prefab's parts: each object, its components, a renderer's materials and a particle system's look.
        static void Hierarchy(string name)
        {
            GameObject prefab = ZNetScene.instance.GetPrefab(name);
            if (prefab == null) { Note("tree " + name + ": none"); return; }
            Fireplace fire = prefab.GetComponent<Fireplace>();
            if (fire != null)
                Note("tree " + name + ": fireplace enabled " + (fire.m_enabledObject != null ? fire.m_enabledObject.name : "-") + ", low " + (fire.m_enabledObjectLow != null ? fire.m_enabledObjectLow.name : "-") +
                     ", high " + (fire.m_enabledObjectHigh != null ? fire.m_enabledObjectHigh.name : "-"));
            foreach (Transform t in prefab.GetComponentsInChildren<Transform>(true))
            {
                List<string> parts = new List<string>();
                foreach (Component c in t.GetComponents<Component>())
                {
                    if (c == null || c is Transform) continue;
                    string s = c.GetType().Name;
                    Renderer r = c as Renderer;
                    if (r != null && r.sharedMaterial != null) s += "[" + r.sharedMaterial.name + " (" + r.sharedMaterial.shader.name + ")" + (r is ParticleSystemRenderer ? " " + ((ParticleSystemRenderer)r).renderMode : "") + "]";
                    Light l = c as Light;
                    if (l != null) s += "[range " + l.range + ", intensity " + l.intensity + ", " + l.color + "]";
                    ParticleSystem p = c as ParticleSystem;
                    if (p != null) s += "[size " + p.main.startSize.constant.ToString("F2") + ", life " + p.main.startLifetime.constant.ToString("F2") + ", max " + p.main.maxParticles + "]";
                    parts.Add(s);
                }
                string path = t.name;
                for (Transform u = t.parent; u != null && u != prefab.transform.parent; u = u.parent) path = u.name + "/" + path;
                Note("tree " + path + " " + t.localPosition.ToString("F2") + (t.gameObject.activeSelf ? "" : " (off)") + ": " + string.Join(", ", parts.ToArray()));
            }
        }

        // The game's pieces the lighthouse borrows from, and what the game made of the lighthouse.
        static void Probe()
        {
            foreach (string name in new[] { "stone_wall_4x2", "stone_pillar", "wood_pole2", "woodwall", "darkwood_roof", "wood_roof" })
            {
                GameObject prefab = ZNetScene.instance.GetPrefab(name);
                if (prefab == null) { Note("probe " + name + ": none"); continue; }
                foreach (MeshRenderer r in prefab.GetComponentsInChildren<MeshRenderer>(true))
                {
                    MeshFilter f = r.GetComponent<MeshFilter>();
                    Mesh mesh = f != null ? f.sharedMesh : null;
                    Material m = r.sharedMaterial;
                    if (m == null || mesh == null || m.mainTexture == null || r.name.ToLowerInvariant().Contains("snow")) continue;
                    if (mesh.isReadable)
                        Note("probe " + name + "/" + r.name + " channels: colours " + mesh.colors.Length + ", uv2 " + mesh.uv2.Length + ", uv3 " + mesh.uv3.Length + ", tangents " + mesh.tangents.Length + ", verts " + mesh.vertexCount +
                             (mesh.colors.Length > 0 ? ", colour min/max " + MinMax(mesh.colors) : ""));
                    Texture tex = m.mainTexture;
                    string line = "probe " + name + "/" + r.name + ": " + m.name + " (" + m.shader.name + ") tex " + (tex != null ? tex.name + " " + tex.width + "x" + tex.height : "none") +
                        " scale " + m.mainTextureScale.ToString("F2") + " keywords [" + string.Join(" ", m.shaderKeywords) + "] mesh " + mesh.name + " " + mesh.bounds.size.ToString("F2") +
                        (mesh.isReadable ? " readable, " + Density(mesh, r.transform.lossyScale) : " not readable");
                    Note(line);
                    List<string> props = new List<string>();
                    for (int i = 0; i < m.shader.GetPropertyCount(); i++)
                    {
                        string p = m.shader.GetPropertyName(i);
                        UnityEngine.Rendering.ShaderPropertyType type = m.shader.GetPropertyType(i);
                        if (type == UnityEngine.Rendering.ShaderPropertyType.Texture) { Texture t = m.GetTexture(p); props.Add(p + "=" + (t != null ? t.name : "-")); }
                        else if (type == UnityEngine.Rendering.ShaderPropertyType.Float || type == UnityEngine.Rendering.ShaderPropertyType.Range) props.Add(p + "=" + m.GetFloat(p).ToString("0.##"));
                        else if (type == UnityEngine.Rendering.ShaderPropertyType.Color || type == UnityEngine.Rendering.ShaderPropertyType.Vector) props.Add(p + "=" + m.GetVector(p).ToString("0.##"));
                    }
                    Note("  " + string.Join(" ", props.ToArray()));
                    break; // (its first, nearest look)
                }
            }
        }

        static string MinMax(Color[] colours)
        {
            Color lo = colours[0], hi = colours[0];
            foreach (Color c in colours) { lo = new Color(Mathf.Min(lo.r, c.r), Mathf.Min(lo.g, c.g), Mathf.Min(lo.b, c.b), Mathf.Min(lo.a, c.a)); hi = new Color(Mathf.Max(hi.r, c.r), Mathf.Max(hi.g, c.g), Mathf.Max(hi.b, c.b), Mathf.Max(hi.a, c.a)); }
            return lo.ToString("F2") + " / " + hi.ToString("F2");
        }

        // Texels of the main picture over metres of the mesh's surface, and how the uv's run, from a readable mesh.
        static string Density(Mesh mesh, Vector3 scale)
        {
            Vector3[] v = mesh.vertices;
            Vector2[] uv = mesh.uv;
            Color[] colours = mesh.colors;
            int[] t = mesh.triangles;
            if (uv == null || uv.Length != v.Length) return "no uv";
            double area = 0, uvArea = 0;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = Vector3.Scale(v[t[i]], scale), b = Vector3.Scale(v[t[i + 1]], scale), c = Vector3.Scale(v[t[i + 2]], scale);
                area += Vector3.Cross(b - a, c - a).magnitude * 0.5;
                Vector2 p = uv[t[i]], q = uv[t[i + 1]], s = uv[t[i + 2]];
                uvArea += Mathf.Abs((q.x - p.x) * (s.y - p.y) - (s.x - p.x) * (q.y - p.y)) * 0.5;
            }
            Vector2 lo = uv[0], hi = uv[0];
            foreach (Vector2 p in uv) { lo = Vector2.Min(lo, p); hi = Vector2.Max(hi, p); }
            string col = colours != null && colours.Length > 0 ? " colours e.g. " + colours[0] + " .. " + colours[colours.Length / 2] : " no colours";
            return "metres per uv " + (area > 0 && uvArea > 0 ? System.Math.Sqrt(area / uvArea).ToString("F2") : "?") + ", uv " + lo.ToString("F2") + ".." + hi.ToString("F2") + col;
        }

        static void Describe()
        {
            int tris = 0, vanilla = 0, parts = 0;
            foreach (Renderer r in beacon.GetComponentsInChildren<Renderer>(true))
            {
                MeshFilter f = r.GetComponent<MeshFilter>();
                Material m = r.sharedMaterial;
                if (f != null && f.sharedMesh != null && f.sharedMesh.isReadable) tris += f.sharedMesh.triangles.Length / 3;
                // every part's picture: ours (lighthouse_*, or the fire's own soft ones, made in code, unnamed), a plain
                // colour, or the game's (2026-12-18, the user's rule: none of the game's)
                Texture t = m != null && m.HasProperty("_MainTex") ? m.mainTexture : null;
                bool ours = t == null || t.name.StartsWith("lighthouse_") || t.name == "";
                parts++;
                if (!ours) vanilla++;
                Note("  " + r.GetType().Name + " " + r.name + ": " + (r.enabled && r.gameObject.activeInHierarchy ? "on" : "off") + ", " + (m != null ? m.name + " (" + m.shader.name + ") picture " + (t != null ? (t.name == "" ? "(ours, made in code)" : t.name) + " " + t.width + "x" + t.height : "none, a plain colour") + " scale " + m.mainTextureScale.ToString("F2") : "no material") +
                    (ours ? "" : " - THE GAME'S PICTURE") + ", bounds " + r.bounds.min.ToString("F1") + ".." + r.bounds.max.ToString("F1"));
            }
            Note("  its parts' pictures: " + parts + " drawn parts, " + vanilla + " on a picture of the game's" + (vanilla == 0 ? " - OK" : " - NOT OK"));
            LODGroup lod = beacon.GetComponent<LODGroup>();
            Note("  its LOD group: " + (lod != null ? lod.lodCount + " levels, size " + lod.size.ToString("F1") : "none") + "; lights " + beacon.GetComponentsInChildren<Light>(true).Length +
                 ", particle systems " + beacon.GetComponentsInChildren<ParticleSystem>(true).Length + ", colliders " + beacon.GetComponentsInChildren<Collider>(true).Length);
            // does it stand flat: the ground round its plinth against its ground line (0 in its own space), not before its
            // door, where its steps are
            float lo = 99f, hi = -99f;
            int seen = 0;
            foreach (float r in new[] { IsletLighthouses.PlinthR + 0.2f, IsletLighthouses.PlinthR + 0.8f })
                for (int a = 0; a < 360; a += 30)
                {
                    if (Mathf.Abs(Mathf.DeltaAngle(a, 90f)) < 31f) continue;
                    float y;
                    if (!GroundAt(Ring(a, r, 1.5f), out y)) continue;
                    lo = Mathf.Min(lo, y);
                    hi = Mathf.Max(hi, y);
                    seen++;
                }
            Note("  the ground round it (" + seen + " points, 0.2 and 0.8 m past the plinth): " + lo.ToString("F2") + " to " + hi.ToString("F2") + " m against its ground line; its foundation goes " + IsletLighthouses.Foundation.ToString("F1") + " m down");
        }

        // A game's piece as a still look only (its mesh and materials: no net object, nothing left in the world).
        static GameObject Prop(string name, Vector3 pos, float yaw)
        {
            GameObject prefab = ZNetScene.instance.GetPrefab(name);
            if (prefab == null) return null;
            MeshRenderer from = null;
            foreach (MeshRenderer r in prefab.GetComponentsInChildren<MeshRenderer>(true))
                if (r.GetComponent<MeshFilter>() != null && r.sharedMaterial != null && r.sharedMaterial.mainTexture != null && !r.name.ToLowerInvariant().Contains("snow")) { from = r; break; }
            if (from == null) return null;
            GameObject go = new GameObject("IoV_TourProp_" + name);
            go.transform.position = pos;
            go.transform.rotation = beacon.transform.rotation * Quaternion.Euler(0f, yaw, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = from.GetComponent<MeshFilter>().sharedMesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = from.sharedMaterials;
            Bounds b = go.GetComponent<MeshRenderer>().bounds;
            go.transform.position += Vector3.up * (pos.y - b.min.y);
            return go;
        }

        // ---- places ----

        static Vector3 Local(Vector3 p, bool onGround) { return onGround ? Local(p) : beacon.transform.TransformPoint(p); }

        static Vector3 Local(Vector3 p)
        {
            Vector3 w = beacon.transform.TransformPoint(p);
            if (p.y == 0f) w.y = Ground(w);
            return w;
        }

        // Round the lighthouse: yaw from its door's way (0 the front), so far out, so high over its foot.
        static Vector3 Around(float yaw, float distance, float height)
        {
            Vector3 dir = beacon.transform.rotation * (Quaternion.Euler(0f, yaw, 0f) * Vector3.forward);
            return beacon.transform.position + dir * distance + Vector3.up * height;
        }

        // where the hidden player waits while the islet is pictured: off to one side, high (the night's cold breath of a player
        // hovering over it showed as a puff of smoke over the roof, 2026-12-16)
        static Vector3 Hover() { return new Vector3(at.x - 30f, water + 34f, at.z - 30f); }

        static Vector3 Base(float height) { return beacon.transform.position + Vector3.up * height; }

        static Vector3 BaseAt(float height) { return new Vector3(at.x, water + IsletBuilder.SmallPlateau + height, at.z); }

        static float Ground(Vector3 p)
        {
            RaycastHit hit;
            int mask = LayerMask.GetMask("Default", "static_solid", "terrain");
            if (Physics.Raycast(new Vector3(p.x, p.y + 40f, p.z), Vector3.down, out hit, 80f, mask)) return hit.point.y;
            return p.y;
        }

        // Of eight ways out from the islet, the one with the most open water.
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
            if (body != null) body.velocity = Vector3.zero;
        }

        // ---- pictures ----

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

        static IEnumerator MeasureFps(string state)
        {
            int frames = 0;
            float from = Realtime;
            while (Realtime - from < 3f) { frames++; yield return null; }
            Note("  " + (frames / (Realtime - from)).ToString("F1") + " fps (" + state + ", looking at it)");
        }

        static float Realtime { get { return UnityEngine.Time.realtimeSinceStartup; } }

        static IEnumerator Wait(float seconds) { yield return new WaitForSecondsRealtime(seconds); }
    }
}
#endif
