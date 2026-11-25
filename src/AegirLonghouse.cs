using System.Collections.Generic;
using UnityEngine;

namespace IslandsOfValheim
{
    // Ægir's hall's shared bits: its floor's height (the plinth's top, set by StaveHall) and the sea's darkening of
    // what's long under it. (2.1.59-61's hall roofed with keel-up longships over stone walls, and the twin-ship trial,
    // were here, unused since the stave hall of 2.1.62: taken out before 2.2.0.)
    static partial class IsletBuilder
    {
        internal static float LongFloor; // the floor's top (the stone pad's)

        // (one darkened copy of each of the game's materials, per shade: a property block wouldn't last, the hall
        // being copied from its prefab)
        static readonly Dictionary<string, Material> soaked = new Dictionary<string, Material>();

        // Darkened as things long under the sea (the colour setting of the game's own shader on it, if it has one).
        static void Soaked(GameObject go, Color shade)
        {
            if (go == null) return;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material m = mats[i];
                    if (m == null || !m.HasProperty("_Color")) continue;
                    string key = m.GetInstanceID() + ":" + shade;
                    Material dark;
                    if (!soaked.TryGetValue(key, out dark) || dark == null)
                    {
                        dark = new Material(m) { name = m.name + " (soaked)" };
                        dark.color = m.color * shade;
                        soaked[key] = dark;
                    }
                    mats[i] = dark;
                    changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }
    }
}
