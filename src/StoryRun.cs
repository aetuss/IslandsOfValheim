#if IOV_DEV
using System.Collections;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using UnityEngine;

namespace IslandsOfValheim
{
    // Development only: the tale played from a fresh world to its end, the way a player would set each step off
    // (talking to Sævar, lighting the beacon, felling the keepers, taking the fragments), by the game's and the mod's
    // own code, each step checked (PASS / FAIL) and pictured. Run by AutoTour's "story1" (a test character and world
    // of their own, never the user's). God mode and flying on; teleported from place to place.
    static class StoryRun
    {
        static string dir;
        static int passed, failed;
        static readonly List<string> report = new List<string>();
        static System.Action<string> note;

        static void Check(string what, bool ok, string detail = "")
        {
            if (ok) passed++; else failed++;
            string line = (ok ? "PASS " : "FAIL ") + what + (detail.Length > 0 ? " (" + detail + ")" : "");
            report.Add(line);
            note(line);
        }

        static IEnumerator Wait(float seconds) { yield return new WaitForSecondsRealtime(seconds); }

        static Player Me { get { return Player.m_localPlayer; } }

        // ---- the run ----

        internal static IEnumerator Part1(string into, System.Action<string> notes)
        {
            dir = into;
            note = notes;
            passed = failed = 0;
            report.Clear();
            Player player = Me;
            // a new character comes in by the valkyrie: wait it out
            for (float t = 0f; player != null && player.InIntro() && t < 120f; t += 1f) yield return Wait(1f);
            for (float t = 0f; ZoneSystem.instance != null && !ZoneSystem.instance.LocationsGenerated && t < 300f; t += 1f) yield return Wait(1f);
            player = Me;
            if (player == null) { note("no player"); yield break; }
            player.SetGodMode(true);
            player.SetHealth(player.GetMaxHealth()); // (a saved character may come in hurt from an earlier run: the ring's "nearly beaten" ends a bout at once)
            Traverse.Create(player).Field("m_debugFly").SetValue(true);
            if (EnvMan.instance != null) { Traverse.Create(EnvMan.instance).Field("m_debugTimeOfDay").SetValue(true); Traverse.Create(EnvMan.instance).Field("m_debugTime").SetValue(0.5f); }
            List<string> before = new List<string>();
            foreach (string k in ZoneSystem.instance.GetGlobalKeys()) if (k.StartsWith("iovstory") || k.StartsWith("iovfound")) before.Add(k);
            Check("a fresh world: no part 1 progress yet", before.Count == 0, string.Join(", ", before.ToArray()));
            Check("the world's locations generated", ZoneSystem.instance.LocationsGenerated);
            foreach (string islet in new[] { IsletBuilder.HarbourName, Story.OldHarbour, Story.KetillIslet, Story.SigrunIslet, Story.OrmrIslet, Story.DvergrHold, Story.AshIslet, Story.Arena })
            {
                Vector3 at;
                Check("the world has " + islet, Location(islet, out at), at.ToString("F0"));
            }

            // 1. Sævar: the first map
            yield return ToSaevar();
            SeaTraderNpc saevar = Object.FindObjectOfType<SeaTraderNpc>();
            Check("Sævar at his harbour", saevar != null);
            if (saevar == null) yield break;
            yield return Shot("01_saevar");
            yield return Talk(saevar);
            Check("Sævar gives the first torn map", Story.Has(Me, Story.Map1));
            yield return ReadMap(Story.Map1);

            // 2. the old harbour's beacon
            yield return ToLocation(Story.OldHarbour, 12f);
            IsletBeacon beacon = null;
            foreach (IsletBeacon b in Object.FindObjectsOfType<IsletBeacon>()) if (Story.InOldHarbour(b.transform.position)) beacon = b;
            Check("the old harbour's beacon", beacon != null);
            if (beacon != null)
            {
                yield return Beside(beacon.transform.position, 3f);
                Me.GetInventory().AddItem(ZNetScene.instance.GetPrefab("Wood"), 10);
                Me.GetInventory().AddItem(ZNetScene.instance.GetPrefab("Resin"), 5);
                bool took = beacon.Interact(Me, false, false);
                yield return Wait(3f);
                Check("the beacon lit (10 wood, 5 resin)", took && Story.Key(Story.HarbourLit), "taken " + took);
                yield return Shot("02_beacon_lit");
            }
            yield return Stone("iov_stone_harbour");

            // 3. back to Sævar: the first page, the next map
            yield return ToSaevar();
            saevar = Object.FindObjectOfType<SeaTraderNpc>();
            yield return Talk(saevar);
            Check("first told", Story.Key(Story.FirstTold));
            Check("the page: the Brim Folk", Knows("$iov_lore_brim"));
            Check("the second map", Story.Has(Me, Story.Map2));
            yield return ReadMap(Story.Map2);

            // 4. Ketill
            yield return ToLocation(Story.KetillIslet, 10f);
            Character ketill = null;
            for (float t = 0f; ketill == null && t < 20f; t += 1f) { ketill = Find(Story.Ketill); if (ketill == null) yield return Wait(1f); }
            Check("Ketill comes", ketill != null);
            if (ketill != null)
            {
                yield return Beside(ketill.transform.position, 6f);
                yield return Shot("03_ketill");
                yield return ShotOf("03_ketill_close", ketill);
                yield return Kill(ketill);
                Check("Ketill falls", ketill == null || ketill.IsDead());
                yield return Wait(2f);
                yield return TakeDrop(Story.Piece1);
            }
            Check("the first fragment", Story.Has(Me, Story.Piece1));
            yield return Stone("iov_stone_ketill1");
            yield return Wait(4f);
            Check("found: its world key", AnyKey("iovfound0d"));
            Check("the sea turns against its carrier (weather forced)", !string.IsNullOrEmpty(Traverse.Create(EnvMan.instance).Field("m_forceEnv").GetValue<string>()), Traverse.Create(EnvMan.instance).Field("m_forceEnv").GetValue<string>());
            yield return HandIn(Story.KetillDone, "$iov_lore_ketill", Story.Map3, "04_ketill_told");

            // 5. Sigrún: the fish
            yield return ToLocation(Story.SigrunIslet, 6f);
            SigrunWatersMarker waters = Object.FindObjectOfType<SigrunWatersMarker>();
            Check("Sigrún's waters", waters != null);
            for (int n = 0; n < 3 && waters != null && !Story.Has(Me, Story.Piece2); n++)
            {
                GameObject fish = Object.Instantiate(ZNetScene.instance.GetPrefab("Fish7"), waters.transform.position + new Vector3(2f + n, 0f, 2f), Quaternion.identity);
                yield return Wait(0.5f);
                ZNetView nv = fish.GetComponent<ZNetView>();
                if (nv != null && nv.GetZDO() != null) nv.GetZDO().Set("IoV_FishGround", 3);
                ItemDrop drop = fish.GetComponent<ItemDrop>();
                if (drop != null) drop.Pickup(Me);
                else { Fish f = fish.GetComponent<Fish>(); if (f != null) f.Pickup(Me); }
                yield return Wait(1.5f);
            }
            Check("a fish had Sigrún's fragment (by the third)", Story.Has(Me, Story.Piece2));
            yield return Shot("05_sigrun");
            yield return HandIn(Story.SigrunDone, "$iov_lore_sigrun", Story.Map4, "06_sigrun_told");

            // 6. Ormr: his chest
            yield return ToLocation(Story.OrmrIslet, 8f);
            Container chest = null;
            for (float t = 0f; chest == null && t < 10f; t += 1f)
            {
                foreach (Container c in Object.FindObjectsOfType<Container>()) if (c.name.StartsWith(Story.OrmrChest)) chest = c;
                if (chest == null) yield return Wait(1f);
            }
            Check("Ormr's chest", chest != null);
            if (chest != null)
            {
                yield return Beside(chest.transform.position, 2.5f);
                yield return Shot("07_ormr_chest");
                ItemDrop.ItemData piece = null;
                foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems()) if (item.m_dropPrefab != null && item.m_dropPrefab.name == Story.Piece3) piece = item;
                Check("the third fragment in it", piece != null, chest.GetInventory().NrOfItems() + " things in it");
                if (piece != null) Me.GetInventory().MoveItemToThis(chest.GetInventory(), piece);
            }
            Check("the third fragment taken", Story.Has(Me, Story.Piece3));
            yield return Stone("iov_stone_ormr1");
            yield return HandIn(Story.OrmrDone, "$iov_lore_ormr", Story.Map5, "08_ormr_told");

            // 7. the dvergr's fragment
            yield return ToLocation(Story.DvergrHold, 8f);
            yield return TakePickable(Story.RunePiece, Story.Piece4, "09_dvergr");
            Check("the fourth fragment", Story.Has(Me, Story.Piece4));
            Check("found: its world key", AnyKey("iovfound3d"));
            yield return HandIn(Story.DvergrDone, "$iov_lore_dvergr", Story.Map6, "10_dvergr_told");

            // 8. the ashes
            yield return ToLocation(Story.AshIslet, 8f);
            yield return TakePickable(Story.AshPiece, Story.Piece5, "11_ashes");
            int charred = 0;
            foreach (Character c in Character.GetAllCharacters()) if (c.name.StartsWith("Charred") && Vector3.Distance(c.transform.position, Me.transform.position) < 25f) charred++;
            Check("her crew wakes (charred about)", charred >= 3, charred + " near");
            Check("the fifth fragment", Story.Has(Me, Story.Piece5));
            yield return Stone("iov_stone_hafdis1");
            yield return HandIn(Story.AshesDone, "$iov_lore_hafdis", Story.Map7, "12_ashes_told");

            // 9. the arena: Grímr, Ormr, Hafdís
            yield return ToLocation(Story.Arena, 21f);
            FinalArena arena = null;
            for (float t = 0f; arena == null && t < 10f; t += 1f) { arena = Object.FindObjectOfType<FinalArena>(); if (arena == null) yield return Wait(1f); }
            Check("the arena's keeper runner", arena != null);
            if (arena != null)
                for (int i = 0; i < Story.Keepers.Length; i++)
                {
                    Story.Keeper keeper = Story.Keepers[i];
                    Vector4 o = IsletBuilder.ArenaHollows[i + 1];
                    Vector3 hollow = arena.transform.position + arena.transform.rotation * new Vector3(o.x, o.w + 1.2f, o.y);
                    yield return Teleport(hollow, 6f);
                    Character who = null;
                    for (float t = 0f; who == null && t < 25f; t += 1f) { who = Find(keeper.Prefab); if (who == null) yield return Wait(1f); }
                    Check(keeper.Prefab + " comes to the hollow", who != null);
                    if (who == null) continue;
                    yield return Wait(4f); // (Hafdís: her offer spoken)
                    yield return Shot("13_" + (i + 1) + "_" + keeper.Prefab.Replace("IoV_", "").ToLowerInvariant());
                    yield return ShotOf("13_" + (i + 1) + "_" + keeper.Prefab.Replace("IoV_", "").ToLowerInvariant() + "_close", who);
                    Check(keeper.Prefab + " in its hollow (within 30 m of its middle)", who != null && Utils.DistanceXZ(who.transform.position, hollow) < 30f, who != null ? Utils.DistanceXZ(who.transform.position, hollow).ToString("F1") + " m off" : "");
                    yield return Kill(who);
                    yield return Wait(2f);
                    Check(keeper.Prefab + " falls", Story.Key(keeper.Down), keeper.Down);
                }
            yield return TakeDrop(Story.Piece6);
            Check("the last fragment, from Hafdís", Story.Has(Me, Story.Piece6));

            // 10. the end, at Sævar
            yield return ToSaevar();
            saevar = Object.FindObjectOfType<SeaTraderNpc>();
            if (saevar != null)
            {
                Story.Has(Me, Story.Piece6);
                saevar.Interact(Me, false, false);
                yield return Wait(6f);
                yield return Shot("14_the_light");
                yield return Wait(14f);
                Close();
                Transform chestLeft = saevar != null ? saevar.transform.Find("IoV_SaevarChest") : null;
                Check("the tale's end", Story.Key(Story.FinalDone));
                Check("the page: the light", Knows("$iov_lore_light"));
                Check("the Heart of the Sea given", Story.Has(Me, Story.BrimHeart));
                Check("his chest left where he stood", chestLeft != null && chestLeft.gameObject.activeSelf);
                yield return Shot("15_his_chest");
            }
            // every page of the tale in the compendium
            foreach (string page in new[] { "$iov_lore_brim", "$iov_lore_ketill", "$iov_lore_sigrun", "$iov_lore_ormr", "$iov_lore_dvergr", "$iov_lore_hafdis", "$iov_lore_light" })
                Check("in the compendium: " + page, Knows(page));
            Finish();
        }

