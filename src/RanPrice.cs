using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace IslandsOfValheim
{
    // The tale's third part, Rán's Price (the user's, approved 2026-11-21/22). The Brim Folk are home (the Valhalla
    // tale done: ValhallaPeople.DoneKey); the thing that was cursed, the Heart of the Sea, was Rán's: the light of
    // the hall under the waves, lost in a storm her daughter Kólga raised.
    //
    // Step 1, the call: the first time each player sails the open sea a day or more after the folk came home,
    // Kólga rises from the waves beside their ship (Rán's way: water, no light), the sea round it holds it still
    // a few moments, she speaks and sinks away; from then the Brim ship can't leave its pier (BrimShip), and Sævar
    // sends you to Valhalla. Until the choice is made, Sævar gives a lost Heart again (the waves bring it back to
    // him: the sea can take it, but never keep it).
    //
    // Each client works it out for itself from the world's keys, as Odin's call does.
    class RanPrice : MonoBehaviour
    {
        internal const string DayKey = "iovp3day";          // + the day the folk were first seen home
        internal const string CalledKey = "iovp3called";    // Kólga has called: the Brim ship is held
        internal const string GaveKey = "iovp3gave", KeptKey = "iovp3kept"; // the choice (to come)
        const string CallSeenBase = "iovp3call";            // + the world's id: this player has met her at sea
        static string World { get { return ZNet.instance != null ? ZNet.instance.GetWorldUID().ToString() : ""; } }
        internal static string CallSeenKey { get { return CallSeenBase + World; } }

        internal static bool Called { get { return Story.Key(CalledKey); } }
        internal static bool Chosen { get { return Story.Key(GaveKey) || Story.Key(KeptKey); } }
        internal static bool ShipHeld { get { return Called && !Story.Key(GaveKey); } }

        internal static bool devNow; // iov_p3 call: at the next open sea, tale or not, day or not
        internal static RanPrice Instance;

        float next;
        bool calling;

        void Awake() { Instance = this; }

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + 1f;
            Player player = Player.m_localPlayer;
            ZoneSystem zones = ZoneSystem.instance;
            EnvMan env = EnvMan.instance;
            if (player == null || zones == null || env == null || ZNet.instance == null || calling || player.IsDead()) return;
            if (!devNow && (!Story.Key(ValhallaPeople.DoneKey) || player.HaveSeenTutorial(CallSeenKey))) return;
            if (!devNow && env.GetDay() <= HomeDay(zones, env)) return;
            Ship ship = Ship.GetLocalShip();
            if (!OpenSea(ship)) return;
            devNow = false;
            StartCoroutine(Call(player, ship));
        }

        // The day the folk were first seen home, by anyone (set now if no one has yet).
        static int HomeDay(ZoneSystem zones, EnvMan env)
        {
            int found = int.MaxValue;
            foreach (string key in zones.GetGlobalKeys())
            {
                if (!key.StartsWith(DayKey)) continue;
                int day;
                if (int.TryParse(key.Substring(DayKey.Length).Trim(), out day)) found = Mathf.Min(found, day);
            }
            if (found != int.MaxValue) return found;
            int today = env.GetDay();
            zones.SetGlobalKey(DayKey + today);
            Plugin.Log.LogInfo("Rán's price: the Brim Folk seen home on day " + today + "; Kólga calls from the next day, at sea");
            return today;
        }

        // Under way on the open sea: deep water all about, the ship moving.
        static bool OpenSea(Ship ship)
        {
            if (ship == null || WorldGenerator.instance == null) return false;
            Rigidbody body = ship.GetComponent<Rigidbody>();
            if (body == null || new Vector2(body.velocity.x, body.velocity.z).magnitude < 2f) return false;
            Vector3 p = ship.transform.position;
            float water = ZoneSystem.instance.m_waterLevel;
            if (WorldGenerator.instance.GetBiome(p) != Heightmap.Biome.Ocean) return false;
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                Vector3 q = p + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 60f;
                if (WorldGenerator.instance.GetHeight(q.x, q.z) > water - 10f) return false;
            }
            return WorldGenerator.instance.GetHeight(p.x, p.z) < water - 12f;
        }

        // ---- the call ----

        // sea-green, see-through (2.1.10's 0.5/0.95/0.88 at 0.42 came out a bright, near-solid cyan: the user's photos)
        // (2.1.12, a pale shape only, read as a man to the user: now her face, hair and dress show, washed in the
        // sea's colour; KolgaColour's alpha is how see-through she is)
        static readonly Color KolgaColour = new Color(0.5f, 0.86f, 0.82f, 0.5f);
        const float Rise = 2.6f, Hold = 6f, LineTime = 5.5f;
        // her going (2.1.11's burst of splashes and straight sinking looked poor, the user said, and had no sound
        // of its own): she turns to the open sea and walks off over the water, her steps splashing, wading lower
        // and paler with each, then goes under with a plunge (the game's own player-sized water sounds and
        // splashes: a swimmer's steps, a fall into the sea). The water doesn't hide what's under it (she's drawn
        // after it), so she fades as she goes down: slowly (2.1.12's 0.8 s seemed to the user to wink out).
        const float Turn = 0.6f, Walk = 4f, Plunge = 2.6f, Leave = Turn + Walk + Plunge + 0.3f, Pace = 1.3f;
        const float FoamEvery = 1.4f, FoamPoints = 10;
        static readonly string[] KolgaCall = { "$iov_p3_kolga1", "$iov_p3_kolga2", "$iov_p3_kolga3" };

        Ship heldShip;
        float holdUntil;

        internal static SpiritHuman.Look Kolga()
        {
            // a woman in a long plain dress, her hair loose: drawn as a shape of sea-water only (2.1.10's mage robe,
            // with its fur collar, made her a bulky bell)
            // (her hair long and loose to her shoulders: Hair28, picked from iov_p3 looks, 2.1.13; Hair20 read as a
            // shaved head from above)
            return new SpiritHuman.Look { Model = 1, Hair = "Hair28", Chest = "ArmorDress1" };
        }

        IEnumerator Call(Player player, Ship ship)
        {
            calling = true;
            Story.Set(CalledKey);
            Plugin.Log.LogInfo("Rán's price: Kólga calls at sea (the Brim ship is held from now)");
            float water = ZoneSystem.instance.m_waterLevel;
            Bounds b = ValhallaGifts.ShipBounds(ship);
            // off her bow on the right, a little ahead: where the one at the helm looks
            Vector3 local = new Vector3(b.extents.x + 4.5f, 0f, b.center.z + b.extents.z + 2.5f);
            Vector3 at = ship.transform.TransformPoint(local);
            at.y = water - 2f;
            SpiritHuman.NextTint = KolgaColour;
            SpiritHuman her = SpiritHuman.MakeLocal(Kolga(), SpiritHuman.Stand, "", SpiritHuman.GhostSoft, null, at, Quaternion.identity);
            SpiritHuman.NextTint = null; // (taken by her as she's made; never left for the next one)
            if (her != null) her.Fade(0f); // (and up out of the sea she comes into sight slowly: 2.1.12's popped in)
            BossKit.Effect("vfx_WaterImpact_Karve", new Vector3(at.x, water, at.z));
            // the sea round the ship holds it (its owner's client does: FixedUpdate)
            heldShip = ship;
            holdUntil = Time.time + Rise + Hold;
            float ring = Mathf.Max(b.extents.z, b.extents.x) + 3f, nextFoam = 0.4f;
            int said = 0, steps = 0;
            bool plunged = false;
            float total = Rise + KolgaCall.Length * LineTime;
            Vector3 away = Vector3.forward, toYou = Vector3.forward; // (she goes from the ship out to sea, past where she stood)
            for (float t = 0f; t < total + Leave; t += Time.deltaTime)
            {
                if (ship != null && t <= total) at = ship.transform.TransformPoint(local);
                bool leaving = t > total;
                float l = t - total; // (time since she began to go)
                float walked = leaving ? Mathf.Clamp(l - Turn, 0f, Walk) : 0f, w = walked / Walk;
                float under = leaving ? Mathf.Clamp01((l - Turn - Walk) / Plunge) : 0f;
                Vector3 now = at + away * (walked * Pace);
                // up from under the waves to stand on them; going, lower with each step, then under
                float y = water - 2f + 2.05f * Mathf.SmoothStep(0f, 1f, t / Rise) - (leaving ? w * 0.8f + under * 1.6f : 0f);
                if (her != null)
                {
                    if (!leaving) { toYou = player != null ? player.transform.position - at : Vector3.forward; toYou.y = 0f; }
                    Vector3 face = leaving ? Vector3.Slerp(toYou.sqrMagnitude > 0.01f ? toYou.normalized : away, away, Mathf.Clamp01(l / Turn)) : toYou;
                    her.transform.SetPositionAndRotation(new Vector3(now.x, y, now.z), Quaternion.LookRotation(face.sqrMagnitude > 0.01f ? face : Vector3.forward));
                    her.walking = leaving && l > Turn && l < Turn + Walk + Plunge * 0.6f ? Pace : 0f;
                    her.Fade(leaving ? (1f - 0.3f * w) * (1f - Mathf.SmoothStep(0f, 1f, under)) : Mathf.SmoothStep(0f, 1f, (t - 0.4f) / (Rise - 0.4f)));
                    Camera cam = Utils.GetMainCamera();
                    her.Detail(cam != null ? Vector3.Distance(cam.transform.position, her.transform.position) : 10f);
                }
                // the sea holding the ship: the waves break all round it at once, again and again (2.1.10's broke
                // one place after another, out of step), and once more, wider, as it lets go
                if (ship != null && t >= nextFoam && t < Rise + Hold + 0.5f)
                {
                    bool last = t + FoamEvery >= Rise + Hold + 0.5f;
                    nextFoam = t + FoamEvery;
                    Vector3 c = ship.transform.TransformPoint(b.center);
                    float r = last ? ring + 2.5f : ring, turn = t * 20f;
                    for (int i = 0; i < FoamPoints; i++)
                    {
                        float a = (turn + i * 360f / FoamPoints) * Mathf.Deg2Rad;
                        BossKit.Effect("vfx_WaterImpact_Karve", new Vector3(c.x + Mathf.Sin(a) * r, water, c.z + Mathf.Cos(a) * r));
                    }
                }
                // her words, one after another, once she's up
                if (t >= Rise + said * LineTime && said < KolgaCall.Length)
                {
                    RanVoice.Say(player, KolgaCall[said], LineTime - 0.3f);
                    said++;
                }
                // going: which way (from the ship out to sea, past her), fixed as she turns
                if (leaving && t - Time.deltaTime <= total)
                {
                    away = ship != null ? at - ship.transform.TransformPoint(b.center) : Vector3.forward;
                    away.y = 0f;
                    away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward;
                }
                // her steps on the water, and then the plunge
                if (leaving && l > Turn && l < Turn + Walk + Plunge * 0.6f && l - Turn >= steps * 0.5f)
                {
                    steps++;
                    LocalFx("fx_footstep_water", new Vector3(now.x, water, now.z));
                }
                if (leaving && !plunged && l >= Turn + Walk)
                {
                    plunged = true;
                    LocalFx("fx_land_water", new Vector3(now.x, water, now.z));
                    BossKit.Effect("vfx_WaterImpact_Karve", new Vector3(now.x, water, now.z));
                }
                yield return null;
            }
            if (her != null) Destroy(her.gameObject);
            heldShip = null;
            if (player != null && player == Player.m_localPlayer)
            {
                player.SetSeenTutorial(CallSeenKey);
                Page(player);
            }
            calling = false;
        }

        // A game effect (its look and sound) shown here only, gone again in a while.
        static void LocalFx(string name, Vector3 at)
        {
            // (a player's own water steps and fall aren't in the game's list of networked things, so 2.1.12 found
            // none of them there and played nothing: looked for among all the game's loaded things too)
            GameObject prefab = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(name) : null;
            if (prefab == null) prefab = Jotunn.Managers.PrefabManager.Instance.GetPrefab(name);
            if (prefab == null) { Plugin.Log.LogWarning("Rán's price: no " + name); return; }
            GameObject go;
            ZNetView.m_forceDisableInit = true;
            try { go = Instantiate(prefab, at, Quaternion.identity); }
            finally { ZNetView.m_forceDisableInit = false; }
            Destroy(go, 8f);
        }

        // The page, in the compendium, and shown till it's closed (E or Esc): the game's own showing closes it
        // once you're 3 m from where it opened, at once on a ship under way (2.1.10).
        static void Page(Player player)
        {
            player.AddKnownText("$iov_p3_page", "$iov_p3_page_text");
            if (TextViewer.instance != null) TextViewer.instance.ShowText(TextViewer.Style.Rune, "$iov_p3_page", "$iov_p3_page_text", false);
        }

        void FixedUpdate()
        {
            if (heldShip == null || Time.time > holdUntil) return;
            ZNetView view = heldShip.GetComponent<ZNetView>();
            Rigidbody body = heldShip.GetComponent<Rigidbody>();
            if (view == null || !view.IsValid() || !view.IsOwner() || body == null) return;
            float keep = Mathf.Clamp01(1f - 5f * Time.fixedDeltaTime);
            Vector3 v = body.velocity;
            body.velocity = new Vector3(v.x * keep, v.y, v.z * keep);
            body.angularVelocity *= keep;
        }

        // ---- Sævar ----

        // What Sævar's spirit says first at his harbour and on his village's pier, once she has called and nothing is
        // chosen yet: the Heart again if you haven't it (the waves brought it back to his shore), else where to go.
        // Null: his own words. (Not in Valhalla: no shore there for the waves to bring it to.)
        internal static string SaevarTalk(Player player, bool inValhalla)
        {
            if (player == null || inValhalla || !Called || Chosen) return null;
            if (!Story.Has(player, Story.BrimHeart))
            {
                Story.Give(player, Story.BrimHeart);
                Plugin.Log.LogInfo("Rán's price: Sævar gives the Heart of the Sea again");
                return "$iov_p3_heart"; // (2.1.10 used the tale's fragment line, "to my shore": the user found it off here)
            }
            player.AddKnownText("$iov_p3_page", "$iov_p3_page_text"); // (a page lost is found again)
            return "$iov_p3_saevar";
        }

        // ---- development ----

        internal static void Dev(string what, Terminal context)
        {
            ZoneSystem zones = ZoneSystem.instance;
            Player player = Player.m_localPlayer;
            if (zones == null) return;
            switch (what)
            {
                case "call":
                    devNow = true;
                    if (player != null) RemoveSeen(player, CallSeenKey);
                    context.AddString("Kólga calls the next moment you're under way on the open sea (deep water, moving).");
                    return;
                case "reset":
                    devNow = false;
                    foreach (string key in new List<string>(zones.GetGlobalKeys()))
                        if (key.StartsWith(DayKey)) zones.RemoveGlobalKey(key);
                    foreach (string key in new[] { CalledKey, GaveKey, KeptKey }) zones.RemoveGlobalKey(key);
                    if (player != null) RemoveSeen(player, CallSeenKey);
                    context.AddString("Rán's price undone: no call yet, the Brim ship free, nothing chosen.");
                    return;
                case "state":
                    break;
                case "looks":
                    if (player != null && Instance != null) Instance.StartCoroutine(Instance.Looks(player, context));
                    return;
                default:
                    context.AddString("iov_p3 call | reset | state | looks");
                    return;
            }
            context.AddString("Rán's price: folk home " + Story.Key(ValhallaPeople.DoneKey) + ", called " + Called + " (you: " + (player != null && player.HaveSeenTutorial(CallSeenKey)) +
                "), ship held " + ShipHeld + ", gave " + Story.Key(GaveKey) + ", kept " + Story.Key(KeptKey) + ", day now " + (EnvMan.instance != null ? EnvMan.instance.GetDay() : -1));
        }

        // (development) Kólga with the game's longest hairs, side by side in front of you, numbered, for two
        // minutes: to choose her hair. Every hair's size goes to the log.
        IEnumerator Looks(Player player, Terminal context)
        {
            List<KeyValuePair<string, float>> hairs = new List<KeyValuePair<string, float>>();
            if (ObjectDB.instance != null)
                foreach (GameObject item in ObjectDB.instance.m_items)
                {
                    if (item == null || !item.name.StartsWith("Hair") || item.name == "HairNone") continue;
                    float longest = 0f;
                    foreach (SkinnedMeshRenderer s in item.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                        if (s.sharedMesh != null) longest = Mathf.Max(longest, s.sharedMesh.bounds.size.y);
                    foreach (MeshFilter f in item.GetComponentsInChildren<MeshFilter>(true))
                        if (f.sharedMesh != null) longest = Mathf.Max(longest, f.sharedMesh.bounds.size.y);
                    hairs.Add(new KeyValuePair<string, float>(item.name, longest));
                }
            hairs.Sort((a, b) => b.Value.CompareTo(a.Value));
            foreach (KeyValuePair<string, float> h in hairs) Plugin.Log.LogInfo("Kólga's hair: " + h.Key + " is " + h.Value.ToString("F2") + " m tall");
            List<string> pick = new List<string>();
            foreach (KeyValuePair<string, float> h in hairs) if (pick.Count < 6 && !h.Key.Contains("_")) pick.Add(h.Key);
            if (!pick.Contains("Hair20")) pick.Add("Hair20");
            Vector3 ahead = player.transform.forward;
            ahead.y = 0f;
            ahead = ahead.sqrMagnitude > 0.01f ? ahead.normalized : Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, ahead);
            List<SpiritHuman> shown = new List<SpiritHuman>();
            for (int i = 0; i < pick.Count; i++)
            {
                Vector3 p = player.transform.position + ahead * 6f + side * ((i - (pick.Count - 1) * 0.5f) * 2.2f);
                p = BossKit.Ground(p + Vector3.up * 3f) ?? p;
                SpiritHuman.Look look = Kolga();
                look.Hair = pick[i];
                SpiritHuman.NextTint = KolgaColour;
                SpiritHuman her = SpiritHuman.MakeLocal(look, SpiritHuman.Stand, "", SpiritHuman.GhostSoft, null, p, Quaternion.LookRotation(-ahead));
                SpiritHuman.NextTint = null;
                if (her != null) shown.Add(her);
            }
            context.AddString("Kólga's hairs, left to right: " + string.Join(", ", pick.ToArray()) + " (two minutes)");
            float nextLabel = 2f;
            for (float t = 0f; t < 120f; t += Time.deltaTime)
            {
                Camera cam = Utils.GetMainCamera();
                bool label = t >= nextLabel;
                if (label) nextLabel = t + 9f;
                for (int i = 0; i < shown.Count; i++)
                {
                    if (shown[i] == null) continue;
                    shown[i].Detail(cam != null ? Vector3.Distance(cam.transform.position, shown[i].transform.position) : 10f);
                    if (label && Chat.instance != null) Chat.instance.SetNpcText(shown[i].gameObject, Vector3.up * 2.3f, 30f, 10f, "", (i + 1).ToString(), false);
                }
                yield return null;
            }
            foreach (SpiritHuman her in shown) if (her != null) Destroy(her.gameObject);
        }

        static void RemoveSeen(Player player, string key)
        {
            HashSet<string> seen = HarmonyLib.Traverse.Create(player).Field("m_shownTutorials").GetValue<HashSet<string>>();
            if (seen != null) seen.Remove(key);
        }
    }

    // The Brim ship at its village's pier (the rebuilt village's): once Kólga has called, until the Heart is
    // given back, the sea keeps it there, breaking against its sides and bow now and then. On each client, near it.
    class BrimShip : MonoBehaviour
    {
        float next;
        bool measured;
        Bounds b;

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + Random.Range(3.5f, 6.5f);
            if (!RanPrice.ShipHeld || ZoneSystem.instance == null) return;
            Camera cam = Utils.GetMainCamera();
            if (cam == null || Vector3.Distance(cam.transform.position, transform.position) > 70f) return;
            if (!measured) { measured = true; b = Measure(); }
            float water = ZoneSystem.instance.m_waterLevel;
            bool longOnX = b.size.x > b.size.z;
            Vector3 along = longOnX ? Vector3.right : Vector3.forward, across = longOnX ? Vector3.forward : Vector3.right;
            float length = longOnX ? b.extents.x : b.extents.z, beam = longOnX ? b.extents.z : b.extents.x;
            // a wave at the bow, and one or two along a side, as if the sea pushed it back to the pier
            List<Vector3> at = new List<Vector3> { b.center + along * (length + 0.8f) };
            int n = Random.Range(1, 3);
            for (int i = 0; i < n; i++)
                at.Add(b.center + along * Random.Range(-length * 0.7f, length * 0.7f) + across * (beam + 0.6f) * (Random.value < 0.5f ? -1f : 1f));
            foreach (Vector3 local in at)
            {
                Vector3 p = transform.TransformPoint(local);
                BossKit.Effect("vfx_WaterImpact_Karve", new Vector3(p.x, water, p.z));
            }
        }

        // Its size in its own space (its meshes).
        Bounds Measure()
        {
            Bounds m = new Bounds(Vector3.zero, new Vector3(4f, 2f, 16f));
            bool any = false;
            Matrix4x4 into = transform.worldToLocalMatrix;
            foreach (MeshRenderer r in GetComponentsInChildren<MeshRenderer>())
            {
                MeshFilter f = r.GetComponent<MeshFilter>();
                if (f == null || f.sharedMesh == null) continue;
                Bounds mb = f.sharedMesh.bounds;
                Matrix4x4 to = into * f.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 c = to.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f)));
                    if (!any) { m = new Bounds(c, Vector3.zero); any = true; }
                    else m.Encapsulate(c);
                }
            }
            // (its mast and yard spread wider than its hull: no wider than its length allows, as ShipBounds)
            if (m.size.x > m.size.z) m.extents = new Vector3(m.extents.x, m.extents.y, Mathf.Min(m.extents.z, Mathf.Max(1f, m.extents.x * 0.35f)));
            else m.extents = new Vector3(Mathf.Min(m.extents.x, Mathf.Max(1f, m.extents.z * 0.35f)), m.extents.y, m.extents.z);
            Plugin.Debug("Brim ship: " + m.size.ToString("F1") + " in its own space");
            return m;
        }
    }
}
