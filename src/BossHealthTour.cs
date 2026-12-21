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
            yield return One(Story.Ketill, 2);
            foreach (Story.Keeper k in Story.Keepers) yield return One(k.Prefab, k.Level);
            yield return One(RanNet.Hafgufa, 2);
            yield return One(Kolga.Prefab, 1);
            BepInEx.Configuration.ConfigEntry<float> times;
            if (Plugin.Instance.Config.TryGetEntry("3 - Gameplay", "StoryBossHealth", out times))
            {
                float was = times.Value;
                times.Value = 2f;
                note("StoryBossHealth at 2:");
                yield return One(Story.Ketill, 2);
                times.Value = was;
                note("StoryBossHealth back at " + was + ":");
                yield return One(Story.Ketill, 2);
            }
            else note("StoryBossHealth isn't there");
            player.SetGodMode(false);
            player.SetGhostMode(false);
        }

        static IEnumerator One(string prefab, int level)
        {
            Player player = Player.m_localPlayer;
            GameObject p = ZNetScene.instance.GetPrefab(prefab);
            if (p == null) { note(prefab + ": no prefab"); yield break; }
            GameObject go = Object.Instantiate(p, player.transform.position + player.transform.forward * 15f + Vector3.up, Quaternion.identity);
            Character c = go.GetComponent<Character>();
            c.SetLevel(level);
            if (prefab == Story.Hafdis) c.m_faction = Story.Keepers[2].Faction; // (as when struck)
            yield return new WaitForSeconds(4f);
            if (c == null) { note(prefab + ": gone"); yield break; }
            note(prefab + " level " + c.GetLevel() + ": health " + c.GetHealth().ToString("F0") + " of " + c.GetMaxHealth().ToString("F0") + Blows(c));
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

        static string Blows(Character c)
        {
            foreach (PluginInfo info in Chainloader.PluginInfos.Values)
            {
                if (info == null || info.Instance == null) continue;
                System.Type t = info.Instance.GetType().Assembly.GetType("Valheiman.Api.Creatures");
                MethodInfo m = t != null ? t.GetMethod("DamageFactor", new[] { typeof(Character) }) : null;
                if (m != null) return ", Path of Valheiman multiplies its blows by " + ((float)m.Invoke(null, new object[] { c })).ToString("F2");
            }
            return "";
        }
    }
}
#endif