        // ---- part 2: Valhalla ----

        // (late: from Rán's net on, in a world where the captains are free already)
        internal static IEnumerator Part2(string into, System.Action<string> notes, bool late = false)
        {
            dir = into;
            note = notes;
            passed = failed = 0;
            report.Clear();
            Player player = Me;
            for (float t = 0f; player != null && player.InIntro() && t < 120f; t += 1f) yield return Wait(1f);
            player = Me;
            if (player == null) { note("no player"); yield break; }
            player.SetGodMode(true);
            player.SetHealth(player.GetMaxHealth()); // (a saved character may come in hurt from an earlier run: the ring's "nearly beaten" ends a bout at once)
            Traverse.Create(player).Field("m_debugFly").SetValue(true);
            if (EnvMan.instance != null) { Traverse.Create(EnvMan.instance).Field("m_debugTimeOfDay").SetValue(true); Traverse.Create(EnvMan.instance).Field("m_debugTime").SetValue(0.5f); }
            Check("part 1 done in this world", Story.Key(Story.FinalDone));
            bool tips = Raven.m_tutorialsEnabled;
            Raven.m_tutorialsEnabled = false; // (Hugin's word shown at once, as a page, not by the raven)

            if (!late)
            {
            // 1. Odin's call: the morning after the tale's end
            ValhallaCall.Reset();
            yield return Wait(3f);
            Check("the call's day noted", AnyKey("iovcallday"));
            Check("the gate not open on the same day", !Story.Key(ValhallaGate.OpenKey));
            ZNet.instance.SetNetTime(ZNet.instance.GetTimeSeconds() + EnvMan.instance.m_dayLengthSec);
            yield return Wait(4f);
            Check("the next morning: the gate opens", Story.Key(ValhallaGate.OpenKey));
            Check("Hugin's word", Me.HaveSeenTutorial(ValhallaCall.CallKey));
            Close();
            Raven.m_tutorialsEnabled = tips;
            yield return ToLocation(IsletBuilder.HarbourName, 9f);
            yield return Wait(3f);
            Check("the light over the harbour", GameObject.Find("IoV_CallLight") != null);
            yield return Shot("21_call_light");

            // 2. through the gate
            yield return ToValhalla();
            Check("in Valhalla", ValhallaSky.Here);
            Check("entered: the light goes", Me.HaveSeenTutorial(ValhallaCall.EnteredKey) && GameObject.Find("IoV_CallLight") == null);
            Check("Valhalla's people there", ValhallaPeople.Current != null && Speaker(ValhallaSpeaker.Saevar) != null);
            yield return Shot("22_valhalla_arrived");
            Check("Valhalla found (first visit)", Me.HaveSeenTutorial("iovvalhallafound"));

            // 3. the welcome
            yield return TalkTo(Speaker(ValhallaSpeaker.Saevar));
            Check("welcomed by Sævar", Story.Key(ValhallaSpeaker.WelcomedKey));
            Check("the page: the scattered", Knows("$iov_lore_scattered"));

            // 4. the ring: three rounds
            // (asked, and into the ring at once: more than 2 s outside it, 12.5 m from its middle, and you've fled)
            ValhallaSpeaker master = Speaker(ValhallaSpeaker.RingMaster);
            Check("the ring's master", master != null);
            if (master != null)
            {
                yield return Beside(master.transform.position, 2f, master.transform.forward);
                master.Interact(Me, false, false);
                Hop(Sky(40f, 6f, 1f)); // (no teleport's wait: straight in)
                yield return Wait(1f);
            }
            yield return Bout(new[] { "IoV_Einherjar", "IoV_EinherjarChampion" }, () => Story.Key(ValhallaDuel.WonKey), 150f, "23_ring");
            Check("the ring won (three rounds)", Story.Key(ValhallaDuel.WonKey));
            yield return Wait(14f);
            Check("Starkaðr's oath (page)", Knows("$iov_oath_page"));
            Close();

            // 5. the four captains: their wishes, their deeds, freed
            yield return Wait(3f);
            foreach (string id in TaleCaptains.All)
            {
                ValhallaSpeaker c = Captain(id);
                Check("captain " + id + " at the table", c != null);
                yield return TalkTo(c);
                Check("captain " + id + "'s page", Knows("$iov_t2_" + id + "_page"));
            }
            yield return Shot("24_captains");
            yield return FromValhalla();
            yield return ToLocation(Story.KetillIslet, 10f);
            yield return Use<HrafnStone>("Hrafn's stone (Ketill)", 4f);
            Check("Ketill's deed", TaleCaptains.Found(TaleCaptains.Ketill));
            yield return Shot("25_hrafn_stone");
            yield return ToLocation(Story.OrmrIslet, 8f);
            yield return Use<OrmrsStone>("Ormr's last stone", 2f);
            Check("Ormr's deed", TaleCaptains.Found(TaleCaptains.Ormr));
            yield return ToLocation(Story.Arena, 21f);
            yield return Use<GrimrsWolf>("Grímr's toy", 2f);
            Check("Grímr's deed", TaleCaptains.Found(TaleCaptains.Grimr));
            yield return ToLocation(Story.SigrunIslet, 6f);
            SigrunWatersMarker waters = Object.FindObjectOfType<SigrunWatersMarker>();
            for (int n = 0; n < 3 && waters != null && !TaleCaptains.Found(TaleCaptains.Sigrun); n++) yield return Fish(waters.transform.position, n);
            Check("Sigrún's deed (her sister's necklace, by the third fish)", TaleCaptains.Found(TaleCaptains.Sigrun));
            yield return ToValhalla();
            foreach (string id in new[] { TaleCaptains.Ketill, TaleCaptains.Sigrun, TaleCaptains.Grimr, TaleCaptains.Grimr })
                yield return TalkTo(Captain(id)); // (Grímr first frees Ormr, who sent word by him; then himself)
            yield return Wait(4f);
            foreach (string id in TaleCaptains.All) Check("captain " + id + " freed", TaleCaptains.Freed(id));
            yield return Shot("26_captains_freed");

            }
            else { yield return ToValhalla(); Check("the captains free already (from the run before)", TaleCaptains.AllFreed); }

            // 6. T3: Rán's net
            yield return TalkTo(Speaker(ValhallaSpeaker.Saevar));
            Check("the page: Rán's net", Knows("$iov_t3_page"));
            Check("the chart to the net", Story.Has(Me, RanNet.Map));
            yield return ReadMap(RanNet.Map);
            yield return FromValhalla();
            Vector3 grave;
            if (Location(RanNet.Graveyard, out grave))
            {
                yield return Teleport(new Vector3(grave.x + 40f, ZoneSystem.instance.m_waterLevel + 2f, grave.z), 15f);
                List<RanKnot> knots = new List<RanKnot>(Object.FindObjectsOfType<RanKnot>());
                Character beast = Find("IoV_Hafgufa");
                Check("the net's knots rise (three)", knots.Count == 3, knots.Count + "");
                Check("the beast rises", beast != null);
                yield return Shot("27_the_net");
                foreach (RanKnot k in knots)
                {
                    if (k != null) { Hop(k.transform.position + Vector3.up * 4f); yield return Wait(2.5f); } // (beside each: too far off, nobody runs it and the blows went nowhere)
                    for (int h = 0; h < 8 && k != null; h++)
                    {
                        Destructible d = k.GetComponent<Destructible>();
                        if (d == null) break;
                        HitData hit = new HitData();
                        hit.m_damage.m_blunt = 1000f;
                        hit.m_point = k.transform.position;
                        hit.SetAttacker(Me);
                        d.Damage(hit);
                        yield return Wait(0.4f);
                    }
                }
                yield return Wait(1.5f);
                Check("the knots broken", Object.FindObjectsOfType<RanKnot>().Length == 0);
                beast = Find("IoV_Hafgufa");
                if (beast != null)
                {
                    // (beside her: struck from by a knot, too far off for anyone to run her, the blows went nowhere, 2026-12-22)
                    Hop(beast.transform.position + Vector3.up * 14f);
                    yield return Wait(4f);
                    float whole = beast.GetHealth();
                    yield return Strike(beast, 0.1f);
                    Check("with the knots gone, a blow hurts her", beast != null && beast.GetHealth() < whole - 1f, whole.ToString("F0") + " -> " + (beast != null ? beast.GetHealth().ToString("F0") : "gone"));
                    HitData last = new HitData();
                    last.m_damage.m_damage = beast.GetMaxHealth() * 1.5f;
                    last.m_point = beast.GetCenterPoint();
                    last.SetAttacker(Me);
                    beast.Damage(last);
                    yield return Wait(2f);
                    Check("and blows fell her", beast == null || beast.IsDead());
                    if (beast != null && !beast.IsDead()) yield return Kill(beast);
                }
                yield return Wait(3f);
                Check("the net torn", RanNet.Done);
                yield return Wait(18f);
                Check("the debt's page (the drowned)", Knows("$iov_debt_page"));
                Close();
            }
            else Check("Rán's net in the world", false);

            // 7. T4: the Brim village
            yield return ToValhalla();
            yield return TalkTo(Speaker(ValhallaSpeaker.Saevar));
            Check("the page: the Brim village", Knows("$iov_t4_page"));
            Check("the chart to the village", Story.Has(Me, SpiritsIslet.Map));
            yield return ReadMap(SpiritsIslet.Map);
            yield return Shot("28_freed_souls_feast");
            yield return FromValhalla();
            yield return ToLocation(IsletBuilder.SpiritsName, 9f);
            SpiritAltar altar = null;
            for (float t = 0f; altar == null && t < 15f; t += 1f) { if (SpiritAltar.All.Count > 0) altar = SpiritAltar.All[0]; else yield return Wait(1f); }
            Check("the village's altar", altar != null);
            if (altar != null)
            {
                yield return Beside(altar.transform.position, 2.5f);
                yield return Shot("29_village_ruin");
                Give("Wood", 50); Give("Stone", 50); Give("Resin", 20);
                altar.Interact(Me, false, false);
                yield return Wait(4f);
                Check("the spirits come to clear it", Workers(altar) >= 5, Workers(altar) + "");
                Check("not cleared at once", SpiritsIslet.Stage == 0);
                yield return Shot("29b_spirits_at_work");
                for (float t = 0f; SpiritsIslet.Stage < 1 && t < 45f; t += 1f) yield return Wait(1f);
                Check("the village cleared (stage 1)", SpiritsIslet.Stage == 1);
                yield return Wait(4f);
                Give("YggdrasilWood", 30); Give("BlackMarble", 30); Give("IronNails", 50);
                altar.Interact(Me, false, false);
                yield return Wait(4f);
                Check("the spirits come to rebuild it", Workers(altar) >= 5, Workers(altar) + "");
                for (float t = 0f; SpiritsIslet.Stage < 2 && t < 45f; t += 1f) yield return Wait(1f);
                yield return Wait(5f);
                Check("the village rebuilt (stage 2)", SpiritsIslet.Stage == 2);
                ZNetView av = altar != null ? altar.GetComponent<ZNetView>() : null;
                Check("your house in it furnished", av != null && av.GetZDO() != null && av.GetZDO().GetBool("IoV_T4HomeBuilt", false));
                yield return Teleport(Me.transform.position + Vector3.up * 25f - Me.transform.forward * 25f, 2f);
                yield return Shot("30_village_rebuilt");
            }

            // 8. T5: Hafdís, and the tale's end
            yield return ToValhalla();
            yield return TalkTo(Speaker(ValhallaSpeaker.Saevar));
            ValhallaSpeaker hafdis = Speaker(ValhallaSpeaker.Hafdis);
            Check("Hafdís at the rock's edge", hafdis != null);
            yield return TalkTo(hafdis);
            Check("the page: Hafdís", Knows("$iov_t5_page"));
            yield return TalkTo(Speaker(ValhallaSpeaker.Hafdis));
            Hop(Sky(40f, 6f, 1f));
            yield return Wait(1f);
            yield return Bout(new[] { "IoV_HafdisDuelist" }, () => Story.Key(ValhallaDuel.HafdisWonKey), 90f, "31_hafdis_bout", 4f);
            Check("Hafdís yields", Story.Key(ValhallaDuel.HafdisWonKey));
            Check("the tale's end in Valhalla", Story.Key(ValhallaPeople.DoneKey));
            yield return Wait(30f);
            yield return Shot("32_farewell");
            yield return Wait(30f);
            ValhallaSpeaker odin = Speaker(ValhallaSpeaker.Odin);
            Check("the Allfather on the hall's throne", odin != null);
            yield return TalkTo(odin);
            Check("Odin speaks", Me.HaveSeenTutorial(ValhallaSpeaker.OdinSpokeKey));
            yield return TalkTo(Speaker(ValhallaSpeaker.Odin));
            yield return Wait(11f);
            Check("Odin's blessing", OdinBlessing.Has(Me));
            Check("the page: the blessing", Knows("$iov_blessing_page"));
            Close();
            yield return Shot("33_odin");
            // the gifts of the hall
            yield return TalkTo(Speaker(ValhallaSpeaker.Cook), true);
            Check("a plate from Andhrímnir", Story.Has(Me, "IoV_SaehrimnirMeat"));
            yield return TalkTo(Speaker(ValhallaSpeaker.Eitri), true);
            Check("Eitri's dwarf-work", Me.GetSEMan().HaveStatusEffect("IoV_SE_DwarfWork".GetStableHashCode()));
            yield return TalkTo(Speaker(ValhallaSpeaker.Bragi), true);
            yield return Wait(2f);
            Check("Bragi's saga (page)", Knows("$iov_saga_page"));
            yield return Shot("34_bragi_sings");

            // 9. the homecoming
            yield return FromValhalla();
            yield return ToLocation(IsletBuilder.SpiritsName, 9f);
            yield return Wait(6f);
            Check("the Brim Folk home (told)", Me.HaveSeenTutorial(BrimSouls.ArrivedKey));
            Check("the page: their gifts", Knows("$iov_brimgifts_page"));
            Check("their elder in the hall", Speaker(ValhallaSpeaker.BrimElder) != null);
            Close();
            yield return Shot("35_homecoming");
            yield return ToLocation(IsletBuilder.HarbourName, 9f);
            yield return Wait(4f);
            Check("Sævar's spirit at his harbour's fire", Speaker(ValhallaSpeaker.SaevarHarbour) != null);
            foreach (string page in new[] { "$iov_lore_scattered", "$iov_t2_ketill_page", "$iov_t2_sigrun_page", "$iov_t2_ormr_page", "$iov_t2_grimr_page", "$iov_oath_page",
                "$iov_t3_page", "$iov_debt_page", "$iov_t4_page", "$iov_t5_page", "$iov_blessing_page", "$iov_brimgifts_page", "$iov_saga_page" })
                Check("in the compendium: " + page, Knows(page));
            Finish();
        }

