using System.Collections.Generic;
using UnityEngine;

namespace IslandsOfValheim
{
    // How a vanilla structure sits on a small islet, and setting right what floats (2.3.1; the user's stones in
    // the air on a Deep North islet, 2026-12-05). The structure is put whole at the plateau's height (Vanilla);
    // its own levelling, which flattens the ground under it in the game's world, is left out, since our ground
    // mesh takes none. A part out past the plateau then stood at the plateau's height over the slope, the beach
    // or the sea. What touches is taken together (a stone and its base, a house's walls), and each such cluster
    // is checked against the ground under it: off the plateau and in the air, it's set down onto the ground,
    // keeping how deep it was meant to sit; out over the sea it's left out. Only NorthMemorialPlace floated
    // (2.3.0's check of every design, the user's log of 2026-12-05); a part sunk into the ground (the
    // lighthouse's broken columns) is left as it is.
    static partial class IsletBuilder
    {
        class Cluster
        {
            internal List<Transform> units = new List<Transform>();
            internal Bounds box;
            internal float r, plateau, shore, ground, gap;
            internal bool water;
        }

        static void SettleStructure(GameObject group, string source)
        {
            Transform rootT = root.transform;
            float baseY = rootT.InverseTransformPoint(group.transform.position).y;
            // (the saved parts as 2.3.0 put them, to set right in the worlds that have them)
            ZNetView[] views = group.GetComponentsInChildren<ZNetView>(true);
            string[] viewNames = new string[views.Length];
            Vector3[] viewWas = new Vector3[views.Length];
            for (int i = 0; i < views.Length; i++)
            {
                viewNames[i] = Utils.GetPrefabName(views[i].gameObject);
                viewWas[i] = group.transform.InverseTransformPoint(views[i].transform.position);
            }
            List<Cluster> clusters = Clusters(group);
            bool audit = Plugin.DebugLog.Value; // (the checks only with DebugLog: nothing to spend on otherwise)
            if (audit) AuditStructure(source, clusters, baseY, "on the islet");

            int moved = 0, dropped = 0, emptied = 0, closed = 0;
            float most = 0f;
            foreach (Cluster c in clusters)
            {
                bool off = c.r + Mathf.Min(Reach(c), 1.5f) > c.plateau - 0.3f;
                if (!off || c.gap <= 0.15f) continue;
                if (c.water && Droppable(c))
                {
                    foreach (Transform u in c.units) Object.DestroyImmediate(u.gameObject);
                    dropped++;
                    continue;
                }
                if (c.water && Emptiable(c))
                {
                    // (what decides a random choice stays, an empty thing; the rest of it goes)
                    foreach (Transform u in c.units) Empty(u);
                    emptied++;
                    continue;
                }
                float delta = c.ground - baseY;
                if (Mathf.Abs(delta) <= 0.15f) continue;
                Vector3 shift = rootT.TransformVector(new Vector3(0f, delta, 0f));
                foreach (Transform u in c.units) u.position += shift;
                moved++;
                most = Mathf.Max(most, Mathf.Abs(delta));
            }
            // Then whatever still stands on air out past the plateau, even a hand's breadth (a stone over its base,
            // the user saw): down onto what's under it, the lowest ground (a little into it) or the top of a part of
            // its own structure (a wide floor is never joined to what stands on it), whichever is higher. Lowest
            // first, so a floor is set down before what stands on it. (Not on the plateau, where the structure
            // stands as designed and the lowest point near a wide one is out on the slope: the Fable reviews.)
            // (looked at anew only if something moved: else it's the same as before, and it's most of the work, 2.4.3)
            List<Cluster> again = moved + dropped + emptied > 0 ? Clusters(group) : clusters;
            again.Sort((a, b) => a.box.min.y.CompareTo(b.box.min.y));
            foreach (Cluster c in again)
            {
                bool off = c.r + Mathf.Min(Reach(c), 1.5f) > c.plateau - 0.3f;
                if (!off) continue;
                float support = c.ground;
                bool onPart = false;
                foreach (Cluster o in again)
                {
                    if (o == c) continue;
                    bool over = o.box.min.x < c.box.max.x && o.box.max.x > c.box.min.x && o.box.min.z < c.box.max.z && o.box.max.z > c.box.min.z;
                    if (!over || o.box.min.y >= c.box.min.y || o.box.max.y > c.box.min.y + 0.05f) continue;
                    if (o.box.max.y > support) { support = o.box.max.y; onPart = true; }
                }
                float gap = c.box.min.y - support;
                if (gap <= 0.05f) continue;
                float down = gap + (onPart ? 0f : 0.1f);
                Vector3 shift = rootT.TransformVector(new Vector3(0f, -down, 0f));
                foreach (Transform u in c.units) u.position += shift;
                c.box.center += new Vector3(0f, -down, 0f); // (what stands on it is measured against where it is now)
                closed++;
            }

            if (audit) AuditUnsupported(group, source);

            List<string> names = new List<string>();
            List<Vector3> was = new List<Vector3>(), now = new List<Vector3>();
            List<bool> gone = new List<bool>();
            for (int i = 0; i < views.Length; i++)
            {
                bool away = views[i] == null; // (left out, or emptied)
                Vector3 at = away ? Vector3.zero : group.transform.InverseTransformPoint(views[i].transform.position);
                if (!away && Vector3.Distance(at, viewWas[i]) < 0.05f) continue;
                names.Add(viewNames[i]);
                was.Add(viewWas[i]);
                now.Add(at);
                gone.Add(away);
            }
            if (moved + dropped + emptied + closed == 0) return;
            Plugin.Debug(locationName + ": " + source + ": " + moved + " clusters set down onto the ground (at most " + most.ToString("F1") +
                " m), " + closed + " gaps under things closed, " + dropped + " over the sea left out, " + emptied + " emptied; " +
                names.Count + " saved parts among them");
            if (audit) AuditStructure(source, Clusters(group), baseY, "after");
            if (names.Count == 0) return;
            StructureRepair repair = group.AddComponent<StructureRepair>();
            repair.names = names.ToArray();
            repair.was = was.ToArray();
            repair.now = now.ToArray();
            repair.gone = gone.ToArray();
        }

