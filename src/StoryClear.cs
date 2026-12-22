using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace IslandsOfValheim
{
    // The sea round the tale's places kept free of what the game strews in it: rocks, ice, leviathans (2.4.3, the user met
    // a rock in the way into the last islet, and a leviathan by the Brim village). The game keeps its vegetation off a
    // location only within the location's own zone, 64 m wide; ours reach over several.
    // It counts for sea nobody has been to: what already stands in a world stays.
    static class StoryClear
    {
        const float Round = 60f; // this far past a place's own reach
        static readonly ConstructorInfo area = MakeArea();
        internal static bool Off; // (development: a world as it was before, to compare)

        static ConstructorInfo MakeArea()
        {
            System.Type t = AccessTools.Inner(typeof(ZoneSystem), "ClearArea");
            return t != null ? AccessTools.Constructor(t, new[] { typeof(Vector3), typeof(float) }) : null;
        }

        internal static bool IsOurs(ZoneSystem.ZoneLocation l)
        {
            return l != null && l.m_prefabName != null && (l.m_prefabName.StartsWith("IoV_Story_") || l.m_prefabName == IsletBuilder.HarbourName);
        }

        [HarmonyPatch(typeof(ZoneSystem), "PlaceVegetation")]
        static class VegetationPatch
        {
            static void Prefix(ZoneSystem __instance, Vector2s zoneID, IList clearAreas)
            {
                if (Off || area == null || clearAreas == null) return;
                for (int dx = -3; dx <= 3; dx++)
                    for (int dy = -3; dy <= 3; dy++)
                    {
                        ZoneSystem.LocationInstance l;
                        if (!__instance.m_locationInstances.TryGetValue(new Vector2s(zoneID.x + dx, zoneID.y + dy), out l) || !IsOurs(l.m_location)) continue;
                        clearAreas.Add(area.Invoke(new object[] { l.m_position, l.m_location.m_exteriorRadius + Round }));
                    }
            }
        }

        static HashSet<int> strewn;
        // Everything the world holds in one zone, loaded or not. (The game's own method isn't public, and the kind of its last
        // argument has changed with a game version: asked for by its old kind it was never found, and FarLands' far land went
        // without our islets, silently: 2.4.3. So whatever kind it is now is made.)
        static readonly MethodInfo find = AccessTools.Method(typeof(ZDOMan), "FindObjects");
        static bool toldOf;
        internal static bool Blind; // (development: as up to 2.4.2, when the lookup was never found)

        internal static void InZone(Vector2s zone, List<ZDO> into)
        {
            if (ZDOMan.instance == null || find == null || Blind) return;
            try { find.Invoke(ZDOMan.instance, new object[] { zone, into, System.Activator.CreateInstance(find.GetParameters()[2].ParameterType) }); }
            catch (System.Exception e)
            {
                if (toldOf) return;
                toldOf = true;
                Plugin.Log.LogWarning("The world's things can't be looked up by zone (" + (e.InnerException ?? e).Message + "): with FarLands, islets built earlier may stand as trees on the sea");
            }
        }

        // How many of the things the game strews stand between two distances from a place (whoever runs the world knows all
        // of them, loaded or not).
        // (AnyLand, development: also what other lands' waters are strewn with, their m_biome not the ocean: the tale's
        // places can stand by them, and the count that knew only the ocean's found none, with the rule or without it)
        internal static bool AnyLand;
        internal static int Strewn(Vector3 p, float from, float to, List<string> names = null)
        {
            if (ZDOMan.instance == null || ZoneSystem.instance == null) return 0;
            if (strewn == null)
            {
                strewn = new HashSet<int>();
                foreach (ZoneSystem.ZoneVegetation v in ZoneSystem.instance.m_vegetation)
                    if (v != null && v.m_prefab != null && ((v.m_biome & Heightmap.Biome.Ocean) != 0 || AnyLand && v.m_minAltitude < 0f)) strewn.Add(v.m_prefab.name.GetStableHashCode());
                strewn.Add("Leviathan".GetStableHashCode());
            }
            List<ZDO> there = new List<ZDO>();
            int reach = Mathf.CeilToInt(to / 64f);
            Vector2s zone = ZoneSystem.GetZone(p);
            for (int dx = -reach; dx <= reach; dx++)
                for (int dy = -reach; dy <= reach; dy++) InZone(new Vector2s(zone.x + dx, zone.y + dy), there);
            int n = 0;
            foreach (ZDO zdo in there)
            {
                if (zdo == null || !strewn.Contains(zdo.GetPrefab())) continue;
                float d = Utils.DistanceXZ(zdo.GetPosition(), p);
                if (d < from || d > to) continue;
                n++;
                GameObject prefab = names != null && ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(zdo.GetPrefab()) : null;
                if (prefab != null) names.Add(prefab.name + " " + d.ToString("F0") + " m");
            }
            return n;
        }
    }
}