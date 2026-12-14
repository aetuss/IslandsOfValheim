using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;

namespace IslandsOfValheim
{
    // Brokkr's goods (the user's, 2026-12-13): two sets of war-gear of Valhalla, four pieces each, made at the dwarf
    // smiths' forge and sold by Brokkr once the ring's champion, Starkaðr, has been beaten (the world's key
    // ValhallaDuel.WonKey): the Einherjar's (steel and red wool, for the front of the shield wall) and the Raven's
    // (black leather and feathers, Odin's ravens', for the bow and the shadows). Each piece is one of the game's
    // cloned, its look our own model (models/einherjar*.py, models/raven*.py), its stats its own; bought, not crafted,
    // so nothing to upgrade or repair them at, as the Seafarer's set.
    static class BrokkrGoods
    {
        internal const string EinherjarHelm = "IoV_EinherjarHelm", EinherjarChest = "IoV_EinherjarHauberk",
            EinherjarLegs = "IoV_EinherjarGreaves", EinherjarCape = "IoV_EinherjarCloak";
        internal const string RavenHood = "IoV_RavenHood", RavenChest = "IoV_RavenJerkin",
            RavenLegs = "IoV_RavenLeggings", RavenCape = "IoV_RavenCloak";
        internal const string NameToken = "$iov_brokkr";
        internal static readonly string[] All = { EinherjarHelm, EinherjarChest, EinherjarLegs, EinherjarCape, RavenHood, RavenChest, RavenLegs, RavenCape };

        // prefab, price (the user's, 2026-12-14: 3500 the Einherjar's, 2500 the Raven's), and whether it needs Odin's
        // blessing (the Raven's: the user's, 2026-12-14; the Einherjar's need the ring's champion beaten)
        static readonly object[] Goods =
        {
            EinherjarHelm, 750, EinherjarChest, 1250, EinherjarLegs, 1000, EinherjarCape, 500,
            RavenHood, 500, RavenChest, 1000, RavenLegs, 750, RavenCape, 250,
        };
        internal static readonly string[] Raven = { RavenHood, RavenChest, RavenLegs, RavenCape };

