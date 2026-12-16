#if IOV_DEV
using System.Collections;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using UnityEngine;

namespace IslandsOfValheim
{
    // Development only (AutoTour's "inventory", "inventory_small", "inventory_large"): every kind of islet outside the
    // tale, one after another, pictured from four sides, with how long it took to come and what stands on it. The
    // next update's islet rework starts from this list (2026-12-16).
    // - The small islets: each design's test islet (one design on its own, as iov_goto small_meadows_2 places it in
    //   open water near the world's middle).
    // - The large islets (each land's designs) and the sea trader's harbour: the nearest of this world's.
    // So that it never hangs: every wait has its limit, the tour stops taking new islets after its time is up, and a
    // watchdog quits the game should the tour fall silent (a throw inside it ends its coroutine with no word).
    static class IsletInventoryTour
    {
        class Item
        {
            internal string label, location;
            internal bool test;   // a test islet: placed now if this world hasn't one yet
            internal float radius; // about how far its land reaches from its middle
            internal float top;    // its plateau over the sea
        }

        static System.Action<string> say;
        static string dir;
        static float lastWord;
        static bool over;
        const float Silence = 240f; // no word from the tour this long: it's stuck

        static void Note(string what)
        {
            lastWord = Time.realtimeSinceStartup;
            say(what);
        }

