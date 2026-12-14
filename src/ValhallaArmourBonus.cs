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
    //   a quarter of your health, a foe near), Huginn and Muninn come down at your foes and leave a dark cloud: whoever
    //   is in it can't be seen, heard or followed by a creature from outside it or through it.
    // The two triggered bonuses don't fire, and don't use their time, in Valhalla or with a boss near (the user's). Their
    // time is play time (as the game's forsaken power: it runs while you play, not while you're away, and sleep doesn't
    // skip it), kept with the player as seconds left; an icon at the top of the screen counts it down.
    // Multiplayer: the triggers are the local player's own (a player's damage and death are handled on their own
    // client); what's seen and the cloud go to everyone by a routed call, and each client keeps the cloud for the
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
        const float Pressed = 0.25f, FoeNear = 30f, BossNear = 80f, FogRadius = 5f, FogLasts = 8f;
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

        // Each raven strikes its foe three times while the cloud lasts (the user's, 2026-12-14: they came and went in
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
                // and the ravens' blows mustn't point it back at the player the cloud is hiding)
                foe.Damage(hit);
                if (k == RavenFlight.Strikes - 1 && !foe.IsDead()) foe.Stagger(hit.m_dir);
            }
        }

        // ---- what's seen, and the cloud, for everyone ----

        static void Send(int kind, Vector3 at, List<Character> foes)
        {
            ZPackage pkg = new ZPackage();
            pkg.Write(kind);
            pkg.Write(at);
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
            Got(kind, at, foes, who);
        }

        [HarmonyPatch(typeof(Game), "Start")]
        static class RpcPatch
        {
            static void Postfix()
            {
                fogs.Clear();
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

        static void Got(int kind, Vector3 at, List<Vector3> foes, List<Character> who)
        {
            if (kind == 1)
            {
                if (CanDraw && !Far(at)) LightBeam.Over(at, 2.6f, 1.3f, 0.5f, 1.4f, true);
                return;
            }
            if (kind != 2) return;
            fogs.Add(new Fog { at = at + Vector3.up * 1f, until = Time.time + FogLasts });
            if (!CanDraw || Far(at)) return;
            // (each client's own, not networked: one caw and one puff for everyone, not one from every client)
            RanPrice.LocalFx("sfx_raven_kaw", at + Vector3.up * 2f);
            RanPrice.LocalFx("vfx_odin_despawn", at);
            FogCloud.Make(at, FogRadius, FogLasts);
            Vector3 from = at + Vector3.up * 9f;
            for (int i = 0; i < 2; i++)
            {
                int j = foes != null && foes.Count > 0 ? Mathf.Min(i, foes.Count - 1) : -1;
                Vector3 to = j >= 0 ? foes[j] : at + Quaternion.Euler(0f, i * 180f, 0f) * Vector3.forward * 4f + Vector3.up;
                Character foe = j >= 0 && who != null && j < who.Count ? who[j] : null;
                RavenFlight.Make(from + Quaternion.Euler(0f, i * 180f + 30f, 0f) * Vector3.forward * 5f, to, foe, RavenFlight.Delay(i), i);
            }
        }

        // ---- the cloud: who is in it is lost to creatures (not to bosses, nor to Valhalla's einherjar) ----

        struct Fog { internal Vector3 at; internal float until; }
        static readonly List<Fog> fogs = new List<Fog>();

        static bool Any()
        {
            if (fogs.Count == 0) return false;
            fogs.RemoveAll(f => f.until < Time.time);
            return fogs.Count > 0;
        }

        static bool InFog(Vector3 p)
        {
            foreach (Fog f in fogs) if (f.until >= Time.time && Vector3.Distance(f.at, p) < FogRadius) return true;
            return false;
        }

        // inside a cloud, or seen through one
        static bool Hidden(Vector3 eye, Vector3 target)
        {
            if (InFog(target)) return true;
            foreach (Fog f in fogs)
            {
                if (f.until < Time.time) continue;
                Vector3 d = target - eye;
                float t = Mathf.Clamp01(Vector3.Dot(f.at - eye, d) / Mathf.Max(1e-4f, d.sqrMagnitude));
                if (Vector3.Distance(eye + d * t, f.at) < FogRadius * 0.8f) return true;
            }
            return false;
        }

        static bool Immune(Transform me)
        {
            Character c = me != null ? me.GetComponent<Character>() : null;
            return c == null || c.IsBoss() || c.GetComponent<EinherjarFighter>() != null || c.IsPlayer();
        }

        [HarmonyPatch(typeof(BaseAI), "CanSenseTarget", new[] { typeof(Transform), typeof(Vector3), typeof(float), typeof(float), typeof(float), typeof(bool), typeof(bool), typeof(Character), typeof(bool), typeof(bool) })]
        static class LostSense
        {
            static void Postfix(Transform me, Vector3 eyePoint, Character target, ref bool __result)
            {
                if (__result && target is Player && Any() && Hidden(eyePoint, target.GetCenterPoint()) && !Immune(me)) __result = false;
            }
        }

        [HarmonyPatch(typeof(BaseAI), "CanSeeTarget", new[] { typeof(Transform), typeof(Vector3), typeof(float), typeof(float), typeof(bool), typeof(bool), typeof(Character) })]
        static class LostSight
        {
            static void Postfix(Transform me, Vector3 eyePoint, Character target, ref bool __result)
            {
                if (__result && target is Player && Any() && Hidden(eyePoint, target.GetCenterPoint()) && !Immune(me)) __result = false;
            }
        }

        [HarmonyPatch(typeof(BaseAI), "CanHearTarget", new[] { typeof(Transform), typeof(float), typeof(Character) })]
        static class LostHearing
        {
            static void Postfix(Transform me, Character target, ref bool __result)
            {
                if (__result && target is Player && Any() && InFog(target.GetCenterPoint()) && !Immune(me)) __result = false;
            }
        }

        static readonly System.Reflection.FieldInfo targetOf = AccessTools.Field(typeof(MonsterAI), "m_targetCreature"); // (the old compiler has no ref returns: no FieldRef)

        // and a creature already after someone in the cloud lets them go (it may find them again once they're out)
        [HarmonyPatch(typeof(MonsterAI), "UpdateAI")]
        static class LetGo
        {
            static void Prefix(MonsterAI __instance)
            {
                if (!Any()) return;
                Character target = targetOf != null ? targetOf.GetValue(__instance) as Character : null;
                if (target == null || !(target is Player) || Immune(__instance.transform)) return;
                if (!Hidden(__instance.transform.position + Vector3.up * 1.5f, target.GetCenterPoint())) return;
                targetOf.SetValue(__instance, null);
            }
        }
    }

    // A dark cloud made in code (no game effect lasts so long): soft dark puffs round a place, rising slowly, gone after
    // its time. Local to each client.
    class FogCloud : MonoBehaviour
    {
        static Material material;

        internal static void Make(Vector3 at, float radius, float lasts)
        {
            GameObject go = new GameObject("IoV_RavenFog");
            go.transform.position = at + Vector3.up * 0.8f;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = ps.main;
            main.duration = Mathf.Max(0.5f, lasts - 2.5f);
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(2.4f, 4.2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.11f, 0.11f, 0.13f, 0.45f), new Color(0.20f, 0.20f, 0.23f, 0.32f)); // (lighter: a black void at 0.7, the tour)
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 400;
            main.gravityModifier = -0.02f;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 60f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 50) });
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius * 0.75f;
            ParticleSystem.ColorOverLifetimeModule fade = ps.colorOverLifetime;
            fade.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            fade.color = g;
            ParticleSystem.SizeOverLifetimeModule grow = ps.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.7f, 1f, 1.3f));
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            r.material = Material();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            ps.Play();
            Destroy(go, lasts + 3.5f);
        }

        // a soft round puff, made here (the game's smoke's own material drew hard white squares: its picture sheet and
        // colours are its own), on a shader that takes each puff's colour and its fading
        static Material Material()
        {
            if (material != null) return material;
            const int n = 64;
            Texture2D puff = new Texture2D(n, n, TextureFormat.RGBA32, false);
            Color[] px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * (3f - 2f * a);
                    a *= 0.85f + 0.15f * Mathf.Sin(x * 0.7f) * Mathf.Cos(y * 0.6f);
                    px[y * n + x] = new Color(1f, 1f, 1f, a);
                }
            puff.SetPixels(px);
            puff.wrapMode = TextureWrapMode.Clamp;
            puff.Apply(false, true);
            foreach (string name in new[] { "Sprites/Default", "Legacy Shaders/Particles/Alpha Blended", "Particles/Standard Unlit", "Unlit/Transparent" })
            {
                Shader s = Shader.Find(name);
                if (s == null) continue;
                material = new Material(s);
                material.mainTexture = puff;
                material.renderQueue = 3000;
                break;
            }
            return material;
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
        const float In = 1.1f, Gap = 2.4f, Rise = 1.1f, Out = 1.3f;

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
            else if (struck >= Strikes) transform.position = Vector3.Lerp(last, away, Mathf.Clamp01((t - StrikeAt(Strikes - 1)) / Out));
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
