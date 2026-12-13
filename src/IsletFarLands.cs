using System;
using System.Collections;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;
using UnityEngine;

namespace IslandsOfValheim
{
    // Our islets in FarLands' far land (2.4.0). FarLands (ru.ivest.farlands) draws the land past the loaded zones from
    // the world generator, which knows nothing of our islets (open sea there), and the trees already standing on them
    // from the world's saved objects: so from a few hundred metres to its forest's reach the trees stood on the sea
    // (the user saw it in a streamer's game, 2026-12-14, who plays with FarLands; IsletFar fixed it only out to where
    // the game itself loads). FarLands has an API for this (its API.txt): a mod tells it how many metres its change
    // adds to the land at a point. Each islet's ground is given to it: our ground mesh, or the large islets' raised
    // terrain (BakedGround), as heights over the sea.
    //
    // Only islets this game knows to be built (their proxies in the world's objects) are given, as FarLands only
    // draws trees that are there. On a server's client, the islets it has come near this session. All of FarLands is
    // reached by reflection: without it nothing of this runs.
    static class IsletFarLands
    {
        const string Guid = "ru.ivest.farlands";
        const uint Version = 1; // (in every print: up it when what's given changes)
        const float Cell = 3f;  // metres between the heights kept of each islet
        const float Coarsest = 48f; // FarLands' samples further apart than this miss an islet anyway

        static Type land;
        static object handle;
        static bool tried;

        // What FarLands' builder threads read: replaced whole, never changed once given.
        sealed class Placed
        {
            internal int id;
            internal float minX, minZ, maxX, maxZ;
            internal int nx, nz;
            internal float[] delta; // metres to raise the far land, on a world-aligned grid of Cell
        }

        sealed class Snapshot
        {
            internal readonly Placed[] all;
            internal readonly Dictionary<long, List<Placed>> byZone = new Dictionary<long, List<Placed>>();
            internal Snapshot(List<Placed> list)
            {
                all = list.ToArray();
                foreach (Placed p in all)
                    for (int zx = Zone(p.minX); zx <= Zone(p.maxX); zx++)
                        for (int zz = Zone(p.minZ); zz <= Zone(p.maxZ); zz++)
                        {
                            long key = Key(zx, zz);
                            List<Placed> l; if (!byZone.TryGetValue(key, out l)) byZone[key] = l = new List<Placed>();
                            l.Add(p);
                        }
            }
        }

        static volatile Snapshot now = new Snapshot(new List<Placed>());

        static int Zone(float v) { return Mathf.FloorToInt((v + 32f) / 64f); }
        static long Key(int x, int z) { return ((long)x << 32) ^ (uint)z; }

        // ---- FarLands' delegates (any thread: only the snapshot is read) ----

        // The setting (F1), each player's own: off, our islets aren't given to FarLands (its far land as it makes it).
        static BepInEx.Configuration.ConfigEntry<bool> setting;
        static volatile bool on = true; // (what the builder threads read)

        static void Bind()
        {
            if (setting != null || Plugin.Instance == null) return;
            setting = Plugin.Instance.Config.Bind("4 - Other mods", "FarLandsIslets", true,
                "With FarLands: our islets' ground is shown in its far land too, so their trees don't stand on the open sea from afar. Off: FarLands draws the sea there. Your own setting.");
            on = setting.Value;
            setting.SettingChanged += (s, e) =>
            {
                on = setting.Value;
                foreach (Placed p in now.all) ZoneChanged(p); // (its far land over them built again)
            };
        }

        [HarmonyPatch(typeof(FejdStartup), "Awake")]
        static class MenuPatch
        {
            static void Postfix() { Bind(); }
        }

        static float Delta(float x, float z, float spacing)
        {
            if (spacing > Coarsest || !on) return 0f;
            Snapshot s = now;
            List<Placed> list; if (!s.byZone.TryGetValue(Key(Zone(x), Zone(z)), out list)) return 0f;
            float best = 0f;
            foreach (Placed p in list)
            {
                if (x < p.minX || x > p.maxX || z < p.minZ || z > p.maxZ) continue;
                float gx = (x - p.minX) / Cell, gz = (z - p.minZ) / Cell;
                int x0 = Mathf.Clamp((int)gx, 0, p.nx - 2), z0 = Mathf.Clamp((int)gz, 0, p.nz - 2);
                float tx = Mathf.Clamp01(gx - x0), tz = Mathf.Clamp01(gz - z0);
                float a = p.delta[z0 * p.nx + x0], b = p.delta[z0 * p.nx + x0 + 1];
                float c = p.delta[(z0 + 1) * p.nx + x0], d = p.delta[(z0 + 1) * p.nx + x0 + 1];
                float v = (a + (b - a) * tx) + ((c + (d - c) * tx) - (a + (b - a) * tx)) * tz;
                if (v > best) best = v;
            }
            return best;
        }

