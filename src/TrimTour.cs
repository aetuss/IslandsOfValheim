#if IOV_DEV
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using HarmonyLib;
using UnityEngine;

namespace IslandsOfValheim
{
    // Development only (AutoTour's "trim"): each place of ours copied as the game copies one already in the world, whole and
    // then trimmed (IsletTrim), a few seeds each: what shows must be the same part by part; how many parts and how long each
    // way; and the templates written out before and after, which must be the same too.
    static class TrimTour
    {
        // (All the whole copies first, then all the trimmed ones, or with "trim back" the other way round; the templates
        // written out after each. The game itself leaves some things of a template switched off once it has copied it, so they
        // are compared with one another, not with how they began.)
        internal static IEnumerator Run(string dir, System.Action<string> note, bool back)
        {
            System.Reflection.MethodInfo spawn = AccessTools.Method(typeof(ZoneSystem), "SpawnLocation");
            Vector3 at = Player.m_localPlayer.transform.position + new Vector3(0f, 2000f, 3000f);
            Dictionary<string, List<string>> first = new Dictionary<string, List<string>>();
            int bad = 0, copies = 0;
            for (int pass = 0; pass < 2; pass++)
            {
                bool trim = (pass == 1) != back;
                IsletTrim.Off = !trim;
                long parts = 0;
                double all = 0;
                foreach (ZoneSystem.ZoneLocation l in ZoneSystem.instance.m_locations)
                {
                    if (l == null || l.m_prefabName == null || !IsletFar.IsIslet(l.m_prefabName) || l.m_prefabName.StartsWith("IoVTest_")) continue;
                    double ms = 0;
                    int n = 0;
                    for (int seed = 1; seed <= 4; seed++)
                    {
                        System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
                        GameObject go = (GameObject)spawn.Invoke(ZoneSystem.instance, new object[] { l, seed * 7919, at, Quaternion.Euler(0f, seed * 40f, 0f), ZoneSystem.SpawnMode.Client, null, false });
                        ms += watch.Elapsed.TotalMilliseconds;
                        List<string> list = new List<string>();
                        foreach (Transform p in go.GetComponentsInChildren<Transform>(true))
                        {
                            n++;
                            if (p.gameObject.activeInHierarchy) list.Add(Line(p, go.transform));
                        }
                        if (trim && seed == 1) Outside(go, l.m_prefab.Asset, note);
                        Object.Destroy(go);
                        string key = l.m_prefabName + " seed " + seed;
                        List<string> other;
                        if (pass == 0) first[key] = list;
                        else if (first.TryGetValue(key, out other))
                        {
                            copies++;
                            int differ = other.Count == list.Count ? 0 : -1;
                            if (differ == 0) for (int i = 0; i < list.Count; i++) if (list[i] != other[i] && differ++ == 0) note("   " + other[i] + "\n   " + list[i]);
                            if (differ != 0) { bad++; note("DIFFERS " + key + ": " + other.Count + " / " + list.Count + " parts shown, " + differ + " not the same"); }
                        }
                        yield return null;
                        yield return null;
                    }
                    parts += n; all += ms;
                }
                note((trim ? "trimmed: " : "whole: ") + parts + " parts, " + all.ToString("F0") + " ms");
                TemplatePrint.Write(Path.Combine(dir, "pass" + pass + ".txt"));
            }
            IsletTrim.Off = false;
            int lines = 0, off = 0;
            using (StreamReader a = new StreamReader(Path.Combine(dir, "pass0.txt")), b = new StreamReader(Path.Combine(dir, "pass1.txt")))
            {
                string x, y;
                do { x = a.ReadLine(); y = b.ReadLine(); lines++; if (x != y && off++ < 5) note("template: " + x + "\n   now: " + y); } while (x != null || y != null);
            }
            File.Delete(Path.Combine(dir, "pass0.txt"));
            File.Delete(Path.Combine(dir, "pass1.txt"));
            note((bad == 0 ? "PASS" : "FAIL") + " what shows is the same in " + copies + " pairs of copies (" + bad + " differ)");
            note((off == 0 ? "PASS" : "FAIL") + " the templates are left the same and in the same order either way (" + off + " of " + lines + " lines differ)");
        }

        // What in a trimmed copy still points at a thing of the template (set aside when it was copied): it would be pointing
        // at a switched-off copy of its own otherwise. Each kind once.
        static readonly HashSet<string> told = new HashSet<string>();
        static void Outside(GameObject go, GameObject template, System.Action<string> note)
        {
            foreach (MonoBehaviour m in go.GetComponentsInChildren<MonoBehaviour>(false))
            {
                if (m == null || m is RandomSpawn || m is RandomObject) continue; // (asked only on the template)
                for (System.Type k = m.GetType(); k != null && k != typeof(MonoBehaviour); k = k.BaseType)
                    foreach (System.Reflection.FieldInfo f in k.GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly))
                    {
                        object v = f.GetValue(m);
                        IEnumerable many = v is Object ? new object[] { v } : v is string ? null : v as IEnumerable;
                        if (many == null) continue;
                        foreach (object o in many)
                        {
                            Component c = o as Component;
                            GameObject g = c != null ? c.gameObject : o as GameObject;
                            if (g == null || !g.transform.IsChildOf(template.transform)) continue;
                            string what = m.GetType().Name + "." + f.Name;
                            if (told.Add(what)) note("POINTS OUT " + what + " of " + m.name + " in " + template.name + " at " + g.name);
                            break;
                        }
                    }
            }
        }

        static string Line(Transform t, Transform root)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            Vector3 p = root.InverseTransformPoint(t.position), s = t.lossyScale;
            Quaternion q = Quaternion.Inverse(root.rotation) * t.rotation;
            if (q.w < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
            StringBuilder b = new StringBuilder(t.name).Append('|');
            foreach (Component k in t.GetComponents<Component>()) b.Append(k != null ? k.GetType().Name : "null").Append(',');
            foreach (float v in new[] { p.x, p.y, p.z, q.x, q.y, q.z, q.w, s.x, s.y, s.z }) b.Append('|').Append((Mathf.Round(v * 100f) / 100f + 0f).ToString("F2", c));
            return b.ToString();
        }
    }
}
#endif