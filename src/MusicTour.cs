#if IOV_DEV
using System.Collections;
using UnityEngine;

namespace IslandsOfValheim
{
    // Development only (AutoTour's "music"): the land fights' own music, checked without ears. Each of the four is
    // brought near the player (who can't be hurt), roused, and what the game's music plays is noted; then it's taken
    // away and the music noted again as it fades back to the game's. Grímr and Ormr one after the other, as on the
    // hidden islet: the piece should go straight from the son's to the father's.
    static class MusicTour
    {
        static System.Action<string> note;

        internal static IEnumerator Run(System.Action<string> toNote)
        {
            note = toNote;
            Player player = Player.m_localPlayer;
            if (player == null) { note("no player"); yield break; }
            player.SetGodMode(true);
            player.SetGhostMode(true);
            yield return Wait(8f);
            note("music before: " + Now());
            yield return Fight(Story.Ketill, true);
            yield return Wait(14f);
            note("after Ketill went: " + Now());
            yield return Fight(Story.Grimr, false);
            yield return Fight(Story.OrmrBoss, true);
            yield return Wait(14f);
            note("after Ormr went: " + Now());
            yield return Fight(Story.Hafdis, true);
            yield return Wait(14f);
            note("at the end: " + Now());
            player.SetGodMode(false);
            player.SetGhostMode(false);
        }

        static IEnumerator Fight(string prefab, bool andWait)
        {
            Player player = Player.m_localPlayer;
            GameObject p = ZNetScene.instance.GetPrefab(prefab);
            if (p == null) { note(prefab + ": no prefab"); yield break; }
            Vector3 at = player.transform.position + player.transform.forward * 12f + Vector3.up * 1f;
            GameObject go = Object.Instantiate(p, at, Quaternion.identity);
            Character c = go.GetComponent<Character>();
            BaseAI ai = go.GetComponent<BaseAI>();
            if (ai != null) HarmonyLib.Traverse.Create(ai).Method("SetAlerted", new[] { typeof(bool) }).GetValue(true);
            if (c != null) c.SetHealth(c.GetMaxHealth() * 0.9f); // (hurt: so even Hafdís counts as fighting)
            yield return Wait(8f);
            note(prefab + " fighting: " + Now());
            ZNetView view = go.GetComponent<ZNetView>();
            if (view != null && view.IsValid()) { view.ClaimOwnership(); ZNetScene.instance.Destroy(go); }
            else Object.Destroy(go);
            if (andWait) yield return Wait(2f);
            else { yield return Wait(4f); note(prefab + " gone a moment: " + Now()); }
        }

        static string Now()
        {
            MusicMan m = MusicMan.instance;
            if (m == null) return "no MusicMan";
            MusicMan.NamedMusic cur = HarmonyLib.Traverse.Create(m).Field("m_currentMusic").GetValue<MusicMan.NamedMusic>();
            AudioSource src = HarmonyLib.Traverse.Create(m).Field("m_musicSource").GetValue<AudioSource>();
            return (cur != null ? cur.m_name : "none") + (src != null ? " (playing " + src.isPlaying + ", volume " + src.volume.ToString("F2") + ", clip " + (src.clip != null ? src.clip.name : "-") + ")" : "");
        }

        static IEnumerator Wait(float s) { yield return new WaitForSecondsRealtime(s); }
    }
}
#endif
