using System.Collections;
using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;

namespace IslandsOfValheim
{
    // A bench of the drowned's feast in Ægir's hall (AegirStaveHall marks each; AegirScene seats one on it).
    class FeastBench : MonoBehaviour { }

    // Ægir's seat at the hall's far end (AegirStaveHall marks it; he sits on it once his hall's scene is past).
    class HallThrone : MonoBehaviour { }

    // A living part of Ægir's hall (its hearth's fire, the pots' bubbling, the steam, the fermenter at work, the
    // light of the fire: AegirStaveHall marks each), on only once the Heart is given (AegirScene.Lively).
    class HallLife : MonoBehaviour
    {
        internal static void Set(Transform hall, bool on)
        {
            if (hall == null) return;
            foreach (HallLife part in hall.GetComponentsInChildren<HallLife>(true))
                if (part.gameObject.activeSelf != on) part.gameObject.SetActive(on);
        }
    }

    // Who is in Ægir's hall, and what's said there (Rán's price, step 4c; the user's pick of the sketch, 2026-11-24):
    // on each client for its own player, nothing of it saved or sent (as the drowned outside).
    //
    // Always there while the choice is still to make: Ægir, old and big, behind his ale cauldron over its sea-green
    // fire, looking to the door; Rán beside the empty hook; Kólga by the left arcade; both in their own bodies, not
    // shades (2.1.69's were see-through, the user asked why: this is their home); and the drowned at the feast down
    // both aisles, a bite now and then. The first time a player comes in through the door, it plays: Ægir greets
    // them, Rán tells of her light; Hafdís runs in through the door and offers herself, and Rán turns her down;
    // then Hugin comes out of a puff of black feathers, flies down to the hook's chain and speaks for the Allfather.
    // After that Hafdís stays where she stopped and Hugin circling the chain, till the choice (step 5). The player
    // keeps their own control throughout; the words come one after another in speech bubbles over the speakers.
    class AegirScene : MonoBehaviour
    {
        // (the hall's measures, as it was built: AegirStaveHall; public, so the location's copy keeps them)
        // (hookZ: where the hook hung till 2.1.75, the spot Rán and Kólga stand by still; seatZ: Ægir's seat's)
        public float plinth = 0.85f, hookZ = 40.16f, hookLow = 2.7f, potZ = 31f, potX = -3.4f, seatZ = 44.81f, wallZ = 0f; // (wallZ: where a thing hung on the back wall puts its back: StaveHall.WallFace)

        internal const string SeenBase = "iovp3hallscene"; // + the world's id: this player has seen it
        static readonly string[] RanTells = { "$iov_p3_hall_ran1", "$iov_p3_hall_ran2", "$iov_p3_hall_ran3", "$iov_p3_hall_ran4" };
        const float Line = 6.5f;     // (each line's time, as Hermóðr's)
        const float AegirSize = 1.35f, RanSize = 1.12f;

        // where each stands, as in the sketch the user approved (the hall floor's space; the door at z 26, the seat
        // at the far end, the cauldron in the nave's middle): Ægir behind his cauldron, Rán right of the hook, Kólga
        // by the left arcade, Hafdís on the cauldron's near side once she's run in, between you and Rán
        Vector2 AegirAt { get { return new Vector2(potX, potZ + 1.7f); } }
        Vector2 RanAt { get { return new Vector2(1.6f, hookZ + 0.45f); } }
        Vector2 KolgaAt { get { return new Vector2(-3.6f, hookZ - 2.3f); } }
        // (up the nave's middle toward Rán, now the cauldron's aside: 2.1.75)
        Vector2 HafdisAt { get { return new Vector2(0.3f, hookZ - 4.6f); } }
        // (from before the door, outside: she opens it and comes in through it, 2.1.70's came through it shut, the
        // user saw; on through it and off to the left, her body let through while she runs, so she doesn't shove you
        // as you stand inside: 2.1.70's did)
        Vector2[] HafdisRun { get { return new[] { new Vector2(0f, 24.3f), new Vector2(0f, 27.9f), new Vector2(0.9f, 30.5f), HafdisAt }; } }
        readonly List<HallDoor> openedForHer = new List<HallDoor>();

        // (the door she opened, shut again behind her, as it was)
        void ShutBehind()
        {
            bool first = true;
            foreach (HallDoor door in openedForHer) if (door != null && door.IsOpen) { door.Swing(false, first); first = false; }
            openedForHer.Clear();
        }

        IEnumerator ShutLater(float after)
        {
            yield return new WaitForSeconds(after);
            ShutBehind();
        }
        // (each looking down the hall to the door, Kólga a little across it)
        const float AegirYaw = 180f, RanYaw = 188f, KolgaYaw = 140f;
        Vector3 Perch { get { return new Vector3(0f, plinth + hookLow + 1.55f, hookZ - 0.06f); } }

        SpiritHuman aegir, ran, kolga, hafdis;
        internal SpiritHuman HafdisNow { get { return hafdis; } } // (the photo tour's)
        GameObject hugin;
        readonly List<SpiritHuman> feast = new List<SpiritHuman>();
        readonly List<long> bites = new List<long>();
        bool made, playing, ranToHafdis, perched, seated; // (perched: Hugin there, circling the chain; seated: Ægir on his seat)
        bool ending, ranToYou; // (the choice made, its end playing; Rán turned to you as she answers it)
        float circlingSince;
        const float CircleR = 1.1f, CircleSpeed = 0.9f;
        float nextCheck, nextDetail;
        internal static AegirScene Instance;
        internal bool Busy { get { return playing || ending; } } // (its scene, or the choice's end, playing)

        void OnEnable() { Instance = this; }

        void OnDisable() { Clear(); if (Instance == this) Instance = null; }

        // (its people there whenever the hall is: before the choice, and after it, as the choice left them)
        static bool Due { get { return Kolga.Done; } }

        // What's chosen (0 nothing, 1 given, 2 kept), and what the hall was made for: chosen by another meanwhile
        // (or undone), it's made again as that leaves it (2.1.81 only brought its life in, without the Heart, the
        // gold or anyone's new words: the Fable review of 2026-11-25)
        static int Choice { get { return RanPrice.Gave ? 1 : RanPrice.Kept ? 2 : 0; } }
        int madeFor;