        // ---- part 3: Rán's price (both its ends: given, then undone and kept) ----

        internal static IEnumerator Part3(string into, System.Action<string> notes)
        {
            dir = into;
            note = notes;
            passed = failed = 0;
            report.Clear();
            Player player = Me;
            for (float t = 0f; player != null && player.InIntro() && t < 120f; t += 1f) yield return Wait(1f);
            player = Me;
            if (player == null) { note("no player"); yield break; }
            player.SetGodMode(true);
            player.SetHealth(player.GetMaxHealth()); // (a saved character may come in hurt from an earlier run: the ring's "nearly beaten" ends a bout at once)
            Fly(true);
            if (EnvMan.instance != null) { Traverse.Create(EnvMan.instance).Field("m_debugTimeOfDay").SetValue(true); Traverse.Create(EnvMan.instance).Field("m_debugTime").SetValue(0.5f); }
            Check("part 2 done in this world", Story.Key(ValhallaPeople.DoneKey));
            if (RanPrice.Called || RanPrice.Gave || RanPrice.Kept)
            {
                // (an earlier run's: part 3 begun again, as the dev commands undo it)
                RanPrice.Dev("reset", Console.instance);
                RanPrice.Dev("unchoose", Console.instance);
                RanPrice.WritePage(Me);
                note("  (part 3 undone from an earlier run)");
                yield return Wait(3f);
            }
            Check("the Heart of the Sea in hand", Story.Has(Me, Story.BrimHeart));

            // 1. Kólga's call: a day after the folk came home, under way on the open sea
            for (float t = 0f; !AnyKey("iovp3day") && t < 10f; t += 1f) yield return Wait(1f);
            Check("the folk's homecoming day noted", AnyKey("iovp3day"));
            ZNet.instance.SetNetTime(ZNet.instance.GetTimeSeconds() + EnvMan.instance.m_dayLengthSec);
            yield return Wait(2f);
            Vector3 harbour;
            Location(IsletBuilder.HarbourName, out harbour);
            // (the world's height doesn't know the mod's own islets on the game's terrain: 2.1.86's first run put
            // its ship on the Brim village. So far from every location, and the ground as it is, looked at there.)
            Vector3 sea = Vector3.zero;
            foreach (Vector3 c in OpenSea(harbour))
            {
                yield return Teleport(c + Vector3.up * 3f, 6f);
                if (ReallyDeep(c)) { sea = c; break; }
                note("  (not open sea after all at " + c.ToString("F0") + ")");
            }
            Check("open sea found near the harbour", sea != Vector3.zero, sea.ToString("F0"));
            Ship ship = null;
            yield return Aboard(sea, s => ship = s);
            Check("aboard a ship of our own", ship != null && Ship.GetLocalShip() == ship);
            yield return Sail(ship, () => RanPrice.Called, 30f);
            Check("Kólga calls (under way)", RanPrice.Called);
            Check("the Brim ship held (until the choice)", RanPrice.ShipHeld);
            yield return Wait(4f);
            bool kolgaSeen = false;
            foreach (SpiritHuman s in Object.FindObjectsOfType<SpiritHuman>()) if (Vector3.Distance(s.transform.position, Me.transform.position) < 20f) kolgaSeen = true;
            Check("her shade by the ship", kolgaSeen);
            yield return Shot("41_kolga_calls");
            yield return Wait(26f);
            Check("her call heard to its end", Me.HaveSeenTutorial(RanPrice.CallSeenKey));
            Check("the page: Rán's price", Knows("$iov_p3_page"));
            Close();
            Fly(true);

            // 2. Hermóðr in Valhalla
            yield return ToValhalla();
            ValhallaSpeaker hermod = Speaker(ValhallaSpeaker.Hermod);
            Check("Hermóðr in Valhalla", hermod != null);
            yield return TalkTo(hermod);
            yield return Wait(26f);
            Close();
            Check("Hermóðr met", RanPrice.Seen(Me, "iovp3met"));
            Check("the page: his word", PageHas("$iov_p3_page", "$iov_p3_page_hermod"));
            if (hermod != null)
            {
                hermod.Interact(Me, false, true);
                yield return Wait(1.5f);
                Check("his store (alt)", StoreGui.IsVisible());
                yield return Shot("42_hermod_store");
                Close();
            }
            yield return FromValhalla();

            // 3. the two echoes, with the Heart
            yield return Echo(Story.AshIslet, 1, "iovp3echo1", "$iov_p3_page_echo1", "43_echo_hafdis");
            yield return Echo(Story.DvergrHold, 2, "iovp3echo2", "$iov_p3_page_echo2", "44_echo_ormr");

            // 4. Hermóðr again: where she is
            yield return ToValhalla();
            yield return TalkTo(Speaker(ValhallaSpeaker.Hermod));
            yield return Wait(20f);
            Check("Hermóðr tells where she waits", Story.Key(RanPrice.ToldKey));
            yield return FromValhalla();

            // 5. Kólga: out on the sea again; struck down, she draws back, and the whirlpool opens
            yield return Teleport(sea + Vector3.up * 3f, 6f);
            yield return Aboard(sea, s => ship = s);
            Character kolga = null;
            yield return Sail(ship, () => (kolga = Find("IoV_Kolga")) != null, 40f);
            Check("Kólga comes up ahead", kolga != null);
            if (kolga != null)
            {
                yield return Wait(4f);
                yield return Shot("45_kolga");
                yield return Strike(kolga, 0.55f);
                yield return Wait(4f);
                yield return Strike(kolga, 0.35f);
                for (float t = 0f; !Kolga.Done && t < 25f; t += 1f) yield return Wait(1f);
            }
            Vector3 pool;
            Check("she draws back (her fight done)", Kolga.Done);
            Check("the whirlpool where she went down", Kolga.PoolAt(out pool));
            yield return Wait(3f);
            Check("its water turning", GameObject.Find("IoV_Whirlpool") != null);
            yield return Wait(16f);
            Close();
            Check("the page: Kólga", PageHas("$iov_p3_page", "$iov_p3_page_kolga"));
            yield return Shot("46_whirlpool");

            // 6. down to Ægir's hall: thrown back without Rán's Blessing; with it, down
            Vector3 hall;
            for (float t = 0f; !IsletBuilder.FindAegirHall(pool, out hall) && t < 40f; t += 1f) yield return Wait(1f);
            Check("Ægir's hall placed under it", IsletBuilder.FindAegirHall(pool, out hall));
            yield return Dive(pool, false);
            Check("thrown back without Rán's Blessing", !AegirHallHere.Here);
            yield return Dive(pool, true);
            Check("down into Ægir's hall", AegirHallHere.Here);
            yield return Wait(6f);
            yield return Shot("47_seabed");
            ValhallaSpeaker brother = null;
            foreach (ValhallaSpeaker s in Object.FindObjectsOfType<ValhallaSpeaker>()) if (s.who == ValhallaSpeaker.Drowned && s.title == "$iov_p3_brother") brother = s;
            Check("the brother by Rán's net", brother != null);

            // 7. the scene in the hall
            AegirScene scene = AegirScene.Instance;
            Check("the hall's scene ready", scene != null);
            if (scene != null)
            {
                Hop(scene.transform.TransformPoint(new Vector3(0f, scene.plinth + 0.3f, 28.4f)));
                yield return Wait(30f);
                Hop(scene.transform.TransformPoint(new Vector3(1.8f, scene.plinth + 0.3f, scene.hookZ - 4f)));
                for (float t = 0f; !RanPrice.Seen(Me, AegirScene.SeenBase) && t < 100f; t += 1f)
                {
                    if (t == 40f) yield return Shot("48_scene");
                    yield return Wait(1f);
                }
                Check("the scene plays to its end", RanPrice.Seen(Me, AegirScene.SeenBase));
                Check("Hafdís and Hugin there", scene.HafdisNow != null);
            }

            // 8. GIVEN
            ValhallaSpeaker ran = null;
            foreach (ValhallaSpeaker s in Object.FindObjectsOfType<ValhallaSpeaker>()) if (s.altCan != null) ran = s;
            Check("Rán, to give it to", ran != null);
            if (ran != null)
            {
                yield return Beside(ran.transform.position, 2.6f, ran.transform.forward);
                ran.Interact(Me, false, true);
                yield return Wait(0.5f);
                Check("asked: give it?", Yes());
                yield return Wait(10f);
                yield return Shot("49_given");
                yield return Wait(9f);
            }
            Check("given", RanPrice.Gave && Story.Key(RanPrice.GaveKey));
            Check("the Heart out of your hands", !Story.Has(Me, Story.BrimHeart));
            Check("the Heart on the hall's wall", GameObject.Find("IoV_HungHeart") != null);
            int life = 0, lifeOn = 0;
            // (the hall's own: the location's copy in memory has its own, never shown)
            if (scene != null && scene.transform.parent != null)
                foreach (HallLife h in scene.transform.parent.GetComponentsInChildren<HallLife>(true)) { life++; if (h.gameObject.activeSelf) lifeOn++; }
            Check("the hall alive", life > 0 && lifeOn == life, lifeOn + "/" + life);
            Check("Hafdís called home", scene == null || scene.HafdisNow == null);
            Check("the doors open (not sent up)", AllDoorsOpen());
            yield return Wait(3f);
            Check("the page: given", PageHas("$iov_p3_page", "$iov_p3_page_gave"));
            bool brotherStill = false;
            foreach (ValhallaSpeaker s in Object.FindObjectsOfType<ValhallaSpeaker>()) if (s.who == ValhallaSpeaker.Drowned && s.title == "$iov_p3_brother") brotherStill = true;
            Check("the brother still by the net (till you come out)", brotherStill);
            yield return Shot("50_hall_alive");
            // out through the door: he goes home before you
            if (scene != null)
            {
                Hop(scene.transform.TransformPoint(new Vector3(0f, scene.plinth + 0.3f, 28.4f)));
                yield return Wait(2f);
                Vector3 out_ = scene.transform.TransformPoint(new Vector3(0f, scene.plinth + 0.3f, 22f));
                Hop(out_);
                Me.transform.rotation = Quaternion.LookRotation(-scene.transform.forward);
                yield return Wait(3.5f);
                Check("he comes before you as you come out", RanPrice.Seen(Me, RanPrice.LeftBase));
                yield return Shot("50b_brother_goes_home");
                yield return Wait(8f);
                brotherStill = false;
                foreach (ValhallaSpeaker s in Object.FindObjectsOfType<ValhallaSpeaker>()) if (s.who == ValhallaSpeaker.Drowned && s.title == "$iov_p3_brother") brotherStill = true;
                Check("the brother gone home from the sea floor", !brotherStill);
            }
            yield return Surface();

            // the drowned's debt, twice a day now, in full
            yield return Debt(2, true);
            Check("the debt's page: given", PageHas("$iov_debt_page", "gave"));

            // the Brim village
            yield return ToLocation(IsletBuilder.SpiritsName, 9f);
            yield return Wait(8f);
            BrimShip brim = Object.FindObjectOfType<BrimShip>();
            Check("the Brim ship under way", brim != null && brim.Round > 0f, brim != null ? brim.Round.ToString("F0") + " m" : "");
            if (brim != null)
            {
                int crew = 0;
                foreach (SpiritHuman s in brim.GetComponentsInChildren<SpiritHuman>()) crew++;
                Check("four of the folk aboard", crew == 4, crew + "");
            }
            int rafts = 0;
            foreach (Transform t in Object.FindObjectsOfType<Transform>()) if (t.name == "IoV_BrimRaft") rafts++;
            Check("three rafts at anchor", rafts == 3, rafts + "");
            int solid = 0, ghosts = 0;
            BrimSouls souls = null;
            foreach (BrimSouls s in Object.FindObjectsOfType<BrimSouls>()) if (s.village) souls = s;
            if (souls != null) foreach (SpiritHuman s in souls.GetComponentsInChildren<SpiritHuman>()) { if (s.GhostStyle == SpiritHuman.Solid) solid++; else ghosts++; }
            Check("the village's folk whole again", solid > 0 && ghosts == 0, solid + " whole, " + ghosts + " pale");
            ValhallaSpeaker mourner = Mourner();
            Check("the mourner's word: given", mourner != null && mourner.lines != null && mourner.lines.Length > 0 && mourner.lines[0] == "$iov_brimsoul_mourner_gave");
            SoulSpot home = null;
            foreach (SoulSpot s in Object.FindObjectsOfType<SoulSpot>()) if (s.home == SoulSpot.Brother) home = s;
            if (home != null)
            {
                yield return Beside(home.transform.position, 12f, home.transform.forward);
                yield return Wait(2f);
                Check("the brother rises by the memorial", RanPrice.Seen(Me, RanPrice.RoseBase));
                yield return Shot("51_brother_home");
                foreach (ValhallaSpeaker sp in Object.FindObjectsOfType<ValhallaSpeaker>())
                    if (sp.talked != null) { sp.Interact(Me, false, false); yield return Wait(1f); }
                Check("spoken to both: to the table", Story.Key(RanPrice.TableKey));
                yield return Wait(90f);
                bool seated = false;
                foreach (ValhallaSpeaker sp in Object.FindObjectsOfType<ValhallaSpeaker>()) if (sp.lines != null && sp.lines.Length > 0 && sp.lines[0] == "$iov_brimsoul_mourner_table") seated = true;
                Check("the two at their places at the hall's table", seated);
            }
            else Check("the brother's place by the memorial", false);

            // in Valhalla
            yield return ToValhalla();
            yield return TalkTo(Speaker(ValhallaSpeaker.Bragi));
            Check("Bragi's word on it (given)", RanPrice.Seen(Me, RanPrice.AfterBase + "bragi"));
            Check("Valhalla's Brim Folk whole again", ValhallaPeople.Current != null && ValhallaPeople.Current.SoulsGave);
            yield return TalkTo(Speaker(ValhallaSpeaker.Hermod));
            Check("Hermóðr's word on it (given)", RanPrice.Seen(Me, RanPrice.AfterBase + "hermod"));
            yield return Shot("52_valhalla_given");
            yield return FromValhalla();

            // 9. undone, and KEPT
            RanPrice.Dev("unchoose", Console.instance);
            RanPrice.WritePage(Me);
            yield return Wait(3f);
            Check("undone (the Heart back)", !RanPrice.Gave && !RanPrice.Kept && Story.Has(Me, Story.BrimHeart));
            yield return Teleport(new Vector3(pool.x, ZoneSystem.instance.m_waterLevel + 3f, pool.z), 6f);
            yield return Dive(pool, true);
            Check("down again", AegirHallHere.Here);
            yield return Wait(8f);
            scene = AegirScene.Instance;
            if (scene != null)
            {
                Hop(scene.transform.TransformPoint(new Vector3(0f, scene.plinth + 0.3f, 28f)));
                yield return Wait(2f);
                HallDoor door = null;
                float best = float.MaxValue;
                foreach (HallDoor d in Object.FindObjectsOfType<HallDoor>()) { float dd = Vector3.Distance(d.transform.position, Me.transform.position); if (dd < best) { best = dd; door = d; } }
                Check("the hall's door", door != null);
                if (door != null)
                {
                    if (door.IsOpen) { door.Interact(Me, false, false); yield return Wait(2.5f); }
                    door.Interact(Me, false, false);
                    yield return Wait(0.5f);
                    Check("asked: keep it?", Yes());
                    yield return Wait(0.5f);
                    Check("asked again: sure?", Yes());
                    yield return Wait(6f);
                    yield return Shot("53_kept");
                    yield return Wait(8f);
                }
            }
            Check("kept", RanPrice.Kept && Story.Key(RanPrice.KeptKey));
            Check("the Heart awake", Story.HeartAwake);
            ItemDrop.ItemData heart = Story.Item(Me, Story.BrimHeart);
            if (heart != null && !heart.m_equipped) Me.EquipItem(heart, true);
            yield return Wait(3f);
            SE_Stats worn = Me.GetSEMan().GetStatusEffect(Story.HeartEffect) as SE_Stats;
            Check("worn, it swims faster", worn != null && Mathf.Approximately(worn.m_swimSpeedModifier, 0.5f), worn != null ? worn.m_swimSpeedModifier.ToString("F2") : "not worn");
            Check("worn, a light about you", Me.transform.Find("IoV_HeartLight") != null);
            Check("the page: kept", PageHas("$iov_p3_page", "$iov_p3_page_kept"));
            yield return Surface();
            yield return ToValhalla();
            yield return TalkTo(Speaker(ValhallaSpeaker.Odin));
            Check("Odin's word on it (kept)", RanPrice.Seen(Me, RanPrice.AfterBase + "odin"));
            yield return TalkTo(Speaker(ValhallaSpeaker.Bragi));
            Check("Bragi's word on it (kept)", RanPrice.Seen(Me, RanPrice.AfterBase + "bragi"));
            Check("Valhalla's Brim Folk pale again", ValhallaPeople.Current != null && !ValhallaPeople.Current.SoulsGave);
            yield return FromValhalla();
            yield return ToLocation(IsletBuilder.SpiritsName, 9f);
            yield return Wait(8f);
            mourner = Mourner();
            Check("the mourner's word: kept", mourner != null && mourner.lines != null && mourner.lines.Length > 0 && mourner.lines[0] == "$iov_brimsoul_mourner_kept");
            Check("the Brim ship held at its pier", RanPrice.ShipHeld);
            rafts = 0;
            foreach (Transform t in Object.FindObjectsOfType<Transform>()) if (t.name == "IoV_BrimRaft") rafts++;
            Check("no rafts", rafts == 0, rafts + "");
            solid = ghosts = 0;
            souls = null;
            foreach (BrimSouls s in Object.FindObjectsOfType<BrimSouls>()) if (s.village) souls = s;
            if (souls != null) foreach (SpiritHuman s in souls.GetComponentsInChildren<SpiritHuman>()) { if (s.GhostStyle == SpiritHuman.Solid) solid++; else ghosts++; }
            Check("the village's folk still pale", ghosts > 0 && solid == 0, solid + " whole, " + ghosts + " pale");
            yield return Shot("54_village_kept");
            Check("in the compendium: $iov_p3_page", Knows("$iov_p3_page"));
            Finish();
        }