        static uint Print(float minX, float minZ, float maxX, float maxZ, float spacing)
        {
            if (spacing > Coarsest || !on) return 0u;
            Snapshot s = now;
            uint h = 2166136261u;
            bool any = false;
            foreach (Placed p in s.all)
            {
                if (p.maxX < minX || p.minX > maxX || p.maxZ < minZ || p.minZ > maxZ) continue;
                h = (h ^ (uint)p.id) * 16777619u;
                any = true;
            }
            if (!any) return 0u;
            h ^= Version * 2654435761u;
            return h == 0u ? 1u : h;
        }

        // ---- reaching FarLands ----

        static bool Reach()
        {
            if (handle != null) return true;
            if (tried) return false;
            tried = true;
            PluginInfo info; if (!Chainloader.PluginInfos.TryGetValue(Guid, out info) || info.Instance == null) return false;
            try
            {
                land = info.Instance.GetType().Assembly.GetType("FarLands.FarLandsLand");
                System.Reflection.FieldInfo apiField = land != null ? land.GetField("ApiVersion") : null; object api = apiField != null ? apiField.GetValue(null) : null;
                if (!(api is int) || (int)api != 1)
                {
                    Plugin.Log.LogWarning("FarLands has another API (" + api + "): our islets aren't shown in its far land.");
                    return false;
                }
                handle = land.GetMethod("Add").Invoke(null, new object[]
                {
                    "IslandsOfValheim",
                    (Func<float, float, float, float>)Delta,
                    null,
                    (Func<float, float, float, float, float, uint>)Print,
                    null,
                });
                Plugin.Log.LogInfo("FarLands found: our islets' ground goes into its far land");
                return true;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("FarLands couldn't be reached: " + e.Message);
                return false;
            }
        }

        static void ZoneChanged(Placed p)
        {
            System.Reflection.MethodInfo m = land != null ? land.GetMethod("ZoneChanged") : null;
            if (m == null) return;
            for (int zx = Zone(p.minX); zx <= Zone(p.maxX); zx++)
                for (int zz = Zone(p.minZ); zz <= Zone(p.maxZ); zz++)
                    m.Invoke(null, new object[] { zx, zz });
        }

        // ---- the islets: learned on the main thread, a few at a time ----

        sealed class Kind
        {
            internal float minX, minZ, step;
            internal int nx, nz;
            internal float[] h; // local height over the location's origin (the sea), NaN off the islet
            internal float reach;
        }

        static readonly Dictionary<int, Kind> kinds = new Dictionary<int, Kind>();
        static readonly HashSet<long> known = new HashSet<long>();
        static readonly List<Placed> given = new List<Placed>();
        static System.Reflection.MethodInfo findObjects;

        [HarmonyPatch(typeof(ZoneSystem), "Start")]
        static class StartPatch
        {
            static void Postfix(ZoneSystem __instance)
            {
                Bind();
                Register(); // (on a server too: it tells its players where the built islets are)
                if (!Reach()) return;
                __instance.StartCoroutine(Watch());
            }
        }

        [HarmonyPatch(typeof(ZoneSystem), "OnDestroy")]
        static class EndPatch
        {
            static void Postfix()
            {
                known.Clear();
                given.Clear();
                told.Clear();
                asked.Clear();
                askAt = 0f;
                now = new Snapshot(new List<Placed>());
            }
        }

        // ---- a server's players: the server tells them where its built islets are (2.4.0: the streamer plays on a
        // rented server; his game knew only the islets he had come near that session, while FarLands kept the trees
        // of every islet he'd ever seen) ----

        const string AskRpc = "IoV_FarIsletsAsk", ListRpc = "IoV_FarIslets";
        struct Told { internal int hash; internal Vector3 at; internal Quaternion turn; }
        static readonly List<Told> told = new List<Told>();
        static readonly Dictionary<long, float> asked = new Dictionary<long, float>();
        static float askAt;

        static void Register()
        {
            if (ZRoutedRpc.instance == null) return;
            try
            {
                ZRoutedRpc.instance.Register(AskRpc, new Action<long>(RPC_Ask));
                ZRoutedRpc.instance.Register<ZPackage>(ListRpc, new Action<long, ZPackage>(RPC_List));
            }
            catch (Exception e) { Plugin.Debug("FarLands islets' messages: " + e.Message); }
        }

