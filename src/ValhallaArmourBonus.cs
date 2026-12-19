using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;

namespace IslandsOfValheim
{
    // The two Valhalla sets' bonuses, only with all four pieces worn (the user's, 2026-12-14; BrokkrGoods):
    // - the Einherjar's: blocks a quarter stronger (the block power, parries too), and once in a quarter of an hour of play a
    //   blow that would kill you leaves you at 1 health and Valhalla's light gives back three tenths of it over three
    //   seconds (they fall each day in the yard and rise again by evening);
    // - the Raven's: quieter, a quarter more damage while sneaking, and once in a quarter of an hour of play, hard pressed (under
    //   a quarter of your health, a monster near), Huginn and Muninn come down at your foes and strike them for six
    //   seconds, and for those six seconds creatures can't see, hear or follow you, wherever you go.
    // The two triggered bonuses don't fire, and don't use their time, in Valhalla or with a boss near (the user's). Their
    // time is play time (as the game's forsaken power: it runs while you play, not while you're away, and sleep doesn't
    // skip it), kept with the player as seconds left; an icon at the top of the screen counts it down.
    // Multiplayer: the triggers are the local player's own (a player's damage and death are handled on their own
    // client); what's seen and who's hidden go to everyone by a routed call, and each client keeps it for the
    // creatures it runs (a creature's mind runs on its owner's client), so it works whoever owns them.
    // Path of Valheiman patches the same methods: only postfixes and prefixes that never skip the game's own.
    static class ArmourBonus
    {
        internal const string EinherjarSet = "IoV_SE_Einherjar", RavenSetName = "IoV_SE_Raven";
        const string RiseRest = "IoV_SE_RiseRest", RavensRest = "IoV_SE_RavensRest";
        const string RiseKey = "IoV_RiseLeft", RavensKey = "IoV_RavensLeft";
        const string BonusRpc = "IoV_ArmourBonus";
        // (every quarter of an hour of play, twice in a game day: the user's, 2026-12-14; it was half an hour)
        const float Every = 900f, RiseHeal = 0.30f, RiseOver = 3f, BlockPower = 1.25f, SneakDamage = 1.25f;
        const float Pressed = 0.25f, FoeNear = 30f, BossNear = 80f;
        static int einherjarHash, ravenHash, riseRestHash, ravensRestHash;

        internal static void Register(StatusEffect einherjar, StatusEffect ravens)
        {
            einherjarHash = einherjar.NameHash();
            ravenHash = ravens.NameHash();
            SE_Stats rise = SeafarerGear.Effect(RiseRest, "iov_se_riserest", false);
            rise.m_ttl = Every;
            rise.m_icon = einherjar.m_icon;
            SE_Stats rest = SeafarerGear.Effect(RavensRest, "iov_se_ravensrest", false);
            rest.m_ttl = Every;
            rest.m_icon = ravens.m_icon;
            riseRestHash = rise.NameHash();
            ravensRestHash = rest.NameHash();
        }

        static bool Has(Character c, int hash)
        {
            SEMan se = c != null ? c.GetSEMan() : null;
            return se != null && hash != 0 && se.HaveStatusEffect(hash);
        }

        // ---- the time left, seconds of play ----

        static float Left(Player p, string key)
        {
            string v;
            float left;
            return p.m_customData.TryGetValue(key, out v) && float.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out left) ? left : 0f;
        }

        static void SetLeft(Player p, string key, float left)
        {
            if (left <= 0f) p.m_customData.Remove(key);
            else p.m_customData[key] = left.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
        }

        static void Showing(Player p, int hash, float left)
        {
            SEMan se = p.GetSEMan();
            if (se == null || hash == 0) return;
            StatusEffect shown = se.GetStatusEffect(hash);
            if (left <= 0f) { if (shown != null) se.RemoveStatusEffect(hash, true); return; }
            if (shown == null) shown = se.AddStatusEffect(hash, true, 0, 0f, (short)0);
            if (shown != null) { shown.m_ttl = left; shown.ResetTime(); }
        }

        // (development: iov_gifts ready)
        internal static void Ready(Player p)
        {
            if (p == null) return;
            SetLeft(p, RiseKey, 0f);
            SetLeft(p, RavensKey, 0f);
            Showing(p, riseRestHash, 0f);
            Showing(p, ravensRestHash, 0f);
        }

