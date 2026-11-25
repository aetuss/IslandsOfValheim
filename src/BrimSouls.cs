using System.Collections.Generic;
using UnityEngine;

namespace IslandsOfValheim
{
    // Where one of the Brim Folk's spirits is once they've come home (the tale's end, T5): put there by the
    // village's builder (and by the harbour's, for Sævar at his old fire), read by BrimSouls. Its fields are
    // public, so the location's copy keeps them.
    class SoulSpot : MonoBehaviour
    {
        internal const int Sit = 0, Feast = 1, Stand = 2, Work = 3, Walk = 4;
        internal const int Folk = 0, Elder = 1, Saevar = 2;

        public int kind, who, index;
        public float along;          // Sit, Feast: along the seat (the spot's parent)
        public string holds = "";    // in the right hand
        public string chest = "";    // dressed otherwise than the folk's vest (the smith's leather)
        public bool talks;
        public string[] lines;       // what this one says, by turns (else the folk's own, at random)
        public float every;          // Work: a swing each so many seconds, four in a row, then a breath
        public Vector3[] route;      // Walk: in BrimSouls' space, there and back (or round, loop)
        public bool loop;
        public float speed = 1f, rest = 4f;
        // Rán's price: there only once the Heart is given back (the mourner's brother, home); what they say as it was
        // chosen (choice: their lines, given and kept, put first, each replacing the line of theirs at `replaces`)
        public bool onlyGiven;
        public string gave = "", kept = "";
        public int replaces = -1;
        // The Heart given, the mourner and the brother by the memorial; spoken to, they go to their kept places at the
        // hall's table (the user's, 2026-11-25). The mourner's route holds the way there, as far as the hall's door.
        internal const int Mourner = 1, Brother = 2, MournerSeat = 3, BrotherSeat = 4;
        public int home;
    }

    // The Brim Folk at home: once the tale is done (the world's key ValhallaPeople.DoneKey), on each client while
    // its player is near, their spirits, pale as at their feast in Valhalla, where SoulSpots put them: in the
    // rebuilt village (the hall's benches and high seat, at their trades, on the square, the pier, the lighthouse,
    // the field, by the memorial, walking its lanes), and Sævar by his old fire at the harbour. Nothing of them
    // is saved or sent; every client makes the same, and those who walk go by the world's clock.
    class BrimSouls : MonoBehaviour
    {
        public bool village; // the Brim village's (only once it stands again), or the harbour's
        internal static int devHome = -1; // (development) 1 home, 0 not, -1 as the world is
        internal const string ArrivedKey = "iovsoulshome"; // (the player's own: told they've come home)

        const float Near = 90f, Far = 110f;

        readonly List<GameObject> made = new List<GameObject>();
        readonly List<SpiritHuman> everyone = new List<SpiritHuman>();
        readonly List<Doing> doings = new List<Doing>();
        readonly List<Walker> walkers = new List<Walker>();
        bool here;
        static int terrain;

        class Doing { internal SpiritHuman who; internal int kind; internal float every, offset; internal long last = long.MinValue; }

        class Walker
        {
            internal SpiritHuman who;
            internal Vector3[] points;
            internal float[] lengths;
            internal float speed, rest, cycle;
            internal bool loop;
            internal double clock;
            internal Quaternion facing;
        }

        static bool Home { get { return devHome >= 0 ? devHome == 1 : Story.Key(ValhallaPeople.DoneKey); } }

        void OnEnable() { InvokeRepeating("Check", Random.Range(0.3f, 1.2f), 2f); }

        void OnDisable() { CancelInvoke("Check"); Clear(); }

        void Check()
        {
            Player player = Player.m_localPlayer;
            bool want = player != null && Home && (!village || SpiritsIslet.Stage >= 2);
            float d = player != null ? Utils.DistanceXZ(player.transform.position, transform.position) : float.MaxValue;
            if (!here && want && d < Near) Make(player);
            else if (here && (!want || d > Far)) Clear();
            else if (here && !goingHome && (Choice != madeFor || AtTable != madeAtTable)) Clear(); // (Rán's price chosen meanwhile: made again as it leaves them)
        }

