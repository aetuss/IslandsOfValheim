#if IOV_DEV
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace IslandsOfValheim
{
    // Development only (built with -Dev, never in a release): a photo tour of Ægir's hall, so its look can be checked
    // without anyone at the keyboard (2.1.60: I build blind, and the user, not I, saw each try; computer use is off
    // for their account). Asked for by a file, BepInEx/config/IoV_autotour.txt, holding a character's and a world's
    // name on two lines: the game then picks them at its main menu and starts the world, goes down to the hall,
    // takes pictures from set places outside and in (no HUD, the game's camera stilled), writes them with a list
    // to BepInEx/config/IoV_tour/<time>/, and quits. The file is renamed as it's read, so the next start is as usual.
    static class AutoTour
    {
        struct Shot { internal string name; internal Vector3 from, at; internal Shot(string n, Vector3 f, Vector3 a) { name = n; from = f; at = a; } }

        // where the pictures are taken from and what they look at, in the hall floor's space (the hall: x ±12.2,
        // z 25..49, its door at the front, z 25; the path comes up from the south)
        static readonly Shot[] Shots =
        {
            new Shot("01_front", new Vector3(0f, 3f, 8f), new Vector3(0f, 4f, 37f)),
            new Shot("02_front_left_high", new Vector3(-22f, 12f, 14f), new Vector3(0f, 4f, 37f)),
            new Shot("03_front_right_high", new Vector3(22f, 12f, 14f), new Vector3(0f, 4f, 37f)),
            new Shot("04_left", new Vector3(-28f, 5f, 37f), new Vector3(0f, 4f, 37f)),
            new Shot("05_right", new Vector3(28f, 5f, 37f), new Vector3(0f, 4f, 37f)),
            new Shot("06_back", new Vector3(0f, 6f, 66f), new Vector3(0f, 4f, 37f)),
            new Shot("07_above", new Vector3(0f, 34f, 22f), new Vector3(0f, 0f, 37f)),
            new Shot("08_door_close", new Vector3(0f, 1.7f, 19f), new Vector3(0f, 2.2f, 30f)),
            new Shot("09_in_from_door", new Vector3(0f, 1.8f, 26.3f), new Vector3(0f, 2f, 46f)),
            new Shot("10_in_to_door", new Vector3(0f, 2.2f, 46f), new Vector3(0f, 2f, 26f)),
            new Shot("11_in_left_aisle", new Vector3(-8f, 1.8f, 26.8f), new Vector3(-8f, 1.8f, 47f)),
            new Shot("12_in_right_aisle", new Vector3(8f, 1.8f, 26.8f), new Vector3(8f, 1.8f, 47f)),
            new Shot("13_in_roof_middle", new Vector3(0f, 1.8f, 36f), new Vector3(0f, 9f, 38f)),
            new Shot("14_in_roof_left", new Vector3(-4f, 1.8f, 37f), new Vector3(-11f, 6f, 37f)),
            new Shot("15_in_wall_right", new Vector3(5f, 2f, 37f), new Vector3(12.2f, 3.5f, 37f)),
            new Shot("16_in_seat", new Vector3(0f, 2f, 40.5f), new Vector3(0f, 1.2f, 47.5f)),
            new Shot("17_in_hook", new Vector3(2.5f, 2.2f, 38.5f), new Vector3(0f, 3f, 41.5f)),
            new Shot("18_in_front_wall", new Vector3(0f, 2.5f, 41f), new Vector3(0f, 3f, 25f)),
            new Shot("19_in_corner", new Vector3(-10.5f, 2f, 27.5f), new Vector3(8f, 3f, 46f)),
            new Shot("20_back_right_high", new Vector3(20f, 14f, 62f), new Vector3(0f, 3f, 37f)),
        };

        static string Flag { get { return Path.Combine(Paths.ConfigPath, "IoV_autotour.txt"); } }
        static StreamWriter notes;

        internal static void Begin(MonoBehaviour host)
        {
            if (!File.Exists(Flag)) return;
            string[] lines;
            try
            {
                lines = File.ReadAllLines(Flag);
                string used = Flag + ".used";
                if (File.Exists(used)) File.Delete(used);
                File.Move(Flag, used);
            }
            catch (System.Exception e) { Plugin.Log.LogWarning("Tour: couldn't read its file: " + e.Message); return; }
            if (lines.Length < 2) { Plugin.Log.LogWarning("Tour: its file wants a character and a world, a line each"); return; }
            host.StartCoroutine(Run(lines[0].Trim(), lines[1].Trim(), lines.Length > 2 ? lines[2].Trim() : ""));
        }

        static void Note(string what)
        {
            Plugin.Log.LogInfo("Tour: " + what);
            if (notes != null) { notes.WriteLine(System.DateTime.Now.ToString("HH:mm:ss") + " " + what); notes.Flush(); }
        }

        static IEnumerator Wait(float seconds) { yield return new WaitForSecondsRealtime(seconds); }

        static IEnumerator Run(string character, string world, string only)
        {
            string dir = Path.Combine(Path.Combine(Paths.ConfigPath, "IoV_tour"), System.DateTime.Now.ToString("yyyyMMdd_HHmmss"));
            Directory.CreateDirectory(dir);
            notes = new StreamWriter(Path.Combine(dir, "tour.txt"));
            Note("asked for: character " + character + ", world " + world + (only != "" ? ", only " + only : ""));
            float giveUp = Time.realtimeSinceStartup + 900f;

            // the main menu
            while (FejdStartup.instance == null || !Traverse.Create(FejdStartup.instance).Field("m_mainMenu").GetValue<GameObject>().activeInHierarchy)
            {
                if (Time.realtimeSinceStartup > giveUp) { Note("the main menu never came"); Quit(); yield break; }
                yield return Wait(1f);
            }
            yield return Wait(3f);
            Traverse menu = Traverse.Create(FejdStartup.instance);
            menu.Method("OnStartGame").GetValue();
            yield return Wait(2f);
            menu.Method("SetSelectedProfile", new object[] { character }).GetValue();
            yield return Wait(1f);
            menu.Method("OnCharacterStart").GetValue();
            yield return Wait(3f);
            object chosen = menu.Method("FindWorld", new object[] { world }).GetValue();
            if (chosen == null) { Note("no world named " + world); Quit(); yield break; }
            menu.Field("m_world").SetValue(chosen);
            Toggle open = menu.Field("m_openServerToggle").GetValue<Toggle>();
            if (open != null) open.isOn = false;
            menu.Method("OnWorldStart").GetValue();
            Note("starting the world");

            // in the world
            while (Player.m_localPlayer == null || ZNetScene.instance == null)
            {
                if (Time.realtimeSinceStartup > giveUp) { Note("never came into the world"); Quit(); yield break; }
                yield return Wait(1f);
            }
            yield return Wait(15f);
            Player player = Player.m_localPlayer;
            Vector3 pool, hall;
            if (!Kolga.PoolAt(out pool))
            {
                Note("no whirlpool in this world: one made ahead, as iov_p3 pool does");
                Kolga.ClearPool();
                Kolga.SetPool(player.transform.position + player.transform.forward * 15f);
                Story.Set(Kolga.DoneKey);
                Kolga.PoolAt(out pool);
            }
            float placeBy = Time.realtimeSinceStartup + 90f;
            while (ZNet.instance != null && ZNet.instance.IsServer() && !IsletBuilder.FindAegirHall(pool, out hall))
            {
                if (Time.realtimeSinceStartup > placeBy) { Note("the hall was never placed"); Quit(); yield break; }
                yield return Wait(2f);
            }
            AegirWay.Dive(player, pool);
            Note("going down");
            float downBy = Time.realtimeSinceStartup + 120f;
            while (player == null || player.IsTeleporting() || AegirHallHere.AnyFloor() == null)
            {
                if (Time.realtimeSinceStartup > downBy) { Note("never came down to the hall"); Quit(); yield break; }
                player = Player.m_localPlayer;
                yield return Wait(1f);
            }
            yield return Wait(20f); // (everything there settled: the drowned made, the lights)
            Transform floor = AegirHallHere.AnyFloor();
            Measure(floor);

            // the pictures: the game's camera stilled, no HUD
            if (Hud.instance != null)
            {
                Traverse.Create(Hud.instance).Field("m_userHidden").SetValue(true);
                GameObject root = Traverse.Create(Hud.instance).Field("m_rootObject").GetValue<GameObject>();
                if (root != null) root.SetActive(false);
            }
            if (GameCamera.instance != null) GameCamera.instance.enabled = false;
            Camera cam = Utils.GetMainCamera();
            List<string> taken = new List<string>();
            foreach (Shot shot in Shots)
            {
                if (only != "" && !shot.name.Contains(only)) continue;
                if (cam == null || floor == null) break;
                Vector3 from = floor.TransformPoint(shot.from), at = floor.TransformPoint(shot.at);
                cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
                yield return Wait(1.5f);
                string file = Path.Combine(dir, shot.name + ".png");
                ScreenCapture.CaptureScreenshot(file);
                yield return Wait(0.8f);
                taken.Add(shot.name + ": from " + shot.from + " looking at " + shot.at);
            }
            Note(taken.Count + " pictures:\n  " + string.Join("\n  ", taken.ToArray()));
            Note("done");
            Quit();
        }

        // How high the roof is over the floor along lines through the hall (straight up from the floor to the first
        // solid thing), so what's open between the walls' tops and the ships can be seen in numbers.
        static void Measure(Transform floor)
        {
            if (floor == null) return;
            int mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");
            System.Func<float, float, string> up = (x, z) =>
            {
                RaycastHit hit;
                Vector3 from = floor.TransformPoint(new Vector3(x, 0.6f, z));
                return Physics.Raycast(from, floor.up, out hit, 40f, mask, QueryTriggerInteraction.Ignore) ? (hit.distance + 0.6f).ToString("F1") : "-";
            };
            foreach (float z in new[] { 25.6f, 28f, 31f, 34f, 37f, 40f, 43f, 46f, 48.4f })
            {
                List<string> row = new List<string>();
                for (float x = -12f; x <= 12.01f; x += 1.5f) row.Add(up(x, z));
                Note("roof over z " + z.ToString("F1") + " for x -12..12 by 1.5: " + string.Join(" ", row.ToArray()));
            }
            foreach (float x in new[] { -11.6f, -6f, 0f, 6f, 11.6f })
            {
                List<string> row = new List<string>();
                for (float z = 24f; z <= 50.01f; z += 1f) row.Add(up(x, z));
                Note("roof over x " + x.ToString("F1") + " for z 24..50 by 1: " + string.Join(" ", row.ToArray()));
            }
            // and how high the hall's sides stand: from its middle line out sideways, the highest height that still
            // meets something within 14 m, along its length
            List<string> sides = new List<string>();
            for (float z = 18f; z <= 58.01f; z += 2f)
            {
                float highest = -1f;
                for (float y = 0.3f; y < 18f; y += 0.2f)
                {
                    Vector3 from = floor.TransformPoint(new Vector3(0f, y, z));
                    if (Physics.Raycast(from, floor.right, 14f, mask, QueryTriggerInteraction.Ignore)) highest = y;
                }
                sides.Add(z.ToString("F0") + ":" + (highest < 0f ? "-" : highest.ToString("F1")));
            }
            Note("sides' height along z: " + string.Join(" ", sides.ToArray()));
        }

        static void Quit()
        {
            if (notes != null) { notes.Flush(); notes.Close(); notes = null; }
            Application.Quit();
        }
    }
}
#endif