        internal static void Register()
        {
            // (no piece gives anything but its armour: only the four worn together give the set's bonus, the user's,
            // 2026-12-14; ArmourBonus)
            // ---- the Einherjar's: block power a quarter more, and once in a quarter of an hour of play a killing blow leaves you
            // standing (they fall each day and rise again by evening) ----
            SE_Stats chosen = SeafarerGear.Effect(ArmourBonus.EinherjarSet, "iov_se_einherjar", false);
            // (the numbers the user's, 2026-12-14: round, and not above the game's best before any upgrade (Deep North's heavy,
            // some 168 at quality 4); two upgrade levels of +5 at the dwarf smiths are planned for a later update)
            Piece(EinherjarHelm, new[] { "HelmetLeather" }, "iov_einherjarhelm", 40f, 3f, 0f, null, "einherjarhelm", false);
            Piece(EinherjarChest, new[] { "ArmorLeatherChest" }, "iov_einherjarchest", 45f, 10f, -0.05f, Steel, "einherjarchest", false);
            Piece(EinherjarLegs, new[] { "ArmorLeatherLegs" }, "iov_einherjarlegs", 35f, 10f, -0.05f, WoolAndBoots, "einherjarlegs", false);
            Piece(EinherjarCape, new[] { "CapeDeerHide", "CapeLinen" }, "iov_einherjarcape", 15f, 4f, 0f, null, "einherjarcape", true);
            Set("IoV_Einherjar", chosen, EinherjarHelm, EinherjarChest, EinherjarLegs, EinherjarCape);

            // ---- the Raven's: quieter, a quarter more damage while sneaking, and once in a quarter of an hour of play, hard
            // pressed, Huginn and Muninn come and leave a cloud in which your foes lose you ----
            ArmourBonus.RavenSet ravens = ScriptableObject.CreateInstance<ArmourBonus.RavenSet>();
            ravens.name = ArmourBonus.RavenSetName;
            ravens.m_name = "$iov_se_raven";
            ravens.m_tooltip = "$iov_se_raven_tooltip";
            ravens.m_noiseModifier = -0.5f;
            ItemManager.Instance.AddStatusEffect(new Jotunn.Entities.CustomStatusEffect(ravens, false));
            Piece(RavenHood, new[] { "HelmetLeather" }, "iov_ravenhood", 30f, 1f, 0f, null, "ravenhood", false);
            Piece(RavenChest, new[] { "ArmorLeatherChest" }, "iov_ravenchest", 40f, 5f, 0f, Black, "ravenchest", false);
            Piece(RavenLegs, new[] { "ArmorLeatherLegs" }, "iov_ravenlegs", 30f, 5f, 0f, Black, "ravenlegs", false);
            Piece(RavenCape, new[] { "CapeDeerHide", "CapeLinen" }, "iov_ravencape", 10f, 3f, 0f, null, "ravencape", true);
            Set("IoV_Raven", ravens, RavenHood, RavenChest, RavenLegs, RavenCape);

            ArmourBonus.Register(chosen, ravens);
        }
        // One piece: the game's cloned, its armour, weight and pace its own, its look our model's (a helm seated on the
        // head, a chest's or legs' worn on the body's bones, a cape on the game's cape cloth).
        static void Piece(string name, string[] bases, string token, float armor, float weight, float pace, Recolor.Shift shift, string model, bool cape)
        {
            Jotunn.Entities.CustomItem item = SeafarerGear.Clone(name, bases, token, shift);
            if (item == null) return;
            ItemDrop.ItemData.SharedData shared = item.ItemDrop.m_itemData.m_shared;
            shared.m_armor = armor;
            shared.m_armorPerLevel = cape ? 0f : 5f; // (for upgrades at the dwarf smiths in a later update: +5 a level, the cape none; no effect at quality 1)
            shared.m_maxQuality = 1;        // bought, not crafted: nothing to upgrade it at
            shared.m_useDurability = false; // and nothing to repair it at
            shared.m_weight = weight;
            shared.m_movementModifier = pace;
            shared.m_damageModifiers = new List<HitData.DamageModPair>();
            shared.m_equipStatusEffect = null; // (nothing of its own: the set's bonus only)
            if (shared.m_itemType == ItemDrop.ItemData.ItemType.Helmet)
            {
                // (the hair under the helm or the hood, the beard as it is)
                shared.m_helmetHideHair = ItemDrop.ItemData.HelmetHairType.Hidden;
                shared.m_helmetHideBeard = ItemDrop.ItemData.HelmetHairType.Default;
            }
            Models.Dress(name, model, null);
            if (shared.m_itemType == ItemDrop.ItemData.ItemType.Chest || shared.m_itemType == ItemDrop.ItemData.ItemType.Legs) Models.Wear(name, model);
            if (cape) Models.WearCape(name, model);
        }

        static void Set(string setName, StatusEffect effect, params string[] pieces)
        {
            Sprite icon = null;
            foreach (string name in pieces)
            {
                GameObject prefab = PrefabManager.Instance.GetPrefab(name);
                ItemDrop drop = prefab != null ? prefab.GetComponent<ItemDrop>() : null;
                if (drop == null) continue;
                ItemDrop.ItemData.SharedData shared = drop.m_itemData.m_shared;
                shared.m_setName = setName;
                shared.m_setSize = pieces.Length;
                shared.m_setStatusEffect = effect;
                if (icon == null || shared.m_itemType == ItemDrop.ItemData.ItemType.Chest) icon = drop.m_itemData.GetIcon();
            }
            if (effect != null && icon != null) effect.m_icon = icon; // (the set's icon at the top of the screen: its chest's)
        }

        // ---- the body's own painting under them (the game's, for the leather chest and legs they were cloned from),
        // in their colours: where the skin would show at a joint bent hard, or the feet under the trousers ----

        // the hauberk: dark steel-grey
        static Color Steel(Color c)
        {
            float light = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
            Color result = new Color(0.10f, 0.11f, 0.12f) + new Color(0.34f, 0.35f, 0.38f) * light;
            result.a = c.a;
            return result;
        }

