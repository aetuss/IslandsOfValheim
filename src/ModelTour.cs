#if IOV_DEV
using System.Collections;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using UnityEngine;

namespace IslandsOfValheim
{
    // Development only (AutoTour's "models"): our own models as the game shows them, without anyone at the keyboard.
    // Their icons in the inventory; each laid on the ground before the character, by day and by night, a few of the
    // game's own things beside them to compare; the vest, trousers and hat worn (standing, crouched, from about);
    // each thing that can be held or worn, held or worn. Then all of it undone: what was laid down taken away, what
    // was given taken back, what the character wore worn again, the character where it stood, the time of day its
    // own, and saved.
    static class ModelTour
    {
        static readonly string[] Ours =
        {
            SeafarerGear.Hat, SeafarerGear.Vest, SeafarerGear.Trousers, SeafarerGear.Caulk, SeafarerGear.Lure,
            SeafarerGear.StormMead, SeafarerGear.RansBlessing, SeafarerGear.SaltedFish, SeafarerGear.Hardtack,
            Story.StormGlass, Story.SerpentCharm, Story.GullFeather, Story.BrimHeart, Story.BrimOil, Story.AshTar,
            Story.Piece1, Story.Piece2, Story.Piece3, Story.Piece4, Story.Piece5, Story.Piece6,
            Hermod.Shoe, Hermod.Honey, Hermod.Flask, SeaChart.PrefabName, ValhallaFeast.Meat,
        };

        // the game's own, beside ours on the ground (how big, how bright, how coloured theirs are)
        static readonly string[] Theirs = { "MeadHealthMinor", "CookedMeat", "FishCooked", "Bread", "Hammer", "ArmorLeatherChest", "HelmetLeather", "Honey" };

        static System.Action<string> note;
        static List<ItemDrop.ItemData> before; // (what the character carried: used as it is, never taken away)
        static string into;
        static Camera cam;

        // (only: "models", or "models -unset:key1,key2" to take world keys away first: what an earlier tour left)
        internal static IEnumerator Run(string dir, System.Action<string> notes, string only)
        {
            into = dir;
            note = notes;
            Player player = Player.m_localPlayer;
            if (player == null || ObjectDB.instance == null || ZNetScene.instance == null) { note("no player"); yield break; }
            int unset = only.IndexOf("-unset:");
            if (unset >= 0)
                foreach (string key in only.Substring(unset + 7).Split(','))
                    if (key.Trim() != "") { note("unset " + key.Trim() + " (it was " + ZoneSystem.instance.GetGlobalKey(key.Trim()) + ")"); ZoneSystem.instance.RemoveGlobalKey(key.Trim()); }
            // (the world's keys as they are: carrying the tale's fragments marks them found in it, Story.Track; undone at the end)
            List<string> keys = new List<string>(ZoneSystem.instance.GetGlobalKeys());
            Inventory inventory = player.GetInventory();
            Vector3 stood = player.transform.position;
            Quaternion turned = player.transform.rotation;
            before = new List<ItemDrop.ItemData>(inventory.GetAllItems());
            List<ItemDrop.ItemData> wore = new List<ItemDrop.ItemData>(inventory.GetEquippedItems());
            note("the character at " + stood.ToString("F1") + ", " + before.Count + " things carried, " + wore.Count + " worn, " + inventory.GetEmptySlots() + " slots free");
            Day(0.5f);

            // 1) the icons, in the inventory: as many at a time as there's room for
            int shown = 0, page = 0;
            while (shown < Ours.Length)
            {
                List<ItemDrop.ItemData> given = new List<ItemDrop.ItemData>();
                int start = shown;
                while (shown < Ours.Length)
                {
                    GameObject prefab = ObjectDB.instance.GetItemPrefab(Ours[shown]);
                    if (prefab == null) { note("no item " + Ours[shown]); shown++; continue; }
                    if (!inventory.CanAddItem(prefab, 1)) break;
                    ItemDrop.ItemData item = Add(inventory, prefab);
                    if (item != null) given.Add(item);
                    shown++;
                }
                if (shown == start) { note("no room in the inventory for the icons"); break; }
                yield return Wait(1f);
                Quiet();
                InventoryGui.instance.Show(null, 1);
                yield return Wait(1.5f);
                Quiet();
                yield return Wait(0.3f);
                Shoot("icons_" + page++);
                yield return Wait(0.8f);
                InventoryGui.instance.Hide();
                foreach (ItemDrop.ItemData item in given) Take(inventory, item);
                yield return Wait(0.5f);
            }

            // the rest with no HUD and the game's camera stilled
            HideHud(true);
            GameCamera.instance.enabled = false;
            cam = Utils.GetMainCamera();
            Vector3 fwd = player.transform.forward;
            fwd.y = 0f;
            fwd = fwd.sqrMagnitude > 0.01f ? fwd.normalized : Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);