        void Update()
        {
            Player player = Player.m_localPlayer;
            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + 1f;
                bool want = player != null && AegirHallHere.Here && Due;
                if (want && !made) Make(player);
                else if (!want && made) Clear();
                // (chosen by another, or undone: made again as that leaves it)
                if (made && !ending && player != null && Choice != madeFor) { Clear(); Make(player); }
                if (made && !playing && !ending && player != null && !RanPrice.Chosen && !player.IsTeleporting() && !player.IsDead() && !RanPrice.Seen(player, SeenBase) && Inside(player))
                    StartCoroutine(Play(player));
            }
            if (!made) return;
            if (playing || ending) KeepBubble();
            HeartFloats();
            // they keep to where they look (2.1.69's Ægir turned round after you as you went, the user saw): only Rán
            // turns to Hafdís as she answers her, and back again; Hafdís, once she's stopped, looks to Rán
            if (ran != null)
            {
                Vector3 back = ran.transform.localPosition + Quaternion.Euler(0f, RanYaw, 0f) * Vector3.forward;
                Vector3 you = player != null ? transform.InverseTransformPoint(player.transform.position) : back;
                Face(ran, ranToYou ? you : ranToHafdis && hafdis != null ? hafdis.transform.localPosition : back, 2f);
            }
            if (hafdis != null && hafdis.walking <= 0f) Face(hafdis, ran != null ? ran.transform.localPosition : Ahead(hafdis), 3f);
            // Hugin, once there, circling the chain slowly on his wings (the game's crow has no way to sit: 2.1.69's
            // hung on the chain with its wings spread)
            if (hugin != null && perched)
            {
                float a = (Time.time - circlingSince) * CircleSpeed;
                Vector3 p = Perch + new Vector3(Mathf.Cos(a) * CircleR, 0.15f * Mathf.Sin(a * 1.7f), Mathf.Sin(a) * CircleR);
                Vector3 step = p - hugin.transform.localPosition;
                hugin.transform.localPosition = p;
                if (step.sqrMagnitude > 0.000001f) hugin.transform.localRotation = Quaternion.LookRotation(step.normalized);
            }
            // the feast: a bite each now and then, by the world's clock, each at its own time
            double now = ZNet.instance != null ? ZNet.instance.GetTimeSeconds() : Time.time;
            for (int i = 0; i < feast.Count; i++)
            {
                if (feast[i] == null) continue;
                long slot = (long)((now + i * 4.3 + 2.0) / 15.0);
                if (slot == bites[i]) continue;
                if (bites[i] != long.MinValue) { feast[i].Eat(); if (slot % 23 == 11) feast[i].Burp(); }
                bites[i] = slot;
            }
            if (Time.time < nextDetail) return;
            nextDetail = Time.time + 0.25f;
            Camera cam = Utils.GetMainCamera();
            if (cam == null) return;
            Vector3 eye = cam.transform.position;
            foreach (SpiritHuman s in new[] { aegir, ran, kolga, hafdis }) if (s != null) s.Detail(Vector3.Distance(eye, s.transform.position));
            foreach (SpiritHuman s in feast) if (s != null) s.Detail(Vector3.Distance(eye, s.transform.position));
        }

        internal bool InsideHall(Player player) { return player != null && Inside(player); }

        // Just out of its door, before it (on the plinth's front or the path).
        internal bool OutFront(Player player)
        {
            if (player == null) return false;
            Vector3 p = transform.InverseTransformPoint(player.transform.position);
            return Mathf.Abs(p.x) < 10f && p.z <= 26.6f && p.z > 10f && p.y > plinth - 3f && p.y < plinth + 6f;
        }

        // In through the door, within the walls.
        bool Inside(Player player)
        {
            Vector3 p = transform.InverseTransformPoint(player.transform.position);
            return Mathf.Abs(p.x) < 9.8f && p.z > 26.6f && p.z < hookZ + 6f && p.y > plinth - 1f && p.y < plinth + 6f;
        }

        // ---- the people ----

        void Make(Player player)
        {
            made = true;
            madeFor = Choice;
            bool seen = RanPrice.Seen(player, SeenBase), chosen = RanPrice.Chosen;
            // Ægir: a giant, old, white-bearded, in the sea-blue of troll leather and a heavy fur, his cup in his hand;
            // himself, not a shade
            SpiritHuman.Look look = new SpiritHuman.Look
            {
                Model = 0, Hair = "Hair6", Beard = "Beard10", HairColor = new Vector3(0.82f, 0.84f, 0.84f),
                Chest = Own("ArmorTrollLeatherChest", "ArmorLeatherChest"), Legs = Own("ArmorTrollLeatherLegs", "ArmorLeatherLegs"), Shoulder = Own("CapeLox", "CapeTrollHide"),
            };
            // (his hands empty: 2.1.69's stood holding up a cup, which looked poor, the user said)
            // on his seat at the hall's end, always (the user's, 2.1.77; till then the first time he stood behind his
            // cauldron, in the nave)
            HallThrone throne = transform.parent != null ? transform.parent.GetComponentInChildren<HallThrone>(true) : null;
            seated = throne != null;
            aegir = seated ? SpiritHuman.SitOn(look, throne.transform, 0f, SpiritHuman.Solid, transform) : null;
            // (a seat that can't be sat on, the fallback throne's: standing before it, not missing, the Fable review of
            // 2026-11-25)
            if (aegir == null) { seated = false; aegir = Person(look, throne != null ? new Vector2(0f, seatZ - 4.2f) : AegirAt, AegirYaw, SpiritHuman.Solid, null); }
            if (aegir != null) aegir.transform.localScale = Vector3.one * AegirSize;
            // Rán: a tall woman of the sea, her skin the pale of the deep, her hair dark sea-green, in a long dress and
            // a cloak; herself, not a shade
            ran = Person(new SpiritHuman.Look
            {
                Model = 1, Hair = "Hair28", HairColor = new Vector3(0.16f, 0.36f, 0.34f), SkinColor = new Vector3(0.82f, 0.93f, 0.95f),
                Chest = Own("ArmorDress2", "ArmorDress1"), Shoulder = Own("CapeLinen", ""),
            }, RanAt, RanYaw, SpiritHuman.Solid, null);
            if (ran != null) ran.transform.localScale = Vector3.one * RanSize;
            // Kólga in the dress she rose from the sea in, her hair the pale of ice (the ice-cold one); herself too
            SpiritHuman.Look hers = RanPrice.KolgaLook();
            hers.HairColor = new Vector3(0.84f, 0.92f, 0.95f);
            hers.SkinColor = new Vector3(0.86f, 0.95f, 1f);
            kolga = Person(hers, KolgaAt, KolgaYaw, SpiritHuman.Solid, null);
            // (Hafdís and Hugin till the choice: then they've gone, back to Valhalla and the Allfather)
            if (seen && !chosen) { Hafdis(HafdisAt); Hugin(Perch, false); }
            if (seen || chosen) Speakers();
            // given: the Heart on its hook, the hall in its gold light again
            if (RanPrice.Gave) { HangHeart(); Lit(1f); }
            // its life (the drowned at the feast, the hearth's fire, the steam over the pots and the dishes, the
            // fermenter at work) only once the Heart is given: till then, and if it's kept, the hall lies dead (the
            // user's, 2.1.81)
            Lively(RanPrice.Gave, false);
            Plugin.Debug("Ægir's hall: the people in it (" + feast.Count + " at the feast" + (seen ? ", Hafdís and Hugin" : "") + ") at " + Time.time.ToString("F1"));
        }

