#if IOV_DEV
using System.Collections;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using UnityEngine;

namespace IslandsOfValheim
{
    // Development only (AutoTour's "storyhealth"): each story boss brought as its islet brings it (its level), and what
    // its health comes to is noted, with whatever other mods are on; for Path of Valheiman also what its blows are
    // multiplied by. Then Grímr's shield, and StoryBossHealth at twice. Each is taken away again at once.
    static class BossHealthTour
    {
        static System.Action<string> note;

        internal static IEnumerator Run(System.Action<string> toNote)
        {
            note = toNote;
            Player player = Player.m_localPlayer;
            if (player == null) { note("no player"); yield break; }
            player.SetGodMode(true);
            player.SetGhostMode(true);
            yield return new WaitForSeconds(6f);
            yield return One(Story.Ketill, 1);
            foreach (Story.Keeper k in Story.Keepers) yield return One(k.Prefab, k.Level);
            yield return One(RanNet.Hafgufa, 1);
            yield return One(Kolga.Prefab, 1);
            yield return Older(false);
            yield return Older(true);
            // what the game's own of the same places come to beside them (their blows must not be of another world)
            foreach (string p in new[] { "Draugr_Elite", "JotunWarrior", "Fenring_Cultist", "FallenValkyrie", "BonemawSerpent", "SeekerBrute", "Bonemass", "SeekerQueen", "Fader" }) yield return One(p, 1);
            BepInEx.Configuration.ConfigEntry<float> times;
            if (Plugin.Instance.Config.TryGetEntry("3 - Gameplay", "StoryBossHealth", out times))
            {
                float was = times.Value;
                times.Value = 2f;
                note("StoryBossHealth at 2:");
                yield return One(Story.Ketill, 1);
                times.Value = was;
                note("StoryBossHealth back at " + was + ":");
                yield return One(Story.Ketill, 1);
            }
            else note("StoryBossHealth isn't there");
            BepInEx.Configuration.ConfigEntry<float> harder;
            if (Plugin.Instance.Config.TryGetEntry("3 - Gameplay", "StoryBossDamage", out harder))
            {
                float was = harder.Value;
                foreach (float t in new[] { 1f, 2f, 0.5f, 1f }) { harder.Value = t; yield return Blow(t); }
                harder.Value = was;
            }
            else note("StoryBossDamage isn't there");
            // every setting of ours that is there, as it stands
            foreach (BepInEx.Configuration.ConfigDefinition d in Plugin.Instance.Config.Keys)
                if (d.Section.StartsWith("3") || d.Section.StartsWith("4")) note("setting " + d.Key + " = " + Plugin.Instance.Config[d].BoxedValue + (Plugin.Instance.Config[d].BoxedValue.Equals(Plugin.Instance.Config[d].DefaultValue) ? "" : " (not its default)"));
            player.SetGodMode(false);
            player.SetGhostMode(false);
        }

        // A blow of 50 by Ketill on a troll, and one by a troll, with StoryBossDamage as it is.
        static IEnumerator Blow(float times)
        {
            Player player = Player.m_localPlayer;
            Vector3 at = player.transform.position + player.transform.forward * 15f + Vector3.up;
            Character troll = Object.Instantiate(ZNetScene.instance.GetPrefab("Troll"), at, Quaternion.identity).GetComponent<Character>();
            Character ketill = Object.Instantiate(ZNetScene.instance.GetPrefab(Story.Ketill), at + player.transform.right * 8f, Quaternion.identity).GetComponent<Character>();
            foreach (Character c in new[] { troll, ketill }) { BaseAI ai = c.GetComponent<BaseAI>(); if (ai != null) ai.enabled = false; }
            yield return new WaitForSeconds(1.5f);
            watched = new[] { troll, ketill };
            float[] took = new float[2];
            for (int i = 0; i < 2; i++)
            {
                Character by = i == 0 ? ketill : troll, on = i == 0 ? troll : ketill;
                float had = on.GetHealth();
                HitData hit = new HitData();
                hit.m_damage.m_damage = 50f;
                hit.m_point = on.GetCenterPoint();
                hit.SetAttacker(by);
                on.Damage(hit);
                yield return new WaitForSeconds(0.5f);
                took[i] = had - on.GetHealth();
            }
            note("StoryBossDamage " + times + ": 50 from Ketill took " + took[0].ToString("F1") + ", 50 from a troll took " + took[1].ToString("F1"));
            foreach (Character c in new[] { troll, ketill }) { c.GetComponent<ZNetView>().ClaimOwnership(); ZNetScene.instance.Destroy(c.gameObject); }
            yield return new WaitForSeconds(0.5f);
        }

