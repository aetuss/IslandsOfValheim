#if IOV_DEV
using System.Collections;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using UnityEngine;

namespace IslandsOfValheim
{
    // Development only (AutoTour's "brimship", in a world whose Brim village stands): the Heart given back, the Brim ship on
    // its round; then rocks, a floe and a leviathan put on that very round, one just ahead of it, and a boat in its way. Its
    // round after must touch nothing (looked at every 2 m with its own hull), nor may the ship as it goes; all undone after.
    // And Rán's knots: three put down near, struck beside each.
    static class BrimShipTour
    {
        internal static IEnumerator Run(string dir, System.Action<string> note)
        {
            Player me = Player.m_localPlayer;
            Vector3 village = Vector3.zero;
            bool found = false;
            foreach (ZoneSystem.LocationInstance i in ZoneSystem.instance.GetLocationList())
                if (i.m_location != null && i.m_location.m_prefabName == IsletBuilder.SpiritsName) { village = i.m_position; found = true; }
            if (!found) { note("no Brim village here"); yield break; }
            me.SetGodMode(true);
            me.SetGhostMode(true);
            Traverse.Create(me).Field("m_debugFly").SetValue(true);
            EnvMan.instance.m_debugTimeOfDay = true;
            EnvMan.instance.m_debugTime = 0.5f;
            EnvMan.instance.m_debugEnv = "Clear";
            me.TeleportTo(village + new Vector3(0f, 45f, 0f), Quaternion.identity, true);
            yield return Wait(25f);
            bool had = Story.Key(RanPrice.GaveKey);
            Story.Set(RanPrice.GaveKey);
            RanPrice.ChoseHere(true);
            BrimShip ship = null;
            for (float t = 0f; t < 40f && (ship == null || ship.Whole <= 0f || ship.Measuring); t += 1f) { yield return Wait(1f); foreach (BrimShip s in Object.FindObjectsOfType<BrimShip>()) ship = s; }
            if (ship == null || ship.Whole <= 0f) { note("FAIL no ship under way"); yield break; }
            note("under way: a round of " + ship.Whole.ToString("F0") + " m, nearest " + ship.Round.ToString("F0") + " m out");
            Touches(ship, "FAIL ", "its first round clear", note);
            yield return Above(dir, "brimship_0_before", village);
            float water = ZoneSystem.instance.m_waterLevel;
            List<GameObject> put = new List<GameObject>();
            string[] kinds = { "Rock_4", "rock4_coast", "ice1", "Leviathan", "Rock_3", "rock4_coast" };
            float[] ahead = { 32f, 110f, 190f, 290f, 380f, 470f };
            for (int i = 0; i < kinds.Length; i++)
            {
                GameObject prefab = ZNetScene.instance.GetPrefab(kinds[i]);
                if (prefab == null) { note("  (no " + kinds[i] + ")"); continue; }
                Vector3 way, p = ship.Ahead(ahead[i], out way);
                GameObject go = Object.Instantiate(prefab, new Vector3(p.x, water - 0.5f, p.z), Quaternion.Euler(0f, i * 50f, 0f));
                put.Add(go);
            }
            Physics.SyncTransforms();
            note(put.Count + " things put on its round, the first 32 m ahead of it");
            bool lay = false;
            for (float t = 0f; t < 20f; t += 0.5f) { yield return Wait(0.5f); if (ship.Held) lay = true; if (lay && !ship.Held && !ship.Measuring) break; }
            note((lay ? "PASS " : "FAIL ") + "it saw what stood ahead and lay to");
            note((!ship.Held ? "PASS " : "FAIL ") + "it goes on again");
            Touches(ship, "PASS ", "its new round, " + ship.Whole.ToString("F0") + " m", note);
            yield return Above(dir, "brimship_1_after", village);
            // along with it: its hull against everything but itself, as it goes
            int hits = 0;
            float went = 0f;
            Vector3 last = ship.transform.position;
            string what = "";
            Time.timeScale = 1f;
            for (float t = 0f; t < 75f; t += 0.25f)
            {
                yield return Wait(0.25f);
                went += Vector3.Distance(ship.transform.position, last);
                last = ship.transform.position;
                string h = Hit(ship, ship.transform.position, ship.transform.rotation, 0f);
                if (h.Length > 0) { hits++; what = h; }
                if (Mathf.Abs(t - 12f) < 0.1f) yield return Side(dir, "brimship_2_passing", ship, village);
            }
            note((hits == 0 && went > 200f ? "PASS " : "FAIL ") + "a minute under way, " + went.ToString("F0") + " m, touching nothing" + (hits > 0 ? " (" + hits + " times: " + what + ")" : ""));
            // a boat left in its way, then taken away
            Vector3 w2, b = ship.Ahead(45f, out w2);
            GameObject boat = Object.Instantiate(ZNetScene.instance.GetPrefab("Karve"), new Vector3(b.x, water, b.z), Quaternion.LookRotation(Vector3.Cross(Vector3.up, w2)));
            lay = false;
            for (float t = 0f; t < 14f && !lay; t += 0.5f) { yield return Wait(0.5f); lay = ship.Held; }
            yield return Wait(4f);
            string touch = Hit(ship, ship.transform.position, ship.transform.rotation, 0f);
            note((lay && touch.Length == 0 ? "PASS " : "FAIL ") + "it waits for a boat in its way (" + Vector3.Distance(boat.transform.position, ship.transform.position).ToString("F0") + " m off)" + touch);
            yield return Side(dir, "brimship_3_waits", ship, village);
            // left lying there: a minute on it goes round it too
            float waited = 0f;
            for (; waited < 85f && ship.Held; waited += 0.5f) yield return Wait(0.5f);
            string near_ = "";
            for (float t = 0f; t < 16f; t += 0.25f) { yield return Wait(0.25f); string h = Hit(ship, ship.transform.position, ship.transform.rotation, 0f); if (h.Length > 0) near_ = h; }
            note((!ship.Held && near_.Length == 0 ? "PASS " : "FAIL ") + "left lying there, it goes round the boat after " + waited.ToString("F0") + " s more" + near_);
            Gone(boat);
            b = ship.Ahead(45f, out w2);
            boat = Object.Instantiate(ZNetScene.instance.GetPrefab("Karve"), new Vector3(b.x, water, b.z), Quaternion.LookRotation(Vector3.Cross(Vector3.up, w2)));
            for (float t = 0f; t < 14f && !ship.Held; t += 0.5f) yield return Wait(0.5f);
            bool lay2 = ship.Held;
            Gone(boat);
            for (float t = 0f; t < 6f && ship.Held; t += 0.5f) yield return Wait(0.5f);
            note((lay2 && !ship.Held ? "PASS " : "FAIL ") + "another boat: it waits, and goes on when it's gone");
            // the rafts
            int rafts = 0, bad = 0;
            foreach (Transform t in Object.FindObjectsOfType<Transform>())
                if (t.name == "IoV_BrimRaft")
                {
                    rafts++;
                    foreach (Collider c in Physics.OverlapBox(new Vector3(t.position.x, water + 1f, t.position.z), new Vector3(2.5f, 1.2f, 3.5f), t.rotation, LayerMask.GetMask("Default", "static_solid", "piece", "terrain", "vehicle"), QueryTriggerInteraction.Ignore))
                        if (!c.transform.IsChildOf(t) && c.GetComponentInParent<Character>() == null) { bad++; note("  a raft touches " + c.name + " of " + c.transform.root.name); break; }
                }
            note((rafts == 3 && bad == 0 ? "PASS " : "FAIL ") + rafts + " rafts at anchor, " + bad + " touching something");
            foreach (GameObject g in put) Gone(g);
            // Rán's knots, struck beside each
            GameObject buoy = ZNetScene.instance.GetPrefab(RanNet.Buoy);
            int broken = 0;
            for (int i = 0; i < 3 && buoy != null; i++)
            {
                GameObject knot = Object.Instantiate(buoy, new Vector3(me.transform.position.x + 6f + i * 4f, water, me.transform.position.z), Quaternion.identity);
                yield return Wait(1f);
                Destructible d = knot.GetComponent<Destructible>();
                for (int h = 0; h < 8 && knot != null && d != null; h++)
                {
                    HitData hit = new HitData();
                    hit.m_damage.m_blunt = 100f;
                    hit.m_point = knot.transform.position;
                    hit.SetAttacker(me);
                    d.Damage(hit);
                    yield return Wait(0.3f);
                }
                if (knot == null) broken++;
            }
            note((broken == 3 ? "PASS " : "FAIL ") + broken + " of 3 knots broken by blows beside them");
            if (!had) ZoneSystem.instance.RemoveGlobalKey(RanPrice.GaveKey);
            RanPrice.ForgetChoice();
        }