        static string Own(string name, string otherwise)
        {
            return PrefabManager.Instance.GetPrefab(name) != null ? name : otherwise;
        }

        // One standing at a spot of the floor, on whatever's there (the plinth's top), turned (yaw) as given.
        SpiritHuman Person(SpiritHuman.Look look, Vector2 at, float yaw, int ghost, Color? tint, string right = "", string left = "")
        {
            SpiritHuman.NextTint = tint;
            SpiritHuman who = SpiritHuman.MakeLocal(look, SpiritHuman.Stand, "", ghost, transform, transform.TransformPoint(Floor(at)), transform.rotation * Quaternion.Euler(0f, yaw, 0f), right, left);
            SpiritHuman.NextTint = null;
            return who;
        }

        // The floor under a spot (the plinth's top: the highest solid thing a little over it).
        Vector3 Floor(Vector2 at)
        {
            Vector3 from = transform.TransformPoint(new Vector3(at.x, plinth + 1.2f, at.y));
            RaycastHit hit;
            float y = plinth;
            if (Physics.Raycast(from, -transform.up, out hit, 3f, LayerMask.GetMask("Default", "static_solid", "piece", "terrain"), QueryTriggerInteraction.Ignore))
                y = transform.InverseTransformPoint(hit.point).y;
            return new Vector3(at.x, y, at.y);
        }

        // Hafdís as she is in Valhalla, come from there in her own body: the shield-maiden's look, her pale gold hair.
        void Hafdis(Vector2 at)
        {
            hafdis = Person(HafdisLook(), at, 0f, SpiritHuman.Solid, null, "SpearElderbark", "ShieldSerpentscale");
        }

        static SpiritHuman.Look HafdisLook()
        {
            return new SpiritHuman.Look
            {
                Model = 1, Hair = "Hair20", HairColor = ValhallaDuel.HafdisHair,
                Chest = "ArmorCarapaceChest", Legs = "ArmorCarapaceLegs", Shoulder = "CapeFeather",
            };
        }

        // Hugin, the Allfather's raven: perched on the hook's chain, or (coming) on the wing.
        void Hugin(Vector3 at, bool flying)
        {
            hugin = OdinRavens.Make(transform.TransformPoint(at));
            if (hugin == null) return;
            hugin.transform.SetParent(transform, true);
            Wings(hugin, true);
            perched = !flying;
            circlingSince = Time.time;
        }

        static void Wings(GameObject bird, bool flying)
        {
            Animator animator = bird != null ? bird.GetComponentInChildren<Animator>(true) : null;
            if (animator == null) return;
            foreach (AnimatorControllerParameter p in animator.parameters)
            {
                if (p.type != AnimatorControllerParameterType.Bool) continue;
                string n = p.name.ToLowerInvariant();
                if (n.Contains("fly") || n.Contains("flap")) animator.SetBool(p.name, flying);
            }
        }

        // Once it's been seen, each can be spoken to, their words by turns (the user's, 2.1.71: Ægir's own of his
        // hall and his brewing, Kólga's and Hafdís's as they are now; Rán what was lost and what she asks). (Their
        // bodies are their own: solid ones have one to point at.)
        static readonly string[] AegirTalk = { "$iov_p3_hall_aegir_talk1", "$iov_p3_hall_aegir_talk2", "$iov_p3_hall_aegir_talk3" };
        static readonly string[] KolgaTalk = { "$iov_p3_hall_kolga_talk1", "$iov_p3_hall_kolga_talk2", "$iov_p3_hall_kolga_talk3" };
        static readonly string[] HafdisTalk = { "$iov_p3_hall_hafdis_talk1", "$iov_p3_hall_hafdis_talk2", "$iov_p3_hall_hafdis_talk3" };

        void Speakers()
        {
            Speaks(aegir, "Ægir", AegirLines(), (seated ? 1.7f : 2.2f) * AegirSize);
            Speaks(ran, "Rán", RanLines(), 2.2f * RanSize);
            // (and to her, the Heart given: the alt use key, while it can be: the user's, 2.1.75, for the hook)
            ValhallaSpeaker hers = ran != null ? ran.GetComponent<ValhallaSpeaker>() : null;
            if (hers != null) { hers.altCan = RanChoice.CanChoose; hers.altDo = RanChoice.Give; hers.altLabel = "$iov_p3_hook"; }
            Speaks(kolga, "Kólga", KolgaLines(), 2.2f);
            Speaks(hafdis, "$iov_hafdis", HafdisTalk, 2.2f);
        }

        // Once it's chosen, each their word on it first, then their own that still hold (the user's, 2.1.74: those
        // of the tale to speak of what was chosen). (Ægir's "even my gold looks dull" not once it's lit; Kólga's
        // "mother still holds it against me" not once it's given.)
        static string[] AegirLines()
        {
            if (RanPrice.Gave) return new[] { "$iov_p3_aegir_gave", "$iov_p3_hall_aegir_talk1", "$iov_p3_hall_aegir_talk2" };
            if (RanPrice.Kept) return new[] { "$iov_p3_aegir_kept", "$iov_p3_hall_aegir_talk1", "$iov_p3_hall_aegir_talk2", "$iov_p3_hall_aegir_talk3" };
            return AegirTalk;
        }

        static string[] KolgaLines()
        {
            if (RanPrice.Gave) return new[] { "$iov_p3_kolga_gave", "$iov_p3_hall_kolga_talk2", "$iov_p3_hall_kolga_talk3" };
            if (RanPrice.Kept) return new[] { "$iov_p3_kolga_kept", "$iov_p3_hall_kolga_talk1", "$iov_p3_hall_kolga_talk2", "$iov_p3_hall_kolga_talk3" };
            return KolgaTalk;
        }

