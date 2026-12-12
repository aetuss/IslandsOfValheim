#if IOV_DEV
using System.Collections;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using UnityEngine;

namespace IslandsOfValheim
{
    // Development only (AutoTour's "boss"): a boss of our own beside the game's creature it is made on, without
    // anyone at the keyboard (Fable's boss method, 2026-12-12). Both stood up before the character with their
    // minds stilled; then
    //   1. every clip of the creature's animator held at a few moments (idle, walk, run, each attack at its full
    //      reach, stagger...), both in the same pose, from the front and behind, and ours from below;
    //   2. the two standing (idle) from 3, 10 and 30 m, by day and by night, from the front and behind;
    //   3. ours killed: its ragdoll as it falls and lies.
    // Then all of it taken away again: the two (and the ragdoll, and what it dropped), the world's new keys, the
    // character's god and ghost modes, the time of day.
    // (only: "boss" or "boss <prefab> <the game's creature>", e.g. "boss IoV_Ketill Draugr_Elite")
    static class BossTour
    {
        static System.Action<string> note;
        static string into;
        static Camera cam;

        internal static IEnumerator Run(string dir, System.Action<string> notes, string only)
        {
            into = dir;
            note = notes;
            string[] words = only.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            string ours = words.Length > 1 ? words[1] : Story.Ketill, theirs = words.Length > 2 ? words[2] : "Draugr_Elite";
            Player player = Player.m_localPlayer;
            if (player == null || ZNetScene.instance == null) { note("no player"); yield break; }
            List<string> keys = new List<string>(ZoneSystem.instance.GetGlobalKeys());
            Vector3 stood = player.transform.position;
            Quaternion turned = player.transform.rotation;
            player.SetGodMode(true);
            player.SetGhostMode(true);
            HideHud(true);
            GameCamera.instance.enabled = false;
            cam = Utils.GetMainCamera();
            float ownFov = cam.fieldOfView;
            Day(0.5f);
            if (EnvMan.instance != null) EnvMan.instance.SetForceEnvironment("Clear"); // (no rain or fog over the pictures; undone at the end)

            Vector3 fwd = player.transform.forward;
            fwd.y = 0f;
            fwd = fwd.sqrMagnitude > 0.01f ? fwd.normalized : Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Vector3 stage = Flat(stood, fwd);
            Quaternion facing = Quaternion.LookRotation(-fwd);
            List<GameObject> made = new List<GameObject>();
            GameObject boss = Spawn(ours, stage, facing), host = Spawn(theirs, stage + right * 2.5f, facing);
            if (boss == null || host == null) { note("no " + (boss == null ? ours : theirs)); Undo(player, stood, turned, keys, made, ownFov); yield break; }
            made.Add(boss);
            made.Add(host);
            yield return Wait(8f); // (the weather cleared, the two settled)
            // side by side across the way they face (the root's turn isn't kept as spawned: read from the posed head)
            Vector3 faces = Facing(boss, -fwd);
            note(ours + " faces " + faces.ToString("F2") + ", " + theirs + " " + Facing(host, -fwd).ToString("F2") + " (its root " + boss.transform.forward.ToString("F2") + ")");
            Vector3 across = Vector3.Cross(Vector3.up, faces);
            Vector3 atOurs = stage - across * 1.25f, atTheirs = stage + across * 1.25f;
            atOurs.y = Ground(atOurs, stage.y);
            atTheirs.y = Ground(atTheirs, stage.y);
            Place(boss, atOurs);
            Place(host, atTheirs);
            yield return Wait(2f);
            Describe(boss);
            Describe(host);
            float tall = Height(boss);
            note(ours + " " + tall.ToString("F2") + " m tall, " + theirs + " " + Height(host).ToString("F2") + " m");

            // 1) the poses: the animator stilled, each clip held at a few moments
            Animator a = boss.GetComponentInChildren<Animator>(), b = host.GetComponentInChildren<Animator>();
            note("animator: human " + a.isHuman + ", root motion " + a.applyRootMotion);
            Still(boss, true);
            Still(host, true);
            List<string> seen = new List<string>();
            foreach (AnimationClip clip in a.runtimeAnimatorController.animationClips)
            {
                if (clip == null || seen.Contains(clip.name) || clip.name.StartsWith("Bow")) continue; // (the bow's: an archer's, not his)
                seen.Add(clip.name);
                float[] at = clip.isLooping ? new[] { 0f, 0.5f } : new[] { 0.3f, 0.5f, 0.7f };
                foreach (float f in at)
                {
                    clip.SampleAnimation(a.gameObject, clip.length * f);
                    clip.SampleAnimation(b.gameObject, clip.length * f);
                    yield return Wait(0.05f);
                    // (where each faces: from its head to its eye, as posed; the root's turn isn't the body's)
                    Vector3 face = Facing(boss, fwd), mid = Centre(boss), them = Centre(host);
                    Vector3 side = Vector3.Cross(Vector3.up, face);
                    Vector3 both = (mid + them) * 0.5f;
                    string name = "pose_" + Safe(clip.name) + "_" + Mathf.RoundToInt(f * 100f);
                    yield return Shoot(name + "_a_front", both + face * 8f + side * 1.2f + Vector3.up * 0.6f, both, Zoom(tall * 1.5f, 8f));
                    yield return Shoot(name + "_b_back", mid - face * 6f - side * 2f + Vector3.up * 0.8f, mid, Zoom(tall * 1.35f, 6.3f));
                    if (f == 0.5f || f == 0f && clip.isLooping) yield return Shoot(name + "_c_below", mid + face * 4.5f + side * 0.8f - Vector3.up * (mid.y - atOurs.y - 0.35f), mid, Zoom(tall * 1.4f, 4.6f));
                }
            }
            note(seen.Count + " clips held: " + string.Join(", ", seen.ToArray()));
            Still(boss, false);
            Still(host, false);
            yield return Wait(2f);

            // 2) the two standing, from 3, 10 and 30 m, by day and by night (the game's own field of view; from where
            // a player could stand: on land, with nothing between)
            Vector3 pair = (atOurs + atTheirs) * 0.5f;
            Vector3 front = Facing(boss, fwd);
            for (int night = 0; night < 2; night++)
            {
                Day(night == 0 ? 0.5f : 0.02f);
                yield return Wait(3f);
                string when = night == 0 ? "day" : "night";
                foreach (float d in new[] { 3f, 10f, 30f })
                    foreach (int back in new[] { 0, 1 })
                    {
                        Vector3 eye;
                        if (!StandFor(pair, back == 0 ? front : -front, d, out eye)) { if (night == 0) note("nowhere to stand " + d + " m " + (back == 0 ? "before" : "behind") + " them"); continue; }
                        yield return Shoot("side_" + when + "_" + (int)d + "m" + (back == 0 ? "" : "_back"), eye, pair + Vector3.up * (d < 5f ? 1.5f : 1.3f), ownFov);
                    }
            }
            Day(0.5f);
            yield return Wait(2f);

            // 3) ours killed: how it falls and lies
            Character body = boss.GetComponent<Character>();
            HashSet<int> before = new HashSet<int>();
            foreach (Ragdoll r in Object.FindObjectsByType<Ragdoll>(FindObjectsSortMode.None)) before.Add(r.GetInstanceID());
            HashSet<int> lying = new HashSet<int>();
            foreach (ItemDrop i in Object.FindObjectsByType<ItemDrop>(FindObjectsSortMode.None)) lying.Add(i.GetInstanceID());
            HitData hit = new HitData();
            hit.m_damage.m_damage = 1e7f;
            hit.m_point = boss.transform.position + Vector3.up;
            hit.m_dir = fwd;
            body.Damage(hit);
            Ragdoll fell = null;
            for (int t = 0; t < 20 && fell == null; t++)
            {
                yield return Wait(0.1f);
                foreach (Ragdoll r in Object.FindObjectsByType<Ragdoll>(FindObjectsSortMode.None))
                    if (!before.Contains(r.GetInstanceID()) && Vector3.Distance(r.transform.position, atOurs) < 8f) fell = r;
            }
            if (fell == null) note("no ragdoll came");
            else
            {
                SkinnedMeshRenderer[] skins = fell.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                foreach (SkinnedMeshRenderer s in skins) note("ragdoll " + fell.name + ": " + s.name + " draws " + (s.sharedMesh != null ? s.sharedMesh.name : "-") + " with " + (s.sharedMaterial != null ? s.sharedMaterial.name : "-"));
                made.Add(fell.gameObject);
                // (quickly: the draugr's ragdoll lasts only a few seconds before it goes to dust; each shot only if
                // it's still there)
                string[] views = { "0_front", "1_side", "2_above", "3_low", "4_front_later", "5_side_later" };
                for (int i = 0; i < views.Length && fell != null; i++)
                {
                    Vector3 c = Centre(fell.gameObject);
                    Vector3 from = i == 0 || i == 4 ? c - fwd * 6f + right * 1.5f + Vector3.up * 2.5f : i == 1 || i == 5 ? c + right * 6f + Vector3.up * 2f : i == 2 ? c + Vector3.up * 7f - fwd * 2f : c - fwd * 5f + Vector3.up * 0.5f;
                    cam.fieldOfView = Zoom(tall * 1.2f, 6.5f);
                    cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(c - from));
                    yield return Wait(0.15f);
                    if (fell == null) break;
                    ScreenCapture.CaptureScreenshot(Path.Combine(into, "death_" + views[i] + ".png"));
                    yield return Wait(0.15f);
                }
                if (fell == null) note("the ragdoll was gone before all its pictures");
            }
            foreach (ItemDrop i in Object.FindObjectsByType<ItemDrop>(FindObjectsSortMode.None))
                if (!lying.Contains(i.GetInstanceID()) && Vector3.Distance(i.transform.position, atOurs) < 15f) { note("dropped: " + Utils.GetPrefabName(i.gameObject)); made.Add(i.gameObject); }
            yield return Wait(1f);
            Undo(player, stood, turned, keys, made, ownFov);
            yield return Wait(3f);
        }