        static void Gone(GameObject go) { if (go == null) return; ZNetView v = go.GetComponent<ZNetView>(); if (v != null) { v.ClaimOwnership(); ZNetScene.instance.Destroy(go); } else Object.Destroy(go); }

        static void Touches(BrimShip ship, string unused, string what, System.Action<string> note)
        {
            int hits = 0, looked = 0;
            string first = "";
            for (float d = 0f; d < ship.Whole; d += 2f)
            {
                Vector3 way, p = ship.Ahead(d, out way);
                looked++;
                string h = Hit(ship, new Vector3(p.x, ship.transform.position.y, p.z), Quaternion.LookRotation(way), 0f);
                if (h.Length > 0) { hits++; if (first.Length == 0) first = h; }
            }
            note((hits == 0 ? "PASS " : "FAIL ") + what + ": " + hits + " of " + looked + " places on it touch something" + (hits > 0 ? " (" + first + ")" : ""));
        }

        // Its hull there (a little under its true size), against all that's solid but itself, its crew and the rafts.
        static string Hit(BrimShip ship, Vector3 at, Quaternion turn, float more)
        {
            Vector3 e = ship.Hull;
            float half = Mathf.Max(e.x, e.z) * 0.95f, beam = Mathf.Min(e.x, e.z) * 0.95f + more;
            Quaternion along = Mathf.Approximately(half, e.x * 0.95f) && e.x > e.z && turn == ship.transform.rotation ? turn * Quaternion.Euler(0f, 90f, 0f) : turn;
            foreach (Collider c in Physics.OverlapBox(new Vector3(at.x, ZoneSystem.instance.m_waterLevel + 1f, at.z), new Vector3(beam, 2f, half), along, LayerMask.GetMask("Default", "static_solid", "piece", "terrain", "vehicle"), QueryTriggerInteraction.Ignore))
            {
                if (c.transform.IsChildOf(ship.transform) || c.GetComponentInParent<Character>() != null || c.GetComponentInParent<ItemDrop>() != null) continue;
                return c.name + " of " + c.transform.root.name + " at " + c.transform.position.ToString("F0");
            }
            return "";
        }

        static IEnumerator Above(string dir, string name, Vector3 village)
        {
            Vector3 at = village; at.y = ZoneSystem.instance.m_waterLevel;
            yield return Shoot(dir, name, at + new Vector3(0f, 235f, -60f), at);
        }

        static IEnumerator Side(string dir, string name, BrimShip ship, Vector3 village)
        {
            Vector3 p = ship.transform.position, o = p - village;
            o.y = 0f;
            yield return Shoot(dir, name, p + o.normalized * 34f + Vector3.up * 16f, p);
        }

        static IEnumerator Shoot(string dir, string name, Vector3 from, Vector3 at)
        {
            if (GameCamera.instance != null) GameCamera.instance.enabled = false;
            Camera cam = Utils.GetMainCamera();
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
            yield return Wait(0.4f);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
            yield return Wait(0.5f);
            if (GameCamera.instance != null) GameCamera.instance.enabled = true;
        }

        static IEnumerator Wait(float s) { yield return new WaitForSecondsRealtime(s); }
    }
}
#endif