        // (Rán, once it's chosen: her word on it)
        static string[] RanLines()
        {
            if (RanPrice.Gave) return new[] { "$iov_p3_hall_ran_give" };
            if (RanPrice.Kept) return new[] { "$iov_p3_hall_ran_keep" };
            return new[] { "$iov_p3_hall_ran2", "$iov_p3_hall_ran3", "$iov_p3_hall_ran4" };
        }

        // (as the choice is made: everyone's words anew)
        void Relines()
        {
            foreach (KeyValuePair<SpiritHuman, string[]> p in new[] { new KeyValuePair<SpiritHuman, string[]>(aegir, AegirLines()), new KeyValuePair<SpiritHuman, string[]>(ran, RanLines()), new KeyValuePair<SpiritHuman, string[]>(kolga, KolgaLines()) })
            {
                ValhallaSpeaker speaker = p.Key != null ? p.Key.GetComponent<ValhallaSpeaker>() : null;
                if (speaker != null) speaker.lines = p.Value;
            }
        }

        static void Speaks(SpiritHuman who, string name, string[] lines, float height)
        {
            if (who == null || who.GetComponent<ValhallaSpeaker>() != null) return;
            ValhallaSpeaker speaker = who.gameObject.AddComponent<ValhallaSpeaker>();
            speaker.who = ValhallaSpeaker.Drowned;
            speaker.lines = lines;
            speaker.title = name;
            speaker.height = height;
        }

        // The hall alive or not (lively): the drowned at the feast there or gone, and its living parts (HallLife) on or
        // off. (fading: the drowned come faded out, for Giving to bring them in)
        bool lively;
        void Lively(bool on, bool fading)
        {
            lively = on;
            if (on && feast.Count == 0)
            {
                Feast();
                if (fading) foreach (SpiritHuman s in feast) if (s != null) s.Fade(0f);
            }
            else if (!on)
            {
                foreach (SpiritHuman s in feast) if (s != null) Destroy(s.gameObject);
                feast.Clear();
                bites.Clear();
            }
            HallLife.Set(transform.parent, on);
        }

        // The drowned at the feast: one on each bench but every fifth, some with a cup.
        void Feast()
        {
            List<FeastBench> benches = new List<FeastBench>(transform.parent != null ? transform.parent.GetComponentsInChildren<FeastBench>(true) : new FeastBench[0]);
            // (in the same order on every client and every time: by where they stand)
            benches.Sort((a, b) =>
            {
                Vector3 pa = a.transform.localPosition, pb = b.transform.localPosition;
                int byX = pa.x.CompareTo(pb.x);
                return byX != 0 ? byX : pa.z.CompareTo(pb.z);
            });
            for (int i = 0; i < benches.Count; i++)
            {
                if (i % 5 == 3) continue;
                SpiritHuman.NextTint = SeaDrowned.Tint;
                SpiritHuman who = SpiritHuman.SitOn(SeaDrowned.Dressed(i + 60), benches[i].transform, 0f, SpiritHuman.GhostSoft, transform, i % 3 == 1 ? "Tankard" : "");
                SpiritHuman.NextTint = null;
                if (who == null) continue;
                feast.Add(who);
                bites.Add(long.MinValue);
            }
        }

        void Clear()
        {
#if IOV_DEV
            if (made) Plugin.Debug("Ægir's hall: the people in it cleared at " + Time.time.ToString("F1") + (playing ? ", mid-scene" : "") + " (Here " + AegirHallHere.Here + ", Kólga done " + Kolga.Done +
                ", chosen " + RanPrice.Chosen + ", " + gameObject.activeInHierarchy + "/" + enabled + "):\n" + System.Environment.StackTrace);
#endif
            StopAllCoroutines();
            playing = false;
            ranToHafdis = false;
            foreach (SpiritHuman s in new[] { aegir, ran, kolga, hafdis }) if (s != null) Destroy(s.gameObject);
            foreach (SpiritHuman s in feast) if (s != null) Destroy(s.gameObject);
            if (hugin != null) Destroy(hugin);
            // (Hafdís's going cut short: its light and her fading shade, no longer the coroutine's to put away)
            if (liftShine != null) Destroy(liftShine);
            if (liftShade != null) Destroy(liftShade.gameObject);
            liftShine = null;
            liftShade = null;
            aegir = ran = kolga = hafdis = null;
            hugin = null;
            perched = false;
            seated = false;
            ending = false;
            heartRising = false;
            ranToYou = false;
            if (heart != null) Destroy(heart);
            heart = null;
            foreach (Light light in gold) if (light != null) Destroy(light.gameObject);
            gold.Clear();
            goldFull.Clear();
            ShutBehind();
            feast.Clear();
            bites.Clear();
            made = false;
        }

        // (development: iov_p3 scene) everything made again, to play from the start the next time you come in
        internal void Again() { Clear(); nextCheck = 0f; }

        // ---- the choice's end (RanChoice) ----

        GameObject heart;
        readonly List<Light> gold = new List<Light>();
        readonly List<float> goldFull = new List<float>();

