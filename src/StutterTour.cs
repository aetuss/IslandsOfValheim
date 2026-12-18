#if IOV_DEV
using System.Collections;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using UnityEngine;

namespace IslandsOfValheim
{
    // Development only (AutoTour's "stutter_*", 2026-12-18): a player on Discord had hitches with the mod while
    // exploring, mostly in forests, none at sea. The character runs (flies at running speed, just over the ground)
    // the same 700 m line through Meadows and Black Forest each time, and every frame's time is written down, with what
    // IsletPhysics spent in it and how far the nearest islet of ours was. Variants:
    // - stutter_base: as released;
    // - stutter_nophys: IsletPhysics left out (the game's own falling check only);
    // - stutter_nofar: the IsletsFromAfar setting off.
    static class StutterTour
    {
        const float Speed = 7f;     // a running player's, about
        const float Length = 700f;

        internal static IEnumerator Run(string dir, System.Action<string> note, string only)
        {
            Player player = Player.m_localPlayer;
            if (player == null) { note("no player"); yield break; }
            IsletPhysics.Off = only == "stutter_nophys";
            if (only == "stutter_nopatch")
            {
                // every Harmony patch of ours taken off (the tour itself needs none): what's left is our content only
                new Harmony(Plugin.Guid).UnpatchSelf();
                note("all of IoV's Harmony patches removed");
            }
            if (only == "stutter_notick")
            {
                // the mod's own always-running loops stopped (Plugin's Update and the tickers on its object); the
                // tour's coroutine runs on, as a disabled behaviour's coroutines do
                foreach (MonoBehaviour mb in Plugin.Instance.GetComponents<MonoBehaviour>()) { mb.enabled = false; note("stopped " + mb.GetType().Name); }
            }
            BepInEx.Configuration.ConfigEntry<bool> far = Plugin.Instance.Config.Bind("5 - Display", "IsletsFromAfar", true, "");
            bool farWas = far.Value;
            if (only == "stutter_nofar") far.Value = false;
            note("variant " + only + ": IsletPhysics " + (IsletPhysics.Off ? "off" : "on") + ", islets from afar " + (IsletFar.On ? "on" : "off"));

            Vector3 start, way;
            Vector3 from = player.transform.position;
            foreach (ZoneSystem.LocationInstance i in ZoneSystem.instance.GetLocationList())
                if (i.m_location != null && i.m_location.m_prefabName == "StartTemple") { from = i.m_position; break; }
            if (!Line(from, out start, out way)) { note("no forest line found"); yield break; }
            note("line from " + start.ToString("F0") + " towards " + way.ToString("F2") + ", " + Length + " m");

            player.SetGodMode(true);
            player.SetGhostMode(true);
            Traverse.Create(player).Field("m_debugFly").SetValue(true);
            if (EnvMan.instance != null) { EnvMan.instance.m_debugTimeOfDay = true; EnvMan.instance.m_debugTime = 0.5f; EnvMan.instance.m_debugEnv = "Clear"; }

            // to the start, and let everything there load and settle
            player.TeleportTo(Over(start), Quaternion.LookRotation(way), true);
            yield return new WaitForSecondsRealtime(25f);

            List<float> frames = new List<float>();
            List<string> spikes = new List<string>();
            long ticksBefore = IsletPhysics.Ticks;
            int callsBefore = IsletPhysics.Calls, raysBefore = IsletPhysics.Rays;
            int gcBefore = System.GC.CollectionCount(0);
            float walked = 0f;
            while (walked < Length)
            {
                long frameTicks = IsletPhysics.Ticks;
                int frameRays = IsletPhysics.Rays;
                int frameGc = System.GC.CollectionCount(0);
                yield return null;
                float dt = Time.unscaledDeltaTime;
                frames.Add(dt);
                if (dt > 0.05f)
                {
                    double ms = (IsletPhysics.Ticks - frameTicks) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
                    spikes.Add(string.Format("  {0,6:F0} ms at {1,4:F0} m: IsletPhysics {2:F1} ms ({3} rays), {5}nearest islet {4}",
                        dt * 1000f, walked, ms, IsletPhysics.Rays - frameRays, NearestIslet(player.transform.position), System.GC.CollectionCount(0) != frameGc ? "GC, " : ""));
                }
                walked += Speed * Mathf.Min(dt, 0.1f);
                Vector3 p = Over(start + way * walked);
                player.transform.position = p;
                player.transform.rotation = Quaternion.LookRotation(way);
            }

            frames.Sort();
            float total = 0f;
            foreach (float f in frames) total += f;
            int over33 = 0, over50 = 0, over100 = 0;
            foreach (float f in frames) { if (f > 0.033f) over33++; if (f > 0.05f) over50++; if (f > 0.1f) over100++; }
            double physMs = (IsletPhysics.Ticks - ticksBefore) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
            note(string.Format("frames {0} in {1:F1} s, average {2:F0} fps", frames.Count, total, frames.Count / total));
            note(string.Format("frame time: median {0:F1} ms, 99% {1:F1} ms, worst {2:F0} ms", frames[frames.Count / 2] * 1000f, frames[(int)(frames.Count * 0.99f)] * 1000f, frames[frames.Count - 1] * 1000f));
            note(string.Format("hitches: {0} over 33 ms, {1} over 50 ms, {2} over 100 ms", over33, over50, over100));
            note(string.Format("IsletPhysics: {0} calls, {1} rays, {2:F0} ms in all; garbage collections {3}", IsletPhysics.Calls - callsBefore, IsletPhysics.Rays - raysBefore, physMs, System.GC.CollectionCount(0) - gcBefore));
            note(string.Format("managed heap {0:F0} MB (used {1:F0} MB)", UnityEngine.Profiling.Profiler.GetMonoHeapSizeLong() / 1048576.0, UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() / 1048576.0));
            note("frames over 50 ms:");
            foreach (string s in spikes) note(s);
            File.WriteAllLines(Path.Combine(dir, "frames.txt"), frames.ConvertAll(f => (f * 1000f).ToString("F2")).ToArray());

            Traverse.Create(player).Field("m_debugFly").SetValue(false);
            IsletPhysics.Off = false;
            far.Value = farWas;
        }

