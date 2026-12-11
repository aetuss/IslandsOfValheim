using System.Collections.Generic;
using HarmonyLib;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace IslandsOfValheim
{
    // The sea vegvisir shard: found in islet chests, used from the inventory, it marks the closest islet
    // nobody has visited yet on the map, so one islet leads to the next. Only the server knows where the
    // islets are, so using it asks the server over an RPC and the answer places the pin.
    static class SeaChart
    {
        internal const string PrefabName = "IoV_SeaChart";
        const string Token = "$iov_seachart";
        internal const string PinName = "$iov_pin_islet";
        const string RequestRpc = "IoV_SeaChartRequest";
        const string AnswerRpc = "IoV_SeaChartAnswer";
        // the server sends the closest few, the client skips islets it already has a pin for (8 till 2.2.1: once
        // those were all pinned the shard said none was left while islets still were, further out; the Fable
        // review of 2026-11-28)
        const int Candidates = 64;
        const float PinnedRadius = 60f;

        internal static GameObject Prefab;
        static float waitingSince = -100f;

        static readonly System.Reflection.MethodInfo serverPeerId = AccessTools.Method(typeof(ZRoutedRpc), "GetServerPeerID");
        static readonly System.Reflection.MethodInfo closestPin = AccessTools.Method(typeof(Minimap), "GetClosestPin", new[] { typeof(Vector3), typeof(float), typeof(bool) });

        internal static void Register()
        {
            ItemConfig config = new ItemConfig();
            config.Name = Token;
            config.Description = Token + "_desc";
            config.Weight = 0.2f;
            config.StackSize = 10;
            CustomItem item = new CustomItem(PrefabName, "VegvisirShard_Bonemass", config);
            if (item.ItemDrop == null)
            {
                Plugin.Log.LogWarning("Could not make the sea vegvisir shard; island chests won't have any.");
                return;
            }
            ItemDrop.ItemData.SharedData shared = item.ItemDrop.m_itemData.m_shared;
            shared.m_itemType = ItemDrop.ItemData.ItemType.Misc;
            shared.m_teleportable = true;
            ItemManager.Instance.AddItem(item);
            Prefab = item.ItemPrefab;
            Models.Dress(PrefabName, "seachart", null); // (its own model: a sea-worn runestone shard, the wayfinder alight on it)
        }

        internal static long ServerPeer()
        {
            return (long)serverPeerId.Invoke(ZRoutedRpc.instance, null);
        }

        // Whether the map already has a pin at this islet (from a shard, a beacon or the player).
        internal static bool HasPin(Vector3 islet)
        {
            return closestPin.Invoke(Minimap.instance, new object[] { islet, PinnedRadius, false }) != null;
        }

        internal static void RegisterRpcs()
        {
            ZRoutedRpc.instance.Register<ZPackage>(RequestRpc, OnRequest);
            ZRoutedRpc.instance.Register<ZPackage>(AnswerRpc, OnAnswer);
        }

        internal static bool IsShard(ItemDrop.ItemData item)
        {
            return item != null && item.m_shared != null && item.m_shared.m_name == Token;
        }

        // Client: ask the server for islets near the player. The shard is only used up once one is pinned.
        static void Use()
        {
            if (Time.time - waitingSince < 5f || ZRoutedRpc.instance == null) return;
            waitingSince = Time.time;
            ZPackage request = new ZPackage();
            request.Write(Player.m_localPlayer.transform.position);
            ZRoutedRpc.instance.InvokeRoutedRPC(ServerPeer(), RequestRpc, request);
        }

        // Server: the closest islets whose treasure is still there, of the tier of these waters or a tougher one
        // (any such islet if none of those is left), closest first. (Till 2.2.1: islets nobody had been near,
        // so one only sailed past was never shown again, nor one built at once in an existing world, and once
        // every islet had been near the shards did nothing; the Fable review of 2026-11-28.)
        static void OnRequest(long sender, ZPackage request)
        {
            if (ZNet.instance == null || !ZNet.instance.IsServer() || ZoneSystem.instance == null) return;
            Vector3 from = request.ReadVector3();
            int here = IsletTier.BandAt(new Vector2(from.x, from.z).magnitude);
            List<ZoneSystem.LocationInstance> unvisited = new List<ZoneSystem.LocationInstance>();
            List<ZoneSystem.LocationInstance> further = new List<ZoneSystem.LocationInstance>();
            List<Vector3> full = ChestsWithLoot();
            foreach (ZoneSystem.LocationInstance instance in Commands.Islets(null))
            {
                // (one never built has its treasure still, of course; a built one, if a chest of its is not empty)
                if (instance.m_placed && !Near(full, instance.m_position, LootReach)) continue;
                unvisited.Add(instance);
                if (Band(instance) >= here) further.Add(instance);
            }
            List<ZoneSystem.LocationInstance> pick = further.Count > 0 ? further : unvisited;
            pick.Sort((a, b) => Commands.Distance(a, from).CompareTo(Commands.Distance(b, from)));

            ZPackage answer = new ZPackage();
            int count = Mathf.Min(Candidates, pick.Count);
            answer.Write(count);
            for (int i = 0; i < count; i++) answer.Write(pick[i].m_position);
            ZRoutedRpc.instance.InvokeRoutedRPC(sender, AnswerRpc, answer);
            Plugin.Debug("Sea chart: sent " + count + " islets to " + sender);
        }

        // How far from a (small) islet's middle its chest and its hoard can be; islets lie hundreds of metres apart.
        const float LootReach = 60f;

        static readonly System.Reflection.FieldInfo zdosByID = AccessTools.Field(typeof(ZDOMan), "m_objectsByID");

        // (server) Every object of the world's, as it's kept (not only those loaded near someone).
        internal static IEnumerable<ZDO> AllZdos()
        {
            System.Collections.IDictionary all = zdosByID != null && ZDOMan.instance != null ? zdosByID.GetValue(ZDOMan.instance) as System.Collections.IDictionary : null;
            if (all == null) yield break;
            foreach (object value in all.Values)
            {
                ZDO zdo = value as ZDO;
                if (zdo != null) yield return zdo;
            }
        }

        // (server) Where the islets' chests are that still hold something, or were never opened at all: one pass
        // over the world's objects.
        static List<Vector3> ChestsWithLoot()
        {
            List<Vector3> found = new List<Vector3>();
            HashSet<int> chests = new HashSet<int>();
            foreach (IsletTier tier in IsletTier.All)
            {
                chests.Add(tier.ChestName.GetStableHashCode());
                chests.Add(tier.HoardName.GetStableHashCode());
            }
            Inventory look = new Inventory("", null, 8, 8);
            foreach (ZDO zdo in AllZdos())
            {
                if (!chests.Contains(zdo.GetPrefab())) continue;
                bool full = !zdo.GetBool("addedDefaultItems", false); // (never woken: its treasure not yet put in)
                if (!full)
                {
                    // (the game keeps a chest's things as bytes, not text: the Fable review of 2026-12-01)
                    byte[] items = zdo.GetByteArray("items", null);
                    if (items != null && items.Length > 0)
                    {
                        try { look.RemoveAll(); look.Load(new ZPackage(items)); full = look.NrOfItems() > 0; }
                        catch (System.Exception) { full = true; } // (can't tell: as if there's something)
                    }
                }
                if (full) found.Add(zdo.GetPosition());
            }
            return found;
        }

        static bool Near(List<Vector3> points, Vector3 at, float reach)
        {
            foreach (Vector3 p in points)
                if (new Vector2(p.x - at.x, p.z - at.z).sqrMagnitude < reach * reach) return true;
            return false;
        }

        static System.Collections.IEnumerator ShowLater(Vector3 islet)
        {
            yield return new WaitForSeconds(0.3f);
            if (Minimap.instance != null && !InventoryGui.IsVisible()) Minimap.instance.ShowPointOnMap(islet);
        }

        static int Band(ZoneSystem.LocationInstance instance)
        {
            foreach (IsletTier tier in IsletTier.All)
                if (Commands.Is(instance, tier)) return tier.Band;
            return 0;
        }

        // Client: pin the first islet that isn't on the map yet and use up one shard.
        static void OnAnswer(long sender, ZPackage answer)
        {
            waitingSince = -100f;
            Player player = Player.m_localPlayer;
            if (player == null || Minimap.instance == null) return;
            int count = answer.ReadInt();
            for (int i = 0; i < count; i++)
            {
                Vector3 islet = answer.ReadVector3();
                if (HasPin(islet)) continue;
                ItemDrop.ItemData shard = player.GetInventory().GetItem(Token, -1, false);
                if (shard == null) return;
                player.GetInventory().RemoveOneItem(shard);
                Minimap.instance.DiscoverLocation(islet, Minimap.PinType.Icon3, PinName, false);
                player.Message(MessageHud.MessageType.Center, "$iov_seachart_found", 0, null, false);
                // The shard is used from the inventory: opening the map on top of it locks the game's input,
                // so close the inventory first and open the map a moment later.
                if (InventoryGui.IsVisible()) InventoryGui.instance.Hide();
                Plugin.Instance.StartCoroutine(ShowLater(islet));
                return;
            }
            player.Message(MessageHud.MessageType.Center, "$iov_seachart_none", 0, null, false);
        }

        // Right-click in the inventory (or a hotbar key) uses the shard instead of the vanilla "can't use".
        [HarmonyPatch(typeof(Humanoid), "UseItem")]
        static class UsePatch
        {
            static bool Prefix(Humanoid __instance, ItemDrop.ItemData item)
            {
                if (!IsShard(item)) return true;
                if (__instance == Player.m_localPlayer) Use();
                return false;
            }
        }

        [HarmonyPatch(typeof(Game), "Start")]
        static class RpcPatch
        {
            static void Postfix()
            {
                RegisterRpcs();
            }
        }
    }
}