        // (the server: every islet built in its world, a player's ask at most once a minute)
        static void RPC_Ask(long sender)
        {
            if (ZNet.instance == null || !ZNet.instance.IsServer() || ZoneSystem.instance == null) return;
            float last;
            if (asked.TryGetValue(sender, out last) && Time.time - last < 60f) return;
            asked[sender] = Time.time;
            List<ZDO> found = new List<ZDO>();
            HashSet<int> visited = new HashSet<int>();
            List<Told> list = new List<Told>();
            foreach (ZoneSystem.LocationInstance i in ZoneSystem.instance.GetLocationList())
            {
                if (!i.m_placed || i.m_location == null) continue;
                int hash = i.m_location.m_prefabName.GetStableHashCode();
                if (!IsletFar.IsIsletHash(hash)) continue;
                ZDO proxy = ProxyAt(i.m_position, hash, found, visited);
                if (proxy != null) list.Add(new Told { hash = hash, at = proxy.GetPosition(), turn = proxy.GetRotation() });
            }
            ZPackage pkg = new ZPackage();
            pkg.Write(list.Count);
            foreach (Told x in list) { pkg.Write(x.hash); pkg.Write(x.at); pkg.Write(x.turn); }
            ZRoutedRpc.instance.InvokeRoutedRPC(sender, ListRpc, pkg);
        }

        static void RPC_List(long sender, ZPackage pkg)
        {
            if (ZNet.instance == null || ZNet.instance.IsServer()) return;
            int n = pkg.ReadInt();
            for (int i = 0; i < n; i++)
            {
                Told x = new Told { hash = pkg.ReadInt(), at = pkg.ReadVector3(), turn = pkg.ReadQuaternion() };
                if (!known.Contains(Spot(x.at))) told.Add(x);
            }
            Plugin.Debug("FarLands: the server told of " + n + " built islets");
        }

        static IEnumerator Watch()
        {
            List<ZDO> found = new List<ZDO>();
            HashSet<int> visited = new HashSet<int>();
            while (ZoneSystem.instance != null)
            {
                yield return new WaitForSeconds(5f);
                Player player = Player.m_localPlayer;
                if (player == null || WorldGenerator.instance == null) continue;
                Vector3 me = player.transform.position;
                List<Placed> added = new List<Placed>();
                // the proxies loaded now (a server's client learns its islets so)
                foreach (LocationProxy proxy in UnityEngine.Object.FindObjectsOfType<LocationProxy>())
                {
                    ZNetView view = proxy.GetComponent<ZNetView>();
                    ZDO zdo = view != null && view.IsValid() ? view.GetZDO() : null;
                    if (zdo == null) continue;
                    int hash = zdo.GetInt(ZDOVars.s_location, 0);
                    if (!IsletFar.IsIsletHash(hash)) continue;
                    Placed p = Learn(hash, proxy.transform.position, proxy.transform.rotation);
                    if (p != null) { added.Add(p); yield return null; }
                }
                // on a server's player: ask it where its islets are (now and then: more get built as people sail),
                // and take in those it told of, the nearest first
                if (ZNet.instance != null && !ZNet.instance.IsServer() && ZRoutedRpc.instance != null && Time.time >= askAt)
                {
                    askAt = Time.time + 300f;
                    ZRoutedRpc.instance.InvokeRoutedRPC(SeaChart.ServerPeer(), AskRpc);
                }
                if (told.Count > 0)
                {
                    told.Sort((a, b) => Utils.DistanceXZ(a.at, me).CompareTo(Utils.DistanceXZ(b.at, me)));
                    int took = 0;
                    while (told.Count > 0 && took < 6 && Utils.DistanceXZ(told[0].at, me) < 2500f)
                    {
                        Told x = told[0];
                        told.RemoveAt(0);
                        Placed p = Learn(x.hash, x.at, x.turn);
                        took++;
                        if (p != null) { added.Add(p); yield return null; }
                    }
                }
                // and, where this game holds the world, every islet built within FarLands' reach
                List<ZoneSystem.LocationInstance> all = new List<ZoneSystem.LocationInstance>(ZoneSystem.instance.GetLocationList()); // (a copy: the loop waits between islets)
                int learned = 0;
                foreach (ZoneSystem.LocationInstance i in all)
                {
                    if (!i.m_placed || i.m_location == null || learned >= 4) continue;
                    if (Utils.DistanceXZ(i.m_position, me) > 1800f || known.Contains(Spot(i.m_position))) continue;
                    int hash = i.m_location.m_prefabName.GetStableHashCode();
                    if (!IsletFar.IsIsletHash(hash)) continue;
                    ZDO proxy = ProxyAt(i.m_position, hash, found, visited);
                    if (proxy == null) continue;
                    Placed p = Learn(hash, proxy.GetPosition(), proxy.GetRotation());
                    if (p != null) { added.Add(p); learned++; yield return null; }
                }
                if (added.Count == 0) continue;
                given.AddRange(added);
                now = new Snapshot(given);
                foreach (Placed p in added) ZoneChanged(p);
                Plugin.Debug("FarLands: " + added.Count + " more islets given (" + given.Count + " in all)");
            }
        }