        // The Heart of the Sea in the air over the seat, bigger than it's carried, glowing.
        void HangHeart()
        {
            if (heart != null) return;
            GameObject prefab = ObjectDB.instance != null ? ObjectDB.instance.GetItemPrefab(Story.BrimHeart) : null;
            if (prefab == null) { Plugin.Log.LogWarning("Ægir's hall: no Heart of the Sea to hang"); return; }
            ZNetView.m_forceDisableInit = true;
            try { heart = Instantiate(prefab, transform, false); }
            finally { ZNetView.m_forceDisableInit = false; }
            heart.name = "IoV_HungHeart";
            // (only how it looks: nothing that makes it an item lying about)
            for (int pass = 0; pass < 6; pass++)
            {
                bool any = false;
                MonoBehaviour[] scripts = heart.GetComponentsInChildren<MonoBehaviour>(true);
                for (int i = scripts.Length - 1; i >= 0; i--) { DestroyImmediate(scripts[i]); any = true; }
                if (!any) break;
            }
            foreach (Rigidbody body in heart.GetComponentsInChildren<Rigidbody>(true)) DestroyImmediate(body);
            foreach (Collider c in heart.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);
            // (and without the glint of a thing lying to be picked up: 2.1.73's sparkled so, the user saw)
            foreach (ParticleSystem shine in heart.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (shine.gameObject != heart) { shine.gameObject.SetActive(false); continue; }
                ParticleSystem.EmissionModule emission = shine.emission;
                emission.enabled = false;
                shine.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ParticleSystemRenderer drawnBy = shine.GetComponent<ParticleSystemRenderer>();
                if (drawnBy != null) drawnBy.enabled = false;
            }
            heart.transform.localScale = prefab.transform.localScale * HeartSize;
            // Stood up, its face to the door, its stone hanging under (which way round puts the stone down is found
            // by turning it about and looking: the tallest it stands, with its weight, its vertices' middle, lowest)
            Quaternion up = Quaternion.Euler(90f, 0f, 0f);
            Quaternion best = up;
            float bestScore = float.MinValue;
            for (int a = 0; a < 360; a += 15)
            {
                Quaternion turn = Quaternion.AngleAxis(a, Vector3.forward) * up;
                heart.transform.localRotation = turn;
                Bounds b;
                Vector3 middle;
                if (!Drawn(heart, out b, out middle)) break;
                float score = b.size.y * 10f + (b.center.y - middle.y);
                if (score > bestScore) { bestScore = score; best = turn; }
            }
            heartTurn = best;
            heart.transform.localRotation = best;
            // how far its back stands out behind where it's put, so it's put with its back at the wall (2.1.77's
            // stood off the wall, the user saw)
            heart.transform.localPosition = Vector3.zero;
            float most = float.MinValue;
            foreach (MeshFilter f in heart.GetComponentsInChildren<MeshFilter>(true))
            {
                if (f.sharedMesh == null) continue;
                Bounds mb = f.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    most = Mathf.Max(most, transform.InverseTransformPoint(f.transform.TransformPoint(corner)).z);
                }
            }
            heartBack = most > float.MinValue ? most - transform.InverseTransformPoint(heart.transform.position).z : 0.15f;
            Plugin.Debug("Ægir's hall: the Heart's back " + heartBack.ToString("F2") + " behind its middle");
            heart.transform.localPosition = HeartSpot;
            Light glow = new GameObject("IoV_HeartLight").AddComponent<Light>();
            glow.transform.SetParent(heart.transform, false);
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.82f, 0.45f);
            glow.range = 9f;
            glow.intensity = 2.6f;
            glow.shadows = LightShadows.None;
            heartGlow = glow;
        }
        Light heartGlow; // (its own: the item's small glow is the first light in it, which 2.1.77-2.1.82 made breathe)

        // Where the Heart rests once given: on the back wall high over Ægir's seat, still, its face to the door, where
        // the user marked (2.1.77; 2.1.76's hung in the air before the wall, turning; till then on a hook). Its light
        // breathing a little.
        Vector3 HeartSpot { get { return new Vector3(0f, plinth + 6.6f, (wallZ > 0f ? wallZ : seatZ + 1.1f - 0.04f) - heartBack); } }
        float heartBack = 0.15f;
        const float HeartSize = 5.5f; // (3, 2.1.76's, was a small ring up there)
        Quaternion heartTurn = Quaternion.identity;
        bool heartRising;

        void HeartFloats()
        {
            if (heart == null || heartRising) return;
            heart.transform.localPosition = HeartSpot;
            heart.transform.localRotation = heartTurn;
            if (heartGlow != null) heartGlow.intensity = 2.6f + 0.5f * Mathf.Sin(Time.time * 1.1f);
        }

        // A thing's drawn bounds (world) and the middle of its meshes' points.
        static bool Drawn(GameObject go, out Bounds bounds, out Vector3 middle)
        {
            bounds = new Bounds();
            middle = Vector3.zero;
            bool any = false;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer || !r.enabled) continue;
                if (!any) { bounds = r.bounds; any = true; } else bounds.Encapsulate(r.bounds);
            }
            int n = 0;
            foreach (MeshFilter f in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (f.sharedMesh == null || !f.sharedMesh.isReadable) continue;
                foreach (Vector3 v in f.sharedMesh.vertices) { middle += f.transform.TransformPoint(v); n++; }
            }
            foreach (SkinnedMeshRenderer s in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (s.sharedMesh == null || !s.sharedMesh.isReadable) continue;
                foreach (Vector3 v in s.sharedMesh.vertices) { middle += s.transform.TransformPoint(v); n++; }
            }
            middle = n > 0 ? middle / n : bounds.center;
            return any;
        }

        // The hall in its gold light again, by k (0 dark as it was, 1 lit): about the hook, and down the nave and aisles.
        void Lit(float k)
        {
            if (gold.Count == 0)
            {
                Gold(new Vector3(0f, plinth + 5f, hookZ), 26f, 2.4f);
                for (int i = 0; i < 4; i++)
                {
                    float z = 28f + i * 5.2f;
                    Gold(new Vector3(0f, plinth + 6.5f, z), 16f, 1.4f);
                    foreach (float side in new[] { -1f, 1f }) Gold(new Vector3(side * 7.8f, plinth + 3f, z), 9f, 1f);
                }
            }
            for (int i = 0; i < gold.Count; i++) if (gold[i] != null) gold[i].intensity = goldFull[i] * k;
        }

        void Gold(Vector3 at, float range, float intensity)
        {
            Light light = new GameObject("IoV_HallGold").AddComponent<Light>();
            light.transform.SetParent(transform, false);
            light.transform.localPosition = at;
            light.type = LightType.Point;
            light.color = new Color(1f, 0.8f, 0.45f);
            light.range = range;
            light.intensity = 0f;
            light.shadows = LightShadows.None;
            gold.Add(light);
            goldFull.Add(intensity);
        }

#if IOV_DEV
        internal static bool stayDown; // (the photo tour's: the choice's end played without going up after it)