        // ("storyblows": that part alone and many times over, with every hit the two take written down: once, with Star
        // Level System there, 50 took 138.)
        static Character[] watched;
        internal static IEnumerator Blows(System.Action<string> toNote)
        {
            note = toNote;
            Player player = Player.m_localPlayer;
            if (player == null) { note("no player"); yield break; }
            player.SetGodMode(true);
            player.SetGhostMode(true);
            yield return new WaitForSeconds(6f);
            BepInEx.Configuration.ConfigEntry<float> harder;
            if (!Plugin.Instance.Config.TryGetEntry("3 - Gameplay", "StoryBossDamage", out harder)) yield break;
            float was = harder.Value;
            for (int i = 0; i < 24; i++) { harder.Value = i % 4 == 1 ? 2f : i % 4 == 2 ? 0.5f : 1f; yield return Blow(harder.Value); }
            harder.Value = was;
            player.SetGodMode(false);
            player.SetGhostMode(false);
        }

        [HarmonyLib.HarmonyPatch(typeof(Character), "ApplyDamage")]
        static class HitPatch
        {
            static void Prefix(Character __instance, HitData hit)
            {
                if (watched == null || hit == null || System.Array.IndexOf(watched, __instance) < 0) return;
                Character by = hit.GetAttacker();
                note("   " + __instance.name + " takes " + hit.GetTotalDamage().ToString("F1") + " (" + hit.m_hitType + ", by " + (by != null ? by.name : "none") + ", physical " + hit.m_damage.GetTotalPhysicalDamage().ToString("F1") + ", elemental " + hit.m_damage.GetTotalElementalDamage().ToString("F1") + ")");
            }
        }

        // ("ring": what Valhalla's duellists come to at each step of the world, by the game's bosses beaten; and a blow of 50
        // of each kind's, as DuelDamage and Path of Valheiman make it: only those of a duel, not the hall's or the ally's.)
        internal static IEnumerator Ring(System.Action<string> toNote)
        {
            note = toNote;
            Player player = Player.m_localPlayer;
            if (player == null) { note("no player"); yield break; }
            player.SetGodMode(true);
            yield return new WaitForSeconds(4f);
            string[] keys = { "defeated_eikthyr", "defeated_gdking", "defeated_bonemass", "defeated_dragon", "defeated_goblinking", "defeated_queen", "defeated_fader" };
            BepInEx.Configuration.ConfigEntry<float> health, harder;
            Plugin.Instance.Config.TryGetEntry("3 - Gameplay", "DuelHealth", out health);
            Plugin.Instance.Config.TryGetEntry("3 - Gameplay", "DuelDamage", out harder);
            for (int tier = 0; tier <= 7; tier++)
            {
                if (tier > 0) ZoneSystem.instance.SetGlobalKey(keys[tier - 1]);
                yield return new WaitForSeconds(0.5f);
                float h = ValhallaDuel.HealthAt(ValhallaDuel.Tier());
                note("step " + ValhallaDuel.Tier() + ": first " + h.ToString("F0") + ", second " + (h * 0.7f).ToString("F0") + " each, Starkaðr " + (h * 2.5f).ToString("F0") + ", Hafdís " + (h * 3f).ToString("F0") +
                    "; Path of Valheiman: health x" + PovCompat.Ring(tier, true).ToString("F3") + ", blows x" + PovCompat.Ring(tier, false).ToString("F3"));
            }
            health.Value = 2f;
            note("DuelHealth at 2: the first " + ValhallaDuel.HealthAt(7).ToString("F0"));
            health.Value = 1f;
            foreach (float times in new[] { 1f, 2f, 0.5f, 1f })
            {
                harder.Value = times;
                string line = "DuelDamage " + times + ": 50 becomes";
                foreach (string who in new[] { EinherjarFighter.PrefabName, EinherjarFighter.ChampionPrefab, EinherjarFighter.HafdisPrefab, EinherjarFighter.AllyPrefab, EinherjarFighter.BattlePrefab, "Troll" })
                {
                    GameObject go = Object.Instantiate(ZNetScene.instance.GetPrefab(who), player.transform.position + player.transform.forward * 12f + Vector3.up, Quaternion.identity);
                    BaseAI ai = go.GetComponent<BaseAI>();
                    if (ai != null) ai.enabled = false;
                    yield return null;
                    HitData hit = new HitData();
                    hit.m_damage.m_damage = 50f;
                    hit.m_point = player.GetCenterPoint();
                    hit.SetAttacker(go.GetComponent<Character>());
                    player.Damage(hit);
                    line += " " + who.Replace("IoV_", "") + " " + hit.m_damage.m_damage.ToString("F1");
                    ZNetScene.instance.Destroy(go);
                    yield return new WaitForSeconds(0.2f);
                }
                note(line);
            }
            harder.Value = 1f;
            player.SetGodMode(false);
        }

