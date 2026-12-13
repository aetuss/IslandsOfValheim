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

        // prefab, price (the user's to agree)
        static readonly object[] Goods =
        {
            EinherjarHelm, 800, EinherjarChest, 1200, EinherjarLegs, 1000, EinherjarCape, 600,
            RavenHood, 700, RavenChest, 1000, RavenLegs, 850, RavenCape, 650,
        };

        internal static void Register()
        {
            // ---- the Einherjar's ----
            SE_Stats helm = SeafarerGear.Effect("IoV_SE_EinherjarHelm", "iov_se_einherjarhelm", true);
            helm.m_skillLevel = Skills.SkillType.Blocking; helm.m_skillLevelModifier = 10f;
            SE_Stats hauberk = SeafarerGear.Effect("IoV_SE_EinherjarHauberk", "iov_se_einherjarchest", true);
            hauberk.m_staggerModifier = -0.25f;                      // (a quarter less stagger from blows)
            SE_Stats greaves = SeafarerGear.Effect("IoV_SE_EinherjarGreaves", "iov_se_einherjarlegs", true);
            greaves.m_addMaxCarryWeight = 50f;
            SE_Stats cloak = SeafarerGear.Effect("IoV_SE_EinherjarCloak", "iov_se_einherjarcape", true);
            cloak.m_healthRegenMultiplier = 1.15f;
            SE_Stats chosen = SeafarerGear.Effect("IoV_SE_Einherjar", "iov_se_einherjar", false);
            chosen.m_modifyAttackSkill = Skills.SkillType.All; chosen.m_damageModifier = 1.10f;
            chosen.m_staggerModifier = -0.15f;

            // (the numbers the user's, 2026-12-14: a little above the game's best at its highest quality, read from the game
            // in the model tour: Deep North's heavy 50 a piece, its medium 40, the best capes 18)
            Piece(EinherjarHelm, new[] { "HelmetLeather" }, "iov_einherjarhelm", 50f, 3f, 0f, helm, null, "einherjarhelm", false);
            Piece(EinherjarChest, new[] { "ArmorLeatherChest" }, "iov_einherjarchest", 54f, 10f, -0.05f, hauberk, Steel, "einherjarchest", false);
            Piece(EinherjarLegs, new[] { "ArmorLeatherLegs" }, "iov_einherjarlegs", 52f, 10f, -0.05f, greaves, WoolAndBoots, "einherjarlegs", false);
            Piece(EinherjarCape, new[] { "CapeDeerHide", "CapeLinen" }, "iov_einherjarcape", 16f, 4f, 0f, cloak, null, "einherjarcape", true);
            Resist(EinherjarCape, HitData.DamageType.Frost);
            Set("IoV_Einherjar", chosen, EinherjarHelm, EinherjarChest, EinherjarLegs, EinherjarCape);
            // (and the einherjar's own: they fall each day and rise again by evening; Rise)
            SE_Stats rest = SeafarerGear.Effect(RiseRest, "iov_se_riserest", false);
            rest.m_ttl = RiseEvery;
            rest.m_icon = chosen.m_icon;
            setHash = chosen.NameHash();
            restHash = rest.NameHash();

            // ---- the Raven's ----
            SE_Stats hood = SeafarerGear.Effect("IoV_SE_RavenHood", "iov_se_ravenhood", true);
            hood.m_skillLevel = Skills.SkillType.Bows; hood.m_skillLevelModifier = 15f;
            SE_Stats jerkin = SeafarerGear.Effect("IoV_SE_RavenJerkin", "iov_se_ravenchest", true);
            jerkin.m_sneakStaminaUseModifier = -0.25f;
            SE_Stats leggings = SeafarerGear.Effect("IoV_SE_RavenLeggings", "iov_se_ravenlegs", true);
            leggings.m_speedModifier = 0.05f;
            SE_Stats wing = SeafarerGear.Effect("IoV_SE_RavenCloak", "iov_se_ravencape", true);
            wing.m_maxMaxFallSpeed = 5f; wing.m_fallDamageModifier = -1f; // (falling as a feather: the game's feather cape)
            SE_Stats ravens = SeafarerGear.Effect("IoV_SE_Raven", "iov_se_raven", false);
            ravens.m_skillLevel = Skills.SkillType.Sneak; ravens.m_skillLevelModifier = 20f;
            ravens.m_modifyAttackSkill = Skills.SkillType.Bows; ravens.m_damageModifier = 1.15f;
            ravens.m_noiseModifier = -0.5f;

            Piece(RavenHood, new[] { "HelmetLeather" }, "iov_ravenhood", 40f, 1f, 0f, hood, null, "ravenhood", false);
            Piece(RavenChest, new[] { "ArmorLeatherChest" }, "iov_ravenchest", 42f, 5f, 0f, jerkin, Black, "ravenchest", false);
            Piece(RavenLegs, new[] { "ArmorLeatherLegs" }, "iov_ravenlegs", 40f, 5f, 0f, leggings, Black, "ravenlegs", false);
            Piece(RavenCape, new[] { "CapeDeerHide", "CapeLinen" }, "iov_ravencape", 14f, 3f, 0f, wing, null, "ravencape", true);
            Set("IoV_Raven", ravens, RavenHood, RavenChest, RavenLegs, RavenCape);
        }

        // One piece: the game's cloned, its armour, weight and pace its own, its look our model's (a helm seated on the
        // head, a chest's or legs' worn on the body's bones, a cape on the game's cape cloth).
        static void Piece(string name, string[] bases, string token, float armor, float weight, float pace, StatusEffect effect, Recolor.Shift shift, string model, bool cape)
        {
            Jotunn.Entities.CustomItem item = SeafarerGear.Clone(name, bases, token, shift);
            if (item == null) return;
            ItemDrop.ItemData.SharedData shared = item.ItemDrop.m_itemData.m_shared;
            shared.m_armor = armor;
            shared.m_armorPerLevel = 0f;
            shared.m_maxQuality = 1;        // bought, not crafted: nothing to upgrade it at
            shared.m_useDurability = false; // and nothing to repair it at
            shared.m_weight = weight;
            shared.m_movementModifier = pace;
            shared.m_damageModifiers = new List<HitData.DamageModPair>();
            shared.m_equipStatusEffect = effect;
            if (shared.m_itemType == ItemDrop.ItemData.ItemType.Helmet)
            {
                // (the hair under the helm or the hood, the beard as it is)
                shared.m_helmetHideHair = ItemDrop.ItemData.HelmetHairType.Hidden;
                shared.m_helmetHideBeard = ItemDrop.ItemData.HelmetHairType.Default;
            }
            Models.Dress(name, model, null);
            if (shared.m_itemType == ItemDrop.ItemData.ItemType.Chest || shared.m_itemType == ItemDrop.ItemData.ItemType.Legs) Models.Wear(name, model);
            if (cape) Models.WearCape(name, model);
            if (effect != null) effect.m_icon = item.ItemDrop.m_itemData.GetIcon();
        }

        static void Resist(string name, HitData.DamageType type)
        {
            GameObject prefab = PrefabManager.Instance.GetPrefab(name);
            ItemDrop drop = prefab != null ? prefab.GetComponent<ItemDrop>() : null;
            if (drop == null) return;
            drop.m_itemData.m_shared.m_damageModifiers.Add(new HitData.DamageModPair { m_type = type, m_modifier = HitData.DamageModifier.Resistant });
        }

        static void Set(string setName, SE_Stats effect, params string[] pieces)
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
                    m_prefab = drop, m_stack = 1, m_price = (int)Goods[i + 1], m_requiredGlobalKey = ValhallaDuel.WonKey,
                    m_tooltip = "", m_name = "", m_buyPlayerEffects = new EffectList(),
                });
            }
            return trader;
        }

        internal static bool IsHis(Trader trader) { return trader != null && trader.m_name == NameToken; }

        // ---- the Einherjar's full set: rise again (the user's, 2026-12-14). Once in twenty minutes, a blow that would
        // kill you leaves you standing at a quarter of your health instead, in Valhalla's light; an icon counts down till
        // it can again. When it last did is kept with the player (their custom data, the world's time), so leaving and
        // coming back doesn't give it again sooner. On the local player's own client (a player's damage is applied
        // there; the death itself is checked later, in the character's fixed update). ----
        const string RiseRest = "IoV_SE_RiseRest", RiseKey = "IoV_RiseAt";
        const float RiseEvery = 1200f, RiseTo = 0.25f;
        static int setHash, restHash;

        static double Now { get { return ZNet.instance != null ? ZNet.instance.GetTimeSeconds() : 0.0; } }

        static bool CanRise(Player player)
        {
            string at;
            double was;
            if (!player.m_customData.TryGetValue(RiseKey, out at) || !double.TryParse(at, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out was)) return true;
            double since = Now - was;
            return since < 0.0 || since >= RiseEvery; // (a time ahead of the world's: another world's, not a rest)
        }

        [HarmonyLib.HarmonyPatch(typeof(Character), "ApplyDamage")]
        static class Rise
        {
            static void Postfix(Character __instance)
            {
                Player player = __instance as Player;
                if (player == null || player != Player.m_localPlayer || setHash == 0 || player.IsDead() || player.GetHealth() > 0f) return;
                SEMan effects = player.GetSEMan();
                if (effects == null || !effects.HaveStatusEffect(setHash) || player.InGodMode() || !CanRise(player)) return;
                player.m_customData[RiseKey] = Now.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
                player.SetHealth(player.GetMaxHealth() * RiseTo);
                StatusEffect rest = effects.AddStatusEffect(restHash, true, 0, 0f, (short)0);
                if (rest != null) rest.m_ttl = RiseEvery;
                LightBeam.Over(player.transform.position, 2.2f, 1.2f, 0.7f, 1.6f, true);
                player.Message(MessageHud.MessageType.Center, "$iov_rise_msg");
                Plugin.Debug("Einherjar: " + player.GetPlayerName() + " rises again at " + player.GetHealth().ToString("F0") + " health");
            }
        }

        // (development: iov_gifts ready) the rise given back
        internal static void Ready(Player player) { player.m_customData.Remove(RiseKey); }

        static readonly string[] Wares = { "$iov_brokkr_wares1", "$iov_brokkr_wares2", "$iov_brokkr_wares3" };
        static int waresTurn;

        // The alt use key: his store, once the ring's champion is beaten; before, a word that the einherjar's gear is
        // for those the einherjar have taken in.
        internal static void Ask(Player player, ValhallaSpeaker him)
        {
            if (player == null || him == null) return;
            if (!Story.Key(ValhallaDuel.WonKey)) { him.Say("$iov_brokkr_notyet"); return; }
            Trader store = him.GetComponentInChildren<Trader>(true);
            if (store != null && StoreGui.instance != null) StoreGui.instance.Show(store);
            him.Say(Wares[waresTurn++ % Wares.Length]);
        }
    }
}
