#if IOV_DEV
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace IslandsOfValheim
{
    // Development only (AutoTour's "templates"): every part of every place of ours as it's made at startup, with where it
    // is, how it's turned, its mesh and its components, written out; so a faster way of making them can be shown to make
    // the very same places (2.4.3's performance part).
    static class TemplatePrint
    {
        internal static int Write(string file)
        {
            int parts = 0;
            CultureInfo c = CultureInfo.InvariantCulture;
            using (StreamWriter w = new StreamWriter(file, false, new UTF8Encoding(false)))
                foreach (ZoneSystem.ZoneLocation l in ZoneSystem.instance.m_locations)
                {
                    if (l == null || l.m_prefabName == null || !l.m_prefabName.StartsWith("IoV")) continue;
                    l.m_prefab.Load();
                    GameObject root = l.m_prefab.Asset;
                    if (root == null) { w.WriteLine("# " + l.m_prefabName + " none"); continue; }
                    w.WriteLine("# " + l.m_prefabName + " quantity " + l.m_quantity + " exterior " + l.m_exteriorRadius + " interior " + l.m_interiorRadius + " far " + IsletFar.IsIslet(l.m_prefabName));
                    foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    {
                        Vector3 p = root.transform.InverseTransformPoint(t.position), s = t.lossyScale;
                        Quaternion q = Quaternion.Inverse(root.transform.rotation) * t.rotation;
                        if (q.w < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                        StringBuilder b = new StringBuilder(t.name).Append('|').Append(t.parent != null ? t.parent.name : "").Append('|').Append(t.gameObject.activeSelf ? 1 : 0).Append('|');
                        foreach (Component k in t.GetComponents<Component>()) b.Append(k != null ? k.GetType().Name : "null").Append(k is Renderer && !((Renderer)k).enabled ? "(off)," : ",");
                        MeshFilter f = t.GetComponent<MeshFilter>();
                        b.Append('|').Append(f != null && f.sharedMesh != null ? f.sharedMesh.name + " " + f.sharedMesh.vertexCount : "");
                        foreach (float v in new[] { p.x, p.y, p.z, q.x, q.y, q.z, q.w, s.x, s.y, s.z }) b.Append('|').Append(v.ToString("F4", c));
                        w.WriteLine(b.ToString());
                        parts++;
                    }
                }
            return parts;
        }
    }
}
#endif