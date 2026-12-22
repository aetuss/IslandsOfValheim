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
        // What was chosen: the world's keys, or what this client chose a moment ago, till its key comes back from the
        // server (on a client a key set isn't there at once: kept there, everyone kept their unchosen words, the
        // Fable review of 2026-11-25 found). Given wins over kept (two choosing at once could set both).
        static int choseHere; // (1 given, 2 kept; in the world choseIn)
        static string choseIn = "";
        internal static void ChoseHere(bool gave) { choseHere = gave ? 1 : 2; choseIn = World; }
        internal static void ForgetChoice() { choseHere = 0; } // (development: the choice undone)
        static int Here { get { return choseHere != 0 && choseIn == World ? choseHere : 0; } }
        internal static bool Gave { get { return Story.Key(GaveKey) || Here == 1; } }
        internal static bool Kept { get { return !Gave && (Story.Key(KeptKey) || Here == 2); } }
        internal static bool Chosen { get { return Gave || Kept; } }
        internal static bool ShipHeld { get { return Called && !Gave; } }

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
            Rigidbody afloat;
            ZNetView itsView;
            Transform ship = Vessel.Local(out afloat, out itsView); // (ValheimRAFT's boats too)
            bool openSea = OpenSea(ship, afloat);
            SeasonsCompat.Tell(player);
            // step 3: Kólga, once Hermóðr has sent you; and where she went down, the whirlpool (and its page)
            Kolga.Watch(player, ship, openSea && !calling);
            Pool(player);
            RanChoice.Tick(player); // (step 5: the Heart awake where it was kept)
            if (!devNow && (!Story.Key(ValhallaPeople.DoneKey) || player.HaveSeenTutorial(CallSeenKey))) return;
            if (!devNow && env.GetDay() <= HomeDay(zones, env)) return;
            if (!openSea) return;
            devNow = false;
            StartCoroutine(Call(player, ship, afloat, itsView));
        }

        // ---- step 3's end: the whirlpool ----

        Whirlpool pool;
        Minimap.PinData pin;

        void Unpin()
        {
            if (pin != null && Minimap.instance != null) Minimap.instance.RemovePin(pin);
            pin = null;
        }
        float doneSeenAt = -1f;
        const string KolgaBase = "iovp3kolga"; // + the world's id: this player has the page of her

        void Pool(Player player)
        {
            if (!Kolga.Done) { if (pool != null) { Destroy(pool.gameObject); pool = null; } Unpin(); doneSeenAt = -1f; return; }
            // her page, a while after she's gone (her last words read first)
            if (!Seen(player, KolgaBase))
            {
                if (doneSeenAt < 0f) doneSeenAt = Time.time;
                else if (Time.time - doneSeenAt > 14f && !TextViewerOpen()) { See(player, KolgaBase); Page(player); }
            }
            Vector3 at;
            if (!Kolga.PoolAt(out at)) return;
            // (one pin: 2.1.34 left the last one on the map when she was called again, and the user saw two)
            if (pin != null && Utils.DistanceXZ(pin.m_pos, at) > 1f) Unpin();
            if (pin == null && Minimap.instance != null) pin = AddPin(at, Localization.instance.Localize("$iov_p3_pool"), Icons.Whirlpool);
            if (pool != null && Utils.DistanceXZ(pool.transform.position, at) > 1f) { Destroy(pool.gameObject); pool = null; } // (moved: iov_p3)
            bool near = Utils.DistanceXZ(player.transform.position, at) < 600f;
            if (near) AegirWay.Watch(player, at); // (swimming into its heart: down to Ægir's hall, or thrown back)
            if (near && pool == null) pool = Whirlpool.Make(at);
            else if (!near && pool != null) { Destroy(pool.gameObject); pool = null; }
        }

        // A pin on this player's map, not kept with it (it's put back each time: the world's key says where). By
        // reflection: the game's AddPin has a last, defaulted argument of a type from an assembly the build doesn't
        // reference.
        static readonly System.Reflection.MethodInfo addPin = HarmonyLib.AccessTools.Method(typeof(Minimap), "AddPin");

        // (an icon of its own, when given: the game draws a pin's m_icon when it first shows it)
        static Minimap.PinData AddPin(Vector3 at, string label, Sprite icon = null)
        {
            if (addPin == null || Minimap.instance == null) return null;
            System.Reflection.ParameterInfo[] ps = addPin.GetParameters();
            object[] args = new object[ps.Length];
            for (int i = 0; i < ps.Length; i++) args[i] = ps[i].HasDefaultValue ? ps[i].DefaultValue : (ps[i].ParameterType.IsValueType ? System.Activator.CreateInstance(ps[i].ParameterType) : null);
            if (ps.Length > 0) args[0] = at;
            if (ps.Length > 1) args[1] = Minimap.PinType.Icon3;
            if (ps.Length > 2) args[2] = label;
            if (ps.Length > 3) args[3] = false; // (not saved)
            if (ps.Length > 4) args[4] = false; // (not checked off)
            try
            {
                Minimap.PinData made = addPin.Invoke(Minimap.instance, args) as Minimap.PinData;
                if (made != null && icon != null) made.m_icon = icon; // (before the map first draws it)
                return made;
            }
            catch (System.Exception e) { Plugin.Log.LogWarning("Rán's price: the whirlpool's pin: " + (e.InnerException ?? e).Message); return null; }
        }

        static bool TextViewerOpen() { return TextViewer.instance != null && TextViewer.instance.IsVisible(); }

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

        // The tale's next step is out at sea, for this player: her call, her coming, or the way down where she went.
        internal static bool WaitsAtSea(Player player)
        {
            if (player == null || ZoneSystem.instance == null || EnvMan.instance == null || Chosen) return false;
            if (Story.Key(ToldKey)) return true;
            return Story.Key(ValhallaPeople.DoneKey) && !player.HaveSeenTutorial(CallSeenKey) && EnvMan.instance.GetDay() > HomeDay(ZoneSystem.instance, EnvMan.instance);
        }

        // Under way on the open sea: deep water all about, the ship moving.
        static bool OpenSea(Transform ship, Rigidbody body)
        {
            if (ship == null || WorldGenerator.instance == null) return false;
            if (body == null || new Vector2(body.velocity.x, body.velocity.z).magnitude < 2f) return false;
            Vector3 p = ship.position;
            float water = ZoneSystem.instance.m_waterLevel;
            if (WorldGenerator.instance.GetBiome(p) != Heightmap.Biome.Ocean) return false;
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                Vector3 q = p + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 60f;
                if (SeaFloor(q.x, q.z) > water - 10f) return false;
            }
            return SeaFloor(p.x, p.z) < water - 12f;
        }

        // The ground under the sea there: the world's, or higher where something stands on it that the world's
        // height doesn't know (the mod's own islets, on the game's terrain or built: the user's, 2026-11-25: Kólga
        // could have come up by the Brim village's shore).
        static int floorMask;

        internal static float SeaFloor(float x, float z)
        {
            float ground = WorldGenerator.instance.GetHeight(x, z);
            if (floorMask == 0) floorMask = LayerMask.GetMask("terrain", "static_solid");
            RaycastHit hit;
            if (Physics.Raycast(new Vector3(x, ZoneSystem.instance.m_waterLevel + 400f, z), Vector3.down, out hit, 1000f, floorMask, QueryTriggerInteraction.Ignore))
                ground = Mathf.Max(ground, hit.point.y);
            return ground;
        }

        // ---- the call ----

        // sea-green, see-through (2.1.10's 0.5/0.95/0.88 at 0.42 came out a bright, near-solid cyan: the user's photos)
        // (2.1.12, a pale shape only, read as a man to the user: now her face, hair and dress show, washed in the
        // sea's colour; KolgaColour's alpha is how see-through she is)
        internal static readonly Color KolgaColour =new Color(0.5f, 0.86f, 0.82f, 0.5f);
        const float Rise = 2.6f, Hold = 6f, LineTime = 5.5f;
        // her going (2.1.11's burst of splashes and straight sinking looked poor, the user said, and had no sound
        // of its own): she turns to the open sea and walks off over the water, her steps splashing, wading lower
        // and paler with each, then goes under with a plunge (the game's own player-sized water sounds and
        // splashes: a swimmer's steps, a fall into the sea). The water doesn't hide what's under it (she's drawn
        // after it), so she fades as she goes down: slowly (2.1.12's 0.8 s seemed to the user to wink out).
        const float Turn = 0.6f, Walk = 4f, Plunge = 2.6f, Leave = Turn + Walk + Plunge + 0.3f, Pace = 1.3f;
        const float FoamEvery = 1.4f, FoamPoints = 10;
        static readonly string[] KolgaCall = { "$iov_p3_kolga1", "$iov_p3_kolga2", "$iov_p3_kolga3" };

        Rigidbody heldShip;
        ZNetView heldView;
        float holdUntil;

        internal static SpiritHuman.Look KolgaLook()
        {
            // a woman in a long plain dress, her hair loose: drawn as a shape of sea-water only (2.1.10's mage robe,
            // with its fur collar, made her a bulky bell)
            // (her hair long and loose to her shoulders: Hair28, picked from iov_p3 looks, 2.1.13; Hair20 read as a
            // shaved head from above)
            return new SpiritHuman.Look { Model = 1, Hair = "Hair28", Chest = "ArmorDress1" };
        }

        IEnumerator Call(Player player, Transform ship, Rigidbody afloat, ZNetView itsView)
        {
            calling = true;
            Story.Set(CalledKey);
            Plugin.Log.LogInfo("Rán's price: Kólga calls at sea (the Brim ship is held from now)");
            float water = ZoneSystem.instance.m_waterLevel;
            Bounds b = Vessel.Size(ship);
            // off her bow on the right, a little ahead: where the one at the helm looks
            Vector3 local = new Vector3(b.extents.x + 4.5f, 0f, b.center.z + b.extents.z + 2.5f);
            Vector3 at = ship.transform.TransformPoint(local);
            at.y = water - 2f;
            SpiritHuman.NextTint = KolgaColour;
            SpiritHuman her = SpiritHuman.MakeLocal(KolgaLook(), SpiritHuman.Stand, "", SpiritHuman.GhostSoft, null, at, Quaternion.identity);
            SpiritHuman.NextTint = null; // (taken by her as she's made; never left for the next one)
            if (her != null) her.Fade(0f); // (and up out of the sea she comes into sight slowly: 2.1.12's popped in)
            BossKit.Effect("vfx_WaterImpact_Karve", new Vector3(at.x, water, at.z));
            // the sea round the ship holds it (its owner's client does: FixedUpdate)
            heldShip = afloat;
            heldView = itsView;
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
            heldView = null;
            if (player != null && player == Player.m_localPlayer)
            {
                player.SetSeenTutorial(CallSeenKey);
                Page(player);
            }
            calling = false;
        }

        // A game effect (its look and sound) shown here only, gone again in a while.
        internal static void LocalFx(string name, Vector3 at)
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
            WritePage(player);
            if (TextViewer.instance != null) TextViewer.instance.ShowText(TextViewer.Style.Rune, "$iov_p3_page", PageText(player), false);
        }

        // One page for the whole of it, growing as it goes (each step's paragraph after the last), written anew
        // each time (the game itself only adds a page that isn't there yet: BragiSaga does the same).
        static readonly System.Reflection.FieldInfo knownTexts = HarmonyLib.AccessTools.Field(typeof(Player), "m_knownTexts");

        static string PageText(Player player)
        {
            string text = "$iov_p3_page_text";
            if (Seen(player, MetBase)) text += "\n\n$iov_p3_page_hermod";
            if (Seen(player, Echo1Base)) text += "\n\n$iov_p3_page_echo1";
            if (Seen(player, Echo2Base)) text += "\n\n$iov_p3_page_echo2";
            if (Seen(player, KolgaBase)) text += "\n\n$iov_p3_page_kolga";
            // (the choice, as it was made: the user's, 2026-11-22)
            if (Chosen) text += Gave ? "\n\n$iov_p3_page_gave" : "\n\n$iov_p3_page_kept";
            return text;
        }

        internal static void WritePage(Player player)
        {
            string text = PageText(player);
            Dictionary<string, string> known = knownTexts != null ? knownTexts.GetValue(player) as Dictionary<string, string> : null;
            string had;
            if (known != null && known.TryGetValue("$iov_p3_page", out had)) { if (had != text) known["$iov_p3_page"] = text; }
            else player.AddKnownText("$iov_p3_page", text);
        }

        // ---- step 2: Hermóðr, and the echoes ----

        // Each player's own, in this world: met him; seen each echo; heard what they mean.
        const string MetBase = "iovp3met", Echo1Base = "iovp3echo1", Echo2Base = "iovp3echo2", ToldBase = "iovp3told";
        internal const string ToldKey = "iovp3hermodtold"; // (the world's: someone has been sent out to Kólga)
        // The Heart given: the brother home (the user's, 2026-11-25). Each player's own: seen him rise by the memorial,
        // spoken to the mourner, to the brother. The world's: the two gone to their kept places at the hall's table.
        internal const string RoseBase = "iovp3brotherrose", MournerBase = "iovp3homem", BrotherBase = "iovp3homeb";
        internal const string LeftBase = "iovp3brotherleft"; // (each player's own: seen him leave the sea floor, going home)
        internal const string TableKey = "iovp3hometable";

        internal static bool Seen(Player player, string key) { return player != null && player.HaveSeenTutorial(key + World); }
        internal static void See(Player player, string key) { if (player != null) player.SetSeenTutorial(key + World); }
        internal static void Unsee(Player player, string key) { if (player != null) RemoveSeen(player, key + World); }

        static readonly string[] HermodMeets = { "$iov_p3_hermod1", "$iov_p3_hermod2", "$iov_p3_hermod3", "$iov_p3_hermod4" };
        static readonly string[] HermodTells = { "$iov_p3_hermod_after1", "$iov_p3_hermod_after2", "$iov_p3_hermod_after3" };
        static readonly string[] HermodIdle = { "$iov_p3_hermod_idle1", "$iov_p3_hermod_idle2", "$iov_p3_hermod_idle3", "$iov_p3_hermod_idle4" };
        static readonly string[] HermodWares = { "$iov_p3_hermod_wares1", "$iov_p3_hermod_wares2", "$iov_p3_hermod_wares3" };
        static int idleTurn, waresTurn;
        static bool hermodSpeaking;
        const float HermodLine = 6.5f;

        // Talking to him: the first time, who he is and where to go; then, till the echoes are seen, where next;
        // once they are, what they mean (and Kólga waits at sea); after that his own words of the road, now and
        // then where to go. The alt use key: his store.
        internal static void HermodTalk(Player player, ValhallaSpeaker him, bool alt)
        {
            if (player == null || him == null) return;
            if (alt)
            {
                Trader store = him.GetComponentInChildren<Trader>(true);
                if (store != null && StoreGui.instance != null) StoreGui.instance.Show(store);
                him.Say(HermodWares[waresTurn++ % HermodWares.Length]); // (a word of his goods, the user asked)
                return;
            }
            if (hermodSpeaking) return;
            if (!Seen(player, MetBase)) { Plugin.Instance.StartCoroutine(HermodSays(player, him, HermodMeets, MetBase)); return; }
            if (!Seen(player, Echo1Base)) { him.Say("$iov_p3_hermod4"); return; }
            if (!Seen(player, Echo2Base)) { him.Say("$iov_p3_hermod_next"); return; }
            if (!Seen(player, ToldBase)) { Plugin.Instance.StartCoroutine(HermodSays(player, him, HermodTells, ToldBase)); return; }
            string after = AfterChoice(player, "hermod");
            if (after != null) { him.Say(after); return; }
            // (now and then where to go, while Kólga still waits at sea)
            him.Say(idleTurn % 3 == 2 && !Kolga.Done ? "$iov_p3_hermod_after3" : HermodIdle[idleTurn % HermodIdle.Length]);
            idleTurn++;
        }

        // His words one after the other, each read before the next; what they told you is kept once all are said
        // (left, it's told again next time), with the page.
        static IEnumerator HermodSays(Player player, ValhallaSpeaker him, string[] lines, string done)
        {
            hermodSpeaking = true;
            try
            {
                foreach (string line in lines)
                {
                    if (him == null || player == null) yield break;
                    him.Say(line, HermodLine + 0.5f);
                    yield return new WaitForSeconds(HermodLine);
                }
                See(player, done);
                if (done == ToldBase) Story.Set(ToldKey);
                if (done == MetBase) Page(player);
                Plugin.Log.LogInfo("Rán's price: Hermóðr has told " + (done == MetBase ? "who he is" : "what the echoes mean (Kólga waits at sea)"));
            }
            finally { hermodSpeaking = false; }
        }

        // ---- the echoes ----

        // Whether this echo can show itself to this player now: Hermóðr met, this one not yet seen, and the first
        // before the second.
        internal static bool EchoDue(Player player, int which)
        {
            if (player == null || !Called || Chosen || !Seen(player, MetBase)) return false;
            if (which == 1) return !Seen(player, Echo1Base);
            return Seen(player, Echo1Base) && !Seen(player, Echo2Base);
        }

        internal static bool echoing;
        // (2.5 s, 2.1.15, seemed to the user to end them at once: slower, and eased)
        const float EchoLine = 5.8f, EchoFade = 4.5f;

        static float FadingOut(float t) { return 1f - Mathf.SmoothStep(0f, 1f, t / EchoFade); }
        static readonly string[] HafdisEcho = { "$iov_p3_echo1_1", "$iov_p3_echo1_2", "$iov_p3_echo1_3", "$iov_p3_echo1_4" };
        static readonly string[] OrmrEcho = { "$iov_p3_echo2_1", "$iov_p3_echo2_2", "$iov_p3_echo2_3" };

        // Ghosts of the past where it happened, pale and slow to come and go; on this client only.
        static SpiritHuman Ghost(SpiritHuman.Look look, Vector3 at, Vector3 facing, int pose = SpiritHuman.Stand, string sit = "", string right = "", string left = "")
        {
            facing.y = 0f;
            SpiritHuman g = SpiritHuman.MakeLocal(look, pose, sit, SpiritHuman.GhostSoft, null, at, Quaternion.LookRotation(facing.sqrMagnitude > 0.01f ? facing.normalized : Vector3.forward), right, left);
            if (g != null) g.Fade(0f);
            return g;
        }

        static Vector3 OnGround(Vector3 p) { return BossKit.Ground(p + Vector3.up * 3f) ?? p; }

        // The ground under a point near ground of height `near` (an echo's own place, as the islet was built):
        // what's under it, but not the tops of things standing there (2.1.17 laid one of the fallen on a chest's
        // lid and others in the air: the ground was looked for from 11 m up, and the first thing hit taken).
        static readonly int lowMask = LayerMask.GetMask("Default", "static_solid", "terrain", "piece");

        static Vector3 LowGround(Vector3 p, float near)
        {
            float best = float.MinValue;
            foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(p.x, near + 1.5f, p.z), Vector3.down, 4f, lowMask))
                if (hit.point.y <= near + 0.6f && hit.point.y > best) best = hit.point.y;
            return new Vector3(p.x, best > float.MinValue ? best : near, p.z);
        }

        static void Keep(List<SpiritHuman> ghosts, float fade)
        {
            Camera cam = Utils.GetMainCamera();
            foreach (SpiritHuman g in ghosts)
            {
                if (g == null) continue;
                g.Fade(fade);
                g.Detail(cam != null ? Vector3.Distance(cam.transform.position, g.transform.position) : 10f);
            }
        }

        static void Say(SpiritHuman who, string line, float seconds)
        {
            if (who != null && Chat.instance != null) Chat.instance.SetNpcText(who.gameObject, Vector3.up * 2.2f, 40f, seconds, "", line, false);
        }

        // Echo 1, Hafdís's shore: by the chest the waves brought, her crew lying dead about her; Odin's light
        // comes down before her, and we hear only her answers. Spot: its forward is out to sea.
        internal static IEnumerator HafdisShore(Player player, Transform spot)
        {
            echoing = true;
            List<SpiritHuman> ghosts = new List<SpiritHuman>();
            try
            {
                Plugin.Log.LogInfo("Rán's price: the echo on Hafdís's shore");
                Vector3 sea = spot.forward;
                // as she is in Valhalla (the user's wish, 2.1.17): a shield-maiden, her hair loose, the sea-dark
                // chitin and the feathered cape, spear and shield; her hair in its own pale gold, not washed out
                SpiritHuman.Look look = new SpiritHuman.Look
                {
                    Model = 1, Hair = "Hair20", HairColor = ValhallaDuel.HafdisHair, GhostHairColour = true,
                    Chest = "ArmorCarapaceChest", Legs = "ArmorCarapaceLegs", Shoulder = "CapeFeather",
                };
                // she stands a few steps from the chest, turned along the shore, and the light comes down just before
                // her on the open ground there: seen side on, the two together, from the land (2.1.15 had it behind
                // the chest out by the water; 2.1.17 had her right against the chest)
                Vector3 along = spot.right;
                float near = spot.position.y;
                Vector3 herAt = LowGround(spot.TransformPoint(new Vector3(2.6f, 0f, -1.1f)), near);
                SpiritHuman hafdis = Ghost(look, herAt, along, SpiritHuman.Stand, "", "SpearElderbark", "ShieldSerpentscale");
                ghosts.Add(hafdis);
                List<SpiritHuman> crew = new List<SpiritHuman>();
                // her crew where they fell, about her on the land side, clear of the chest
                // (the third further from the light: 2.1.18's lay at its foot)
                Vector3[] fallen = { new Vector3(0.6f, 0f, -3.4f), new Vector3(2.5f, 0f, -4.4f), new Vector3(4.9f, 0f, -3.6f) };
                for (int i = 0; i < fallen.Length; i++)
                {
                    // lying: the highest ground under head, middle and feet (not the tops of things), and a hand up:
                    // the game's bed pose lays the body about its own height
                    Vector3 lie = Quaternion.Euler(0f, 70f + i * 110f, 0f) * sea;
                    Vector3 mid = spot.TransformPoint(fallen[i]);
                    float y = Mathf.Max(LowGround(mid, near).y, LowGround(mid + lie * 0.9f, near).y, LowGround(mid - lie * 0.9f, near).y);
                    crew.Add(Ghost(ValhallaPeople.BrimFolk(i * 2), new Vector3(mid.x, y + 0.1f, mid.z), lie, SpiritHuman.Sit, "attach_bed"));
                }
                // (a step further from her than 2.1.19's, where the user marked it)
                Vector3 lightAt = LowGround(herAt + along * 2.95f, near);
                // they come out of the air slowly; those lying dead only once they're lying (they were seen sitting
                // up first, 2.1.15: the body's way down into the pose, played while they came into sight)
                for (float t = 0f; t < 3f; t += Time.deltaTime)
                {
                    Keep(ghosts, Mathf.SmoothStep(0f, 1f, t / 2.5f));
                    Keep(crew, Mathf.SmoothStep(0f, 1f, (t - 1.2f) / 1.8f));
                    yield return null;
                }
                ghosts.AddRange(crew);
                // the light comes down before her; she looks into it, and answers it
                // (the light and the ravens are the Allfather telling her; they go as she says her last words, her
                // own choice, alone: 2.1.22 kept them to the end)
                float told = (HafdisEcho.Length - 1) * EchoLine;
                LightBeam.Over(lightAt, told + 1f, 1.6f, 2f, 3f, true);
                // and in it the Allfather's ravens, circling high, scattering as it goes (the user's, 2.1.21: so it's
                // plain whose light it is; the stone on this shore says it was Odin's light)
                if (Plugin.Instance != null) Plugin.Instance.StartCoroutine(OdinRavens.Circle(lightAt, told + 0.5f, 4, 2.4f, 4.2f, 7.6f));
                for (int i = 0; i < HafdisEcho.Length; i++)
                {
                    Say(hafdis, HafdisEcho[i], EchoLine + 0.4f);
                    for (float t = 0f; t < EchoLine; t += Time.deltaTime) { Keep(ghosts, 1f); yield return null; }
                }
                // and they go again, as slowly, with the light
                for (float t = 0f; t < EchoFade; t += Time.deltaTime) { Keep(ghosts, FadingOut(t)); yield return null; }
                if (player != null && player == Player.m_localPlayer)
                {
                    See(player, Echo1Base);
                    Page(player);
                }
            }
            finally
            {
                foreach (SpiritHuman g in ghosts) if (g != null) Destroy(g.gameObject);
                echoing = false;
            }
        }

        // Echo 2, the dwarves' shore: Ormr comes up out of the sea onto the beach, looking for what he lost; he
        // learns where it went, turns to the north, and is gone. Spot: on the beach, its forward out to sea.
        internal static IEnumerator DvergrShore(Player player, Transform spot)
        {
            echoing = true;
            List<SpiritHuman> ghosts = new List<SpiritHuman>();
            try
            {
                Plugin.Log.LogInfo("Rán's price: the echo on the dwarves' shore");
                float water = ZoneSystem.instance != null ? ZoneSystem.instance.m_waterLevel : spot.position.y;
                Vector3 from = spot.TransformPoint(new Vector3(0f, 0f, 6f)), to = OnGround(spot.TransformPoint(new Vector3(0f, 0f, -1.2f)));
                from.y = water - 1.6f;
                SpiritHuman ormr = Ghost(ValhallaPeople.CaptainLook(TaleCaptains.Ormr), from, -spot.forward);
                ghosts.Add(ormr);
                const float Wade = 5f;
                bool splashed = false;
                // up out of the sea and onto the shore, his steps splashing, coming into sight as he comes
                for (float t = 0f; t < Wade; t += Time.deltaTime)
                {
                    float k = t / Wade;
                    Vector3 p = Vector3.Lerp(from, to, k);
                    p.y = Mathf.Max(Mathf.Lerp(from.y, to.y, Mathf.SmoothStep(0f, 1f, k * 1.3f)), from.y);
                    if (ormr != null)
                    {
                        ormr.transform.position = p;
                        ormr.walking = 1.3f;
                    }
                    if (!splashed && k > 0.25f) { splashed = true; LocalFx("fx_land_water", new Vector3(p.x, water, p.z)); }
                    Keep(ghosts, Mathf.Clamp01(t / 2.5f));
                    yield return null;
                }
                if (ormr != null) ormr.walking = 0f;
                for (int i = 0; i < OrmrEcho.Length; i++)
                {
                    Say(ormr, OrmrEcho[i], EchoLine + 0.4f);
                    for (float t = 0f; t < EchoLine; t += Time.deltaTime)
                    {
                        // (the last: "the north is calling me": he turns to it)
                        if (i == OrmrEcho.Length - 1 && ormr != null)
                            ormr.transform.rotation = Quaternion.Slerp(ormr.transform.rotation, Quaternion.LookRotation(Vector3.forward), Time.deltaTime * 1.5f);
                        Keep(ghosts, 1f);
                        yield return null;
                    }
                }
                // and he walks off along the shore to the north, fading as he goes (2.1.15 faded him where he
                // stood, too quickly: the user saw him go at once)
                for (float t = 0f; t < EchoFade; t += Time.deltaTime)
                {
                    if (ormr != null)
                    {
                        Vector3 north = Vector3.forward;
                        ormr.transform.rotation = Quaternion.Slerp(ormr.transform.rotation, Quaternion.LookRotation(north), Time.deltaTime * 3f);
                        Vector3 p = OnGround(ormr.transform.position + north * (0.9f * Time.deltaTime));
                        p.y = Mathf.Max(p.y, water - 0.3f); // (should the shore turn to sea there: wading)
                        ormr.transform.position = p;
                        ormr.walking = 0.9f;
                    }
                    Keep(ghosts, FadingOut(t));
                    yield return null;
                }
                if (player != null && player == Player.m_localPlayer)
                {
                    See(player, Echo2Base);
                    Page(player);
                }
            }
            finally
            {
                foreach (SpiritHuman g in ghosts) if (g != null) Destroy(g.gameObject);
                echoing = false;
            }
        }

        void FixedUpdate()
        {
            if (heldShip == null || Time.time > holdUntil) return;
            ZNetView view = heldView;
            Rigidbody body = heldShip;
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
            if (player == null || inValhalla || !Called) return null;
            if (Chosen) return AfterChoice(player, "saevar"); // (once it's chosen: his word on it, the first time)
            if (!Story.Has(player, Story.BrimHeart))
            {
                Story.Give(player, Story.BrimHeart);
                Plugin.Log.LogInfo("Rán's price: Sævar gives the Heart of the Sea again");
                return "$iov_p3_heart"; // (2.1.10 used the tale's fragment line, "to my shore": the user found it off here)
            }
            WritePage(player); // (a page lost is found again)
            return "$iov_p3_saevar";
        }

        // Once it's chosen, those of the tale (Hermóðr, Sævar; the user's, 2.1.74; not Hafdís: at peace since the second
        // part's end, she isn't in Valhalla to say it, the user said) say their word
        // on what was chosen, given or kept, the first time each is spoken to after it; then their own words again.
        // (who: their part of the line's name, iov_p3_<who>_gave / _kept; null: said already, or nothing chosen)
        internal const string AfterBase = "iovp3after"; // + who + the world's id
        internal static string AfterChoice(Player player, string who)
        {
            if (player == null || !Chosen || Seen(player, AfterBase + who)) return null;
            See(player, AfterBase + who);
            return "$iov_p3_" + who + (Gave ? "_gave" : "_kept");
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
                    foreach (string key in new[] { CalledKey, GaveKey, KeptKey, ToldKey, Kolga.DoneKey, TableKey }) zones.RemoveGlobalKey(key);
                    Kolga.ClearPool();
                    if (player != null) foreach (string k in new[] { CallSeenBase, MetBase, Echo1Base, Echo2Base, ToldBase, KolgaBase, AegirScene.SeenBase, RoseBase, MournerBase, BrotherBase, LeftBase }) RemoveSeen(player, k + World);
                    context.AddString("Rán's price undone: no call yet, the Brim ship free, nothing chosen.");
                    return;
                case "state":
                    break;
                case "hermod":
                    // as if Hermóðr were still to be met (the echoes unseen, nothing told)
                    if (player != null) foreach (string k in new[] { MetBase, Echo1Base, Echo2Base, ToldBase }) RemoveSeen(player, k + World);
                    zones.RemoveGlobalKey(ToldKey);
                    context.AddString("Hermóðr is still to be met (he's there once Kólga has called: " + Called + ").");
                    return;
                case "echo1":
                case "echo2":
                    // that echo due now at its place (Hermóðr met; for the second, the first seen)
                    if (player == null) return;
                    if (!Called) Story.Set(CalledKey);
                    See(player, MetBase);
                    if (what == "echo2") See(player, Echo1Base); else RemoveSeen(player, Echo1Base + World);
                    RemoveSeen(player, Echo2Base + World);
                    context.AddString("Echo " + what.Substring(4) + " plays when you come near its place carrying the Heart (iov_goto " + (what == "echo1" ? "story6" : "story5") + ").");
                    return;
                case "looks":
                    if (player != null && Instance != null) Instance.StartCoroutine(Instance.Looks(player, context));
                    return;
                case "kolga":
                    // she comes now if you're on the open sea, else the next moment you are (Hermóðr's sending
                    // or not); undone first
                    zones.RemoveGlobalKey(Kolga.DoneKey);
                    Kolga.ClearPool();
                    if (player != null) RemoveSeen(player, KolgaBase + World);
                    Kolga.devNow = true;
                    if (player != null && Vessel.Local() != null && Plugin.Instance != null) { Kolga.devNow = false; Plugin.Instance.StartCoroutine(Kolga.Coming(player, Vessel.Local())); context.AddString("Kólga comes, ahead of your ship."); }
                    else context.AddString("Kólga comes the next moment you're under way on the open sea.");
                    return;
                case "pool":
                    // the whirlpool here (as if she had gone down where you are), to see it
                    if (player == null) return;
                    Kolga.ClearPool();
                    Kolga.SetPool(player.transform.position + player.transform.forward * 15f);
                    Story.Set(Kolga.DoneKey);
                    context.AddString("A whirlpool 15 m ahead of you (Kólga drawn back).");
                    return;
                case "hall":
                    // straight down into Ægir's hall under the whirlpool (no mead asked); it's placed within ~10 s
                    // of the whirlpool's making
                    {
                        Vector3 pool, hall;
                        if (player == null || !Kolga.PoolAt(out pool)) { context.AddString("No whirlpool yet (iov_p3 pool)."); return; }
                        if (ZNet.instance != null && ZNet.instance.IsServer() && !IsletBuilder.FindAegirHall(pool, out hall)) { context.AddString("Ægir's hall isn't placed yet: try again in a few seconds."); return; }
                        AegirWay.Dive(player, pool);
                        context.AddString("Down into Ægir's hall.");
                    }
                    return;
                case "unchoose":
                    // the choice undone: nothing given, nothing kept, the Heart in your hands again
                    zones.RemoveGlobalKey(GaveKey);
                    zones.RemoveGlobalKey(KeptKey);
                    zones.RemoveGlobalKey(TableKey);
                    choseHere = 0;
                    if (player != null && !Story.Has(player, Story.BrimHeart)) Story.Give(player, Story.BrimHeart);
                    if (player != null) foreach (string who in new[] { "hermod", "saevar", "bragi", "odin" }) RemoveSeen(player, AfterBase + who + World);
                    if (player != null) foreach (string k in new[] { RoseBase, MournerBase, BrotherBase, LeftBase }) RemoveSeen(player, k + World);
                    if (AegirScene.Instance != null) AegirScene.Instance.Again();
                    context.AddString("Rán's price: the choice undone (the Heart given back if you hadn't it).");
                    return;
                case "scene":
                    // the scene in Ægir's hall to play again, the next time you come in through its door
                    if (player != null) RemoveSeen(player, AegirScene.SeenBase + World);
                    if (AegirScene.Instance != null) AegirScene.Instance.Again();
                    context.AddString("The scene in Ægir's hall plays when you next come in through its door (iov_p3 hall to go down).");
                    return;
                default:
                    context.AddString("iov_p3 call | reset | state | hermod | echo1 | echo2 | kolga | pool | hall | scene | unchoose | looks");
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
                SpiritHuman.Look look = KolgaLook();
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

        internal static void RemoveSeen(Player player, string key)
        {
            HashSet<string> seen = HarmonyLib.Traverse.Create(player).Field("m_shownTutorials").GetValue<HashSet<string>>();
            if (seen != null) seen.Remove(key);
        }
    }

    // Where an echo of the past shows itself (Rán's price, step 2): on Hafdís's shore by the chest (1), on the
    // dwarves' shore where Ormr's piece washed up (2). Part of those islets as built (IsletStory), on each client:
    // when you come near carrying the Heart, once Hermóðr has told you of it, it plays for you.
    class EchoSpot : MonoBehaviour
    {
        public int which; // (public: kept in the location's copies)
        float next, hintedAt = -100f;
        const float Near = 16f;

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + 0.5f;
            Player player = Player.m_localPlayer;
            if (player == null || player.IsDead() || RanPrice.echoing || Plugin.Instance == null) return;
            if (Vector3.Distance(player.transform.position, transform.position) > Near || !RanPrice.EchoDue(player, which)) return;
            if (!Story.Has(player, Story.BrimHeart))
            {
                // (without the Heart: a word that something's here, now and then)
                if (Time.time - hintedAt > 60f) { hintedAt = Time.time; player.Message(MessageHud.MessageType.Center, "$iov_p3_echo_heart"); }
                return;
            }
            RanPrice.echoing = true; // (taken at once: the scene starts it again, and clears it as it ends)
            Plugin.Instance.StartCoroutine(which == 1 ? RanPrice.HafdisShore(player, transform) : RanPrice.DvergrShore(player, transform));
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
            Sails();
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

        // ---- the Heart given back: it sails (the user's, 2026-11-22) ----
        // By the world's clock, the same on every client: a while at its pier, then out from it, once round the
        // islet in water deep enough all the way, and back to its pier. Found on the first frame it's wanted: the
        // islet's middle (its location's), the round's radius (the nearest round clear of land and shallows).
        internal const float Speed = 5f, TurnSpeed = 30f;
        internal static float devPhase = -1f, devSince; // (the photo tour: its round from this far in, not the clock's)

        // (2.1.84 left its pier now and then, round and back: its way out from the pier ran over the islet's own
        // ground, which the world's height under it doesn't know; the user's, 2026-11-25: never back to the pier
        // either. So it's only ever on its round, the round measured on the ground as it is there.)
        void Sails()
        {
            if (!routed && !noRoute && !measuring)
            {
                if (!RanPrice.Gave) return;
                // (a few seconds first, for the ground round it to load: just come into the village, the zones
                // round it weren't there yet, and the open sea's height stood in for the islet's shallows; the
                // Fable review of 2026-11-26)
                if (wantedSince < 0f) wantedSince = Time.time;
                if (Time.time < wantedSince + 4f) return;
                Route();
            }
            if (!routed) return;
            if (!RanPrice.Gave)
            {
                // (undone: at its pier again, alone)
                if (transform.position != pier) transform.SetPositionAndRotation(pier, pierTurn);
                Crewless();
                Unmoored(false);
                return;
            }
            // (measured again while some of the ground round it wasn't there to measure: further off than its zones)
            // (a few times only: each is thousands of looks at the sea)
            if (guessed > 0 && reRoutes < 3 && Time.time >= reRoute) { reRoutes++; reRoute = Time.time + 20f; Route(); }
            double now = ZNet.instance != null ? ZNet.instance.GetTimeSeconds() : Time.time;
            if (devPhase >= 0f) now = devPhase + Time.time - devSince;
            Look(now);
            if (held) lag += Speed * Time.deltaTime; // (something in its way: it lies to, and goes on from there)
            Vector3 way;
            Vector3 at = On(now * Speed - lag, out way);
            at.y = pier.y + 0.12f * Mathf.Sin(Time.time * 0.9f); // (a little rise and fall under way)
            Quaternion want = Quaternion.LookRotation(way) * Quaternion.Inverse(Quaternion.LookRotation(bow));
            // (onto a round measured anew: across to it, not in a leap)
            if (!firstSail && crossing) { at = Vector3.MoveTowards(transform.position, at, Speed * 1.6f * Time.deltaTime); crossing = Utils.DistanceXZ(On(now * Speed - lag, out way), at) > 1f && Time.time < crossUntil; }
            transform.SetPositionAndRotation(at, firstSail ? want : Quaternion.RotateTowards(transform.rotation, want, TurnSpeed * Time.deltaTime));
            firstSail = false;
            Unmoored(true);
            Crewed();
            Rafts(now);
        }

        internal float Round { get { return routed ? round : -1f; } }
        bool routed, noRoute, firstSail = true, measuring, held, crossing;
        Vector3 pier, centre, bow;
        Quaternion pierTurn;
        float from, round, start, reRoute, wantedSince = -1f, nextRaftTry, nextLook, crossUntil, nextAnew;
        double lag; // (metres behind the clock's: while it lay to)
        int guessed, reRoutes, raftTries;
        int vain;                     // (how often its round was measured anew for something standing in it, and took it no other way)
        bool forStanding, withBoats, toldNoWay;
        float boatSince = -1f;

        // ---- its round (2.4.3, the user's: through nothing) ----
        // Till 2.4.2 the nearest circle in water deep enough; a rock, a floe, a pier a player had built or a boat lying there
        // it went straight through. Now the sea round the islet is looked at in small pieces, for depth and for anything
        // standing in it, and the round is the shortest way about it through clear ones, bending out or in where it must.
        // What wasn't loaded yet, or came after, is seen ahead of it as it goes: it lies to, and its round is measured anew.
        const int Parts = 120;        // of the way round
        const float Out = 3f;         // between two distances looked at
        const int Outs = 46;
        float[] radii;                // its round: how far out at each part
        float[] ends;                 // how long the way is up to the end of each part

        void Route()
        {
            Location home = GetComponentInParent<Location>();
            if (home == null || WorldGenerator.instance == null || ZoneSystem.instance == null) { noRoute = true; return; }
            if (measuring) return;
            if (!routed && !firstMeasure)
            {
                firstMeasure = true;
                pier = transform.position;
                pierTurn = transform.rotation;
            }
            centre = home.transform.position;
            Vector3 off = pier - centre;
            off.y = 0f;
            from = off.magnitude;
            if (from < 1f) { noRoute = true; return; }
            start = Mathf.Atan2(off.z, off.x);
            if (!measured) { measured = true; b = Measure(); }
            // its bow: the way it goes (a ship's forward), along its length
            bow = b.size.z >= b.size.x ? Vector3.forward : Vector3.right;
            noRoute = true; // (till it's found)
            measuring = true;
            StartCoroutine(Measured());
        }

        System.Collections.IEnumerator Measured()
        {
            float water = ZoneSystem.instance.m_waterLevel, beam = Mathf.Min(b.extents.x, b.extents.z) + 2.5f;
            bool[] shut = new bool[Parts * Outs];
            int[] unknown = new int[Parts * Outs];
            int looked = 0;
            for (int i = 0; i < Parts; i++)
            {
                float a = i * Mathf.PI * 2f / Parts;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), along = new Vector3(-dir.z, 0f, dir.x);
                for (int k = 0; k < Outs; k++)
                {
                    float r = from + 15f + k * Out;
                    Vector3 p = centre + dir * r;
                    int missed = 0;
                    bool clear = true;
                    foreach (float w in new[] { -beam, 0f, beam })
                        if (clear) clear = Deep(p + dir * w, water - 3.5f, ref missed);
                    if (clear) clear = !Standing(p, along, new Vector3(beam, 0f, Mathf.PI * r / Parts + 2f));
                    shut[i * Outs + k] = !clear;
                    unknown[i * Outs + k] = missed;
                    if (++looked % 160 == 0) { yield return null; if (this == null) yield break; }
                }
            }
            float[] found = Best(shut);
            measuring = false;
            bool asked = forStanding;
            forStanding = withBoats = false;
            if (found == null)
            {
                noRoute = false;
                if (routed) { if (asked) vain++; yield break; } // (keeps the round it has)
                if (!toldNoWay) Plugin.Log.LogWarning("Rán's price: no clear way round the Brim islet for its ship; it stays at its pier, and looks again now and then");
                toldNoWay = true;
                wantedSince = Time.time + 56f; // (a minute from now)
                yield break;
            }
            noRoute = false;
            int notSeen = 0;
            float sum = 0f, least = float.MaxValue, most = 0f, length = 0f;
            float[] far = new float[Parts];
            for (int i = 0; i < Parts; i++)
            {
                notSeen += unknown[i * Outs + Mathf.Clamp(Mathf.RoundToInt((found[i] - from - 15f) / Out), 0, Outs - 1)];
                sum += found[i];
                least = Mathf.Min(least, found[i]);
                most = Mathf.Max(most, found[i]);
                length += (Point(found, i + 1) - Point(found, i)).magnitude;
                far[i] = length;
            }
            bool same = routed && radii != null;
            for (int i = 0; same && i < Parts; i++) same = Mathf.Abs(radii[i] - found[i]) < 0.5f;
            guessed = notSeen;
            if (reRoutes == 0) reRoute = Time.time + 20f;
            if (same) { if (asked) vain++; yield break; }
            vain = 0;
            // (on from where it is: the part of the new round nearest to it)
            if (routed)
            {
                double now = ZNet.instance != null ? ZNet.instance.GetTimeSeconds() : Time.time;
                if (devPhase >= 0f) now = devPhase + Time.time - devSince;
                float best = float.MaxValue, at = 0f;
                for (int i = 0; i < Parts; i++)
                {
                    float d = (Point(found, i) - transform.position).sqrMagnitude;
                    if (d < best) { best = d; at = i == 0 ? 0f : far[i - 1]; }
                }
                lag = now * Speed - at;
                crossing = true;
                crossUntil = Time.time + 20f;
            }
            radii = found;
            ends = far;
            round = least;
            routed = true;
            if (rafts.Count > 0) { foreach (GameObject raft in rafts) if (raft != null) Destroy(raft); rafts.Clear(); raftSpots = null; } // (their places by its round)
            Plugin.Log.LogInfo("Rán's price: the Brim ship sails round its islet " + least.ToString("F0") + (most - least > 1f ? "-" + most.ToString("F0") : "") + " m out, once every " + (length / Speed / 60f).ToString("F1") + " min" +
                (notSeen > 0 ? " (" + notSeen + " points of its round not yet loaded: measured again later)" : ""));
        }

        // The nearest way round through what isn't shut, never more than one step out or in from one part to the next: worked
        // out over three rounds, the middle one taken, so its end meets its beginning. Null if there's none.
        static float[] BestSteps(bool[] shut, out int blocked)
        {
            int all = Parts * 3;
            float[] cost = new float[Outs], next = new float[Outs];
            int[] came = new int[all * Outs];
            for (int k = 0; k < Outs; k++) cost[k] = k * 0.06f + (shut[k] ? 10000f : 0f);
            for (int i = 1; i < all; i++)
            {
                for (int k = 0; k < Outs; k++)
                {
                    float best = cost[k];
                    int by = k;
                    if (k > 0 && cost[k - 1] + 1.5f < best) { best = cost[k - 1] + 1.5f; by = k - 1; }
                    if (k < Outs - 1 && cost[k + 1] + 1.5f < best) { best = cost[k + 1] + 1.5f; by = k + 1; }
                    came[i * Outs + k] = by;
                    next[k] = best + k * 0.06f + (shut[(i % Parts) * Outs + k] ? 10000f : 0f);
                }
                float[] swap = cost; cost = next; next = swap;
            }
            int at = 0;
            for (int k = 1; k < Outs; k++) if (cost[k] < cost[at]) at = k;
            float[] steps = new float[Parts];
            blocked = 0;
            for (int i = all - 1; i >= Parts; i--)
            {
                if (i < Parts * 2) { steps[i - Parts] = at; if (shut[(i - Parts) * Outs + at]) blocked++; }
                at = came[i * Outs + at];
            }
            return steps;
        }

        float[] Best(bool[] shut)
        {
            int blocked;
            float[] steps = BestSteps(shut, out blocked);
            if (blocked > 0 || Mathf.Abs(steps[0] - steps[Parts - 1]) > 1f) return null;
            // (its corners rounded off, where that keeps it in clear water)
            float[] soft = (float[])steps.Clone();
            for (int pass = 0; pass < 4; pass++)
            {
                float[] was = (float[])soft.Clone();
                for (int i = 0; i < Parts; i++)
                {
                    float mean = (was[(i + Parts - 1) % Parts] + was[i] * 2f + was[(i + 1) % Parts]) * 0.25f;
                    if (!shut[i * Outs + Mathf.FloorToInt(mean)] && !shut[i * Outs + Mathf.Min(Outs - 1, Mathf.CeilToInt(mean))]) soft[i] = mean;
                }
            }
            for (int i = 0; i < Parts; i++) soft[i] = from + 15f + soft[i] * Out;
            return soft;
        }

        Vector3 Point(float[] of, int part)
        {
            part = (part % Parts + Parts) % Parts;
            float a = part * Mathf.PI * 2f / Parts;
            return new Vector3(centre.x + Mathf.Cos(a) * of[part], 0f, centre.z + Mathf.Sin(a) * of[part]);
        }

        // Where it is so many metres along its round, and which way it looks there.
        internal Vector3 On(double metres, out Vector3 way)
        {
            float whole = ends[Parts - 1], s = (float)(metres % whole);
            if (s < 0f) s += whole;
            int i = System.Array.BinarySearch(ends, s);
            if (i < 0) i = ~i;
            i = Mathf.Min(i, Parts - 1);
            float before = i == 0 ? 0f : ends[i - 1], part = Mathf.Clamp01((s - before) / Mathf.Max(0.01f, ends[i] - before));
            Vector3 p0 = Point(radii, i), p1 = Point(radii, i + 1);
            Vector3 into = (p1 - Point(radii, i - 1)).normalized, outOf = (Point(radii, i + 2) - p0).normalized;
            way = Vector3.Slerp(into, outOf, part);
            return Vector3.Lerp(p0, p1, part);
        }
        internal bool Held { get { return held; } }
        internal bool Measuring { get { return measuring; } }
        internal Vector3 Hull { get { return b.extents; } }
        internal Vector3 Ahead(float metres, out Vector3 way) { double now = ZNet.instance != null ? ZNet.instance.GetTimeSeconds() : Time.time; return On(now * Speed - lag + metres, out way); }
        internal float Whole { get { return routed ? ends[Parts - 1] : 0f; } }

        // Ahead of it, once a second: something standing there that wasn't seen when its round was measured (it lies to, and
        // the round is measured anew), or a boat (it waits for it to go).
        void Look(double now)
        {
            if (Time.time < nextLook) return;
            nextLook = Time.time + 1f;
            float half = Mathf.Max(b.extents.x, b.extents.z), beam = Mathf.Min(b.extents.x, b.extents.z) + 1f;
            bool stands = false, boat = false;
            for (float d = half + 3f; d <= half + 24f; d += 7f)
            {
                Vector3 way, p = On(now * Speed - lag + d, out way);
                if (Standing(p, way, new Vector3(beam, 0f, 3.5f))) stands = true;
                if (Physics.CheckBox(new Vector3(p.x, Water + 1f, p.z), new Vector3(beam + 1f, 2.5f, 3.5f), Quaternion.LookRotation(way), LayerMask.GetMask("vehicle"), QueryTriggerInteraction.Ignore) && Boat(p, way, beam)) boat = true;
            }
            if (!stands) vain = 0;
            if (!boat) boatSince = -1f;
            else if (boatSince < 0f) boatSince = Time.time;
            bool was = held;
            held = stands && vain < 2 || boat; // (twice measured and no other way about it: on it goes, as it did till 2.4.2, not at a stand for good)
            if (held && !was) Plugin.Debug("Brim ship: lies to, " + (stands ? "something stands in its way" : "a boat in its way"));
            if (measuring || Time.time < nextAnew) return;
            if (stands && vain < 2) { nextAnew = Time.time + 30f; forStanding = true; Route(); }
            // (a boat left lying there: after a minute it goes round that too)
            else if (boat && Time.time - boatSince > 60f) { nextAnew = Time.time + 60f; withBoats = true; Route(); }
        }

        static readonly Collider[] near = new Collider[64];

        bool Boat(Vector3 p, Vector3 way, float beam)
        {
            int n = Physics.OverlapBoxNonAlloc(new Vector3(p.x, Water + 1f, p.z), new Vector3(beam + 1f, 2.5f, 3.5f), near, Quaternion.LookRotation(way), LayerMask.GetMask("vehicle"), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (near[i] != null && !Own(near[i].transform)) return true;
            return false;
        }

        bool Own(Transform t)
        {
            if (t.IsChildOf(transform)) return true;
            foreach (GameObject raft in rafts) if (raft != null && t.IsChildOf(raft.transform)) return true;
            return false;
        }

        // Whether anything stands in the sea here, from under its keel to over its rail: a rock, a floe, a leviathan, an islet, a
        // thing built. (Not what floats loose, nor who swims.) size: across, unused, along.
        static int solid;
        bool Standing(Vector3 p, Vector3 along, Vector3 size)
        {
            if (solid == 0) solid = LayerMask.GetMask("Default", "static_solid", "piece", "piece_nonsolid", "terrain");
            int n = Physics.OverlapBoxNonAlloc(new Vector3(p.x, Water + 1.5f, p.z), new Vector3(size.x, 4.5f, size.z), near, Quaternion.LookRotation(along), withBoats ? solid | LayerMask.GetMask("vehicle") : solid, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Collider c = near[i];
                if (c == null || Own(c.transform)) continue;
                if (c.GetComponentInParent<Character>() != null || c.GetComponentInParent<ItemDrop>() != null || c.GetComponentInParent<Floating>() != null) continue;
                if (!withBoats && c.GetComponentInParent<Ship>() != null) continue; // (waited for: Look)
                return true;
            }
            return false;
        }

        bool firstMeasure;

        // Deep enough at p (its ground under `under`): the ground as it is there if it's loaded (the islet's own
        // shaping), the world's height otherwise (counted, to measure again).
        static bool Deep(Vector3 p, float under, ref int missed)
        {
            float ground = WorldGenerator.instance.GetHeight(p.x, p.z), real;
            if (ZoneSystem.instance.GetGroundHeight(new Vector3(p.x, 1000f, p.z), out real)) ground = Mathf.Max(ground, real);
            else missed++;
            return ground < under;
        }

        // ---- its crew, and the rafts (the user's, 2026-11-25): four of the Brim Folk aboard, whole again; three
        // rafts going round the islet nearer in, one fishing from each. Made here, on each client. ----

        readonly List<SpiritHuman> crew = new List<SpiritHuman>();
        readonly List<GameObject> rafts = new List<GameObject>();
        Vector3[] raftSpots;
        bool crewed, noRafts;

        void Crewed()
        {
            if (crewed) return;
            crewed = true;
            float length = Mathf.Max(b.extents.x, b.extents.z);
            Vector3 fore = bow, side = Vector3.Cross(Vector3.up, bow);
            // (local to it: at the steering oar astern, at the bow looking ahead, two amidships looking out)
            var places = new[]
            {
                new KeyValuePair<Vector3, Vector3>(-fore * length * 0.62f, fore),
                new KeyValuePair<Vector3, Vector3>(fore * length * 0.42f, fore),
                new KeyValuePair<Vector3, Vector3>(fore * length * 0.12f + side * 0.7f, side),
                new KeyValuePair<Vector3, Vector3>(-fore * length * 0.2f - side * 0.7f, -side),
            };
            for (int i = 0; i < places.Length; i++)
            {
                Vector3 local = places[i].Key;
                local.y = Deck(transform, local, b.max.y + 1f, 0.6f);
                SpiritHuman who = SpiritHuman.MakeLocal(ValhallaPeople.BrimFolk(50 + i), SpiritHuman.Stand, "", SpiritHuman.Solid, transform,
                    transform.TransformPoint(local), transform.rotation * Quaternion.LookRotation(places[i].Value));
                if (who == null) continue;
                foreach (Collider c in who.GetComponentsInChildren<Collider>()) Destroy(c); // (aboard, not in your way at the pier)
                crew.Add(who);
            }
            Plugin.Debug("Brim ship: " + crew.Count + " of the Brim Folk aboard");
        }

        void Crewless()
        {
            if (!crewed) return;
            crewed = false;
            foreach (SpiritHuman who in crew) if (who != null) Destroy(who.gameObject);
            crew.Clear();
            foreach (GameObject raft in rafts) if (raft != null) Destroy(raft);
            rafts.Clear();
        }

        void OnDestroy() { Crewless(); }

        // A deck's height under a point of a thing (local): its own colliders, else its meshes' top under there,
        // else as given.
        static float Deck(Transform thing, Vector3 local, float above, float otherwise)
        {
            Vector3 from = thing.TransformPoint(new Vector3(local.x, above, local.z));
            float best = float.MinValue;
            foreach (RaycastHit hit in Physics.RaycastAll(from, -thing.up, above + 5f, ~0, QueryTriggerInteraction.Ignore))
                if (hit.collider != null && hit.collider.transform.IsChildOf(thing))
                    best = Mathf.Max(best, thing.InverseTransformPoint(hit.point).y);
            return best > float.MinValue ? best : otherwise;
        }

        const int RaftCount = 3;

        // (2.1.85 had them go round, nearer in than the ship: their rounds ran over the islet's shallows, and they
        // could be walked through; the user's, 2026-11-25: each at anchor where it fishes, solid)
        void Rafts(double now)
        {
            if (rafts.Count == 0 && !noRafts && Time.time >= nextRaftTry)
            {
                // (only where the ground under them could all be looked at: one put down where it wasn't loaded yet
                // could lie on the islet's own shore, for good; tried again a while, then as it is)
                int missed;
                Vector3[] spots = RaftSpots(out missed);
                if (missed > 0 && raftTries < 20)
                {
                    raftTries++;
                    nextRaftTry = Time.time + 3f;
                    return;
                }
                raftSpots = spots;
                GameObject prefab = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab("Raft") : null;
                if (prefab == null) { noRafts = true; Plugin.Log.LogWarning("Brim ship: no Raft"); return; }
                for (int i = 0; i < RaftCount; i++)
                {
                    GameObject raft = Bare(prefab, transform.parent);
                    if (raft == null) continue;
                    foreach (Renderer r in Stray(raft.transform, false, default(Bounds))) r.enabled = false; // (its water mask)
                    Vector3 spot = raftSpots[i];
                    Vector3 out_ = spot - centre;
                    out_.y = 0f;
                    raft.transform.SetPositionAndRotation(new Vector3(spot.x, Water - 0.35f, spot.z), Quaternion.LookRotation(Vector3.Cross(Vector3.up, out_.normalized)));
                    Physics.SyncTransforms();
                    rafts.Add(raft);
                    float deck = Deck(raft.transform, Vector3.zero, 4f, 0.5f);
                    // (the one fishing on it looks out to sea)
                    SpiritHuman who = SpiritHuman.MakeLocal(ValhallaPeople.BrimFolk(60 + i), SpiritHuman.Stand, "", SpiritHuman.Solid, raft.transform,
                        raft.transform.TransformPoint(new Vector3(0f, deck, 0f)), Quaternion.LookRotation(out_.normalized), "FishingRod");
                    if (who != null) foreach (Collider c in who.GetComponentsInChildren<Collider>()) Destroy(c);
                }
                Plugin.Debug("Brim ship: " + rafts.Count + " rafts at anchor round the islet");
            }
            if (raftSpots == null) return;
            for (int i = 0; i < rafts.Count; i++)
            {
                if (rafts[i] == null) continue;
                // (riding the swell where they lie)
                Vector3 p = rafts[i].transform.position;
                p.y = Water - 0.35f + 0.08f * Mathf.Sin(Time.time * 1.1f + i);
                Vector3 out_ = raftSpots[i] - centre;
                out_.y = 0f;
                Quaternion turn = Quaternion.LookRotation(Vector3.Cross(Vector3.up, out_.normalized)) * Quaternion.Euler(1.5f * Mathf.Sin(Time.time * 0.8f + i * 2f), 0f, 2f * Mathf.Sin(Time.time * 0.7f + i));
                rafts[i].transform.SetPositionAndRotation(p, turn);
            }
        }

        float Water { get { return ZoneSystem.instance != null ? ZoneSystem.instance.m_waterLevel : pier.y; } }

        // What isn't to be seen of a thing under way (the user's, 2026-11-25): its water mask (what keeps the sea out
        // of its hull: it cut a hole in the sea, its edge straight, near the islet), and, a ship's, its ropes that
        // go out past its hull or down into the sea (made fast to the pier, and to the sail taken down: they hung
        // from its mast into the water ahead of it).
        static List<Renderer> Stray(Transform root, bool ropes, Bounds hull)
        {
            List<Renderer> stray = new List<Renderer>();
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || r is ParticleSystemRenderer) continue;
                string name = r.name.ToLowerInvariant();
                foreach (Material m in r.sharedMaterials) if (m != null) name += " " + m.name.ToLowerInvariant() + " " + (m.shader != null ? m.shader.name.ToLowerInvariant() : "");
                if (name.Contains("mask") || name.Contains("water")) { stray.Add(r); continue; }
                if (!ropes || !(r is LineRenderer || name.Contains("rope"))) continue;
                Bounds w = r.bounds;
                bool out_ = false;
                for (int i = 0; i < 8 && !out_; i++)
                {
                    Vector3 c = root.InverseTransformPoint(w.center + Vector3.Scale(w.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f)));
                    out_ = c.y < hull.min.y + 0.4f || Mathf.Abs(c.x - hull.center.x) > hull.extents.x + 0.8f || Mathf.Abs(c.z - hull.center.z) > hull.extents.z + 1f;
                }
                if (out_) stray.Add(r);
            }
            return stray;
        }

        List<Renderer> stray;
        bool strayHidden;

        void Unmoored(bool sailing)
        {
            if (sailing == strayHidden) return;
            if (stray == null)
            {
                stray = Stray(transform, true, b);
                Plugin.Debug("Brim ship: " + stray.Count + " parts not shown under way (" + string.Join(", ", stray.ConvertAll(r => r.name).ToArray()) + ")");
            }
            foreach (Renderer r in stray) if (r != null) r.enabled = !sailing;
            strayHidden = sailing;
        }

        // Where each lies at anchor: a third of the way round from each other (and from the pier), the first water
        // out from the shore deep enough all round it for a raft, short of the ship's round.
        Vector3[] RaftSpots(out int missed)
        {
            float water = Water;
            Vector3[] spots = new Vector3[RaftCount];
            missed = 0;
            for (int i = 0; i < RaftCount; i++)
            {
                float a = start + Mathf.PI / RaftCount + i * Mathf.PI * 2f / RaftCount;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), side = Vector3.Cross(Vector3.up, dir);
                float at = round - 14f;
                for (float r = Mathf.Max(10f, from * 0.5f); r <= round - 14f; r += 2f)
                {
                    Vector3 p = centre + dir * r;
                    bool clear = true;
                    foreach (Vector3 off in new[] { Vector3.zero, dir * 4f, -dir * 4f, side * 4f, -side * 4f })
                        if (clear) clear = Deep(p + off, water - 1.5f, ref missed);
                    if (clear) clear = !Standing(p + dir * 3f, dir, new Vector3(4.5f, 0f, 7f)); // (2.4.3: nor a rock or a pier there)
                    if (clear) { at = Mathf.Min(r + 6f, round - 14f); break; } // (a little further out than just afloat)
                }
                spots[i] = centre + dir * at;
            }
            return spots;
        }

        // A thing of the game's as it looks only: made unwoken, its workings, body and colliders taken out.
        static GameObject Bare(GameObject prefab, Transform under)
        {
            GameObject holder = new GameObject("IoV_Bare");
            holder.SetActive(false);
            GameObject go = Instantiate(prefab, holder.transform);
            for (int pass = 0; pass < 6; pass++)
            {
                bool any = false;
                MonoBehaviour[] scripts = go.GetComponentsInChildren<MonoBehaviour>(true);
                for (int i = scripts.Length - 1; i >= 0; i--) { DestroyImmediate(scripts[i]); any = true; }
                if (!any) break;
            }
            foreach (Joint j in go.GetComponentsInChildren<Joint>(true)) DestroyImmediate(j);
            foreach (Rigidbody body in go.GetComponentsInChildren<Rigidbody>(true)) DestroyImmediate(body);
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) if (!c.isTrigger) c.gameObject.layer = 0; else DestroyImmediate(c);
            foreach (AudioSource s in go.GetComponentsInChildren<AudioSource>(true)) DestroyImmediate(s);
            go.name = "IoV_BrimRaft";
            go.transform.SetParent(under, true);
            Destroy(holder);
            go.SetActive(true);
            return go;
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