        // Not in Valhalla (its ring's bouts and battle have their own rules), nor with a boss near, the game's or ours
        // (the user's, 2026-12-14: ours are bosses too, m_boss).
        static bool Held(Player p)
        {
            if (ValhallaSky.Here || ValhallaDuel.Active) return true; // (the ring's own rule, twice over: Fable's armour audit)
            foreach (Character c in Character.GetAllCharacters())
                if (c != null && c.IsBoss() && !c.IsDead() && Vector3.Distance(c.transform.position, p.transform.position) < BossNear) return true;
            return false;
        }

        // ---- the local player, each frame: the time left run down, its icons, the Raven's trigger ----

        static float tick, ravensLook;

        [HarmonyPatch(typeof(Player), "Update")]
        static class Tick
        {
            static void Postfix(Player __instance)
            {
                if (__instance != Player.m_localPlayer || ZNet.instance == null) return;
                tick += Time.deltaTime;
                if (tick >= 1f)
                {
                    foreach (string key in new[] { RiseKey, RavensKey })
                    {
                        float left = Left(__instance, key);
                        if (left > 0f) SetLeft(__instance, key, left - tick);
                    }
                    tick = 0f;
                    Showing(__instance, riseRestHash, Left(__instance, RiseKey));
                    Showing(__instance, ravensRestHash, Left(__instance, RavensKey));
                }
                if (Time.time >= ravensLook) { ravensLook = Time.time + 0.25f; Ravens(__instance); }
            }
        }

        // ---- the Einherjar's: rise again ----

        // (before the death is found: in the character's fixed update, after the blow; a prefix that never skips the
        // game's own, so the ring's rule and Path of Valheiman's still run, in Valhalla it doesn't fire at all)
        [HarmonyPatch(typeof(Character), "CheckDeath")]
        static class Rise
        {
            // (last of all: another mod's own rule that spares the player, Path of Valheiman's Mirror, goes first, and
            // this fires only if the player is still dying after it; Fable's armour audit)
            [HarmonyPriority(Priority.Last)]
            static void Prefix(Character __instance)
            {
                Player p = __instance as Player;
                if (p == null || p != Player.m_localPlayer || p.IsDead() || p.GetHealth() > 0f) return;
                if (!Has(p, einherjarHash) || p.InGodMode() || Left(p, RiseKey) > 0f || Held(p)) return;
                p.SetHealth(1f);
                graceUntil = Time.time + Grace;
                SetLeft(p, RiseKey, Every);
                Showing(p, riseRestHash, Every);
                p.Message(MessageHud.MessageType.Center, "$iov_rise_msg");
                Send(1, p.transform.position, null);
                Plugin.Instance.StartCoroutine(Heal(p));
                Plugin.Debug("Einherjar: " + p.GetPlayerName() + " rises again");
            }
        }

        // A moment's grace as you rise, so a poison or fire tick or a second blow doesn't end you at once (Fable's armour
        // audit): blows on you count for nothing for 1.5 s.
        const float Grace = 1.5f;
        static float graceUntil;

        [HarmonyPatch(typeof(Character), "RPC_Damage")]
        static class GracePatch
        {
            static void Prefix(Character __instance, HitData hit)
            {
                if (hit == null || Time.time >= graceUntil || __instance != Player.m_localPlayer) return;
                hit.ApplyModifier(0f);
            }
        }

        static IEnumerator Heal(Player p)
        {
            const int steps = 12;
            float each = p.GetMaxHealth() * RiseHeal / steps;
            for (int i = 0; i < steps; i++)
            {
                yield return new WaitForSeconds(RiseOver / steps);
                if (p == null || p.IsDead()) yield break;
                p.Heal(each, i == steps - 1);
            }
        }

        // ---- the Einherjar's: blocks a quarter stronger (the blocker's block power as the block is worked out, so the
        // parry's bonus multiplies it too; a plain factor, so a later rule for the bosses can sit on top) ----

        static bool blocking;

