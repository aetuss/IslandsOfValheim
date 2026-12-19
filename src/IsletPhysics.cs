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
        static readonly Dictionary<int, float> waiting = new Dictionary<int, float>();
        static readonly Collider[] around = new Collider[1024];
        static readonly RaycastHit[] hits = new RaycastHit[256]; // (far more than any column of an islet holds: a full buffer could miss our ground)
        static int mask, solidMask;

        // (a new world: those looked at before are gone; and never more than so many kept in a long game)
        internal static void Reset() { onIslet.Clear(); elsewhere.Clear(); waiting.Clear(); }

#if IOV_DEV
        // (development only: the stutter tour's measure of what this costs, and its switch to leave it out)
        internal static long Ticks;
        internal static int Calls, Rays;
        internal static bool Off;

        static bool Prefix(StaticPhysics __instance)
        {
            if (Off) return true;
            Calls++;
            long start = System.Diagnostics.Stopwatch.GetTimestamp();
            try { return Check(__instance); }
            finally { Ticks += System.Diagnostics.Stopwatch.GetTimestamp() - start; }
        }

        static bool Check(StaticPhysics __instance)
#else
        static bool Prefix(StaticPhysics __instance)
#endif
        {
            int id = __instance.GetInstanceID();
            if (onIslet.Contains(id)) return false;
            if (elsewhere.Contains(id)) return true;
            if (onIslet.Count + elsewhere.Count + waiting.Count > 50000) Reset();
            if (mask == 0) mask = LayerMask.GetMask("static_solid", "terrain");
            Vector3 p = __instance.transform.position;
            bool any = false, islet = false;
            float highest = float.MinValue;
#if IOV_DEV
            Rays++;
#endif
            // (into a kept buffer: RaycastAll made a new array for every thing checked, garbage on every zone loaded, 2.4.2)
            int n = Physics.RaycastNonAlloc(p + Vector3.up * 30f, Vector3.down, hits, 80f, mask, QueryTriggerInteraction.Ignore);
            // (a full buffer may have left our ground out: then all of them, as before; Fable's review of 2.4.2)
            RaycastHit[] all = n < hits.Length ? hits : Physics.RaycastAll(p + Vector3.up * 30f, Vector3.down, 80f, mask, QueryTriggerInteraction.Ignore);
            if (all != hits) n = all.Length;
            for (int i = 0; i < n; i++)
            {
                RaycastHit hit = all[i];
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
            if (!any || (highest < sea - 2f && (p.y > sea - 1f || p.y > highest + 1f)))
            {
                // (2.3.2: by an islet's ground, at its edge: it stays. Anywhere else, out at sea, it waits a minute
                // for an islet to load under it, then falls as the game has it: things on a raft or a platform
                // another mod builds over the sea were held up for good.)
                if (NearIslet(p)) { onIslet.Add(id); return false; }
                float since;
                if (!waiting.TryGetValue(id, out since)) { waiting[id] = Time.time; return false; }
                if (Time.time - since < 60f) return false;
                waiting.Remove(id);
            }
            elsewhere.Add(id);
            return true;
        }

        static bool NearIslet(Vector3 p)
        {
            if (solidMask == 0) solidMask = LayerMask.GetMask("static_solid");
            int n = Physics.OverlapSphereNonAlloc(p, 40f, around, solidMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (around[i] != null && around[i].name == "IoV_Ground") return true;
            return false;
        }
    }
}
