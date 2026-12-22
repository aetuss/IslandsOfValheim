using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using Jotunn.Utils;
using UnityEngine;

namespace IslandsOfValheim
{
    // With Star Level System (2.4.1, a player's server runs it). It sets up every creature after it wakes: stars up to
    // ten, its own health per star, and for bosses two of its boss modifiers (summoners, shields, linked lives...).
    // Through its API (APIReciever, by reflection: without it nothing of this runs):
    // - our story bosses take its stars and modifiers, as its own bosses do, unless StarLevelSystemBosses is off
    //   (the user's: a setting, each server plays as it likes). Either way they keep their own loot, only their piece
    //   of the tale, and are never multiplied by its spawn rules: two Ketills would break the tale.
    // - the fights' adds (Ormr's shades, the drowned) take its stars with the bosses but none of its modifiers: one that
    //   splits on death would leave more than its fight counts.
    // - Valhalla's duellists are always left alone, whatever the setting (the user's): their bouts have rules of their
    //   own (they yield, their blows are set).
    // - our locations are kept from its Location Reset (off by default; an admin's choice), which would otherwise wipe
    //   lit beacons and the tale's places.
    static class SlsCompat
    {
        // its exclusion features (StarLevelSystem's ExclusionFeatures) and its protection purposes
        const int Level = 1, Stats = 2, Modifiers = 4, Appearance = 8, Hud = 16, Loot = 32, SpawnRules = 64, All = 127;
        const int Reset = 4;

        static bool done;
        static ConfigEntry<bool> bosses;
        static Dictionary<int, int> kinds; // prefab hash -> 0 boss, 1 add, 2 duellist
        static HashSet<int> ourLocations;
        static readonly int proxyHash = "LocationProxy".GetStableHashCode();

        // (bound at the main menu, so F1 shows it, and on a server; only shown with Star Level System there)
        static void Bind()
        {
            if (bosses != null || Plugin.Instance == null || !Present()) return;
            ConfigurationManagerAttributes adminOnly = new ConfigurationManagerAttributes { IsAdminOnly = true };
            bosses = Plugin.Instance.Config.Bind("4 - Other mods", "StarLevelSystemBosses", true,
                new ConfigDescription("Star Level System is installed, so this is here, and on by itself. On: the tale's bosses (Ketill, Grímr, Ormr, Hafdís, Hafgufa, Kólga) take that mod's boss modifiers, as other bosses do. Off: they stay as this mod made them. Either way they keep their own loot, only their piece of the tale, and Valhalla's duellists are always left alone.\n\nNo restart needed. A boss already standing before you stays as it is: the change counts for those that come after it." + Settings.Server, null, adminOnly));
        }

        [HarmonyPatch(typeof(FejdStartup), "Awake")]
        static class MenuPatch
        {
            static void Postfix() { Bind(); Apply(); }
        }

        [HarmonyPatch(typeof(ZoneSystem), "Start")]
        static class StartPatch
        {
            static void Postfix() { Bind(); Apply(); ourLocations = null; }
        }

        static Type api;

        static bool Present()
        {
            if (api != null) return true;
            foreach (PluginInfo info in Chainloader.PluginInfos.Values)
            {
                if (info == null || info.Instance == null) continue;
                Type t = info.Instance.GetType().Assembly.GetType("StarLevelSystem.modules.APIReciever");
                if (t != null) { api = t; return true; }
            }
            return false;
        }

        static void Apply()
        {
            if (done || !Present()) return;
            done = true;
            try
            {
                System.Reflection.MethodInfo exclude = api.GetMethod("RegisterCreatureExclusion", new[] { typeof(string), typeof(Func<Character, int>) });
                System.Reflection.MethodInfo keepObject = api.GetMethod("RegisterObjectProtection", new[] { typeof(string), typeof(Func<ZDO, bool>) });
                System.Reflection.MethodInfo keepArea = api.GetMethod("RegisterAreaProtection", new[] { typeof(string), typeof(Func<Vector3, int, bool>) });
                int reached = 0;
                if (exclude != null && Yes(exclude.Invoke(null, new object[] { Plugin.Guid, new Func<Character, int>(Features) }))) reached++;
                if (keepObject != null && Yes(keepObject.Invoke(null, new object[] { Plugin.Guid, new Func<ZDO, bool>(KeepObject) }))) reached++;
                if (keepArea != null && Yes(keepArea.Invoke(null, new object[] { Plugin.Guid, new Func<Vector3, int, bool>(KeepArea) }))) reached++;
                Plugin.Log.LogInfo("Star Level System found (" + reached + " of 3 hooks): our bosses as StarLevelSystemBosses says, Valhalla's duellists left alone, our islets kept from its resets");
            }
            catch (Exception e) { Plugin.Log.LogWarning("Star Level System couldn't be reached: " + (e.InnerException ?? e).Message); }
        }