        static void Undo(Player player, Vector3 stood, Quaternion turned, List<string> keys, List<GameObject> made, float fov)
        {
            foreach (GameObject g in made)
                if (g != null)
                {
                    ZNetView v = g.GetComponent<ZNetView>();
                    if (v != null && v.IsValid()) ZNetScene.instance.Destroy(g); else Object.Destroy(g);
                }
            foreach (string key in ZoneSystem.instance.GetGlobalKeys())
                if (!keys.Contains(key)) { note("the world's key " + key + " taken away again"); ZoneSystem.instance.RemoveGlobalKey(key); }
            EnvMan env = EnvMan.instance;
            if (env != null) { Traverse.Create(env).Field("m_debugTimeOfDay").SetValue(false); env.SetForceEnvironment(""); }
            player.SetGodMode(false);
            player.SetGhostMode(false);
            player.transform.SetPositionAndRotation(stood, turned);
            if (cam != null) cam.fieldOfView = fov;
            GameCamera.instance.enabled = true;
            HideHud(false);
            Traverse.Create(Game.instance).Method("SavePlayerProfile", new object[] { false }).GetValue();
            note("undone");
        }

        static GameObject Spawn(string prefab, Vector3 at, Quaternion facing)
        {
            GameObject p = ZNetScene.instance.GetPrefab(prefab);
            if (p == null) return null;
            GameObject go = Object.Instantiate(p, at + Vector3.up * 0.1f, facing);
            foreach (BaseAI ai in go.GetComponentsInChildren<BaseAI>(true)) ai.enabled = false;
            KetillFight fight = go.GetComponent<KetillFight>();
            if (fight != null) fight.enabled = false;
            // (its own light off: the body is looked at in the day's and night's light alone; the fragment's light is
            // looked at on its own when it's made anew)
            foreach (Light l in go.GetComponentsInChildren<Light>(true)) l.enabled = false;
            return go;
        }