        // the greaves: dark wool, its lighter parts (the boots) brown leather
        static Color WoolAndBoots(Color c)
        {
            float light = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
            Color result = new Color(0.09f, 0.08f, 0.07f) + new Color(0.32f, 0.24f, 0.16f) * light;
            result.a = c.a;
            return result;
        }

        // the Raven's: near black, a little blue
        static Color Black(Color c)
        {
            float light = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
            Color result = new Color(0.06f, 0.06f, 0.07f) + new Color(0.20f, 0.20f, 0.24f) * light;
            result.a = c.a;
            return result;
        }

        // ---- his store: a trader of the game's, not running (ValhallaSpeaker speaks for him), as Hermóðr's; the
        // goods only once Starkaðr is beaten ----
        internal static Trader Store(Transform him)
        {
            GameObject go = new GameObject("IoV_BrokkrStore");
            go.transform.SetParent(him, false);
            go.transform.localPosition = Vector3.zero;
            Trader trader = go.AddComponent<Trader>();
            trader.enabled = false;
            trader.m_name = NameToken;
            trader.m_standRange = 15f;
            trader.m_greetRange = 6f;
            trader.m_byeRange = 9f;
            trader.m_hideDialogDelay = 5f;
            trader.m_randomTalkInterval = 40f;
            trader.m_dialogHeight = 1.9f;
            trader.m_randomTalk = new List<string>();
            trader.m_randomGreets = new List<string>();
            trader.m_randomGoodbye = new List<string>();
            trader.m_randomStartTrade = new List<string>();
            trader.m_randomBuy = new List<string>();
            trader.m_randomSell = new List<string>();
            trader.m_items = new List<Trader.TradeItem>();
            for (int i = 0; i < Goods.Length; i += 2)
            {
                GameObject item = PrefabManager.Instance.GetPrefab((string)Goods[i]);
                ItemDrop drop = item != null ? item.GetComponent<ItemDrop>() : null;
                if (drop == null) continue;
                trader.m_items.Add(new Trader.TradeItem
                {
                    m_prefab = drop, m_stack = 1, m_price = (int)Goods[i + 1], m_requiredGlobalKey = System.Array.IndexOf(Raven, (string)Goods[i]) >= 0 ? "" : ValhallaDuel.WonKey,
                    m_tooltip = "", m_name = "", m_buyPlayerEffects = new EffectList(),
                });
            }
            return trader;
        }

        internal static bool IsHis(Trader trader) { return trader != null && trader.m_name == NameToken; }

        // (development: iov_gifts ready) the sets' bonuses ready again
        internal static void Ready(Player player) { ArmourBonus.Ready(player); }

        // The Raven's pieces only for a player Odin has blessed (the user's, 2026-12-14): the blessing is the player's
        // own (their seen list), not the world's, so it can't be a trade's world key; each client lists its own player's.
        [HarmonyLib.HarmonyPatch(typeof(Trader), "GetAvailableItems")]
        static class RavenForTheBlessed
        {
            static void Postfix(Trader __instance, ref List<Trader.TradeItem> __result)
            {
                if (__result == null || !IsHis(__instance) || OdinBlessing.Has(Player.m_localPlayer)) return;
                __result = __result.FindAll(i => i.m_prefab == null || System.Array.IndexOf(Raven, i.m_prefab.name) < 0);
            }
        }
        static readonly string[] Wares = { "$iov_brokkr_wares1", "$iov_brokkr_wares2", "$iov_brokkr_wares3" };
        static int waresTurn;

        // The alt use key: his store, once the ring's champion is beaten; before, a word that the einherjar's gear is
        // for those the einherjar have taken in.
        internal static void Ask(Player player, ValhallaSpeaker him)
        {
            if (player == null || him == null) return;
            if (!Story.Key(ValhallaDuel.WonKey) && !OdinBlessing.Has(player)) { him.Say("$iov_brokkr_notyet"); return; }
            Trader store = him.GetComponentInChildren<Trader>(true);
            if (store != null && StoreGui.instance != null) StoreGui.instance.Show(store);
            him.Say(Wares[waresTurn++ % Wares.Length]);
        }
    }
}
