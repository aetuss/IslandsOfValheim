using System.Globalization;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;

namespace IslandsOfValheim
{
    // The tier distances are set for vanilla's 10 km world radius. Expand World Size (and Expand World Data
    // when it's installed) already multiply every location's min/max distance by radius / 10000 when a world
    // loads, ours included, so the islets are placed in the right rings without our help: scaling them here
    // too would do it twice. Only the mod's own distance checks (which tier a spot belongs to) use this.
    static class WorldSize
    {
        const float VanillaRadius = 10000f;
        const string ExpandWorldSize = "expand_world_size";

        // How much bigger (or smaller) than vanilla this world is. Read each time: the server can change it.
        internal static float Scale
        {
            get { return Radius / VanillaRadius; }
        }

        internal static float Radius
        {
            get
            {
                PluginInfo info;
                if (!Chainloader.PluginInfos.TryGetValue(ExpandWorldSize, out info) || info.Instance == null) return VanillaRadius;
                ConfigDefinition key = new ConfigDefinition("1. General", "World radius");
                ConfigEntryBase entry = null;
                if (info.Instance.Config.ContainsKey(key)) entry = info.Instance.Config[key];
                else
                {
                    // (2.3.2: its section renamed in some version: the same setting under any section)
                    foreach (ConfigDefinition other in info.Instance.Config.Keys)
                        if (other.Key == "World radius") { entry = info.Instance.Config[other]; break; }
                }
                if (entry == null || entry.BoxedValue == null) return VanillaRadius;
                float radius;
                // (2.3.2: a number read as the number itself, not as text: in Turkish, say, 12500.5 reads "12500,5",
                // which didn't parse; text only as plain invariant text; and nothing out of all reason)
                object value = entry.BoxedValue;
                if (value is string) { if (!float.TryParse((string)value, NumberStyles.Float, CultureInfo.InvariantCulture, out radius)) return VanillaRadius; }
                else
                {
                    try { radius = System.Convert.ToSingle(value, CultureInfo.InvariantCulture); }
                    catch (System.Exception) { return VanillaRadius; }
                }
                return radius >= 1000f && radius <= 100000f ? radius : VanillaRadius;
            }
        }
    }
}