        internal static IEnumerator Run(string toDir, System.Action<string> toNote, string only, float budget)
        {
            dir = toDir;
            say = toNote;
            over = false;
            lastWord = Time.realtimeSinceStartup;
            Plugin.Instance.StartCoroutine(Watchdog());
            float endBy = Time.realtimeSinceStartup + budget;

            Player player = Player.m_localPlayer;
            if (player == null || ZoneSystem.instance == null) { Note("no player"); over = true; yield break; }
            Vector3 start = player.transform.position;
            Quaternion startTurn = player.transform.rotation;

            List<Item> items = new List<Item>();
            bool small = only == "inventory" || only == "inventory_small";
            bool large = only == "inventory" || only == "inventory_large";
            if (small)
                foreach (IsletTier tier in IsletTier.All)
                    for (int n = 1; n <= 9; n++)
                    {
                        string name = IsletBuilder.SmallTestName(tier, n);
                        if (!Registered(name)) break;
                        items.Add(new Item { label = "small " + tier.Name + " " + n, location = name, test = true, radius = 32f, top = IsletBuilder.SmallPlateau });
                    }
            if (large)
            {
                foreach (IsletBuilder.LargeKind kind in IsletBuilder.LargeKinds)
                    items.Add(new Item { label = "large " + kind.Tier.Name + " " + kind.Design, location = kind.LandName,
                        radius = Mathf.Max(kind.Shore * 1.4f, 20f * kind.Scale), top = kind.Height });
                items.Add(new Item { label = "sea trader's harbour", location = IsletBuilder.HarbourName, radius = 32f, top = IsletBuilder.SmallPlateau });
            }
            Note(items.Count + " islets to see (" + only + "), " + (budget / 60f).ToString("F0") + " minutes at most");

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
            // the player hidden, hovering over each islet's middle (so its zones load) out of the pictures
            List<Renderer> hidden = new List<Renderer>();
            foreach (Renderer r in player.GetComponentsInChildren<Renderer>(true))
                if (r != null && r.enabled) { r.enabled = false; hidden.Add(r); }

            int seen = 0;
            for (int i = 0; i < items.Count; i++)
            {
                if (Time.realtimeSinceStartup > endBy) { Note("out of time: " + (items.Count - i) + " islets not seen"); break; }
                yield return One(items[i], i + 1);
                seen++;
            }
            Note(seen + " of " + items.Count + " islets visited");

            // the character back as it was
            player = Player.m_localPlayer;
            if (player != null)
            {
                foreach (Renderer r in hidden) if (r != null) r.enabled = true;
                if (GameCamera.instance != null) GameCamera.instance.enabled = true;
                Traverse.Create(player).Field("m_debugFly").SetValue(false);
                player.TeleportTo(start, startTurn, true);
                yield return Wait(15f);
                if (Game.instance != null) Traverse.Create(Game.instance).Method("SavePlayerProfile", new object[] { false }).GetValue();
                Note("the character back at " + player.transform.position.ToString("F0") + " and saved");
            }
            over = true;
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

        static IEnumerator One(Item item, int n)
        {
            Player player = Player.m_localPlayer;
            if (player == null) { Note(n + ". " + item.label + ": no player"); yield break; }
            float water = ZoneSystem.instance.m_waterLevel;
            Vector3 at;
            if (item.test)
            {
                string problem;
                if (!TerrainIsletTest.Place(item.location, 50f, 300f, 0f, out at, out problem)) { Note(n + ". " + item.label + ": not placed: " + problem); yield break; }
            }
            else if (!Nearest(item.location, player.transform.position, out at)) { Note(n + ". " + item.label + " (" + item.location + "): none in this world"); yield break; }
            at.y = water;
            Note(n + ". " + item.label + " (" + item.location + ") at " + at.ToString("F0") + ", " + Flat(at).ToString("F0") + " m from the world's middle");

            // there, and the islet built
            float t0 = Time.realtimeSinceStartup;
            player.TeleportTo(new Vector3(at.x, water + item.top + 14f, at.z), player.transform.rotation, true);
            yield return Wait(1f);
            float by = t0 + 60f;
            while (player != null && player.IsTeleporting() && Time.realtimeSinceStartup < by) yield return Wait(0.5f);
            if (player == null) { Note("  the player gone"); yield break; }
            float arrived = Time.realtimeSinceStartup - t0;
            GameObject built = null;
            by = Time.realtimeSinceStartup + 90f;
            while ((built = Built(at)) == null && Time.realtimeSinceStartup < by) yield return Wait(0.5f);
            if (built == null) { Note("  never built (" + (Time.realtimeSinceStartup - t0).ToString("F0") + " s)"); yield break; }
            float madeAt = Time.realtimeSinceStartup - t0;
            // its networked things (trees, ruins, chests, creatures) all come: the count still for 4 s
            float reach = item.radius + 10f;
            int last = -1, still = 0;
            by = Time.realtimeSinceStartup + 40f;
            while (Time.realtimeSinceStartup < by)
            {
                int count = Networked(at, reach);
                if (count == last) { if (++still >= 4) break; }
                else { still = 0; last = count; }
                yield return Wait(1f);
            }
            float allIn = Time.realtimeSinceStartup - t0;
            Rigidbody body = player.GetComponent<Rigidbody>();
            if (body != null) body.velocity = Vector3.zero;
            Note("  arrived " + arrived.ToString("F1") + " s, built " + madeAt.ToString("F1") + " s, all in " + allIn.ToString("F1") + " s");
            Note("  on it: " + Describe(at, reach));

            // the pictures: from the open sea, from the other side, from above, and on it
            string pre = n.ToString("00") + "_" + item.label.Replace(" ", "_").Replace("'", "");
            Vector3 middle = new Vector3(at.x, water + item.top, at.z);
            float r = item.radius;
            Vector3 way = OpenSea(at, r);
            Vector3 other = Quaternion.Euler(0f, 150f, 0f) * way;
            yield return Shoot(pre + "_1_sea", middle + way * 2.1f * r + Vector3.up * 0.8f * r, middle + Vector3.up * 2f);
            yield return MeasureFps();
            yield return Shoot(pre + "_2_other_side", middle + other * 2.1f * r + Vector3.up * 0.8f * r, middle + Vector3.up * 2f);
            yield return Shoot(pre + "_3_above", middle + way * 0.35f * r + Vector3.up * 2.4f * r, middle);
            Vector3 eye = middle + way * 0.6f * r;
            eye.y = Ground(eye, middle.y) + 1.8f;
            yield return Shoot(pre + "_4_on_it", eye, middle + Vector3.up * 2f);
            Note("  pictured; " + fps + " looking at it from the sea");
        }

        // ---- what's there ----

        static bool Registered(string name)
        {
            foreach (ZoneSystem.ZoneLocation l in ZoneSystem.instance.m_locations)
                if (l != null && l.m_prefabName == name) return true;
            return false;
        }

        static bool Nearest(string name, Vector3 from, out Vector3 at)
        {
            at = Vector3.zero;
            bool found = false;
            foreach (ZoneSystem.LocationInstance instance in ZoneSystem.instance.GetLocationList())
            {
                if (instance.m_location == null || instance.m_location.m_prefabName != name) continue;
                if (!found || Flat(instance.m_position - from) < Flat(at - from)) at = instance.m_position;
                found = true;
            }
            return found;
        }

        // The islet's location once its proxy has built it.
        static GameObject Built(Vector3 at)
        {
            foreach (LocationProxy proxy in Object.FindObjectsOfType<LocationProxy>())
                if (proxy != null && Flat(proxy.transform.position - at) < 3f)
                {
                    GameObject made = Traverse.Create(proxy).Field("m_instance").GetValue<GameObject>();
                    if (made != null) return made;
                }
            return null;
        }

        static int Networked(Vector3 at, float reach)
        {
            int count = 0;
            foreach (ZNetView v in Object.FindObjectsOfType<ZNetView>())
                if (v != null && v.GetComponent<LocationProxy>() == null && v.GetComponent<Player>() == null && Flat(v.transform.position - at) < reach) count++;
            return count;
        }

        // How much there is to draw and run on it: its networked things, what's drawn, lights, particles.
        static string Describe(Vector3 at, float reach)
        {
            int net = Networked(at, reach), drawn = 0, lights = 0, particles = 0, creatures = 0;
            foreach (Renderer r in Object.FindObjectsOfType<Renderer>())
                if (r != null && r.enabled && r.gameObject.activeInHierarchy && !(r is ParticleSystemRenderer) && Flat(r.bounds.center - at) < reach) drawn++;
            foreach (Light l in Object.FindObjectsOfType<Light>())
                if (l != null && l.enabled && l.gameObject.activeInHierarchy && Flat(l.transform.position - at) < reach) lights++;
            foreach (ParticleSystem p in Object.FindObjectsOfType<ParticleSystem>())
                if (p != null && p.gameObject.activeInHierarchy && p.isPlaying && Flat(p.transform.position - at) < reach) particles++;
            foreach (Character c in Character.GetAllCharacters())
                if (c != null && !c.IsPlayer() && Flat(c.transform.position - at) < reach) creatures++;
            return net + " networked things, " + drawn + " drawn meshes, " + lights + " lights, " + particles + " particle systems, " + creatures + " creatures (within " + reach.ToString("F0") + " m)";
        }

        // Of eight ways out from the islet, the one with the most open water where the pictures are taken from.
        static Vector3 OpenSea(Vector3 at, float r)
        {
            Vector3 best = Vector3.back;
            int bestWet = -1;
            float water = ZoneSystem.instance.m_waterLevel;
            for (int k = 0; k < 8; k++)
            {
                Vector3 d = Quaternion.Euler(0f, k * 45f + 20f, 0f) * Vector3.forward;
                int wet = 0;
                for (float f = 1.4f; f <= 2.61f; f += 0.3f)
                {
                    Vector3 p = at + d * r * f;
                    if (WorldGenerator.instance.GetHeight(p.x, p.z) < water - 2f) wet++;
                }
                if (wet > bestWet) { bestWet = wet; best = d; }
            }
            return best;
        }

        static float Ground(Vector3 p, float otherwise)
        {
            RaycastHit hit;
            int mask = LayerMask.GetMask("Default", "static_solid", "terrain", "piece");
            if (Physics.Raycast(new Vector3(p.x, otherwise + 80f, p.z), Vector3.down, out hit, 200f, mask) && hit.point.y > ZoneSystem.instance.m_waterLevel - 1f)
                return hit.point.y;
            return otherwise;
        }

        // ---- pictures ----

        static IEnumerator Shoot(string name, Vector3 from, Vector3 at)
        {
            if (GameCamera.instance != null) GameCamera.instance.enabled = false;
            Camera cam = Utils.GetMainCamera();
            if (cam == null) { Note("  no camera for " + name); yield break; }
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
            yield return Wait(1.5f);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
            yield return Wait(0.8f);
        }

        // The frame rate over three seconds, the camera where it was left (in fps when done).
        static string fps = "? fps";
        static IEnumerator MeasureFps()
        {
            int frames = 0;
            float from = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - from < 3f) { frames++; yield return null; }
            fps = (frames / (Time.realtimeSinceStartup - from)).ToString("F1") + " fps";
        }

        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

        static IEnumerator Wait(float seconds) { yield return new WaitForSecondsRealtime(seconds); }
    }
}
#endif
