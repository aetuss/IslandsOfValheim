using System.Collections.Generic;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;

namespace IslandsOfValheim
{
    // Things to do at sea once the tale is done (2.2.1, the user's pick of the Fable review's ideas):
    //
    // - Kept waters: when every beacon a kind of islet needs burns (Needed: about three in five of the beacons its
    //   islets will have), its waters are kept, for the whole world. Everyone hears it, every islet of those waters
    //   is marked on each player's map, the compendium has a page of them, and a ship in kept waters takes half
    //   damage. (The beacons are counted by the server, from the braziers' own lit state: IsletBeacons.)
    // - Njörðr's offering: at the captain's statue in Sævar's harbour, a fish with a star or more for a boon of the
    //   sea god's, by the fish's waters: the wind at your back, serpents calmed, or the fishing grounds' pouches
    //   three times as often. Half an hour for a one-star fish, longer for more.
    static class SeaBoons
    {
        internal const string KeptEffect = "IoV_SE_Kept", WindEffect = "IoV_SE_NjordWind", CalmEffect = "IoV_SE_NjordCalm", BountyEffect = "IoV_SE_NjordBounty";
        internal static int KeptHash, WindHash, CalmHash, BountyHash;

        internal static void Register()
        {
            SE_Stats kept = SeafarerGear.Effect(KeptEffect, "iov_se_kept", false); // (no time of its own: on while you're in kept waters)
            kept.m_icon = Icon(Story.BrimOil, "Torch");
            KeptHash = kept.NameHash();
            SE_Stats wind = SeafarerGear.Effect(WindEffect, "iov_se_njordwind", false);
            wind.m_ttl = 1800f;
            wind.m_attributes = StatusEffect.StatusAttribute.SailingPower; // (the way Moder's power does it, as the gull feather)
            wind.m_icon = Icon(Story.GullFeather, "Feathers");
            WindHash = wind.NameHash();
            SE_Stats calm = SeafarerGear.Effect(CalmEffect, "iov_se_njordcalm", false);
            calm.m_ttl = 1800f;
            calm.m_icon = Icon(Story.SerpentCharm, "SerpentScale");
            CalmHash = calm.NameHash();
            SE_Stats bounty = SeafarerGear.Effect(BountyEffect, "iov_se_njordbounty", false);
            bounty.m_ttl = 1800f;
            bounty.m_icon = Icon(SeafarerGear.Lure, "FishingBait");
            BountyHash = bounty.NameHash();
        }

        static Sprite Icon(params string[] items)
        {
            foreach (string name in items)
            {
                GameObject prefab = PrefabManager.Instance.GetPrefab(name);
                ItemDrop drop = prefab != null ? prefab.GetComponent<ItemDrop>() : null;
                if (drop != null && drop.m_itemData.GetIcon() != null) return drop.m_itemData.GetIcon();
            }
            return null;
        }

        internal static bool Has(Character who, int effect)
        {
            SEMan effects = who != null ? who.GetSEMan() : null;
            return effects != null && effect != 0 && effects.HaveStatusEffect(effect);
        }

        // ---- kept waters ----

        internal static string KeptKey(IsletTier tier) { return "iovkept" + tier.Name.ToLowerInvariant(); }
        internal static bool IsKept(IsletTier tier) { return Story.Key(KeptKey(tier)); }
        internal static string Waters(IsletTier tier) { return "$iov_waters_" + tier.Name.ToLowerInvariant(); }

        // How many of a kind's beacons must burn: about three in five of those its islets will have (one in three
        // has a tower), at least one.
        internal static int Needed(IsletTier tier)
        {
            int islets = tier.Count != null ? tier.Count.Value : tier.DefaultCount;
            return Mathf.Max(1, Mathf.RoundToInt(islets * 0.33f * 0.6f));
        }

        // The kept kind whose waters these are, if any (the ring by the distance, the half of the world for the
        // outer ring's two kinds).
        internal static IsletTier KeptAt(Vector3 p)
        {
            int band = IsletTier.BandAt(new Vector2(p.x, p.z).magnitude);
            foreach (IsletTier tier in IsletTier.All)
                if (tier.Band == band && tier.Allows(p) && IsKept(tier)) return tier;
            return null;
        }

        // (server) The lit beacons of a kind, from the braziers themselves.
        internal static int CountLit(IsletTier tier)
        {
            int hash = IsletBeacons.PrefabName(tier).GetStableHashCode(), lit = 0;
            foreach (ZDO zdo in SeaChart.AllZdos())
                if (zdo.GetPrefab() == hash && zdo.GetBool(IsletBeacons.LitKey, false)) lit++;
            return lit;
        }