        // the animator (and what moves the head and feet after it) off: a clip's moment held as it is sampled
        static void Still(GameObject go, bool still)
        {
            foreach (Animator a in go.GetComponentsInChildren<Animator>(true)) a.enabled = !still;
            foreach (CharacterAnimEvent e in go.GetComponentsInChildren<CharacterAnimEvent>(true)) e.enabled = !still;
        }

        static void Place(GameObject go, Vector3 at)
        {
            go.transform.position = at + Vector3.up * 0.05f;
            Rigidbody body = go.GetComponent<Rigidbody>();
            if (body != null) { body.position = go.transform.position; body.velocity = Vector3.zero; }
        }

        // open, level ground ahead (or round about) for the two: every point within 4 m of it on land above the sea and
        // within 0.5 m of one height (the first tour's stage was on a bank: the low and back shots looked into grass)
        static Vector3 Flat(Vector3 stood, Vector3 fwd)
        {
            float water = ZoneSystem.instance != null ? ZoneSystem.instance.m_waterLevel : 30f;
            foreach (float d in new[] { 9f, 13f, 17f, 6f })
                for (int k = 0; k < 12; k++)
                {
                    Vector3 c = stood + Quaternion.Euler(0f, k * 30f, 0f) * fwd * d;
                    float lo = 9999f, hi = -9999f;
                    for (int i = 0; i < 9; i++)
                    {
                        Vector3 p = c + (i == 0 ? Vector3.zero : Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * 4f);
                        float y = Ground(p, -1000f);
                        lo = Mathf.Min(lo, y);
                        hi = Mathf.Max(hi, y);
                    }
                    if (lo > water + 0.5f && hi - lo < 0.5f) { c.y = Ground(c, stood.y); note("the stage: " + d + " m off at " + k * 30 + " degrees, its ground within " + (hi - lo).ToString("F2") + " m"); return c; }
                }
            note("no level ground found: the stage ahead");
            Vector3 s = stood + fwd * 9f;
            s.y = Ground(s, stood.y);
            return s;
        }