        // One saved by 2.4.2: Grímr at one star, half his health gone, brought back by the game out of the world.
        static IEnumerator Older(bool whole)
        {
            Player player = Player.m_localPlayer;
            GameObject go = Object.Instantiate(ZNetScene.instance.GetPrefab(Story.Grimr), player.transform.position + player.transform.forward * 15f + Vector3.up, Quaternion.identity);
            yield return new WaitForSeconds(1f);
            Character c = go.GetComponent<Character>();
            c.SetLevel(2);
            c.SetHealth(c.GetMaxHealth() * 0.4f);
            ZDO zdo = go.GetComponent<ZNetView>().GetZDO();
            zdo.Set("IoV_NoStars", false);
            yield return new WaitForSeconds(1f); // (whatever another mod does to it as it's set up, done)
            c.SetHealth(c.GetMaxHealth() * 0.4f);
            if (whole) { zdo.Set(ZDOVars.s_maxHealth, 3000f); zdo.Set(ZDOVars.s_health, 3000f); } // (as 2.4.2 wrote it, healed again)
            note("an older version's Grímr put away: level " + zdo.GetInt(ZDOVars.s_level, 1) + ", " + zdo.GetFloat(ZDOVars.s_health, -1f).ToString("F0") + " of " + zdo.GetFloat(ZDOVars.s_maxHealth, -1f).ToString("F0"));
            HarmonyLib.Traverse.Create(ZNetScene.instance).Field("m_instances").GetValue<System.Collections.Generic.Dictionary<ZDO, ZNetView>>().Remove(zdo);
            go.GetComponent<ZNetView>().ResetZDO();
            Object.Destroy(go);
            zdo.Created = false;
            for (float t = 0f; t < 10f; t += 0.5f)
            {
                yield return new WaitForSeconds(0.5f);
                ZNetView back = ZNetScene.instance.FindInstance(zdo);
                if (back == null) continue;
                yield return new WaitForSeconds(3f);
                c = back.GetComponent<Character>();
                note("an older version's Grímr, a star and " + (whole ? "healed whole" : "two fifths of his health") + ", brought back: level " + c.GetLevel() + ", " + c.GetHealth().ToString("F0") + " of " + c.GetMaxHealth().ToString("F0"));
                back.ClaimOwnership();
                ZNetScene.instance.Destroy(back.gameObject);
                yield break;
            }
            note("an older version's Grímr wasn't brought back");
        }

