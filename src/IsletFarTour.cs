#if IOV_DEV
using System.Collections;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using UnityEngine;

namespace IslandsOfValheim
{
    // Development only (AutoTour's "islets"): our islets seen from afar (IsletFar, 2.4.0). For the nearest islets of
    // the world: one visited first (its zone made, its trees saved), then pictured from out on the sea at a few
    // distances, with the frame rate there; then the same islet as a world saved before 2.4.0 has it (its proxy
    // not distant), pictured from afar again, and once more after it has been come near to (turned distant then).
    static class IsletFarTour
    {
        static System.Action<string> note;
        static string dir;

        internal static IEnumerator Run(string toDir, System.Action<string> toNote)
        {
            dir = toDir;
            note = toNote;
            Player player = Player.m_localPlayer;
            if (player == null) { note("no player"); yield break; }
            Vector3 start = player.transform.position;
            Quaternion startTurn = player.transform.rotation;
            SimulationDistance sim = ZNet.instance.GetSyncedSimulationDistance();
            note("simulation distance: near " + sim.NearSimulationDistance + ", far " + sim.FarSimulationDistance + " zones, classic " + sim.IsClassic);
            note(IsletFar.Names.Count + " kinds marked: " + string.Join(", ", IsletFar.Names.ToArray()));

            List<ZoneSystem.LocationInstance> ours = new List<ZoneSystem.LocationInstance>();
            foreach (ZoneSystem.LocationInstance instance in ZoneSystem.instance.GetLocationList())
                if (instance.m_location != null && IsletFar.IsIslet(instance.m_location.m_prefabName)) ours.Add(instance);
            ours.Sort((a, b) => Flat(a.m_position - start).CompareTo(Flat(b.m_position - start)));
            note(ours.Count + " islets in this world; nearest: " + string.Join(", ", ours.GetRange(0, Mathf.Min(8, ours.Count)).ConvertAll(i => i.m_location.m_prefabName + " " + Flat(i.m_position - start).ToString("F0") + " m").ToArray()));
            List<ZoneSystem.LocationInstance> picked = new List<ZoneSystem.LocationInstance>();
            ZoneSystem.LocationInstance large = ours.Find(i => i.m_location.m_prefabName.Contains("_Land"));
            if (large.m_location != null) picked.Add(large);
            ZoneSystem.LocationInstance small = ours.Find(i => i.m_location.m_prefabName.StartsWith("IoV_Islet_"));
            if (small.m_location != null) picked.Add(small);
            if (picked.Count == 0) { note("no islet to look at"); yield break; }

            player.SetGodMode(true);
            player.SetGhostMode(true);
            Traverse.Create(player).Field("m_debugFly").SetValue(true);
            if (EnvMan.instance != null)
            {
                EnvMan.instance.m_debugTimeOfDay = true;
                EnvMan.instance.m_debugTime = 0.5f;
                EnvMan.instance.m_debugEnv = "Clear";
            }
            if (Hud.instance != null)
            {
                Traverse.Create(Hud.instance).Field("m_userHidden").SetValue(true);
                GameObject root = Traverse.Create(Hud.instance).Field("m_rootObject").GetValue<GameObject>();
                if (root != null) root.SetActive(false);
            }

            int n = 0;
            foreach (ZoneSystem.LocationInstance islet in picked) yield return One(islet, n++, sim);

            // the character back where it was
            if (GameCamera.instance != null) GameCamera.instance.enabled = true;
            Traverse.Create(player).Field("m_debugFly").SetValue(false);
            player.TeleportTo(start, startTurn, true);
            yield return Wait(15f);
            if (Game.instance != null) Traverse.Create(Game.instance).Method("SavePlayerProfile", new object[] { false }).GetValue();
            note("the character back at " + player.transform.position.ToString("F0") + " and saved");
        }

