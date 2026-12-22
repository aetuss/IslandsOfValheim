using System;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using UnityEngine;

namespace IslandsOfValheim
{
    // With Seasons (2.4.3): in its winter the sea freezes for some days. No ship sails, so Kólga neither calls nor comes,
    // and nobody can swim down her whirlpool; all of it goes on after the thaw, but nothing said so and the tale looked
    // broken. Someone out on the frozen sea while the tale waits there is told, now and then. By reflection: without it
    // nothing of this runs.
    static class SeasonsCompat
    {
        static bool looked;
        static MethodInfo frozen;
        internal static float nextTell;

        internal static bool Frozen()
        {
            if (!looked)
            {
                looked = true;
                foreach (PluginInfo info in Chainloader.PluginInfos.Values)
                {
                    if (info == null || info.Instance == null) continue;
                    Type t = info.Instance.GetType().Assembly.GetType("Seasons.ZoneSystemVariantController");
                    if (t == null) continue;
                    frozen = t.GetMethod("IsWaterSurfaceFrozen", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
                    Plugin.Log.LogInfo("Seasons found: " + (frozen != null ? "the tale says so when it waits for the thaw" : "but whether the sea is frozen can't be asked"));
                    break;
                }
            }
            if (frozen == null) return false;
            try { return (bool)frozen.Invoke(null, null); }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Seasons couldn't be asked about the ice: " + (e.InnerException ?? e).Message);
                frozen = null;
                return false;
            }
        }

        // (once a second, from RanPrice.Update)
        internal static void Tell(Player player)
        {
            if (Time.time < nextTell || !RanPrice.WaitsAtSea(player) || WorldGenerator.instance == null) return;
            if (WorldGenerator.instance.GetBiome(player.transform.position) != Heightmap.Biome.Ocean || !Frozen()) return;
            nextTell = Time.time + 600f;
            player.Message(MessageHud.MessageType.Center, "$iov_p3_frozen");
        }
    }
}