        [HarmonyPatch(typeof(Humanoid), "BlockAttack")]
        static class Block
        {
            static void Prefix(Humanoid __instance) { blocking = __instance is Player && Has(__instance, einherjarHash); }
            static void Finalizer() { blocking = false; }
        }

        [HarmonyPatch(typeof(ItemDrop.ItemData), "GetBlockPower", new[] { typeof(float) })]
        static class Power
        {
            static void Postfix(ref float __result) { if (blocking) __result *= BlockPower; }
        }

        // ---- the Raven's: a quarter more damage while sneaking (on top of the game's own sneak attack on a foe who
        // hasn't seen you) ----

        // (sneaking: the player's own sneak toggle, which holds through a swing or a draw; the crouching animation
        // the game reports ends as an attack starts, and the bonus almost never applied: Fable's armour audit)
        static readonly System.Reflection.FieldInfo crouchToggled = AccessTools.Field(typeof(Player), "m_crouchToggled");

        static bool Sneaking(Player p) { return p != null && crouchToggled != null && (bool)crouchToggled.GetValue(p); }

        internal class RavenSet : SE_Stats
        {
            public override void ModifyAttack(Skills.SkillType skill, ref HitData hitData)
            {
                base.ModifyAttack(skill, ref hitData);
                if (Sneaking(m_character as Player)) hitData.m_damage.Modify(SneakDamage);
            }

            // quieter only while sneaking (the user's: "gizlice yürürken")
            public override void ModifyNoise(float baseNoise, ref float noise)
            {
                if (Sneaking(m_character as Player)) base.ModifyNoise(baseNoise, ref noise);
            }
        }

        // ---- the Raven's: Huginn and Muninn ----

        static void Ravens(Player p)
        {
            if (p.IsDead() || p.GetHealth() <= 0f || p.GetHealth() > p.GetMaxHealth() * Pressed) return;
            if (!Has(p, ravenHash) || Left(p, RavensKey) > 0f) return;
            // (only a monster near counts: a deer or a hare is the player's "enemy" too by faction, and the ravens and
            // their quarter of an hour mustn't go on it; Fable's review)
            List<Character> near = new List<Character>();
            foreach (Character c in Character.GetAllCharacters())
                if (c != null && c != p && !c.IsDead() && c.GetComponent<MonsterAI>() != null && BaseAI.IsEnemy(p, c) &&
                    Vector3.Distance(c.transform.position, p.transform.position) < FoeNear) near.Add(c);
            if (near.Count == 0 || Held(p)) return;
            SetLeft(p, RavensKey, Every);
            Showing(p, ravensRestHash, Every);
            // (one raven at each of the two nearest foes, both at the one if there's only one)
            near.Sort((a, b) => Vector3.Distance(a.transform.position, p.transform.position).CompareTo(Vector3.Distance(b.transform.position, p.transform.position)));
            List<Character> at = new List<Character>();
            for (int i = 0; i < 2 && near.Count > 0; i++) at.Add(near[Mathf.Min(i, near.Count - 1)]);
            p.Message(MessageHud.MessageType.Center, "$iov_ravens_msg");
            Send(2, p.transform.position, at);
            // the blows are the player's own, struck from here (a blow on a creature another client runs goes to it)
            for (int i = 0; i < at.Count; i++) Plugin.Instance.StartCoroutine(Strikes(p, at[i], RavenFlight.Delay(i)));
            Plugin.Debug("Raven: Huginn and Muninn come for " + p.GetPlayerName() + " (" + near.Count + " foes near)");
        }

        // Each raven strikes its foe three times in six seconds (the user's, 2026-12-14: they came and went in
        // a second and struck nobody): a buffet, and Odin's own blow, past any armour or resistance (the plain damage no
        // creature resists; a beak's pierce barely scratched a draugr, the user's): an eighth of the foe's health, never
        // less than 120, so it counts in any land. Each raven's last blow staggers its foe (the plain damage itself never
        // does; only that one, as a staggered foe takes double: Fable's review).
        const float RavenBlow = 120f, RavenShare = 0.125f, RavenPush = 30f;

