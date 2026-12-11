using System.Collections.Generic;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace IslandsOfValheim
{
    // Hermóðr's goods (Rán's price, part 3; the user's, 2026-11-22): things for the road, as the Allfather's
    // messenger who rode nine nights to Hel would carry. Bought from him in Valhalla (Alt + use); none crafted.
    // - Sleipnir's Shoe: a trinket; you run 10% faster, and running costs a fifth less stamina. (The game has
    //   no horseshoe: the iron stamina trinket's look, darkened to old iron.)
    // - Hermóðr's Honey: food that fills your stamina well (the game's honey).
    // - Nine Nights Flask: for ten minutes, running costs half the stamina (a mead, night-blue).
    static class Hermod
    {
        internal const string Shoe = "IoV_SleipnirShoe";
        internal const string Honey = "IoV_HermodHoney";
        internal const string Flask = "IoV_NineNightsFlask";
        internal const string NameToken = "$iov_hermod";

        // prefab, stack, price (the user's prices)
        static readonly object[] Goods =
        {
            Shoe, 1, 1000,
            Honey, 5, 500,
            Flask, 3, 300,
        };

        internal static void Register()
        {
            SE_Stats shoe = SeafarerGear.Effect("IoV_SE_SleipnirShoe", "iov_se_shoe", false);
            shoe.m_speedModifier = 0.1f;
            shoe.m_runStaminaDrainModifier = -0.2f;
            CustomItem trinket = SeafarerGear.Clone(Shoe, new[] { "TrinketIronStamina", "TrinketBronzeStamina", "TrinketIronHealth" }, "iov_hermod_shoe", Recolor.ToHue(0.6f, 0.1f, 0.85f));
            if (trinket != null)
            {
                ItemDrop.ItemData.SharedData shared = trinket.ItemDrop.m_itemData.m_shared;
                shared.m_equipStatusEffect = shoe;
                shared.m_maxQuality = 1;
                Models.Dress(Shoe, "sleipnirshoe", null); // (its own model: the great horseshoe, eight gold nails)
                shoe.m_icon = trinket.ItemDrop.m_itemData.GetIcon();
            }

            // (the game's honey as it is: 2.1.15's warmer tint made it read as an orange lump in the bag)
            SeafarerGear.Food(Honey, new[] { "Honey" }, "iov_hermod_honey", 20f, 70f, 1800f, 2f, Recolor.Pale(1f, 1f));
            Models.Dress(Honey, "hermodhoney", null); // (its own model: a birch honey pot brimming, a dipper in it)

            SE_Stats nights = SeafarerGear.Effect("IoV_SE_NineNights", "iov_se_flask", false);
            nights.m_ttl = 600f;
            nights.m_runStaminaDrainModifier = -0.5f;
            CustomItem flask = SeafarerGear.Clone(Flask, new[] { "MeadStaminaMedium", "MeadStaminaMinor" }, "iov_hermod_flask", Recolor.ToHue(0.64f, 0.55f, 0.6f));
            if (flask != null)
            {
                ItemDrop.ItemData.SharedData shared = flask.ItemDrop.m_itemData.m_shared;
                shared.m_consumeStatusEffect = nights;
                shared.m_maxStackSize = 10;
                Models.Dress(Flask, "ninenightsflask", null); // (its own model: a rider's flat leather flask, nine brass studs)
                nights.m_icon = flask.ItemDrop.m_itemData.GetIcon();
            }
        }

        // His store: a trader of the game's, not running (no talk or turning of its own: ValhallaSpeaker speaks
        // for him), on a little thing of its own at his side. As with Sævar's, every field the store reads filled.
        internal static Trader Store(Transform him)
        {
            GameObject go = new GameObject("IoV_HermodStore");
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
            trader.m_dialogHeight = 2.2f;
            trader.m_randomTalk = new List<string>();
            trader.m_randomGreets = new List<string>();
            trader.m_randomGoodbye = new List<string>();
            trader.m_randomStartTrade = new List<string>();
            trader.m_randomBuy = new List<string>();
            trader.m_randomSell = new List<string>();
            trader.m_items = new List<Trader.TradeItem>();
            for (int i = 0; i < Goods.Length; i += 3)
            {
                GameObject item = PrefabManager.Instance.GetPrefab((string)Goods[i]);
                ItemDrop drop = item != null ? item.GetComponent<ItemDrop>() : null;
                if (drop == null) continue;
                trader.m_items.Add(new Trader.TradeItem
                {
                    m_prefab = drop, m_stack = (int)Goods[i + 1], m_price = (int)Goods[i + 2], m_requiredGlobalKey = "",
                    m_tooltip = "", m_name = "", m_buyPlayerEffects = new EffectList(),
                });
            }
            return trader;
        }

        internal static bool IsHis(Trader trader) { return trader != null && trader.m_name == NameToken; }
    }
}
