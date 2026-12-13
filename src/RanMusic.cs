using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace IslandsOfValheim
{
    // The music of the fight with Hafgufa (the user asked for one or two pieces that fit): the game's own, played
    // the way it plays a raid's music (above a place's, the sea's and the weather's): while the net holds, the
    // Seeker Queen's deep, uneasy piece; from the second stage, when the storm comes, a harder one. Each the first
    // of its list the game has. When the fight is over (or you've sailed off) the game's own music comes back as
    // after a raid. Each player's own.
    static class RanMusic
    {
        internal static readonly string[] Beast = { "boss_queen", "boss_bonemass", "boss_eikthyr" };
        internal static readonly string[] Storm = { "boss_fader", "boss_moder", "boss_goblinking" };
        // Kólga's (Rán's price, the user's wish): the cold of the mountain's dragon at first, the frost king's when
        // she has taken your measure; none of Hafgufa's
        internal static readonly string[] KolgaCold = { "boss_moder", "boss_frozenking", "boss_eikthyr" };
        internal static readonly string[] KolgaFierce = { "boss_frozenking", "boss_goblinking", "boss_moder" };
        // Ægir's hall on the sea floor (2.1.44, the user's wish: music for its mood): the drowned crypt's, else the
        // mist's eerie piece, else the swamp's; looped while you're there
        internal static readonly string[] AegirHall = { "location_sunkencrypt", "sunkencrypt", "dungeon_sunkencrypt", "mistlands", "swamp" };
        // ... and once the choice is made there (the user's, after 2.1.90: music for each end): the light given, the
        // hall alive and gold again, the drowned at their feast: the game's own main theme, warm and wide, else
        // home's; the light kept, the hall left dim with Rán's word: the Deep North's winding tunnels, cold and
        // lonely, else the frost caves'
        internal static readonly string[] AegirGave = { "menu", "home" };
        internal static readonly string[] AegirKept = { "deepnorth_windingtunnels", "frostcaves" };
        static bool Hall(string[] list) { return list == AegirHall || list == AegirGave || list == AegirKept; }

        static string[] wanted;
        static string playing;
        internal static string[] Wanted { get { return wanted; } } // (FightMusic lets go only of its own)

        internal static void Want(string[] list)
        {
            if (list == wanted) return;
            wanted = list;
            playing = list != null ? First(list) : null;
            Plugin.Debug("T3: music " + (playing ?? "the game's own"));
            // Kólga's pieces come and go softly (the game fades each piece in and the one before out by the new
            // one's own time, short for a boss's: the user asked for it soft); every other piece as the game has it
            if (list == AegirHall && MusicMan.instance != null && MusicMan.instance.m_music != null)
            {
                List<string> all = new List<string>();
                foreach (MusicMan.NamedMusic m in MusicMan.instance.m_music) if (m != null) all.Add(m.m_name);
                Plugin.Debug("Ægir's hall: music " + (playing ?? "none") + "; the game's pieces: " + string.Join(", ", all.ToArray()));
            }
            Soften(list == KolgaCold || list == KolgaFierce || Hall(list) ? playing : null, Hall(list));
        }

        const float SoftFade = 4f;
        static MusicMan.NamedMusic softened;
        static float softenedFrom;
        static bool softenedLoop;

        // (and looped, if asked: a place's piece plays on while you're there)
        static void Soften(string name, bool loop = false)
        {
            if (softened != null) { softened.m_fadeInTime = softenedFrom; softened.m_loop = softenedLoop; softened = null; }
            if (name == null || MusicMan.instance == null || MusicMan.instance.m_music == null) return;
            foreach (MusicMan.NamedMusic m in MusicMan.instance.m_music)
                if (m != null && m.m_name == name)
                {
                    softened = m;
                    softenedFrom = m.m_fadeInTime;
                    softenedLoop = m.m_loop;
                    m.m_fadeInTime = Mathf.Max(m.m_fadeInTime, SoftFade);
                    if (loop) m.m_loop = true;
                    return;
                }
        }

        static string First(string[] list)
        {
            MusicMan music = MusicMan.instance;
            if (music == null || music.m_music == null) return list[0];
            foreach (string name in list)
                foreach (MusicMan.NamedMusic m in music.m_music)
                    if (m != null && m.m_name == name && m.m_clips != null && m.m_clips.Length > 0) return name;
            Plugin.Debug("T3: none of " + string.Join(", ", list) + " is in the game");
            return null;
        }

        // (a raid's music, as the game asks for it; ours while a raid isn't on)
        [HarmonyPatch(typeof(RandEventSystem), "GetMusicOverride")]
        static class OverridePatch
        {
            static void Postfix(ref string __result)
            {
                if (string.IsNullOrEmpty(__result) && playing != null) __result = playing;
            }
        }
    }
}
