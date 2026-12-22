using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace IslandsOfValheim
{
    // The tale's bosses have no stars (2.4.3), as none of the game's own has: their health is their health. Till 2.4.2 all
    // but Kólga came with one or two, which only stood in for health and harder blows; a mod that makes a star worth
    // something else (Star Level System: a third more health, not twice) made them weaker or stronger than they were
    // meant. What their stars gave their blows they keep (GetLevelDamageFactor), so the fights hit as they did.
    // One saved in a world by an older version still has its stars: it lays them down as it's next loaded, as hurt as it was.
    class BossStars : MonoBehaviour
    {
        // the level each came at till 2.4.2
        static readonly Dictionary<string, int> were = new Dictionary<string, int>
        {
            { Story.Ketill, 2 }, { Story.Grimr, 2 }, { Story.OrmrBoss, 3 }, { Story.Hafdis, 2 }, { RanNet.Hafgufa, 2 }, { Kolga.Prefab, 1 },
        };
        const string LaidKey = "IoV_NoStars";

        internal static int Were(string prefab)
        {
            int level;
            return were.TryGetValue(prefab, out level) ? level : 1;
        }

        // One just brought into the world by us.
        internal static void Arrive(Character boss)
        {
            boss.SetLevel(1);
            ZNetView view = boss.GetComponent<ZNetView>();
            if (view != null && view.IsValid()) view.GetZDO().Set(LaidKey, true);
        }

        static readonly System.Reflection.FieldInfo levelField = AccessTools.Field(typeof(Character), "m_level");
        ZNetView view;
        Character body;
        bool saved;

        // One saved whole, its health written down (hurt once and healed again): the game takes it for unhurt and gives it
        // the new health's top, but the old number stays as what it has left, and Ketill woke with 1400 of 10000. Whole is
        // whole: the number goes, as the game itself does it a moment later (Fable's review).
        [HarmonyPatch(typeof(Character), "Awake")]
        static class WholePatch
        {
            static void Prefix(Character __instance)
            {
                if (!__instance.m_boss || !ZNetView.m_useInitZDO || __instance.GetComponent<BossStars>() == null) return;
                ZNetView nview = __instance.GetComponent<ZNetView>();
                ZDO zdo = nview != null ? nview.GetZDO() : null;
                if (zdo == null || !nview.IsOwner()) return;
                float left = zdo.GetFloat(ZDOVars.s_health, -1f), top = zdo.GetFloat(ZDOVars.s_maxHealth, -1f);
                if (left > 0f && top > 0f && left >= top) zdo.RemoveFloat(ZDOVars.s_health);
            }
        }

        void Awake()
        {
            view = GetComponent<ZNetView>();
            body = GetComponent<Character>();
            saved = ZNetView.m_useInitZDO; // (true while the game brings back something saved or another client's)
            if (!saved && view != null && view.IsValid() && view.IsOwner()) view.GetZDO().Set(LaidKey, true);
        }

        // The look their stars gave them (the game dresses a starred creature: Ketill and Grímr stood a tenth taller) stays.
        static readonly System.Reflection.MethodInfo dress = AccessTools.Method(typeof(LevelEffects), "SetupLevelVisualization");
        System.Collections.IEnumerator Start()
        {
            yield return null; // (the game's own dressing first finds whose it is, in its Start)
            int was = Were(Utils.GetPrefabName(gameObject));
            if (dress == null || body == null || was < 2 || body.GetLevel() > 1) yield break; // (with stars of another mod's the game has dressed it already)
            foreach (LevelEffects of in GetComponentsInChildren<LevelEffects>(true)) dress.Invoke(of, new object[] { was });
        }

        void Update()
        {
            if (!saved || view == null || body == null || !view.IsValid()) { enabled = false; return; }
            ZDO zdo = view.GetZDO();
            if (zdo.GetBool(LaidKey, false))
            {
                // (laid down on another's game: this one read its level as it woke, and would hit with its stars' weight, and
                // ours on top, once it runs it. Fable's review)
                int now = zdo.GetInt(ZDOVars.s_level, 1);
                if (levelField != null && body.GetLevel() != now) levelField.SetValue(body, now);
                enabled = false;
                return;
            }
            if (!view.IsOwner()) return; // (whoever runs it does it)
            int was = Were(Utils.GetPrefabName(gameObject)), level = body.GetLevel();
            // (Kólga had none to lay down, but her new health is given her here too, where whoever runs her wasn't the one to wake her)
            if (level >= was && !body.IsDead())
            {
                float left = body.GetHealthPercentage();
                body.SetLevel(level - was + 1);
                body.SetHealth(body.GetMaxHealth() * left);
                Plugin.Log.LogInfo(name + ": saved by an older version with its stars; now without, " + Mathf.RoundToInt(left * 100f) + "% of " + body.GetMaxHealth().ToString("F0") + " health left");
            }
            zdo.Set(LaidKey, true);
            enabled = false;
        }

        // StoryBossDamage: every blow of theirs, on whomever it lands (dealt on the client that runs the boss).
        [HarmonyPatch(typeof(Character), "Damage")]
        static class HarderPatch
        {
            [HarmonyPriority(Priority.Low)] // (after the fights' own: Hafdís's tells her blows by their damage)
            static void Prefix(HitData hit)
            {
                float times = BossHealth.Harder, ring = EinherjarFighter.Duelling.Count > 0 ? ValhallaDuel.Harder() : 1f;
                if (hit == null || Mathf.Approximately(times, 1f) && Mathf.Approximately(ring, 1f)) return;
                Character from = hit.GetAttacker();
                if (from == null) return;
                if (from.IsBoss() && from.GetComponent<BossStars>() != null) { hit.m_damage.Modify(times); return; }
                // (those of a player's duel, also Starkaðr's own blow and Hafdís's feathers; not the hall's sparring, nor the ally)
                if (Mathf.Approximately(ring, 1f)) return;
                EinherjarFighter fighter = from.GetComponent<EinherjarFighter>();
                if (fighter != null && EinherjarFighter.Duelling.Contains(fighter)) hit.m_damage.Modify(ring);
            }
        }

        // Its blows as hard as its stars made them (the game: half as much again a star).
        [HarmonyPatch(typeof(Attack), "GetLevelDamageFactor")]
        static class BlowPatch
        {
            static void Postfix(Humanoid ___m_character, ref float __result)
            {
                if (___m_character == null || !___m_character.IsBoss() || ___m_character.GetComponent<BossStars>() == null) return;
                __result += 0.5f * (Were(Utils.GetPrefabName(___m_character.gameObject)) - 1);
            }
        }
    }
}