        static long Spot(Vector3 p) { return Key(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.z)); }

        // The islet's proxy among the world's objects in its sector (its turn is there).
        static ZDO ProxyAt(Vector3 at, int hash, List<ZDO> found, HashSet<int> visited)
        {
            if (findObjects == null) findObjects = AccessTools.Method(typeof(ZDOMan), "FindObjects", new[] { typeof(Vector2s), typeof(List<ZDO>), typeof(HashSet<int>) });
            if (findObjects == null || ZDOMan.instance == null) return null;
            found.Clear();
            visited.Clear();
            findObjects.Invoke(ZDOMan.instance, new object[] { ZoneSystem.GetZone(at), found, visited });
            int proxyHash = "LocationProxy".GetStableHashCode();
            foreach (ZDO z in found)
                if (z.GetPrefab() == proxyHash && z.GetInt(ZDOVars.s_location, 0) == hash && Utils.DistanceXZ(z.GetPosition(), at) < 3f) return z;
            return null;
        }

        // An islet's ground as metres over FarLands' land, on a world-aligned grid.
        static Placed Learn(int hash, Vector3 at, Quaternion turn)
        {
            long spot = Spot(at);
            if (known.Contains(spot)) return null;
            known.Add(spot);
            Kind k = KindOf(hash);
            if (k == null) return null;
            Placed p = new Placed { id = (int)(spot ^ (spot >> 32)) ^ hash };
            p.minX = at.x - k.reach; p.minZ = at.z - k.reach;
            p.nx = p.nz = Mathf.CeilToInt(k.reach * 2f / Cell) + 1;
            p.maxX = p.minX + (p.nx - 1) * Cell; p.maxZ = p.minZ + (p.nz - 1) * Cell;
            p.delta = new float[p.nx * p.nz];
            Quaternion back = Quaternion.Inverse(turn);
            bool any = false;
            for (int iz = 0; iz < p.nz; iz++)
                for (int ix = 0; ix < p.nx; ix++)
                {
                    float wx = p.minX + ix * Cell, wz = p.minZ + iz * Cell;
                    Vector3 local = back * new Vector3(wx - at.x, 0f, wz - at.z);
                    float h = Sample(k, local.x, local.z);
                    if (float.IsNaN(h)) continue;
                    float raise = at.y + h - WorldGenerator.instance.GetHeight(wx, wz);
                    if (raise <= 0f) continue;
                    p.delta[iz * p.nx + ix] = raise;
                    any = true;
                }
            return any ? p : null;
        }