        // A point 2 m over the ground there (the world's own height: the line is chosen over land).
        static Vector3 Over(Vector3 p)
        {
            float h = WorldGenerator.instance.GetHeight(p.x, p.z);
            float solid;
            if (ZoneSystem.instance != null && ZoneSystem.instance.GetSolidHeight(p, out solid)) h = Mathf.Max(h, solid);
            p.y = h + 2f;
            return p;
        }

        // From the player's start, the straight line with the most Meadows and Black Forest land under it (Black Forest
        // counted double: the forests are where the hitches were).
        static bool Line(Vector3 from, out Vector3 start, out Vector3 way)
        {
            start = from;
            way = Vector3.forward;
            float best = -1f;
            float sea = ZoneSystem.instance.m_waterLevel;
            for (int a = 0; a < 36; a++)
            {
                Vector3 d = Quaternion.Euler(0f, a * 10f, 0f) * Vector3.forward;
                float score = 0f;
                for (float s = 0f; s <= Length; s += 10f)
                {
                    Vector3 p = from + d * s;
                    if (WorldGenerator.instance.GetHeight(p.x, p.z) < sea + 1f) { score -= 3f; continue; }
                    Heightmap.Biome b = WorldGenerator.instance.GetBiome(p);
                    if (b == Heightmap.Biome.BlackForest) score += 2f;
                    else if (b == Heightmap.Biome.Meadows) score += 1f;
                }
                if (score > best) { best = score; way = d; }
            }
            return best > 0f;
        }

        static string NearestIslet(Vector3 p)
        {
            float best = float.MaxValue;
            string name = "none";
            foreach (ZoneSystem.LocationInstance i in ZoneSystem.instance.GetLocationList())
            {
                if (i.m_location == null || !i.m_location.m_prefabName.StartsWith("IoV_")) continue;
                float d = Vector2.Distance(new Vector2(i.m_position.x, i.m_position.z), new Vector2(p.x, p.z));
                if (d < best) { best = d; name = i.m_location.m_prefabName; }
            }
            return name + " " + best.ToString("F0") + " m";
        }
    }
}
#endif