            // 2) laid on the ground before the character: ours in three rows, theirs in a fourth
            List<GameObject> laid = new List<GameObject>();
            List<string> names = new List<string>();
            List<string> all = new List<string>(Ours);
            all.AddRange(Theirs);
            for (int i = 0; i < all.Count; i++)
            {
                GameObject prefab = ObjectDB.instance.GetItemPrefab(all[i]);
                if (prefab == null) { note("no item " + all[i]); continue; }
                int row = i < Ours.Length ? i / 9 : 3, col = i < Ours.Length ? i % 9 : i - Ours.Length;
                Vector3 at = stood + fwd * (2.5f + row * 1.3f) + right * ((col - 4f) * 0.9f);
                at.y = Ground(at, stood.y) + 0.25f;
                GameObject made = Object.Instantiate(prefab, at, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                laid.Add(made);
                names.Add(all[i]);
            }
            yield return Wait(5f); // (fallen and settled)
            Vector3 middle = stood + fwd * 4.4f;
            middle.y = Ground(middle, stood.y);
            for (int night = 0; night < 2; night++)
            {
                Day(night == 0 ? 0.5f : 0.02f);
                yield return Wait(3f);
                string when = night == 0 ? "day" : "night";
                yield return Look("ground_" + when + "_all", middle - fwd * 6.5f + Vector3.up * 4.2f, middle);
                yield return Look("ground_" + when + "_low", middle - fwd * 5f + Vector3.up * 1.2f, middle + Vector3.up * 0.2f);
                for (int i = 0; i < laid.Count; i++)
                {
                    if (laid[i] == null) { note(names[i] + " is gone from the ground"); continue; }
                    if (night == 1 && i >= Ours.Length) continue;
                    // (from 3 m off and 1.8 m up, zoomed in: a camera low and near went under the shore's water, and
                    // the game's own things' bounds hold far-off parts, so where the item stands is looked at)
                    Bounds b = BoundsOf(laid[i]);
                    float size = Mathf.Clamp(Mathf.Max(b.size.x, b.size.y, b.size.z), 0.2f, 1f);
                    Vector3 c = laid[i].transform.position + Vector3.up * 0.05f;
                    if (night == 0) note(names[i] + ": " + b.size.ToString("F2") + " big");
                    yield return Look("ground_" + when + "_" + Short(names[i]), c - fwd * 2.6f + right * 1.2f + Vector3.up * 1.8f, c, Zoom(size * 1.5f, 3.4f));
                }
            }
            Day(0.5f);
            foreach (GameObject g in laid) if (g != null) ZNetScene.instance.Destroy(g);

            // 3) the vest, trousers and hat worn
            List<ItemDrop.ItemData> mine = new List<ItemDrop.ItemData>();
            foreach (string wear in new[] { SeafarerGear.Vest, SeafarerGear.Trousers, SeafarerGear.Hat })
            {
                GameObject prefab = ObjectDB.instance.GetItemPrefab(wear);
                if (prefab == null) { note("no item " + wear); continue; }
                ItemDrop.ItemData item = Add(inventory, prefab);
                if (item == null) continue;
                mine.Add(item);
                note(wear + " worn: " + player.EquipItem(item, false));
            }
            yield return Wait(2f);
            player.transform.position = stood;
            Vector3 body = stood + Vector3.up * 1.05f;
            Vector3 pf = player.transform.forward, pr = player.transform.right;
            for (int night = 0; night < 2; night++)
            {
                Day(night == 0 ? 0.5f : 0.02f);
                yield return Wait(2f);
                string when = night == 0 ? "day" : "night";
                yield return Look("worn_" + when + "_front", body + pf * 2.4f + Vector3.up * 0.3f, body);
                if (night == 1) continue;
                yield return Look("worn_front_left", body + (pf - pr).normalized * 2.2f + Vector3.up * 0.2f, body);
                yield return Look("worn_side", body + pr * 2.4f + Vector3.up * 0.2f, body);
                yield return Look("worn_back", body - pf * 2.4f + Vector3.up * 0.3f, body);
                yield return Look("worn_back_right", body + (pr - pf).normalized * 2.2f + Vector3.up * 0.4f, body);
                // (close ones from 3 m off, zoomed in: the game hides the character with the camera within 2 m of it)
                yield return Look("worn_collar", body + pf * 3f + Vector3.up * 0.6f, body + Vector3.up * 0.45f, Zoom(0.75f, 3f));
                yield return Look("worn_collar_back", body - pf * 3f + Vector3.up * 0.7f, body + Vector3.up * 0.45f, Zoom(0.75f, 3f));
                yield return Look("worn_head", body + (pf + pr * 0.5f).normalized * 3f + Vector3.up * 0.9f, body + Vector3.up * 0.75f, Zoom(0.6f, 3f));
                yield return Look("worn_chest", body + (pf - pr * 0.4f).normalized * 3f + Vector3.up * 0.3f, body + Vector3.up * 0.15f, Zoom(1f, 3f));
                yield return Look("worn_legs", body + pf * 3f - Vector3.up * 0.2f, body - Vector3.up * 0.5f, Zoom(1.1f, 3f));
                yield return Look("worn_legs_back", body - pf * 3f - Vector3.up * 0.2f, body - Vector3.up * 0.5f, Zoom(1.1f, 3f));
                yield return Look("worn_legs_side", body + pr * 3f - Vector3.up * 0.2f, body - Vector3.up * 0.5f, Zoom(1.1f, 3f));
                yield return Look("worn_below", body + pf * 2.6f - Vector3.up * 0.95f, body - Vector3.up * 0.15f, Zoom(1.1f, 2.8f));
                Traverse.Create(player).Field("m_crouchToggled").SetValue(true);
                yield return Wait(1.5f);
                yield return Look("worn_crouch_front", body + (pf + pr * 0.4f).normalized * 3f, body - Vector3.up * 0.3f, Zoom(1.6f, 3f));
                yield return Look("worn_crouch_back", body - (pf + pr * 0.4f).normalized * 3f, body - Vector3.up * 0.3f, Zoom(1.6f, 3f));
                yield return Look("worn_crouch_legs", body + (pf - pr * 0.5f).normalized * 3f - Vector3.up * 0.3f, body - Vector3.up * 0.55f, Zoom(1f, 3f));
                Traverse.Create(player).Field("m_crouchToggled").SetValue(false);
                yield return Wait(1f);
            }
            Day(0.5f);

            // 4) each thing that can be held or worn otherwise, in turn
            foreach (string held in new[] { SeafarerGear.Caulk, SeafarerGear.Lure, Hermod.Shoe, Hermod.Flask, Story.StormGlass, Story.SerpentCharm, Story.GullFeather, Story.BrimHeart, Story.BrimOil, SeaChart.PrefabName })
            {
                GameObject prefab = ObjectDB.instance.GetItemPrefab(held);
                if (prefab == null) { note("no item " + held); continue; }
                ItemDrop.ItemData item = Add(inventory, prefab);
                if (item == null) continue;
                bool on = player.EquipItem(item, false);
                if (on)
                {
                    yield return Wait(1.5f);
                    note(held + " worn, as " + item.m_shared.m_itemType);
                    yield return Look("held_" + Short(held) + "_front", body + (pf + pr * 0.6f).normalized * 3f + Vector3.up * 0.2f, body, Zoom(1.5f, 3f));
                    yield return Look("held_" + Short(held) + "_back", body - (pf - pr * 0.6f).normalized * 3f + Vector3.up * 0.2f, body, Zoom(1.5f, 3f));
                    player.UnequipItem(item, false);
                }
                else note(held + " isn't worn or held");
                Take(inventory, item);
                yield return Wait(0.5f);
            }

            // all of it undone
            foreach (ItemDrop.ItemData item in mine) { player.UnequipItem(item, false); Take(inventory, item); }
            foreach (ItemDrop.ItemData item in wore) if (inventory.ContainsItem(item) && !player.IsItemEquiped(item)) player.EquipItem(item, false);
            foreach (string key in ZoneSystem.instance.GetGlobalKeys())
                if (!keys.Contains(key)) { note("the world's key " + key + " taken away again"); ZoneSystem.instance.RemoveGlobalKey(key); }
            Traverse.Create(EnvMan.instance).Field("m_debugTimeOfDay").SetValue(false);
            player.transform.SetPositionAndRotation(stood, turned);
            GameCamera.instance.enabled = true;
            HideHud(false);
            yield return Wait(3f);
            List<string> left = new List<string>();
            foreach (ItemDrop.ItemData item in inventory.GetAllItems()) if (!before.Contains(item)) left.Add(item.m_dropPrefab != null ? item.m_dropPrefab.name : item.m_shared.m_name);
            note("undone: " + inventory.GetAllItems().Count + " things carried (" + before.Count + " before), " + inventory.GetEquippedItems().Count + " worn (" + wore.Count + " before)" + (left.Count > 0 ? "; left over: " + string.Join(", ", left.ToArray()) : ""));
            Traverse.Create(Game.instance).Method("SavePlayerProfile", new object[] { false }).GetValue();
        }

