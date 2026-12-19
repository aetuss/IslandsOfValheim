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
            Hermod.Shoe, Hermod.Honey, Hermod.Flask, SeaChart.PrefabName, ValhallaFeast.Meat, SeafarerGear.Cape, Story.Harpoon,
            Story.Map1, Story.Map2, Story.Map3, Story.Map4, Story.Map5, Story.Map6, Story.Map7, RanNet.Map, SpiritsIslet.Map,
            BrokkrGoods.EinherjarHelm, BrokkrGoods.EinherjarChest, BrokkrGoods.EinherjarLegs, BrokkrGoods.EinherjarCape,
            BrokkrGoods.RavenHood, BrokkrGoods.RavenChest, BrokkrGoods.RavenLegs, BrokkrGoods.RavenCape,
        };

        // what is worn together, each set in its turn (its pictures named by it)
        static readonly string[][] Outfits =
        {
            new[] { "seafarer", SeafarerGear.Vest, SeafarerGear.Trousers, SeafarerGear.Hat, SeafarerGear.Cape },
            new[] { "einherjar", BrokkrGoods.EinherjarChest, BrokkrGoods.EinherjarLegs, BrokkrGoods.EinherjarHelm, BrokkrGoods.EinherjarCape },
            new[] { "raven", BrokkrGoods.RavenChest, BrokkrGoods.RavenLegs, BrokkrGoods.RavenHood, BrokkrGoods.RavenCape },
            // (the game's own capes, to weigh ours against: on its iron, and on our hauberk)
            new[] { "vanilla", "ArmorIronChest", "ArmorIronLegs", "HelmetIron", "CapeLinen" },
            new[] { "vanillacape", BrokkrGoods.EinherjarChest, BrokkrGoods.EinherjarLegs, "CapeDeerHide" },
        };

        // (only: "-only:word1,word2": only our things whose names hold one of the words, and only the sets so named)
        static List<string> words = new List<string>();
        static bool Wanted(string name)
        {
            if (words.Count == 0) return true;
            foreach (string w in words) if (name.ToLowerInvariant().Contains(w)) return true;
            return false;
        }

        // the game's own, beside ours on the ground (how big, how bright, how coloured theirs are)
        static readonly string[] Theirs = { "MeadHealthMinor", "CookedMeat", "FishCooked", "Bread", "Hammer", "ArmorLeatherChest", "HelmetLeather", "Honey", "CapeDeerHide", "SpearChitin" };

        static readonly string[][] Pairs =
        {
            new[] { SeafarerGear.Hardtack, "Bread" }, new[] { SeafarerGear.SaltedFish, "FishCooked" }, new[] { ValhallaFeast.Meat, "CookedMeat" },
            new[] { Hermod.Honey, "Honey" }, new[] { SeafarerGear.StormMead, "MeadHealthMinor" }, new[] { SeafarerGear.Caulk, "Hammer" },
            new[] { SeafarerGear.Vest, "ArmorLeatherChest" }, new[] { SeafarerGear.Hat, "HelmetLeather" },
            new[] { SeafarerGear.Cape, "CapeDeerHide" }, new[] { Story.Harpoon, "SpearChitin" },
        };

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
            words.Clear();
            int pick = only.IndexOf("-only:");
            if (pick >= 0)
                foreach (string w in only.Substring(pick + 6).Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries)[0].Split(','))
                    if (w.Trim() != "") words.Add(w.Trim().ToLowerInvariant());
            string[] ours = System.Array.FindAll(Ours, Wanted);
            // the game's own armour, its numbers (what ours is weighed against)
            foreach (GameObject g in ObjectDB.instance.m_items)
            {
                ItemDrop d = g != null ? g.GetComponent<ItemDrop>() : null;
                if (d == null || g.name.StartsWith("IoV_")) continue;
                ItemDrop.ItemData.SharedData s = d.m_itemData.m_shared;
                ItemDrop.ItemData.ItemType k = s.m_itemType;
                if (k != ItemDrop.ItemData.ItemType.Chest && k != ItemDrop.ItemData.ItemType.Legs && k != ItemDrop.ItemData.ItemType.Helmet && k != ItemDrop.ItemData.ItemType.Shoulder) continue;
                if (s.m_armor < 14f && k != ItemDrop.ItemData.ItemType.Shoulder) continue;
                note("vanilla " + g.name + " (" + k + "): armour " + s.m_armor + " +" + s.m_armorPerLevel + "/level to q" + s.m_maxQuality + ", weight " + s.m_weight + ", pace " + s.m_movementModifier + ", set " + s.m_setName + " " + (s.m_setStatusEffect != null ? s.m_setStatusEffect.name : "") + ", equip " + (s.m_equipStatusEffect != null ? s.m_equipStatusEffect.name : ""));
            }
            // the game's worn armour, its materials (how theirs shine: shader, maps, numbers), beside ours
            foreach (string name in new[] { "ArmorIronChest", "HelmetIron", "ArmorFlametalChest", "ArmorCarapaceChest", "ArmorPaddedCuirass", "HelmetPadded", "ArmorLeatherChest", BrokkrGoods.EinherjarChest, BrokkrGoods.EinherjarHelm })
            {
                GameObject g = ObjectDB.instance.GetItemPrefab(name);
                if (g == null) { note("materials: no " + name); continue; }
                foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true))
                    foreach (Material m in r.sharedMaterials)
                        if (m != null) note("materials " + name + " " + r.GetType().Name + " " + r.gameObject.name + ": " + Described(m));
            }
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
            // (the character in the sea, as iovtest wakes in iovada: nothing can be put on while swimming, and the first
            // 2.4.1 tour wore nothing; taken to the nearest flat dry land first)
            if (player.IsSwimming() || player.transform.position.y < ZoneSystem.instance.m_waterLevel + 0.5f)
            {
                Vector3 land;
                if (DryLand(player.transform.position, out land))
                {
                    note("in the sea: taken to dry land at " + land.ToString("F1"));
                    player.TeleportTo(land, player.transform.rotation, true);
                    yield return Wait(1f);
                    float waited = 0f;
                    while (player.IsTeleporting() && waited < 30f) { yield return Wait(0.5f); waited += 0.5f; }
                    yield return Wait(3f);
                    note("now at " + player.transform.position.ToString("F1") + (player.IsSwimming() ? ", still swimming" : ", on its feet"));
                    // (the tour's place is here now: its things laid down and the sets worn round it, not out at sea)
                    stood = player.transform.position;
                    turned = player.transform.rotation;
                }
                else note("in the sea, and no dry land found near");
            }
            Day(0.5f);

            // ("-capes": only the capes, put on and moved, and nothing else of the tour)
            if (only.Contains("-capes"))
            {
                List<ItemDrop.ItemData> tried = new List<ItemDrop.ItemData>();
                yield return Capes(player, inventory, tried);
                foreach (ItemDrop.ItemData item in tried) { player.UnequipItem(item, false); Take(inventory, item); }
                foreach (ItemDrop.ItemData item in wore) if (inventory.ContainsItem(item) && !player.IsItemEquiped(item)) player.EquipItem(item, false);
                Traverse.Create(EnvMan.instance).Field("m_debugTimeOfDay").SetValue(false);
                player.transform.SetPositionAndRotation(stood, turned);
                GameCamera.instance.enabled = true;
                HideHud(false);
                yield return Wait(3f);
                note("undone: " + inventory.GetAllItems().Count + " things carried (" + before.Count + " before), " + inventory.GetEquippedItems().Count + " worn (" + wore.Count + " before)");
                Traverse.Create(Game.instance).Method("SavePlayerProfile", new object[] { false }).GetValue();
                yield break;
            }

            // 1) the icons, in the inventory: as many at a time as there's room for
            int shown = 0, page = 0;
            while (shown < ours.Length)
            {
                List<ItemDrop.ItemData> given = new List<ItemDrop.ItemData>();
                int start = shown;
                while (shown < ours.Length)
                {
                    GameObject prefab = ObjectDB.instance.GetItemPrefab(ours[shown]);
                    if (prefab == null) { note("no item " + ours[shown]); shown++; continue; }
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

            // 1b) Brokkr's store (when the Valhalla sets are looked at): empty till Starkaðr is beaten, all eight goods once
            // he is, and one of them bought with coins given for it (taken back after, with what was bought)
            if (Wanted(BrokkrGoods.EinherjarChest) || Wanted(BrokkrGoods.RavenChest))
            {
                GameObject holder = new GameObject("IoV_TourBrokkr");
                holder.transform.position = player.transform.position + player.transform.forward * 2f;
                Trader store = BrokkrGoods.Store(holder.transform);
                if (Story.Key(ValhallaDuel.WonKey)) ZoneSystem.instance.RemoveGlobalKey(ValhallaDuel.WonKey);
                note("Brokkr's store before Starkaðr: " + store.GetAvailableItems().Count + " goods");
                ZoneSystem.instance.SetGlobalKey(ValhallaDuel.WonKey);
                yield return Wait(0.5f);
                note("Brokkr's store after Starkaðr: " + store.GetAvailableItems().Count + " goods (blessed: " + OdinBlessing.Has(player) + ")");
                bool blessed = OdinBlessing.Has(player);
                if (!blessed) player.SetSeenTutorial(OdinBlessing.Key);
                note("Brokkr's store with Odin's blessing: " + store.GetAvailableItems().Count + " goods");
                if (!blessed)
                {
                    HashSet<string> told = AccessTools.Field(typeof(Player), "m_shownTutorials").GetValue(player) as HashSet<string>;
                    if (told != null) told.Remove(OdinBlessing.Key);
                }
                GameObject coin = ObjectDB.instance.GetItemPrefab("Coins");
                int coinsHad = inventory.CountItems("$item_coins", -1, true);
                if (coin != null) { inventory.AddItem(coin, 999); inventory.AddItem(coin, 999); inventory.AddItem(coin, 2); } // (a stack at a time: 2000 at once put in only 999)
                StoreGui.instance.Show(store);
                yield return Wait(1.5f);
                Quiet();
                Shoot("brokkr_store");
                yield return Wait(0.5f);
                Traverse.Create(StoreGui.instance).Method("SelectItem", new object[] { 1, false }).GetValue();
                yield return Wait(0.5f);
                Traverse.Create(StoreGui.instance).Method("BuySelectedItem").GetValue();
                yield return Wait(1f);
                ItemDrop.ItemData got = null;
                foreach (ItemDrop.ItemData item in inventory.GetAllItems()) if (item.m_dropPrefab != null && item.m_dropPrefab.name == BrokkrGoods.EinherjarChest && !before.Contains(item)) got = item;
                int coinsNow = inventory.CountItems("$item_coins", -1, true);
                note("Brokkr's store: bought " + (got != null ? got.m_dropPrefab.name : "nothing") + " for " + (coinsHad + 2000 - coinsNow) + " coins");
                Shoot("brokkr_store_bought");
                StoreGui.instance.Hide();
                if (got != null) inventory.RemoveItem(got);
                if (coinsNow > coinsHad) inventory.RemoveItem("$item_coins", coinsNow - coinsHad, -1, true);
                Object.Destroy(holder);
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

            // 2) laid on the ground before the character: ours in rows of nine, theirs in a row after them
            List<GameObject> laid = new List<GameObject>();
            List<string> names = new List<string>();
            List<string> all = new List<string>(ours);
            all.AddRange(Theirs);
            for (int i = 0; i < all.Count; i++)
            {
                GameObject prefab = ObjectDB.instance.GetItemPrefab(all[i]);
                if (prefab == null) { note("no item " + all[i]); continue; }
                int row = i < ours.Length ? i / 9 : (ours.Length + 8) / 9, col = i < ours.Length ? i % 9 : i - ours.Length;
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
                // ours beside the game's own like it, each pair in one picture (how big, how bright, how coloured
                // against the game's: Fable's check sheet)
                foreach (string[] pair in Pairs)
                {
                    int a = names.IndexOf(pair[0]), b = names.IndexOf(pair[1]);
                    if (a < 0 || b < 0 || laid[a] == null || laid[b] == null) continue;
                    Vector3 pa = laid[a].transform.position, pb = laid[b].transform.position, mid = (pa + pb) * 0.5f;
                    yield return Look("pair_" + when + "_" + Short(pair[0]), mid - fwd * 3.2f + right * 0.6f + Vector3.up * 2.0f, mid, Zoom(Vector3.Distance(pa, pb) + 0.9f, 3.8f));
                }
                for (int i = 0; i < laid.Count; i++)
                {
                    if (laid[i] == null) { note(names[i] + " is gone from the ground"); continue; }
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

            // 3) each set worn in its turn (on the open ground where the things lay, not where the character stood: a
            // dock or a wall behind it hid the cape, the 2026-12-12 tour)
            List<ItemDrop.ItemData> mine = new List<ItemDrop.ItemData>();
            // (a clear sky and no grass while the sets are worn: rain, dusk and tall grass hid the tabs between the legs,
            // the third 2.4.1 tour; both undone at the end. The grass is only drawn, each client its own.)
            if (EnvMan.instance != null) EnvMan.instance.SetForceEnvironment("Clear");
            ClutterSystem clutter = ClutterSystem.instance;
            bool clutterWas = clutter != null && clutter.enabled;
            if (clutter != null) { clutter.ClearAll(); clutter.enabled = false; }
            Vector3 open = middle;
            player.transform.position = open;
            Rigidbody moved = player.GetComponent<Rigidbody>();
            if (moved != null) { moved.position = open; moved.velocity = Vector3.zero; }
            yield return Wait(2f);
            open = player.transform.position;
            Vector3 body = open + Vector3.up * 1.05f;
            Vector3 pf = player.transform.forward, pr = player.transform.right;
            foreach (string[] outfit in Outfits)
            {
                if (!System.Array.Exists(outfit, Wanted)) continue;
                string set = outfit[0];
                List<ItemDrop.ItemData> wearing = new List<ItemDrop.ItemData>();
                for (int w = 1; w < outfit.Length; w++)
                {
                    GameObject prefab = ObjectDB.instance.GetItemPrefab(outfit[w]);
                    if (prefab == null) { note("no item " + outfit[w]); continue; }
                    ItemDrop.ItemData item = Add(inventory, prefab);
                    if (item == null) continue;
                    wearing.Add(item);
                    mine.Add(item);
                    note(outfit[w] + " worn: " + player.EquipItem(item, false));
                }
                yield return Wait(2.5f);
                // what the cape's cloth draws, as worn: its mesh, its points and where on its picture they are
                foreach (SkinnedMeshRenderer r in player.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    Mesh m = r.sharedMesh;
                    if (m == null || r.sharedMaterial == null || !r.sharedMaterial.name.Contains("cape")) continue;
                    Vector2[] uv = m.uv;
                    Vector2 lo = Vector2.one * 9f, hi = -Vector2.one * 9f;
                    foreach (Vector2 tx in uv) { lo = Vector2.Min(lo, tx); hi = Vector2.Max(hi, tx); }
                    note("worn cape: " + r.name + " draws " + m.name + " (" + m.vertexCount + " points, readable " + m.isReadable + "), uv " + lo.ToString("F3") + ".." + hi.ToString("F3") + ", texture " + (r.sharedMaterial.mainTexture != null ? r.sharedMaterial.mainTexture.name : "none") + " scaled " + r.sharedMaterial.mainTextureScale.ToString("F2") + " offset " + r.sharedMaterial.mainTextureOffset.ToString("F2"));
                }
                string p = "worn_" + set + "_";
                for (int night = 0; night < 2; night++)
                {
                    Day(night == 0 ? 0.5f : 0.02f);
                    yield return Wait(2f);
                    string when = night == 0 ? "day" : "night";
                    yield return Look(p + when + "_front", body + pf * 2.4f + Vector3.up * 0.3f, body);
                    if (night == 1) continue;
                    yield return Look(p + "front_left", body + (pf - pr).normalized * 2.2f + Vector3.up * 0.2f, body);
                    yield return Look(p + "side", body + pr * 2.4f + Vector3.up * 0.2f, body);
                    yield return Look(p + "back", body - pf * 2.4f + Vector3.up * 0.3f, body);
                    yield return Look(p + "back_right", body + (pr - pf).normalized * 2.2f + Vector3.up * 0.4f, body);
                    // (close ones from 3 m off, zoomed in: the game hides the character with the camera within 2 m of it)
                    yield return Look(p + "collar", body + pf * 3f + Vector3.up * 0.6f, body + Vector3.up * 0.45f, Zoom(0.75f, 3f));
                    yield return Look(p + "collar_back", body - pf * 3f + Vector3.up * 0.7f, body + Vector3.up * 0.45f, Zoom(0.75f, 3f));
                    yield return Look(p + "head", body + (pf + pr * 0.5f).normalized * 3f + Vector3.up * 0.9f, body + Vector3.up * 0.75f, Zoom(0.6f, 3f));
                    yield return Look(p + "head_side", body + pr * 3f + Vector3.up * 0.75f, body + Vector3.up * 0.72f, Zoom(0.6f, 3f));
                    yield return Look(p + "chest", body + (pf - pr * 0.4f).normalized * 3f + Vector3.up * 0.3f, body + Vector3.up * 0.15f, Zoom(1f, 3f));
                    yield return Look(p + "legs", body + pf * 3f - Vector3.up * 0.2f, body - Vector3.up * 0.5f, Zoom(1.1f, 3f));
                    yield return Look(p + "legs_back", body - pf * 3f - Vector3.up * 0.2f, body - Vector3.up * 0.5f, Zoom(1.1f, 3f));
                    yield return Look(p + "legs_side", body + pr * 3f - Vector3.up * 0.2f, body - Vector3.up * 0.5f, Zoom(1.1f, 3f));
                    yield return Look(p + "below", body + pf * 2.6f - Vector3.up * 0.95f, body - Vector3.up * 0.15f, Zoom(1.1f, 2.8f));
                    // straight at the hips from in front and behind (as from 1.5 m: from 3 m, zoomed, the game hides the
                    // character with the camera nearer), then mid-stride from in front: the walk's legs driven in place
                    Vector3 hip = body - Vector3.up * 0.12f;
                    yield return Look(p + "hip_front", hip + pf * 3f, hip, Zoom(1.25f, 3f));
                    yield return Look(p + "hip_back", hip - pf * 3f, hip, Zoom(1.25f, 3f));
                    // (walked for real, at a walk, the camera going along in front: the animator's speed alone left the
                    // legs standing, the fourth 2.4.1 tour; its own controls held off meanwhile, then back where it was)
                    PlayerController controls = player.GetComponent<PlayerController>();
                    if (controls != null) controls.enabled = false;
                    player.SetWalk(true);
                    float own = cam.fieldOfView;
                    cam.fieldOfView = Zoom(1.25f, 3f);
                    float strode = Time.realtimeSinceStartup;
                    float[] frames = { 0.9f, 1.15f, 1.4f };
                    int frame = 0;
                    while (frame < frames.Length)
                    {
                        player.SetMoveDir(pf);
                        Vector3 h = player.transform.position + Vector3.up * 0.93f;
                        cam.transform.SetPositionAndRotation(h + pf * 3f, Quaternion.LookRotation(-pf));
                        if (Time.realtimeSinceStartup - strode >= frames[frame]) { Shoot(p + "hip_stride_" + (frame + 1)); frame++; }
                        yield return null;
                    }
                    player.SetMoveDir(Vector3.zero);
                    player.SetWalk(false);
                    if (controls != null) controls.enabled = true;
                    cam.fieldOfView = own;
                    player.transform.position = open;
                    if (moved != null) { moved.position = open; moved.velocity = Vector3.zero; }
                    yield return Wait(1.5f);
                    // at 10 m and 30 m (Fable's: the silhouette is decided far off)
                    yield return Look(p + "far10", body + (pf + pr * 0.3f).normalized * 10f + Vector3.up * 1.0f, body, Zoom(2.4f, 10f));
                    yield return Look(p + "far30", body + (pf - pr * 0.3f).normalized * 30f + Vector3.up * 2.0f, body, Zoom(3.0f, 30f));
                    Traverse.Create(player).Field("m_crouchToggled").SetValue(true);
                    yield return Wait(1.5f);
                    yield return Look(p + "crouch_front", body + (pf + pr * 0.4f).normalized * 3f, body - Vector3.up * 0.3f, Zoom(1.6f, 3f));
                    yield return Look(p + "crouch_back", body - (pf + pr * 0.4f).normalized * 3f, body - Vector3.up * 0.3f, Zoom(1.6f, 3f));
                    yield return Look(p + "crouch_legs", body + (pf - pr * 0.5f).normalized * 3f - Vector3.up * 0.3f, body - Vector3.up * 0.55f, Zoom(1f, 3f));
                    Vector3 low = body - Vector3.up * 0.45f;
                    yield return Look(p + "hip_crouch_front", low + pf * 3f, low, Zoom(1.25f, 3f));
                    yield return Look(p + "hip_crouch_back", low - pf * 3f, low, Zoom(1.25f, 3f));
                    Traverse.Create(player).Field("m_crouchToggled").SetValue(false);
                    yield return Wait(1f);
                    // the cape's cloth: from the side at rest, then swung (the character turned at once, the cloth
                    // seen as it follows), and settled again
                    yield return Look(p + "cape_side", body + pr * 3f + Vector3.up * 0.2f, body - Vector3.up * 0.1f, Zoom(2.0f, 3f));
                    Quaternion was = player.transform.rotation;
                    cam.transform.SetPositionAndRotation(body - pf * 3.2f + Vector3.up * 0.3f, Quaternion.LookRotation(body - (body - pf * 3.2f + Vector3.up * 0.3f)));
                    yield return Wait(0.5f);
                    player.transform.rotation = was * Quaternion.Euler(0f, 100f, 0f);
                    Rigidbody spun = player.GetComponent<Rigidbody>();
                    if (spun != null) spun.rotation = player.transform.rotation;
                    yield return Wait(0.18f);
                    Shoot(p + "cape_swing");
                    yield return Wait(2.5f);
                    Shoot(p + "cape_swung_settled");
                    yield return Wait(0.5f);
                    player.transform.rotation = was;
                    if (spun != null) spun.rotation = was;
                    yield return Wait(2f);
                }
                Day(0.5f);
                // the set's bonus fired: the Einherjar's rise (a blow that would kill: health to nothing), the Raven's
                // ravens, and six seconds of foes losing you (a foe near, health low); each looked at as it happens
                if (set == "einherjar" || set == "raven")
                {
                    BrokkrGoods.Ready(player);
                    yield return Wait(1.2f);
                    GameObject foe = null;
                    if (set == "raven")
                    {
                        // (no Starkaðr: his oath comes at the same quarter of health and killed the foe, the tour)
                        if (ZoneSystem.instance.GetGlobalKey(ValhallaDuel.WonKey)) ZoneSystem.instance.RemoveGlobalKey(ValhallaDuel.WonKey);
                        GameObject grey = ZNetScene.instance.GetPrefab("Troll"); // (one the ravens can't kill in six seconds: to see it lose the player, 2.4.2)
                        if (grey != null) foe = Object.Instantiate(grey, open + pf * 9f + Vector3.up * 0.5f, Quaternion.LookRotation(-pf));
                        yield return Wait(1f);
                        player.SetHealth(player.GetMaxHealth() * 0.2f);
                    }
                    else player.SetHealth(0f);
                    yield return Wait(0.3f);
                    if (set == "raven") yield return Look(p + "bonus_ravens", body + pf * 7f + Vector3.up * 1.5f, body + pf * 2f + Vector3.up * 5f, 0f);
                    note(set + " bonus: health " + player.GetHealth().ToString("F0") + "/" + player.GetMaxHealth().ToString("F0") + ", dead " + player.IsDead());
                    yield return Look(p + "bonus_a", body + (pf + pr * 0.4f).normalized * 6f + Vector3.up * 2f, body + pf * 3f, 0f);
                    yield return Wait(0.4f);
                    yield return Look(p + "bonus_b", body + (pf - pr * 0.6f).normalized * 7f + Vector3.up * 2.5f, body + pf * 2f, 0f);
                    yield return Wait(1.5f);
                    MonsterAI mind = foe != null ? foe.GetComponent<MonsterAI>() : null;
                    note(set + " bonus after: health " + player.GetHealth().ToString("F0") + (set == "raven" ? ", the foe " + (foe == null ? "gone" : mind == null ? "has no mind" : "after " + (mind.GetTargetCreature() != null ? mind.GetTargetCreature().name : "no one")) : ""));
                    yield return Look(p + "bonus_c", body + pf * 9f + Vector3.up * 3f, body, 0f);
                    if (foe != null) ZNetScene.instance.Destroy(foe);
                    player.SetHealth(player.GetMaxHealth());
                    BrokkrGoods.Ready(player);
                    yield return Wait(1f);
                }
                foreach (ItemDrop.ItemData item in wearing) player.UnequipItem(item, false);
                yield return Wait(1f);
            }
            // 4) each of our things that is worn otherwise (the rest are kept in the bag: the kit, the lure, the
            // flask...), in turn, close where it sits and as a whole
            foreach (string held in ours)
            {
                GameObject prefab = ObjectDB.instance.GetItemPrefab(held);
                if (prefab == null) { note("no item " + held); continue; }
                if (System.Array.Exists(Outfits, o => System.Array.IndexOf(o, held) > 0)) continue;
                ItemDrop.ItemData.SharedData kind = prefab.GetComponent<ItemDrop>().m_itemData.m_shared;
                if (kind.m_itemType != ItemDrop.ItemData.ItemType.Trinket && kind.m_itemType != ItemDrop.ItemData.ItemType.Utility && kind.m_itemType != ItemDrop.ItemData.ItemType.OneHandedWeapon && kind.m_itemType != ItemDrop.ItemData.ItemType.TwoHandedWeapon) continue;
                ItemDrop.ItemData item = Add(inventory, prefab);
                if (item == null) continue;
                if (player.EquipItem(item, false) && player.IsItemEquiped(item))
                {
                    yield return Wait(1.5f);
                    // where on the body it is now (its look's middle), looked at closely and with the body round it
                    Vector3 at = body;
                    foreach (Transform t in player.GetComponentsInChildren<Transform>()) if (t.name == "IoV_Model_" + Model(held)) { at = BoundsOf(t.gameObject).center; break; }
                    note(held + " worn (" + kind.m_itemType + ") at " + (at - stood).ToString("F2"));
                    yield return Look("held_" + Short(held) + "_close", at + (pf + pr * 0.5f).normalized * 3f + Vector3.up * 0.3f, at, Zoom(0.5f, 3f));
                    yield return Look("held_" + Short(held) + "_front", body + (pf + pr * 0.6f).normalized * 3f + Vector3.up * 0.2f, body, Zoom(1.8f, 3f));
                    player.UnequipItem(item, false);
                }
                else note(held + " couldn't be worn");
                Take(inventory, item);
                yield return Wait(0.5f);
            }

            // all of it undone
            foreach (ItemDrop.ItemData item in mine) { player.UnequipItem(item, false); Take(inventory, item); }
            foreach (ItemDrop.ItemData item in wore) if (inventory.ContainsItem(item) && !player.IsItemEquiped(item)) player.EquipItem(item, false);
            foreach (string key in ZoneSystem.instance.GetGlobalKeys())
                if (!keys.Contains(key)) { note("the world's key " + key + " taken away again"); ZoneSystem.instance.RemoveGlobalKey(key); }
            Traverse.Create(EnvMan.instance).Field("m_debugTimeOfDay").SetValue(false);
            if (EnvMan.instance != null) EnvMan.instance.SetForceEnvironment("");
            if (clutter != null) { clutter.enabled = clutterWas; Traverse.Create(clutter).Field("m_forceRebuild").SetValue(true); }
            player.transform.SetPositionAndRotation(stood, turned);
            GameCamera.instance.enabled = true;
            HideHud(false);
            yield return Wait(3f);
            List<string> left = new List<string>();
            foreach (ItemDrop.ItemData item in inventory.GetAllItems()) if (!before.Contains(item)) left.Add(item.m_dropPrefab != null ? item.m_dropPrefab.name : item.m_shared.m_name);
            note("undone: " + inventory.GetAllItems().Count + " things carried (" + before.Count + " before), " + inventory.GetEquippedItems().Count + " worn (" + wore.Count + " before)" + (left.Count > 0 ? "; left over: " + string.Join(", ", left.ToArray()) : ""));
            Traverse.Create(Game.instance).Method("SavePlayerProfile", new object[] { false }).GetValue();
        }

        // each cape with what it is worn over (the game's last, to weigh ours against)
        static readonly string[][] CapeSets =
        {
            new[] { "seafarer", SeafarerGear.Vest, SeafarerGear.Trousers, SeafarerGear.Cape },
            new[] { "einherjar", BrokkrGoods.EinherjarChest, BrokkrGoods.EinherjarLegs, BrokkrGoods.EinherjarCape },
            new[] { "raven", BrokkrGoods.RavenChest, BrokkrGoods.RavenLegs, BrokkrGoods.RavenCape },
            new[] { "vanilla", "ArmorIronChest", "ArmorIronLegs", "CapeLinen" },
        };

        // The capes as a player has them: put on (shot as it comes on, from behind, then beside), taken off and put on
        // again, then walked, run and turned while running, the camera going along. The 2.4.1 build's capes moved as
        // two pieces and one hung a strip to the ground as it was first put on, the user saw, 2026-12-17.
        static IEnumerator Capes(Player player, Inventory inventory, List<ItemDrop.ItemData> tried)
        {
            HideHud(true);
            GameCamera.instance.enabled = false;
            cam = Utils.GetMainCamera();
            if (EnvMan.instance != null) EnvMan.instance.SetForceEnvironment("Clear");
            ClutterSystem clutter = ClutterSystem.instance;
            bool clutterWas = clutter != null && clutter.enabled;
            if (clutter != null) { clutter.ClearAll(); clutter.enabled = false; }
            Vector3 open = player.transform.position;
            Quaternion facing = player.transform.rotation;
            PlayerController controls = player.GetComponent<PlayerController>();
            Rigidbody moved = player.GetComponent<Rigidbody>();
            float own = cam.fieldOfView;
            foreach (string[] set in CapeSets)
            {
                string p = "cape_" + set[0] + "_";
                player.transform.SetPositionAndRotation(open, facing);
                if (moved != null) { moved.position = open; moved.rotation = facing; moved.velocity = Vector3.zero; }
                yield return Wait(1.5f);
                Vector3 pf = player.transform.forward;
                pf.y = 0f;
                pf = pf.sqrMagnitude > 0.01f ? pf.normalized : Vector3.forward;
                Vector3 pr = Vector3.Cross(Vector3.up, pf);
                ItemDrop.ItemData cape = null;
                List<ItemDrop.ItemData> under = new List<ItemDrop.ItemData>();
                for (int i = 1; i < set.Length; i++)
                {
                    GameObject prefab = ObjectDB.instance.GetItemPrefab(set[i]);
                    if (prefab == null) { note("no item " + set[i]); continue; }
                    ItemDrop.ItemData item = Add(inventory, prefab);
                    if (item == null) continue;
                    tried.Add(item);
                    if (i == set.Length - 1) cape = item;
                    else { under.Add(item); player.EquipItem(item, false); }
                }
                if (cape == null) continue;
                yield return Wait(1.5f);
                for (int put = 1; put <= 2; put++)
                {
                    if (put == 2) { player.UnequipItem(cape, false); yield return Wait(1.5f); }
                    Vector3 body = player.transform.position + Vector3.up * 0.95f;
                    cam.fieldOfView = Zoom(2.3f, 3.2f);
                    Vector3 from = body - pf * 3.2f + Vector3.up * 0.15f;
                    cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(body - from));
                    yield return null;
                    note(set[set.Length - 1] + " put on (" + put + "): " + player.EquipItem(cape, false));
                    float on = Time.realtimeSinceStartup;
                    float[] at = { 0.05f, 0.2f, 0.45f, 0.9f, 1.6f };
                    for (int k = 0; k < at.Length; k++)
                    {
                        while (Time.realtimeSinceStartup - on < at[k]) yield return null;
                        Shoot(p + "on" + put + "_back_" + k);
                    }
                    from = body + pr * 3.2f + Vector3.up * 0.1f;
                    cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(body - from));
                    yield return Wait(0.4f);
                    Shoot(p + "on" + put + "_side");
                    yield return Wait(0.3f);
                    Cloth(player, p + "on" + put);
                }
                // walked, run, and run then turned a quarter (the camera staying behind where it started)
                yield return Move(player, controls, p + "walk", true, pf, pr, Vector3.zero);
                player.transform.SetPositionAndRotation(open, facing);
                if (moved != null) { moved.position = open; moved.rotation = facing; moved.velocity = Vector3.zero; }
                yield return Wait(1.5f);
                yield return Move(player, controls, p + "run", false, pf, pr, Vector3.zero);
                player.transform.SetPositionAndRotation(open, facing);
                if (moved != null) { moved.position = open; moved.rotation = facing; moved.velocity = Vector3.zero; }
                yield return Wait(1.5f);
                yield return Move(player, controls, p + "turn", false, pf, pr, pr);
                yield return Wait(1f);
                Cloth(player, p + "after");
                player.UnequipItem(cape, false);
                foreach (ItemDrop.ItemData item in under) player.UnequipItem(item, false);
                yield return Wait(1f);
            }
            player.transform.SetPositionAndRotation(open, facing);
            if (moved != null) { moved.position = open; moved.rotation = facing; moved.velocity = Vector3.zero; }
            cam.fieldOfView = own;
            if (EnvMan.instance != null) EnvMan.instance.SetForceEnvironment("");
            if (clutter != null) { clutter.enabled = clutterWas; Traverse.Create(clutter).Field("m_forceRebuild").SetValue(true); }
        }

        // Moved for real, its own controls held off: frames from behind as it goes, then from beside (turn: it runs
        // ahead a second, then turns towards turnTo, all seen from behind where it set off)
        static IEnumerator Move(Player player, PlayerController controls, string name, bool walk, Vector3 pf, Vector3 pr, Vector3 turnTo)
        {
            if (controls != null) controls.enabled = false;
            player.SetWalk(walk);
            cam.fieldOfView = Zoom(2.3f, 3.4f);
            bool turning = turnTo != Vector3.zero;
            float[] at = turning ? new[] { 0.8f, 1.1f, 1.25f, 1.4f, 1.6f, 1.9f, 2.3f } : new[] { 0.7f, 1.0f, 1.3f, 1.6f, 2.0f, 2.4f };
            float start = Time.realtimeSinceStartup;
            int k = 0;
            while (k < at.Length)
            {
                float t = Time.realtimeSinceStartup - start;
                player.SetMoveDir(turning && t > 1.0f ? turnTo : pf);
                Vector3 h = player.transform.position + Vector3.up * 0.95f;
                bool beside = !turning && k >= at.Length - 2;
                Vector3 from = beside ? h + pr * 3.4f + Vector3.up * 0.1f : h - pf * 3.4f + Vector3.up * 0.15f;
                cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(h - from));
                if (t >= at[k]) { Shoot(name + "_" + k + (beside ? "_side" : "_back")); k++; }
                yield return null;
            }
            player.SetMoveDir(Vector3.zero);
            player.SetWalk(false);
            if (controls != null) controls.enabled = true;
        }

        // What the cape's cloth made of the cape (its own points, after it joined the mesh's near ones): how many, held
        // and moving, its triangles, and in how many pieces they hang; every point and triangle into <name>_cloth.txt
        static void Cloth(Player player, string name)
        {
            const System.Reflection.BindingFlags all = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            foreach (SkinnedMeshRenderer r in player.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                foreach (Component c in r.GetComponents<Component>())
                {
                    if (c == null || c.GetType().Name != "MagicaCloth") continue;
                    try
                    {
                        object process = c.GetType().GetProperty("Process", all).GetValue(c, null);
                        object container = process != null ? process.GetType().GetProperty("ProxyMeshContainer", all).GetValue(process, null) : null;
                        object vm = container != null ? container.GetType().GetField("shareVirtualMesh", all).GetValue(container) : null;
                        if (vm == null) { note(name + " cloth on " + r.name + ": none built"); continue; }
                        System.Array pos = Listed(vm, "localPositions", all), att = Listed(vm, "attributes", all), tri = Listed(vm, "triangles", all), lines = Listed(vm, "lines", all);
                        int n = pos != null ? pos.Length : 0;
                        int[] root = new int[n];
                        bool[] used = new bool[n];
                        for (int i = 0; i < n; i++) root[i] = i;
                        System.Func<int, int> find = null;
                        find = i => root[i] == i ? i : (root[i] = find(root[i]));
                        System.Text.StringBuilder file = new System.Text.StringBuilder();
                        int[] counts = new int[256];
                        for (int i = 0; i < n; i++)
                        {
                            object v = pos.GetValue(i);
                            float x = Comp(v, "x"), y = Comp(v, "y"), z = Comp(v, "z");
                            byte a = att != null && i < att.Length ? (byte)att.GetValue(i).GetType().GetField("Value").GetValue(att.GetValue(i)) : (byte)0;
                            counts[a]++;
                            file.Append("v " + x.ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + " " + y.ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + " " + z.ToString("F5", System.Globalization.CultureInfo.InvariantCulture) + " " + a + "\n");
                        }
                        int tris = tri != null ? tri.Length : 0;
                        for (int i = 0; i < tris; i++)
                        {
                            object t3 = tri.GetValue(i);
                            int a = (int)Comp(t3, "x"), b = (int)Comp(t3, "y"), d = (int)Comp(t3, "z");
                            file.Append("t " + a + " " + b + " " + d + "\n");
                            if (a >= n || b >= n || d >= n) continue;
                            used[a] = used[b] = used[d] = true;
                            root[find(a)] = find(b);
                            root[find(b)] = find(d);
                        }
                        int ln = lines != null ? lines.Length : 0;
                        for (int i = 0; i < ln; i++)
                        {
                            object l2 = lines.GetValue(i);
                            int a = (int)Comp(l2, "x"), b = (int)Comp(l2, "y");
                            file.Append("l " + a + " " + b + "\n");
                            if (a >= n || b >= n) continue;
                            used[a] = used[b] = true;
                            root[find(a)] = find(b);
                        }
                        HashSet<int> pieces = new HashSet<int>();
                        int alone = 0;
                        for (int i = 0; i < n; i++) { if (used[i]) pieces.Add(find(i)); else alone++; }
                        string kinds = "";
                        for (int a = 0; a < 256; a++) if (counts[a] > 0) kinds += " attr" + a + "=" + counts[a];
                        note(name + " cloth on " + r.name + " (" + r.sharedMesh.name + ", " + r.sharedMesh.vertexCount + " mesh points): " + n + " cloth points," + kinds + "; " + tris + " triangles, " + ln + " lines; " + pieces.Count + " piece(s), " + alone + " point(s) on nothing");
                        File.WriteAllText(Path.Combine(into, name + "_cloth.txt"), file.ToString());
                    }
                    catch (System.Exception e) { note(name + " cloth on " + r.name + ": couldn't read (" + e.GetType().Name + " " + e.Message + ")"); }
                }
        }

        static System.Array Listed(object owner, string field, System.Reflection.BindingFlags all)
        {
            System.Reflection.FieldInfo f = owner.GetType().GetField(field, all);
            object ex = f != null ? f.GetValue(owner) : null;
            if (ex == null) return null;
            System.Reflection.MethodInfo m = ex.GetType().GetMethod("ToArray", System.Type.EmptyTypes);
            return m != null ? m.Invoke(ex, null) as System.Array : null;
        }

        static float Comp(object v, string field) { return System.Convert.ToSingle(v.GetType().GetField(field).GetValue(v)); }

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

        // the nearest flat dry land to from (the world's own heights), a little above the sea, within 600 m
        static bool DryLand(Vector3 from, out Vector3 land)
        {
            land = from;
            WorldGenerator w = WorldGenerator.instance;
            if (w == null) return false;
            float water = ZoneSystem.instance.m_waterLevel;
            for (float r = 8f; r <= 600f; r += 8f)
                for (int k = 0; k < 24; k++)
                {
                    float a = k * Mathf.PI * 2f / 24f;
                    Vector3 p = from + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                    float h = w.GetHeight(p.x, p.z);
                    if (h < water + 2f || h > water + 30f) continue;
                    bool flat = true;
                    for (int j = 0; j < 4 && flat; j++)
                    {
                        float b = j * Mathf.PI / 2f;
                        if (Mathf.Abs(w.GetHeight(p.x + Mathf.Cos(b) * 3f, p.z + Mathf.Sin(b) * 3f) - h) > 1.2f) flat = false;
                    }
                    if (!flat) continue;
                    land = new Vector3(p.x, h + 0.5f, p.z);
                    return true;
                }
            return false;
        }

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

        // a prefab's model's name (Models.Dress names the model's object IoV_Model_<model>)
        static string Model(string prefab)
        {
            if (prefab == HermodShoe) return "sleipnirshoe";
            if (prefab == Story.BrimHeart) return "brimheart";
            return prefab.Substring(4).ToLowerInvariant();
        }
        const string HermodShoe = Hermod.Shoe;

        // a material as it is: its shader, keywords and every property (maps with their size and scale)
        static string Described(Material m)
        {
            System.Text.StringBuilder s = new System.Text.StringBuilder(m.name + " (" + m.shader.name + ") keywords [" + string.Join(" ", m.shaderKeywords) + "] queue " + m.renderQueue);
            Shader sh = m.shader;
            for (int i = 0; i < sh.GetPropertyCount(); i++)
            {
                string p = sh.GetPropertyName(i);
                switch (sh.GetPropertyType(i))
                {
                    case UnityEngine.Rendering.ShaderPropertyType.Texture:
                        Texture t = m.GetTexture(p);
                        s.Append(" | " + p + "=" + (t != null ? t.name + " " + t.width + "x" + t.height + " x" + m.GetTextureScale(p).ToString("F2") : "-"));
                        break;
                    case UnityEngine.Rendering.ShaderPropertyType.Color:
                    case UnityEngine.Rendering.ShaderPropertyType.Vector:
                        s.Append(" | " + p + "=" + m.GetVector(p).ToString("F2"));
                        break;
                    default:
                        s.Append(" | " + p + "=" + m.GetFloat(p).ToString("F2"));
                        break;
                }
            }
            return s.ToString();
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