        // Every part on its own, not as part of a cluster (a check that doesn't lean on the clusters, the Fable
        // review of 2026-12-05): one whose bottom is more than 0.3 m over the ground under it, with no other part
        // under it either (a wall on a wall, a roof on its posts is fine), is named in the log. A big structure
        // of one piece reaching out over the slope would show here.
        static void AuditUnsupported(GameObject group, string source)
        {
            Transform rootT = root.transform;
            List<Transform> units = new List<Transform>();
            CollectUnits(group.transform, units);
            List<Bounds> boxes = new List<Bounds>();
            List<Transform> parts = new List<Transform>();
            foreach (Transform u in units)
            {
                Bounds b;
                if (!UnitBounds(u, rootT, out b)) continue;
                parts.Add(u);
                boxes.Add(b);
            }
            int hanging = 0;
            float most = 0f;
            for (int i = 0; i < parts.Count; i++)
            {
                Bounds b = boxes[i];
                float ground = GroundMin(b.center.x, b.center.z, Mathf.Min(1f, 0.3f * Mathf.Max(b.size.x, b.size.z)));
                float gap = b.min.y - ground;
                if (gap <= 0.3f) continue;
                bool held = false;
                for (int j = 0; j < parts.Count && !held; j++)
                {
                    if (j == i) continue;
                    Bounds o = boxes[j];
                    bool over = o.min.x < b.max.x && o.max.x > b.min.x && o.min.z < b.max.z && o.max.z > b.min.z;
                    held = over && o.max.y >= b.min.y - 0.3f && o.min.y < b.min.y;
                }
                if (held) continue;
                hanging++;
                most = Mathf.Max(most, gap);
                Plugin.Debug("    hanging: " + parts[i].name + " " + gap.ToString("F1") + " m over the ground, nothing under it, at " + b.center.ToString("F1"));
            }
            Plugin.Debug(locationName + ": " + source + ": " + parts.Count + " parts checked one by one, " + hanging + " hanging in the air (at most " + most.ToString("F1") + " m)");
        }