        static int Choice { get { return RanPrice.Gave ? 1 : RanPrice.Kept ? 2 : 0; } }
        int madeFor;

        // The Heart given back, the village's folk are whole again, in their own living bodies (the user's,
        // 2026-11-25); else pale, as at their feast in Valhalla.
        int Ghost { get { return village && RanPrice.Gave ? SpiritHuman.Solid : SpiritHuman.GhostSoft; } }

        // The memorial's two gone to the hall's table (the world's), and where each is made now.
        static bool AtTable { get { return RanPrice.Gave && Story.Key(RanPrice.TableKey); } }
        bool madeAtTable;
        SpiritHuman mourner, brother, rising;
        SoulSpot mournerSpot, brotherSpot;

        static bool Wanted(SoulSpot spot)
        {
            if (spot.onlyGiven && !RanPrice.Gave) return false;
            if (spot.home == SoulSpot.MournerSeat || spot.home == SoulSpot.BrotherSeat) return AtTable;
            if (spot.home == SoulSpot.Mourner || spot.home == SoulSpot.Brother) return !AtTable;
            return true;
        }

        void Make(Player player)
        {
            here = true;
            madeFor = Choice;
            madeAtTable = AtTable;
            mourner = brother = rising = null;
            foreach (SoulSpot spot in transform.parent.GetComponentsInChildren<SoulSpot>(true))
            {
                if (!Wanted(spot)) continue;
                SpiritHuman person = Make(spot);
                if (person == null) continue;
                made.Add(person.gameObject);
                everyone.Add(person);
                if (spot.home == SoulSpot.Mourner) { mourner = person; mournerSpot = spot; }
                if (spot.home == SoulSpot.Brother)
                {
                    brother = person;
                    brotherSpot = spot;
                    // (the first time you come to him: unseen till you're near, then risen out of the sea's spray)
                    if (!RanPrice.Seen(player, RanPrice.RoseBase)) { rising = person; person.Unseen = true; }
                }
            }
            Plugin.Debug((village ? "Brim village: " : "Harbour: ") + made.Count + " of the Brim Folk at home (" + walkers.Count + " walking)");
            // what their homecoming gives you, in the compendium (OdinBlessing; again, if it's been lost)
            if (village && made.Count > 0 && player.HaveSeenTutorial(ArrivedKey)) player.AddKnownText("$iov_brimgifts_page", "$iov_brimgifts_page_text");
            // the first time you come to the village after the tale's end, a word of it
            if (village && made.Count > 0 && !player.HaveSeenTutorial(ArrivedKey))
            {
                player.SetSeenTutorial(ArrivedKey);
                player.Message(MessageHud.MessageType.Center, "$iov_souls_home");
                // and what their homecoming gives you (OdinBlessing): the hearth of your house, Sævar's prices
                player.Message(MessageHud.MessageType.TopLeft, "$iov_hearth_given");
                player.Message(MessageHud.MessageType.TopLeft, "$iov_friend_given");
                player.AddKnownText("$iov_brimgifts_page", "$iov_brimgifts_page_text");
            }
        }

        void Clear() { Clear(true); }

        void Clear(bool stop)
        {
            if (stop) { StopAllCoroutines(); goingHome = false; }
            mourner = brother = rising = null;
            foreach (GameObject go in made) if (go != null) Destroy(go);
            made.Clear();
            everyone.Clear();
            doings.Clear();
            walkers.Clear();
            here = false;
        }