#endif

        void Up(Player player)
        {
            if (player == null || player != Player.m_localPlayer) return;
#if IOV_DEV
            if (stayDown) return;
#endif
            Vector3 pool;
            if (!Kolga.PoolAt(out pool)) pool = new Vector3(transform.position.x, ZoneSystem.instance != null ? ZoneSystem.instance.m_waterLevel : 30f, transform.position.z);
            AegirWay.Surface(player, pool);
        }

        // Given (to Rán herself, the user's: 2.1.73-2.1.75 hung it on a hook): in her hands it rises, up over the
        // seat to its place in the air there, and the hall's gold light comes back as it goes; Rán's word; Hafdís and
        // Hugin called home by the Allfather, gone in his ravens' puff of feathers; and you go up.
        internal void Gave(Player player) { StartCoroutine(Giving(player)); }

        IEnumerator Giving(Player player)
        {
            ending = true;
            madeFor = Choice; // (its own end plays it out: not made again)
            ranToYou = true;
            HangHeart();
            // the hall comes alive as the light comes back: the drowned at the feast faded in with it, the fire and
            // the steam at once
            Lively(true, true);
            if (heart != null && ran != null)
            {
                heartRising = true;
                // (in her hands, before her: 2.1.76's began over her head)
                Vector3 from = ran.transform.localPosition + Vector3.up * (0.6f * RanSize) + ran.transform.localRotation * Vector3.forward * 0.6f; // (its stone low, the ring standing up from it)
                Vector3 full = heart.transform.localScale, small = full * (1.8f / HeartSize);
                heart.transform.localPosition = from;
                heart.transform.localScale = small;
                RanPrice.LocalFx("fx_guardstone_activate", heart.transform.position);
                yield return new WaitForSeconds(0.8f);
                const float Rise = 3.5f;
                for (float t = 0f; t < Rise; t += Time.deltaTime)
                {
                    float k = Mathf.SmoothStep(0f, 1f, t / Rise);
                    if (heart == null) break;
                    heart.transform.localPosition = Vector3.Lerp(from, HeartSpot, k);
                    heart.transform.localScale = Vector3.Lerp(small, full, k);
                    heart.transform.localRotation = Quaternion.Euler(0f, (1f - k) * 360f, 0f) * heartTurn; // (turning, slowing, to face the door at the wall)
                    Lit(k);
                    foreach (SpiritHuman s in feast) if (s != null) s.Fade(k);
                    yield return null;
                }
                if (heart != null) heart.transform.localScale = full;
                heartRising = false;
            }
            else for (float t = 0f; t < 3f; t += Time.deltaTime) { float k = Mathf.SmoothStep(0f, 1f, t / 3f); Lit(k); foreach (SpiritHuman s in feast) if (s != null) s.Fade(k); yield return null; }
            Lit(1f);
            foreach (SpiritHuman s in feast) if (s != null) s.Fade(1f);
            ranToYou = false;
            Relines();
            Say(ran, "$iov_p3_hall_ran_give", 2.2f * RanSize + 0.2f);
            yield return new WaitForSeconds(Line);
            yield return StartCoroutine(CalledHome());
            // (not sent up any more, the user's, 2026-11-25: the door opens as on keeping, and you go up the way
            // you came, by its "Return to the surface", to find the brother home in the village)
            OpenDoors();
            ending = false;
        }

        void OpenDoors()
        {
            bool first = true;
            if (transform.parent != null)
                foreach (HallDoor door in transform.parent.GetComponentsInChildren<HallDoor>(true))
                    if (!door.IsOpen) { door.Swing(true, first, -1); first = false; }
        }

        // Kept (asked as you went to open the hall's door from inside, the user's: 2.1.73 asked at the sea door
        // far down the path): Rán turns to you where she stands and says so be it, the Heart awake; then the door
        // opens for you, and you go your way (not sent up).
        internal void Kept(Player player) { StartCoroutine(Keeping(player)); }

        IEnumerator Keeping(Player player)
        {
            ending = true;
            madeFor = Choice; // (its own end plays it out: not made again)
            Relines();
            ranToYou = true;
            yield return new WaitForSeconds(0.8f);
            Say(ran, "$iov_p3_hall_ran_keep", 2.2f * RanSize + 0.2f);
            yield return new WaitForSeconds(Line + 0.3f);
            ranToYou = false;
            // Hafdís and Hugin called home here too (2.1.73-2.1.82 left them standing after it, Hafdís still saying
            // the choice was yours: the Fable review of 2026-11-25)
            yield return StartCoroutine(CalledHome());
            OpenDoors();
            ending = false;
        }

        // Hafdís and Hugin, the choice made, called home by the Allfather: gone in his ravens' puff of feathers.
        IEnumerator CalledHome()
        {
            // Hafdís as a valkyrie called home (the user's, 2026-11-25: not in the ravens' puff, Hugin's own): a gold
            // light about her, a beat of wings, lifted up into it, gone in a flash of gold
            Plugin.Debug("Ægir's hall: Hafdís and Hugin called home (Hafdís " + (hafdis != null ? "at " + hafdis.transform.position.ToString("F1") : "not here") + ") at " + Time.time.ToString("F1"));
            if (hafdis != null) yield return StartCoroutine(Lifted(hafdis));
            foreach (Component gone in new Component[] { hugin != null ? hugin.transform : null })
            {
                if (gone == null) continue;
                Vector3 at = gone.transform.position + Vector3.up * 1f;
                RanPrice.LocalFx("fx_raven_despawn", at);
                RanPrice.LocalFx("vfx_raven_feathers", at);
                RanPrice.LocalFx("sfx_raven_kaw", at);
                Destroy(gone.gameObject);
                yield return new WaitForSeconds(0.6f);
            }
            hafdis = null;
            hugin = null;
            perched = false;
        }

        GameObject liftShine;
        SpiritHuman liftShade;

        IEnumerator Lifted(SpiritHuman her)
        {
            Transform t = her.transform;
            Vector3 from = t.localPosition;
            GameObject shine = liftShine = new GameObject("IoV_HafdisCalled");
            shine.transform.SetParent(t, false);
            shine.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            Light gold = shine.AddComponent<Light>();
            gold.type = LightType.Point;
            gold.color = new Color(1f, 0.82f, 0.45f);
            gold.range = 7f;
            gold.intensity = 0f;
            gold.shadows = LightShadows.None;
            foreach (Collider c in her.GetComponentsInChildren<Collider>()) c.enabled = false; // (no more to be spoken to)
            // (2.1.85-89 went in a burst of gold and sparks, the sparks left glittering where she'd been after she was
            // gone, the user said: now a soft column of light comes down on her, as on the drowned who mend your
            // ship; she's lifted up into it, and goes with it as it fades)
            const float Glow = 0.9f, Rise = 2.2f, Fade = 1.3f;
            LightBeam.Over(t.position, Glow + Rise + Fade * 0.5f, 0.9f, Glow, Fade, true);
            RanPrice.LocalFx("sfx_valkyrie_flapwing", t.position + Vector3.up * 1.5f);
            for (float s = 0f; s < Glow && her != null; s += Time.deltaTime) { gold.intensity = 3f * s / Glow; yield return null; }
            for (float s = 0f; s < Rise && her != null; s += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, s / Rise);
                t.localPosition = from + Vector3.up * (3.2f * k);
                gold.intensity = 3f + 2f * k;
                yield return null;
            }
            if (her == null) yield break;
            // (gone at the light's brightest, high in it; the light lingers a moment and fades where she was)
            // (2.1.90 had her simply gone there, the user said it wanted a going and a sound for it: now she melts
            // into the light, a gold shade of her still rising as it fades away, in the Allfather's own wisp of
            // going, as she went in Valhalla, with a sound for it)
            shine.transform.SetParent(transform, true);
            Vector3 top = t.position;
            SpiritHuman.NextTint = new Color(1f, 0.85f, 0.5f, 0.5f);
            SpiritHuman shade = SpiritHuman.MakeLocal(HafdisLook(), SpiritHuman.Stand, "", SpiritHuman.GhostSoft, transform, top, t.rotation, "SpearElderbark", "ShieldSerpentscale");
            SpiritHuman.NextTint = null;
            liftShade = shade;
            if (shade != null) foreach (Collider c in shade.GetComponentsInChildren<Collider>()) c.enabled = false;
            Destroy(her.gameObject);
            RanPrice.LocalFx("vfx_odin_despawn", top + Vector3.up * 1f);
            FirstFx(top + Vector3.up * 1.2f, "sfx_odin_despawn", "sfx_offering", "fx_guardstone_activate");
            for (float s = 0f; s < Fade; s += Time.deltaTime)
            {
                float k = s / Fade;
                if (gold != null) gold.intensity = 5f * (1f - k);
                if (shade != null)
                {
                    shade.transform.position = top + Vector3.up * (0.8f * Mathf.SmoothStep(0f, 1f, k));
                    shade.Fade(1f - Mathf.SmoothStep(0f, 1f, k));
                }
                yield return null;
            }
            if (shade != null) Destroy(shade.gameObject);
            if (shine != null) Destroy(shine);
        }

        // (the first of these the game has: a sound's name may not be there in every version)
        static void FirstFx(Vector3 at, params string[] names)
        {
            foreach (string name in names)
            {
                bool there = (ZNetScene.instance != null && ZNetScene.instance.GetPrefab(name) != null) || Jotunn.Managers.PrefabManager.Instance.GetPrefab(name) != null;
                if (there) { RanPrice.LocalFx(name, at); return; }
            }
        }

        // The hall's door shut (as the scene begins: you came in through it, and Hafdís is still to).
        void ShutTheDoor()
        {
            bool first = true;
            if (transform.parent != null)
                foreach (HallDoor door in transform.parent.GetComponentsInChildren<HallDoor>(true))
                    if (door.IsOpen) { door.Swing(false, first); first = false; }
        }

        // ---- turning ----

        Vector3 Ahead(Component who) { return who != null ? who.transform.localPosition + who.transform.localRotation * Vector3.forward : Vector3.forward; }

        void Face(Component who, Vector3 target, float speed)
        {
            if (who == null) return;
            Vector3 d = target - who.transform.localPosition;
            d.y = 0f;
            if (d.sqrMagnitude < 0.01f) return;
            who.transform.localRotation = Quaternion.Slerp(who.transform.localRotation, Quaternion.LookRotation(d.normalized), Time.deltaTime * speed);
        }

        // ---- the scene ----

        // A line in a speech bubble over the one saying it, as everyone's in the tale (2.1.70 put them in the middle of
        // the screen: the user wants the bubbles).
        // (what's being said now, and until when: the game drops a bubble whose speaker is out of sight as it's
        // said, for good, 2.1.72's tour found; Hafdís says hers behind you at the door. So it's put up again, while
        // its time lasts, whenever it's gone: it shows as soon as you turn to them.)
        static Component saying;
        static string said;
        static float sayHeight, sayUntil;
        float nextBubbleCheck;
        static readonly System.Reflection.FieldInfo npcTexts = HarmonyLib.AccessTools.Field(typeof(Chat), "m_npcTexts");

        static bool HasBubble(Component who)
        {
            IList texts = npcTexts != null && Chat.instance != null ? npcTexts.GetValue(Chat.instance) as IList : null;
            if (texts == null) return true; // (can't tell: left as it is)
            foreach (object t in texts)
                if (HarmonyLib.Traverse.Create(t).Field("m_go").GetValue() as GameObject == who.gameObject) return true;
            return false;
        }

        void KeepBubble()
        {
            if (saying == null || Time.time >= sayUntil - 0.3f || Time.time < nextBubbleCheck || Chat.instance == null) return;
            nextBubbleCheck = Time.time + 0.4f;
            if (!HasBubble(saying)) Chat.instance.SetNpcText(saying.gameObject, Vector3.up * sayHeight, 40f, sayUntil - Time.time, "", said, false);
        }

        static void Say(Component who, string line, float height)
        {
            saying = who;
            said = line;
            sayHeight = height;
            sayUntil = Time.time + Line + 0.4f;
            if (who != null && Chat.instance != null) Chat.instance.SetNpcText(who.gameObject, Vector3.up * height, 40f, Line + 0.4f, "", line, false);
            // (2.1.71's tour showed every line's bubble but Ægir's first)
            Plugin.Debug("Ægir's hall: at " + Time.time.ToString("F1") + " " + line + (who == null ? " (no one to say it)" : Chat.instance == null ? " (no chat)" : " over " + who.name + " at " + who.transform.position.ToString("F1")));
#if IOV_DEV
            if (Plugin.Instance != null) Plugin.Instance.StartCoroutine(Bubbles(line));
#endif
        }