        // One of it in the inventory: the character's own if it carries one (a new one would go onto that stack,
        // and taking it away again would take the character's), else a new one.
        static ItemDrop.ItemData Add(Inventory inventory, GameObject prefab)
        {
            foreach (ItemDrop.ItemData own in inventory.GetAllItems()) if (own.m_dropPrefab != null && own.m_dropPrefab.name == prefab.name) return own;
            if (!inventory.CanAddItem(prefab, 1)) { note("no room for " + prefab.name); return null; }
            List<ItemDrop.ItemData> had = new List<ItemDrop.ItemData>(inventory.GetAllItems());
            inventory.AddItem(prefab, 1);
            foreach (ItemDrop.ItemData item in inventory.GetAllItems()) if (!had.Contains(item)) return item;
            note("couldn't add " + prefab.name);
            return null;
        }

        // The "new item" notes and the message in the middle away (they covered the inventory's icons)
        static void Quiet()
        {
            if (MessageHud.instance == null) return;
            Traverse hud = Traverse.Create(MessageHud.instance);
            hud.Method("ClearUnlockQueue").GetValue();
            System.Collections.IList shown = hud.Field("m_unlockMessages").GetValue() as System.Collections.IList;
            if (shown != null)
                for (int i = 0; i < shown.Count; i++)
                {
                    GameObject g = shown[i] as GameObject;
                    if (g != null) { Object.Destroy(g); shown[i] = null; }
                }
            TMPro.TMP_Text middle = hud.Field("m_messageCenterText").GetValue() as TMPro.TMP_Text;
            if (middle != null) middle.text = "";
        }