        SpiritHuman Make(SoulSpot spot)
        {
            SpiritHuman.Look look = spot.who == SoulSpot.Saevar ? ValhallaPeople.Saevar() : spot.who == SoulSpot.Elder ? Elder() : ValhallaPeople.BrimFolk(spot.index);
            if (spot.chest.Length > 0) look.Chest = spot.chest;
            int ghost = Ghost;
            SpiritHuman person = null;
            switch (spot.kind)
            {
                case SoulSpot.Sit:
                case SoulSpot.Feast:
                    person = SpiritHuman.SitOn(look, spot.transform.parent, spot.along, ghost, transform, spot.holds);
                    break;
                case SoulSpot.Stand:
                case SoulSpot.Work:
                    person = SpiritHuman.MakeLocal(look, SpiritHuman.Stand, "", ghost, transform, spot.transform.position, spot.transform.rotation, spot.holds);
                    break;
                case SoulSpot.Walk:
                    person = Walk(look, spot);
                    break;
            }
            if (person == null) return null;
            if (spot.kind == SoulSpot.Feast) doings.Add(new Doing { who = person, kind = SoulSpot.Feast, offset = spot.index * 4.3f + 2f });
            if (spot.kind == SoulSpot.Work) doings.Add(new Doing { who = person, kind = SoulSpot.Work, every = Mathf.Max(0.8f, spot.every), offset = spot.index * 1.7f });
            if (spot.talks)
            {
                // a body to point at and talk to (a ghost has none of its own)
                bool seated = spot.kind == SoulSpot.Sit || spot.kind == SoulSpot.Feast;
                CapsuleCollider body = person.gameObject.AddComponent<CapsuleCollider>();
                body.center = seated ? new Vector3(0f, 0.45f, 0.1f) : new Vector3(0f, 0.95f, 0f);
                body.height = seated ? 1.3f : 1.9f;
                body.radius = 0.33f;
                person.gameObject.layer = LayerMask.NameToLayer("character");
                ValhallaSpeaker speaker = person.gameObject.AddComponent<ValhallaSpeaker>();
                speaker.who = spot.who == SoulSpot.Saevar ? (village ? ValhallaSpeaker.SaevarVillage : ValhallaSpeaker.SaevarHarbour)
                    : spot.who == SoulSpot.Elder ? ValhallaSpeaker.BrimElder : ValhallaSpeaker.BrimSoul;
                speaker.height = seated ? 1.7f : 2.2f;
                if (spot.lines != null && spot.lines.Length > 0) speaker.lines = Said(spot);
                if (spot.home == SoulSpot.Mourner || spot.home == SoulSpot.Brother)
                {
                    int which = spot.home;
                    speaker.talked = p => Talked(p, which);
                }
            }
            return person;
        }

        // ---- the memorial's two, come home (the Heart given; the user's, 2026-11-25) ----

        bool goingHome;
        public const string LeaveLine = "$iov_brimsoul_mourner_leave";

        // Spoken to both (by you): the mourner calls the brother, and the two walk to their kept places at the hall's
        // table, for everyone from then on (the world's key; the walk itself is seen here).
        void Talked(Player player, int which)
        {
            if (player == null || !RanPrice.Gave || AtTable || goingHome) return;
            RanPrice.See(player, which == SoulSpot.Mourner ? RanPrice.MournerBase : RanPrice.BrotherBase);
            if (!RanPrice.Seen(player, RanPrice.MournerBase) || !RanPrice.Seen(player, RanPrice.BrotherBase)) return;
            if (mourner == null || brother == null || mournerSpot == null || mournerSpot.route == null || mournerSpot.route.Length < 2) return;
            StartCoroutine(GoingHome());
        }

        System.Collections.IEnumerator GoingHome()
        {
            goingHome = true;
            Story.Set(RanPrice.TableKey);
            madeAtTable = true; // (made again at the end of the walk, not before)
            SpiritHuman m = mourner, b = brother;
            yield return new WaitForSeconds(3.5f); // (what was just said, read first)
            if (m == null || b == null) { goingHome = false; yield break; }
            ValhallaSpeaker says = m.GetComponent<ValhallaSpeaker>();
            if (says != null) says.Say(LeaveLine, 7f);
            foreach (SpiritHuman s in new[] { m, b })
                foreach (Collider c in s.GetComponents<Collider>()) c.enabled = false; // (not to be spoken to on the way)
            yield return new WaitForSeconds(2.5f);
            List<Vector3> mWay, bWay;
            int indoors;
            if (!WayHome(m, b, out mWay, out bWay, out indoors)) { goingHome = false; Clear(false); Player p0 = Player.m_localPlayer; if (p0 != null) Make(p0); yield break; }
            const float Pace = 1.05f, Behind = 1.6f;
            float mLength = Length(mWay), bLength = Length(bWay);
            Quaternion mFace = m.transform.rotation, bFace = b.transform.rotation;
            for (float t = 0f; m != null && b != null; t += Time.deltaTime)
            {
                bool mOn = Step(m, mWay, indoors, t * Pace, ref mFace);
                bool bOn = Step(b, bWay, indoors, Mathf.Max(0f, t - Behind) * Pace, ref bFace);
                m.walking = mOn ? Pace : 0f;
                b.walking = bOn ? Pace : 0f;
                if (!mOn && !bOn) break;
                if (t > (Mathf.Max(mLength, bLength) / Pace) + Behind + 10f) break; // (never for ever)
                yield return null;
            }
            yield return new WaitForSeconds(0.6f);
            goingHome = false;
            Clear(false);
            Player player = Player.m_localPlayer;
            if (player != null) Make(player); // (now at their places)
        }