        static IEnumerator One(string prefab, int level)
        {
            Player player = Player.m_localPlayer;
            GameObject p = ZNetScene.instance.GetPrefab(prefab);
            if (p == null) { note(prefab + ": no prefab"); yield break; }
            GameObject go = Object.Instantiate(p, player.transform.position + player.transform.forward * 15f + Vector3.up, Quaternion.identity);
            Character c = go.GetComponent<Character>();
            c.SetLevel(level);
            // (what the game's own dress for its stars did to its looks, gone with them)
            foreach (LevelEffects dress in p.GetComponentsInChildren<LevelEffects>(true))
                for (int i = 0; dress.m_levelSetups != null && i < dress.m_levelSetups.Count && i < BossStars.Were(prefab) - 1; i++)
                    note("  " + prefab + ": its dress for level " + (i + 2) + ": size x" + dress.m_levelSetups[i].m_scale + ", shows " + (dress.m_levelSetups[i].m_enableObject != null ? dress.m_levelSetups[i].m_enableObject.name : "nothing"));
            if (prefab == Story.Hafdis)
            {
                // (she stands there peaceful; the first blow)
                yield return new WaitForSeconds(1f);
                float before = c.GetMaxHealth();
                HitData first = new HitData();
                first.m_damage.m_damage = 50f;
                first.m_point = c.GetCenterPoint();
                first.SetAttacker(player);
                c.Damage(first);
                yield return null;
                yield return null;
                note("Hafdís peaceful: " + before.ToString("F0") + "; as the first blow landed: " + c.GetHealth().ToString("F0") + " of " + c.GetMaxHealth().ToString("F0"));
                c.m_faction = Story.Keepers[2].Faction; // (as when struck)
                PovCompat.Strengthen(c);
            }
            yield return new WaitForSeconds(4f);
            if (c == null) { note(prefab + ": gone"); yield break; }
            note(prefab + " level " + c.GetLevel() + ": health " + c.GetHealth().ToString("F0") + " of " + c.GetMaxHealth().ToString("F0") + Blows(c) + Hardest(c));
            if (prefab == Story.Grimr)
            {
                BaseAI ai = go.GetComponent<BaseAI>();
                if (ai != null) ai.Alert();
                c.SetHealth(c.GetMaxHealth() * 0.74f);
                yield return new WaitForSeconds(3f);
                bool found = false;
                if (c != null)
                    foreach (StatusEffect se in c.GetSEMan().GetStatusEffects())
                    {
                        SE_Shield shield = se as SE_Shield;
                        if (shield == null) continue;
                        found = true;
                        note("Grímr's shield takes " + HarmonyLib.Traverse.Create(shield).Field("m_totalAbsorbDamage").GetValue<float>().ToString("F0"));
                    }
                // (Path of Valheiman takes every shield of the game's and makes a ward of its own of it, as strong)
                Component ward = c != null ? c.GetComponent("AppliedWard") : null;
                if (ward != null) { found = true; note("Grímr's shield, as Path of Valheiman's ward, takes " + HarmonyLib.Traverse.Create(ward).Field("Amount").GetValue<float>().ToString("F0")); }
                if (!found) note("Grímr raised no shield");
            }
            if (go == null) yield break;
            ZNetView view = go.GetComponent<ZNetView>();
            if (view != null && view.IsValid()) { view.ClaimOwnership(); ZNetScene.instance.Destroy(go); }
            yield return new WaitForSeconds(1f);
        }

        // its hardest blow as its weapons have it, with its level's share, our own scale and Path of Valheiman's
        static string Hardest(Character c)
        {
            Humanoid h = c as Humanoid;
            if (h == null) return "";
            float most = 0f, all = 0f;
            int n = 0;
            string which = "";
            foreach (ItemDrop.ItemData item in h.GetInventory().GetAllItems())
            {
                float d = item.GetDamage().GetTotalDamage() - item.GetDamage().m_chop - item.GetDamage().m_pickaxe;
                if (d <= 0f) continue;
                all += d;
                n++;
                if (d > most) { most = d; which = item.m_shared.m_name; }
            }
            if (n == 0) return ", no blows of its own";
            BossFight fight = c.GetComponent<BossFight>();
            float by = (1f + 0.5f * (c.GetLevel() - 1) + (c.GetComponent<BossStars>() != null ? 0.5f * (BossStars.Were(Utils.GetPrefabName(c.gameObject)) - 1) : 0f)) * (fight != null ? fight.HurtScale(new HitData()) : 1f) * factor;
            return ", its hardest blow " + (most * by).ToString("F0") + " (" + which + "), its " + n + " on average " + (all / n * by).ToString("F0");
        }

        static float factor = 1f;

        static string Blows(Character c)
        {
            foreach (PluginInfo info in Chainloader.PluginInfos.Values)
            {
                if (info == null || info.Instance == null) continue;
                System.Type t = info.Instance.GetType().Assembly.GetType("Valheiman.Api.Creatures");
                MethodInfo m = t != null ? t.GetMethod("DamageFactor", new[] { typeof(Character) }) : null;
                if (m != null) { factor = (float)m.Invoke(null, new object[] { c }); return ", Path of Valheiman multiplies its blows by " + factor.ToString("F2"); }
            }
            return "";
        }
    }
}
#endif
