#if IOV_DEV
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using HarmonyLib;
using UnityEngine;

namespace IslandsOfValheim
{
    // Development only (3.0.0's step 0, the user's ask of 2026-12-18: an easier process, never at the cost of
    // quality). The drafts read from a folder on disk instead of the dll, so a design changes with a restart and no
    // build; and a design laid out in the game (with Infinity Hammer) written to a draft by iov_capture.
    // The folder: the first line of BepInEx/config/IoV_drafts.txt (the worktree's drafts folder), else
    // BepInEx/config/IoV_drafts. Release builds never read or write it.
    static class DevDrafts
    {
        internal static string Folder
        {
            get
            {
                string pointer = Path.Combine(BepInEx.Paths.ConfigPath, "IoV_drafts.txt");
                if (File.Exists(pointer))
                {
                    foreach (string line in File.ReadAllLines(pointer))
                        if (line.Trim() != "" && Directory.Exists(line.Trim())) return line.Trim();
                }
                return Path.Combine(BepInEx.Paths.ConfigPath, "IoV_drafts");
            }
        }

        // The draft's file on disk, or null (then the embedded one).
        internal static string FileOf(string id)
        {
            string f = Path.Combine(Folder, id + ".json");
            return File.Exists(f) ? f : null;
        }

        // The tour's test of the capture ("capture <location> <name>"): the test location placed near, the character
        // stood on it, the islet loaded, then captured as a player would type it.
        internal static System.Collections.IEnumerator CaptureTour(System.Action<string> note, string only)
        {
            string[] w = only.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            string location = w.Length > 1 ? w[1] : "IoVTest_Small_Meadows_1", name = w.Length > 2 ? w[2] : "capture_test";
            float turn = 0f;
            if (w.Length > 3) float.TryParse(w[3], NumberStyles.Float, CultureInfo.InvariantCulture, out turn);
            Player me = Player.m_localPlayer;
            if (me == null) { note("no player"); yield break; }
            Vector3 spot;
            string problem;
            if (!TerrainIsletTest.Place(location, 50f, 300f, turn, out spot, out problem)) { note("not placed: " + problem); yield break; }
            note(location + " at " + spot.ToString("F0") + "; drafts from " + Folder);
            me.SetGodMode(true);
            me.TeleportTo(spot + Vector3.up * 40f, me.transform.rotation, true);
            float by = Time.realtimeSinceStartup + 90f;
            LocationProxy found = null;
            while (found == null && Time.realtimeSinceStartup < by)
            {
                yield return new WaitForSecondsRealtime(1f);
                foreach (LocationProxy p in Object.FindObjectsByType<LocationProxy>(FindObjectsSortMode.None))
                    if (Utils.DistanceXZ(p.transform.position, spot) < 1f) found = p;
            }
            if (found == null) { note("the islet didn't load"); yield break; }
            yield return new WaitForSecondsRealtime(8f); // (its networked things spawned)
            me.TeleportTo(spot + Vector3.up * 6f, me.transform.rotation, true);
            yield return new WaitForSecondsRealtime(6f);
            Capture(name, 40f, false, Console.instance);
            note("captured into " + Path.Combine(Folder, name + ".json"));
        }