        // "farlook": six kinds of islets, each near, from the edge of the far loading, and sailed at from 460 m at full
        // sail: how far off its ground is there and how far off its first tree (the ground must not come after it: the
        // streamer's bare islets). "farlook off": the same with the islets copied whole, as up to 2.4.2 (IsletTrim).
        internal static IEnumerator Quick(string toDir, System.Action<string> toNote)
        {
            dir = toDir;
            note = toNote;
            Player player = Player.m_localPlayer;
            if (player == null) { note("no player"); yield break; }
            Vector3 start = player.transform.position;
            SimulationDistance sim = ZNet.instance.GetSyncedSimulationDistance();
            player.SetGodMode(true);
            player.SetGhostMode(true);
            Traverse.Create(player).Field("m_debugFly").SetValue(true);
            EnvMan.instance.m_debugTimeOfDay = true;
            EnvMan.instance.m_debugTime = 0.5f;
            EnvMan.instance.m_debugEnv = "Clear";
            Traverse.Create(Hud.instance).Field("m_userHidden").SetValue(true);
            GameObject hud = Traverse.Create(Hud.instance).Field("m_rootObject").GetValue<GameObject>();
            if (hud != null) hud.SetActive(false);
            List<ZoneSystem.LocationInstance> all = new List<ZoneSystem.LocationInstance>(ZoneSystem.instance.GetLocationList());
            all.Sort((a, b) => Flat(a.m_position - start).CompareTo(Flat(b.m_position - start)));
            int n = 0, late = 0;
            foreach (string kind in new[] { "IoV_Islet_Meadows", "IoV_Large_Meadows_Land", "IoV_Islet_Dvergr", "IoV_Large_Mistlands_Land", "IoV_Story_Ketill", "IoV_SeaHarbour" })
            {
                ZoneSystem.LocationInstance islet = all.Find(i => i.m_location != null && i.m_location.m_prefabName.StartsWith(kind));
                if (islet.m_location == null) { note("no " + kind + " here"); continue; }
                string name = n++ + "_" + islet.m_location.m_prefabName;
                Vector3 at = islet.m_position;
                at.y = ZoneSystem.instance.m_waterLevel;
                Vector3 way = OpenSea(at, new[] { 100f, 200f, 300f, 460f });
                float fly = at.y + 22f, edge = Past(at, way, sim.NearSimulationDistance + sim.FarSimulationDistance);
                yield return Go(at + way * 45f, fly, at);
                ZNetView view = Proxy(at);
                yield return Shoot(name + "_near", at + way * 110f + Vector3.up * 35f, at, false);
                note(name + " at " + at.ToString("F0") + ", near: ground " + Ground(view) + ", things loaded near it " + Around(at) + ", in its copy " + (view != null ? view.GetComponentsInChildren<Transform>(true).Length : 0));
                yield return Go(at + way * edge, fly, at);
                view = Proxy(at);
                yield return Shoot(name + "_far", player.transform.position + way * 4f + Vector3.up * 5f, at + Vector3.up * 4f, false);
                yield return Shoot(name + "_far_zoom", player.transform.position + way * 4f + Vector3.up * 5f, at + Vector3.up * 4f, true);
                note("   from " + edge.ToString("F0") + " m: ground " + Ground(view) + ", things loaded near it " + Around(at));
                // out of reach, then in at full sail
                yield return Go(at + way * 460f, fly, at);
                Rigidbody body = player.GetComponent<Rigidbody>();
                float d = 460f, ground = -1f, tree = -1f, next = 0f;
                while (d > 130f)
                {
                    d -= 14f * Mathf.Min(Time.deltaTime, 0.1f);
                    Vector3 p = at + way * d;
                    p.y = fly;
                    player.transform.position = p;
                    if (body != null) { body.position = p; body.velocity = Vector3.zero; }
                    if (Time.realtimeSinceStartup > next && (ground < 0f || tree < 0f))
                    {
                        next = Time.realtimeSinceStartup + 0.1f;
                        if (tree < 0f && Around(at) > 0) tree = d;
                        if (ground < 0f && Ground(Proxy(at)) != "none") ground = d;
                    }
                    yield return null;
                }
                bool ok = ground > 0f && (tree < 0f || ground > tree - 15f); // (a second's sailing)
                if (!ok) late++;
                note((ok ? "PASS " : "FAIL ") + name + " sailed at: its ground there from " + ground.ToString("F0") + " m, its first thing from " + tree.ToString("F0") + " m");
            }
            note("---- " + late + " with the ground after the trees");
            if (GameCamera.instance != null) GameCamera.instance.enabled = true;
        }

