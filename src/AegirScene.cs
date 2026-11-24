using System.Collections;
using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;

namespace IslandsOfValheim
{
    // A bench of the drowned's feast in Ægir's hall (AegirStaveHall marks each; AegirScene seats one on it).
    class FeastBench : MonoBehaviour { }

    // Who is in Ægir's hall, and what's said there (Rán's price, step 4c; the user's pick of the sketch, 2026-11-24):
    // on each client for its own player, nothing of it saved or sent (as the drowned outside).
    //
    // Always there while the choice is still to make: Ægir, old and big, by his ale cauldron; Rán, sea-green and
    // see-through, beside the empty hook; Kólga, as she rose from the sea, on its other side; and the drowned at the
    // feast down both aisles, a bite now and then. The first time a player comes in through the door, it plays:
    // Ægir greets them, Rán tells of her light; Hafdís runs in through the door and offers herself, and Rán turns
    // her down; then Hugin comes out of a puff of black feathers, flies down to the hook's chain and speaks for
    // the Allfather. After that Hafdís stays where she stopped and Hugin circling the chain, till the choice (step 5).
    // The player keeps their own control throughout; the words come over the speaker's head, one after another.
    class AegirScene : MonoBehaviour
    {
        // (the hall's measures, as it was built: AegirStaveHall; public, so the location's copy keeps them)
        public float plinth = 0.85f, hookZ = 40.16f, hookLow = 2.7f, potZ = 34.5f;

        internal const string SeenBase = "iovp3hallscene"; // + the world's id: this player has seen it
        static readonly string[] RanTells = { "$iov_p3_hall_ran1", "$iov_p3_hall_ran2", "$iov_p3_hall_ran3", "$iov_p3_hall_ran4" };
        const float Line = 6.5f;     // (each line's time, as Hermóðr's)
        const float AegirSize = 1.35f, RanSize = 1.12f;
        // Rán deeper and less see-through than her daughter (KolgaColour 0.5/0.86/0.82 at 0.5)
        static readonly Color RanColour = new Color(0.3f, 0.62f, 0.66f, 0.6f);

        // where each stands (the hall floor's space; the door at z 26, the seat at the far end, the cauldron in the
        // nave's middle): Ægir at his cauldron's left as you come in, Rán right of the hook and Kólga left of it,
        // Hafdís before the hook once she's run in (round the cauldron's right, clear of Ægir)
        Vector2 AegirAt { get { return new Vector2(-1.55f, potZ + 0.2f); } }
        Vector2 RanAt { get { return new Vector2(1.55f, hookZ + 0.4f); } }
        Vector2 KolgaAt { get { return new Vector2(-2.3f, hookZ + 1.0f); } }
        Vector2 HafdisAt { get { return new Vector2(0.25f, hookZ - 2.5f); } }
        Vector2[] HafdisRun { get { return new[] { new Vector2(0f, 26.9f), new Vector2(1.35f, potZ - 3f), new Vector2(1.3f, potZ + 1.4f), HafdisAt }; } }
        Vector3 Perch { get { return new Vector3(0f, plinth + hookLow + 1.55f, hookZ - 0.06f); } }

        SpiritHuman aegir, ran, kolga, hafdis;
        GameObject hugin;
        readonly List<SpiritHuman> feast = new List<SpiritHuman>();
        readonly List<long> bites = new List<long>();
        bool made, playing, ranToHafdis, perched; // (perched: Hugin there, circling the chain)
        float circlingSince;
        const float CircleR = 1.1f, CircleSpeed = 0.9f;
        float nextCheck, nextDetail;
        internal static AegirScene Instance;

        void OnEnable() { Instance = this; }

        void OnDisable() { Clear(); if (Instance == this) Instance = null; }

        static bool Due { get { return Kolga.Done && !RanPrice.Chosen; } }

        void Update()
        {
            Player player = Player.m_localPlayer;
            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + 1f;
                bool want = player != null && AegirHallHere.Here && Due;
                if (want && !made) Make(player);
                else if (!want && made) Clear();
                if (made && !playing && player != null && !player.IsTeleporting() && !player.IsDead() && !RanPrice.Seen(player, SeenBase) && Inside(player))
                    StartCoroutine(Play(player));
            }
            if (!made) return;
            Vector3 you = player != null ? transform.InverseTransformPoint(player.transform.position) : Vector3.zero;
            bool near = player != null && new Vector2(you.x, you.z - (hookZ + potZ) * 0.5f).magnitude < 22f;
            // Ægir and Rán turn to you while you're in the hall (Rán to Hafdís while she answers her); Hafdís to Rán
            Face(aegir, near ? you : Ahead(aegir), 1.6f);
            Face(ran, ranToHafdis && hafdis != null ? hafdis.transform.localPosition : near ? you : Ahead(ran), 1.6f);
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
            bool seen = RanPrice.Seen(player, SeenBase);
            // Ægir: a giant, old, white-bearded, in the sea-blue of troll leather and a heavy fur, his cup in his hand;
            // himself, not a shade
            SpiritHuman.Look look = new SpiritHuman.Look
            {
                Model = 0, Hair = "Hair6", Beard = "Beard10", HairColor = new Vector3(0.82f, 0.84f, 0.84f),
                Chest = Own("ArmorTrollLeatherChest", "ArmorLeatherChest"), Legs = Own("ArmorTrollLeatherLegs", "ArmorLeatherLegs"), Shoulder = Own("CapeLox", "CapeTrollHide"),
            };
            aegir = Person(look, AegirAt, 180f, SpiritHuman.Solid, null, Own("Tankard", ""));
            if (aegir != null) aegir.transform.localScale = Vector3.one * AegirSize;
            // Rán: a tall woman of the sea, darker than her daughter, in a long dress and a cloak, her hair loose
            // (her hair in its own dark sea colour: washed pale, 2.1.69's read as bald, like her daughter's)
            ran = Person(new SpiritHuman.Look
            {
                Model = 1, Hair = "Hair28", HairColor = new Vector3(0.16f, 0.36f, 0.34f), GhostHairColour = true, GhostHairPale = 0.2f, GhostHairAlpha = 0.8f,
                Chest = Own("ArmorDress2", "ArmorDress1"), Shoulder = Own("CapeLinen", ""),
            }, RanAt, 180f, SpiritHuman.GhostSoft, RanColour);
            if (ran != null) ran.transform.localScale = Vector3.one * RanSize;
            // Kólga as she rose from the sea beside your ship, looking down the hall
            kolga = Person(RanPrice.KolgaLook(), KolgaAt, 165f, SpiritHuman.GhostSoft, RanPrice.KolgaColour);
            if (seen) { Hafdis(HafdisAt, 1f); Hugin(Perch, false); Speakers(); }
            Feast();
            Plugin.Debug("Ægir's hall: the people in it (" + feast.Count + " at the feast" + (seen ? ", Hafdís and Hugin" : "") + ")");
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

