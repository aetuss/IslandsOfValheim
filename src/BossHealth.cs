using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;
using Jotunn.Managers;
using Jotunn.Utils;
using UnityEngine;

namespace IslandsOfValheim
{
    // The story bosses' health (the user's, 2026-12-22: it was far too little; the last keepers, met in the Deep
    // North's waters, had less than Moder). In the fight: Ketill 10000, Grímr 12000, Ormr 14000,
    // Hafdís 18000, Hafgufa 25000, Kólga 30000, the user's own numbers (the game's: Bonemass 5000, Moder 7500, Yagluth 10000, the Queen 12500).
    // StoryBossHealth (F1, the server's) multiplies all six. It's put on the prefabs, m_health, so whatever another mod
    // does to a boss's health goes on top of it (they are bosses by the game's own mark, m_boss).
    // One already standing in a world takes the new health too, as it's next loaded, if it's unhurt: the game itself
    // sets an unhurt creature's health up again (Character.Awake).
    static class BossHealth
    {
        static ConfigEntry<float> times, harder, duelTimes, duelHarder;
        internal static float DuelTimes { get { return duelTimes != null ? duelTimes.Value : 1f; } }
        internal static float DuelHarder { get { return duelHarder != null ? duelHarder.Value : 1f; } }
        internal static float Harder { get { return harder != null ? harder.Value : 1f; } }
        static readonly Dictionary<string, float> own = new Dictionary<string, float>(); // as registered, before the setting

        internal static string[] Bosses { get { return new[] { Story.Ketill, Story.Grimr, Story.OrmrBoss, Story.Hafdis, RanNet.Hafgufa, Kolga.Prefab }; } }

        internal static void Bind(ConfigFile config, ConfigurationManagerAttributes adminOnly)
        {
            times = config.Bind("3 - Gameplay", "StoryBossHealth", 1f,
                new ConfigDescription("The health of the tale's bosses (Ketill, Grímr, Ormr, Hafdís, Hafgufa, Kólga), times this: 2 is twice as much, 0.5 half. What other mods add to a boss's health goes on top of it.\n\nNo restart needed. A boss already standing before you keeps its health: the change counts for those that come after it, and for one not yet hurt the next time its islet loads (sail away and back)." + Settings.Server,
                    new AcceptableValueRange<float>(0.25f, 20f), adminOnly));
            times.SettingChanged += (s, e) => Apply();
            harder = config.Bind("3 - Gameplay", "StoryBossDamage", 1f,
                new ConfigDescription("How hard the tale's bosses (Ketill, Grímr, Ormr, Hafdís, Hafgufa, Kólga) hit, times this: 2 is twice as hard, 0.5 half. What other mods add to a boss's blows goes on top of it.\n\nTakes effect at once, also in a fight under way." + Settings.Server,
                    new AcceptableValueRange<float>(0.1f, 10f), adminOnly));
            // (Valhalla's ring as the tale's bosses, the user's, 2026-12-22)
            duelTimes = config.Bind("3 - Gameplay", "DuelHealth", 1f,
                new ConfigDescription("The health of those you duel in Valhalla's ring (the einherjar, Starkaðr, Hafdís), times this: 2 is twice as much, 0.5 half. They grow with the strongest of the game's bosses beaten in the world; this goes on top of it.\n\nNo restart needed: it counts from the next bout on." + Settings.Server,
                    new AcceptableValueRange<float>(0.25f, 20f), adminOnly));
            duelHarder = config.Bind("3 - Gameplay", "DuelDamage", 1f,
                new ConfigDescription("How hard those you duel in Valhalla's ring (the einherjar, Starkaðr, Hafdís) hit, times this: 2 is twice as hard, 0.5 half." + Settings.Now + Settings.Server,
                    new AcceptableValueRange<float>(0.1f, 10f), adminOnly));
        }

        [HarmonyPatch(typeof(ZoneSystem), "Start")]
        static class StartPatch
        {
            static void Postfix() { Apply(); }
        }

        internal static void Apply()
        {
            if (times == null) return;
            foreach (string name in Bosses)
            {
                GameObject go = PrefabManager.Instance.GetPrefab(name);
                Character body = go != null ? go.GetComponent<Character>() : null;
                if (body == null) continue;
                float health;
                if (!own.TryGetValue(name, out health)) own[name] = health = body.m_health;
                body.m_health = health * times.Value * PovCompat.BaseShare(name);
                if (go.GetComponent<BossStars>() == null) go.AddComponent<BossStars>();
            }
        }
    }
}