        static IEnumerator One(ZoneSystem.LocationInstance islet, int n, SimulationDistance sim)
        {
            Player player = Player.m_localPlayer;
            string name = islet.m_location.m_prefabName;
            Vector3 at = islet.m_position;
            note("- " + name + " at " + at.ToString("F0"));
            foreach (ZoneSystem.LocationInstance o in ZoneSystem.instance.GetLocationList())
                if (o.m_location != null && IsletFar.IsIslet(o.m_location.m_prefabName) && Flat(o.m_position - at) > 1f && Flat(o.m_position - at) < 400f)
                    note("  near it: " + o.m_location.m_prefabName + " " + (o.m_position - at).ToString("F0") + (o.m_placed ? " (built)" : ""));
            // the distances, by zones off (what the game loads by): just past the near loading, the far loading's
            // edge, and beyond it
            int near = sim.NearSimulationDistance, far = sim.FarSimulationDistance;
            Vector3 dir = OpenSea(at, new[] { 200f, 280f, 380f, 600f, 800f });
            float[] dists = { Past(at, dir, near + 1), Past(at, dir, near + far), Past(at, dir, near + far + 1), 600f, 800f }; // (the last two: FarLands' far land and forest, when it's there)
            float fly = ZoneSystem.instance.m_waterLevel + 22f;
            at.y = ZoneSystem.instance.m_waterLevel;

            // 1. come near: its zone made, its proxy loaded
            yield return Go(at + dir * 45f, fly, at);
            ZNetView view = Proxy(at);
            if (view == null) { note("no proxy found at the islet"); yield break; }
            ZDO zdo = view.GetZDO();
            ZDOID id = zdo.m_uid;
            note("near: the proxy's ZDO distant " + zdo.Distant + ", its view's m_distant " + view.m_distant + ", its ground there " + Ground(view));
            yield return Shoot(n + "_" + name + "_0_near", at + dir * 110f + Vector3.up * 35f, at, false);

            // 2. from afar, as 2.4.0 makes it
            float mid = dists[1];
            for (int i = 0; i < dists.Length; i++)
            {
                yield return Go(at + dir * dists[i], fly, at);
                if (dists[i] > 500f) yield return Wait(20f); // (FarLands builds its far land in the background)
                yield return Look(n + "_" + name + "_1_far_" + dists[i].ToString("F0") + "m", at, id, i < 2);
            }

            // 3. as a world saved before 2.4.0 has it: the proxy not distant
            yield return Go(at + dir * 45f, fly, at);
            zdo = ZDOMan.instance.GetZDO(id);
            if (zdo == null) { note("its ZDO gone"); yield break; }
            zdo.SetDistant(false);
            note("old world: the proxy's ZDO made not distant");
            yield return Go(at + dir * mid, fly, at);
            yield return Look(n + "_" + name + "_2_old_" + mid.ToString("F0") + "m", at, id, true);

            // 4. come near again, as a player in that old world would: it turns distant as it loads
            yield return Go(at + dir * 45f, fly, at);
            zdo = ZDOMan.instance.GetZDO(id);
            view = Proxy(at);
            note("old world, near again: the proxy's ZDO distant " + (zdo != null && zdo.Distant) + ", loaded " + (view != null));
            yield return Go(at + dir * mid, fly, at);
            yield return Look(n + "_" + name + "_3_old_again_" + mid.ToString("F0") + "m", at, id, true);
        }

        // Out on the sea from the islet: of eight ways, the one with the most open water at the distances.
        static Vector3 OpenSea(Vector3 at, float[] dists)
        {
            Vector3 best = Vector3.back;
            int bestWet = -1;
            for (int k = 0; k < 8; k++)
            {
                Vector3 d = Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward;
                int wet = 0;
                foreach (float r in dists)
                    for (float f = 0.8f; f <= 1.21f; f += 0.2f)
                    {
                        Vector3 p = at + d * r * f;
                        if (WorldGenerator.instance.GetHeight(p.x, p.z) < ZoneSystem.instance.m_waterLevel - 2f) wet++;
                    }
                if (wet > bestWet) { bestWet = wet; best = d; }
            }
            return best;
        }

