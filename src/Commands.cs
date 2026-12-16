using System.Collections.Generic;
using System.Globalization;
using HarmonyLib;
using UnityEngine;

namespace IslandsOfValheim
{
    // iov_info lists how many islets of each tier the world has and the closest ones; iov_goto (cheat)
    // teleports to the closest islet nobody has been to yet, optionally of one tier.
    [HarmonyPatch(typeof(Terminal), "InitTerminal")]
    static class Commands
    {
        static void Postfix()
        {
            new Terminal.ConsoleCommand("iov_info",
                "- IslandsOfValheim: show how many islets of each tier this world has and where the closest ones are",
                args =>
                {
                    if (!OnServer(args.Context)) return;
                    Vector3 from = Player.m_localPlayer != null ? Player.m_localPlayer.transform.position : Vector3.zero;
                    List<ZoneSystem.LocationInstance> islets = Islets(null);
                    if (islets.Count == 0)
                    {
                        args.Context.AddString("This world has no islets. An existing world only gets them after `genloc` (devcommands), and only in ocean nobody has visited yet.");
                        return;
                    }
                    Dictionary<IsletTier, int[]> tally = SeaBoons.Tally(); // (the beacons: one look over the world)
                    foreach (IsletTier tier in IsletTier.All)
                    {
                        int count = 0, placed = 0;
                        foreach (ZoneSystem.LocationInstance instance in islets)
                            if (Is(instance, tier)) { count++; if (instance.m_placed) placed++; }
                        string where = tier.Side == IsletTier.Half.North ? ", north half" : tier.Side == IsletTier.Half.South ? ", south half" : "";
                        int[] beacons = tally[tier];
                        args.Context.AddString(tier.Name + ": " + count + " islets (" + placed + " already generated" + where + "); beacons burning " +
                            beacons[0] + " of the " + SeaBoons.Needed(tier, beacons[1]) + " its waters need" + (SeaBoons.IsKept(tier) ? ": kept" : ""));
                    }
                    if (WorldSize.Scale != 1f)
                        args.Context.AddString("World radius " + WorldSize.Radius.ToString("0", CultureInfo.InvariantCulture) + " m (Expand World Size): the tier rings are " +
                            WorldSize.Scale.ToString("0.##", CultureInfo.InvariantCulture) + " times as far out as in vanilla.");
                    islets.Sort((a, b) => Distance(a, from).CompareTo(Distance(b, from)));
                    args.Context.AddString("Closest:");
                    for (int i = 0; i < islets.Count && i < 5; i++)
                    {
                        Vector3 p = islets[i].m_position;
                        args.Context.AddString("  " + TierName(islets[i]) + ", " + Distance(islets[i], from).ToString("0", CultureInfo.InvariantCulture) + " m away at (" +
                            p.x.ToString("0", CultureInfo.InvariantCulture) + ", " + p.z.ToString("0", CultureInfo.InvariantCulture) + ")" +
                            (islets[i].m_placed ? ", generated" : ""));
                    }
                    List<ZoneSystem.LocationInstance> harbours = Harbours();
                    if (harbours.Count > 0)
                    {
                        ZoneSystem.LocationInstance harbour = harbours[0];
                        foreach (ZoneSystem.LocationInstance instance in harbours) if (instance.m_placed) harbour = instance;
                        args.Context.AddString("Sea trader: " + (harbour.m_placed ? "his harbour is at (" + harbour.m_position.x.ToString("0", CultureInfo.InvariantCulture) + ", " +
                            harbour.m_position.z.ToString("0", CultureInfo.InvariantCulture) + ")" : harbours.Count + " possible harbours, nobody has found one yet"));
                    }
                    args.Context.AddString("Teleport to the closest new one: iov_goto [tier] (needs devcommands)");
                });

            new Terminal.ConsoleCommand("iov_placeislets",
                "- IslandsOfValheim: adds the islets this world is missing now (host or single player, needs devcommands); it also runs once per world on its own",
                args =>
                {
                    if (!OnServer(args.Context)) return;
                    args.Context.AddString("Looking for missing islets... (the result shows here and in the log)");
                    ExistingWorlds.RunNow(args.Context);
                }, true);

#if IOV_DEV
            new Terminal.ConsoleCommand("iov_t2",
                "[found|free|reset] [ketill|sigrun|ormr|grimr|all] - IslandsOfValheim (development): the captains' task: mark a captain's deed done on his islet (found), free him at the table (free), or undo it all (reset)",
                args =>
                {
                    string what = args.Length > 1 ? args[1].ToLowerInvariant() : "";
                    string who = args.Length > 2 ? args[2].ToLowerInvariant() : "all";
                    if (what != "found" && what != "free" && what != "reset") { args.Context.AddString("iov_t2 found|free|reset ketill|sigrun|ormr|grimr|all"); return; }
                    TaleCaptains.Dev(what, who, args.Context);
                }, true);

            new Terminal.ConsoleCommand("iov_p3",
                "[call|reset|state|hermod|echo1|echo2|kolga|pool|hall|weather [usual|murk|clear|glow|lit|auto]|looks] - IslandsOfValheim (development): Rán's price: Kólga calls the next moment you're under way on the open sea (call), undo it all (reset), what's set (state), Hermóðr still to meet (hermod), an echo due at its place (echo1, echo2), Kólga's fight now at sea (kolga), her whirlpool ahead of you (pool), straight down to Ægir's hall (hall), its weather held or let turn (weather), or Kólga's hairs side by side (looks)",
                args =>
                {
                    string what = args.Length > 1 ? args[1].ToLowerInvariant() : "";
                    if (what == "weather") { AegirHallWeather.Hold(args.Length > 2 ? args[2].ToLowerInvariant() : "", args.Context); return; }
                    RanPrice.Dev(what, args.Context);
                }, true);

            new Terminal.ConsoleCommand("iov_t3",
                "[start|reset|done|map|boat] - IslandsOfValheim (development): Rán's net: bring Hafgufa now (start, at the graveyard), undo it all (reset), tear the net (done), get Sævar's chart (map), or a longship in front of you (boat)",
                args => RanNet.Dev(args.Length > 1 ? args[1].ToLowerInvariant() : "", args.Context), true);

            new Terminal.ConsoleCommand("iov_t4",
                "[stage 0-2|reset|place|map] - IslandsOfValheim (development): the Brim village: show it ruined, cleared or rebuilt (stage), undo it all and take away the house's pieces (reset), place it by the harbour now (place), or get Sævar's chart (map)",
                args => SpiritsIslet.Dev(args.Length > 1 ? args[1].ToLowerInvariant() : "", args.Length > 2 ? args[2] : "", args.Context), true);

            new Terminal.ConsoleCommand("iov_duel",
                "[start|stop|round 1-3|reset] - IslandsOfValheim (development): the einherjar's duels in Valhalla's ring: start (or from a given round), stop, or reset (as if never won)",
                args =>
                {
                    string what = args.Length > 1 ? args[1].ToLowerInvariant() : "";
                    ValhallaDuel duel = ValhallaDuel.Current;
                    if (what == "reset") { if (ZoneSystem.instance != null) ZoneSystem.instance.RemoveGlobalKey(ValhallaDuel.WonKey); args.Context.AddString("The duels are not won yet."); return; }
                    if (duel == null) { args.Context.AddString("Not in Valhalla."); return; }
                    if (what == "stop") { duel.Stop(); args.Context.AddString("Duel stopped."); return; }
                    int from = 1;
                    if (what == "round" && args.Length > 2) int.TryParse(args[2], out from);
                    if (what == "start" || what == "round") { duel.Begin(from); args.Context.AddString("Duel from round " + Mathf.Clamp(from, 1, 3) + ": into the ring!"); return; }
                    args.Context.AddString("iov_duel start | stop | round 1-3 | reset");
                }, true);

            new Terminal.ConsoleCommand("iov_t5",
                "[duel|done|reset] - IslandsOfValheim (development): Hafdís: her bout in the ring now (duel, as if asked at the rock's edge), the tale's end at once (done: the Brim Folk home), or undo it all (reset: not yet yielded, not yet met, the tale not done, Odin back on his high seat)",
                args =>
                {
                    string what = args.Length > 1 ? args[1].ToLowerInvariant() : "";
                    if (what == "reset")
                    {
                        if (ZoneSystem.instance != null) { ZoneSystem.instance.RemoveGlobalKey(ValhallaDuel.HafdisWonKey); ZoneSystem.instance.RemoveGlobalKey(ValhallaPeople.DoneKey); }
                        Player me = Player.m_localPlayer;
                        System.Reflection.FieldInfo field = HarmonyLib.AccessTools.Field(typeof(Player), "m_shownTutorials");
                        System.Collections.Generic.HashSet<string> seen = me != null && field != null ? field.GetValue(me) as System.Collections.Generic.HashSet<string> : null;
                        if (seen != null) { seen.Remove(ValhallaSpeaker.HafdisMetKey); seen.Remove(ValhallaSpeaker.OdinSpokeKey); seen.Remove(BrimSouls.ArrivedKey); seen.Remove(OdinBlessing.Key); }
                        if (ValhallaDuel.Current != null) ValhallaDuel.Current.Stop();
                        if (ValhallaPeople.Current != null) ValhallaPeople.Current.Remake();
                        args.Context.AddString("Hafdís: not yet met, not yet yielded.");
                        return;
                    }
                    if (what == "duel")
                    {
                        if (ValhallaDuel.Current == null) { args.Context.AddString("Not in Valhalla."); return; }
                        ValhallaDuel.Current.BeginHafdis();
                        if (ValhallaPeople.Current != null) ValhallaPeople.Current.HafdisAway(true);
                        args.Context.AddString("Hafdís waits in the ring.");
                        return;
                    }
                    if (what == "done")
                    {
                        // the tale's end at once (as if she had yielded and gone): Odin to his hall, the Brim Folk home
                        Story.Set(ValhallaDuel.HafdisWonKey);
                        Story.Set(ValhallaPeople.DoneKey);
                        if (ValhallaPeople.Current != null) ValhallaPeople.Current.Remake();
                        args.Context.AddString("The tale is done: the Brim Folk are home (the village, the harbour), Odin in his hall.");
                        return;
                    }
                    args.Context.AddString("iov_t5 duel | done | reset");
                }, true);

            new Terminal.ConsoleCommand("iov_gifts",
                "[ready|oath|debt] - IslandsOfValheim (development): the Valhalla tale's rewards: ready gives both back for today; oath brings Starkaðr to your side now; debt breaks the ship you're on to a fifth of her hull (the drowned come if Rán's net is torn)",
                args =>
                {
                    string what = args.Length > 1 ? args[1].ToLowerInvariant() : "";
                    Player me = Player.m_localPlayer;
                    if (me == null || ValhallaGifts.Instance == null) return;
                    if (what == "ready")
                    {
                        ValhallaGifts.Ready(me);
                        DwarfWork.Ready(me);
                        BrokkrGoods.Ready(me); // (the Einherjar's rise again)
                        System.Reflection.FieldInfo shown = HarmonyLib.AccessTools.Field(typeof(Player), "m_shownTutorials");
                        System.Collections.Generic.HashSet<string> told = shown != null ? shown.GetValue(me) as System.Collections.Generic.HashSet<string> : null;
                        if (told != null) { told.Remove(ValhallaGifts.OathTold); told.Remove(ValhallaGifts.DebtTold); }
                        args.Context.AddString("Both rewards ready again today (and told again).");
                        return;
                    }
                    if (what == "oath")
                    {
                        ValhallaGifts.Instance.StartCoroutine(ValhallaGifts.Instance.Comes(me, ValhallaGifts.Foe(me, me.transform.position, 25f)));
                        args.Context.AddString("Starkaðr comes.");
                        return;
                    }
                    if (what == "debt")
                    {
                        Ship ship = Ship.GetLocalShip();
                        ZNetView nview = ship != null ? ship.GetComponent<ZNetView>() : null;
                        WearNTear hull = ship != null ? ship.GetComponent<WearNTear>() : null;
                        if (nview == null || hull == null || !nview.IsValid()) { args.Context.AddString("Not on a ship."); return; }
                        nview.ClaimOwnership();
                        nview.GetZDO().Set(ZDOVars.s_health, hull.m_health * 0.2f);
                        nview.InvokeRPC(ZNetView.Everybody, "RPC_HealthChanged", hull.m_health * 0.2f);
                        args.Context.AddString("The ship is breaking up (a fifth of her hull)." + (RanNet.Done ? "" : " Rán's net isn't torn: nobody comes."));
                        return;
                    }
                    args.Context.AddString("iov_gifts ready | oath | debt");
                }, true);

            new Terminal.ConsoleCommand("iov_call",
                "[now|reset] - IslandsOfValheim (development): now: Odin's call comes at once (the gate wakes, Hugin comes, the light stands over the harbour), tale or not; reset: as if Sævar's tale had just ended",
                args =>
                {
                    string what = args.Length > 1 ? args[1].ToLowerInvariant() : "";
                    if (what == "now") { ValhallaCall.devNow = true; args.Context.AddString("Odin's call comes now: watch for Hugin, and the light over the harbour."); }
                    else if (what == "reset") { ValhallaCall.Reset(); args.Context.AddString("Reset: the gate is dark, nobody has been welcomed in Valhalla; the call comes the morning after the tale's end is next seen."); }
                    else args.Context.AddString("iov_call now | reset");
                }, true);

            new Terminal.ConsoleCommand("iov_music",
                "[list|stop|name] - IslandsOfValheim (development): the game's music: list writes every piece (its clips, looped or not) to the log; a name plays that piece; stop stops it",
                args =>
                {
                    MusicMan music = MusicMan.instance;
                    if (music == null) return;
                    string what = args.Length > 1 ? args[1] : "list";
                    if (what.ToLowerInvariant() == "list")
                    {
                        int count = 0;
                        foreach (MusicMan.NamedMusic m in music.m_music)
                        {
                            if (m == null) continue;
                            List<string> clips = new List<string>();
                            if (m.m_clips != null) foreach (AudioClip c in m.m_clips) if (c != null) clips.Add(c.name + " " + c.length.ToString("F0") + "s");
                            Plugin.Log.LogInfo("iov_music: " + m.m_name + (m.m_loop ? " (loop)" : "") + (m.m_ambientMusic ? " (ambient)" : "") +
                                " vol " + m.m_volume.ToString("F2") + ": " + string.Join(", ", clips.ToArray()));
                            count++;
                        }
                        args.Context.AddString(count + " pieces of music written to the log (iov_music <name> plays one)");
                    }
                    else if (what.ToLowerInvariant() == "stop")
                    {
                        AccessTools.Method(typeof(MusicMan), "StopMusic").Invoke(music, null);
                        args.Context.AddString("Music stopped.");
                    }
                    else
                    {
                        AccessTools.Method(typeof(MusicMan), "TriggerMusic").Invoke(music, new object[] { what });
                        args.Context.AddString("Playing " + what + " (if the game has it: iov_music list).");
                    }
                }, true);

            new Terminal.ConsoleCommand("iov_sfx",
                "[word] | play <name> - IslandsOfValheim (development): the game's sound effects: writes those whose name has the word to the log; play plays one where you stand",
                args =>
                {
                    if (ZNetScene.instance == null) return;
                    if (args.Length > 2 && args[1].ToLowerInvariant() == "play")
                    {
                        GameObject sound = ZNetScene.instance.GetPrefab(args[2]);
                        if (sound == null || Player.m_localPlayer == null) { args.Context.AddString("No sound " + args[2] + "."); return; }
                        Object.Instantiate(sound, Player.m_localPlayer.transform.position + Vector3.up, Quaternion.identity);
                        args.Context.AddString("Playing " + args[2] + ".");
                        return;
                    }
                    string word = args.Length > 1 ? args[1].ToLowerInvariant() : "";
                    List<string> names = new List<string>();
                    foreach (GameObject prefab in ZNetScene.instance.m_prefabs)
                    {
                        if (prefab == null) continue;
                        string n = prefab.name.ToLowerInvariant();
                        if ((n.StartsWith("sfx_") || n.StartsWith("amb_")) && n.Contains(word)) names.Add(prefab.name);
                    }
                    names.Sort();
                    foreach (string n in names) Plugin.Log.LogInfo("iov_sfx: " + n);
                    args.Context.AddString(names.Count + " sounds written to the log (iov_sfx play <name> plays one)");
                }, true);

            new Terminal.ConsoleCommand("iov_gate",
                "[open|close|here] - IslandsOfValheim (development): wakes the stone gate at Sævar's harbour (as Odin's call will), or lets it go dark again; here: moves it to where you stand, its front the way you look",
                args =>
                {
                    if (ZoneSystem.instance == null) return;
                    string what = args.Length > 1 ? args[1].ToLowerInvariant() : "";
                    if (what == "here") { ValhallaGate.MoveHere(args.Context); return; }
                    if (what == "open") ZoneSystem.instance.SetGlobalKey(ValhallaGate.OpenKey);
                    else if (what == "close") ZoneSystem.instance.RemoveGlobalKey(ValhallaGate.OpenKey);
                    else { args.Context.AddString("iov_gate open | close | here"); return; }
                    args.Context.AddString("The harbour's gate " + (what == "open" ? "wakes: step through it to Valhalla." : "goes dark."));
                }, true);

            new Terminal.ConsoleCommand("iov_tree",
                "- IslandsOfValheim (development): where the World-tree's branches in the sky are, over where you stand",
                args =>
                {
                    if (Player.m_localPlayer == null) return;
                    foreach (string line in ValhallaSky.MeasureTree(Player.m_localPlayer.transform.position, 400f))
                    {
                        args.Context.AddString(line);
                        Plugin.Log.LogInfo("iov_tree: " + line);
                    }
                }, true);

            new Terminal.ConsoleCommand("iov_sky",
                "[dusk|sunset|night|dawn|day|auto] [clear|haze|auto] - IslandsOfValheim (development): holds Valhalla's sky at a time and weather to look at; auto lets its day run again",
                args =>
                {
                    float time = ValhallaWeather.heldTime;
                    string weather = ValhallaWeather.heldWeather;
                    for (int i = 1; i < args.Length; i++)
                        switch (args[i].ToLowerInvariant())
                        {
                            case "dusk": time = 0.70f; break;
                            case "sunset": time = 0.76f; break;
                            case "night": time = 0.97f; break;
                            case "dawn": time = 0.27f; break;
                            case "day": time = 0.5f; break;
                            case "clear": weather = ValhallaWeather.Name; break;
                            case "haze": weather = ValhallaWeather.Hazy; break;
                            case "auto": time = -1f; weather = null; break;
                        }
                    ValhallaWeather.heldTime = time;
                    ValhallaWeather.heldWeather = weather;
                    float now;
                    string w, part;
                    ValhallaWeather.Now(out now, out w, out part);
                    args.Context.AddString("Valhalla's sky: " + part + " (" + now.ToString("F2") + "), " + (w == ValhallaWeather.Hazy ? "haze" : "clear") + " (it shows while you're there)");
                }, true);

            new Terminal.ConsoleCommand("iov_people",
                "[before|after|auto] [crowd N] - IslandsOfValheim (development): Valhalla's people made again; before/after the tale's end (Bragi or Odin on the hall's throne); crowd N: so many more standing west of the way, to see what they cost",
                args =>
                {
                    for (int i = 1; i < args.Length; i++)
                    {
                        string a = args[i].ToLowerInvariant();
                        int crowd;
                        if (a == "before") ValhallaPeople.devAfter = 0;
                        else if (a == "after") ValhallaPeople.devAfter = 1;
                        else if (a == "auto") { ValhallaPeople.devAfter = -1; ValhallaPeople.devCrowd = 0; }
                        else if (a == "crowd" && i + 1 < args.Length && int.TryParse(args[i + 1], out crowd)) { ValhallaPeople.devCrowd = Mathf.Clamp(crowd, 0, 200); i++; }
                    }
                    if (ValhallaPeople.Current == null) { args.Context.AddString("Valhalla isn't loaded here."); return; }
                    ValhallaPeople.Current.Remake();
                    args.Context.AddString("Valhalla's people made again: " + (ValhallaPeople.devAfter == 1 ? "after" : ValhallaPeople.devAfter == 0 ? "before" : "as the world is") +
                        ", " + ValhallaPeople.devCrowd + " more standing west of the way. Press F2 for the frame rate.");
                }, true);

            new Terminal.ConsoleCommand("iov_perf",
                "- IslandsOfValheim (development): what costs the frame rate where you stand: counts what's drawn and lit, then switches each kind off for a few seconds and measures (about 40 s; stand still)",
                args => ValhallaPerf.Run(args.Context), true);

            new Terminal.ConsoleCommand("iov_spirits",
                "- IslandsOfValheim (development): a standing ghost, a seated one and a solid one around you, to see the spirits",
                args => SpiritHuman.SpawnTest(args.Context), true);

            new Terminal.ConsoleCommand("iov_float",
                "[metres] - IslandsOfValheim (development): what stands in the air around you (within 25 m, or as given), written to the console and the log",
                args =>
                {
                    float within = 25f;
                    if (args.Length > 1) float.TryParse(args[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out within);
                    FloatCheck.Run(args.Context, Mathf.Clamp(within, 2f, 80f));
                }, true);

            new Terminal.ConsoleCommand("iov_statues",
                "[clear] - IslandsOfValheim (development): the game's statues, totems and idols in a row in front of you, numbered, to choose the captain's statue from; clear takes them away",
                args => IsletBuilder.StatueTest(args.Context, args.Length > 1 && args[1].ToLowerInvariant() == "clear"), true);
#endif

            new Terminal.ConsoleCommand("iov_light",
                "- IslandsOfValheim: shows the light from the end of Sævar's tale a few metres in front of you (needs devcommands)",
                args =>
                {
                    if (Player.m_localPlayer == null) return;
                    LightBeam.Over(Player.m_localPlayer.transform.position + Player.m_localPlayer.transform.forward * 5f, 15f);
                }, true);

            new Terminal.ConsoleCommand("iov_goto",
                "[tier] - IslandsOfValheim: teleport to the closest islet that hasn't been generated yet (of that tier: " + TierNames(", ") + "), or to the sea trader's harbour (trader)",
                args =>
                {
                    if (!OnServer(args.Context) || Player.m_localPlayer == null) return;
                    IsletTier wanted = null;
                    if (args.Length > 1 && string.Equals(args[1], "trader", System.StringComparison.OrdinalIgnoreCase))
                    {
                        GotoHarbour(args.Context);
                        return;
                    }
#if IOV_DEV
                    if (args.Length > 1 && string.Equals(args[1], "terraintest", System.StringComparison.OrdinalIgnoreCase))
                    {
                        TerrainIsletTest.Goto(args.Context); // research prototype
                        return;
                    }
                    // Design work (development build only): a design's bare islet (ground, rocks, dungeon), unturned, to lay out its
                    // draft on with the dev tool (iov_goto draft_meadows_2).
                    foreach (IsletBuilder.LargeKind kind in IsletBuilder.LargeKinds)
                        if (args.Length > 1 && string.Equals(args[1], "draft_" + LargeArg(kind).Substring(6), System.StringComparison.OrdinalIgnoreCase))
                        {
                            TerrainIsletTest.Goto(args.Context, kind.BaseName, kind.Height, 140f, Mathf.Max(900f, kind.Tier.MinDistance), 0f);
                            return;
                        }
                    // Work in progress: the arena without its summit, unturned, to lay out the summit's draft on;
                    // you come out over the summit.
                    if (args.Length > 1 && string.Equals(args[1], "draft_arena", System.StringComparison.OrdinalIgnoreCase))
                    {
                        Vector4 summit = IsletBuilder.ArenaHollows[3];
                        TerrainIsletTest.Goto(args.Context, IsletBuilder.ArenaBase, summit.w, 75f, 900f, 0f, summit.x, summit.y);
                        return;
                    }
                    // Work in progress: Valhalla's bare rock, high over the sea, to lay out its draft on.
                    if (args.Length > 1 && string.Equals(args[1], "draft_valhalla", System.StringComparison.OrdinalIgnoreCase))
                    {
                        // you come out where Odin's light will set you down, at the foot of the way
                        TerrainIsletTest.Goto(args.Context, IsletBuilder.ValhallaBase, IsletBuilder.SkyHeight + 1f, 150f, 900f, 0f,
                            IsletBuilder.ValhallaArrival.x, IsletBuilder.ValhallaArrival.z);
                        return;
                    }
                    // Work in progress: the lighthouse on a Meadows islet of its own; you come out before its door.
                    if (args.Length > 1 && string.Equals(args[1], "lighthouse_meadows", System.StringComparison.OrdinalIgnoreCase))
                    {
                        TerrainIsletTest.Goto(args.Context, IsletBuilder.LighthouseTestName, IsletBuilder.SmallPlateau, 50f, 300f, 0f, 0f, 6f);
                        return;
                    }
                    // Work in progress: one small islet design on its own, unturned (iov_goto small_meadows_2).
                    foreach (IsletTier tier in IsletTier.All)
                        for (int n = 1; n <= 9; n++)
                            if (args.Length > 1 && string.Equals(args[1], SmallArg(tier, n), System.StringComparison.OrdinalIgnoreCase))
                            {
                                TerrainIsletTest.Goto(args.Context, IsletBuilder.SmallTestName(tier, n), IsletBuilder.SmallPlateau, 50f, 300f, 0f);
                                return;
                            }
#endif
                    string story = args.Length > 1 ? StoryLocation(args[1]) : null;
                    if (story != null)
                    {
                        GotoUnique(args.Context, story, "Sævar's tale");
                        return;
                    }
                    if (args.Length > 1)
                    {
                        foreach (IsletTier tier in IsletTier.All)
                            if (string.Equals(tier.Name, args[1], System.StringComparison.OrdinalIgnoreCase)) wanted = tier;
                        if (wanted == null)
                        {
                            args.Context.AddString("Unknown tier " + args[1] + ". Use one of: " + TierNames(", ") + ".");
                            return;
                        }
                    }
                    Vector3 from = Player.m_localPlayer.transform.position;
                    bool found = false;
                    ZoneSystem.LocationInstance best = new ZoneSystem.LocationInstance();
                    foreach (ZoneSystem.LocationInstance instance in Islets(wanted))
                    {
                        if (instance.m_placed) continue;
                        if (!found || Distance(instance, from) < Distance(best, from)) best = instance;
                        found = true;
                    }
                    if (!found)
                    {
                        args.Context.AddString("No islet left that hasn't been generated yet.");
                        return;
                    }
                    Vector3 target = new Vector3(best.m_position.x, ZoneSystem.instance.m_waterLevel + IsletBuilder.SmallPlateau + 3f, best.m_position.z);
                    Player.m_localPlayer.TeleportTo(target, Player.m_localPlayer.transform.rotation, true);
                    args.Context.AddString("Teleporting " + Distance(best, from).ToString("0", CultureInfo.InvariantCulture) + " m to a new " + TierName(best) + " islet.");
                }, true, optionsFetcher: () =>
                {
                    List<string> names = new List<string>();
                    foreach (IsletTier tier in IsletTier.All) names.Add(tier.Name);
                    names.Add("trader");
                    for (int i = 1; i <= Story.Islets.Length; i++) names.Add("story" + i);
                    names.Add("graveyard");
                    names.Add("village");
                    foreach (IsletBuilder.LargeKind kind in IsletBuilder.LargeKinds) names.Add(LargeArg(kind));
#if IOV_DEV
                    foreach (IsletBuilder.LargeKind kind in IsletBuilder.LargeKinds) names.Add("draft_" + LargeArg(kind).Substring(6));
                    names.Add("draft_arena");
                    names.Add("draft_valhalla");
                    names.Add("lighthouse_meadows");
                    foreach (IsletTier tier in IsletTier.All)
                        for (int n = 1; n <= 3; n++) names.Add(SmallArg(tier, n));
#endif
                    return names;
                });
        }

        static string SmallArg(IsletTier tier, int design)
        {
            return "small_" + tier.Name.ToLowerInvariant() + "_" + design;
        }

        // The sea trader's harbour: the one that was generated, or else the closest of the candidates (going
        // there generates it, and the others vanish).
        static string StoryLocation(string arg)
        {
            for (int i = 1; i <= Story.Islets.Length; i++)
                if (string.Equals(arg, "story" + i, System.StringComparison.OrdinalIgnoreCase)) return Story.Islets[i - 1];
            if (string.Equals(arg, "graveyard", System.StringComparison.OrdinalIgnoreCase)) return RanNet.Graveyard;
            if (string.Equals(arg, "village", System.StringComparison.OrdinalIgnoreCase)) return IsletBuilder.SpiritsName;
            foreach (IsletBuilder.LargeKind kind in IsletBuilder.LargeKinds)
                if (string.Equals(arg, LargeArg(kind), System.StringComparison.OrdinalIgnoreCase)) return kind.LandName;
            return null;
        }

        // large_meadows for a land's first design, large_meadows_2 for its second...
        static string LargeArg(IsletBuilder.LargeKind kind)
        {
            return "large_" + kind.Tier.Name.ToLowerInvariant() + (kind.Design > 1 ? "_" + kind.Design : "");
        }

        static void GotoHarbour(Terminal context)
        {
            GotoUnique(context, IsletBuilder.HarbourName, "the sea trader's harbour");
        }

        // A unique location: the one that was generated, or else the closest of its candidates.
        static void GotoUnique(Terminal context, string location, string what)
        {
            List<ZoneSystem.LocationInstance> harbours = Unique(location);
            if (harbours.Count == 0)
            {
                context.AddString("This world has no " + what + " location (a new world, or genloc, places one; SeaTraderIslets 0 turns it off).");
                return;
            }
            Vector3 from = Player.m_localPlayer.transform.position;
            harbours.Sort((a, b) => Distance(a, from).CompareTo(Distance(b, from)));
            ZoneSystem.LocationInstance best = harbours[0];
            foreach (ZoneSystem.LocationInstance instance in harbours) if (instance.m_placed) best = instance;
            IsletBuilder.LargeKind large = IsletBuilder.LargeKindOf(location);
            float plateau = large != null ? large.Height : IsletBuilder.SmallPlateau;
            Vector3 target = new Vector3(best.m_position.x, ZoneSystem.instance.m_waterLevel + plateau + 3f, best.m_position.z);
            // The final arena's middle is up on its crag's rim.
            if (best.m_location != null && best.m_location.m_prefabName == Story.Arena)
                target.y = ZoneSystem.instance.m_waterLevel + IsletBuilder.ArenaTop + 3f;
            // The sunken fleet is open water: you come down outside it, in the sea (iov_t3 boat for a ship).
            // The Brim village's square, by its altar.
            if (location == IsletBuilder.SpiritsName)
                target.y = ZoneSystem.instance.m_waterLevel + IsletBuilder.SpiritsHeight + 3f;
            if (location == RanNet.Graveyard)
                target = new Vector3(best.m_position.x + RanNet.Area * 0.6f, ZoneSystem.instance.m_waterLevel + 2f, best.m_position.z);
            Player.m_localPlayer.TeleportTo(target, Player.m_localPlayer.transform.rotation, true);
            context.AddString("Teleporting " + Distance(best, from).ToString("0", CultureInfo.InvariantCulture) + " m to " + what + " (" + location + ").");
        }

        internal static List<ZoneSystem.LocationInstance> Harbours()
        {
            return Unique(IsletBuilder.HarbourName);
        }

        static List<ZoneSystem.LocationInstance> Unique(string location)
        {
            // A large islet: either kind of ground (old ones on our mesh, new ones of the game's terrain).
            IsletBuilder.LargeKind large = IsletBuilder.LargeKindOf(location);
            List<ZoneSystem.LocationInstance> result = new List<ZoneSystem.LocationInstance>();
            foreach (ZoneSystem.LocationInstance instance in ZoneSystem.instance.GetLocationList())
            {
                if (instance.m_location == null) continue;
                string name = instance.m_location.m_prefabName;
                if (name == location || (large != null && name == large.LocationName && large.Design == 1 && location == large.LandName) ||
                    (location == Story.Arena && name == Story.HiddenIslet)) result.Add(instance);
            }
            return result;
        }

        static bool OnServer(Terminal context)
        {
            if (ZoneSystem.instance != null && ZNet.instance != null && ZNet.instance.IsServer()) return true;
            context.AddString("Island positions are only known on the server (single player or the host).");
            return false;
        }

        // All islet location instances, or only those of one tier.
        internal static List<ZoneSystem.LocationInstance> Islets(IsletTier only)
        {
            List<ZoneSystem.LocationInstance> result = new List<ZoneSystem.LocationInstance>();
            foreach (ZoneSystem.LocationInstance instance in ZoneSystem.instance.GetLocationList())
            {
                if (instance.m_location == null) continue;
                foreach (IsletTier tier in IsletTier.All)
                    if ((only == null || only == tier) && Is(instance, tier)) result.Add(instance);
            }
            return result;
        }

        static string TierNames(string separator)
        {
            List<string> names = new List<string>();
            foreach (IsletTier tier in IsletTier.All) names.Add(tier.Name);
            return string.Join(separator, names.ToArray());
        }

        static string TierName(ZoneSystem.LocationInstance instance)
        {
            foreach (IsletTier tier in IsletTier.All)
                if (Is(instance, tier)) return tier.Name;
            return "?";
        }

        internal static bool Is(ZoneSystem.LocationInstance instance, IsletTier tier)
        {
            return instance.m_location.m_prefabName.StartsWith(tier.LocationPrefix);
        }

        internal static float Distance(ZoneSystem.LocationInstance instance, Vector3 from)
        {
            Vector3 p = instance.m_position;
            return new Vector2(p.x - from.x, p.z - from.z).magnitude;
        }
    }
}