        static bool Yes(object answer) { return answer is bool && (bool)answer; }

        // Asked once for every creature as it's set up: what Star Level System must leave alone.
        static int Features(Character c)
        {
            try
            {
                if (c == null) return 0;
                if (kinds == null)
                {
                    kinds = new Dictionary<int, int>();
                    foreach (string n in new[] { Story.Ketill, Story.Grimr, Story.OrmrBoss, Story.Hafdis, RanNet.Hafgufa, Kolga.Prefab }) kinds[n.GetStableHashCode()] = 0;
                    foreach (string n in new[] { OrmrBossFight.Shade, RanNet.Drowned }) kinds[n.GetStableHashCode()] = 1;
                    foreach (string n in new[] { EinherjarFighter.PrefabName, EinherjarFighter.ChampionPrefab, EinherjarFighter.HafdisPrefab, EinherjarFighter.AllyPrefab, EinherjarFighter.BattlePrefab })
                        kinds[n.GetStableHashCode()] = 2;
                }
                ZNetView nview = c.GetComponent<ZNetView>();
                ZDO zdo = nview != null ? nview.GetZDO() : null;
                int hash = zdo != null ? zdo.GetPrefab() : Utils.GetPrefabName(c.gameObject).GetStableHashCode();
                int kind;
                if (!kinds.TryGetValue(hash, out kind)) return 0;
                if (kind == 2 || (bosses != null && !bosses.Value)) return All;
                return kind == 0 ? Loot | SpawnRules : Loot | SpawnRules | Modifiers;
            }
            catch { return 0; }
        }

        // One of our location proxies, or anything standing in one of our locations.
        static bool KeepObject(ZDO zdo)
        {
            try
            {
                if (zdo == null) return false;
                if (zdo.GetPrefab() == proxyHash && OurLocations().Contains(zdo.GetInt(ZDOVars.s_location))) return true;
                return InOurLocation(zdo.GetPosition());
            }
            catch { return false; }
        }

        static bool KeepArea(Vector3 point, int purpose)
        {
            try { return (purpose & Reset) != 0 && InOurLocation(point); }
            catch { return false; }
        }

        static HashSet<int> OurLocations()
        {
            if (ourLocations != null) return ourLocations;
            HashSet<int> found = new HashSet<int>();
            if (ZoneSystem.instance == null) return found;
            foreach (ZoneSystem.ZoneLocation l in ZoneSystem.instance.m_locations)
                if (l != null && l.m_prefabName != null && l.m_prefabName.StartsWith("IoV_")) found.Add(l.m_prefabName.GetStableHashCode());
            ourLocations = found;
            return found;
        }

        // The point's zone and the zones around it (a large islet spans more than one), with a margin round each.
        static bool InOurLocation(Vector3 point)
        {
            ZoneSystem zones = ZoneSystem.instance;
            if (zones == null) return false;
            Vector2s zone = ZoneSystem.GetZone(point);
            for (int dx = -2; dx <= 2; dx++)
                for (int dy = -2; dy <= 2; dy++)
                {
                    ZoneSystem.LocationInstance instance;
                    if (!zones.m_locationInstances.TryGetValue(new Vector2s(zone.x + dx, zone.y + dy), out instance) || instance.m_location == null) continue;
                    string name = instance.m_location.m_prefabName;
                    if (name == null || !name.StartsWith("IoV_")) continue;
                    float reach = Mathf.Max(instance.m_location.m_exteriorRadius, instance.m_location.m_interiorRadius) + 20f;
                    if (Utils.DistanceXZ(instance.m_position, point) <= reach) return true;
                }
            return false;
        }
    }
}