        static IEnumerator Strikes(Player p, Character foe, float delay)
        {
            float start = Time.time;
            for (int k = 0; k < RavenFlight.Strikes; k++)
            {
                float when = start + delay + RavenFlight.StrikeAt(k);
                while (Time.time < when) yield return null;
                if (p == null || foe == null || foe.IsDead() || Vector3.Distance(foe.transform.position, p.transform.position) > FoeNear * 2f) yield break;
                HitData hit = new HitData();
                hit.m_damage.m_damage = Mathf.Max(RavenBlow, foe.GetMaxHealth() * RavenShare);
                hit.m_point = foe.GetCenterPoint();
                hit.m_dir = (foe.transform.position - p.transform.position).normalized;
                hit.m_pushForce = RavenPush;
                hit.m_hitType = HitData.HitType.PlayerHit;
                // (no attacker: a creature hit turns on its attacker and learns where they stand, MonsterAI.OnDamaged,
                // and the ravens' blows mustn't point it back at the player the ravens are hiding)
                foe.Damage(hit);
                if (k == RavenFlight.Strikes - 1 && !foe.IsDead()) foe.Stagger(hit.m_dir);
            }
        }

        // ---- what's seen, and who the ravens hide, for everyone ----

        static void Send(int kind, Vector3 at, List<Character> foes)
        {
            Player me = Player.m_localPlayer;
            ZNetView mine = me != null ? me.GetComponent<ZNetView>() : null;
            ZPackage pkg = new ZPackage();
            pkg.Write(kind);
            pkg.Write(at);
            pkg.Write(mine != null && mine.IsValid() ? mine.GetZDO().m_uid : ZDOID.None);
            pkg.Write(foes != null ? foes.Count : 0);
            if (foes != null)
                foreach (Character f in foes)
                {
                    ZNetView nview = f.GetComponent<ZNetView>();
                    pkg.Write(f.GetCenterPoint());
                    pkg.Write(nview != null && nview.IsValid() ? nview.GetZDO().m_uid : ZDOID.None);
                }
            if (ZRoutedRpc.instance == null) { pkg.SetPos(0); Read(pkg); return; }
            ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, BonusRpc, pkg);
        }

        static void Read(ZPackage pkg)
        {
            int kind = pkg.ReadInt();
            Vector3 at = pkg.ReadVector3();
            ZDOID player = pkg.ReadZDOID();
            int n = pkg.ReadInt();
            List<Vector3> foes = new List<Vector3>();
            List<Character> who = new List<Character>();
            for (int i = 0; i < n && i < 4; i++)
            {
                foes.Add(pkg.ReadVector3());
                ZDOID id = pkg.ReadZDOID();
                GameObject go = id != ZDOID.None && ZNetScene.instance != null ? ZNetScene.instance.FindInstance(id) : null;
                who.Add(go != null ? go.GetComponent<Character>() : null);
            }
            Got(kind, at, player, foes, who);
        }

        [HarmonyPatch(typeof(Game), "Start")]
        static class RpcPatch
        {
            static void Postfix()
            {
                hidden.Clear();
                ZRoutedRpc.instance.Register<ZPackage>(BonusRpc, (sender, pkg) => Read(pkg));
            }
        }

        // (only drawn where someone can see it: not by every client on the server, wherever it is)
        static bool Far(Vector3 at)
        {
            Player me = Player.m_localPlayer;
            return me == null || Vector3.Distance(me.transform.position, at) > 100f;
        }

        static bool CanDraw { get { return SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null; } }

        static void Got(int kind, Vector3 at, ZDOID player, List<Vector3> foes, List<Character> who)
        {
            if (kind == 1)
            {
                if (CanDraw && !Far(at)) LightBeam.Over(at, 2.6f, 1.3f, 0.5f, 1.4f, true);
                return;
            }
            if (kind != 2) return;
            if (player != ZDOID.None) { hidden[player] = Time.time + Lost; Hook(); }
            if (!CanDraw || Far(at)) return;
            // (each client's own, not networked: one caw for everyone, not one from every client)
            RanPrice.LocalFx("sfx_raven_kaw", at + Vector3.up * 2f);
            Vector3 from = at + Vector3.up * 9f;
            for (int i = 0; i < 2; i++)
            {
                int j = foes != null && foes.Count > 0 ? Mathf.Min(i, foes.Count - 1) : -1;
                Vector3 to = j >= 0 ? foes[j] : at + Quaternion.Euler(0f, i * 180f, 0f) * Vector3.forward * 4f + Vector3.up;
                Character foe = j >= 0 && who != null && j < who.Count ? who[j] : null;
                RavenFlight.Make(from + Quaternion.Euler(0f, i * 180f + 30f, 0f) * Vector3.forward * 5f, to, foe, RavenFlight.Delay(i), i);
            }
        }

        // ---- while the ravens strike, their player is lost to creatures wherever they go: unseen, unheard, let go of
        // (the user's, 2026-12-14: no cloud, the six seconds of the ravens' strikes; not to bosses, nor to Valhalla's
        // einherjar). Kept on every client by the player's id, so it holds for the creatures whichever client runs them.

        const float Lost = 6.5f; // (the last blow at 5.85 s, a little room past it)
        static readonly Dictionary<ZDOID, float> hidden = new Dictionary<ZDOID, float>();
        static readonly List<ZDOID> over = new List<ZDOID>();

        // The hooks on the creatures' senses only while someone is hidden (2.4.2): left in for good, they kept the
        // game's senses from another mod's faster version (Valheim AVX's ai-sense, a player's benchmark of 2026-12-19),
        // where they do nothing but in the six seconds of the ravens. Put in when a player is hidden (on every client,
        // by the routed call), taken out once no one is.
        static Harmony senses;
