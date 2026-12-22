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
        static string into, pre = "";
        static Camera cam;

        internal static IEnumerator Run(string dir, System.Action<string> notes, string only)
        {
            into = dir;
            note = notes;
            string[] words = only.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            if (System.Array.IndexOf(words, "poses") > 0) { yield return Poses(words[1]); yield break; }
            if (System.Array.IndexOf(words, "fight") > 0) { yield return Fight(words[1]); yield break; }
            string ours = words.Length > 1 ? words[1] : Story.Ketill, theirs = words.Length > 2 ? words[2] : "Draugr_Elite";
            bool sea = System.Array.IndexOf(words, "sea") > 2; // (a sea beast: in deep water, the cameras as far off as it is big)
            bool quick = System.Array.IndexOf(words, "quick") > 2; // (only standing, close, by day and night: a look at a face takes a minute, not five)
            pre = quick ? ours.Replace("IoV_", "") + "_" : "";
            float water = ZoneSystem.instance != null ? ZoneSystem.instance.m_waterLevel : 30f;
            Player player = Player.m_localPlayer;
            if (player == null || ZNetScene.instance == null || player.IsDead()) { note("no player (or he is dead)"); yield break; }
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
            Vector3 stage = sea ? Deep(stood, fwd, water) : Flat(stood, fwd);
            Quaternion facing = Quaternion.LookRotation(-fwd);
            List<GameObject> made = new List<GameObject>();
            // (what an earlier tour left standing, if any: the same two, near here; a Hafgufa lay on the shore once)
            foreach (Character c in new List<Character>(Character.GetAllCharacters()))
            {
                if (c == null || c is Player) continue;
                string n = Utils.GetPrefabName(c.gameObject);
                if ((n == ours || n == theirs) && Vector3.Distance(c.transform.position, stood) < 250f)
                {
                    note("an earlier tour's " + n + " taken away");
                    ZNetView v = c.GetComponent<ZNetView>();
                    if (v != null && v.IsValid()) { v.ClaimOwnership(); ZNetScene.instance.Destroy(c.gameObject); }
                }
            }
            GameObject boss = Spawn(ours, stage, facing), host = Spawn(theirs, stage + right * (sea ? 25f : 2.5f), facing);
            if (boss == null || host == null) { note("no " + (boss == null ? ours : theirs)); Undo(player, stood, turned, keys, made, ownFov); yield break; }
            made.Add(boss);
            made.Add(host);
            yield return Wait(8f); // (the weather cleared, the two settled)
            if (boss == null || host == null || Player.m_localPlayer == null) { note("the two (or the player) were gone before the pictures"); yield break; }
            // side by side across the way they face (the root's turn isn't kept as spawned: read from the posed head)
            Vector3 faces = Facing(boss, -fwd);
            note(ours + " faces " + faces.ToString("F2") + ", " + theirs + " " + Facing(host, -fwd).ToString("F2") + " (its root " + boss.transform.forward.ToString("F2") + ")");
            Vector3 across = Vector3.Cross(Vector3.up, faces);
            float wide = Size(boss); // (a wide one apart from the game's by its size: Hafdís's 17 m wings lay over the valkyrie's, 2026-12-13)
            float apart = sea ? 14f : Mathf.Max(1.25f, wide * 0.55f);
            Vector3 atOurs = stage - across * apart, atTheirs = stage + across * apart;
            atOurs.y = sea ? water : Ground(atOurs, stage.y);
            atTheirs.y = sea ? water : Ground(atTheirs, stage.y);
            Place(boss, atOurs);
            Place(host, atTheirs);
            Arm(boss);
            Arm(host);
            yield return Wait(2f);
            GripIn(boss);
            Parts(boss);
            Parts(host, true); // (the game's, as it stands: where its own wings reach)
            Describe(boss);
            Describe(host);
            float tall = Height(boss);
            // (k: how much further every camera stands; a 75 m serpent framed by its length)
            float k = sea ? Mathf.Max(1f, Size(boss) / 6f) : Mathf.Max(1f, Mathf.Max(tall / 3.2f, wide / 8f)); // (on land too: Grímr at 5.4 m filled the close shots with his belt, 2026-12-13)
            if (sea) tall = Size(boss) / 1.8f;
            note("size " + Size(boss).ToString("F1") + " m, cameras x" + k.ToString("F1"));
            note(ours + " " + tall.ToString("F2") + " m tall, " + theirs + " " + Height(host).ToString("F2") + " m");

            // 1) the poses: the animator stilled, each clip held at a few moments
            Animator a = boss.GetComponentInChildren<Animator>(), b = host.GetComponentInChildren<Animator>();
            note("animator: human " + a.isHuman + ", root motion " + a.applyRootMotion);
            Still(boss, true);
            Still(host, true);
            List<string> seen = new List<string>();
            foreach (AnimationClip clip in a.runtimeAnimatorController.animationClips)
            {
                if (quick) break;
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
                    Vector3 both = apart > 3f ? mid : (mid + them) * 0.5f; // (far apart: ours alone)
                    string name = "pose_" + Safe(clip.name) + "_" + Mathf.RoundToInt(f * 100f);
                    yield return Shoot(name + "_a_front", both + (face * 8f + side * 1.2f + Vector3.up * 0.6f) * k, both, Zoom(tall * 1.5f, 8f * k));
                    yield return Shoot(name + "_b_back", mid + (-face * 6f - side * 2f + Vector3.up * 0.8f) * k, mid, Zoom(tall * 1.35f, 6.3f * k));
                    if (sea)
                    {
                        // (the head close, as posed: the bite's open jaw seen from beside and before)
                        Transform hb = KetillBoss.Bone(boss.transform, "Bone.004");
                        Vector3 hp = hb != null ? hb.position : mid;
                        yield return Shoot(name + "_d_head", hp + face * 14f + side * 9f + Vector3.up * 3f, hp, Zoom(14f, 17f));
                    }
                    if (!sea && (f == 0.5f || f == 0f && clip.isLooping)) yield return Shoot(name + "_c_below", mid + face * 4.5f + side * 0.8f - Vector3.up * (mid.y - atOurs.y - 0.35f), mid, Zoom(tall * 1.4f, 4.6f));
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
            GameObject torch = null;
            for (int night = 0; night < 2; night++)
            {
                Day(night == 0 ? 0.5f : 0.02f);
                if (night == 1 && !sea && ZNetScene.instance.GetPrefab("piece_groundtorch_wood") != null)
                {
                    // (a torch beside them by night: his shard's light judged next to the game's own, Fable's method)
                    Vector3 t = pair + Vector3.Cross(Vector3.up, front) * 3.2f + front * 0.8f;
                    t.y = Ground(t, pair.y);
                    torch = Object.Instantiate(ZNetScene.instance.GetPrefab("piece_groundtorch_wood"), t, Quaternion.identity);
                    made.Add(torch);
                }
                yield return Wait(3f);
                string when = night == 0 ? "day" : "night";
                // ours close: as a whole before and behind, its face, its left (the plate's side), its sword
                {
                    Vector3 c = Centre(boss), f = Facing(boss, front), left = -Vector3.Cross(Vector3.up, f);
                    Transform headBone = KetillBoss.Bone(boss.transform, "Head"), hand = KetillBoss.Bone(boss.transform, "RightHand");
                    Vector3 head = headBone != null ? headBone.position + Vector3.up * 0.4f * k : c + Vector3.up;
                    if (sea) head += f * 4f; // (a serpent's head bone is behind its skull)
                    yield return Shoot("close_" + when + "_front", c + (f * 5.5f + left * 1.5f + Vector3.up * 0.3f) * k, c, Zoom(tall * 1.15f, 5.7f * k));
                    yield return Shoot("close_" + when + "_face", head + (f * 3.2f + left * (sea ? 1.6f : 0f) + Vector3.up * (sea ? 0.9f : 0.1f)) * (sea ? 4f : k), head, Zoom(sea ? 9f : 1.1f * k, sea ? 14f : 3.2f * k));
                    yield return Shoot("close_" + when + "_back", c + (-f * 5.5f - left * 1.2f + Vector3.up * 0.4f) * k, c, Zoom(tall * 1.15f, 5.7f * k));
                    yield return Shoot("close_" + when + "_left", c + (left * 5.5f + f * 0.8f + Vector3.up * 0.4f) * k, c, Zoom(tall * 1.15f, 5.6f * k));
                    if (hand != null) yield return Shoot("close_" + when + "_sword", hand.position + (f * 3.2f - left * 1.6f + Vector3.up * 0.6f) * k, hand.position + f * 0.4f, Zoom(2.2f * k, 3.6f * k));
                }
                yield return Faces(boss, when, k, sea);
                foreach (float d in quick ? new[] { sea ? 40f : 10f } : sea ? new[] { 15f, 40f, 120f } : new[] { 3f, 10f, 30f })
                    foreach (int back in new[] { 0, 1 })
                    {
                        Vector3 eye;
                        if (!StandFor(pair, back == 0 ? front : -front, d, out eye, sea)) { if (night == 0) note("nowhere to stand " + d + " m " + (back == 0 ? "before" : "behind") + " them"); continue; }
                        yield return Shoot("side_" + when + "_" + (int)d + "m" + (back == 0 ? "" : "_back"), eye, pair + Vector3.up * (d < 5f ? 1.5f : 1.3f), ownFov);
                    }
            }
            Day(0.5f);
            yield return Wait(2f);
            if (quick) { Undo(player, stood, turned, keys, made, ownFov); yield return Wait(1f); yield break; }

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

        // How its bones really go, written out for trying a model on them outside the game (tools\posecheck.py; 2026-12-22,
        // the user: Ketill's hood and mantle parted in his blows, Ormr's hood went into his face): every clip of its
        // animator held at twelve moments, then a real fight with the character for a while, nine times a second.
        static IEnumerator Poses(string ours)
        {
            Player player = Player.m_localPlayer;
            if (player == null || ZNetScene.instance == null) { note("no player"); yield break; }
            List<string> keys = new List<string>(ZoneSystem.instance.GetGlobalKeys());
            Vector3 stood = player.transform.position;
            Quaternion turned = player.transform.rotation;
            player.SetGodMode(true);
            player.SetGhostMode(true);
            cam = Utils.GetMainCamera();
            float fov = cam.fieldOfView;
            Vector3 fwd = player.transform.forward;
            fwd.y = 0f;
            fwd = fwd.sqrMagnitude > 0.01f ? fwd.normalized : Vector3.forward;
            Vector3 stage = Flat(stood, fwd);
            List<GameObject> made = new List<GameObject>();
            System.Text.StringBuilder s = new System.Text.StringBuilder();
            GameObject still = Spawn(ours, stage, Quaternion.LookRotation(-fwd));
            if (still == null) { note("no " + ours); yield break; }
            made.Add(still);
            yield return Wait(5f);
            SkinnedMeshRenderer body = Ours(still);
            Animator a = still.GetComponentInChildren<Animator>();
            if (body == null || a == null) { note("no body of ours on " + ours); Undo(player, stood, turned, keys, made, fov); yield break; }
            s.Append("bones");
            foreach (Transform bone in body.bones) s.Append(' ').Append(bone != null ? bone.name.Replace(' ', '_') : "-");
            s.Append('\n');
            Still(still, true);
            List<string> seen = new List<string>();
            int held = 0, live = 0;
            foreach (AnimationClip clip in a.runtimeAnimatorController.animationClips)
            {
                if (clip == null || seen.Contains(clip.name)) continue;
                seen.Add(clip.name);
                for (int i = 0; i < 12; i++) { clip.SampleAnimation(a.gameObject, clip.length * i / 11f); Pose(s, still, body, clip.name.Replace(' ', '_') + "@" + i); held++; }
                yield return null;
            }
            ZNetScene.instance.Destroy(still);
            made.Clear();
            yield return Wait(1f);
            player.SetGhostMode(false);
            GameObject prefab = ZNetScene.instance.GetPrefab(ours);
            GameObject foe = Object.Instantiate(prefab, stage + Vector3.up * 0.1f, Quaternion.LookRotation(-fwd));
            made.Add(foe);
            yield return Wait(2f);
            body = Ours(foe);
            MonsterAI mind = foe.GetComponent<MonsterAI>();
            Animator moving = foe.GetComponentInChildren<Animator>();
            for (int i = 0; i < 540 && foe != null && body != null; i++)
            {
                if (mind != null && i % 20 == 0) { Traverse.Create(mind).Field("m_targetCreature").SetValue(player); mind.Alert(); }
                Vector3 away = player.transform.position - foe.transform.position;
                if (away.magnitude > 9f) { away.y = 0f; Vector3 p = foe.transform.position + away.normalized * 4f; p.y = Ground(p, foe.transform.position.y) + 0.1f; player.transform.position = p; }
                yield return Wait(0.11f);
                yield return new WaitForEndOfFrame();
                if (foe == null || body == null) break;
                AnimatorClipInfo[] now = moving != null ? moving.GetCurrentAnimatorClipInfo(0) : null;
                Pose(s, foe, body, "live" + i + ":" + (now != null && now.Length > 0 && now[0].clip != null ? now[0].clip.name.Replace(' ', '_') : "-"));
                live++;
            }
            File.WriteAllText(Path.Combine(into, "poses_" + ours + ".txt"), s.ToString());
            note(ours + ": " + held + " poses of " + seen.Count + " clips, " + live + " of a fight");
            foreach (Character c in new List<Character>(Character.GetAllCharacters()))
                if (c != null && !(c is Player) && Vector3.Distance(c.transform.position, stood) < 120f && !made.Contains(c.gameObject)) made.Add(c.gameObject);
            Undo(player, stood, turned, keys, made, fov);
            yield return Wait(2f);
        }

        // pictures of him as he fights (time slowed, the camera close about his head and shoulders, from before, behind,
        // beside; now and then staggered): what tears or crosses only in motion
        static IEnumerator Fight(string ours)
        {
            Player player = Player.m_localPlayer;
            if (player == null || ZNetScene.instance == null) { note("no player"); yield break; }
            List<string> keys = new List<string>(ZoneSystem.instance.GetGlobalKeys());
            Vector3 stood = player.transform.position;
            Quaternion turned = player.transform.rotation;
            player.SetGodMode(true);
            player.SetGhostMode(false);
            HideHud(true);
            GameCamera.instance.enabled = false;
            cam = Utils.GetMainCamera();
            float fov = cam.fieldOfView;
            Day(0.5f);
            if (EnvMan.instance != null) EnvMan.instance.SetForceEnvironment("Clear");
            Vector3 fwd = player.transform.forward;
            fwd.y = 0f;
            fwd = fwd.sqrMagnitude > 0.01f ? fwd.normalized : Vector3.forward;
            Vector3 stage = Flat(stood, fwd);
            List<GameObject> made = new List<GameObject>();
            GameObject foe = Object.Instantiate(ZNetScene.instance.GetPrefab(ours), stage + Vector3.up * 0.1f, Quaternion.LookRotation(-fwd));
            made.Add(foe);
            yield return Wait(4f);
            Character him = foe.GetComponent<Character>();
            MonsterAI mind = foe.GetComponent<MonsterAI>();
            Animator moving = foe.GetComponentInChildren<Animator>();
            float k = Mathf.Max(1f, Height(foe) / 3.2f);
            int taken = 0;
            float[] yaws = { 180f, 15f, 140f, 80f, 215f, -25f }, ups = { 0.35f, 0f, 0.6f, 0.2f, 0.35f, 0.1f };
            Time.timeScale = 0.35f;
            for (int i = 0; i < 260 && taken < 40 && foe != null; i++)
            {
                if (mind != null && i % 10 == 0) { Traverse.Create(mind).Field("m_targetCreature").SetValue(player); mind.Alert(); }
                if (i == 120 || i == 200) him.Stagger(-foe.transform.forward);
                Vector3 away = player.transform.position - foe.transform.position;
                if (away.magnitude > 7f * k) { away.y = 0f; Vector3 p = foe.transform.position + away.normalized * 3f * k; p.y = Ground(p, foe.transform.position.y) + 0.1f; player.transform.position = p; }
                AnimatorClipInfo[] now = moving != null ? moving.GetCurrentAnimatorClipInfo(0) : null;
                string clip = now != null && now.Length > 0 && now[0].clip != null ? Safe(now[0].clip.name) : "none";
                bool busy = clip.ToLowerInvariant().Contains("attack") || clip.ToLowerInvariant().Contains("stagger");
                if (busy || i % 12 == 0)
                {
                    Transform head = KetillBoss.Bone(foe.transform, "Head") ?? KetillBoss.Bone(foe.transform, "head");
                    Vector3 at;
                    if (!PartAt(foe, "_Face", out at)) at = head.position;
                    Vector3 f = at - head.position;
                    f.y = 0f;
                    f = f.sqrMagnitude > 0.0004f ? f.normalized : foe.transform.forward;
                    int v = taken % yaws.Length;
                    Vector3 to = at - Vector3.up * 0.25f * k, from = to + (Quaternion.Euler(0f, yaws[v], 0f) * f + Vector3.up * ups[v]).normalized * 3.4f * k;
                    cam.fieldOfView = Zoom(1.9f * k, 3.4f * k);
                    cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
                    ScreenCapture.CaptureScreenshot(Path.Combine(into, ours.Replace("IoV_", "") + "_" + taken.ToString("00") + "_" + (int)yaws[v] + "_" + clip + ".png"));
                    taken++;
                    yield return null;
                    yield return Wait(0.35f);
                }
                else yield return Wait(0.1f);
            }
            Time.timeScale = 1f;
            note(ours + ": " + taken + " pictures of a fight");
            if (foe != null)
            {
                Vector3 lay = foe.transform.position;
                HitData end = new HitData();
                end.m_damage.m_damage = 1e7f;
                end.m_point = lay + Vector3.up;
                end.m_dir = -foe.transform.forward;
                him.Damage(end);
                for (int i = 0; i < 3; i++)
                {
                    yield return Wait(0.8f);
                    Vector3 eye = lay + Quaternion.Euler(0f, 70f * i, 0f) * fwd * 4.5f * k + Vector3.up * 2.6f * k;
                    cam.fieldOfView = 55f;
                    cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(lay + Vector3.up * 0.5f - eye));
                    ScreenCapture.CaptureScreenshot(Path.Combine(into, ours.Replace("IoV_", "") + "_9" + i + "_fallen.png"));
                    yield return Wait(0.2f);
                }
            }
            foreach (Character c in new List<Character>(Character.GetAllCharacters()))
                if (c != null && !(c is Player) && Vector3.Distance(c.transform.position, stood) < 120f && !made.Contains(c.gameObject)) made.Add(c.gameObject);
            Undo(player, stood, turned, keys, made, fov);
            player.SetGodMode(true); // (till the next one: Ormr's shades killed him in between)
            yield return Wait(2f);
        }
        static SkinnedMeshRenderer Ours(GameObject go)
        {
            foreach (SkinnedMeshRenderer r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
                if (r.sharedMesh != null && r.sharedMesh.name.StartsWith("IoV_skin")) return r;
            return null;
        }

        // one pose: each bone's own matrix for the skin (the bind pose's mesh space to the creature's), three rows of four
        static void Pose(System.Text.StringBuilder s, GameObject go, SkinnedMeshRenderer body, string name)
        {
            System.Globalization.CultureInfo plain = System.Globalization.CultureInfo.InvariantCulture;
            Matrix4x4 root = go.transform.worldToLocalMatrix;
            Matrix4x4[] binds = body.sharedMesh.bindposes;
            Transform[] bones = body.bones;
            s.Append("pose ").Append(name).Append('\n');
            for (int i = 0; i < bones.Length && i < binds.Length; i++)
            {
                Matrix4x4 m = bones[i] != null ? root * bones[i].localToWorldMatrix * binds[i] : Matrix4x4.identity;
                for (int r = 0; r < 3; r++) for (int c = 0; c < 4; c++) s.Append(m[r, c].ToString("G6", plain)).Append(r == 2 && c == 3 ? '\n' : ' ');
            }
        }

        // Its face close, from before and from either side a little; for Kólga also her maiden: whole, her face, and her arm
        // through a blow (2026-12-22, the faces and beards made again)
        static IEnumerator Faces(GameObject boss, string when, float k, bool sea)
        {
            Transform maiden = KetillBoss.Bone(boss.transform, "IoV_Chest"), hers = KetillBoss.Bone(boss.transform, "IoV_Head");
            Vector3 f = Facing(boss, Vector3.forward), left = -Vector3.Cross(Vector3.up, f);
            if (maiden != null && hers != null)
            {
                foreach (float a in new[] { 0f, 40f, -40f, 90f, 180f })
                {
                    Vector3 way = Quaternion.Euler(0f, a, 0f) * f, c = maiden.position + Vector3.up * 0.3f;
                    yield return Shoot("maiden_" + when + "_" + (int)a, c + way * 9f + Vector3.up * 0.6f, c, Zoom(4.6f, 9f));
                }
                yield return Shoot("maiden_" + when + "_face", hers.position + f * 4f + Vector3.up * 0.4f, hers.position + Vector3.up * 0.35f, Zoom(1.5f, 4f));
                yield return Shoot("maiden_" + when + "_face_left", hers.position + (f * 3f + left * 2.6f) + Vector3.up * 0.4f, hers.position + Vector3.up * 0.35f, Zoom(1.5f, 4f));
                KolgaMaiden m = boss.GetComponent<KolgaMaiden>();
                if (m != null && when == "day")
                {
                    m.Strike(3.2f);
                    for (int i = 0; i < 5; i++) yield return Shoot("maiden_blow_" + i, maiden.position + Quaternion.Euler(0f, -40f, 0f) * f * 10f + Vector3.up, maiden.position, Zoom(6.5f, 10f));
                }
                yield break;
            }
            Transform head = KetillBoss.Bone(boss.transform, "Head") ?? KetillBoss.Bone(boss.transform, "head");
            if (head == null || sea) yield break;
            // (the middle of its own Face part as it stands: the head's bone is at the neck, and stooped it is elsewhere)
            Vector3 at;
            if (!PartAt(boss, "_Face", out at)) at = head.position;
            Vector3 looks = at - head.position;
            looks.y = 0f;
            looks = looks.sqrMagnitude > 0.0004f ? looks.normalized : f;
            foreach (float a in new[] { 0f, 35f, -35f, 80f })
            {
                Vector3 way = Quaternion.Euler(0f, a, 0f) * looks;
                yield return Shoot("face_" + when + "_" + (int)a, at + way * 2.6f * k - Vector3.up * 0.15f * k, at - Vector3.up * 0.08f * k, Zoom(0.95f * k, 2.6f * k));
            }
        }

        static bool PartAt(GameObject go, string named, out Vector3 at)
        {
            at = Vector3.zero;
            foreach (SkinnedMeshRenderer r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (r.sharedMesh == null || !r.sharedMesh.name.StartsWith("IoV_skin")) continue;
                Mesh baked = new Mesh();
                r.BakeMesh(baked, true);
                Vector3[] v = baked.vertices;
                Material[] mats = r.sharedMaterials;
                int n = 0;
                for (int s = 0; s < baked.subMeshCount && s < mats.Length; s++)
                    if (mats[s] != null && mats[s].name.Contains(named))
                        foreach (int i in baked.GetIndices(s)) { at += v[i]; n++; }
                Object.Destroy(baked);
                if (n == 0) continue;
                at = r.transform.localToWorldMatrix.MultiplyPoint3x4(at / n);
                return true;
            }
            return false;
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
            return go;
        }

        // the animator (and what moves the head and feet after it) off: a clip's moment held as it is sampled
        static void Still(GameObject go, bool still)
        {
            foreach (Animator a in go.GetComponentsInChildren<Animator>(true)) a.enabled = !still;
            foreach (CharacterAnimEvent e in go.GetComponentsInChildren<CharacterAnimEvent>(true)) e.enabled = !still;
        }

        // its weapon in its hand (its mind is stilled, and the mind is what draws it)
        static void Arm(GameObject go)
        {
            Humanoid h = go.GetComponent<Humanoid>();
            if (h == null) return;
            foreach (ItemDrop.ItemData item in h.GetInventory().GetAllItems())
                if (item.IsWeapon()) { note(go.name + " holds " + (item.m_dropPrefab != null ? item.m_dropPrefab.name : item.m_shared.m_name) + ": " + h.EquipItem(item, true)); return; }
            note(go.name + " has no weapon");
        }

        // where the held weapon's grip is in the body mesh's own space, through the hand's bone (as the body's bind pose
        // draws it): so the hand can be modelled closed round it. The held look's "attach" space: the grip along +z
        // through x 0.078, y -0.021 (models/ketillsword.py).
        static void GripIn(GameObject go)
        {
            SkinnedMeshRenderer body = null;
            foreach (SkinnedMeshRenderer r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.sharedMesh != null && r.sharedMesh.name.StartsWith("IoV_skin_")) body = r;
            Transform held = null;
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) if (t.name == "IoV_Model_ketillsword") held = t;
            if (body == null || held == null) { note("grip: no body or no held sword"); return; }
            Transform[] bones = body.bones;
            Matrix4x4[] binds = body.sharedMesh.bindposes;
            for (int i = 0; i < bones.Length; i++)
            {
                if (bones[i] == null || bones[i].name != "RightHand") continue;
                Matrix4x4 toMesh = (bones[i].localToWorldMatrix * binds[i]).inverse;
                System.Text.StringBuilder s = new System.Text.StringBuilder("grip in the body mesh's space:");
                foreach (float z in new[] { -0.125f, -0.065f, 0f, 0.1f, 0.15f, 1.3f })
                    s.Append(" z").Append(z.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)).Append("=").Append(V7(toMesh.MultiplyPoint3x4(held.TransformPoint(new Vector3(0.078f, -0.021f, z)))));
                s.Append(" x1=").Append(V7(toMesh.MultiplyPoint3x4(held.TransformPoint(new Vector3(1.078f, -0.021f, 0f)))));
                s.Append(" y1=").Append(V7(toMesh.MultiplyPoint3x4(held.TransformPoint(new Vector3(0.078f, 0.979f, 0f)))));
                s.Append(" (its scale in the world ").Append(held.lossyScale.x.ToString("F3")).Append(")");
                note(s.ToString());
            }
        }

        static string V7(Vector3 v)
        {
            System.Globalization.CultureInfo c = System.Globalization.CultureInfo.InvariantCulture;
            return v.x.ToString("G7", c) + "," + v.y.ToString("G7", c) + "," + v.z.ToString("G7", c);
        }

        // deep open water ahead or round about: the point and all round it 40 m off well under the sea
        static Vector3 Deep(Vector3 stood, Vector3 fwd, float water)
        {
            foreach (float d in new[] { 60f, 90f, 120f, 40f })
                for (int k = 0; k < 12; k++)
                {
                    Vector3 c = stood + Quaternion.Euler(0f, k * 30f, 0f) * fwd * d;
                    bool deep = true;
                    for (int i = 0; i < 9 && deep; i++)
                    {
                        Vector3 p = c + (i == 0 ? Vector3.zero : Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * 40f);
                        deep = Ground(p, -1000f) < water - 4f;
                    }
                    if (deep) { c.y = water; note("the stage at sea: " + d + " m off at " + k * 30 + " degrees"); return c; }
                }
            note("no deep water found: the stage ahead");
            Vector3 s = stood + fwd * 60f;
            s.y = water;
            return s;
        }

        static float Size(GameObject go)
        {
            Bounds b = BoundsOf(go);
            return Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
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
            // (and nothing standing there: by the start's stones and among trees they filled the pictures, 2026-12-22)
            int solid = LayerMask.GetMask("static_solid", "Default", "piece", "Default_small");
            foreach (float open in new[] { 9f, 6f, 0f })
            foreach (float d in open > 0f ? new[] { 13f, 20f, 28f, 36f, 45f, 55f } : new[] { 9f, 13f, 17f, 6f })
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
                    if (open > 0f && Physics.CheckSphere(new Vector3(c.x, hi + open + 0.8f, c.z), open, solid, QueryTriggerInteraction.Ignore)) continue;
                    if (lo > water + 0.5f && hi - lo < (open > 0f ? 0.8f : 0.5f)) { c.y = Ground(c, stood.y); note("the stage: " + d + " m off at " + k * 30 + " degrees, its ground within " + (hi - lo).ToString("F2") + " m"); return c; }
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
            Transform head = KetillBoss.Bone(go.transform, "Head"), eye = KetillBoss.Bone(go.transform, "eye_r") ?? KetillBoss.Bone(go.transform, "Bone.004"); // (a serpent: its skull's bone ahead of its head's)
            if (head != null && eye == null) { Vector3 r = go.transform.forward; r.y = 0f; return r.sqrMagnitude > 1e-6f ? r.normalized : otherwise; } // (the Jotun has no eye bone: its root faces its way; "otherwise" put the front shots behind Grímr)
            if (head == null || eye == null) return otherwise;
            Vector3 d = eye.position - head.position;
            if (eye.name == "eye_r") d -= head.up * Vector3.Dot(d, head.up); // (the eye sits up the head: only its way forward)
            d.y = 0f;
            return d.sqrMagnitude > 1e-6f ? d.normalized : otherwise;
        }

        // a place a player could stand to look at a point from this far, this way or near it: on land above the sea,
        // with nothing between (its eye 1.7 m over the ground)
        static bool StandFor(Vector3 at, Vector3 way, float distance, out Vector3 eye, bool sea = false)
        {
            float water = ZoneSystem.instance != null ? ZoneSystem.instance.m_waterLevel : 30f;
            int mask = LayerMask.GetMask("Default", "static_solid", "piece", "terrain");
            foreach (float turn in new[] { 0f, 20f, -20f, 40f, -40f, 60f, -60f })
            {
                Vector3 d = Quaternion.Euler(0f, turn, 0f) * way;
                Vector3 p = at + d * distance;
                p.y = Ground(p, -1000f);
                if (sea) p.y = Mathf.Max(p.y, water) + 6f; // (from a ship's height, on the water)
                else
                {
                    if (p.y < water + 0.3f) continue;
                    p.y += 1.7f;
                }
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
            ScreenCapture.CaptureScreenshot(Path.Combine(into, pre + name + ".png"));
            yield return Wait(0.35f);
        }

        // each part of its own body where it is as it stands (its idle pose), across the way it faces and its height and
        // depth from its root: a part reaching far out where it should not shows (a dark bar behind Grímr's neck,
        // 2026-12-13, never in the bind pose Blender draws)
        static void Parts(GameObject go, bool theirs = false)
        {
            foreach (SkinnedMeshRenderer r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (r.sharedMesh == null || !theirs && !r.sharedMesh.name.StartsWith("IoV_skin") || theirs && !r.enabled) continue;
                Mesh baked = new Mesh();
                r.BakeMesh(baked, true);
                Vector3[] v = baked.vertices;
                Matrix4x4 m = go.transform.worldToLocalMatrix * r.transform.localToWorldMatrix;
                Material[] mats = r.sharedMaterials;
                for (int s = 0; s < baked.subMeshCount; s++)
                {
                    int[] ix = baked.GetIndices(s);
                    if (ix.Length == 0) continue;
                    Vector3 lo = Vector3.one * 1e9f, hi = -Vector3.one * 1e9f;
                    foreach (int i in ix) { Vector3 p = m.MultiplyPoint3x4(v[i]); lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); }
                    note((theirs ? "theirs " : "part ") + (s < mats.Length && mats[s] != null ? mats[s].name : "#" + s) + " x " + lo.x.ToString("F2") + ".." + hi.x.ToString("F2") + " y " + lo.y.ToString("F2") + ".." + hi.y.ToString("F2") + " z " + lo.z.ToString("F2") + ".." + hi.z.ToString("F2"));
                }
                Object.Destroy(baked);
            }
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