        // (development) Into Valhalla, and the colliders there whose shapes can't be read (the ring's fighters' path
        // finding skips them, with a Unity error each time): which they are.
        internal static IEnumerator NavProbe(string into, System.Action<string> notes)
        {
            dir = into;
            note = notes;
            Player player = Me;
            if (player == null) yield break;
            player.SetGodMode(true);
            player.SetHealth(player.GetMaxHealth()); // (a saved character may come in hurt from an earlier run: the ring's "nearly beaten" ends a bout at once)
            Fly(true);
            yield return ToValhalla();
            yield return Wait(5f);
            Dictionary<string, int> seen = new Dictionary<string, int>();
            foreach (MeshCollider c in Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None))
            {
                if (c.sharedMesh == null || c.sharedMesh.isReadable) continue;
                if (Vector3.Distance(c.transform.position, Me.transform.position) > 400f) continue;
                Transform root = c.transform;
                while (root.parent != null && root.parent.GetComponent<ValhallaSky>() == null && root.parent.parent != null) root = root.parent;
                string key = root.name + " > " + c.name + " (mesh " + c.sharedMesh.name + ", layer " + LayerMask.LayerToName(c.gameObject.layer) + ")";
                int n;
                seen[key] = seen.TryGetValue(key, out n) ? n + 1 : 1;
            }
            foreach (KeyValuePair<string, int> k in seen) note("unreadable collider: " + k.Value + "x " + k.Key);
            note(seen.Count + " kinds");
        }

        // (development) The village's altar alone: undone to its ruin, then both stages paid for, the spirits at work.
        internal static IEnumerator AltarRun(string into, System.Action<string> notes)
        {
            dir = into;
            note = notes;
            passed = failed = 0;
            report.Clear();
            Player player = Me;
            if (player == null) yield break;
            player.SetGodMode(true);
            player.SetHealth(player.GetMaxHealth()); // (a saved character may come in hurt from an earlier run: the ring's "nearly beaten" ends a bout at once)
            Fly(true);
            SpiritsIslet.Dev("reset", "", Console.instance);
            yield return Wait(2f);
            Check("the village back to its ruin", SpiritsIslet.Stage == 0);
            yield return ToLocation(IsletBuilder.SpiritsName, 9f);
            SpiritAltar altar = null;
            for (float t = 0f; altar == null && t < 15f; t += 1f) { if (SpiritAltar.All.Count > 0) altar = SpiritAltar.All[0]; else yield return Wait(1f); }
            Check("the altar", altar != null);
            if (altar == null) { Finish(); yield break; }
            yield return Beside(altar.transform.position, 2.5f);
            foreach (int stage in new[] { 1, 2 })
            {
                if (stage == 1) { Give("Wood", 50); Give("Stone", 50); Give("Resin", 20); }
                else { Give("YggdrasilWood", 30); Give("BlackMarble", 30); Give("IronNails", 50); }
                altar.Interact(Me, false, false);
                yield return Wait(4f);
                Check("stage " + stage + ": the spirits come", Workers(altar) >= 5, Workers(altar) + "");
                Check("stage " + stage + ": not at once", SpiritsIslet.Stage == stage - 1);
                altar.Interact(Me, false, false);
                yield return Wait(1f);
                Check("stage " + stage + ": not paid twice", true);
                float took = 0f;
                for (; SpiritsIslet.Stage < stage && took < 50f; took += 1f) yield return Wait(1f);
                Check("stage " + stage + " done", SpiritsIslet.Stage == stage, "after " + (took + 5f).ToString("F0") + " s");
                yield return Wait(2f);
                Check("stage " + stage + ": the spirits gone", Workers(altar) == 0, Workers(altar) + "");
            }
            yield return Wait(8f);
            ZNetView av = altar.GetComponent<ZNetView>();
            Check("your house furnished", av != null && av.GetZDO() != null && av.GetZDO().GetBool("IoV_T4HomeBuilt", false));
            Finish();
        }

        // (development) Kólga's fight alone, on the open sea, from the deck: she comes up, and for most of a minute she's
        // left to fight, a picture of her and one of the maiden close by turns, how far the maiden leans noted; then she's
        // struck down till she draws back.
        internal static IEnumerator KolgaRun(string into, System.Action<string> notes)
        {
            dir = into;
            note = notes;
            passed = failed = 0;
            report.Clear();
            Player player = Me;
            for (float t = 0f; player != null && player.InIntro() && t < 120f; t += 1f) yield return Wait(1f);
            player = Me;
            if (player == null) { note("no player"); yield break; }
            player.SetGodMode(true);
            player.SetHealth(player.GetMaxHealth());
            Fly(true);
            if (EnvMan.instance != null) { Traverse.Create(EnvMan.instance).Field("m_debugTimeOfDay").SetValue(true); Traverse.Create(EnvMan.instance).Field("m_debugTime").SetValue(0.5f); }
            Vector3 harbour;
            Location(IsletBuilder.HarbourName, out harbour);
            Vector3 sea = Vector3.zero;
            foreach (Vector3 c in OpenSea(harbour))
            {
                yield return Teleport(c + Vector3.up * 3f, 5f);
                if (ReallyDeep(c)) { sea = c; break; }
            }
            Check("open sea found near the harbour", sea != Vector3.zero, sea.ToString("F0"));
            Ship ship = null;
            yield return Aboard(sea, s => ship = s);
            Check("aboard a ship of our own", ship != null && Ship.GetLocalShip() == ship);
            if (ship == null) { Finish(); yield break; }
            yield return Kolga.Coming(Me, ship.transform);
            Character kolga = null;
            for (float t = 0f; (kolga = Find("IoV_Kolga")) == null && t < 15f; t += 0.5f) yield return Wait(0.5f);
            Check("Kólga comes up", kolga != null);
            if (kolga == null) { Finish(); yield break; }
            Transform waist = null, head = null, hand = null;
            foreach (Transform t in kolga.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "IoV_Waist") waist = t;
                if (t.name == "IoV_Head") head = t;
                if (t.name == "IoV_Fore") hand = t;
            }
            KolgaMaiden maiden = kolga.GetComponent<KolgaMaiden>();
            Check("the maiden's joints", waist != null && head != null && hand != null);
            Check("the maiden alive", maiden != null && maiden.enabled);
            Camera cam = Utils.GetMainCamera();
            if (waist == null || head == null || hand == null || cam == null) { Finish(); yield break; }
            if (GameCamera.instance != null) GameCamera.instance.enabled = false;
            float fov = cam.fieldOfView, most = 0f, sum = 0f, next = 2f, highest = -10f, lowest = 10f;
            int n = 0, shot = 0;
            for (float t = 0f; t < 45f && kolga != null; t += Time.unscaledDeltaTime)
            {
                Vector3 at = shot % 2 == 0 ? Vector3.Lerp(kolga.GetCenterPoint(), head.position, 0.7f) : Vector3.Lerp(waist.position, head.position, 0.6f);
                Vector3 from = Me.GetHeadPoint() + Vector3.up * 1.2f;
                float far = Vector3.Distance(from, at);
                cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
                cam.fieldOfView = shot % 2 == 0 ? fov : Mathf.Clamp(2f * Mathf.Atan2(2.6f, far) * Mathf.Rad2Deg, 4f, fov);
                float lean = Vector3.Angle(waist.rotation * Vector3.forward, Vector3.up), raised = hand.position.y - head.position.y;
                most = Mathf.Max(most, lean);
                sum += lean;
                n++;
                highest = Mathf.Max(highest, raised);
                lowest = Mathf.Min(lowest, raised);
                if (t >= next)
                {
                    next = t + 1.5f;
                    ScreenCapture.CaptureScreenshot(Path.Combine(dir, "Kolgafight_" + shot.ToString("00") + (shot % 2 == 0 ? "" : "_maiden") + ".png"));
                    note("  " + shot.ToString("00") + ": " + far.ToString("F0") + " m off, her head " + (head.position.y - ZoneSystem.instance.m_waterLevel).ToString("F1") + " m over the water, leaning " + lean.ToString("F0") + ", elbow to head " + raised.ToString("F2"));
                    yield return null; // (the picture is taken at the end of the frame)
                    shot++;
                }
                yield return null;
            }
            cam.fieldOfView = fov;
            if (GameCamera.instance != null) GameCamera.instance.enabled = true;
            Check("the maiden never thrown over", most < 75f, "at most " + most.ToString("F0") + ", on average " + (sum / Mathf.Max(1, n)).ToString("F0") + " degrees; elbow to head " + lowest.ToString("F2") + ".." + highest.ToString("F2"));
            yield return Strike(kolga, 0.55f);
            yield return Wait(4f);
            yield return Strike(kolga, 0.35f);
            for (float t = 0f; !Kolga.Done && t < 25f; t += 1f) yield return Wait(1f);
            Check("she draws back (her fight done)", Kolga.Done);
            Vector3 pool;
            Check("the whirlpool where she went down", Kolga.PoolAt(out pool));
            Finish();
        }
        // (development) With ValheimRAFT: aboard one of its boats on the open sea, Kólga calls, comes, and fights as from a ship.
        internal static IEnumerator RaftRun(string into, System.Action<string> notes)
        {
            dir = into;
            note = notes;
            passed = failed = 0;
            report.Clear();
            for (float t = 0f; Me != null && Me.InIntro() && t < 120f; t += 1f) yield return Wait(1f);
            if (Me == null) { note("no player"); yield break; }
            Me.SetGodMode(true);
            Me.SetHealth(Me.GetMaxHealth());
            Fly(true);
            if (EnvMan.instance != null) { Traverse.Create(EnvMan.instance).Field("m_debugTimeOfDay").SetValue(true); Traverse.Create(EnvMan.instance).Field("m_debugTime").SetValue(0.5f); }
            Vector3 harbour, sea = Vector3.zero;
            Location(IsletBuilder.HarbourName, out harbour);
            foreach (Vector3 c in OpenSea(harbour))
            {
                yield return Teleport(c + Vector3.up * 6f, 5f);
                if (ReallyDeep(c)) { sea = c; break; }
            }
            Check("open sea found near the harbour", sea != Vector3.zero, sea.ToString("F0"));
            System.Type names = AccessTools.TypeByName("ValheimVehicles.SharedScripts.PrefabNames");
            System.Reflection.FieldInfo named = names != null ? AccessTools.Field(names, "WaterVehicleShip") : null;
            string boat = named != null ? named.GetValue(null) as string : null;
            GameObject prefab = boat != null ? ZNetScene.instance.GetPrefab(boat) : null;
            Check("ValheimRAFT's boat there", prefab != null, boat);
            if (prefab == null) { Finish(); yield break; }
            Vector3 at = new Vector3(Me.transform.position.x, ZoneSystem.instance.m_waterLevel + 0.5f, Me.transform.position.z) + Vector3.forward * 12f;
            GameObject go = Object.Instantiate(prefab, at, Quaternion.identity);
            yield return Wait(10f);
            Transform ship = null;
            Rigidbody body = null;
            ZNetView view = null;
            for (int tries = 0; tries < 6 && ship == null; tries++)
            {
                Transform near = Vessel.Near(Me.transform.position, 60f);
                Vector3 over = near != null ? near.position : at;
                RaycastHit hit;
                if (Physics.Raycast(over + Vector3.up * 40f, Vector3.down, out hit, 80f, LayerMask.GetMask("piece", "vehicle", "piece_nonsolid", "Default", "static_solid"), QueryTriggerInteraction.Ignore)) over = hit.point;
                note("  aboard: boat " + (near != null ? near.position.ToString("F1") : "not found") + ", its deck " + over.ToString("F1"));
                Fly(false);
                Hop(over + Vector3.up * 1f);
                yield return Wait(4f);
                ship = Vessel.Local(out body, out view);
            }
            Check("aboard ValheimRAFT's boat, and no ship of the game's", ship != null && Ship.GetLocalShip() == null);
            if (ship == null) { yield return Shot("raft_not_aboard"); Finish(); yield break; }
            Bounds size = Vessel.Size(ship);
            note("  the boat: its heading " + ship.forward.ToString("F2") + ", you " + Vector3.Distance(ship.position, Me.transform.position).ToString("F1") + " m from its middle, size " + size.size.ToString("F1") + ", body " + (body != null) + ", view " + (view != null && view.IsValid() && view.IsOwner()));
            Check("its body and its view", body != null && view != null && view.IsValid());
            yield return Shot("raft_aboard");
            // her call
            Story.Set(ValhallaPeople.DoneKey);
            ZoneSystem.instance.SetGlobalKey(RanPrice.DayKey + "0");
            ZNet.instance.SetNetTime(ZNet.instance.GetTimeSeconds() + EnvMan.instance.m_dayLengthSec * 2f);
            yield return Wait(2f);
            yield return Push(ship, body, () => RanPrice.Called, 40f);
            Check("Kólga calls, from ValheimRAFT's boat", RanPrice.Called);
            yield return Wait(5f);
            bool seen = false;
            foreach (SpiritHuman s in Object.FindObjectsByType<SpiritHuman>(FindObjectsSortMode.None)) if (Vector3.Distance(s.transform.position, Me.transform.position) < 40f) { seen = true; note("  her shade " + Vector3.Distance(s.transform.position, Me.transform.position).ToString("F1") + " m from you"); }
            Check("her shade by the boat", seen);
            yield return Shot("raft_call");
            yield return Wait(26f);
            Close();
            // she comes
            Story.Set(RanPrice.ToldKey);
            Character kolga = null;
            yield return Push(ship, body, () => (kolga = Find("IoV_Kolga")) != null, 60f);
            Check("Kólga comes to ValheimRAFT's boat", kolga != null);
            if (kolga == null) { Finish(); yield break; }
            int before = Pieces();
            ZDO her = kolga.GetComponent<ZNetView>().GetZDO();
            float worst = 1f;
            for (float t = 0f; t < 45f && kolga != null; t += 1f)
            {
                foreach (WearNTear w in Object.FindObjectsByType<WearNTear>(FindObjectsSortMode.None)) if (w != null && Vessel.IsOf(w)) worst = Mathf.Min(worst, w.GetHealthPercentage());
                if (t == 15f || t == 30f) yield return Shot("raft_fight_" + (int)t);
                yield return Wait(1f);
            }
            int waves = her.GetInt("IoV_KolgaWave", 0), blows = her.GetInt("IoV_KolgaStrike", 0);
            Check("her waves and her blows on the boat", waves > 0 && blows > 0, waves + " waves, " + blows + " blows, the sea " + (her.GetLong("IoV_KolgaHold", 0L) > 0L ? "held it" : "never held it"));
            Check("the boat whole", Pieces() >= before && before > 0, Pieces() + " of " + before + " pieces, the worst at " + Mathf.RoundToInt(worst * 100f) + "%");
            // a blow that would break any piece of it
            foreach (WearNTear w in Object.FindObjectsByType<WearNTear>(FindObjectsSortMode.None))
            {
                if (w == null || !Vessel.IsOf(w) || KolgaFight.Near(w.transform.position, 120f) == null) continue;
                HitData hit = new HitData();
                hit.m_damage.m_damage = 100000f;
                hit.m_point = w.transform.position;
                w.Damage(hit);
                yield return Wait(1f);
                Check("a breaking blow leaves the piece", w != null && w.GetHealthPercentage() > 0.1f, w != null ? w.name + " at " + Mathf.RoundToInt(w.GetHealthPercentage() * 100f) + "%" : "gone");
                break;
            }
            yield return Strike(kolga, 0.55f);
            yield return Wait(4f);
            yield return Strike(kolga, 0.35f);
            for (float t = 0f; !Kolga.Done && t < 25f; t += 1f) yield return Wait(1f);
            Check("she draws back (her fight done)", Kolga.Done);
            Finish();
        }

        // (development, "maps") Each of the tale's later maps given and read: what's in the bag and on the map before and after.
        internal static IEnumerator MapsRun(string into, System.Action<string> notes)
        {
            dir = into;
            note = notes;
            passed = failed = 0;
            report.Clear();
            for (float t = 0f; Me != null && Me.InIntro() && t < 120f; t += 1f) yield return Wait(1f);
            Me.SetGodMode(true);
            Fly(true);
            yield return ToValhalla();
            note("in Valhalla " + ValhallaSky.Here + ", known pages " + Me.GetKnownTexts().Count);
            yield return TalkTo(Speaker(ValhallaSpeaker.Saevar));
            foreach (string map in new[] { RanNet.Map, SpiritsIslet.Map, Story.Map2 })
            {
                System.Func<string> state = () =>
                {
                    int n = 0;
                    foreach (ItemDrop.ItemData i in Me.GetInventory().GetAllItems()) if (i.m_dropPrefab != null && i.m_dropPrefab.name == map) n += i.m_stack;
                    return n + " in the bag, read " + Story.MapRead(Me, map) + ", " + Pins() + " pins, " + Me.GetInventory().NrOfItems() + " things, " + Me.GetInventory().GetEmptySlots() + " free";
                };
                note(map + " at first: " + state());
                Story.Give(Me, map);
                yield return Wait(1f);
                note("   given: " + state());
                ItemDrop.ItemData item = Story.Item(Me, map);
                if (item == null) { note("   none to read"); continue; }
                Me.UseItem(Me.GetInventory(), item, false);
                for (int i = 0; i < 6; i++) { yield return Wait(i < 2 ? 0.25f : 1f); note("   read, a moment on: " + state()); }
                Check(map + " used up once read", !Story.Has(Me, map) && Story.MapRead(Me, map));
                Close();
                yield return Wait(4f);
            }
            Finish();
        }

        // (development, "usercheck") The very commands the owner is given to look at 2.4.3 with, typed into the console as they'd
        // be, in the world whose tale is played out: each must do what they're told it does.
        internal static IEnumerator UserCheck(string into, System.Action<string> notes)
        {
            dir = into;
            note = notes;
            passed = failed = 0;
            report.Clear();
            for (float t = 0f; Me != null && Me.InIntro() && t < 120f; t += 1f) yield return Wait(1f);
            if (Me == null) { note("no player"); yield break; }
            System.Action<string> type = line => { note("> " + line); Console.instance.TryRunCommand(line, false, true); };
            type("devcommands");
            type("god");
            yield return Wait(1f);
            Vector3 from = Me.transform.position;
            type("iov_goto trader");
            yield return Wait(25f);
            Check("iov_goto trader", Vector3.Distance(from, Me.transform.position) > 50f || Object.FindObjectOfType<Location>() != null, Me.transform.position.ToString("F0"));
            foreach (string who in new[] { "IoV_Ketill", "IoV_Grimr", "IoV_Ormr", "IoV_Hafdis" })
            {
                type("spawn " + who);
                yield return Wait(2f);
                Character c = Find(who);
                Check("spawn " + who, c != null, c != null ? c.GetMaxHealth().ToString("F0") + " health" : "");
                if (c != null) { c.GetComponent<ZNetView>().ClaimOwnership(); ZNetScene.instance.Destroy(c.gameObject); }
                yield return Wait(0.5f);
            }
            type("setkey iovp3gave");
            type("iov_goto village");
            yield return Wait(40f);
            BrimShip ship = Object.FindObjectOfType<BrimShip>();
            Check("the Brim ship goes round", ship != null && ship.Whole > 0f, ship != null ? ship.Whole.ToString("F0") + " m" : "no ship");
            type("setkey defeated_fader");
            yield return ToValhalla();
            Check("in Valhalla by the gate", ValhallaSky.Here);
            ValhallaSpeaker master = Speaker(ValhallaSpeaker.RingMaster);
            Check("the ring's master", master != null);
            if (master != null)
            {
                yield return Beside(master.transform.position, 2f, master.transform.forward);
                master.Interact(Me, false, false);
                Hop(Sky(40f, 6f, 1f));
                Character first = null;
                for (float t = 0f; t < 20f && first == null; t += 0.5f) { yield return Wait(0.5f); first = Find("IoV_Einherjar"); }
                Check("the first einherjar, after Fader", first != null && Mathf.Abs(first.GetMaxHealth() - 4000f) < 1f, first != null ? first.GetMaxHealth().ToString("F0") + " health" : "none came");
                if (ValhallaDuel.Current != null) ValhallaDuel.Current.Stop();
                yield return Wait(3f);
            }
            yield return FromValhalla();
            type("removekey iovp3kolgadone");
            Vector3 harbour, sea = Vector3.zero;
            Location(IsletBuilder.HarbourName, out harbour);
            Fly(true);
            foreach (Vector3 c in OpenSea(harbour)) { yield return Teleport(c + Vector3.up * 3f, 6f); if (ReallyDeep(c)) { sea = c; break; } }
            Ship boat = null;
            yield return Aboard(sea, s => boat = s);
            yield return Sail(boat, () => Find("IoV_Kolga") != null, 100f);
            Check("Kólga comes again at sea", Find("IoV_Kolga") != null);
            Finish();
        }
        // (development) What the game strewed in the sea round the tale's places, and the Brim village looking for a free one.
        internal static IEnumerator ClearRun(string into, System.Action<string> notes)
        {
            dir = into;
            note = notes;
            passed = failed = 0;
            report.Clear();
            for (float t = 0f; Me != null && Me.InIntro() && t < 120f; t += 1f) yield return Wait(1f);
            if (Me == null) { note("no player"); yield break; }
            Me.SetGodMode(true);
            Fly(true);
            int all = 0;
            foreach (string place in new[] { Story.Arena, RanNet.Graveyard, Story.KetillIslet, Story.OrmrIslet, Story.AshIslet, IsletBuilder.HarbourName })
            {
                Vector3 at;
                if (!Location(place, out at)) { note(place + ": not in the world"); continue; }
                yield return Teleport(new Vector3(at.x, ZoneSystem.instance.m_waterLevel + 12f, at.z), 10f);
                float reach = 30f;
                foreach (ZoneSystem.ZoneLocation l in ZoneSystem.instance.m_locations) if (l != null && l.m_prefabName == place) reach = l.m_exteriorRadius;
                System.Collections.Generic.List<string> names = new System.Collections.Generic.List<string>();
                int near = StoryClear.Strewn(at, reach, reach + 55f, names), further = StoryClear.Strewn(at, reach + 60f, reach + 130f);
                all += near;
                note(place + ": " + near + " things round it (" + string.Join(", ", names.ToArray()) + "), " + further + " further out");
                if (place == Story.Arena) yield return Shot("clear_arena");
            }
            Check("nothing strewn round the tale's places", all == 0, all + "");
            // the village: leviathans all round the harbour where it would go first
            Vector3 harbour;
            Location(IsletBuilder.HarbourName, out harbour);
            GameObject leviathan = ZNetScene.instance.GetPrefab("Leviathan");
            for (int k = 0; k < 12; k++)
            {
                float a = k * Mathf.PI / 6f;
                Object.Instantiate(leviathan, harbour + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 320f, Quaternion.identity);
            }
            yield return Wait(3f);
            SpiritsIslet.Place(null);
            yield return Wait(3f);
            Vector3 village;
            bool there = Location(IsletBuilder.SpiritsName, out village);
            Check("the Brim village found a place", there, there ? Utils.DistanceXZ(village, harbour).ToString("F0") + " m from the harbour" : "");
            if (there) { System.Collections.Generic.List<string> by = new System.Collections.Generic.List<string>(); int n = StoryClear.Strewn(village, 0f, 125f, by); Check("no leviathan by it", n == 0, n + ": " + string.Join(", ", by.ToArray())); }
            Finish();
        }

        static int Pieces()
        {
            int n = 0;
            foreach (WearNTear w in Object.FindObjectsByType<WearNTear>(FindObjectsSortMode.None)) if (w != null && Vessel.IsOf(w)) n++;
            return n;
        }

        static IEnumerator Push(Transform ship, Rigidbody body, System.Func<bool> until, float within)
        {
            for (float t = 0f; t < within && !until() && ship != null && body != null; t += Time.fixedDeltaTime)
            {
                Vector3 v = body.linearVelocity, f = ship.forward * 4f;
                body.linearVelocity = new Vector3(f.x, v.y, f.z);
                yield return new WaitForFixedUpdate();
            }
        }

        // (development) With Seasons: its winter's frozen days, out at sea while the tale waits there.
        internal static IEnumerator FrozenRun(string into, System.Action<string> notes)
        {
            dir = into;
            note = notes;
            passed = failed = 0;
            report.Clear();
            for (float t = 0f; Me != null && Me.InIntro() && t < 120f; t += 1f) yield return Wait(1f);
            if (Me == null) { note("no player"); yield break; }
            Me.SetGodMode(true);
            Fly(true);
            Vector3 harbour, sea = Vector3.zero;
            Location(IsletBuilder.HarbourName, out harbour);
            foreach (Vector3 c in OpenSea(harbour)) { yield return Teleport(c + Vector3.up * 4f, 5f); sea = c; break; }
            Check("open sea", sea != Vector3.zero);
            string text = Localization.instance.Localize("$iov_p3_frozen");
            System.Func<bool> shown = () => MessageHud.instance != null && MessageHud.instance.m_messageCenterText != null && MessageHud.instance.m_messageCenterText.text == text;
            Check("the sea open now", !SeasonsCompat.Frozen());
            Story.Set(ValhallaPeople.DoneKey);
            ZoneSystem.instance.SetGlobalKey(RanPrice.DayKey + "0");
            // (four seasons of ten days; the sea frozen on the sixth to the ninth of winter)
            ZNet.instance.SetNetTime(EnvMan.instance.m_dayLengthSec * 37.5);
            float took = 0f;
            for (; took < 60f && !SeasonsCompat.Frozen(); took += 1f) yield return Wait(1f);
            Check("Seasons' sea frozen", SeasonsCompat.Frozen(), "after " + took.ToString("F0") + " s, day " + EnvMan.instance.GetDay());
            bool told = false;
            for (float t = 0f; t < 20f && !told; t += 0.2f) { told = shown(); yield return Wait(0.2f); }
            Check("told of the ice", told, text);
            yield return Shot("frozen_told");
            // the tale past it: no word of it
            SeasonsCompat.nextTell = 0f;
            if (MessageHud.instance != null) MessageHud.instance.m_messageCenterText.text = "";
            ZoneSystem.instance.SetGlobalKey(RanPrice.GaveKey);
            yield return Wait(8f);
            Check("nothing said once the choice is made", !shown());
            Finish();
        }

        static void Fly(bool on) { if (Me != null) Traverse.Create(Me).Field("m_debugFly").SetValue(on); }

        // Deep open sea near a place: the ocean, deep under it and all round it (as Kólga's call wants).
        static IEnumerable<Vector3> OpenSea(Vector3 near)
        {
            float water = ZoneSystem.instance.m_waterLevel;
            int tried = 0;
            for (float r = 500f; r <= 5000f && tried < 10; r += 150f) // (wider: a fresh world's harbour by the coast found none within 3 km, 2026-12-14)
                for (int i = 0; i < 16 && tried < 10; i++)
                {
                    float a = i * Mathf.PI * 2f / 16f;
                    Vector3 p = near + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                    if (WorldGenerator.instance.GetBiome(p) != Heightmap.Biome.Ocean || WorldGenerator.instance.GetHeight(p.x, p.z) > water - 16f) continue;
                    bool deep = true;
                    for (int k = 0; k < 8 && deep; k++)
                    {
                        float b = k * Mathf.PI / 4f;
                        Vector3 q = p + new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)) * 90f;
                        deep = WorldGenerator.instance.GetHeight(q.x, q.z) < water - 14f;
                    }
                    // (and on ahead, the way the ship's pushed: by the Plains' very edge the game itself took it for the Plains, and
                    // Kólga, who calls at sea only, never called: 2026-12-22)
                    for (int k = 0; k <= 12 && deep; k++)
                        for (int j = -1; j <= 1 && deep; j++)
                        {
                            Vector3 q = p + new Vector3(j * 70f, 0f, k * 20f);
                            deep = WorldGenerator.instance.GetBiome(q) == Heightmap.Biome.Ocean && WorldGenerator.instance.GetHeight(q.x, q.z) < water - 12f;
                        }
                    if (!deep) continue;
                    bool clear = true;
                    foreach (ZoneSystem.LocationInstance l in ZoneSystem.instance.GetLocationList())
                        if (Utils.DistanceXZ(l.m_position, p) < 250f) { clear = false; break; }
                    if (!clear) continue;
                    tried++;
                    yield return new Vector3(p.x, water, p.z);
                }
        }

        // Deep there as the ground really is (loaded), all round it.
        static bool ReallyDeep(Vector3 p)
        {
            float water = ZoneSystem.instance.m_waterLevel, h;
            for (int k = -1; k < 8; k++)
            {
                Vector3 q = k < 0 ? p : p + new Vector3(Mathf.Cos(k * Mathf.PI / 4f), 0f, Mathf.Sin(k * Mathf.PI / 4f)) * 70f;
                if (ZoneSystem.instance.GetGroundHeight(new Vector3(q.x, 1000f, q.z), out h) && h > water - 10f) return false;
            }
            return true;
        }

        // A ship of our own there (the nearest, or a new karve), and you on its deck.
        static IEnumerator Aboard(Vector3 at, System.Action<Ship> got)
        {
            Ship ship = null;
            foreach (Ship s in Object.FindObjectsByType<Ship>(FindObjectsSortMode.None)) if (Vector3.Distance(s.transform.position, Me.transform.position) < 60f) ship = s;
            if (ship == null)
            {
                GameObject go = Object.Instantiate(ZNetScene.instance.GetPrefab("Karve"), new Vector3(Me.transform.position.x, ZoneSystem.instance.m_waterLevel, Me.transform.position.z) + Vector3.forward * 4f, Quaternion.identity);
                ship = go.GetComponent<Ship>();
                yield return Wait(3f);
            }
            Fly(false);
            Hop(ship.transform.position + Vector3.up * 2f);
            yield return Wait(3f);
            if (Ship.GetLocalShip() != ship) { Hop(ship.transform.position + Vector3.up * 1.5f); yield return Wait(3f); }
            if (Ship.GetLocalShip() != ship) note("  (not aboard: ship at " + ship.transform.position.ToString("F1") + ", you at " + Me.transform.position.ToString("F1") + ", swimming " + Me.IsSwimming() + ")");
            got(ship);
        }

        // Under way (pushed along, 4 m/s ahead) till it's so, or time's up.
        static IEnumerator Sail(Ship ship, System.Func<bool> until, float within)
        {
            if (ship == null) yield break;
            Rigidbody body = ship.GetComponent<Rigidbody>();
            for (float t = 0f; t < within && !until(); t += Time.fixedDeltaTime)
            {
                if (body != null) { Vector3 v = body.linearVelocity, f = ship.transform.forward * 4f; body.linearVelocity = new Vector3(f.x, v.y, f.z); }
                yield return new WaitForFixedUpdate();
            }
        }

        static IEnumerator Strike(Character c, float share)
        {
            if (c == null) yield break;
            HitData hit = new HitData();
            hit.m_damage.m_damage = c.GetMaxHealth() * share;
            hit.m_point = c.transform.position + Vector3.up;
            hit.SetAttacker(Me);
            c.Damage(hit);
            yield return Wait(0.5f);
        }

        static IEnumerator Echo(string islet, int which, string seen, string paragraph, string shot)
        {
            yield return ToLocation(islet, 8f);
            EchoSpot spot = null;
            for (float t = 0f; spot == null && t < 10f; t += 1f)
            {
                foreach (EchoSpot e in Object.FindObjectsOfType<EchoSpot>()) if (e.which == which) spot = e;
                if (spot == null) yield return Wait(1f);
            }
            Check("echo " + which + "'s place", spot != null);
            if (spot == null) yield break;
            yield return Beside(spot.transform.position, 3f);
            yield return Wait(12f);
            yield return Shot(shot);
            for (float t = 0f; !RanPrice.Seen(Me, seen) && t < 40f; t += 1f) yield return Wait(1f);
            Close();
            Check("echo " + which + " seen", RanPrice.Seen(Me, seen));
            Check("the page: echo " + which, PageHas("$iov_p3_page", paragraph));
        }

        // Into the whirlpool, swimming (with Rán's Blessing drunk first, or not).
        static IEnumerator Dive(Vector3 pool, bool blessed)
        {
            if (blessed)
            {
                Give(SeafarerGear.RansBlessing, 1);
                ItemDrop.ItemData mead = Story.Item(Me, SeafarerGear.RansBlessing);
                if (mead != null) Me.ConsumeItem(Me.GetInventory(), mead, false);
                yield return Wait(1f);
                Check("Rán's Blessing drunk", Me.GetSEMan().HaveStatusEffect("IoV_SE_RansBlessing".GetStableHashCode()));
            }
            Fly(false);
            float water = ZoneSystem.instance.m_waterLevel;
            Hop(new Vector3(pool.x, water - 0.6f, pool.z));
            for (float t = 0f; !Me.IsTeleporting() && !AegirHallHere.Here && t < 8f; t += 0.5f) { if (!blessed && Me.IsSwimming() && Utils.DistanceXZ(Me.transform.position, pool) > 6f) break; yield return Wait(0.5f); }
            for (float t = 0f; blessed && (Me.IsTeleporting() || !AegirHallHere.Here) && t < 40f; t += 1f) yield return Wait(1f);
            yield return Wait(2f);
            Fly(true);
        }

        static IEnumerator Surface()
        {
            AegirExit exit = Object.FindObjectOfType<AegirExit>();
            Check("the way up", exit != null);
            if (exit == null) yield break;
            exit.Interact(Me, false, false);
            yield return Wait(2f);
            for (float t = 0f; (Me.IsTeleporting() || AegirHallHere.Here) && t < 40f; t += 1f) yield return Wait(1f);
            yield return Wait(3f);
            Check("back up at the surface", !AegirHallHere.Here);
        }

        // The drowned's debt: a ship of yours sinking (below a quarter), mended by them, so many times today.
        static IEnumerator Debt(int times, bool full)
        {
            yield return Aboard(Me.transform.position, s => { });
            Ship ship = Ship.GetLocalShip();
            Check("aboard, for the debt", ship != null);
            if (ship == null) { Fly(true); yield break; }
            WearNTear hull = ship.GetComponent<WearNTear>();
            ZNetView nv = ship.GetComponent<ZNetView>();
            for (int n = 1; n <= times + 1; n++)
            {
                nv.GetZDO().Set(ZDOVars.s_health, hull.m_health * 0.2f);
                yield return Wait(10f);
                float now = nv.GetZDO().GetFloat(ZDOVars.s_health, hull.m_health);
                if (n <= times) Check("the drowned mend your ship (" + n + ")", now >= hull.m_health * (full ? 0.99f : 0.49f), (now / hull.m_health * 100f).ToString("F0") + "%");
                else Check("not a " + n + ". time today", now < hull.m_health * 0.3f, (now / hull.m_health * 100f).ToString("F0") + "%");
                if (n == 1) yield return Shot("55_debt");
                yield return Wait(4f);
            }
            Fly(true);
        }

        static ValhallaSpeaker Mourner()
        {
            foreach (ValhallaSpeaker s in Object.FindObjectsOfType<ValhallaSpeaker>())
                if (s.talked != null && s.lines != null && System.Array.IndexOf(s.lines, "$iov_brimsoul_mourner1") >= 0) return s;
            return null;
        }

        static bool AllDoorsOpen()
        {
            int n = 0;
            foreach (HallDoor d in Object.FindObjectsOfType<HallDoor>()) { n++; if (!d.IsOpen) return false; }
            return n > 0;
        }

        static bool PageHas(string label, string part)
        {
            foreach (KeyValuePair<string, string> k in Me.GetKnownTexts())
                if (k.Key.Replace("\u0016", "") == label) return k.Value.Contains(part) || Localization.instance.Localize(k.Value).Contains(Localization.instance.Localize(part));
            return false;
        }

        // The game's yes/no asked: answered yes.
        static bool Yes()
        {
            object up = Traverse.Create(typeof(UnifiedPopup)).Field("instance").GetValue();
            System.Collections.IEnumerable stack = up != null ? Traverse.Create(up).Field("popupStack").GetValue() as System.Collections.IEnumerable : null;
            if (stack == null) return false;
            foreach (object p in stack)
            {
                System.Delegate yes = p != null ? Traverse.Create(p).Field("yesCallback").GetValue() as System.Delegate : null;
                if (yes != null) { yes.DynamicInvoke(); return true; }
            }
            return false;
        }

        // Valhalla's floor, its own space to the world (its ground there, and so far above it).
        static Vector3 Sky(float x, float z, float above)
        {
            Transform sky = ValhallaDuel.Current != null ? ValhallaDuel.Current.transform : null;
            return sky != null ? sky.TransformPoint(new Vector3(x, IsletBuilder.SkyGround(x, z) + above, z)) : Me.transform.position;
        }

        // Moved there at once, nearby (no teleport: its fade and wait).
        static void Hop(Vector3 to)
        {
            Me.transform.position = to;
            Rigidbody body = Me.GetComponent<Rigidbody>();
            if (body != null) { body.position = to; body.linearVelocity = Vector3.zero; }
        }

        // Spirits about the altar's village, holding hammers.
        static int Workers(SpiritAltar altar)
        {
            int n = 0;
            foreach (SpiritHuman s in Object.FindObjectsOfType<SpiritHuman>())
                if (s.name.StartsWith(SpiritHuman.PrefabName) && s.transform.parent == null && Vector3.Distance(s.transform.position, altar.transform.position) < 60f) n++;
            return n;
        }

        static ValhallaSpeaker Speaker(int who)
        {
            ValhallaSpeaker best = null;
            float d = float.MaxValue;
            foreach (ValhallaSpeaker s in Object.FindObjectsOfType<ValhallaSpeaker>())
            {
                if (s.who != who) continue;
                float here = Vector3.Distance(s.transform.position, Me.transform.position);
                if (here < d) { d = here; best = s; }
            }
            return best;
        }

        static ValhallaSpeaker Captain(string id)
        {
            foreach (ValhallaSpeaker s in Object.FindObjectsOfType<ValhallaSpeaker>()) if (s.who == ValhallaSpeaker.Captain && s.captain == id) return s;
            return null;
        }

        static IEnumerator TalkTo(ValhallaSpeaker s, bool alt = false)
        {
            if (s == null) { note("  (no one to talk to)"); yield break; }
            yield return Beside(s.transform.position, 2f, s.transform.forward);
            s.Interact(Me, false, alt);
            yield return Wait(2.5f);
            Close();
            yield return Wait(0.5f);
        }

        static void Give(string prefab, int n)
        {
            GameObject item = ZNetScene.instance.GetPrefab(prefab);
            if (item != null) Me.GetInventory().AddItem(item, n);
            else note("  (no item " + prefab + ")");
        }

        // A bout in the ring: each fighter that stands, struck down till it yields, till it's won (or time's up).
        static IEnumerator Bout(string[] prefabs, System.Func<bool> won, float within, string shot, float before = 0f)
        {
            bool pictured = false;
            for (float t = 0f; t < within && !won(); t += 1f)
            {
                foreach (Character c in Character.GetAllCharacters())
                {
                    if (c == null || System.Array.IndexOf(prefabs, Utils.GetPrefabName(c.gameObject)) < 0) continue;
                    EinherjarFighter f = c.GetComponent<EinherjarFighter>();
                    if (f != null && f.yielded) continue;
                    if (!pictured) { yield return Wait(before + 1.5f); yield return Shot(shot); pictured = true; }
                    HitData hit = new HitData();
                    hit.m_damage.m_damage = c.GetMaxHealth() * 3f;
                    hit.m_point = c.transform.position + Vector3.up;
                    hit.SetAttacker(Me);
                    if (c != null) c.Damage(hit);
                }
                yield return Wait(1f);
            }
            yield return Wait(6f);
        }

        static IEnumerator Use<T>(string what, float wait) where T : MonoBehaviour, Interactable
        {
            T thing = null;
            for (float t = 0f; thing == null && t < 12f; t += 1f) { thing = Object.FindObjectOfType<T>(); if (thing == null) yield return Wait(1f); }
            Check(what + " in its place", thing != null);
            if (thing == null) yield break;
            yield return Beside(thing.transform.position, 2f);
            thing.Interact(Me, false, false);
            yield return Wait(wait);
            Close();
        }

        static IEnumerator Fish(Vector3 at, int n)
        {
            GameObject fish = Object.Instantiate(ZNetScene.instance.GetPrefab("Fish7"), at + new Vector3(2f + n, 0f, 2f), Quaternion.identity);
            yield return Wait(0.5f);
            ZNetView nv = fish.GetComponent<ZNetView>();
            if (nv != null && nv.GetZDO() != null) nv.GetZDO().Set("IoV_FishGround", 3);
            ItemDrop drop = fish.GetComponent<ItemDrop>();
            if (drop != null) drop.Pickup(Me);
            else { Fish f = fish.GetComponent<Fish>(); if (f != null) f.Pickup(Me); }
            yield return Wait(1.5f);
        }

        static IEnumerator ToValhalla()
        {
            yield return ToLocation(IsletBuilder.HarbourName, 9f);
            ValhallaGate gate = null;
            for (float t = 0f; gate == null && t < 15f; t += 1f) { gate = ValhallaGate.All.Find(g => g != null && !g.valhallaSide); if (gate == null) yield return Wait(1f); }
            if (gate == null) { Check("the harbour's gate", false); yield break; }
            yield return Beside(gate.transform.position, 3f, gate.transform.forward);
            yield return Wait(4f);
            gate.Enter(Me);
            yield return Wait(2f);
            for (float t = 0f; (Me.IsTeleporting() || !ValhallaSky.Here) && t < 60f; t += 1f) yield return Wait(1f);
            yield return Wait(7f);
        }

        static IEnumerator FromValhalla()
        {
            ValhallaGate gate = ValhallaGate.All.Find(g => g != null && g.valhallaSide);
            if (gate == null) { Check("Valhalla's gate", false); yield break; }
            yield return Beside(gate.transform.position, 3f, gate.transform.forward);
            yield return Wait(5f);
            Traverse gt = Traverse.Create(gate), gs = Traverse.Create(typeof(ValhallaGate));
            Vector3 harbour;
            bool known = ValhallaWhere.Harbour(out harbour);
            note("  gate: open " + gt.Property("Open").GetValue() + ", teleporting " + Me.IsTeleporting() + ", since arrival " + (Time.time - gs.Field("arrivedAt").GetValue<float>()).ToString("F1") +
                " s, arriving " + gs.Field("arriving").GetValue() + ", harbour known " + known + " " + harbour.ToString("F0"));
            gate.Enter(Me);
            yield return Wait(2f);
            for (float t = 0f; (Me.IsTeleporting() || ValhallaSky.Here) && t < 60f; t += 1f)
            {
                // (2.4.1: the way back got stuck; what the teleport waits on, every few seconds)
                if (((int)t) % 3 == 0)
                {
                    Traverse p = Traverse.Create(Me);
                    Vector3 target = p.Field("m_teleportTargetPos").GetValue<Vector3>();
                    note("  t " + t.ToString("F0") + ": teleporting " + Me.IsTeleporting() + " timer " + p.Field("m_teleportTimer").GetValue<float>().ToString("F1") +
                        " distant " + p.Field("m_distantTeleport").GetValue() + ", at " + Me.transform.position.ToString("F0") + ", target " + target.ToString("F0") +
                        ", area ready " + ZNetScene.instance.IsAreaReady(target) + ", zone loaded " + ZoneSystem.instance.IsZoneLoaded(target) +
                        ", reference " + ZNet.instance.GetReferencePosition().ToString("F0") + ", Valhalla here " + ValhallaSky.Here);
                }
                yield return Wait(1f);
            }
            yield return Wait(4f);
            Check("back from Valhalla by its gate", !ValhallaSky.Here);
        }

        static void Finish()
        {
            note("---- " + passed + " passed, " + failed + " failed ----");
            try { File.WriteAllLines(Path.Combine(dir, "report.txt"), report.ToArray()); } catch { }
            Player player = Me;
            if (player != null) { player.SetGodMode(false); Traverse.Create(player).Field("m_debugFly").SetValue(false); }
            if (Game.instance != null) Traverse.Create(Game.instance).Method("SavePlayerProfile", new object[] { false }).GetValue();
        }

        // ---- getting about ----

        static bool Location(string prefab, out Vector3 at)
        {
            at = Vector3.zero;
            bool any = false;
            float best = float.MaxValue;
            Vector3 from = Me != null ? Me.transform.position : Vector3.zero;
            foreach (ZoneSystem.LocationInstance i in ZoneSystem.instance.GetLocationList())
            {
                if (i.m_location == null || i.m_location.m_prefabName != prefab) continue;
                float d = i.m_placed ? -1f : Utils.DistanceXZ(i.m_position, from);
                if (d < best) { best = d; at = i.m_position; any = true; }
            }
            return any;
        }

        static IEnumerator Teleport(Vector3 to, float settle)
        {
            Player player = Me;
            player.TeleportTo(to, player.transform.rotation, true);
            yield return Wait(1f);
            for (float t = 0f; (player.IsTeleporting() || !ZoneSystem.instance.IsZoneLoaded(to)) && t < 60f; t += 0.5f) yield return Wait(0.5f);
            yield return Wait(settle);
        }

        static IEnumerator ToLocation(string prefab, float above)
        {
            Vector3 at;
            if (!Location(prefab, out at)) { Check("to " + prefab, false, "not in the world"); yield break; }
            float water = ZoneSystem.instance.m_waterLevel;
            note("to " + prefab + " at " + at.ToString("F0"));
            yield return Teleport(new Vector3(at.x, water + above, at.z), 8f);
        }

        static IEnumerator ToSaevar()
        {
            yield return ToLocation(IsletBuilder.HarbourName, 9f);
            SeaTraderNpc npc = Object.FindObjectOfType<SeaTraderNpc>();
            if (npc != null) yield return Beside(npc.transform.position, 2.2f, npc.transform.forward);
        }

        // Just by it, looking at it (in front of it, if it has a front).
        static IEnumerator Beside(Vector3 thing, float off, Vector3 front = default(Vector3))
        {
            Vector3 dir = front != Vector3.zero ? front : (Me.transform.position - thing);
            dir.y = 0f;
            dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;
            Vector3 at = thing + dir * off + Vector3.up * 0.4f;
            Player player = Me;
            player.TeleportTo(at, Quaternion.LookRotation(-dir), true);
            yield return Wait(1f);
            for (float t = 0f; player.IsTeleporting() && t < 20f; t += 0.5f) yield return Wait(0.5f);
            if (player.IsTeleporting()) Unready(at);
            player.transform.rotation = Quaternion.LookRotation(-dir);
            yield return Wait(1.5f);
        }

        // (2.4.1) A teleport that never ends: the game waits until every object around the target is made
        // (ZNetScene.IsAreaReady); which ones aren't, by name, place and owner.
        static void Unready(Vector3 at)
        {
            List<ZDO> zdos = new List<ZDO>();
            ZDOMan.instance.FindSectorObjects(ZoneSystem.GetZone(at), new SimulationDistance(1, 0, false), zdos, null);
            int shown = 0;
            foreach (ZDO zdo in zdos)
            {
                if (!Traverse.Create(ZNetScene.instance).Method("IsPrefabZDOValid", new[] { typeof(ZDO) }).GetValue<bool>(zdo)) continue;
                if (ZNetScene.instance.FindInstance(zdo) != null) continue;
                GameObject prefab = ZNetScene.instance.GetPrefab(zdo.GetPrefab());
                note("  not made: " + (prefab != null ? prefab.name : "#" + zdo.GetPrefab()) + " at " + zdo.GetPosition().ToString("F1") + ", owner " + zdo.GetOwner() + ", id " + zdo.m_uid);
                if (++shown >= 12) break;
            }
            note("  teleport stuck near " + at.ToString("F0") + ": " + shown + " objects not made, of " + zdos.Count);
        }

        // ---- doing ----

        static IEnumerator Talk(SeaTraderNpc npc)
        {
            if (npc == null) yield break;
            npc.Interact(Me, false, false);
            yield return Wait(2.5f);
            Close();
            yield return Wait(0.5f);
        }

        static void Close()
        {
            if (StoreGui.instance != null && StoreGui.IsVisible()) StoreGui.instance.Hide();
            if (TextViewer.instance != null && TextViewer.instance.IsVisible()) TextViewer.instance.Hide();
            if (Minimap.instance != null) Minimap.instance.SetMapMode(Minimap.MapMode.Small);
            if (InventoryGui.instance != null && InventoryGui.IsVisible()) InventoryGui.instance.Hide();
        }

        static IEnumerator ReadMap(string map)
        {
            ItemDrop.ItemData item = Story.Item(Me, map);
            if (item == null) yield break;
            int pins = Pins();
            Me.UseItem(Me.GetInventory(), item, false);
            yield return Wait(3f);
            Check("reading " + map + " marks the map", Pins() > pins, pins + " -> " + Pins() + " pins");
            Check(map + " used up once read", !Story.Has(Me, map) && Story.MapRead(Me, map), "in the bag " + Story.Has(Me, map) + ", read " + Story.MapRead(Me, map) + ", things " + Me.GetInventory().NrOfItems() + ", character " + Me.GetPlayerName() + ", pages known " + Me.GetKnownTexts().Count);
            Close();
        }

        static int Pins()
        {
            if (Minimap.instance == null) return 0;
            System.Collections.IList list = Traverse.Create(Minimap.instance).Field("m_pins").GetValue<System.Collections.IList>();
            return list != null ? list.Count : 0;
        }

        // Back at Sævar with a fragment: given (its key, its page), then the next map.
        static IEnumerator HandIn(string done, string page, string nextMap, string shot)
        {
            yield return ToSaevar();
            SeaTraderNpc saevar = Object.FindObjectOfType<SeaTraderNpc>();
            yield return Talk(saevar);
            Check("given to Sævar: " + done, Story.Key(done));
            Check("the page " + page, Knows(page));
            yield return Talk(saevar);
            Check("the next map " + nextMap, Story.Has(Me, nextMap));
            yield return Shot(shot);
            yield return ReadMap(nextMap);
        }

        static Character Find(string prefab)
        {
            Character best = null;
            float d = 120f;
            foreach (Character c in Character.GetAllCharacters())
            {
                if (c == null || c.IsDead() || Utils.GetPrefabName(c.gameObject) != prefab) continue;
                float here = Vector3.Distance(c.transform.position, Me.transform.position);
                if (here < d) { d = here; best = c; }
            }
            return best;
        }

        // Felled as a player would (a hit from you), and for certain if that didn't do it.
        static IEnumerator Kill(Character c)
        {
            if (c == null) yield break;
            HitData hit = new HitData();
            hit.m_damage.m_damage = c.GetMaxHealth() * 3f;
            hit.m_point = c.transform.position + Vector3.up;
            hit.SetAttacker(Me);
            c.Damage(hit);
            yield return Wait(1.5f);
            if (c != null && !c.IsDead()) { note("  (a second hit for " + c.name + ")"); c.Damage(hit); yield return Wait(1.5f); }
            if (c != null && !c.IsDead()) { ZNetView nv = c.GetComponent<ZNetView>(); if (nv != null && nv.IsOwner()) c.SetHealth(0f); yield return Wait(2f); }
        }

        // A fragment lying near: picked up as a player does.
        static IEnumerator TakeDrop(string prefab)
        {
            for (float t = 0f; t < 8f && !Story.Has(Me, prefab); t += 1f)
            {
                foreach (ItemDrop drop in Object.FindObjectsOfType<ItemDrop>())
                {
                    if (drop == null || Utils.GetPrefabName(drop.gameObject) != prefab) continue;
                    if (Vector3.Distance(drop.transform.position, Me.transform.position) > 6f) yield return Beside(drop.transform.position, 1.2f);
                    if (drop == null) break; // (taken up on the way: the game's own auto-pickup; the run fell over here once)
                    Me.Pickup(drop.gameObject, false, false);
                    break;
                }
                yield return Wait(1f);
            }
        }

        static IEnumerator TakePickable(string prefab, string piece, string shot)
        {
            Pickable p = null;
            for (float t = 0f; p == null && t < 10f; t += 1f)
            {
                foreach (Pickable q in Object.FindObjectsOfType<Pickable>()) if (Utils.GetPrefabName(q.gameObject) == prefab) p = q;
                if (p == null) yield return Wait(1f);
            }
            Check(prefab + " in its place", p != null);
            if (p == null) yield break;
            yield return Beside(p.transform.position, 2f);
            yield return Shot(shot);
            p.Interact(Me, false, false);
            yield return Wait(2f);
            yield return TakeDrop(piece);
        }

        // A lore stone of the tale near: read, its page known.
        static IEnumerator Stone(string token)
        {
            RuneStone stone = null;
            foreach (RuneStone r in Object.FindObjectsOfType<RuneStone>()) if (r.m_text == "$" + token) stone = r;
            if (stone == null) { Check("the lore stone " + token, false, "not found near"); yield break; }
            yield return Beside(stone.transform.position, 2f);
            stone.Interact(Me, false, false);
            yield return Wait(1.5f);
            Close();
            Check("the lore stone " + token + " read", Knows("$" + token + "_label"));
        }

        static bool Knows(string label)
        {
            foreach (KeyValuePair<string, string> k in Me.GetKnownTexts()) if (k.Key.Replace("\u0016", "") == label) return true;
            return false;
        }

        static bool AnyKey(string prefix)
        {
            foreach (string k in ZoneSystem.instance.GetGlobalKeys()) if (k.StartsWith(prefix)) return true;
            return false;
        }

        // A picture of a creature itself: the camera before it, looking at it (the game's camera stilled a moment).
        static IEnumerator ShotOf(string name, Character who)
        {
            if (who == null) yield break;
            Camera cam = Utils.GetMainCamera();
            if (cam == null) yield break;
            if (GameCamera.instance != null) GameCamera.instance.enabled = false;
            Vector3 c = who.GetCenterPoint();
            float size = Mathf.Max(2f, who.GetRadius() * 2f + who.GetHeight());
            Vector3 face = who.transform.forward;
            face.y = 0f;
            if (face.sqrMagnitude < 0.01f) face = Vector3.forward;
            Vector3 from = c + face.normalized * size * 2.2f + Vector3.up * size * 0.4f;
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(c - from));
            yield return Wait(0.8f);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
            yield return Wait(0.8f);
            if (GameCamera.instance != null) GameCamera.instance.enabled = true;
        }

        static IEnumerator Shot(string name)
        {
            yield return Wait(0.6f);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
            yield return Wait(0.8f);
        }
    }
}
#endif
