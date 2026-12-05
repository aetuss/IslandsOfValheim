using System.Collections.Generic;
using UnityEngine;

namespace IslandsOfValheim
{
    // A small islet's design that is turned (Turned) took its ground, till 2.3.0, from where each thing stood
    // before the turn: out on the slopes and the shore things then stood in the air or in the ground (the user
    // saw stones over the beach and the sea on a Deep North islet, 2026-12-05). The ground is now taken where
    // the turn puts it. What the islet saves to the world (its networked things) stays where it was put the
    // first time, so the islets already reached keep it wrong: each turned design remembers where those
    // things stood before and where they stand now, and sets them right as the islet loads (TurnRepair).
    static partial class IsletBuilder
    {
        // Called with the design built, its group not turned yet (parent is the group).
        static void AfterTurnedDesign(float yaw)
        {
            Transform group = parent;
            float outer = designTurn;
            int things = 0, off = 0;
            float most = 0f;
            List<string> names = new List<string>();
            List<Vector3> was = new List<Vector3>();
            List<float> now = new List<float>();
            foreach (Transform t in group.GetComponentsInChildren<Transform>(true))
            {
                if (t == group || !Placed(t, group)) continue;
                Vector3 p = group.InverseTransformPoint(t.position);
                designTurn = 0f;
                float before = Height(p.x, p.z);
                designTurn = yaw;
                float after = Height(p.x, p.z);
                float shift = before - after; // how much higher it stood before
                things++;
                if (Mathf.Abs(shift) > 0.5f) off++;
                most = Mathf.Max(most, Mathf.Abs(shift));
                if (Mathf.Abs(shift) > 0.25f && t.GetComponent<ZNetView>() != null)
                {
                    names.Add(t.name);
                    was.Add(new Vector3(p.x, p.y + shift, p.z));
                    now.Add(p.y);
                }
            }
            designTurn = outer;
            Plugin.Debug(locationName + ": a design turned " + yaw.ToString("F0") + " degrees: " + off + " of " + things +
                " things would have stood more than 0.5 m off the ground (at most " + most.ToString("F1") + " m); " +
                names.Count + " saved ones are set right in worlds that have them");
            if (names.Count == 0) return;
            GameObject mark = new GameObject("IoV_TurnRepair");
            mark.transform.SetParent(group, false);
            TurnRepair repair = mark.AddComponent<TurnRepair>();
            repair.names = names.ToArray();
            repair.was = was.ToArray();
            repair.now = now.ToArray();
        }

        // A thing put on the islet by the design, not a part of one: its parent is the design's group or one of
        // the groups that choose among things (OneOf, Optional).
        static bool Placed(Transform t, Transform group)
        {
            Transform p = t.parent;
            if (p == null) return false;
            if (p == group) return t.name != "IoV_OneOf" && t.name != "IoV_Optional" && t.name != "IoV_Design";
            if (p.name != "IoV_Design" && p.name != "IoV_Optional") return false;
            if (t.name == "IoV_OneOf" || t.name == "IoV_Optional" || t.name == "IoV_Design") return false;
            for (Transform up = p; up != null; up = up.parent)
                if (up == group) return true;
            return false;
        }
    }

    // In a turned design's group (so only on the design the islet has): its saved things where they stood
    // before (was) and the height they stand at now (now), in the group's space. As the islet loads, each one
    // still found where it was (or fallen straight down from there) is moved to its right height.
    class TurnRepair : MonoBehaviour
    {
        [SerializeField] internal string[] names;
        [SerializeField] internal Vector3[] was;
        [SerializeField] internal float[] now;
        bool[] done;
        float until;

        void Start()
        {
            if (names == null || names.Length == 0) return;
            done = new bool[names.Length];
            until = Time.time + 30f;
            InvokeRepeating("Look", 3f, 2f);
        }

        void Look()
        {
            int left = 0;
            for (int i = 0; i < names.Length; i++)
            {
                if (done[i]) continue;
                Vector3 before = transform.TransformPoint(was[i]);
                Vector3 right = transform.TransformPoint(new Vector3(was[i].x, now[i], was[i].z));
                float low = Mathf.Min(before.y, right.y) - 20f, high = Mathf.Max(before.y, right.y) + 2f;
                ZNetView found = null;
                foreach (Collider c in Physics.OverlapCapsule(new Vector3(before.x, low, before.z), new Vector3(before.x, high, before.z), 0.6f))
                {
                    ZNetView view = c.GetComponentInParent<ZNetView>();
                    if (view == null || !view.IsValid() || Utils.GetPrefabName(view.gameObject) != names[i]) continue;
                    if (Utils.DistanceXZ(view.transform.position, before) > 0.4f) continue;
                    found = view;
                    break;
                }
                if (found == null) { left++; continue; }
                done[i] = true;
                if (Mathf.Abs(found.transform.position.y - right.y) < 0.15f) continue; // already right (a new world)
                found.ClaimOwnership();
                Vector3 to = new Vector3(found.transform.position.x, right.y, found.transform.position.z);
                found.transform.position = to;
                found.GetZDO().SetPosition(to);
                Plugin.Debug(name + ": " + names[i] + " set on its ground at " + to.ToString("F1"));
            }
            if (left == 0 || Time.time > until) CancelInvoke("Look");
        }
    }
}