        // A cluster may be left out unless something in it decides the islet's random choices (taking it away
        // would change what every other optional part of the islet comes out as, in the worlds that have it).
        static bool Droppable(Cluster c)
        {
            foreach (Transform u in c.units)
                if (u.GetComponentInChildren<RandomSpawn>(true) != null || u.GetComponentInChildren<RandomObject>(true) != null) return false;
            return true;
        }

        // One that does decide (a RandomSpawn in it) may still be emptied: that thing stays, with nothing to see
        // or touch, so the choices come out the same. Not with a RandomObject: its choices are things to keep.
        static bool Emptiable(Cluster c)
        {
            foreach (Transform u in c.units)
                if (u.GetComponentInChildren<RandomObject>(true) != null) return false;
            return true;
        }

        static void Empty(Transform u)
        {
            List<Transform> keep = new List<Transform>();
            foreach (RandomSpawn s in u.GetComponentsInChildren<RandomSpawn>(true))
                for (Transform t = s.transform; t != null; t = t.parent)
                {
                    if (!keep.Contains(t)) keep.Add(t);
                    if (t == u) break;
                }
            if (keep.Count == 0) { Object.DestroyImmediate(u.gameObject); return; }
            foreach (Transform t in keep.ToArray())
            {
                List<Transform> children = new List<Transform>();
                foreach (Transform child in t) children.Add(child);
                foreach (Transform child in children) if (!keep.Contains(child)) Object.DestroyImmediate(child.gameObject);
            }
            foreach (Transform t in keep)
            {
                for (int pass = 0; pass < 4; pass++)
                {
                    int gone = 0;
                    Component[] comps = t.GetComponents<Component>();
                    for (int k = comps.Length - 1; k >= 0; k--) // (last first: a component goes before what it needs)
                    {
                        Component comp = comps[k];
                        if (comp == null || comp is Transform || comp is RandomSpawn) continue;
                        Object.DestroyImmediate(comp);
                        gone++;
                    }
                    if (gone == 0) break;
                }
            }
        }

        static float Reach(Cluster c)
        {
            return Mathf.Min(3f, 0.35f * Mathf.Max(c.box.size.x, c.box.size.z));
        }

        static List<Cluster> Clusters(GameObject group)
        {
            Transform rootT = root.transform;
            List<Transform> units = new List<Transform>();
            CollectUnits(group.transform, units);
            List<Bounds> boxes = new List<Bounds>();
            List<Transform> kept = new List<Transform>();
            foreach (Transform u in units)
            {
                Bounds b;
                if (!UnitBounds(u, rootT, out b)) continue;
                kept.Add(u);
                boxes.Add(b);
            }
            int n = kept.Count;
            int[] up = new int[n];
            for (int i = 0; i < n; i++) up[i] = i;
            for (int i = 0; i < n; i++)
            {
                if (Flat(boxes[i])) continue; // a floor or a decal would chain a whole ring together
                Bounds bi = boxes[i];
                bi.Expand(0.2f);
                for (int j = i + 1; j < n; j++)
                {
                    if (Flat(boxes[j]) || !bi.Intersects(boxes[j])) continue;
                    int a = Find(up, i), c = Find(up, j);
                    if (a != c) up[a] = c;
                }
            }
            Dictionary<int, Cluster> byRoot = new Dictionary<int, Cluster>();
            List<Cluster> result = new List<Cluster>();
            for (int i = 0; i < n; i++)
            {
                int k = Find(up, i);
                Cluster c;
                if (!byRoot.TryGetValue(k, out c)) { c = new Cluster(); c.box = boxes[i]; byRoot[k] = c; result.Add(c); }
                c.units.Add(kept[i]);
                c.box.Encapsulate(boxes[i]);
            }
            foreach (Cluster c in result)
            {
                float cx = c.box.center.x, cz = c.box.center.z;
                c.r = Mathf.Sqrt(cx * cx + cz * cz);
                float angle = TurnedAngle(cx, cz);
                c.plateau = Plateau(angle);
                c.shore = Shore(angle);
                c.ground = GroundMin(cx, cz, Reach(c));
                c.gap = c.box.min.y - c.ground;
                c.water = c.r > c.shore - 1f || Height(cx, cz) < 0.3f;
            }
            return result;
        }