        static IEnumerator Go(Vector3 to, float height, Vector3 facing)
        {
            Player player = Player.m_localPlayer;
            to.y = height;
            Vector3 look = facing - to;
            look.y = 0f;
            player.TeleportTo(to, Quaternion.LookRotation(look.normalized), true);
            yield return Wait(1f);
            float by = Time.realtimeSinceStartup + 60f;
            while (player.IsTeleporting() && Time.realtimeSinceStartup < by) yield return Wait(0.5f);
            yield return Wait(12f); // (the far objects come in a few a frame)
            Rigidbody body = player.GetComponent<Rigidbody>();
            if (body != null) body.velocity = Vector3.zero;
        }

        static IEnumerator Look(string shot, Vector3 at, ZDOID id, bool fps)
        {
            Player player = Player.m_localPlayer;
            ZDO zdo = ZDOMan.instance.GetZDO(id);
            ZNetView view = zdo != null ? ZNetScene.instance.FindInstance(zdo) : null;
            var here = ZoneSystem.GetZone(player.transform.position);
            var there = ZoneSystem.GetZone(at);
            int zones = Mathf.Max(Mathf.Abs(here.x - there.x), Mathf.Abs(here.y - there.y));
            string line = shot + ": " + Flat(at - player.transform.position).ToString("F0") + " m, " + zones + " zones off; proxy distant " + (zdo != null && zdo.Distant) + ", loaded " + (view != null) + ", ground " + Ground(view) + "; trees etc. loaded near it " + Around(at);
            Vector3 back = player.transform.position - at;
            back.y = 0f;
            float up = Flat(back) > 500f ? 45f : 5f; // (far off, from over the trees: at 600 m the camera stood in a wood)
            yield return Shoot(shot, player.transform.position + back.normalized * 4f + Vector3.up * up, at + Vector3.up * 4f, false);
            yield return Shoot(shot + "_zoom", player.transform.position + back.normalized * 4f + Vector3.up * up, at + Vector3.up * 4f, true);
            if (fps)
            {
                int frames = 0;
                float from = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - from < 4f) { frames++; yield return null; }
                line += "; " + (frames / (Time.realtimeSinceStartup - from)).ToString("F1") + " fps";
            }
            note(line);
        }

        static IEnumerator Shoot(string name, Vector3 from, Vector3 at, bool zoom)
        {
            if (GameCamera.instance != null) GameCamera.instance.enabled = false;
            Camera cam = Utils.GetMainCamera();
            if (cam == null) yield break;
            float fov = cam.fieldOfView;
            if (zoom) cam.fieldOfView = 14f;
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
            yield return Wait(1.5f);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
            yield return Wait(0.8f);
            cam.fieldOfView = fov;
        }

        // The first distance out along the way at which the islet is this many zones off.
        static float Past(Vector3 at, Vector3 way, int zones)
        {
            var there = ZoneSystem.GetZone(at);
            for (float d = 40f; d < 900f; d += 4f)
            {
                var here = ZoneSystem.GetZone(at + way * d);
                if (Mathf.Max(Mathf.Abs(here.x - there.x), Mathf.Abs(here.y - there.y)) >= zones) return d + 8f;
            }
            return 900f;
        }

        static ZNetView Proxy(Vector3 at)
        {
            foreach (LocationProxy proxy in Object.FindObjectsOfType<LocationProxy>())
                if (Flat(proxy.transform.position - at) < 3f) return proxy.GetComponent<ZNetView>();
            return null;
        }

        static string Ground(ZNetView view)
        {
            if (view == null) return "none";
            foreach (Transform t in view.GetComponentsInChildren<Transform>(true))
                if (t.name == "IoV_Ground") return t.gameObject.activeInHierarchy ? "shown" : "hidden";
            BakedGround baked = view.GetComponentInChildren<BakedGround>(true);
            if (baked != null) return "terrain " + (baked.isActiveAndEnabled ? "raised" : "not raised") + " (" + BakedGround.Loaded.Count + " raising)";
            return "none";
        }

        // How many networked objects stand loaded within 60 m of the islet's middle (its trees, rocks, ruins).
        static int Around(Vector3 at)
        {
            int count = 0;
            foreach (ZNetView v in Object.FindObjectsOfType<ZNetView>())
                if (v.GetComponent<LocationProxy>() == null && Flat(v.transform.position - at) < 60f) count++;
            return count;
        }

        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

        static IEnumerator Wait(float seconds) { yield return new WaitForSecondsRealtime(seconds); }
    }
}
#endif
