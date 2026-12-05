#if IOV_DEV
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace IslandsOfValheim
{
    // Development only (2.3.1): what stands in the air around you. Each thing with a collider within the given
    // distance (a saved part counts as one, with everything under it) is checked against the ground under its
    // bottom: our islet's ground, the game's terrain, or anything solid that isn't itself. The ones more than
    // 0.3 m up are listed in the console and the log, with what they are and where they came from.
    static class FloatCheck
    {
        internal static void Run(Terminal context, float within)
        {
            Player player = Player.m_localPlayer;
            if (player == null) return;
            Vector3 at = player.transform.position;
            HashSet<Transform> seen = new HashSet<Transform>();
            List<string> lines = new List<string>();
            int checkedCount = 0;
            foreach (Collider c in Physics.OverlapSphere(at, within, ~0, QueryTriggerInteraction.Ignore))
            {
                if (c == null || c.GetComponentInParent<Character>() != null) continue;
                Transform thing = Thing(c.transform);
                if (thing == null || !seen.Add(thing)) continue;
                if (thing.name == "IoV_Ground" || thing.GetComponentInParent<Heightmap>() != null) continue;
                Bounds b;
                if (!SolidBounds(thing, out b)) continue;
                checkedCount++;
                float ground = GroundUnder(thing, b);
                if (float.IsNaN(ground)) continue;
                float gap = b.min.y - ground;
                if (gap < 0.3f) continue;
                ZNetView view = thing.GetComponent<ZNetView>();
                string kind = view != null ? "saved" + (thing.GetComponent<StaticPhysics>() != null ? ", falls" : "") + (thing.GetComponent<WearNTear>() != null ? ", piece" : "") : "built each load";
                lines.Add(gap.ToString("F1") + " m up: " + thing.name + " (" + kind + ") at " + thing.position.ToString("F1") + ", in " + Path(thing));
            }
            lines.Sort();
            lines.Reverse();
            context.AddString(checkedCount + " things within " + within.ToString("F0") + " m, " + lines.Count + " in the air:");
            Plugin.Log.LogInfo("iov_float at " + at.ToString("F1") + ": " + checkedCount + " things, " + lines.Count + " in the air");
            foreach (string line in lines)
            {
                context.AddString("  " + line);
                Plugin.Log.LogInfo("iov_float   " + line);
            }
        }

        // The thing a collider belongs to: its saved part if it has one, else the part right under the location
        // (or the topmost object).
        static Transform Thing(Transform t)
        {
            ZNetView view = t.GetComponentInParent<ZNetView>();
            if (view != null) return view.transform;
            Transform up = t;
            while (up.parent != null && up.parent.GetComponent<Location>() == null && up.parent.name != "IoV_Design" && !up.parent.name.StartsWith("IoV_Vanilla_") && up.parent.parent != null)
                up = up.parent;
            return up;
        }

        static bool SolidBounds(Transform t, out Bounds result)
        {
            bool any = false;
            result = new Bounds();
            foreach (Collider c in t.GetComponentsInChildren<Collider>())
            {
                if (c.isTrigger || !c.enabled) continue;
                if (!any) { result = c.bounds; any = true; }
                else result.Encapsulate(c.bounds);
            }
            return any;
        }

        // The highest ground under the thing's footprint (its middle and four points round it), not counting
        // itself; NaN if nothing is under it.
        static float GroundUnder(Transform thing, Bounds b)
        {
            float best = float.NaN;
            Vector3 c = b.center;
            float rx = b.extents.x * 0.5f, rz = b.extents.z * 0.5f;
            Vector3[] spots = { c, c + new Vector3(rx, 0f, 0f), c - new Vector3(rx, 0f, 0f), c + new Vector3(0f, 0f, rz), c - new Vector3(0f, 0f, rz) };
            foreach (Vector3 s in spots)
            {
                Vector3 from = new Vector3(s.x, b.min.y + 0.2f, s.z);
                foreach (RaycastHit hit in Physics.RaycastAll(from, Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider == null || hit.collider.transform.IsChildOf(thing)) continue;
                    if (hit.collider.GetComponentInParent<Character>() != null) continue;
                    if (float.IsNaN(best) || hit.point.y > best) best = hit.point.y;
                }
            }
            return best;
        }

        static string Path(Transform t)
        {
            StringBuilder sb = new StringBuilder();
            for (Transform up = t.parent; up != null; up = up.parent)
            {
                if (sb.Length > 0) sb.Insert(0, "/");
                sb.Insert(0, up.name);
            }
            return sb.Length > 0 ? sb.ToString() : "(the world)";
        }
    }
}
#endif