        static void AuditStructure(string source, List<Cluster> clusters, float baseY, string when)
        {
            int offPlateau = 0, floating = 0, overWater = 0, sp = 0, wnt = 0, neither = 0;
            float most = 0f;
            List<string> details = new List<string>();
            foreach (Cluster c in clusters)
            {
                if (c.r + Mathf.Min(Reach(c), 1.5f) <= c.plateau - 0.3f) continue; // on the plateau, as designed
                offPlateau++;
                if (c.water) overWater++;
                if (c.gap > 0.5f) { floating++; most = Mathf.Max(most, c.gap); }
                string net = "";
                foreach (Transform u in c.units)
                    foreach (ZNetView view in u.GetComponentsInChildren<ZNetView>(true))
                    {
                        if (view.GetComponent<StaticPhysics>() != null) { sp++; net += " sp"; }
                        else if (view.GetComponent<WearNTear>() != null) { wnt++; net += " piece"; }
                        else { neither++; net += " NET"; }
                    }
                if (c.gap > 0.5f || c.water)
                    details.Add("    " + c.units[0].name + (c.units.Count > 1 ? " +" + (c.units.Count - 1) : "") +
                        ": " + c.r.ToString("F1") + " m out (plateau " + c.plateau.ToString("F1") + ", shore " + c.shore.ToString("F1") +
                        "), " + (c.gap >= 0f ? c.gap.ToString("F1") + " m over" : (-c.gap).ToString("F1") + " m in") + " the ground" +
                        (c.water ? ", over the sea" : "") + (net.Length > 0 ? ", saved:" + net : ""));
            }
            Plugin.Debug(locationName + ": " + source + " " + when + ": " + clusters.Count + " clusters, " + offPlateau + " off the plateau, " +
                floating + " more than 0.5 m in the air (at most " + most.ToString("F1") + " m), " + overWater + " over the sea; saved parts among them: " +
                sp + " that fall, " + wnt + " pieces, " + neither + " that stay (base " + baseY.ToString("F1") + ")");
            foreach (string line in details) Plugin.Debug(line);
        }

        static bool Flat(Bounds b)
        {
            return b.size.y < 0.6f && Mathf.Max(b.size.x, b.size.z) > 5f;
        }

        static int Find(int[] up, int i)
        {
            while (up[i] != i) { up[i] = up[up[i]]; i = up[i]; }
            return i;
        }

        // The things a structure is made of: each child, except a bare holder (nothing of its own to see or touch,
        // with children: a saved part somewhere under it, or wider than a house), which is opened instead.
        static void CollectUnits(Transform t, List<Transform> units)
        {
            foreach (Transform c in t)
            {
                if (Holder(c)) CollectUnits(c, units);
                else units.Add(c);
            }
        }

        static bool Holder(Transform c)
        {
            if (c.childCount == 0 || c.GetComponent<ZNetView>() != null) return false;
            if (c.GetComponent<MeshFilter>() != null || c.GetComponent<Collider>() != null || c.GetComponent<LODGroup>() != null) return false;
            // (a RandomObject's choices are kept whole. A RandomSpawn holder is opened: NorthMemorialPlace's
            // "Memorial (n)" holds a stone and its floors with a pickable 3 m under them, and judged by that, the
            // stone stood in the air uncounted, the Fable review of 2026-12-05. What's in it may be moved or left
            // out; the holder itself and its RandomSpawn stay, so the islet's random choices come out the same.)
            if (c.GetComponent<RandomObject>() != null) return false;
            if (c.GetComponentInChildren<ZNetView>(true) != null) return true;
            Bounds b;
            return UnitBounds(c, root.transform, out b) && Mathf.Max(b.size.x, b.size.z) > 6f;
        }

