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
            player.transform.rotation = Quaternion.LookRotation(-dir);
            yield return Wait(1.5f);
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
            Check(map + " kept after reading", Story.Has(Me, map));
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

        static IEnumerator Shot(string name)
        {
            yield return Wait(0.6f);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
            yield return Wait(0.8f);
        }
    }
}
#endif
