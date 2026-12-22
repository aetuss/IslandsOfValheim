#if IOV_DEV
using System.Collections;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using UnityEngine;

namespace IslandsOfValheim
{
    // Development only (AutoTour's "landfights"): the four land bosses one by one: a blow of his parried (it counts, he isn't
    // staggered; a vanilla elite's is, to compare), his fight's own music and that it stops, how he falls (his ragdoll in his
    // own body), and what he leaves (his piece of the tale at most). Then every setting's text as F1 shows it.
    static class BossEndTour
    {
        internal static IEnumerator Run(string dir, System.Action<string> note)
        {
            Player me = Player.m_localPlayer;
            if (me == null) { note("no player"); yield break; }
            int failed = 0, passed = 0;
            System.Action<string, bool, string> check = (what, ok, more) => { if (ok) passed++; else failed++; note((ok ? "PASS " : "FAIL ") + what + (more.Length > 0 ? " (" + more + ")" : "")); };
            me.SetGodMode(true);
            EnvMan.instance.m_debugTimeOfDay = true;
            EnvMan.instance.m_debugTime = 0.5f;
            EnvMan.instance.m_debugEnv = "Clear";
            ItemDrop.ItemData shield = me.GetInventory().AddItem("ShieldBronzeBuckler", 1, 3, 0, 0L, "", false, false);
            if (shield != null) me.EquipItem(shield);
            ItemDrop.ItemData sword = me.GetInventory().AddItem("SwordIron", 1, 1, 0, 0L, "", false, false);
            if (sword != null) me.EquipItem(sword);
            yield return new WaitForSecondsRealtime(3f);
            Vector3 stage = me.transform.position;
            Quaternion facing = me.transform.rotation;
            foreach (string who in new[] { "Draugr_Elite", Story.Ketill, Story.Grimr, Story.OrmrBoss, Story.Hafdis })
            {
                bool ours = who != "Draugr_Elite";
                HashSet<ItemDrop> before = new HashSet<ItemDrop>(Object.FindObjectsOfType<ItemDrop>());
                Vector3 at = stage + facing * Vector3.forward * 7f;
                float ground;
                if (ZoneSystem.instance.GetGroundHeight(at, out ground)) at.y = ground + 0.3f;
                Character c = Object.Instantiate(ZNetScene.instance.GetPrefab(who), at, facing * Quaternion.Euler(0f, 180f, 0f)).GetComponent<Character>();
                yield return new WaitForSecondsRealtime(1f);
                BaseAI ai = c.GetComponent<BaseAI>();
                if (ai != null) ai.enabled = false;
                // the parry: as his blow lands on a shield just raised (Humanoid.BlockAttack, the game's own)
                me.transform.SetPositionAndRotation(stage, facing);
                me.SetLookDir(facing * Vector3.forward);
                HitData hit = new HitData();
                hit.m_damage.m_slash = 20f;
                hit.m_dir = facing * Vector3.back;
                hit.m_point = me.GetCenterPoint();
                hit.m_blockable = true;
                hit.m_pushForce = 10f;
                hit.SetAttacker(c);
                Traverse.Create(me).Field("m_blocking").SetValue(true);
                Traverse.Create(me).Field("m_blockTimer").SetValue(0.05f);
                bool blocked = Traverse.Create(me).Method("BlockAttack", new object[] { hit, c }).GetValue<bool>();
                yield return new WaitForSecondsRealtime(0.6f);
                bool staggers = c != null && c.IsStaggering();
                if (ours) check(who + ": a parry holds his blow and doesn't stagger him", blocked && !staggers, "held " + blocked + ", staggered " + staggers);
                else check("a vanilla elite's parried blow staggers it (the test's own measure)", blocked && staggers, "held " + blocked + ", staggered " + staggers);
                Traverse.Create(me).Field("m_blocking").SetValue(false);
                if (ours)
                {
                    HitData scratch = new HitData();
                    scratch.m_damage.m_damage = c.GetMaxHealth() * 0.05f;
                    scratch.m_point = c.GetCenterPoint();
                    scratch.SetAttacker(me);
                    c.Damage(scratch);
                    string plays = "";
                    for (float t = 0f; t < 12f && !plays.StartsWith("iov_fight_"); t += 1f) { yield return new WaitForSecondsRealtime(1f); plays = Playing(); }
                    check(who + ": his fight's own music", plays == "iov_fight_" + who.Replace("IoV_", "").ToLowerInvariant(), plays);
                }
                Vector3 fell = c.transform.position;
                HitData end = new HitData();
                end.m_damage.m_damage = c.GetMaxHealth() * 20f;
                end.m_point = c.GetCenterPoint();
                end.m_dir = facing * Vector3.forward;
                end.SetAttacker(me);
                c.Damage(end);
                yield return new WaitForSecondsRealtime(0.7f);
                Ragdoll body = null;
                foreach (Ragdoll r in Object.FindObjectsOfType<Ragdoll>()) if (Vector3.Distance(r.transform.position, fell) < 15f) body = r;
                string worn = "none";
                if (body != null) { worn = ""; foreach (SkinnedMeshRenderer r in body.GetComponentsInChildren<SkinnedMeshRenderer>(false)) if (r.enabled && r.sharedMesh != null) worn += r.sharedMesh.name + " "; }
                if (ours) check(who + ": falls in his own body, nothing of the game's on it", worn.Trim().StartsWith("IoV_skin_") && worn.Trim().IndexOf(' ') < 0, worn);
                if (ours)
                {
                    if (GameCamera.instance != null) GameCamera.instance.enabled = false;
                    Camera cam = Utils.GetMainCamera();
                    foreach (float wait in new[] { 0.5f, 1.6f })
                    {
                        yield return new WaitForSecondsRealtime(wait);
                        Vector3 look = body != null ? BodyMiddle(body) : fell;
                        Vector3 from = look + facing * new Vector3(3.2f, 2.6f, -4.2f);
                        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(look - from));
                        yield return null;
                        ScreenCapture.CaptureScreenshot(Path.Combine(dir, "fall_" + who + "_" + (wait < 1f ? "a" : "b") + ".png"));
                        yield return new WaitForSecondsRealtime(0.5f);
                    }
                    if (GameCamera.instance != null) GameCamera.instance.enabled = true;
                }
                yield return new WaitForSecondsRealtime(9f);
                List<string> left = new List<string>();
                int count = 0;
                foreach (ItemDrop d in Object.FindObjectsOfType<ItemDrop>())
                    if (d != null && !before.Contains(d) && Vector3.Distance(d.transform.position, fell) < 40f)
                    {
                        left.Add(Utils.GetPrefabName(d.gameObject) + " x" + d.m_itemData.m_stack);
                        count++;
                        if (d.GetComponent<ZNetView>() != null) { d.GetComponent<ZNetView>().ClaimOwnership(); ZNetScene.instance.Destroy(d.gameObject); }
                    }
                if (ours)
                {
                    bool only = true;
                    foreach (string l in left) if (!l.StartsWith("IoV_")) only = false;
                    check(who + ": leaves only his piece of the tale, or nothing", only && count <= 1, count == 0 ? "nothing" : string.Join(", ", left.ToArray()));
                    string after = Playing();
                    for (float t = 0f; t < 14f && after.StartsWith("iov_fight_"); t += 1f) { yield return new WaitForSecondsRealtime(1f); after = Playing(); }
                    check(who + ": his music ends with him", !after.StartsWith("iov_fight_"), after);
                }
            }
            foreach (BepInEx.Configuration.ConfigDefinition d in Plugin.Instance.Config.Keys)
                note("F1 " + d.Section + " / " + d.Key + ": " + Plugin.Instance.Config[d].Description.Description.Replace("\n", " / "));
            note("---- " + passed + " passed, " + failed + " failed ----");
        }

        static Vector3 BodyMiddle(Ragdoll r)
        {
            Rigidbody[] all = r.GetComponentsInChildren<Rigidbody>();
            if (all.Length == 0) return r.transform.position;
            Vector3 sum = Vector3.zero;
            foreach (Rigidbody b in all) sum += b.worldCenterOfMass;
            return sum / all.Length;
        }

        static string Playing()
        {
            object now = Traverse.Create(MusicMan.instance).Field("m_currentMusic").GetValue(), queued = Traverse.Create(MusicMan.instance).Field("m_queuedMusic").GetValue();
            MusicMan.NamedMusic m = (queued ?? now) as MusicMan.NamedMusic;
            return m != null ? m.m_name : "none";
        }
    }
}
#endif