#if IOV_DEV
        // (development: the game's own bubbles a moment later, whose each is and whether it's showing)
        static IEnumerator Bubbles(string line)
        {
            yield return new WaitForSeconds(1.5f);
            if (Chat.instance == null) yield break;
            IList texts = HarmonyLib.Traverse.Create(Chat.instance).Field("m_npcTexts").GetValue() as IList;
            if (texts == null) { Plugin.Debug("Ægir's hall: (no bubble list)"); yield break; }
            List<string> seen = new List<string>();
            foreach (object t in texts)
            {
                HarmonyLib.Traverse it = HarmonyLib.Traverse.Create(t);
                GameObject go = it.Field("m_go").GetValue() as GameObject, gui = it.Field("m_gui").GetValue() as GameObject;
                seen.Add((go != null ? go.name + "@" + go.transform.position.ToString("F1") : "none") + (gui != null ? (gui.activeInHierarchy ? " shown" : " hidden") : " no gui"));
            }
            Plugin.Debug("Ægir's hall: after " + line + ", bubbles: " + string.Join("; ", seen.ToArray()));
        }
#endif

        IEnumerator Play(Player player)
        {
            playing = true;
            Plugin.Log.LogInfo("Rán's price: the scene in Ægir's hall begins");
            yield return new WaitForSeconds(1.2f);
            ShutTheDoor(); // (the door shut while it plays, the user's: you're in, and Hafdís will open it again)
            // Ægir greets you, and says it wasn't he who called you; Kólga tells her mother who you are; Rán bids you
            // come closer, and waits till you do; then she tells of her light (2.1.72 went from his welcome straight
            // into the light, too quickly, the user said)
            Say(aegir, "$iov_p3_hall_aegir", (seated ? 1.7f : 2.2f) * AegirSize + 0.3f);
            yield return new WaitForSeconds(Line);
            Say(aegir, "$iov_p3_hall_aegir2", (seated ? 1.7f : 2.2f) * AegirSize + 0.3f);
            yield return new WaitForSeconds(Line);
            Say(kolga, "$iov_p3_hall_kolga_call", 2.4f);
            yield return new WaitForSeconds(Line);
            Say(ran, "$iov_p3_hall_ran_come", 2.2f * RanSize + 0.2f);
            yield return new WaitForSeconds(Line);
            // (till you come within some steps of her: no hurry)
            while (player != null && ran != null)
            {
                Vector3 you = transform.InverseTransformPoint(player.transform.position), her = ran.transform.localPosition;
                if (new Vector2(you.x - her.x, you.z - her.z).magnitude < 6.5f) break;
                yield return new WaitForSeconds(0.25f);
            }
            yield return new WaitForSeconds(0.6f);
            foreach (string line in RanTells)
            {
                Say(ran, line, 2.2f * RanSize + 0.2f);
                yield return new WaitForSeconds(Line);
            }
            // Hafdís, before the door outside: she opens it, runs in through it, and stops on the cauldron's near
            // side, between you and Rán; the door shut again behind her if it was shut
            Vector2[] run = HafdisRun;
            Hafdis(run[0]);
            Collider herBody = hafdis != null ? hafdis.GetComponent<Collider>() : null;
            if (herBody != null) herBody.enabled = false;
            Say(hafdis, "$iov_p3_hall_hafdis", 2.4f);
            bool first = true;
            if (transform.parent != null)
                foreach (HallDoor door in transform.parent.GetComponentsInChildren<HallDoor>(true))
                    if (!door.IsOpen) { door.Swing(true, first); first = false; openedForHer.Add(door); }
            if (openedForHer.Count > 0) yield return new WaitForSeconds(0.7f); // (the leaves swinging back first)
            const float Pace = 3.4f;
            float shown = 0f;
            for (int leg = 0; leg + 1 < run.Length && hafdis != null; leg++)
            {
                Vector3 a = Floor(run[leg]), b = Floor(run[leg + 1]);
                float length = Vector2.Distance(run[leg], run[leg + 1]);
                for (float t = 0f; t < length / Pace; t += Time.deltaTime)
                {
                    if (hafdis == null) break;
                    float k = t * Pace / Mathf.Max(0.01f, length);
                    hafdis.transform.localPosition = Vector3.Lerp(a, b, k);
                    Vector3 way = b - a;
                    way.y = 0f;
                    if (way.sqrMagnitude > 0.01f) hafdis.transform.localRotation = Quaternion.Slerp(hafdis.transform.localRotation, Quaternion.LookRotation(way.normalized), Time.deltaTime * 8f);
                    hafdis.walking = Pace;
                    shown += Time.deltaTime;
                    yield return null;
                }
            }
            if (hafdis != null) { hafdis.walking = 0f; hafdis.transform.localPosition = Floor(HafdisAt); }
            if (herBody != null) herBody.enabled = true;
            StartCoroutine(ShutLater(1.2f));
            yield return new WaitForSeconds(Mathf.Max(1.5f, Line - shown));
            // Rán turns to her, and answers
            ranToHafdis = true;
            Say(ran, "$iov_p3_hall_ran5", 2.2f * RanSize + 0.2f);
            yield return new WaitForSeconds(Line);
            ranToHafdis = false;
            // Hugin: out of a puff of black smoke and feathers high in the hall, down to the hook's chain
            yield return StartCoroutine(HuginComes());
            Say(hugin != null ? hugin.transform : null, "$iov_p3_hall_hugin", 0.8f);
            yield return new WaitForSeconds(Line + 0.5f);
            if (player != null && player == Player.m_localPlayer) RanPrice.See(player, SeenBase);
            Speakers();
            Plugin.Log.LogInfo("Rán's price: the scene in Ægir's hall told");
            playing = false;
        }

        IEnumerator HuginComes()
        {
            Vector3 from = new Vector3(0.6f, plinth + 8.5f, 29.5f), to = Perch + new Vector3(CircleR, 0f, 0f); // (where his round about the chain begins)
            Vector3 world = transform.TransformPoint(from);
            RanPrice.LocalFx("fx_raven_despawn", world);
            RanPrice.LocalFx("vfx_raven_feathers", world);
            RanPrice.LocalFx("sfx_raven_kaw", world);
            Hugin(from, true);
            const float Fly = 3.2f;
            for (float t = 0f; t < Fly && hugin != null; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / Fly);
                // (down in a long glide, a little out to the side and back in)
                Vector3 p = Vector3.Lerp(from, to, k) + new Vector3(Mathf.Sin(k * Mathf.PI) * 1.6f, Mathf.Sin(k * Mathf.PI) * 0.8f, 0f);
                Vector3 step = p - hugin.transform.localPosition;
                hugin.transform.localPosition = p;
                if (step.sqrMagnitude > 0.000001f) hugin.transform.localRotation = Quaternion.Slerp(hugin.transform.localRotation, Quaternion.LookRotation(step.normalized), Time.deltaTime * 6f);
                yield return null;
            }
            if (hugin == null) yield break;
            hugin.transform.localPosition = to;
            perched = true;
            circlingSince = Time.time;
            RanPrice.LocalFx("sfx_raven_kaw", transform.TransformPoint(to));
            yield return new WaitForSeconds(0.8f);
        }
    }
}