        static float Sample(Kind k, float x, float z)
        {
            float gx = (x - k.minX) / k.step, gz = (z - k.minZ) / k.step;
            if (gx < 0f || gz < 0f || gx > k.nx - 1 || gz > k.nz - 1) return float.NaN;
            int x0 = Mathf.Min((int)gx, k.nx - 2), z0 = Mathf.Min((int)gz, k.nz - 2);
            float tx = gx - x0, tz = gz - z0;
            float a = k.h[z0 * k.nx + x0], b = k.h[z0 * k.nx + x0 + 1], c = k.h[(z0 + 1) * k.nx + x0], d = k.h[(z0 + 1) * k.nx + x0 + 1];
            // (at the islet's edge some corners are off it: the nearest that's on it)
            if (float.IsNaN(a) || float.IsNaN(b) || float.IsNaN(c) || float.IsNaN(d))
            {
                float best = float.NaN;
                foreach (float v in new[] { a, b, c, d }) if (!float.IsNaN(v) && (float.IsNaN(best) || v > best)) best = v;
                return best;
            }
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), tz);
        }

        // The ground of a kind of islet, in its location's own space: the large islets' baked terrain grid, or our
        // ground mesh laid onto a grid (its highest surface over each point).
        static Kind KindOf(int hash)
        {
            Kind cached; if (kinds.TryGetValue(hash, out cached)) return cached;
            Kind k = null;
            try
            {
                GameObject root; if (IsletFar.Roots.TryGetValue(hash, out root) && root != null)
                {
                    Matrix4x4 toRoot = root.transform.worldToLocalMatrix;
                    BakedGround baked = root.GetComponentInChildren<BakedGround>(true);
                    if (baked != null && baked.heights != null && baked.size > 1)
                    {
                        Vector3 o = toRoot.MultiplyPoint3x4(baked.transform.position);
                        k = new Kind { minX = o.x - baked.half, minZ = o.z - baked.half, step = baked.step, nx = baked.size, nz = baked.size, h = (float[])baked.heights.Clone() };
                        for (int i = 0; i < k.h.Length; i++) k.h[i] += o.y;
                        k.reach = baked.half * 1.42f;
                    }
                    else
                    {
                        Transform ground = null;
                        foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name == "IoV_Ground") { ground = t; break; }
                        if (ground != null) k = FromMeshes(ground, toRoot);
                    }
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("FarLands: an islet's ground couldn't be read: " + e.Message); k = null; }
            kinds[hash] = k;
            return k;
        }

        static Kind FromMeshes(Transform ground, Matrix4x4 toRoot)
        {
            List<Vector3> pts = new List<Vector3>();
            List<int> tris = new List<int>();
            foreach (MeshFilter f in ground.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = f.sharedMesh;
                if (m == null || !m.isReadable) continue;
                Matrix4x4 to = toRoot * f.transform.localToWorldMatrix;
                int start = pts.Count;
                foreach (Vector3 v in m.vertices) pts.Add(to.MultiplyPoint3x4(v));
                foreach (int i in m.triangles) tris.Add(start + i);
            }
            if (tris.Count < 3) return null;
            float minX = float.MaxValue, minZ = float.MaxValue, maxX = float.MinValue, maxZ = float.MinValue, reach = 0f;
            foreach (Vector3 p in pts)
            {
                minX = Mathf.Min(minX, p.x); minZ = Mathf.Min(minZ, p.z); maxX = Mathf.Max(maxX, p.x); maxZ = Mathf.Max(maxZ, p.z);
                reach = Mathf.Max(reach, new Vector2(p.x, p.z).magnitude);
            }
            Kind k = new Kind { minX = minX, minZ = minZ, step = 2f, reach = reach };
            k.nx = Mathf.CeilToInt((maxX - minX) / k.step) + 2;
            k.nz = Mathf.CeilToInt((maxZ - minZ) / k.step) + 2;
            k.h = new float[k.nx * k.nz];
            for (int i = 0; i < k.h.Length; i++) k.h[i] = float.NaN;
            for (int t = 0; t + 2 < tris.Count; t += 3)
            {
                Vector3 a = pts[tris[t]], b = pts[tris[t + 1]], c = pts[tris[t + 2]];
                float area = (b.x - a.x) * (c.z - a.z) - (c.x - a.x) * (b.z - a.z);
                if (Mathf.Abs(area) < 1e-6f) continue; // (a wall seen edge on)
                int x0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - minX) / k.step));
                int x1 = Mathf.Min(k.nx - 1, Mathf.CeilToInt((Mathf.Max(a.x, Mathf.Max(b.x, c.x)) - minX) / k.step));
                int z0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.z, Mathf.Min(b.z, c.z)) - minZ) / k.step));
                int z1 = Mathf.Min(k.nz - 1, Mathf.CeilToInt((Mathf.Max(a.z, Mathf.Max(b.z, c.z)) - minZ) / k.step));
                for (int iz = z0; iz <= z1; iz++)
                    for (int ix = x0; ix <= x1; ix++)
                    {
                        float px = minX + ix * k.step, pz = minZ + iz * k.step;
                        float w0 = ((b.x - px) * (c.z - pz) - (c.x - px) * (b.z - pz)) / area;
                        float w1 = ((c.x - px) * (a.z - pz) - (a.x - px) * (c.z - pz)) / area;
                        float w2 = 1f - w0 - w1;
                        if (w0 < -0.001f || w1 < -0.001f || w2 < -0.001f) continue;
                        float y = w0 * a.y + w1 * b.y + w2 * c.y;
                        int idx = iz * k.nx + ix;
                        if (float.IsNaN(k.h[idx]) || y > k.h[idx]) k.h[idx] = y;
                    }
            }
            return k;
        }
    }
}