        // Hafdís as she was in the echo of her shore: the shield-maiden's look, her hair in its own pale gold.
        void Hafdis(Vector2 at, float fade)
        {
            SpiritHuman.Look look = new SpiritHuman.Look
            {
                Model = 1, Hair = "Hair20", HairColor = ValhallaDuel.HafdisHair, GhostHairColour = true,
                Chest = "ArmorCarapaceChest", Legs = "ArmorCarapaceLegs", Shoulder = "CapeFeather",
            };
            hafdis = Person(look, at, 0f, SpiritHuman.GhostSoft, null, "SpearElderbark", "ShieldSerpentscale");
            if (hafdis != null) hafdis.Fade(fade);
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

        // Once it's been seen: Ægir and Rán can be spoken to (his welcome; what she asks).
        void Speakers()
        {
            Speaks(aegir, "Ægir", "$iov_p3_hall_aegir", 2.2f * AegirSize, false);
            Speaks(ran, "Rán", "$iov_p3_hall_ran4", 2.2f * RanSize, true);
        }

        static void Speaks(SpiritHuman who, string name, string line, float height, bool body)
        {
            if (who == null || who.GetComponent<ValhallaSpeaker>() != null) return;
            if (body)
            {
                // (a shade has none of its own to point at)
                CapsuleCollider c = who.gameObject.AddComponent<CapsuleCollider>();
                c.center = new Vector3(0f, 0.95f, 0f);
                c.height = 1.9f;
                c.radius = 0.35f;
                who.gameObject.layer = LayerMask.NameToLayer("character");
            }
            ValhallaSpeaker speaker = who.gameObject.AddComponent<ValhallaSpeaker>();
            speaker.who = ValhallaSpeaker.Drowned;
            speaker.lines = new[] { line };
            speaker.title = name;
            speaker.height = height;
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
            StopAllCoroutines();
            playing = false;
            ranToHafdis = false;
            foreach (SpiritHuman s in new[] { aegir, ran, kolga, hafdis }) if (s != null) Destroy(s.gameObject);
            foreach (SpiritHuman s in feast) if (s != null) Destroy(s.gameObject);
            if (hugin != null) Destroy(hugin);
            aegir = ran = kolga = hafdis = null;
            hugin = null;
            perched = false;
            feast.Clear();
            bites.Clear();
            made = false;
        }

        // (development: iov_p3 scene) everything made again, to play from the start the next time you come in
        internal void Again() { Clear(); nextCheck = 0f; }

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

        static void Say(Component who, string line, float seconds, float height)
        {
            if (who != null && Chat.instance != null) Chat.instance.SetNpcText(who.gameObject, Vector3.up * height, 40f, seconds, "", line, false);
        }

        IEnumerator Play(Player player)
        {
            playing = true;
            Plugin.Log.LogInfo("Rán's price: the scene in Ægir's hall begins");
            yield return new WaitForSeconds(1.2f);
            // Ægir greets you; Rán tells of her light
            Say(aegir, "$iov_p3_hall_aegir", Line + 0.4f, 2.2f * AegirSize + 0.3f);
            yield return new WaitForSeconds(Line);
            foreach (string line in RanTells)
            {
                Say(ran, line, Line + 0.4f, 2.2f * RanSize + 0.2f);
                yield return new WaitForSeconds(Line);
            }
            // Hafdís runs in through the door, coming into sight as she comes, and stops before the hook
            Vector2[] run = HafdisRun;
            Hafdis(run[0], 0f);
            Say(hafdis, "$iov_p3_hall_hafdis", Line + 0.4f, 2.4f);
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
                    hafdis.Fade(Mathf.SmoothStep(0f, 1f, shown / 1.2f));
                    yield return null;
                }
            }
            if (hafdis != null) { hafdis.walking = 0f; hafdis.transform.localPosition = Floor(HafdisAt); hafdis.Fade(1f); }
            yield return new WaitForSeconds(Mathf.Max(1.5f, Line - shown));
            // Rán turns to her, and answers
            ranToHafdis = true;
            Say(ran, "$iov_p3_hall_ran5", Line + 0.4f, 2.2f * RanSize + 0.2f);
            yield return new WaitForSeconds(Line);
            ranToHafdis = false;
            // Hugin: out of a puff of black smoke and feathers high in the hall, down onto the hook's chain
            yield return StartCoroutine(HuginComes());
            Say(hugin != null ? hugin.transform : null, "$iov_p3_hall_hugin", Line + 1.4f, 0.8f);
            yield return new WaitForSeconds(Line + 1f);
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
