using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace IslandsOfValheim
{
    // The four land fights' own music (2.4.0, the user's): Ketill's, and the hidden islet's family, Grímr the son,
    // Ormr the father, Hafdís the mother, one tune of theirs through all three (made in code: music/fightmusic.py).
    // The pieces are in the mod's own bundle (models/music, 2.4.1); each is loaded at the start into the game's own music
    // (MusicMan, as a named piece, looped) and played the way a raid's is (RanMusic), while one of them fights near
    // you. When the fight is over the piece fades out into the game's own music; from one of the family to the next
    // (each comes as the one before falls) it goes straight over, the one fading into the next.
    static class FightMusic
    {
        const string Prefix = "iov_fight_";
        const float Near = 70f;   // how near a fighting boss must be
        const float Hold = 10f;   // how long the piece waits after a fall for the next (the family come one by one)

        static readonly Dictionary<string, string> pieceOf = new Dictionary<string, string>
        {
            { Story.Ketill, "ketill" }, { Story.Grimr, "grimr" }, { Story.OrmrBoss, "ormr" }, { Story.Hafdis, "hafdis" },
        };
        static readonly Dictionary<string, string[]> lists = new Dictionary<string, string[]>();
        static bool loaded;

        // ---- loading, into the game's music ----

        [HarmonyPatch(typeof(MusicMan), "Awake")]
        static class LoadPatch
        {
            static void Postfix(MusicMan __instance)
            {
                if (loaded || Plugin.Instance == null) return;
                loaded = true;
                Load(__instance);
            }
        }

        static void Load(MusicMan music)
        {
            int got = 0;
            foreach (string piece in new[] { "ketill", "grimr", "ormr", "hafdis" })
            {
                // (from the mod's own bundle, inside the dll, kept compressed and unpacked as it plays: no file beside
                // the mod to find, and no web request to read one, which Hexium's scan held 2.4.0 for)
                AudioClip clip = Models.Sound(piece + "_fight");
                if (clip == null) { Plugin.Log.LogWarning("Fight music: " + piece + "_fight isn't in the mod's bundle, that fight keeps the game's"); continue; }
                clip.name = Prefix + piece;
                Add(music, Prefix + piece, clip);
                lists[piece] = new[] { Prefix + piece };
                got++;
            }
            Plugin.Log.LogInfo("Fight music: " + got + " of 4 pieces loaded");
        }

        static void Add(MusicMan music, string name, AudioClip clip)
        {
            MusicMan.NamedMusic m = new MusicMan.NamedMusic
            {
                m_name = name,
                m_clips = new[] { clip },
                m_volume = 0.6f,
                m_fadeInTime = 3f,
                m_alwaysFadeout = true,
                m_loop = true,
                m_resume = false,
                m_enabled = true,
            };
            if (music.m_music == null) music.m_music = new List<MusicMan.NamedMusic>();
            music.m_music.Add(m);
            Dictionary<int, MusicMan.NamedMusic> hashes = Traverse.Create(music).Field("m_musicHashes").GetValue<Dictionary<int, MusicMan.NamedMusic>>();
            if (hashes != null) hashes[name.GetStableHashCode()] = m;
        }

        // ---- playing, while one of them fights near you ----

        static float next, quietSince = -1f;
        static string current;

        [HarmonyPatch(typeof(MusicMan), "Update")]
        static class PlayPatch
        {
            static void Postfix()
            {
                if (lists.Count == 0 || Time.time < next) return;
                next = Time.time + 1f;
                string want = Fighting();
                if (want == null && current != null)
                {
                    // (a moment's wait: the next of the family comes as one falls)
                    if (quietSince < 0f) quietSince = Time.time;
                    if (Time.time - quietSince < Hold) return;
                }
                quietSince = -1f;
                if (want == current) return;
                string[] was;
                bool ours = current != null && lists.TryGetValue(current, out was) && RanMusic.Wanted == was;
                current = want;
                string[] list;
                if (want != null && lists.TryGetValue(want, out list)) RanMusic.Want(list);
                else if (ours) RanMusic.Want(null); // (only ours let go of: never Hafgufa's or Kólga's)
            }
        }

        // The piece of the nearest of the four fighting near you: alerted, or hurt (Hafdís is at peace till struck).
        static string Fighting()
        {
            Player player = Player.m_localPlayer;
            if (player == null || player.IsDead()) return null;
            string best = null;
            float bestD = Near;
            foreach (Character c in Character.GetAllCharacters())
            {
                if (c == null || c.IsDead()) continue;
                string piece;
                if (!pieceOf.TryGetValue(Utils.GetPrefabName(c.gameObject), out piece) || !lists.ContainsKey(piece)) continue;
                float d = Vector3.Distance(c.transform.position, player.transform.position);
                if (d > bestD) continue;
                BaseAI ai = c.GetBaseAI();
                if ((ai == null || !ai.IsAlerted()) && c.GetHealthPercentage() > 0.999f) continue;
                best = piece;
                bestD = d;
            }
            return best;
        }
    }
}
