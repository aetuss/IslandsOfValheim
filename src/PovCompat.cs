using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using Jotunn.Utils;

namespace IslandsOfValheim
{
    // With Path of Valheiman (2.4.0, the user's: a streamer plays with it). It rolls stars, rarity, armour and harder
    // modifiers onto creatures and bosses, and its own loot onto every kill. Our story bosses take its stars and
    // modifiers like any boss (the user's: its players are strong, and a boss left as it is would fall to a blow or
    // two), but leave none of its loot (Loot.SetCreatureLoot, nothing standard, no gear): a boss leaves only its piece
    // of the tale, as without it. The duellists of Valhalla's ring are left alone (Creatures.LeaveAlone): their bouts
    // have rules of their own (they yield, their blows are set). The bosses' is a setting (F1), the server's. All by
    // reflection: without it nothing of this runs.
    static class PovCompat
    {
        const string Owner = "IslandsOfValheim";
        static bool done;
        static ConfigEntry<bool> bosses;

        // (bound here, not in Plugin: it's only about that mod; at the main menu, so F1 shows it, and on a server)
        static void Bind()
        {
            if (bosses != null || Plugin.Instance == null) return;
            ConfigurationManagerAttributes adminOnly = new ConfigurationManagerAttributes { IsAdminOnly = true };
            bosses = Plugin.Instance.Config.Bind("4 - Other mods", "PathOfValheimanBosses", true,
                new ConfigDescription("With Path of Valheiman: our story bosses (Ketill, Grímr, Ormr, Hafdís, Hafgufa, Kólga) take its stars and modifiers like its own bosses. Off: they stay as this mod made them. Either way they drop none of its loot, only their piece of the tale. Restart the game after changing it.", null, adminOnly));
        }

        [HarmonyPatch(typeof(FejdStartup), "Awake")]
        static class MenuPatch
        {
            static void Postfix() { Bind(); }
        }

        static string[] Bosses { get { return new[] { Story.Ketill, Story.Grimr, Story.OrmrBoss, Story.Hafdis, RanNet.Hafgufa, Kolga.Prefab }; } }

        // One of our bosses or Valhalla's duellists (by its prefab's name; looked up once, it's asked for every
        // projectile thrown in the game)
        static HashSet<string> ours;

        internal static bool IsOurs(Character c)
        {
            if (c == null) return false;
            if (ours == null) { ours = new HashSet<string>(Bosses); foreach (string d in Duellists) ours.Add(d); }
            return ours.Contains(Utils.GetPrefabName(c.gameObject));
        }

        static string[] Duellists
        {
            get
            {
                return new[]
                {
                    EinherjarFighter.PrefabName, EinherjarFighter.ChampionPrefab, EinherjarFighter.HafdisPrefab, EinherjarFighter.AllyPrefab,
                    EinherjarFighter.BattlePrefab,
                };
            }
        }

        [HarmonyPatch(typeof(ZoneSystem), "Start")]
        static class StartPatch
        {
            static void Postfix() { Bind(); Apply(); }
        }

        static void Apply()
        {
            if (done) return;
            done = true;
            Type creatures = null, loot = null, rules = null;
            foreach (PluginInfo info in Chainloader.PluginInfos.Values)
            {
                if (info == null || info.Instance == null) continue;
                System.Reflection.Assembly a = info.Instance.GetType().Assembly;
                creatures = a.GetType("Valheiman.Api.Creatures");
                if (creatures == null) continue;
                loot = a.GetType("Valheiman.Api.Loot");
                rules = a.GetType("Valheiman.Api.CreatureLoot");
                break;
            }
            if (creatures == null) return;
            try
            {
                System.Reflection.MethodInfo leave = creatures.GetMethod("LeaveAlone", new[] { typeof(string), typeof(string) });
                System.Reflection.MethodInfo setLoot = loot != null && rules != null ? loot.GetMethod("SetCreatureLoot", new[] { typeof(string), rules }) : null;
                int left = 0, looted = 0;
                List<string> all = new List<string>(Bosses);
                all.AddRange(Duellists);
                foreach (string prefab in all)
                {
                    bool duellist = Array.IndexOf(Duellists, prefab) >= 0;
                    bool alone = duellist || (bosses != null && !bosses.Value); // (the duellists always: not a setting, the user's)
                    if (leave != null && alone) { leave.Invoke(null, new object[] { prefab, Owner }); left++; }
                    if (setLoot != null)
                    {
                        object none = Activator.CreateInstance(rules);
                        rules.GetField("Standard").SetValue(none, false);
                        rules.GetField("NoGear").SetValue(none, true);
                        object ok = setLoot.Invoke(null, new object[] { prefab, none });
                        if (ok is bool && (bool)ok) looted++;
                    }
                }
                Plugin.Log.LogInfo("Path of Valheiman found: " + left + " of ours left alone by it, " + looted + " without its loot");
            }
            catch (Exception e) { Plugin.Log.LogWarning("Path of Valheiman couldn't be reached: " + (e.InnerException ?? e).Message); }
        }
    }
}