        // where it faces as posed: from its head bone towards its eye (the game's eye, kept even where hidden), level;
        // else the given way
        static Vector3 Facing(GameObject go, Vector3 otherwise)
        {
            Transform head = KetillBoss.Bone(go.transform, "Head"), eye = KetillBoss.Bone(go.transform, "eye_r");
            if (head == null || eye == null) return otherwise;
            Vector3 d = eye.position - head.position;
            d -= head.up * Vector3.Dot(d, head.up); // (the eye sits up the head: only its way forward)
            d.y = 0f;
            return d.sqrMagnitude > 1e-6f ? d.normalized : otherwise;
        }

        // a place a player could stand to look at a point from this far, this way or near it: on land above the sea,
        // with nothing between (its eye 1.7 m over the ground)
        static bool StandFor(Vector3 at, Vector3 way, float distance, out Vector3 eye)
        {
            float water = ZoneSystem.instance != null ? ZoneSystem.instance.m_waterLevel : 30f;
            int mask = LayerMask.GetMask("Default", "static_solid", "piece", "terrain");
            foreach (float turn in new[] { 0f, 20f, -20f, 40f, -40f, 60f, -60f })
            {
                Vector3 d = Quaternion.Euler(0f, turn, 0f) * way;
                Vector3 p = at + d * distance;
                p.y = Ground(p, -1000f);
                if (p.y < water + 0.3f) continue;
                p.y += 1.7f;
                Vector3 target = at + Vector3.up * 1.4f;
                if (Physics.Linecast(p, target - (target - p).normalized * 1.5f, mask, QueryTriggerInteraction.Ignore)) continue;
                eye = p;
                return true;
            }
            eye = Vector3.zero;
            return false;
        }

        static void Describe(GameObject go)
        {
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                SkinnedMeshRenderer s = r as SkinnedMeshRenderer;
                MeshFilter f = r.GetComponent<MeshFilter>();
                Mesh m = s != null ? s.sharedMesh : f != null ? f.sharedMesh : null;
                note(go.name + ": " + r.name + (r.enabled && r.gameObject.activeInHierarchy ? "" : " (hidden)") + " draws " + (m != null ? m.name + " " + m.vertexCount + " points" : "-") + " with " + (r.sharedMaterial != null ? r.sharedMaterial.name + " " + (r.sharedMaterial.mainTexture != null ? r.sharedMaterial.mainTexture.name + " " + r.sharedMaterial.mainTexture.width + "x" + r.sharedMaterial.mainTexture.height : "no texture") : "-"));
            }
        }

        static float Height(GameObject go)
        {
            Bounds b = BoundsOf(go);
            return Mathf.Max(0.5f, b.max.y - go.transform.position.y);
        }

        static Vector3 Centre(GameObject go) { return BoundsOf(go).center; }

        static Bounds BoundsOf(GameObject g)
        {
            Bounds b = new Bounds(g.transform.position, Vector3.one * 0.1f);
            bool any = false;
            foreach (Renderer r in g.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r is ParticleSystemRenderer) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return b;
        }

        static string Safe(string s)
        {
            System.Text.StringBuilder o = new System.Text.StringBuilder();
            foreach (char c in s) o.Append(char.IsLetterOrDigit(c) ? c : '_');
            return o.ToString();
        }

        static IEnumerator Shoot(string name, Vector3 from, Vector3 at, float fov)
        {
            cam.fieldOfView = fov;
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
            yield return Wait(0.35f);
            ScreenCapture.CaptureScreenshot(Path.Combine(into, name + ".png"));
            yield return Wait(0.35f);
        }

        static float Zoom(float tall, float away) { return Mathf.Clamp(2f * Mathf.Atan(tall * 0.5f / away) * Mathf.Rad2Deg, 4f, 70f); }

        static void Day(float time)
        {
            if (EnvMan.instance == null) return;
            Traverse.Create(EnvMan.instance).Field("m_debugTimeOfDay").SetValue(true);
            Traverse.Create(EnvMan.instance).Field("m_debugTime").SetValue(time);
        }

        static void HideHud(bool hide)
        {
            if (Hud.instance == null) return;
            Traverse.Create(Hud.instance).Field("m_userHidden").SetValue(hide);
            GameObject root = Traverse.Create(Hud.instance).Field("m_rootObject").GetValue<GameObject>();
            if (root != null) root.SetActive(!hide);
        }

        static float Ground(Vector3 at, float otherwise)
        {
            RaycastHit hit;
            int mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain");
            if (Physics.Raycast(at + Vector3.up * 6f, Vector3.down, out hit, 30f, mask, QueryTriggerInteraction.Ignore)) return hit.point.y;
            return otherwise;
        }

        static IEnumerator Wait(float seconds) { yield return new WaitForSecondsRealtime(seconds); }
    }
}
#endif