#if IOV_DEV
        static int calls, lost, saw; // (development only: the 2.4.2 check that the hooks work while in)
#endif
        static bool hooked;

        static void Hook()
        {
            if (hooked) return;
            System.Diagnostics.Stopwatch took = System.Diagnostics.Stopwatch.StartNew();
            if (senses == null) senses = new Harmony(Plugin.Guid + ".RavenHidden");
            // (each on its own, as the mod's other patches: one another mod gets in the way of leaves the rest working,
            // Fable's review of 2.4.2)
            int put = 0;
            put += Put(AccessTools.Method(typeof(BaseAI), "CanSenseTarget", new[] { typeof(Transform), typeof(Vector3), typeof(float), typeof(float), typeof(float), typeof(bool), typeof(bool), typeof(Character), typeof(bool), typeof(bool) }), typeof(LostSense), "Postfix", false);
            put += Put(AccessTools.Method(typeof(BaseAI), "CanSeeTarget", new[] { typeof(Transform), typeof(Vector3), typeof(float), typeof(float), typeof(bool), typeof(bool), typeof(Character) }), typeof(LostSight), "Postfix", false);
            put += Put(AccessTools.Method(typeof(BaseAI), "CanHearTarget", new[] { typeof(Transform), typeof(float), typeof(Character) }), typeof(LostHearing), "Postfix", false);
            put += Put(AccessTools.Method(typeof(BaseAI), "FindEnemy"), typeof(LostHunt), "Postfix", false);
            put += Put(AccessTools.Method(typeof(MonsterAI), "UpdateAI"), typeof(LetGo), "Prefix", true);
            if (put == 0) return; // (none went in: tried again the next time someone is hidden)
            hooked = true;
            Plugin.Debug("The ravens' hiding: the creatures' senses hooked (" + put + " of 5, in " + took.Elapsed.TotalMilliseconds.ToString("F1") + " ms)");
            try { Plugin.Instance.StartCoroutine(UnhookWhenNoneHidden()); }
            catch (System.Exception e) { Plugin.Log.LogWarning("The ravens' hiding: " + e.Message); Unhook(); }
        }

        static int Put(System.Reflection.MethodInfo original, System.Type patch, string name, bool prefix)
        {
            try
            {
                if (original == null) throw new System.MissingMethodException(patch.Name);
                HarmonyMethod m = new HarmonyMethod(patch, name);
                if (prefix) senses.Patch(original, prefix: m); else senses.Patch(original, postfix: m);
                return 1;
            }
            catch (System.Exception e)
            {
                Plugin.Log.LogWarning("The ravens' hiding couldn't hook " + (original != null ? original.Name : patch.Name) + " (another mod in the way?): " + (e.InnerException ?? e).Message);
                return 0;
            }
        }

        static void Unhook()
        {
            System.Diagnostics.Stopwatch took = System.Diagnostics.Stopwatch.StartNew();
            try { if (senses != null) senses.UnpatchSelf(); }
            catch (System.Exception e) { Plugin.Log.LogWarning("The ravens' hiding couldn't let the creatures' senses go: " + e.Message); }
            finally { hooked = false; }
            Plugin.Debug("The ravens' hiding: no one hidden, the creatures' senses let go (in " + took.Elapsed.TotalMilliseconds.ToString("F1") + " ms)"
#if IOV_DEV
                + " (while hooked: " + calls + " senses asked, " + saw + " sensed the player or another, " + lost + " of those told no)"
#endif
                );
#if IOV_DEV
            calls = lost = saw = 0;
#endif
        }

        static IEnumerator UnhookWhenNoneHidden()
        {
            do yield return new WaitForSeconds(1f); while (Any());
            Unhook();
        }
        static bool Any()
        {
            if (hidden.Count == 0) return false;
            over.Clear();
            foreach (KeyValuePair<ZDOID, float> h in hidden) if (h.Value < Time.time) over.Add(h.Key);
            foreach (ZDOID id in over) hidden.Remove(id);
            return hidden.Count > 0;
        }

        static bool Hidden(Character target)
        {
            Player p = target as Player;
            if (p == null) return false;
            ZNetView nview = p.GetComponent<ZNetView>();
            float until;
            return nview != null && nview.IsValid() && hidden.TryGetValue(nview.GetZDO().m_uid, out until) && until >= Time.time;
        }

        static bool Immune(Transform me)
        {
            Character c = me != null ? me.GetComponent<Character>() : null;
            return c == null || c.IsBoss() || c.GetComponent<EinherjarFighter>() != null || c.IsPlayer();
        }
        static class LostSense
        {
            static void Postfix(Transform me, Character target, ref bool __result)
            {
#if IOV_DEV
                calls++;
                if (__result) saw++;
                if (__result && Any() && Hidden(target) && !Immune(me)) lost++;
#endif
                if (__result && Any() && Hidden(target) && !Immune(me)) __result = false;
            }
        }
        static class LostSight
        {
            static void Postfix(Transform me, Character target, ref bool __result)
            {
#if IOV_DEV
                calls++;
                if (__result) saw++;
                if (__result && Any() && Hidden(target) && !Immune(me)) lost++;
#endif
                if (__result && Any() && Hidden(target) && !Immune(me)) __result = false;
            }
        }
        static class LostHearing
        {
            static void Postfix(Transform me, Character target, ref bool __result)
            {
#if IOV_DEV
                calls++;
                if (__result) saw++;
                if (__result && Any() && Hidden(target) && !Immune(me)) lost++;
#endif
                if (__result && Any() && Hidden(target) && !Immune(me)) __result = false;
            }
        }

        // a creature that hunts the player (a raid's) finds the nearest one without sensing them: not a hidden one
        // (Fable's follow-up review)
        static class LostHunt
        {
            static void Postfix(BaseAI __instance, ref Character __result)
            {
                if (__result != null && Any() && Hidden(__result) && !Immune(__instance.transform)) __result = null;
            }
        }

        static readonly System.Reflection.FieldInfo targetOf = AccessTools.Field(typeof(MonsterAI), "m_targetCreature"); // (the old compiler has no ref returns: no FieldRef)

        // and a creature already after them lets them go (it may find them again once the ravens are gone)
        static class LetGo
        {
            static void Prefix(MonsterAI __instance)
            {
                if (!Any() || targetOf == null) return;
                Character target = targetOf.GetValue(__instance) as Character;
                if (target == null || !Hidden(target) || Immune(__instance.transform)) return;
                targetOf.SetValue(__instance, null);
            }
        }
    }

    // One of Odin's ravens: the game's crow's look (only its look: none of its own workings), swooping from the sky at
    // a foe, rising and circling, and diving at it again, three times (following it as it moves), its feathers flying
    // at each strike, then away. Local to each client; the blows themselves are the player's (ArmourBonus.Strikes),
    // on the same times.
    class RavenFlight : MonoBehaviour
    {
        Vector3 from, to, away, last, hover;
        Character foe;
        float start, delay, seed;
        int struck;
        internal const int Strikes = 3;
        // (the three strikes within six seconds, the user's: at 1, 3.2 and 5.4 s, the second raven's 0.45 s later)
        const float In = 1.0f, Gap = 2.2f, Rise = 1.0f, Out = 1.3f;

        // the second raven a moment after the first; a strike at the end of each dive
        internal static float Delay(int i) { return i == 0 ? 0f : 0.45f; }
        internal static float StrikeAt(int k) { return In + k * Gap; }

        Vector3 Target()
        {
            if (foe != null && !foe.IsDead()) to = foe.GetCenterPoint();
            return to;
        }

        internal static void Make(Vector3 from, Vector3 to, Character foe, float delay, int which)
        {
            GameObject crow = PrefabManager.Instance.GetPrefab("Crow");
            if (crow == null) return;
            // (made under a switched-off holder, so none of the crow's own parts wake: then its workings taken off, its
            // look kept)
            GameObject holder = new GameObject("IoV_RavenHolder");
            holder.SetActive(false);
            GameObject bird = Instantiate(crow, holder.transform, false);
            // (several passes: a part another needs can only go after it)
            for (int pass = 0; pass < 4; pass++)
                foreach (MonoBehaviour b in bird.GetComponentsInChildren<MonoBehaviour>(true))
                    try { DestroyImmediate(b); } catch (System.Exception) { }
            foreach (Collider c in bird.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);
            foreach (Rigidbody rb in bird.GetComponentsInChildren<Rigidbody>(true)) DestroyImmediate(rb);
            bird.name = "IoV_Raven";
            bird.transform.SetParent(null, false);
            Destroy(holder);
            bird.transform.position = from;
            bird.transform.localScale = crow.transform.localScale * 1.6f;
            bird.SetActive(true);
            RavenFlight f = bird.AddComponent<RavenFlight>();
            f.from = from;
            f.to = to;
            f.foe = foe;
            f.delay = delay;
            f.seed = which * 180f + Random.Range(0f, 60f);
            f.start = Time.time;
            Destroy(bird, delay + StrikeAt(Strikes - 1) + Out + 0.5f);
        }

        void Update()
        {
            float t = Time.time - start - delay;
            if (t < 0f) return;
            Vector3 was = transform.position;
            // a strike each time a dive ends: the feathers where it lands, then up and round for the next
            while (struck < Strikes && t >= StrikeAt(struck))
            {
                last = Target();
                RanPrice.LocalFx("vfx_raven_feathers", last);
                RanPrice.LocalFx("sfx_raven_flap", last);
                hover = last + Quaternion.Euler(0f, seed + struck * 140f, 0f) * Vector3.forward * 4.5f + Vector3.up * 5f;
                away = last + Quaternion.Euler(0f, seed, 0f) * Vector3.forward * 8f + Vector3.up * 12f;
                struck++;
            }
            if (struck == 0) transform.position = Vector3.Lerp(from, Target(), Mathf.SmoothStep(0f, 1f, t / In));
            else if (struck >= Strikes)
            {
                float s = (t - StrikeAt(Strikes - 1)) / Out;
                transform.position = Vector3.Lerp(last, away, Mathf.Clamp01(s));
                // gone back to the Allfather: a puff of his dark smoke and a scatter of feathers, and the bird is gone
                // (the user's, 2026-12-14)
                if (s >= 1f)
                {
                    RanPrice.LocalFx("vfx_odin_despawn", transform.position);
                    RanPrice.LocalFx("vfx_raven_feathers", transform.position);
                    RanPrice.LocalFx("sfx_raven_kaw", transform.position);
                    Destroy(gameObject);
                    return;
                }
            }
            else
            {
                float s = t - StrikeAt(struck - 1);
                if (s < Rise) transform.position = Vector3.Lerp(last, hover, Mathf.SmoothStep(0f, 1f, s / Rise));
                else transform.position = Vector3.Lerp(hover, Target(), Mathf.SmoothStep(0f, 1f, (s - Rise) / (Gap - Rise)));
            }
            Vector3 way = transform.position - was;
            if (way.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.LookRotation(way);
        }
    }
}
