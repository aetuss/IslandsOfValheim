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

        // (server) How many of a kind's beacons must burn: about three in five of those its islets will have (one in
        // three has a tower), at least one; but never more than there are, or will be on the islets still to be
        // reached (each tower is a throw of the dice as its islet is made, so a kind can have fewer than its share:
        // the Fable review of 2026-12-01).
        internal static int Needed(IsletTier tier, int beacons)
        {
            int islets = tier.Count != null ? tier.Count.Value : tier.DefaultCount;
            int want = Mathf.Max(1, Mathf.RoundToInt(islets * 0.33f * 0.6f));
            int unplaced = 0;
            foreach (ZoneSystem.LocationInstance instance in Commands.Islets(tier)) if (!instance.m_placed) unplaced++;
            int could = beacons + Mathf.FloorToInt(unplaced * 0.33f);
            return Mathf.Clamp(want, 1, Mathf.Max(1, could));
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

        // (server) Every kind's beacons, in one look over the world's objects: [kind] = { burning, there }.
        internal static Dictionary<IsletTier, int[]> Tally()
        {
            Dictionary<int, int[]> byHash = new Dictionary<int, int[]>();
            Dictionary<IsletTier, int[]> result = new Dictionary<IsletTier, int[]>();
            foreach (IsletTier tier in IsletTier.All)
            {
                int[] counts = new int[2];
                foreach (string name in IsletBeacons.PrefabNames(tier)) byHash[name.GetStableHashCode()] = counts; // (its old braziers and its lighthouses together)
                result[tier] = counts;
            }
            foreach (ZDO zdo in SeaChart.AllZdos())
            {
                int[] counts;
                if (!byHash.TryGetValue(zdo.GetPrefab(), out counts)) continue;
                counts[1]++;
                if (zdo.GetBool(IsletBeacons.LitKey, false)) counts[0]++;
            }
            return result;
        }

        // (server) A beacon of this kind was lit, or one of its lit ones visited: are its waters kept now?
        internal static void Check(IsletTier tier, int lit, int needed)
        {
            if (tier == null || IsKept(tier) || lit < needed) return;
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

        // ---- the beacons burning, for the compendium's page (the user's ask, 2026-12-01: not only iov_info) ----

        const string TallyRequestRpc = "IoV_BeaconTallyRequest", TallyAnswerRpc = "IoV_BeaconTallyAnswer";
        const float TallyEvery = 120f;
        static int[] tallyLit, tallyNeeded; // (client) the server's last answer, by kind
        static float tallyAskedAt = -1000f;
        static ZNet tallyWorld;

        // (client) Ask the server how many burn of each kind, now (after a beacon is lit) or now and then.
        internal static void AskTally()
        {
            if (ZRoutedRpc.instance == null) return;
            tallyAskedAt = Time.time;
            ZRoutedRpc.instance.InvokeRoutedRPC(SeaChart.ServerPeer(), TallyRequestRpc, new ZPackage());
        }

        // (server) The last count, kept a while: every player asks every two minutes, and each count is a look over
        // all the world's objects (the Fable review of 2026-12-01). A beacon's request forgets it (ForgetTally).
        const float TallyKeep = 120f; // (2.3.2: was 45 s; a big world's look over all its objects is a hitch on the server)
        static int[] servedLit, servedNeeded;
        static float servedAt = -1000f;
        static ZNet servedWorld;

        internal static void ForgetTally() { servedLit = servedNeeded = null; }

        static void OnTallyRequest(long sender, ZPackage request)
        {
            if (ZNet.instance == null || !ZNet.instance.IsServer() || ZoneSystem.instance == null) return;
            if (servedLit == null || servedWorld != ZNet.instance || Time.time - servedAt > TallyKeep)
            {
                Dictionary<IsletTier, int[]> counts = Tally();
                servedLit = new int[IsletTier.All.Count];
                servedNeeded = new int[IsletTier.All.Count];
                for (int i = 0; i < IsletTier.All.Count; i++)
                {
                    IsletTier tier = IsletTier.All[i];
                    servedLit[i] = counts[tier][0];
                    servedNeeded[i] = Needed(tier, counts[tier][1]);
                    // (fewer needed now, as islets without a beacon were placed, or a beacon's light counted late:
                    // kept here too, not only when a beacon is lit or visited; the page would read "3 / 3" otherwise)
                    Check(tier, servedLit[i], servedNeeded[i]);
                }
                servedAt = Time.time;
                servedWorld = ZNet.instance;
            }
            ZPackage answer = new ZPackage();
            answer.Write(servedLit.Length);
            for (int i = 0; i < servedLit.Length; i++)
            {
                answer.Write(servedLit[i]);
                answer.Write(servedNeeded[i]);
            }
            ZRoutedRpc.instance.InvokeRoutedRPC(sender, TallyAnswerRpc, answer);
        }

        static void OnTallyAnswer(long sender, ZPackage answer)
        {
            int count = answer.ReadInt();
            int[] lit = new int[IsletTier.All.Count], needed = new int[IsletTier.All.Count];
            for (int i = 0; i < count; i++)
            {
                int l = answer.ReadInt(), n = answer.ReadInt();
                if (i < lit.Length) { lit[i] = l; needed[i] = n; }
            }
            tallyLit = lit;
            tallyNeeded = needed;
        }

        [HarmonyPatch(typeof(Game), "Start")]
        static class RpcPatch
        {
            static void Postfix()
            {
                ZRoutedRpc.instance.Register<ZPackage>(KeptRequestRpc, OnKeptRequest);
                ZRoutedRpc.instance.Register<ZPackage>(KeptAnswerRpc, OnKeptAnswer);
                ZRoutedRpc.instance.Register<ZPackage>(TallyRequestRpc, OnTallyRequest);
                ZRoutedRpc.instance.Register<ZPackage>(TallyAnswerRpc, OnTallyAnswer);
            }
        }

        // (each player's own, in this world: told that these waters are kept)
        static string ToldKey(IsletTier tier) { return "iovkepttold" + tier.Name.ToLowerInvariant() + (ZNet.instance != null ? ZNet.instance.GetWorldUID().ToString() : ""); }

        static readonly System.Reflection.FieldInfo knownTexts = AccessTools.Field(typeof(Player), "m_knownTexts");

        // (client, now and then) Kept waters newly heard of; the page; the boon on a ship in them.
        internal static void Tick(Player player)
        {
            if (player == null || player.IsDead()) return;
            if (tallyWorld != ZNet.instance) { tallyWorld = ZNet.instance; tallyLit = tallyNeeded = null; tallyAskedAt = -1000f; }
            if (Time.time - tallyAskedAt > TallyEvery) AskTally();
            // The page: each kind's waters, kept or how many burn of how many they need; there once a beacon burns
            // somewhere in the world (or some waters are kept).
            string page = null, lines = "";
            bool any = false;
            for (int i = 0; i < IsletTier.All.Count; i++)
            {
                IsletTier tier = IsletTier.All[i];
                string waters = Localization.instance != null ? Localization.instance.Localize(Waters(tier)) : tier.Name;
                if (IsKept(tier)) { lines += "\n• " + Texts.Get("iov_kept_line_done", waters); any = true; }
                else if (tallyLit != null)
                {
                    lines += "\n• " + Texts.Get("iov_kept_line", waters, Mathf.Min(tallyLit[i], tallyNeeded[i]).ToString(), tallyNeeded[i].ToString());
                    if (tallyLit[i] > 0) any = true;
                }
            }
            if (any) page = "$iov_kept_page_text" + lines;
            foreach (IsletTier tier in IsletTier.All)
            {
                if (!IsKept(tier)) continue;
                if (player.HaveSeenTutorial(ToldKey(tier))) continue;
                player.SetSeenTutorial(ToldKey(tier));
                string waters = Localization.instance != null ? Localization.instance.Localize(Waters(tier)) : tier.Name;
                player.Message(MessageHud.MessageType.Center, Texts.Get("iov_kept_now", waters), 0, null, false);
                RequestIslets(tier);
            }
            // (the page goes with the character, from world to world: written for this world, or taken away where
            // nothing is kept; the Fable review of 2026-12-01)
            Dictionary<string, string> known = knownTexts != null ? knownTexts.GetValue(player) as Dictionary<string, string> : null;
            string had;
            bool has = known != null && known.TryGetValue("$iov_kept_page", out had);
            if (page != null)
            {
                if (known != null && known.TryGetValue("$iov_kept_page", out had)) { if (had != page) known["$iov_kept_page"] = page; }
                else player.AddKnownText("$iov_kept_page", page);
            }
            // (not before the server's first answer: taken away and written again a moment later, it came as a new
            // text at every login; the Fable review of 2026-12-01)
            else if (has && tallyLit != null) known.Remove("$iov_kept_page");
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

        // (the fish chosen: one used on the statue from the hotbar; else the one with the most stars carried)
        internal static void Offer(Player player, Vector3 at, ItemDrop.ItemData chosen)
        {
            ItemDrop.ItemData best = null;
            if (chosen != null)
            {
                if (chosen.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Fish && chosen.m_quality >= 2) best = chosen;
            }
            else
            {
                List<ItemDrop.ItemData> fish = new List<ItemDrop.ItemData>();
                player.GetInventory().GetAllItems(ItemDrop.ItemData.ItemType.Fish, fish);
                foreach (ItemDrop.ItemData item in fish)
                    if (item.m_quality >= 2 && (best == null || item.m_quality > best.m_quality)) best = item;
            }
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
            SeaBoons.Offer(player, transform.position, null);
            return true;
        }

        // A fish used on it from the hotbar: that one is offered (the Fable review of 2026-12-01: with only E, the
        // fish with the most stars was always taken, whichever boon you wanted).
        public bool UseItem(Humanoid user, ItemDrop.ItemData item)
        {
            Player player = user as Player;
            if (player == null || player != Player.m_localPlayer || item == null || item.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Fish) return false;
            if (Time.time - usedAt < 1.5f) return true;
            usedAt = Time.time;
            SeaBoons.Offer(player, transform.position, item);
            return true;
        }
    }
}
