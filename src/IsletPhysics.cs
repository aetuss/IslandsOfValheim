using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace IslandsOfValheim
{
    // Many of the game's things drop onto the land under them now and then (StaticPhysics: pickables,
    // stones, a structure's loose bits). They look for the game's terrain, which under an islet of our ground
    // mesh is the sea floor, so they would fall through the islet.
    // (2.3.1, the Fable review of 2026-12-05: till then one standing on our ground was made to look for solid
    // ground instead. But the game's solid ground is the highest thing in the column, often the thing's own
    // top or a part of its structure, and a probe from just over its pivot missed our one-sided ground when
    // the pivot was under it, so things were dropped to the sea floor or left hanging. Now: on an islet of
    // ours, nothing falls at all. What's put there is put on our ground when the islet is built
    // (SettleStructure), so there's nothing to fall to.)
    [HarmonyPatch(typeof(StaticPhysics), "CheckFall")]
    static class IsletPhysics
    {
        static readonly HashSet<int> onIslet = new HashSet<int>(), elsewhere = new HashSet<int>();
        static int mask;

        // (a new world: those looked at before are gone; and never more than so many kept in a long game)
        internal static void Reset() { onIslet.Clear(); elsewhere.Clear(); }

        static bool Prefix(StaticPhysics __instance)
        {
            int id = __instance.GetInstanceID();
            if (onIslet.Contains(id)) return false;
            if (elsewhere.Contains(id)) return true;
            if (onIslet.Count + elsewhere.Count > 50000) Reset();
            if (mask == 0) mask = LayerMask.GetMask("static_solid", "terrain");
            Vector3 p = __instance.transform.position;
            bool any = false, islet = false;
            float highest = float.MinValue;
            foreach (RaycastHit hit in Physics.RaycastAll(p + Vector3.up * 30f, Vector3.down, 80f, mask, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider == null) continue;
                any = true;
                highest = Mathf.Max(highest, hit.point.y);
                if (hit.collider.name == "IoV_Ground") { islet = true; break; }
            }
            if (islet) { onIslet.Add(id); return false; }
            // Nothing under it yet, or only the sea floor under a thing above the sea: an islet still loading.
            // Looked at again next time, and it doesn't fall meanwhile.
            float sea = ZoneSystem.instance != null ? ZoneSystem.instance.m_waterLevel : 30f;
            // (also one well above the sea floor, under the water: a part sunk at the islet's edge, the Fable review)
            if (!any || (highest < sea - 2f && (p.y > sea - 1f || p.y > highest + 1f))) return false;
            elsewhere.Add(id);
            return true;
        }
    }
}