        // The tour's test of iov_reload and the core ("reloadtest"): the isle placed from its draft on disk (written
        // before the game started), captured; its draft changed and reloaded in place, captured again (no thing twice,
        // the change there); then a dig tried in its core and outside it.
        internal static System.Collections.IEnumerator ReloadTour(System.Action<string> note)
        {
            Player me = Player.m_localPlayer;
            if (me == null) { note("no player"); yield break; }
            Vector3 spot;
            string problem;
            if (!TerrainIsletTest.Place("IoV_Isle_Meadows_1", 50f, 300f, 23f, out spot, out problem)) { note("not placed: " + problem); yield break; }
            me.SetGodMode(true);
            me.TeleportTo(spot + Vector3.up * 40f, me.transform.rotation, true);
            IsleBuilder builder = null;
            float by = Time.realtimeSinceStartup + 90f;
            while (builder == null && Time.realtimeSinceStartup < by)
            {
                yield return new WaitForSecondsRealtime(1f);
                foreach (IsleBuilder b in Object.FindObjectsByType<IsleBuilder>(FindObjectsSortMode.None))
                    if (Utils.DistanceXZ(b.transform.position, spot) < 1f) builder = b;
            }
            if (builder == null) { note("the isle didn't load"); yield break; }
            me.TeleportTo(spot + Vector3.up * 8f, me.transform.rotation, true);
            yield return new WaitForSecondsRealtime(8f);
            note("v1: " + builder.Built.Count + " static things built, " + (builder.design != null ? builder.design.Cores.Count : 0) + " cores");
            Capture("rt_v1", 40f, false, Console.instance);
            // the draft changed: a tree moved, the branch gone
            string file = Path.Combine(Folder, "Isle_Meadows_1.json");
            string text = File.ReadAllText(file);
            text = text.Replace("\"x\": 4, \"y\": 0, \"z\": 3,", "\"x\": 6, \"y\": 0, \"z\": 7,");
            List<string> keep = new List<string>();
            foreach (string line in text.Split('\n')) if (!line.Contains("Pickable_Branch")) keep.Add(line);
            File.WriteAllText(file, string.Join("\n", keep.ToArray()), new UTF8Encoding(false));
            Reload(Console.instance);
            yield return new WaitForSecondsRealtime(5f);
            note("v2: " + builder.Built.Count + " static things built");
            Capture("rt_v2", 40f, false, Console.instance);
            // a dig in the core and one outside it
            GameObject digg = ZNetScene.instance.GetPrefab("digg_v2");
            Vector3 core = spot + builder.transform.rotation * new Vector3(-2f, 0f, -4f);
            core.y = spot.y + 3f;
            Vector3 outside = spot + builder.transform.rotation * new Vector3(14f, 0f, 8f);
            outside.y = spot.y + 1f;
            GameObject inCore = Attack.SpawnOnHitTerrain(core, digg, me, 0f, null, null, false);
            GameObject outCore = Attack.SpawnOnHitTerrain(outside, digg, me, 0f, null, null, false);
            note("dig in the core: " + (inCore == null ? "refused - OK" : "DUG") + "; dig outside it: " + (outCore != null ? "dug - OK" : "refused"));
            yield return new WaitForSecondsRealtime(2f);
        }

        // The nearest isle (3.0.0's) rebuilt from its draft as it is on disk now: its networked things (marked with its
        // place) destroyed and made again as the server would, its builder's static things rebuilt.
        internal static void Reload(Terminal context)
        {
            Player me = Player.m_localPlayer;
            if (me == null || ZNetScene.instance == null) { context.AddString("no player"); return; }
            LocationProxy nearest = null;
            IsleBuilder builder = null;
            float best = 150f;
            foreach (IsleBuilder b in Object.FindObjectsByType<IsleBuilder>(FindObjectsSortMode.None))
            {
                float d = Utils.DistanceXZ(b.transform.position, me.transform.position);
                if (d < best) { best = d; builder = b; nearest = b.GetComponentInParent<LocationProxy>(); }
            }
            if (builder == null || nearest == null || builder.design == null) { context.AddString("no isle within 150 m"); return; }
            IsleDesign design = builder.design;
            IsletBuilder.ReadIsleDraft(design);
            Vector3 pos = nearest.transform.position;
            Quaternion rot = nearest.transform.rotation;
            ZNetView proxyView = nearest.GetComponent<ZNetView>();
            int seed = proxyView != null && proxyView.GetZDO() != null ? proxyView.GetZDO().GetInt(ZDOVars.s_seed, 0) : 0;
            int place = IsleWork.Place(pos), gone = 0;
            foreach (ZNetView view in Object.FindObjectsByType<ZNetView>(FindObjectsSortMode.None))
            {
                ZDO zdo = view != null ? view.GetZDO() : null;
                if (zdo == null || zdo.GetInt(IsleWork.Key, 0) != place) continue;
                view.ClaimOwnership();
                ZNetScene.instance.Destroy(view.gameObject);
                gone++;
            }
            int made = IsleWork.MakeNetworked(design, seed, pos, rot, false, null, false);
            builder.Rebuild();
            context.AddString("Reloaded " + design.Name + ": " + gone + " networked things removed, " + made + " made; " + design.Static.Count + " static ones rebuilding; " + design.Cores.Count + " cores");
            Plugin.Log.LogInfo("iov_reload " + design.Name + ": " + gone + " removed, " + made + " made, " + design.Static.Count + " static");
        }

