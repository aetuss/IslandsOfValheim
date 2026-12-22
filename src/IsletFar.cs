using System.Collections.Generic;
using HarmonyLib;
using Jotunn.Utils;
using UnityEngine;

namespace IslandsOfValheim
{
    // Our islets seen from afar (2.4.0). An islet's ground is our own mesh (IoV_Ground, IsletBuilder), a part of the
    // location, and the game builds a location only when its proxy object loads, which it does only near the
    // player. The vanilla trees and rocks on it are "distant" objects that load much further out. So from a few
    // hundred metres the trees and ruins stood on the open sea, the ground came only close up (the user saw it in
    // a streamer's 2.3.3 game, 2026-12-13). Our islets' proxies are made distant too, so the ground loads with the
    // trees.
    //
    // ZNetView.Awake sets the object's ZDO back to its own m_distant each time it loads (when this peer owns it), so the
    // proxy's m_distant is set first there each time. A new proxy has no location yet in Awake (SpawnLocation names it
    // after), so it is also set where it gets its location. Islets already saved in a world turn distant the first
    // time someone comes near one again.
    static class IsletFar
    {
        static readonly HashSet<int> islets = new HashSet<int>();
        static readonly int ProxyHash = "LocationProxy".GetStableHashCode();
        internal static readonly List<string> Names = new List<string>(); // (what was marked: the dev tour lists it)
        internal static readonly Dictionary<int, GameObject> Roots = new Dictionary<int, GameObject>(); // (each kind's built location: its ground's shape for FarLands, IsletFarLands)

        // A location of ours with its own ground (called as each is registered): our ground mesh, or the game's
        // terrain raised to the islet (BakedGround: the large islets since 2.3, the one the streamer saw).
        internal static void Mark(GameObject root)
        {
            if (root == null) return;
            bool ground = root.GetComponentInChildren<BakedGround>(true) != null;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == "IoV_Ground") ground = true;
            if (ground && islets.Add(root.name.GetStableHashCode())) { Names.Add(root.name); Roots[root.name.GetStableHashCode()] = root; }
        }

        internal static bool IsIsletHash(int hash) { return islets.Contains(hash); }

        // The setting (F1), the server's: off, islets load only close up again, as before 2.4.0 (their proxies turn
        // back to near as they load). (Bound at the main menu so F1 shows it, else when first asked: a server.)
        static BepInEx.Configuration.ConfigEntry<bool> setting;
        internal static bool On
        {
            get
            {
                if (setting == null && Plugin.Instance != null)
                    setting = Plugin.Instance.Config.Bind("5 - Display", "IsletsFromAfar", true,
                        new BepInEx.Configuration.ConfigDescription("Our islets' ground loads from as far as their trees do, so from afar they don't stand on the open sea. Off: an islet's ground comes only close up, as before 2.4.0 (a little lighter on a slow computer).\n\nNo restart needed: it counts for each islet the next time it loads." + Settings.Server,
                            null, new ConfigurationManagerAttributes { IsAdminOnly = true }));
                return setting == null || setting.Value;
            }
        }

        [HarmonyPatch(typeof(FejdStartup), "Awake")]
        static class MenuPatch
        {
            static void Postfix() { bool unused = On; }
        }

        internal static bool IsIslet(string locationName) { return islets.Contains(locationName.GetStableHashCode()); }

        static void Far(ZNetView view)
        {
            if (islets.Count == 0 || view == null || !On) return;
            ZDO zdo = view.GetZDO();
            if (zdo == null || zdo.GetPrefab() != ProxyHash) return;
            if (!islets.Contains(zdo.GetInt(ZDOVars.s_location, 0))) return;
            view.m_distant = true;
            if (!zdo.Distant && zdo.IsOwner()) zdo.SetDistant(true);
        }

        // (before Awake's own check, from the ZDO it is about to take: so Awake keeps the ZDO distant, or makes an
        // old one so, itself, with no flip to near and back each time it loads)
        [HarmonyPatch(typeof(ZNetView), "Awake")]
        static class LoadPatch
        {
            static void Prefix(ZNetView __instance)
            {
                ZDO zdo = ZNetView.m_initZDO;
                if (islets.Count == 0 || zdo == null || zdo.GetPrefab() != ProxyHash || !On) return;
                if (islets.Contains(zdo.GetInt(ZDOVars.s_location, 0))) __instance.m_distant = true;
            }

            // An old islet loaded before this peer owns its proxy (on a server the owner is handed out a moment
            // later): Awake couldn't make it distant, so it's tried again for a while, until this peer owns it
            // (Fable's save audit, 2026-12-14).
            static void Postfix(ZNetView __instance)
            {
                if (islets.Count == 0 || !__instance.m_distant || __instance.GetComponent<LocationProxy>() == null || !On) return;
                ZDO zdo = __instance.GetZDO();
                if (zdo == null || zdo.Distant || Plugin.Instance == null) return;
                Plugin.Instance.StartCoroutine(Later(__instance));
            }

            static System.Collections.IEnumerator Later(ZNetView view)
            {
                for (int i = 0; i < 20; i++)
                {
                    yield return new WaitForSeconds(3f);
                    if (view == null || !view.IsValid()) yield break;
                    ZDO zdo = view.GetZDO();
                    if (zdo.Distant) yield break;
                    if (zdo.IsOwner()) { zdo.SetDistant(true); yield break; }
                }
            }
        }

        [HarmonyPatch(typeof(LocationProxy), "SetLocation")]
        static class NewPatch
        {
            static void Postfix(LocationProxy __instance) { Far(__instance.GetComponent<ZNetView>()); }
        }
    }
}