        // Their ways (in this space): along the mourner's route to the hall's door, in, and to the side of each
        // one's kept place, away from the table.
        bool WayHome(SpiritHuman m, SpiritHuman b, out List<Vector3> mWay, out List<Vector3> bWay, out int indoors)
        {
            mWay = bWay = null;
            indoors = 0;
            SoulSpot mSeat = null, bSeat = null;
            foreach (SoulSpot spot in transform.parent.GetComponentsInChildren<SoulSpot>(true))
            {
                if (spot.home == SoulSpot.MournerSeat) mSeat = spot;
                if (spot.home == SoulSpot.BrotherSeat) bSeat = spot;
            }
            if (mSeat == null || bSeat == null) { Plugin.Log.LogWarning("Brim village: no kept places at the hall's table"); return false; }
            Vector3 mBench = transform.InverseTransformPoint(mSeat.transform.position), bBench = transform.InverseTransformPoint(bSeat.transform.position);
            float middle = (mBench.x + bBench.x) * 0.5f;
            Vector3[] route = mournerSpot.route;
            Vector3 door = route[route.Length - 1], inside = door + new Vector3(0f, 0f, 1.5f); // (its last: the doorway)
            mWay = new List<Vector3> { transform.InverseTransformPoint(m.transform.position) };
            bWay = new List<Vector3> { transform.InverseTransformPoint(b.transform.position) };
            foreach (Vector3 p in route) { mWay.Add(p); bWay.Add(p); }
            indoors = mWay.Count; // (from here on, the hall's floor)
            foreach (KeyValuePair<List<Vector3>, Vector3> one in new[] { new KeyValuePair<List<Vector3>, Vector3>(mWay, mBench), new KeyValuePair<List<Vector3>, Vector3>(bWay, bBench) })
            {
                Vector3 bench = one.Value;
                float x = bench.x + Mathf.Sign(bench.x - middle) * 0.75f, z = bench.z - 0.55f;
                one.Key.Add(Floor(inside));
                one.Key.Add(Floor(new Vector3(x, inside.y, inside.z + 0.6f)));
                one.Key.Add(Floor(new Vector3(x, inside.y, z)));
            }
            return true;
        }

        static float Length(List<Vector3> way)
        {
            float l = 0f;
            for (int i = 1; i < way.Count; i++) l += Vector2.Distance(new Vector2(way[i - 1].x, way[i - 1].z), new Vector2(way[i].x, way[i].z));
            return l;
        }

        // Moved `along` its way (outdoors on the ground under it, indoors on the floor); false once at its end.
        bool Step(SpiritHuman who, List<Vector3> way, int indoors, float along, ref Quaternion face)
        {
            for (int i = 1; i < way.Count; i++)
            {
                Vector3 a = way[i - 1], c = way[i];
                float l = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(c.x, c.z));
                if (along > l) { along -= l; continue; }
                Vector3 p = Vector3.Lerp(a, c, l > 0.001f ? along / l : 1f);
                if (i < indoors) p = Ground(p);
                Vector3 heading = new Vector3(c.x - a.x, 0f, c.z - a.z);
                if (heading.sqrMagnitude > 0.0001f) face = Quaternion.Slerp(face, transform.rotation * Quaternion.LookRotation(heading.normalized), Time.deltaTime * 5f);
                who.transform.SetPositionAndRotation(transform.TransformPoint(p), face);
                return true;
            }
            return false;
        }