        // A thing's bounds in the islet's space, from its meshes, else its colliders; false if it has neither.
        static bool UnitBounds(Transform t, Transform space, out Bounds result)
        {
            bool any = false;
            result = new Bounds();
            foreach (MeshFilter f in t.GetComponentsInChildren<MeshFilter>(true))
            {
                if (f.sharedMesh == null) continue;
                Bounds mb = f.sharedMesh.bounds;
                Matrix4x4 to = space.worldToLocalMatrix * f.transform.localToWorldMatrix; // (once, not for each corner)
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 p = to.MultiplyPoint3x4(corner);
                    if (!any) { result = new Bounds(p, Vector3.zero); any = true; }
                    else result.Encapsulate(p);
                }
            }
            if (any) return true;
            foreach (Collider col in t.GetComponentsInChildren<Collider>(true))
            {
                if (col.isTrigger) continue;
                Vector3 p = space.InverseTransformPoint(col.transform.position);
                if (!any) { result = new Bounds(p, Vector3.one * 0.5f); any = true; }
                else result.Encapsulate(p);
            }
            return any;
        }

        // The direction (radians) of a point of a design being laid out, where the turn will put it (designTurn).
        static float TurnedAngle(float x, float z)
        {
            if (designTurn != 0f)
            {
                Vector3 p = Quaternion.Euler(0f, designTurn, 0f) * new Vector3(x, 0f, z);
                x = p.x;
                z = p.z;
            }
            return Mathf.Atan2(z, x);
        }
    }

    // On a vanilla structure set right on a small islet (SettleStructure): its saved parts where 2.3.0 put
    // them (was) and where they belong now (now, or gone), in the structure's own space. In a world made before,
    // the islet's saved parts are still where they were: as the islet loads, each one found there (or fallen
    // straight down from there) is moved, or taken away if it was out over the sea. Only by the part's owner
    // (nobody fights over it), never a player's own piece, and a part already right is left alone (a new world).
    class StructureRepair : MonoBehaviour
    {
        [SerializeField] internal string[] names;
        [SerializeField] internal Vector3[] was;
        [SerializeField] internal Vector3[] now;
        [SerializeField] internal bool[] gone;
        bool[] done;
        float until = -1f;

        void Start()
        {
            if (names == null || names.Length == 0) return;
            done = new bool[names.Length];
            InvokeRepeating("Look", 3f, 2f);
        }

        // (each saved part taken by one entry only: two of a kind stacked in one column must not be mixed up,
        // the Fable review of 2026-12-05)
        readonly HashSet<ZNetView> claimed = new HashSet<ZNetView>();

        // Another entry of the same kind, not handled yet, still has its part waiting at this spot (its old
        // place), or will put it here (its new one): not this entry's part.
        bool OthersSpot(int i, Vector3 p, bool newToo)
        {
            for (int j = 0; j < names.Length; j++)
            {
                if (j == i || done[j] || names[j] != names[i]) continue;
                if (Vector3.Distance(p, transform.TransformPoint(was[j])) < 0.15f) return true;
                if (newToo && !gone[j] && Vector3.Distance(p, transform.TransformPoint(now[j])) < 0.15f) return true;
            }
            return false;
        }

        // (a part moved here only, before this player owned it: written to the world once it does)
        ZNetView[] shown;

        void Look()
        {
            if (ZNetScene.instance == null) return;
            // (its 120 s from when someone is near: since 2.4.0 the islet loads from afar (IsletFar), its saved parts
            // still only close up; 2.3.2 had raised it from 30 s, a part's owner could load it later than that)
            if (!Player.IsPlayerInRange(transform.position, 100f)) return;
            if (until < 0f) until = Time.time + 120f;
            if (shown == null) shown = new ZNetView[names.Length];
            int left = 0;
            for (int i = 0; i < names.Length; i++)
            {
                if (done[i]) continue;
                Vector3 before = transform.TransformPoint(was[i]);
                Vector3 right = transform.TransformPoint(now[i]);
                if (shown[i] != null)
                {
                    if (!shown[i].IsValid()) { done[i] = true; continue; }
                    if (!shown[i].IsOwner()) { left++; continue; }
                    Save(i, shown[i], right);
                    continue;
                }
                ZNetView atOld = null, atNew = null, fallen = null;
                float fallenY = float.MinValue, oldOff = float.MaxValue;
                foreach (Collider c in Physics.OverlapCapsule(before + Vector3.down * 25f, before + Vector3.up * 0.5f, 0.6f))
                {
                    ZNetView view = c.GetComponentInParent<ZNetView>();
                    if (view == null || !view.IsValid() || claimed.Contains(view) || Utils.GetPrefabName(view.gameObject) != names[i]) continue;
                    Vector3 p = view.transform.position;
                    if (Utils.DistanceXZ(p, before) > 0.4f) continue;
                    Piece piece = view.GetComponent<Piece>();
                    if (piece != null && piece.GetCreator() != 0L) continue;
                    float off = Mathf.Abs(p.y - before.y);
                    if (off < 0.3f) { if (off < oldOff) { atOld = view; oldOff = off; } continue; } // (the nearest to its old place)
                    if (!gone[i] && Mathf.Abs(p.y - right.y) < 0.15f && !OthersSpot(i, p, false)) { atNew = view; continue; }
                    // (one that falls by itself may have dropped straight down from its old place: the nearest below)
                    if (view.GetComponent<StaticPhysics>() != null && p.y < before.y && p.y > fallenY && !OthersSpot(i, p, true)) { fallen = view; fallenY = p.y; }
                }
                // One at the old place that is another entry's part already where it belongs, while this entry's own
                // is already right too: leave them both (the Fable review).
                if (atOld != null && atNew != null && OthersSpot(i, atOld.transform.position, true)) atOld = null;
                if (atOld == null && atNew != null) { claimed.Add(atNew); done[i] = true; continue; } // already right
                ZNetView found = atOld != null ? atOld : fallen;
                if (found == null) { left++; continue; }
                claimed.Add(found);
                if (!gone[i] && Mathf.Abs(found.transform.position.y - right.y) < 0.05f) { done[i] = true; continue; } // already right
                if (!found.IsOwner())
                {
                    // Not this player's to save yet: shown where it belongs here at once, and written to the world
                    // when this player owns it (the game hands out owners a moment after a part loads).
                    if (!gone[i]) found.transform.position = new Vector3(found.transform.position.x, right.y, found.transform.position.z);
                    shown[i] = found;
                    left++;
                    continue;
                }
                Save(i, found, right);
            }
            if (left == 0 || Time.time > until)
            {
                CancelInvoke("Look");
                for (int i = 0; i < names.Length; i++)
                    if (!done[i] && shown[i] == null) Plugin.Debug(name + ": " + names[i] + " not found where 2.3.0 put it (" + transform.TransformPoint(was[i]).ToString("F1") + "): gone already");
            }
        }

        // (the owner: the part taken away, or set where it belongs, for everyone)
        void Save(int i, ZNetView found, Vector3 right)
        {
            done[i] = true;
            if (gone[i])
            {
                Plugin.Debug(name + ": " + names[i] + " out over the sea taken away");
                ZNetScene.instance.Destroy(found.gameObject);
                return;
            }
            Vector3 to = new Vector3(found.transform.position.x, right.y, found.transform.position.z);
            found.transform.position = to;
            found.GetZDO().SetPosition(to);
            Plugin.Debug(name + ": " + names[i] + " set down onto the ground at " + to.ToString("F1"));
        }
    }
}
