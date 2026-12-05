using System.Collections.Generic;
using UnityEngine;

namespace IslandsOfValheim
{
    // How a vanilla structure sits on a small islet (2.3.0's check, the user's stones in the air on a Deep North
    // islet, 2026-12-05). The structure is put whole at the plateau's height (Vanilla); its own levelling, which
    // flattens the ground under it in the game's world, is left out, since our ground mesh takes none. A part
    // out past the plateau then stands at the plateau's height over the slope, the beach or the sea. This only
    // measures and writes to the log (DebugLog): what touches is taken together (a stone and its base, a house's
    // walls), and each such cluster is checked against the ground under it. Nothing is moved.
    static partial class IsletBuilder
    {
        static void AuditStructure(GameObject group, string source)
        {
            Transform rootT = root.transform;
            float baseY = rootT.InverseTransformPoint(group.transform.position).y;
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
            Dictionary<int, List<int>> clusters = new Dictionary<int, List<int>>();
            for (int i = 0; i < n; i++)
            {
                int k = Find(up, i);
                List<int> members;
                if (!clusters.TryGetValue(k, out members)) { members = new List<int>(); clusters[k] = members; }
                members.Add(i);
            }

            int offPlateau = 0, floating = 0, overWater = 0, wide = 0, sp = 0, wnt = 0, neither = 0;
            float most = 0f;
            List<string> details = new List<string>();
            foreach (List<int> members in clusters.Values)
            {
                Bounds all = boxes[members[0]];
                foreach (int m in members) all.Encapsulate(boxes[m]);
                float cx = all.center.x, cz = all.center.z;
                float r = Mathf.Sqrt(cx * cx + cz * cz);
                float rad = Mathf.Min(3f, 0.35f * Mathf.Max(all.size.x, all.size.z));
                float angle = TurnedAngle(cx, cz);
                float plateau = Plateau(angle), shore = Shore(angle);
                if (r + Mathf.Min(rad, 1.5f) <= plateau - 0.3f) continue; // on the plateau, as designed
                offPlateau++;
                float ground = GroundMin(cx, cz, rad);
                float gap = all.min.y - ground;
                bool water = r > shore - 1f || Height(cx, cz) < 0.3f;
                if (water) overWater++;
                if (gap > 0.5f) { floating++; most = Mathf.Max(most, gap); }
                float reach = 0f;
                for (int i = 0; i < 4; i++)
                {
                    float x = (i & 1) == 0 ? all.min.x : all.max.x, z = (i & 2) == 0 ? all.min.z : all.max.z;
                    reach = Mathf.Max(reach, Mathf.Sqrt(x * x + z * z));
                }
                if (reach > plateau + 2f && members.Count > 3) wide++;
                string net = "";
                foreach (int m in members)
                {
                    foreach (ZNetView view in kept[m].GetComponentsInChildren<ZNetView>(true))
                    {
                        if (view.GetComponent<StaticPhysics>() != null) { sp++; net += " sp"; }
                        else if (view.GetComponent<WearNTear>() != null) { wnt++; net += " piece"; }
                        else { neither++; net += " NET"; }
                    }
                }
                if (gap > 0.5f || water)
                    details.Add("    " + kept[members[0]].name + (members.Count > 1 ? " +" + (members.Count - 1) : "") +
                        ": " + r.ToString("F1") + " m out (plateau " + plateau.ToString("F1") + ", shore " + shore.ToString("F1") +
                        "), " + (gap >= 0f ? gap.ToString("F1") + " m over" : (-gap).ToString("F1") + " m in") + " the ground" +
                        (water ? ", over the sea" : "") + (net.Length > 0 ? ", saved:" + net : ""));
            }
            Plugin.Debug(locationName + ": " + source + " on the islet: " + clusters.Count + " clusters, " + offPlateau + " off the plateau, " +
                floating + " more than 0.5 m in the air (at most " + most.ToString("F1") + " m), " + overWater + " over the sea, " +
                wide + " big ones reaching 2 m past the plateau; saved parts among them: " + sp + " that fall, " + wnt + " pieces, " +
                neither + " that stay (base " + baseY.ToString("F1") + ")");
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
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 p = space.InverseTransformPoint(f.transform.TransformPoint(corner));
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
}