        // The floor under a point in the hall (its own boards, not the ground under them).
        Vector3 Floor(Vector3 p)
        {
            int mask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain");
            RaycastHit hit;
            Vector3 from = transform.TransformPoint(new Vector3(p.x, p.y + 1.8f, p.z));
            if (Physics.Raycast(from, -transform.up, out hit, 4f, mask, QueryTriggerInteraction.Ignore))
                p.y = transform.InverseTransformPoint(hit.point).y;
            return p;
        }

        // The brother, the first time you come near him: the memorial's fire flares, the sea's spray bursts up where
        // he stands, and there he is.
        void Rising()
        {
            if (rising == null) return;
            Player player = Player.m_localPlayer;
            if (player == null || Utils.DistanceXZ(player.transform.position, rising.transform.position) > 26f) return;
            Vector3 at = rising.transform.position;
            RanPrice.See(player, RanPrice.RoseBase);
            RanPrice.LocalFx("fx_WaterImpact_Big", at);
            RanPrice.LocalFx("vfx_WaterImpact_VikingShip", at + Vector3.up * 0.3f);
            RanPrice.LocalFx("vfx_ghost_spawn", at + Vector3.up * 1f);
            StartCoroutine(Flare(at + rising.transform.forward * 2.3f + Vector3.up * 1.2f));
            rising.Unseen = false;
            rising = null;
        }