        // (server) A beacon of this kind was lit, or one of its lit ones visited: are its waters kept now?
        internal static void Check(IsletTier tier, int lit)
        {
            if (tier == null || IsKept(tier) || lit < Needed(tier)) return;
            Story.Set(KeptKey(tier));
            Plugin.Log.LogInfo("Kept waters: " + tier.Name + " (" + lit + " beacons burning)");
        }

        const string KeptRequestRpc = "IoV_KeptRequest", KeptAnswerRpc = "IoV_KeptAnswer";

        // (client) Every islet of a kept kind, for the map.
        static void RequestIslets(IsletTier tier)
        {
            if (ZRoutedRpc.instance == null) return;
            ZPackage request = new ZPackage();
            request.Write(IsletTier.All.IndexOf(tier));
            ZRoutedRpc.instance.InvokeRoutedRPC(SeaChart.ServerPeer(), KeptRequestRpc, request);
        }

        static void OnKeptRequest(long sender, ZPackage request)
        {
            if (ZNet.instance == null || !ZNet.instance.IsServer() || ZoneSystem.instance == null) return;
            int index = request.ReadInt();
            if (index < 0 || index >= IsletTier.All.Count) return;
            List<ZoneSystem.LocationInstance> islets = Commands.Islets(IsletTier.All[index]);
            ZPackage answer = new ZPackage();
            answer.Write(islets.Count);
            foreach (ZoneSystem.LocationInstance instance in islets) answer.Write(instance.m_position);
            ZRoutedRpc.instance.InvokeRoutedRPC(sender, KeptAnswerRpc, answer);
        }

        static void OnKeptAnswer(long sender, ZPackage answer)
        {
            Player player = Player.m_localPlayer;
            if (player == null || Minimap.instance == null) return;
            int count = answer.ReadInt(), added = 0;
            for (int i = 0; i < count; i++)
            {
                Vector3 islet = answer.ReadVector3();
                if (SeaChart.HasPin(islet)) continue;
                Minimap.instance.DiscoverLocation(islet, Minimap.PinType.Icon3, SeaChart.PinName, false);
                added++;
            }
            if (added > 0) player.Message(MessageHud.MessageType.TopLeft, Texts.Get("iov_beacon_reward", added.ToString()), 0, null, false);
        }

        [HarmonyPatch(typeof(Game), "Start")]
        static class RpcPatch
        {
            static void Postfix()
            {
                ZRoutedRpc.instance.Register<ZPackage>(KeptRequestRpc, OnKeptRequest);
                ZRoutedRpc.instance.Register<ZPackage>(KeptAnswerRpc, OnKeptAnswer);
            }
        }

        // (each player's own, in this world: told that these waters are kept)
        static string ToldKey(IsletTier tier) { return "iovkepttold" + tier.Name.ToLowerInvariant() + (ZNet.instance != null ? ZNet.instance.GetWorldUID().ToString() : ""); }

        static readonly System.Reflection.FieldInfo knownTexts = AccessTools.Field(typeof(Player), "m_knownTexts");

        // (client, now and then) Kept waters newly heard of; the page; the boon on a ship in them.
        internal static void Tick(Player player)
        {
            if (player == null || player.IsDead()) return;
            string page = null;
            foreach (IsletTier tier in IsletTier.All)
            {
                if (!IsKept(tier)) continue;
                page = (page ?? "$iov_kept_page_text") + "\n• " + Waters(tier);
                if (player.HaveSeenTutorial(ToldKey(tier))) continue;
                player.SetSeenTutorial(ToldKey(tier));
                string waters = Localization.instance != null ? Localization.instance.Localize(Waters(tier)) : tier.Name;
                player.Message(MessageHud.MessageType.Center, Texts.Get("iov_kept_now", waters), 0, null, false);
                RequestIslets(tier);
            }
            if (page != null)
            {
                Dictionary<string, string> known = knownTexts != null ? knownTexts.GetValue(player) as Dictionary<string, string> : null;
                string had;
                if (known != null && known.TryGetValue("$iov_kept_page", out had)) { if (had != page) known["$iov_kept_page"] = page; }
                else player.AddKnownText("$iov_kept_page", page);
            }
            Ship ship = Ship.GetLocalShip();
            bool kept = ship != null && KeptAt(ship.transform.position) != null;
            SEMan effects = player.GetSEMan();
            if (kept && !effects.HaveStatusEffect(KeptHash)) effects.AddStatusEffect(KeptHash, true);
            else if (!kept && effects.HaveStatusEffect(KeptHash)) effects.RemoveStatusEffect(KeptHash, true);
        }

