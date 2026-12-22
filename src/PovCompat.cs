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
                new ConfigDescription("Only matters with Path of Valheiman installed, and is on by itself then. On: the tale's bosses grow stronger by that mod's difficulty, as its own bosses do: Ketill counts as a boss of the Plains, Grímr, Ormr and Hafdís of the Deep North, Hafgufa and Kólga of the Mistlands. Those you duel in Valhalla's ring grow by it too, by the strongest of the game's bosses beaten in the world. Off: they all keep this mod's own health and blows. Either way they drop none of its loot, only their piece of the tale." + Settings.Restart + Settings.Server, null, adminOnly));
        }

        [HarmonyPatch(typeof(FejdStartup), "Awake")]
        static class MenuPatch
        {
            static void Postfix() { Bind(); }
        }

        static string[] Bosses { get { return BossHealth.Bosses; } }

        // Which biome's boss each of them is to it. It knows its own list of creatures; for any other it goes by the
        // biome they stand in, and it counts the ocean as the Mountain: the tale's last keepers, met in the Deep North's
        // waters, came out weaker than Moder (the user's, 2026-12-22: a strong build would fell them in no time). The
        // two at sea are fought from a ship, with a bow: the Mistlands' step, not the Deep North's.
        static readonly Dictionary<string, string> stages = new Dictionary<string, string>
        {
            { Story.Ketill, "Plains" }, { Story.Grimr, "DeepNorth" }, { Story.OrmrBoss, "DeepNorth" }, { Story.Hafdis, "DeepNorth" },
            { OrmrBossFight.Shade, "DeepNorth" }, { RanNet.Hafgufa, "Mistlands" }, { Kolga.Prefab, "Mistlands" },
        };

        // It strengthens a creature only once it's an enemy, on a round it makes every five seconds; Hafdís is none till she's
        // struck, so the first blows met her without it, and a strong player could fell her before its round came. Now she
        // has it from the first blow on: as it lands, her side is turned a moment and the mod asked to look at her at once.
        static System.Reflection.MethodInfo ensure;
        static bool ensureLooked;
        internal static void Strengthen(Character boss)
        {
            if (boss == null || BaseShare(Story.Ketill) == 1f) return; // (without that mod, or left alone by it)
            if (!ensureLooked)
            {
                ensureLooked = true;
                foreach (PluginInfo info in Chainloader.PluginInfos.Values)
                {
                    Type t = info != null && info.Instance != null ? info.Instance.GetType().Assembly.GetType("PassiveTree.EnemyDifficulty") : null;
                    if (t != null) ensure = t.GetMethod("Ensure", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic, null, new[] { typeof(Character) }, null);
                }
            }
            if (ensure == null) return;
            try { ensure.Invoke(null, new object[] { boss }); }
            catch (Exception e) { Plugin.Log.LogWarning("Path of Valheiman couldn't strengthen " + boss.name + ": " + (e.InnerException ?? e).Message); ensure = null; }
        }

        [HarmonyPatch(typeof(Character), "RPC_Damage")]
        static class FirstBlowPatch
        {
            [HarmonyPriority(Priority.First)]
            static void Prefix(Character __instance)
            {
                if (__instance.m_faction != Character.Faction.Dverger || !__instance.IsBoss() || __instance.GetComponent<BossStars>() == null) return;
                ZNetView view = __instance.GetComponent<ZNetView>();
                if (view == null || !view.IsValid() || !view.IsOwner()) return;
                __instance.m_faction = Character.Faction.Boss;
                try { Strengthen(__instance); }
                finally { __instance.m_faction = Character.Faction.Dverger; } // (she turns on whoever struck her as ever: HiddenStand.Awaken)
            }
        }

        // Our bosses lost their stars in 2.4.3 (BossStars), and it multiplies one without stars more than one with: their
        // health before it is brought down by as much, so that with it they come to what the user settled on.
        static int present = -1; // (-1: not looked yet)
        internal static float BaseShare(string prefab)
        {
            if (present < 0)
            {
                present = 0;
                foreach (PluginInfo info in Chainloader.PluginInfos.Values)
                    if (info != null && info.Instance != null && info.Instance.GetType().Assembly.GetType("Valheiman.Api.Creatures") != null) present = bosses == null || bosses.Value ? 1 : 0; // (the setting as it was at the start: changed, it waits for the next, as that mod was told once)
            }
            if (present == 0) return 1f;
            int was = BossStars.Were(prefab);
            return was == 3 ? 0.48f : was == 2 ? 0.6f : 1f;
        }

        // Valhalla's duellists stay left alone by it (its ranks and gifts would break the bouts' rules), but not weak beside
        // the rest of its world (2.4.3): what it makes of a creature of the land the world has come to, by its own numbers,
        // is put on their health and blows here. The health brought down as our bosses' is (BaseShare).
        static readonly string[] lands = { "Meadows", "Meadows", "BlackForest", "Swamp", "Mountain", "Plains", "Mistlands", "Ashlands" }; // (by the strongest boss beaten: ValhallaDuel.Tier)
        static System.Reflection.MethodInfo stageFactor, preset;
        static Type stageKind, difficultyKind;
        static bool ringLooked;
        static readonly float[] ring = new float[16];
        static float ringUntil = -1f;

        internal static float Ring(int tier, bool health)
        {
            if (BaseShare(Story.Ketill) == 1f) return 1f; // (without that mod, or PathOfValheimanBosses off)
            const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            if (!ringLooked)
            {
                ringLooked = true;
                foreach (PluginInfo info in Chainloader.PluginInfos.Values)
                {
                    Type t = info != null && info.Instance != null ? info.Instance.GetType().Assembly.GetType("PassiveTree.EnemyDifficulty") : null;
                    if (t == null) continue;
                    difficultyKind = t;
                    stageKind = t.GetNestedType("Stage", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                    stageFactor = stageKind != null ? t.GetMethod("StageFactor", any, null, new[] { stageKind, typeof(bool) }, null) : null;
                    preset = t.GetMethod("PresetMultiplier", any, null, new[] { typeof(bool) }, null);
                }
                if (stageFactor == null) Plugin.Log.LogWarning("Path of Valheiman's strength for a land can't be read: Valhalla's duellists keep their own");
            }
            if (stageFactor == null) return 1f;
            int slot = UnityEngine.Mathf.Clamp(tier, 0, 7) * 2 + (health ? 0 : 1);
            if (UnityEngine.Time.time > ringUntil) { System.Array.Clear(ring, 0, ring.Length); ringUntil = UnityEngine.Time.time + 5f; } // (its difficulty can be changed as you play)
            if (ring[slot] > 0f) return ring[slot];
            float f = 1f;
            try
            {
                f = (float)stageFactor.Invoke(null, new object[] { Enum.Parse(stageKind, lands[UnityEngine.Mathf.Clamp(tier, 0, 7)]), health });
                if (preset != null) f *= (float)preset.Invoke(null, new object[] { health });
                System.Reflection.FieldInfo all = difficultyKind.GetField(health ? "GlobalDefense" : "GlobalOffense", any);
                ConfigEntry<float> times = all != null ? all.GetValue(null) as ConfigEntry<float> : null;
                if (times != null) f *= times.Value;
                if (health) f *= 0.6f;
            }
            catch (Exception e) { Plugin.Log.LogWarning("Path of Valheiman's strength for a land can't be read: " + (e.InnerException ?? e).Message); stageFactor = null; f = 1f; }
            if (float.IsNaN(f) || float.IsInfinity(f)) f = 1f;
            return ring[slot] = UnityEngine.Mathf.Max(1f, f);
        }

        // (its own list, EnemyDifficulty.SetStage: not in its Api, so if a later version hasn't it they're the
        // Mountain's again, as before 2.4.3)
        static int SetStages(System.Reflection.Assembly pov)
        {
            const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            Type difficulty = pov.GetType("PassiveTree.EnemyDifficulty");
            Type stage = difficulty != null ? difficulty.GetNestedType("Stage", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic) : null;
            System.Reflection.MethodInfo set = stage != null ? difficulty.GetMethod("SetStage", any, null, new[] { typeof(string), stage }, null) : null;
            if (set == null) return 0;
            int told = 0;
            foreach (KeyValuePair<string, string> s in stages)
            {
                if (!Enum.IsDefined(stage, s.Value)) continue;
                set.Invoke(null, new[] { s.Key, Enum.Parse(stage, s.Value) });
                told++;
            }
            return told;
        }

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
                // (a server's Off comes to a player after this, with its other settings: then left alone from there on, and
                // their own health back. Its On can't undo what a player's own Off has told the mod: F1 says it wants a restart.
                // Fable's review)
                if (bosses != null && leave != null)
                    bosses.SettingChanged += (s, e) =>
                    {
                        if (bosses.Value || BaseShare(Story.Ketill) == 1f) return;
                        try
                        {
                            foreach (string prefab in Bosses) leave.Invoke(null, new object[] { prefab, Owner });
                            present = 0;
                            BossHealth.Apply();
                            Plugin.Log.LogInfo("Path of Valheiman: our bosses left alone from now on (PathOfValheimanBosses is off)");
                        }
                        catch (Exception x) { Plugin.Log.LogWarning("Path of Valheiman couldn't be told to leave our bosses alone: " + (x.InnerException ?? x).Message); }
                    };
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
                int told = 0;
                try { told = SetStages(creatures.Assembly); }
                catch (Exception e) { Plugin.Log.LogWarning("Path of Valheiman: " + (e.InnerException ?? e).Message); }
                if (told == 0) Plugin.Log.LogWarning("Path of Valheiman couldn't be told how strong our bosses are: it takes them for the Mountain's");
                else Plugin.Log.LogInfo("Path of Valheiman told the biome of " + told + " of ours");
            }
            catch (Exception e) { Plugin.Log.LogWarning("Path of Valheiman couldn't be reached: " + (e.InnerException ?? e).Message); }
        }
    }
}