        System.Collections.IEnumerator Flare(Vector3 at)
        {
            GameObject go = new GameObject("IoV_MemorialFlare");
            go.transform.position = at;
            Destroy(go, 2.7f);
            Light light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.45f, 0.75f, 1f);
            light.range = 14f;
            light.shadows = LightShadows.None;
            for (float t = 0f; t < 2.6f; t += Time.deltaTime)
            {
                light.intensity = t < 0.3f ? 7f * t / 0.3f : 7f * (1f - (t - 0.3f) / 2.3f);
                yield return null;
            }
        }

        // A soul's lines as Rán's price was chosen: its word on it first, in place of the line of theirs it replaces.
        static string[] Said(SoulSpot spot)
        {
            string word = RanPrice.Gave ? spot.gave : RanPrice.Kept ? spot.kept : "";
            if (string.IsNullOrEmpty(word)) return spot.lines;
            List<string> lines = new List<string> { word };
            for (int i = 0; i < spot.lines.Length; i++) if (i != spot.replaces) lines.Add(spot.lines[i]);
            return lines.ToArray();
        }

        // The village's elder, on the hall's high seat: grey, in a linen cape over the folk's vest.
        static SpiritHuman.Look Elder()
        {
            return new SpiritHuman.Look
            {
                Hair = "Hair6", Beard = "Beard10", HairColor = new Vector3(0.74f, 0.73f, 0.72f),
                Chest = SeafarerGear.Vest, Legs = SeafarerGear.Trousers, Shoulder = "CapeLinen",
            };
        }

        // ---- walking (by the world's clock, there and back, resting at both ends; or round) ----

        SpiritHuman Walk(SpiritHuman.Look look, SoulSpot spot)
        {
            if (spot.route == null || spot.route.Length < 2) return null;
            List<Vector3> points = new List<Vector3>(spot.route);
            if (!spot.loop) for (int i = spot.route.Length - 2; i > 0; i--) points.Add(spot.route[i]); // and back
            Walker w = new Walker { points = points.ToArray(), speed = Mathf.Max(0.3f, spot.speed), rest = spot.loop ? 0f : spot.rest, loop = spot.loop };
            w.lengths = new float[w.points.Length];
            for (int i = 0; i < w.points.Length; i++)
            {
                Vector3 a = w.points[i], b = w.points[(i + 1) % w.points.Length];
                w.lengths[i] = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
                w.cycle += w.lengths[i] / w.speed + RestAt(w, i);
            }
            if (w.cycle <= 0f) return null;
            w.clock = Now() + spot.index * 37.0;
            Vector3 at;
            Vector3 heading;
            Where(w, out at, out heading);
            w.facing = heading != Vector3.zero ? Quaternion.LookRotation(heading) : Quaternion.identity;
            w.who = SpiritHuman.MakeLocal(look, SpiritHuman.Stand, "", Ghost, transform, transform.TransformPoint(at), transform.rotation * w.facing, spot.holds);
            if (w.who == null) return null;
            w.who.keepMoving = true;
            walkers.Add(w);
            return w.who;
        }

        static double Now() { return ZNet.instance != null ? ZNet.instance.GetTimeSeconds() : Time.time; }

        static float RestAt(Walker w, int i) { return w.loop ? 0f : (i == 0 || i == w.points.Length / 2) ? w.rest : 0f; }

        // Where a walker is at its clock (in this space, on the ground), and which way it heads (zero: resting).
        void Where(Walker w, out Vector3 at, out Vector3 heading)
        {
            float t = (float)(w.clock % w.cycle);
            for (int i = 0; i < w.points.Length; i++)
            {
                Vector3 a = w.points[i], b = w.points[(i + 1) % w.points.Length];
                float rest = RestAt(w, i);
                if (t < rest) { at = Ground(a); heading = Vector3.zero; return; }
                t -= rest;
                float walk = w.lengths[i] / w.speed;
                if (t < walk)
                {
                    at = Ground(Vector3.Lerp(a, b, t / walk));
                    heading = new Vector3(b.x - a.x, 0f, b.z - a.z).normalized;
                    return;
                }
                t -= walk;
            }
            at = Ground(w.points[0]);
            heading = Vector3.zero;
        }

        // The ground under a point of a lane (the islet's own terrain only: never a roof, a bench or a tree).
        Vector3 Ground(Vector3 p)
        {
            if (terrain == 0) terrain = LayerMask.GetMask("terrain");
            RaycastHit hit;
            if (Physics.Raycast(transform.TransformPoint(p + Vector3.up * 6f), -transform.up, out hit, 20f, terrain, QueryTriggerInteraction.Ignore))
                p.y = transform.InverseTransformPoint(hit.point).y;
            return p;
        }

        // ---- every frame ----

        float nextDetail;

        void Update()
        {
            if (made.Count == 0) return;
            Rising();
            double now = Now();
            Perform(now);
            float dt = Time.deltaTime;
            foreach (Walker w in walkers)
            {
                if (w.who == null) continue;
                w.clock += dt;
                Vector3 at, heading;
                Where(w, out at, out heading);
                if (heading != Vector3.zero) w.facing = Quaternion.Slerp(w.facing, Quaternion.LookRotation(heading), dt * 4f);
                w.who.walking = heading != Vector3.zero ? w.speed : 0f;
                w.who.transform.SetPositionAndRotation(transform.TransformPoint(at), transform.rotation * w.facing);
            }
            if (Time.time < nextDetail) return;
            nextDetail = Time.time + 0.25f;
            Camera cam = Utils.GetMainCamera();
            if (cam == null) return;
            Vector3 eye = cam.transform.position;
            foreach (SpiritHuman p in everyone) if (p != null) p.Detail(Vector3.Distance(eye, p.transform.position));
        }

        // A bite now and then at table; at work, four swings in a row and a breath.
        void Perform(double now)
        {
            foreach (Doing d in doings)
            {
                if (d.who == null) continue;
                double t = now + d.offset;
                if (d.kind == SoulSpot.Feast)
                {
                    long slot = (long)(t / 15.0);
                    if (slot == d.last) continue;
                    if (d.last != long.MinValue)
                    {
                        d.who.Eat();
                        if (slot % 23 == 11) d.who.Burp();
                    }
                    d.last = slot;
                }
                else
                {
                    long slot = (long)(t / d.every);
                    if (slot == d.last) continue;
                    int k = (int)(slot % 6);
                    if (k < 4) d.who.Strike(k, null);
                    d.last = slot;
                }
            }
        }
    }
}