        static void Take(Inventory inventory, ItemDrop.ItemData item) { if (!before.Contains(item)) inventory.RemoveItem(item); }

        static void Day(float time)
        {
            if (EnvMan.instance == null) return;
            Traverse.Create(EnvMan.instance).Field("m_debugTimeOfDay").SetValue(true);
            Traverse.Create(EnvMan.instance).Field("m_debugTime").SetValue(time);
        }

        static void HideHud(bool hide)
        {
            if (Hud.instance == null) return;
            Traverse.Create(Hud.instance).Field("m_userHidden").SetValue(hide);
            GameObject root = Traverse.Create(Hud.instance).Field("m_rootObject").GetValue<GameObject>();
            if (root != null) root.SetActive(!hide);
        }

        static float Ground(Vector3 at, float otherwise)
        {
            RaycastHit hit;
            int mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain");
            if (Physics.Raycast(at + Vector3.up * 3f, Vector3.down, out hit, 8f, mask, QueryTriggerInteraction.Ignore)) return hit.point.y;
            return otherwise;
        }

        static Bounds BoundsOf(GameObject g)
        {
            Bounds b = new Bounds(g.transform.position, Vector3.one * 0.1f);
            bool any = false;
            foreach (Renderer r in g.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r is ParticleSystemRenderer) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return b;
        }

        static string Short(string prefab) { return prefab.StartsWith("IoV_") ? prefab.Substring(4) : "vanilla_" + prefab; }

        static IEnumerator Look(string name, Vector3 from, Vector3 at) { return Look(name, from, at, 0f); }

        // (fov: the camera's field of view for this one, 0 for the game's own)
        static IEnumerator Look(string name, Vector3 from, Vector3 at, float fov)
        {
            float own = cam.fieldOfView;
            if (fov > 0f) cam.fieldOfView = fov;
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
            yield return Wait(1.2f);
            Shoot(name);
            yield return Wait(0.6f);
            cam.fieldOfView = own;
        }

        // the field of view that fills the picture's height with something this tall, seen from this far
        static float Zoom(float tall, float away) { return Mathf.Clamp(2f * Mathf.Atan(tall * 0.5f / away) * Mathf.Rad2Deg, 4f, 60f); }

        static void Shoot(string name) { ScreenCapture.CaptureScreenshot(Path.Combine(into, name + ".png")); }

        static IEnumerator Wait(float seconds) { yield return new WaitForSecondsRealtime(seconds); }
    }
}
#endif