        // A ship in kept waters takes half the damage (on its owner, where the damage is applied).
        [HarmonyPatch(typeof(WearNTear), "RPC_Damage")]
        static class KeptShipPatch
        {
            static void Prefix(WearNTear __instance, HitData hit)
            {
                if (hit == null || __instance.GetComponent<Ship>() == null || KeptAt(__instance.transform.position) == null) return;
                hit.ApplyModifier(0.5f);
            }
        }

        // ---- Njörðr's offering ----

        // Which boon a fish brings: the near waters' fish the wind, the open sea's and the mist's the calm, the far
        // and fiery waters' the bounty.
        static readonly string[] WindFish = { "Fish1", "Fish2", "Fish5", "Fish6" };
        static readonly string[] CalmFish = { "Fish3", "Fish7", "Fish8", "Fish9" };

        internal static void Offer(Player player, Vector3 at)
        {
            ItemDrop.ItemData best = null;
            List<ItemDrop.ItemData> fish = new List<ItemDrop.ItemData>();
            player.GetInventory().GetAllItems(ItemDrop.ItemData.ItemType.Fish, fish);
            foreach (ItemDrop.ItemData item in fish)
                if (item.m_quality >= 2 && (best == null || item.m_quality > best.m_quality)) best = item;
            if (best == null)
            {
                player.Message(MessageHud.MessageType.Center, "$iov_njord_need", 0, null, false);
                return;
            }
            string prefab = best.m_dropPrefab != null ? best.m_dropPrefab.name : "";
            int stars = best.m_quality - 1;
            int effect = System.Array.IndexOf(WindFish, prefab) >= 0 ? WindHash : System.Array.IndexOf(CalmFish, prefab) >= 0 ? CalmHash : BountyHash;
            string name = Localization.instance != null ? Localization.instance.Localize(best.m_shared.m_name) : best.m_shared.m_name;
            player.GetInventory().RemoveOneItem(best);
            SEMan effects = player.GetSEMan();
            foreach (int other in new[] { WindHash, CalmHash, BountyHash }) if (other != effect && effects.HaveStatusEffect(other)) effects.RemoveStatusEffect(other, true); // (one boon at a time)
            effects.AddStatusEffect(effect, true);
            StatusEffect given = effects.GetStatusEffect(effect);
            if (given != null) given.m_ttl = stars <= 1 ? 1800f : stars == 2 ? 2700f : 3600f;
            RanPrice.LocalFx("fx_guardstone_activate", at + Vector3.up * 1.2f);
            LightBeam.Over(at, 3.5f, 1.2f, 0.6f, 1.6f, true);
            player.Message(MessageHud.MessageType.Center, Texts.Get("iov_njord_taken", name), 0, null, false);
            Plugin.Debug("Njörðr: " + prefab + " (" + stars + " stars) offered for " + (effect == WindHash ? "the wind" : effect == CalmHash ? "the calm" : "the bounty"));
        }
    }

    // On the plugin: SeaBoons' look now and then.
    class SeaBoonsTicker : MonoBehaviour
    {
        void Start() { InvokeRepeating("Tick", 3f, 2f); }

        void Tick()
        {
            if (ZNet.instance == null || ZoneSystem.instance == null) return;
            SeaBoons.Tick(Player.m_localPlayer);
        }
    }

    // The captain's statue in Sævar's harbour: an offering to Njörðr.
    class NjordStatue : MonoBehaviour, Hoverable, Interactable
    {
        float usedAt = -10f;

        public string GetHoverText()
        {
            return Localization.instance.Localize("$iov_njord_statue\n[<color=yellow><b>$KEY_Use</b></color>] $iov_njord_offer");
        }

        public string GetHoverName() { return Localization.instance.Localize("$iov_njord_statue"); }

        public float GetHoverOffset() { return 0f; }

        public bool Interact(Humanoid user, bool hold, bool alt)
        {
            Player player = user as Player;
            if (hold || player == null || player != Player.m_localPlayer || Time.time - usedAt < 1.5f) return false;
            usedAt = Time.time;
            SeaBoons.Offer(player, transform.position);
            return true;
        }

        public bool UseItem(Humanoid user, ItemDrop.ItemData item) { return false; }
    }
}