        static string N(float v) { return (Mathf.Abs(v) < 0.0005f ? 0f : v).ToString("0.###", CultureInfo.InvariantCulture); }

        // Everything networked within the radius of the islet you stand on (or of you, if none), as a draft: its place
        // and turn in the islet's own space, its height above the ground under it. Creatures, players, dropped items,
        // ships and the islet's own proxy are left out; "mine" keeps only what a player built (Infinity Hammer sets the
        // creator unless its "No creator" is on).
        internal static void Capture(string name, float radius, bool mineOnly, Terminal context)
        {
            Player me = Player.m_localPlayer;
            if (me == null || ZNetScene.instance == null || ZoneSystem.instance == null) { context.AddString("no player"); return; }
            Vector3 centre = me.transform.position;
            Quaternion turn = Quaternion.identity;
            string islet = "(none: around you)";
            float best = 80f;
            foreach (ZoneSystem.LocationInstance i in ZoneSystem.instance.GetLocationList())
            {
                if (i.m_location == null || !i.m_location.m_prefabName.StartsWith("IoV")) continue;
                float d = Utils.DistanceXZ(i.m_position, me.transform.position);
                if (d < best) { best = d; centre = i.m_position; islet = i.m_location.m_prefabName; }
            }
            foreach (LocationProxy proxy in Object.FindObjectsByType<LocationProxy>(FindObjectsSortMode.None))
                if (Utils.DistanceXZ(proxy.transform.position, centre) < 1f) { turn = proxy.transform.rotation; break; }
            Quaternion back = Quaternion.Inverse(turn);
            int ground = LayerMask.GetMask("terrain", "static_solid");
            List<string> lines = new List<string>();
            int left = 0;
            foreach (ZNetView view in Object.FindObjectsByType<ZNetView>(FindObjectsSortMode.None))
            {
                if (view == null || !view.IsValid()) continue;
                GameObject go = view.gameObject;
                Vector3 p = go.transform.position;
                if (Utils.DistanceXZ(p, centre) > radius) continue;
                if (go.GetComponent<Character>() != null || go.GetComponent<ItemDrop>() != null || go.GetComponent<Ship>() != null || go.GetComponent<LocationProxy>() != null) { left++; continue; }
                // (and what only passes: a sound, a spark, a bird, anything that destroys itself; the first try caught a
                // fight's 34 hit sounds and sparks)
                string pn = Utils.GetPrefabName(go).ToLowerInvariant();
                if (pn.StartsWith("_") || pn.StartsWith("sfx_") || pn.StartsWith("vfx_") || pn.StartsWith("fx_") || go.GetComponent<TimedDestruction>() != null || go.GetComponent<RandomFlyingBird>() != null || go.GetComponent<ZSFX>() != null) { left++; continue; }
                if (mineOnly)
                {
                    Piece piece = go.GetComponent<Piece>();
                    if (piece == null || piece.GetCreator() == 0L) { left++; continue; }
                }
                string prefab = Utils.GetPrefabName(go);
                // the ground under it: the highest hit that is ground (the game's terrain or our islet's mesh), not a piece
                float groundY = centre.y;
                foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(p.x, p.y + 200f, p.z), Vector3.down, 600f, ground, QueryTriggerInteraction.Ignore))
                {
                    bool isGround = hit.collider.GetComponentInParent<Heightmap>() != null || hit.collider.name.StartsWith("IoV_Ground") || hit.collider.name.StartsWith("IoV_BakedGround");
                    if (isGround && (groundY == centre.y || hit.point.y > groundY)) groundY = hit.point.y;
                }
                Vector3 local = back * (p - centre);
                Quaternion rot = back * go.transform.rotation;
                Vector3 s = go.transform.localScale;
                string kind = go.GetComponent<Pickable>() != null ? "pickable" : "prop";
                StringBuilder b = new StringBuilder();
                b.Append("    {\"kind\": \"").Append(kind).Append("\", \"prefab\": \"").Append(prefab).Append("\", \"x\": ").Append(N(local.x)).Append(", \"y\": 0, \"z\": ").Append(N(local.z));
                b.Append(", \"yaw\": ").Append(N(rot.eulerAngles.y)).Append(", \"qx\": ").Append(N(rot.x)).Append(", \"qy\": ").Append(N(rot.y)).Append(", \"qz\": ").Append(N(rot.z)).Append(", \"qw\": ").Append(N(rot.w));
                b.Append(", \"aboveGround\": ").Append(N(p.y - groundY));
                if ((s - Vector3.one).sqrMagnitude > 1e-6f) b.Append(", \"sx\": ").Append(N(s.x)).Append(", \"sy\": ").Append(N(s.y)).Append(", \"sz\": ").Append(N(s.z));
                b.Append("}");
                lines.Add(b.ToString());
            }
            lines.Sort(System.StringComparer.Ordinal); // (the same layout writes the same file: diffs show what changed)
            StringBuilder file = new StringBuilder();
            file.Append("{\n  \"name\": \"").Append(name).Append("\",\n  \"islet\": \"").Append(name).Append("\",\n  \"rev\": 1,\n  \"tool\": \"iov_capture\",\n");
            file.Append("  \"captured\": \"").Append(islet).Append(" r ").Append(N(radius)).Append(mineOnly ? " mine" : " all").Append("\",\n");
            file.Append("  \"count\": ").Append(lines.Count).Append(",\n  \"objects\": [\n");
            for (int i = 0; i < lines.Count; i++) file.Append(lines[i]).Append(i < lines.Count - 1 ? ",\n" : "\n");
            file.Append("  ]\n}\n");
            Directory.CreateDirectory(Folder);
            string to = Path.Combine(Folder, name + ".json");
            File.WriteAllText(to, file.ToString(), new UTF8Encoding(false));
            context.AddString("Captured " + lines.Count + " objects (" + left + " left out) around " + islet + " into " + to);
            Plugin.Log.LogInfo("iov_capture: " + lines.Count + " objects around " + islet + " (r " + N(radius) + (mineOnly ? ", mine" : "") + ") into " + to);
        }
    }

    [HarmonyPatch(typeof(Terminal), "InitTerminal")]
    static class DevDraftCommands
    {
        static void Postfix()
        {
            new Terminal.ConsoleCommand("iov_capture",
                "<name> [radius 40] [mine] - IslandsOfValheim (development): write what stands on the islet you're on (in its own space) to a draft on disk; mine: only what a player built",
                args =>
                {
                    if (args.Length < 2) { args.Context.AddString("iov_capture <name> [radius] [mine]"); return; }
                    float r = 40f;
                    if (args.Length > 2) float.TryParse(args[2], NumberStyles.Float, CultureInfo.InvariantCulture, out r);
                    bool mine = args.Length > 3 && args[3].ToLowerInvariant() == "mine";
                    DevDrafts.Capture(args[1], Mathf.Clamp(r, 2f, 300f), mine, args.Context);
                }, true);

            new Terminal.ConsoleCommand("iov_reload",
                "- IslandsOfValheim (development, test worlds only): the nearest isle built again from its draft on disk, in place: its networked things removed and made again, its static ones rebuilt (its ground needs a restart)",
                args => DevDrafts.Reload(args.Context), true);

            new Terminal.ConsoleCommand("iov_drafts",
                "- IslandsOfValheim (development): where the drafts are read from and written to",
                args => args.Context.AddString("Drafts folder: " + DevDrafts.Folder + " (set by the first line of BepInEx/config/IoV_drafts.txt)"), true);
        }
    }
}
#endif
