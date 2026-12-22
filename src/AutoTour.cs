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
            new Shot("09_in_from_door", new Vector3(0f, 3.1f, 26.6f), new Vector3(0f, 5f, 46f)),
            new Shot("10_in_to_door", new Vector3(0f, 3.4f, 45.5f), new Vector3(0f, 4f, 26f)),
            new Shot("11_in_left_aisle", new Vector3(-7.8f, 3.1f, 26.8f), new Vector3(-7.8f, 3.1f, 47f)),
            new Shot("12_in_right_aisle", new Vector3(7.8f, 3.1f, 26.8f), new Vector3(7.8f, 3.1f, 47f)),
            new Shot("13_in_roof_middle", new Vector3(0f, 3.1f, 33f), new Vector3(0f, 16f, 38f)),
            new Shot("14_in_roof_left", new Vector3(3f, 3.1f, 36f), new Vector3(-6f, 11f, 36f)),
            new Shot("15_in_wall_right", new Vector3(6.5f, 3.3f, 36f), new Vector3(10.1f, 6f, 36f)),
            new Shot("16_in_seat", new Vector3(0f, 3.3f, 37f), new Vector3(0f, 2.6f, 46f)),
            new Shot("17_in_hook", new Vector3(3f, 3.4f, 36.5f), new Vector3(0f, 6f, 40.2f)),
            new Shot("18_in_front_wall", new Vector3(0f, 3.8f, 42f), new Vector3(0f, 8f, 26f)),
            new Shot("19_in_corner", new Vector3(-9.2f, 3.3f, 27f), new Vector3(8f, 6f, 46f)),
            new Shot("20_back_right_high", new Vector3(20f, 14f, 62f), new Vector3(0f, 3f, 37f)),
            new Shot("21_low_front_left", new Vector3(-17f, 2f, 10f), new Vector3(0f, 9f, 36f)),
            new Shot("22_path_far", new Vector3(0f, 2.5f, -8f), new Vector3(0f, 8f, 36f)),
            new Shot("23_front_close", new Vector3(0f, 4f, 13f), new Vector3(0f, 7.5f, 26f)),
            new Shot("24_arcade", new Vector3(1.5f, 3f, 29f), new Vector3(-5.6f, 3.2f, 37f)),
            new Shot("25_back_close", new Vector3(0f, 4f, 59f), new Vector3(0f, 7.5f, 46f)),
            new Shot("26_in_up_aisle_left", new Vector3(-8f, 2.5f, 36f), new Vector3(-5.6f, 8.5f, 36.5f)),
            new Shot("27_in_up_gable", new Vector3(0f, 4f, 40f), new Vector3(0f, 15f, 27f)),
            new Shot("31_in_feast_left", new Vector3(-3f, 2.4f, 27.5f), new Vector3(-7.8f, 0.8f, 38f)),
            new Shot("32_in_gold_right", new Vector3(1.5f, 2.2f, 38.5f), new Vector3(3.2f, 0.9f, 44.5f)),
            new Shot("33_in_cauldron", new Vector3(-2.6f, 2.6f, 33f), new Vector3(-7.6f, 1.4f, 36.1f)),
            new Shot("44_in_mead", new Vector3(2.6f, 2.6f, 33f), new Vector3(7.6f, 1.2f, 36.1f)),
            new Shot("45_in_trophy_wall", new Vector3(0f, 3.2f, 36f), new Vector3(0f, 7.2f, 46f)),
            new Shot("46_in_rugs", new Vector3(0f, 6.5f, 27f), new Vector3(0f, 0.6f, 38f)),
            new Shot("47_in_trophy_left", new Vector3(-1f, 3.4f, 39f), new Vector3(-2.8f, 7.6f, 46f)),
            new Shot("48_in_wall_graze", new Vector3(-5.2f, 7.4f, 43.6f), new Vector3(3.5f, 7.2f, 46f)),
            new Shot("49_in_kitchen_close", new Vector3(-4.6f, 2.8f, 34.2f), new Vector3(-7.8f, 1.4f, 36.1f)),
            new Shot("28_door_shut_in", new Vector3(0f, 2.6f, 33f), new Vector3(0f, 2.4f, 26f)),
            // (from here on, the door open)
            new Shot("29_door_open_out", new Vector3(0f, 1.9f, 19f), new Vector3(0f, 2.4f, 30f)),
            new Shot("30_door_open_in", new Vector3(0f, 2.6f, 33f), new Vector3(0f, 2.4f, 26f)),
            new Shot("34_door_outward", new Vector3(-4f, 3f, 19f), new Vector3(0f, 2.2f, 26f)),
            new Shot("35_guards_path", new Vector3(14f, 13f, -24f), new Vector3(0f, 0f, -22f)),
            new Shot("36_guards_side", new Vector3(18f, 6f, 20f), new Vector3(10.9f, 1.5f, 36f)),
            new Shot("37_guards_door", new Vector3(0f, 3.2f, 14f), new Vector3(0f, 1.8f, 25f)),
            // the people in it, as they are once its scene has been seen (AegirScene)
            new Shot("38_cast_from_door", new Vector3(0f, 2.7f, 27.4f), new Vector3(0f, 2.4f, 40f)),
            new Shot("39_cast_aegir", new Vector3(0.8f, 2.6f, 38f), new Vector3(0f, 2.4f, 44.8f)),
            new Shot("40_cast_hook", new Vector3(3.2f, 2.6f, 34.5f), new Vector3(0f, 2.6f, 40.4f)),
            new Shot("41_cast_hugin", new Vector3(1.4f, 4.3f, 37.6f), new Vector3(0f, 4.7f, 40.1f)),
            new Shot("42_cast_feast", new Vector3(-3.4f, 2.5f, 29.5f), new Vector3(-7.8f, 1f, 36f)),
            new Shot("43_cast_throne", new Vector3(1.2f, 2.8f, 38.5f), new Vector3(0f, 2.2f, 44.8f)),
        };

        // (only "scene_play": the scene itself as it plays, the player put inside the door; seconds after they're
        // put there, where from, what at)
        // (the player walked up to Rán at PlayCloser s: the scene waits for it, 2.1.75)
        const float PlayCloser = 25f;
        static readonly float[] PlayAt = { 3.5f, 10f, 16.5f, 23f, 31f, 54.8f, 57.5f, 64f, 69.5f, 75f };
        static readonly Shot[] PlayShots =
        {
            new Shot("scene_0_aegir", new Vector3(1.6f, 2.6f, 28.4f), new Vector3(0f, 2.6f, 44.8f)),
            new Shot("scene_1_aegir2", new Vector3(1.6f, 2.6f, 28.4f), new Vector3(0f, 2.6f, 44.8f)),
            new Shot("scene_1b_kolga", new Vector3(-1.2f, 2.4f, 32.5f), new Vector3(-3.6f, 1.8f, 37.9f)),
            new Shot("scene_1c_ran_come", new Vector3(0.5f, 2.8f, 31f), new Vector3(1.5f, 2.5f, 40.5f)),
            new Shot("scene_2_ran", new Vector3(3.6f, 2.6f, 34.5f), new Vector3(1.5f, 2.5f, 40.5f)),
            new Shot("scene_2b_door_opens", new Vector3(2.6f, 2.6f, 30.5f), new Vector3(0f, 1.8f, 25.3f)),
            new Shot("scene_3_hafdis_runs", new Vector3(3.6f, 2.8f, 28.6f), new Vector3(-1f, 1.6f, 31f)),
            new Shot("scene_4_ran_answers", new Vector3(3f, 2.6f, 30.2f), new Vector3(0f, 2.2f, 37.5f)),
            new Shot("scene_5_hugin_flies", new Vector3(2.6f, 3f, 32.5f), new Vector3(0.5f, 5.6f, 37f)),
            new Shot("scene_6_hugin_perched", new Vector3(1.6f, 4.2f, 37.4f), new Vector3(0f, 4.6f, 40.1f)),
        };

        static string Flag { get { return Path.Combine(Paths.ConfigPath, "IoV_autotour.txt"); } }
        static StreamWriter notes;

        internal static void Begin(MonoBehaviour host)
        {
            if (!File.Exists(Flag)) return;
            string[] lines;
            try
            {
                lines = File.ReadAllLines(Flag); StoryClear.Blind = lines.Length > 2 && lines[2].Trim() == "farlands old";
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
            // (how long the game took to its menu, the mods' loading in it: the load-time measurement, 2026-12-16)
            Note("the main menu, " + Time.realtimeSinceStartup.ToString("F1") + " s after the game started");
            yield return Wait(3f);
            Traverse menu = Traverse.Create(FejdStartup.instance);
            menu.Method("OnStartGame").GetValue();
            yield return Wait(2f);
            // (a character or world not there yet is made, as a player would at the menu, saved locally: a fresh test
            // character and world of their own for the tale's run, never the user's)
            if (!PlayerProfile.HaveProfile(character.ToLower()))
            {
                Note("making a new character " + character);
                menu.Method("OnCharacterNew").GetValue();
                yield return Wait(2f);
                Traverse.Create(menu.Field("m_csNewCharacterName").GetValue()).Property("text").SetValue(character);
                menu.Method("OnNewCharacterDone", new object[] { true }).GetValue();
                yield return Wait(3f);
            }
            menu.Method("SetSelectedProfile", new object[] { character.ToLower() }).GetValue();
            yield return Wait(1f);
            menu.Method("OnCharacterStart").GetValue();
            yield return Wait(3f);
            if (menu.Method("FindWorld", new object[] { world }).GetValue() == null)
            {
                Note("making a new world " + world);
                menu.Method("OnWorldNew").GetValue();
                yield return Wait(2f);
                Traverse.Create(menu.Field("m_newWorldName").GetValue()).Property("text").SetValue(world);
                // (worlds named iovseed...: all of one seed, to compare one thing with and without in the same sea)
                if (world.StartsWith("iovseed")) Traverse.Create(menu.Field("m_newWorldSeed").GetValue()).Property("text").SetValue("iovclear1");
                menu.Method("OnNewWorldDone", new object[] { true }).GetValue();
                yield return Wait(3f);
            }
            object chosen = menu.Method("FindWorld", new object[] { world }).GetValue();
            if (chosen == null) { Note("no world named " + world); Quit(); yield break; }
            menu.Field("m_world").SetValue(chosen);
            Toggle open = menu.Field("m_openServerToggle").GetValue<Toggle>();
            if (open != null) open.isOn = false;
            menu.Method("OnWorldStart").GetValue();
            Note("starting the world");
            float startedAt = Time.realtimeSinceStartup;

            // in the world
            while (Player.m_localPlayer == null || ZNetScene.instance == null)
            {
                if (Time.realtimeSinceStartup > giveUp) { Note("never came into the world"); Quit(); yield break; }
                yield return Wait(1f);
            }
            Note("in the world, " + (Time.realtimeSinceStartup - startedAt).ToString("F1") + " s after starting it");
            // (a boss tour's player safe the moment he is in: a Grímr left awake by a test killed him in the 15 s
            // before the tour began, 2026-12-13, and the tour fell apart)
            if (only.StartsWith("boss")) { Player.m_localPlayer.SetGodMode(true); Player.m_localPlayer.SetGhostMode(true); }
            yield return Wait(15f);
            if (only == "pieces") { Pieces(dir); Note("done"); Quit(); yield break; }
            if (only == "village_give") { yield return Village(dir); Note("done"); Quit(); yield break; }
            if (only == "texts") { yield return Texts(dir); Note("done"); Quit(); yield break; }
            if (only == "story1") { yield return StoryRun.Part1(dir, Note); Note("done"); Quit(); yield break; }
            if (only == "story2") { yield return StoryRun.Part2(dir, Note); Note("done"); Quit(); yield break; }
            if (only == "story3") { yield return StoryRun.Part3(dir, Note); Note("done"); Quit(); yield break; }
            if (only == "names") { yield return NameWidths(Note); Note("done"); Quit(); yield break; }
            if (only == "clearsea" || only == "clearsea off") { StoryClear.Off = only.EndsWith("off"); yield return StoryRun.ClearRun(dir, Note); Note("done"); Quit(); yield break; }
            if (only == "farlands" || only == "farlands old")
            {
                yield return new WaitForSeconds(75f);
                int near = 0;
                foreach (ZoneSystem.LocationInstance i in ZoneSystem.instance.GetLocationList())
                    if (i.m_placed && i.m_location != null && IsletFar.IsIsletHash(i.m_location.m_prefabName.GetStableHashCode()) && Utils.DistanceXZ(i.m_position, Player.m_localPlayer.transform.position) < 1800f) near++;
                Note("islets built in earlier sessions within reach: " + near + ", in FarLands' far land: " + IsletFarLands.Given);
                Note("done"); Quit(); yield break;
            }
            if (only == "raftsea") { yield return StoryRun.RaftRun(dir, Note); Note("done"); Quit(); yield break; }
            if (only == "frozen") { yield return StoryRun.FrozenRun(dir, Note); Note("done"); Quit(); yield break; }
            if (only == "kolgafight") { yield return StoryRun.KolgaRun(dir, Note); Note("done"); Quit(); yield break; }
            if (only == "altar") { yield return StoryRun.AltarRun(dir, Note); Note("done"); Quit(); yield break; }
            if (only.StartsWith("boss")) { foreach (string one in only.Split('+')) yield return BossTour.Run(dir, Note, one.Trim()); Note("done"); Quit(); yield break; } // (several, one after another: "boss A B quick + boss C D quick")
            if (only.StartsWith("models")) { yield return ModelTour.Run(dir, Note, only);Note("done"); Quit(); yield break; }
            if (only == "islets") { yield return IsletFarTour.Run(dir, Note); Note("done"); Quit(); yield break; }
            if (only == "lighthouse" || only == "lighthouse_inside" || only == "lighthouse_perf") { LighthouseTour.insideOnly = only == "lighthouse_inside"; LighthouseTour.perfOnly = only == "lighthouse_perf"; yield return LighthouseTour.Run(dir, Note); Note("done"); Quit(); yield break; }
            if (only.StartsWith("inventory")) { yield return IsletInventoryTour.Run(dir, Note, only, 3000f); Note("done"); Quit(); yield break; }
            if (only == "loadtime") { Note("done"); Quit(); yield break; } // (only the times above: menu, world)
            if (only.StartsWith("stutter")) { yield return StutterTour.Run(dir, Note, only); Note("done"); Quit(); yield break; }
            if (only.StartsWith("capture")) { yield return DevDrafts.CaptureTour(Note, only); Note("done"); Quit(); yield break; }
            if (only == "reloadtest") { yield return DevDrafts.ReloadTour(Note); Note("done"); Quit(); yield break; }
            if (only == "prefabs") { DevDrafts.DumpPrefabs(Note); Note("done"); Quit(); yield break; }
            if (only == "live") { yield return DevDrafts.Live(Note); Note("done"); Quit(); yield break; }
            if (only.StartsWith("isle ")) { yield return DevDrafts.IsleTour(dir, Note, only); Note("done"); Quit(); yield break; }
            if (only == "trim" || only == "trim back") { yield return TrimTour.Run(dir, Note, only == "trim back"); Note("done"); Quit(); yield break; }
            if (only == "farlook" || only == "farlook off") { IsletTrim.Off = only.EndsWith("off"); yield return IsletFarTour.Quick(dir, Note); Note("done"); Quit(); yield break; }
            if (only == "landfights") { yield return BossEndTour.Run(dir, Note); Note("done"); Quit(); yield break; }
            if (only == "ring") { yield return BossHealthTour.Ring(Note); Note("done"); Quit(); yield break; }
            if (only == "brimship") { yield return BrimShipTour.Run(dir, Note); Note("done"); Quit(); yield break; }
            if (only == "usercheck") { yield return StoryRun.UserCheck(dir, Note); Note("done"); Quit(); yield break; }
            if (only == "story2b") { yield return StoryRun.Part2(dir, Note, true); Note("done"); Quit(); yield break; }
            if (only == "templates") { Note("parts written: " + TemplatePrint.Write(System.IO.Path.Combine(dir, "templates.txt"))); Note("done"); Quit(); yield break; }
            if (only == "storyblows") { yield return BossHealthTour.Blows(Note); Note("done"); Quit(); yield break; }
            if (only == "storyhealth") { yield return BossHealthTour.Run(Note); Note("done"); Quit(); yield break; }
            if (only == "music") { yield return MusicTour.Run(Note); Note("done"); Quit(); yield break; }
            if (only == "navprobe") { yield return StoryRun.NavProbe(dir, Note); Note("done"); Quit(); yield break; }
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
            // midday for the pictures (at night the hall was a black shape on them; as the game's own tod command does)
            if (EnvMan.instance != null)
            {
                Traverse.Create(EnvMan.instance).Field("m_debugTimeOfDay").SetValue(true);
                Traverse.Create(EnvMan.instance).Field("m_debugTime").SetValue(0.5f);
            }
            // the people in the hall as they are once its scene's been seen; or, to watch it play, not yet seen
            bool play = only == "scene_play", choice = only == "give_play" || only == "keep_play";
            if (play) RanPrice.RemoveSeen(player, AegirScene.SeenBase + ZNet.instance.GetWorldUID());
            else RanPrice.See(player, AegirScene.SeenBase);
            if (AegirScene.Instance != null) AegirScene.Instance.Again();
            yield return Wait(20f); // (everything there settled: the drowned made, the lights)
            Transform floor = AegirHallHere.AnyFloor();
            Measure(floor);

            // the pictures: the game's camera stilled, no HUD
            // (but for the scene as it plays, kept: its speech bubbles are drawn with it, and 2.1.69's pictures showed none)
            if (Hud.instance != null && !play && !choice)
            {
                Traverse.Create(Hud.instance).Field("m_userHidden").SetValue(true);
                GameObject root = Traverse.Create(Hud.instance).Field("m_rootObject").GetValue<GameObject>();
                if (root != null) root.SetActive(false);
            }
            if (GameCamera.instance != null) GameCamera.instance.enabled = false;
            Camera cam = Utils.GetMainCamera();
            List<string> taken = new List<string>();
            if (play && cam != null && floor != null && player != null)
            {
                // in through the door, looking up the hall: the scene begins
                Note("the player put inside the door at " + Time.time.ToString("F1"));
                Vector3 inside = floor.TransformPoint(new Vector3(0f, 1.1f, 28.4f));
                player.transform.SetPositionAndRotation(inside, floor.rotation);
                Rigidbody body = player.GetComponent<Rigidbody>();
                if (body != null) { body.position = inside; body.velocity = Vector3.zero; }
                float start = Time.realtimeSinceStartup;
                bool closer = false;
                for (int i = 0; i < PlayShots.Length; i++)
                {
                    while (Time.realtimeSinceStartup - start < PlayAt[i])
                    {
                        if (!closer && Time.realtimeSinceStartup - start >= PlayCloser && AegirScene.Instance != null)
                        {
                            closer = true;
                            Vector3 near = floor.TransformPoint(new Vector3(1.8f, AegirScene.Instance.plinth + 0.3f, AegirScene.Instance.hookZ - 4f));
                            player.transform.position = near;
                            Rigidbody moved = player.GetComponent<Rigidbody>();
                            if (moved != null) { moved.position = near; moved.velocity = Vector3.zero; }
                            Note("the player walked up to Rán at " + Time.time.ToString("F1"));
                        }
                        yield return null;
                    }
                    Shot shot = PlayShots[i];
                    Vector3 from = floor.TransformPoint(shot.from), at = floor.TransformPoint(shot.at);
                    cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
                    yield return Wait(0.4f);
                    ScreenCapture.CaptureScreenshot(Path.Combine(dir, shot.name + ".png"));
                    yield return Wait(0.4f);
                    taken.Add(shot.name + " at " + PlayAt[i] + " s: from " + shot.from + " looking at " + shot.at + "; the player at " + floor.InverseTransformPoint(player.transform.position).ToString("F1"));
                }
                yield return Wait(6f);
                // and as it is when you come down again after it: Ægir on his seat
                if (AegirScene.Instance != null) AegirScene.Instance.Again();
                yield return Wait(4f);
                {
                    Shot seat = new Shot("scene_7_after_throne", new Vector3(1.2f, 2.8f, 38.5f), new Vector3(0f, 2.2f, 44.8f));
                    Vector3 from = floor.TransformPoint(seat.from), at = floor.TransformPoint(seat.at);
                    cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
                    yield return Wait(1f);
                    ScreenCapture.CaptureScreenshot(Path.Combine(dir, seat.name + ".png"));
                    yield return Wait(0.6f);
                    taken.Add(seat.name);
                }
                Note(taken.Count + " pictures:\n  " + string.Join("\n  ", taken.ToArray()));
                Unseen(player);
                Note("done");
                Quit();
                yield break;
            }
            if ((only == "give_play" || only == "keep_play") && cam != null && floor != null && player != null && AegirScene.Instance != null)
            {
                yield return Choice(dir, floor, cam, player, only == "give_play", taken);
                Note(taken.Count + " pictures:\n  " + string.Join("\n  ", taken.ToArray()));
                Unseen(player);
                Note("done");
                Quit();
                yield break;
            }
            foreach (Shot shot in Shots)
            {
                if (only != "" && !shot.name.Contains(only)) continue;
                if (cam == null || floor == null) break;
                if (shot.name.Contains("door_open")) HallDoor.OpenAll(1);
                if (shot.name.Contains("door_outward")) HallDoor.OpenAll(-1);
                Vector3 from = floor.TransformPoint(shot.from), at = floor.TransformPoint(shot.at);
                cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
                yield return Wait(1.5f);
                string file = Path.Combine(dir, shot.name + ".png");
                ScreenCapture.CaptureScreenshot(file);
                yield return Wait(0.8f);
                taken.Add(shot.name + ": from " + shot.from + " looking at " + shot.at);
            }
            Note(taken.Count + " pictures:\n  " + string.Join("\n  ", taken.ToArray()));
            Unseen(player);
            Note("done");
            Quit();
        }

        // (only "give_play" / "keep_play") One end of the choice played, without the asking, and pictures of it;
        // then all of it undone (the world's key, the Heart as it was), so the user's world is as it was.
        static IEnumerator Choice(string dir, Transform floor, Camera cam, Player player, bool give, List<string> taken)
        {
            AegirScene scene = AegirScene.Instance;
            AegirScene.stayDown = true;
            bool had = Story.Has(player, Story.BrimHeart);
            if (!had) Story.Give(player, Story.BrimHeart);
            ItemDrop.ItemData item = Story.Item(player, Story.BrimHeart);
            if (item != null && !item.m_equipped) player.EquipItem(item, true);
            float hookZ = scene.hookZ, p = scene.plinth, low = scene.hookLow;
            // at the hook, looking at it; or inside the hall's door, turned to it to go out
            Vector3 stand = give ? new Vector3(1.4f, p + 0.3f, hookZ - 2.4f) : new Vector3(0f, p + 0.3f, 29f);
            Vector3 look = give ? new Vector3(0f, 0f, hookZ) - stand : Vector3.back;
            look.y = 0f;
            player.transform.SetPositionAndRotation(floor.TransformPoint(stand), floor.rotation * Quaternion.LookRotation(look.normalized));
            Rigidbody body = player.GetComponent<Rigidbody>();
            if (body != null) { body.position = player.transform.position; body.velocity = Vector3.zero; }
            yield return Wait(2.5f);
            Note((give ? "given" : "kept") + " at " + Time.time.ToString("F1"));
            if (give) { Story.Take(player, Story.BrimHeart); Story.Set(RanPrice.GaveKey); RanPrice.ChoseHere(true); scene.Gave(player); }
            else { Story.Set(RanPrice.KeptKey); RanPrice.ChoseHere(false); Story.AwakenHeart(); scene.Kept(player); }
            Vector3 ran = new Vector3(1.6f, p, hookZ + 0.45f);
            Shot[] shots = give ? new[]
            {
                new Shot("give_1_in_her_hands", new Vector3(3.2f, p + 1.8f, hookZ - 2.8f), new Vector3(1.6f, p + 1.6f, hookZ + 0.45f)),
                new Shot("give_2_rising_gold", new Vector3(0f, p + 2.6f, 27.6f), new Vector3(0f, p + 4.5f, scene.seatZ)),
                new Shot("give_3_ran", new Vector3(3.4f, p + 1.9f, hookZ - 3.5f), new Vector3(1.6f, p + 1.7f, hookZ + 0.45f)),
                new Shot("give_5_hafdis_glow", new Vector3(2.8f, p + 2.2f, hookZ - 9.5f), new Vector3(0.3f, p + 1.8f, hookZ - 4.6f)),
                new Shot("give_6_hafdis_lifted", new Vector3(2.8f, p + 2.6f, hookZ - 10f), new Vector3(0.3f, p + 3.6f, hookZ - 4.6f)),
                new Shot("give_4_heart_on_wall", new Vector3(2.2f, p + 3f, scene.seatZ - 7f), new Vector3(0f, p + 6.6f, scene.seatZ + 0.75f)),
                new Shot("give_7_door_open", new Vector3(0f, p + 2.6f, 33f), new Vector3(0f, p + 2.2f, 26f)),
            } : new[]
            {
                new Shot("keep_1_ran_turns", stand + new Vector3(-1.4f, 1.6f, -1.6f), ran + Vector3.up * 1.6f),
                new Shot("keep_2_ran_says", stand + new Vector3(1.2f, 1.6f, -1.4f), ran + Vector3.up * 1.6f),
                new Shot("keep_3_heart_awake", stand + new Vector3(0f, 1.7f, -2.4f), stand + Vector3.up * 0.9f),
                new Shot("keep_4_door_opens", stand + new Vector3(2.4f, 1.8f, 1.6f), new Vector3(0f, p + 1.5f, 26f)),
            };
            float[] at = give ? new[] { 1.5f, 4.5f, 8.5f, 11.2f, 12.8f, 14.5f, 19f } : new[] { 1.5f, 5f, 7f, 10.5f };
            float start = Time.realtimeSinceStartup;
            for (int i = 0; i < shots.Length; i++)
            {
                while (Time.realtimeSinceStartup - start < at[i]) yield return null;
                Vector3 from = floor.TransformPoint(shots[i].from), to = floor.TransformPoint(shots[i].at);
                // (Hafdís where she really is: in front of her, a little aside)
                SpiritHuman her = scene.HafdisNow;
                if (shots[i].name.Contains("hafdis"))
                {
                    if (her != null)
                    {
                        Vector3 h = her.transform.position;
                        from = h + her.transform.forward * 5f + her.transform.right * 1.5f + Vector3.up * 2.2f;
                        to = h + Vector3.up * 1.6f;
                    }
                    Note(shots[i].name + ": Hafdís " + (her != null ? "at " + her.transform.position.ToString("F1") : "not there"));
                }
                cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
                yield return Wait(0.4f);
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, shots[i].name + ".png"));
                yield return Wait(0.4f);
                taken.Add(shots[i].name + " at " + at[i] + " s");
            }
            SEMan effects = player.GetSEMan();
            StatusEffect worn = effects != null ? effects.GetStatusEffect(Story.HeartEffect) : null;
            Note("the Heart worn: " + (worn != null) + (worn is SE_Stats ? ", swim " + ((SE_Stats)worn).m_swimSpeedModifier.ToString("F2") : "") + "; its light: " + (player.transform.Find("IoV_HeartLight") != null));
            yield return Wait(4f);
            // all of it undone
            ZoneSystem.instance.RemoveGlobalKey(RanPrice.GaveKey);
            ZoneSystem.instance.RemoveGlobalKey(RanPrice.KeptKey);
            RanPrice.ForgetChoice();
            RanPrice.WritePage(player); // (the page as it was: without the choice's paragraph Tick wrote)
            RanChoice.Tick(player);
            bool has = Story.Has(player, Story.BrimHeart);
            if (had && !has) Story.Give(player, Story.BrimHeart);
            if (!had && has) Story.Take(player, Story.BrimHeart);
            AegirScene.stayDown = false;
            scene.Again();
            Note("the choice undone: given " + Story.Key(RanPrice.GaveKey) + ", kept " + Story.Key(RanPrice.KeptKey) + ", the Heart " + Story.Has(player, Story.BrimHeart) + " (had it: " + had + ")");
        }

        // (only "village_give") The Brim village as the Heart given back leaves it: the mourner's brother home by the
        // memorial, the ship out of its pier and round the islet; then all of it undone, the character back where it
        // was and saved.
        static IEnumerator Village(string dir)
        {
            Player player = Player.m_localPlayer;
            Vector3 village = Vector3.zero;
            bool found = false;
            foreach (ZoneSystem.LocationInstance instance in ZoneSystem.instance.GetLocationList())
                if (instance.m_location != null && instance.m_location.m_prefabName == IsletBuilder.SpiritsName) { village = instance.m_position; found = true; break; }
            if (!found || player == null) { Note("no Brim village in this world"); yield break; }
            Vector3 start = player.transform.position;
            Quaternion startTurn = player.transform.rotation;
            Note("the village at " + village.ToString("F0") + "; the character from " + start.ToString("F0"));
            Traverse.Create(player).Field("m_debugFly").SetValue(true);
            player.TeleportTo(village + new Vector3(0f, 40f, -30f), Quaternion.identity, true);
            yield return Wait(25f);
            if (EnvMan.instance != null)
            {
                Traverse.Create(EnvMan.instance).Field("m_debugTimeOfDay").SetValue(true);
                Traverse.Create(EnvMan.instance).Field("m_debugTime").SetValue(0.5f);
            }
            bool had = Story.Key(RanPrice.GaveKey), hadTable = Story.Key(RanPrice.TableKey);
            bool[] seenWas = { RanPrice.Seen(player, RanPrice.RoseBase), RanPrice.Seen(player, RanPrice.MournerBase), RanPrice.Seen(player, RanPrice.BrotherBase) };
            ZoneSystem.instance.RemoveGlobalKey(RanPrice.TableKey);
            foreach (string k in new[] { RanPrice.RoseBase, RanPrice.MournerBase, RanPrice.BrotherBase }) RanPrice.Unsee(player, k);
            // (away from the memorial, but near enough the souls to have them made: the brother still to rise)
            player.TeleportTo(village + new Vector3(-30f, 30f, 40f), Quaternion.identity, true);
            yield return Wait(12f);
            Story.Set(RanPrice.GaveKey);
            RanPrice.ChoseHere(true);
            BrimShip.devPhase = 0f;
            BrimShip.devSince = Time.time;
            yield return Wait(8f); // (the souls made again: BrimSouls checks every 2 s)
            if (Hud.instance != null)
            {
                Traverse.Create(Hud.instance).Field("m_userHidden").SetValue(true);
                GameObject root = Traverse.Create(Hud.instance).Field("m_rootObject").GetValue<GameObject>();
                if (root != null) root.SetActive(false);
            }
            if (GameCamera.instance != null) GameCamera.instance.enabled = false;
            Camera cam = Utils.GetMainCamera();
            List<string> taken = new List<string>();
            System.Func<string, Vector3, Vector3, IEnumerator> shoot = (name, from, at) => ShootAt(dir, cam, name, from, at, taken);
            SoulSpot brother = null, mournerSpot = null, mSeat = null, bSeat = null;
            foreach (SoulSpot s in Object.FindObjectsOfType<SoulSpot>())
            {
                if (s.home == SoulSpot.Brother) brother = s;
                if (s.home == SoulSpot.Mourner) mournerSpot = s;
                if (s.home == SoulSpot.MournerSeat) mSeat = s;
                if (s.home == SoulSpot.BrotherSeat) bSeat = s;
            }
            BrimSouls souls = null;
            foreach (BrimSouls s in Object.FindObjectsOfType<BrimSouls>()) if (s.village) souls = s;
            if (brother != null && cam != null)
            {
                Vector3 b = brother.transform.position, f = brother.transform.forward;
                // he rises as you come near: the camera there first, then you brought near
                Vector3 from = b + f * 9f + Vector3.up * 3.5f + brother.transform.right * 3f;
                cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(b + Vector3.up * 1f - from));
                player.transform.position = b + f * 14f + Vector3.up * 1f;
                Rigidbody body = player.GetComponent<Rigidbody>();
                if (body != null) { body.position = player.transform.position; body.velocity = Vector3.zero; }
                yield return Wait(0.7f);
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, "village_0_brother_rises.png"));
                taken.Add("village_0_brother_rises");
                yield return Wait(3f);
                yield return shoot("village_1_brother", b + f * 4f + Vector3.up * 1.8f + brother.transform.right * 1.5f, b + Vector3.up * 1f);
                yield return shoot("village_2_memorial_wide", b + f * 9f + Vector3.up * 5f, b + Vector3.up * 0.5f);
                // spoken to, both: they go to their places at the hall's table
                int spoken = 0;
                foreach (ValhallaSpeaker sp in Object.FindObjectsOfType<ValhallaSpeaker>())
                    if (sp.talked != null) { sp.Interact(player, false, false); spoken++; yield return Wait(1f); }
                Note("spoken to " + spoken + " by the memorial; the table's key " + Story.Key(RanPrice.TableKey));
                yield return Wait(7f);
                yield return shoot("village_3_they_leave", b + f * 6f + Vector3.up * 3f - brother.transform.right * 4f, b + Vector3.up * 1f);
                yield return Wait(14f);
                if (souls != null) yield return shoot("village_4_on_their_way", souls.transform.position + new Vector3(0f, 28f, 0f) - souls.transform.forward * 22f, souls.transform.position);
                yield return Wait(60f); // (their walk is a good minute)
            }
            else Note("no brother's spot found");
            if (mSeat != null && bSeat != null && mournerSpot != null && mournerSpot.route != null && souls != null)
            {
                Vector3 mid = (mSeat.transform.position + bSeat.transform.position) * 0.5f;
                Vector3 door = souls.transform.TransformPoint(mournerSpot.route[mournerSpot.route.Length - 1]);
                Vector3 toDoor = door - mid;
                toDoor.y = 0f;
                yield return shoot("village_5_at_the_table", mid + toDoor.normalized * 3.2f + Vector3.up * 2f, mid + Vector3.up * 0.6f);
                yield return shoot("village_6_hall_feast", mid + toDoor.normalized * 5f + Vector3.up * 2.6f + Vector3.Cross(Vector3.up, toDoor.normalized) * 3f, mid - toDoor.normalized * 6f);
            }
            else Note("no kept places at the hall's table found");
            yield return shoot("village_7_square_folk", village + new Vector3(0f, 6f, -12f), village + new Vector3(0f, 1.5f, 0f));
            BrimShip ship = null;
            foreach (BrimShip s in Object.FindObjectsOfType<BrimShip>()) ship = s;
            if (ship != null && cam != null)
            {
                Note("the ship's round " + ship.Round.ToString("F0") + " m");
                Vector3 p = ship.transform.position;
                yield return shoot("village_8_ship_crew", p + ship.transform.right * 11f + Vector3.up * 4.5f, p + Vector3.up * 1.5f);
                yield return shoot("village_9_ship_round", p + (p - village).normalized * 30f + Vector3.up * 14f, p);
                int r = 0;
                foreach (Transform t in Object.FindObjectsOfType<Transform>())
                    if (t.name == "IoV_BrimRaft" && r < 2)
                    {
                        Vector3 q = t.position;
                        yield return shoot("village_10_raft_" + r++, q + (q - village).normalized * 7f + Vector3.up * 3f, q + Vector3.up * 0.8f);
                    }
                Note(r + " rafts pictured");
                yield return shoot("village_11_islet_above", village + new Vector3(0f, 140f, -90f), village);
            }
            else Note("no Brim ship found");
            Note(taken.Count + " pictures:\n  " + string.Join("\n  ", taken.ToArray()));
            // all of it undone
            if (!had) ZoneSystem.instance.RemoveGlobalKey(RanPrice.GaveKey);
            if (!hadTable) ZoneSystem.instance.RemoveGlobalKey(RanPrice.TableKey);
            string[] bases = { RanPrice.RoseBase, RanPrice.MournerBase, RanPrice.BrotherBase };
            for (int i = 0; i < bases.Length; i++) { if (seenWas[i]) RanPrice.See(player, bases[i]); else RanPrice.Unsee(player, bases[i]); }
            RanPrice.ForgetChoice();
            BrimShip.devPhase = -1f;
            RanPrice.WritePage(player);
            Traverse.Create(player).Field("m_debugFly").SetValue(false);
            player.TeleportTo(start, startTurn, true);
            yield return Wait(15f);
            if (Game.instance != null) Traverse.Create(Game.instance).Method("SavePlayerProfile", new object[] { false }).GetValue();
            Note("undone: given " + Story.Key(RanPrice.GaveKey) + "; the character back at " + player.transform.position.ToString("F0") + " and saved");
        }

        // (only "texts") The compendium as it lists our pages: its folders shut, then each opened in turn.
        static IEnumerator Texts(string dir)
        {
            if (InventoryGui.instance == null) { Note("no inventory"); yield break; }
            InventoryGui.instance.Show(null);
            yield return Wait(1.5f);
            Traverse.Create(InventoryGui.instance).Method("OnOpenTexts").GetValue();
            yield return Wait(1.5f);
            TextsDialog dialog = InventoryGui.instance.m_textsDialog;
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "texts_0_folders.png"));
            yield return Wait(1f);
            // (ImmersiveTrader's own window, if it's the one shown: each folder clicked there, opened, then closed)
            for (int n = 0; n < 3; n++)
            {
                if (!CompendiumFolders.ItClick(n)) { Note("ImmersiveTrader's window: no folder " + n); continue; }
                yield return Wait(1.5f);
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, "texts_it_" + n + "_opened.png"));
                Note("ImmersiveTrader's window: folder " + n + " clicked");
                yield return Wait(1f);
                CompendiumFolders.ItClick(n);
                yield return Wait(1f);
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, "texts_it_" + n + "_closed.png"));
                yield return Wait(0.8f);
            }
            for (int n = 0; n < 3 && dialog != null; n++)
            {
                List<TextsDialog.TextInfo> texts = Traverse.Create(dialog).Field("m_texts").GetValue<List<TextsDialog.TextInfo>>();
                TextsDialog.TextInfo folder = null;
                int seen = 0;
                if (texts != null)
                    foreach (TextsDialog.TextInfo t in texts)
                        if (t.m_topic.Contains("Islands of Valheim") && seen++ == n) { folder = t; break; }
                if (folder == null) break;
                Traverse.Create(dialog).Method("OnSelectText", new[] { typeof(TextsDialog.TextInfo) }).GetValue(folder);
                yield return Wait(1.5f);
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, "texts_" + (n + 1) + "_opened.png"));
                Note("opened folder " + n + ": " + (texts != null ? texts.Count : 0) + " entries before");
                yield return Wait(1f);
            }
            InventoryGui.instance.Hide();
        }

        static IEnumerator ShootAt(string dir, Camera cam, string name, Vector3 from, Vector3 at, List<string> taken)
        {
            if (cam == null) yield break;
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
            yield return Wait(1.5f);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
            yield return Wait(0.8f);
            taken.Add(name);
        }

        // The hall's scene left unseen for this character, and that saved (the tour's character is the user's own
        // test one: 2.1.69's tour left it marked seen, and the user never saw the scene play, only its people's
        // one line each).
        static void Unseen(Player player)
        {
            if (player == null || ZNet.instance == null) return;
            RanPrice.RemoveSeen(player, AegirScene.SeenBase + ZNet.instance.GetWorldUID());
            // (and left out on the path where you come down, not inside the hall's door where the scene put it: the
            // character logs in again where it was, and 2.1.72's next tour found it inside, the scene playing at once)
            Transform floor = AegirHallHere.AnyFloor();
            if (floor != null)
            {
                Vector3 path = floor.TransformPoint(IsletBuilder.AegirArrival);
                player.transform.position = path;
                Rigidbody body = player.GetComponent<Rigidbody>();
                if (body != null) { body.position = path; body.velocity = Vector3.zero; }
            }
            if (Game.instance != null) Traverse.Create(Game.instance).Method("SavePlayerProfile", new object[] { false }).GetValue();
            Note("the hall's scene left unseen for " + player.GetPlayerName());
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

        // Every piece the hammer builds: its prefab's name, what it's called, its category, its drawn size and how
        // many snap points it has (what there is to build a hall from, from the game itself).
        static void Pieces(string dir)
        {
            List<string> lines = new List<string>();
            GameObject hammer = ObjectDB.instance != null ? ObjectDB.instance.GetItemPrefab("Hammer") : null;
            ItemDrop drop = hammer != null ? hammer.GetComponent<ItemDrop>() : null;
            PieceTable table = drop != null ? drop.m_itemData.m_shared.m_buildPieces : null;
            if (table == null) { Note("no hammer's table"); return; }
            foreach (GameObject prefab in table.m_pieces)
            {
                if (prefab == null) continue;
                Piece piece = prefab.GetComponent<Piece>();
                Bounds b = new Bounds();
                bool any = false;
                foreach (MeshFilter f in prefab.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (f.sharedMesh == null) continue;
                    Bounds m = f.sharedMesh.bounds;
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 c = m.center + Vector3.Scale(m.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                        Vector3 p = prefab.transform.InverseTransformPoint(f.transform.TransformPoint(c));
                        if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                    }
                }
                int snaps = 0;
                foreach (Transform t in prefab.GetComponentsInChildren<Transform>(true)) if (t.CompareTag("snappoint")) snaps++;
                lines.Add(prefab.name + "\t" + (piece != null ? Localization.instance.Localize(piece.m_name) : "") + "\t" + (piece != null ? piece.m_category.ToString() : "") +
                    "\t" + b.size.ToString("F2") + "\t" + b.center.ToString("F2") + "\tsnaps " + snaps);
            }
            File.WriteAllLines(Path.Combine(dir, "pieces.txt"), lines.ToArray());
            Note(lines.Count + " pieces written");
        }

        // How wide the names under the status icons come to in the game's own label, and the room there is (the names, one a
        // line, in config\IoV_names.txt).
        static IEnumerator NameWidths(System.Action<string> note)
        {
            yield return new WaitForSeconds(5f);
            RectTransform made = Object.Instantiate(Hud.instance.m_statusEffectTemplate, Hud.instance.m_statusEffectListRoot);
            made.gameObject.SetActive(true);
            Transform label = made.Find("Name");
            TMPro.TMP_Text text = label != null ? label.GetComponent<TMPro.TMP_Text>() : null;
            if (text == null) { note("no label"); yield break; }
            yield return null;
            Vector4 edge = text.margin; // (a label may write past its own edges)
            float room = text.rectTransform.rect.width - edge.x - edge.z;
            note("margins " + edge + ", height " + text.rectTransform.rect.height);
            note("the label: " + room.ToString("F0") + " wide, letters " + text.fontSize + (text.enableAutoSizing ? " (or down to " + text.fontSizeMin + ")" : "") + ", wraps " + text.textWrappingMode + ", too long: " + text.overflowMode);
            foreach (string line in System.IO.File.ReadAllLines(System.IO.Path.Combine(BepInEx.Paths.ConfigPath, "IoV_names.txt")))
            {
                if (line.Trim() == "") continue;
                float wide = text.GetPreferredValues(line.Trim(), 10000f, 100f).x;
                note((wide > room ? "CUT  " : "fits ") + wide.ToString("F0") + "  " + line.Trim());
            }
            // and as they look there, all of them, in rows over the middle of the screen
            made.gameObject.SetActive(false);
            string[] all = System.IO.File.ReadAllLines(System.IO.Path.Combine(BepInEx.Paths.ConfigPath, "IoV_names.txt"));
            for (int k = 0; k < all.Length; k++)
            {
                RectTransform one = Object.Instantiate(Hud.instance.m_statusEffectTemplate, Hud.instance.m_rootObject.transform);
                one.gameObject.SetActive(true);
                one.anchorMin = one.anchorMax = new Vector2(0.5f, 0.5f);
                one.anchoredPosition = new Vector2((k % 8 - 3.5f) * 170f, 330f - k / 8 * 85f);
                one.Find("Name").GetComponent<TMPro.TMP_Text>().text = all[k].Trim();
                Transform time = one.Find("TimeText");
                if (time != null) time.gameObject.SetActive(false);
            }
            yield return new WaitForSeconds(1f);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(BepInEx.Paths.ConfigPath, "IoV_names.png"));
            yield return new WaitForSeconds(2f);
            Object.Destroy(made.gameObject);
        }
        internal static void Quit()
        {
            if (notes != null) { notes.Flush(); notes.Close(); notes = null; }
            Application.Quit();
        }
    }
}
#endif
