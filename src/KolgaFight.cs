using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace IslandsOfValheim
{
    // Rán's price, step 3 (the user's, 2026-11-22): Kólga, Rán's daughter, at sea. Once Hermóðr has told what the
    // echoes mean (RanPrice.ToldKey), she comes to whoever next sails the open sea: the Ashlands' bone-mawed serpent
    // in the colours of ice, her poison left out. She bites; every 15 s (12 s from half) her head comes down on the
    // deck where one of you stands, the spot frosting over first; every 15 s a cold wave breaks over the ship (all on it
    // slowed near to a standstill for 3 s, a little hurt); every 25 s the sea rings the ship in foam and holds it for
    // 6 s. No ship near her falls below a fifth of its hull. At a quarter of her health she has done testing you: she
    // says so, sinks away, and where she went down a whirlpool turns, for good, marked on everyone's map (the way to
    // her mother's hall, step 4).
    static class Kolga
    {
        internal const string Prefab = "IoV_Kolga";
        internal const string ColdWave = "IoV_SE_ColdWave";
        internal const string DoneKey = "iovp3kolgadone";   // (the world's: she has drawn back)
        const string PoolPrefix = "iovp3pool";               // + x<x>z<z>: where the whirlpool turns
        // (above Hafgufa's 25000 (12500 at level 2); 7500 till 2.4.2, too little: BossHealth. A level-1 creature's health
        // is its own, a starred one's twice that)
        internal const float Health = 30000f;

        internal static bool Done { get { return Story.Key(DoneKey); } }

        internal static void Register()
        {
            if (PrefabManager.Instance.GetPrefab("BonemawSerpent") == null) { Plugin.Log.LogWarning("No BonemawSerpent: Kólga is left out."); return; }
            GameObject go = PrefabManager.Instance.CreateClonedPrefab(Prefab, "BonemawSerpent");
            Character body = go.GetComponent<Character>();
            if (body != null)
            {
                body.m_name = "$iov_kolga";
                body.m_boss = true;
                body.m_bossEvent = "";
                body.m_health = Health;
                body.m_staggerDamageFactor = 0f; // (arrows from a ship stopped Hafgufa each time)
            }
            // her bite, her ram and her roar; not the poison of the burning sea's serpent (she is ice)
            Humanoid humanoid = go.GetComponent<Humanoid>();
            if (humanoid != null && humanoid.m_defaultItems != null)
            {
                List<GameObject> kept = new List<GameObject>();
                List<string> left = new List<string>();
                foreach (GameObject item in humanoid.m_defaultItems)
                {
                    if (item == null) continue;
                    string n = item.name.ToLowerInvariant();
                    if (n.Contains("breath") || n.Contains("spit") || n.Contains("projectile")) { left.Add(item.name); continue; }
                    kept.Add(item);
                }
                // (and her bite reaching further: from her own reach she never once got to the user on the ship,
                // 2.1.26, as Hafgufa's at first)
                for (int i = 0; i < kept.Count; i++) kept[i] = Further(kept[i]);
                humanoid.m_defaultItems = kept.ToArray();
                // (her bite's motion, for her blow on the deck)
                foreach (GameObject item in kept)
                {
                    ItemDrop drop = item.GetComponent<ItemDrop>();
                    ItemDrop.ItemData.SharedData shared = drop != null ? drop.m_itemData.m_shared : null;
                    if (shared == null || shared.m_attack == null || shared.m_aiAttackRange > 10f || string.IsNullOrEmpty(shared.m_attack.m_attackAnimation)) continue;
                    BiteMotion = shared.m_attack.m_attackAnimation;
                    break;
                }
                Plugin.Debug("Kólga's attacks: " + string.Join(", ", kept.ConvertAll(i => i.name).ToArray()) + "; left out: " + string.Join(", ", left.ToArray()));
            }
            BaseAI ai = go.GetComponent<BaseAI>();
            if (ai != null)
            {
                ai.m_spawnMessage = "";
                ai.m_deathMessage = "";
                RanNet.Field(ai, "m_viewRange", 90f);
            }
            MonsterAI monster = go.GetComponent<MonsterAI>();
            if (monster != null)
            {
                RanNet.Field(monster, "m_alertRange", 90f);
                RanNet.Field(monster, "m_fleeIfHurtWhenTargetCantBeReached", false);
                RanNet.Field(monster, "m_fleeIfNotAlerted", false);
                RanNet.Field(monster, "m_fleeIfLowHealth", 0f);
                RanNet.Field(monster, "m_fleeTimeSinceHurt", 0f);
                RanNet.Field(monster, "m_maxChaseDistance", 0f);
            }
            CharacterDrop drops = go.GetComponent<CharacterDrop>();
            if (drops != null) drops.m_drops.Clear(); // (she doesn't die)
            ZNetView view = go.GetComponent<ZNetView>();
            if (view != null) view.m_persistent = false; // (left behind at sea, she's gone; she comes again)
            // her own body (models/kolga.py, 2026-12-13: no one should know the burning sea's serpent in her); else the old
            // repaint, cold blues
            if (!Models.CreatureBody(go, "kolga"))
            try
            {
                HafgufaLooks.Repaint(go, new HafgufaLooks.Palette
                {
                    who = "Kólga", dark = new Color(0.02f, 0.05f, 0.1f), mid = new Color(0.2f, 0.38f, 0.55f), pale = new Color(0.78f, 0.9f, 0.97f),
                    glow = new Color(0.62f, 0.86f, 1f), gloss = 0.55f,
                });
            }
            catch (System.Exception e) { Plugin.Log.LogWarning("Kólga's colours: " + e); }
            go.AddComponent<KolgaFight>();
            go.AddComponent<KolgaMaiden>(); // (the maiden on her skull, moving; off by itself if her body isn't ours)
            PrefabManager.Instance.AddPrefab(new CustomPrefab(go, false));

            SE_Stats cold = SeafarerGear.Effect(ColdWave, "iov_se_coldwave", false);
            cold.m_ttl = 3f;
            cold.m_speedModifier = -0.85f; // (near to a standstill, the user's)
            GameObject frost = PrefabManager.Instance.GetPrefab("vfx_Frost");
            if (frost != null)
            {
                EffectList.EffectData look = new EffectList.EffectData();
                look.m_prefab = frost;
                look.m_enabled = true;
                look.m_attach = true;
                cold.m_startEffects = new EffectList();
                cold.m_startEffects.m_effectPrefabs = new[] { look };
            }
            coldEffect = cold;
            Plugin.Debug("Kólga made from BonemawSerpent");
        }

        // A bite of hers, cloned, reaching further (her roar, a long reach of its own, now and then only).
        const float Reach = 1.8f;

        static GameObject Further(GameObject item)
        {
            ItemDrop drop = item != null ? item.GetComponent<ItemDrop>() : null;
            if (drop == null) return item;
            string name = "IoV_Kolga_" + item.name;
            GameObject clone = PrefabManager.Instance.GetPrefab(name);
            if (clone != null) return clone;
            clone = PrefabManager.Instance.CreateClonedPrefab(name, item);
            ItemDrop.ItemData.SharedData shared = clone.GetComponent<ItemDrop>().m_itemData.m_shared;
            string before = shared.m_aiAttackRange.ToString("F1") + "/" + (shared.m_attack != null ? shared.m_attack.m_attackRange.ToString("F1") : "-");
            if (shared.m_aiAttackRange > 10f)
            {
                shared.m_aiAttackInterval = Mathf.Max(shared.m_aiAttackInterval, 35f);
                shared.m_aiPrioritized = false;
            }
            else
            {
                shared.m_aiAttackRange *= Reach;
                shared.m_aiAttackRangeMin *= Reach;
                if (shared.m_attack != null)
                {
                    shared.m_attack.m_attackRange *= Reach;
                    shared.m_attack.m_attackHeight *= 1.4f;
                    shared.m_attack.m_attackRayWidth *= Reach;
                }
            }
            ItemManager.Instance.AddItem(new CustomItem(clone, false));
            Plugin.Debug("Kólga's " + item.name + ": reach " + before + " -> " + shared.m_aiAttackRange.ToString("F1") + "/" + (shared.m_attack != null ? shared.m_attack.m_attackRange.ToString("F1") : "-"));
            return clone;
        }

        static SE_Stats coldEffect;
        internal static string BiteMotion;

        // The cold wave's icon: the game's own frost, once its status effects are there.
        internal static void IconCold()
        {
            if (coldEffect == null || coldEffect.m_icon != null || ObjectDB.instance == null) return;
            StatusEffect frost = ObjectDB.instance.GetStatusEffect("Frost".GetStableHashCode());
            if (frost != null) coldEffect.m_icon = frost.m_icon;
        }

        // ---- the whirlpool's place (the world's key) ----

        internal static bool PoolAt(out Vector3 at)
        {
            at = Vector3.zero;
            if (ZoneSystem.instance == null) return false;
            // (2.3.2: should two have been set at once, from two clients, everyone takes the same one, the first
            // in order, whatever order each has them in)
            List<string> keys = new List<string>();
            foreach (string key in ZoneSystem.instance.GetGlobalKeys()) if (key.StartsWith(PoolPrefix)) keys.Add(key);
            keys.Sort(string.CompareOrdinal);
            foreach (string key in keys)
            {
                string rest = key.Substring(PoolPrefix.Length).Trim();
                int z = rest.IndexOf('z');
                float x, zz;
                if (!rest.StartsWith("x") || z < 0) continue;
                if (!float.TryParse(rest.Substring(1, z - 1), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out x)) continue;
                if (!float.TryParse(rest.Substring(z + 1), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out zz)) continue;
                at = new Vector3(x, ZoneSystem.instance.m_waterLevel, zz);
                return true;
            }
            return false;
        }

        internal static void SetPool(Vector3 at)
        {
            Vector3 old;
            if (PoolAt(out old)) return; // (one, the first)
            Story.Set(PoolKey(at));
        }

        static string PoolKey(Vector3 at)
        {
            return PoolPrefix + "x" + Mathf.RoundToInt(at.x).ToString(System.Globalization.CultureInfo.InvariantCulture) + "z" + Mathf.RoundToInt(at.z).ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        // (the server: Ægir's hall can't go where she went down, so the whirlpool is a little way off)
        internal static void MovePool(Vector3 at)
        {
            ClearPool();
            Story.Set(PoolKey(at));
        }

        internal static void ClearPool()
        {
            if (ZoneSystem.instance == null) return;
            foreach (string key in new List<string>(ZoneSystem.instance.GetGlobalKeys()))
                if (key.StartsWith(PoolPrefix)) ZoneSystem.instance.RemoveGlobalKey(key);
        }

        // ---- her coming ----

        static float nextCome;

        // On each client, now and then (RanPrice.Update): once Hermóðr has sent you, she comes to you on the open
        // sea, unless she's about already or has drawn back.
        internal static void Watch(Player player, Ship ship, bool openSea)
        {
            if (!openSea || Done || Time.time < nextCome || ZNetScene.instance == null) return;
            if (!Story.Key(RanPrice.ToldKey) && !devNow) return;
            if (KolgaFight.Near(player.transform.position, 400f) != null) return;
            devNow = false;
            nextCome = Time.time + 90f;
            // (2.3.2: the server says who she comes to. Two players reaching the open sea within the same few
            // seconds both called her before, each on their own client: two Kólgas.)
            if (ZNet.instance != null && ZNet.instance.IsServer()) { if (Claim()) Start(player, ship); return; }
            if (ZRoutedRpc.instance == null) return;
            askingFor = player;
            askingShip = ship;
            askedAt = Time.time;
            ZRoutedRpc.instance.InvokeRoutedRPC(SeaChart.ServerPeer(), ClaimRpc, new ZPackage());
        }

        const string ClaimRpc = "IoV_KolgaClaim", GrantRpc = "IoV_KolgaGrant";
        static float claimedUntil; // (the server's: she's been given to someone this long)
        static Player askingFor;
        static Ship askingShip;
        static float askedAt;

        static bool Claim()
        {
            if (Time.time < claimedUntil) return false;
            claimedUntil = Time.time + 30f; // (long enough for her to come up and be seen by anyone near)
            return true;
        }

        static void Start(Player player, Ship ship)
        {
            if (Plugin.Instance != null) Plugin.Instance.StartCoroutine(Coming(player, ship));
        }

        static void OnClaim(long sender, ZPackage request)
        {
            if (ZNet.instance == null || !ZNet.instance.IsServer() || ZRoutedRpc.instance == null) return;
            ZPackage answer = new ZPackage();
            answer.Write(Claim());
            ZRoutedRpc.instance.InvokeRoutedRPC(sender, GrantRpc, answer);
        }

        static void OnGrant(long sender, ZPackage answer)
        {
            bool yes = answer.ReadBool();
            Player player = askingFor;
            askingFor = null;
            if (!yes || player == null || player != Player.m_localPlayer || Time.time - askedAt > 10f) return;
            Start(player, askingShip);
        }

        [HarmonyPatch(typeof(Game), "Start")]
        static class ClaimRpcPatch
        {
            static void Postfix()
            {
                claimedUntil = 0f;
                askingFor = null;
                ZRoutedRpc.instance.Register<ZPackage>(ClaimRpc, OnClaim);
                ZRoutedRpc.instance.Register<ZPackage>(GrantRpc, OnGrant);
            }
        }

        // The sea churning ahead of the ship a while first, then she comes up out of the deep there (2.1.26 had her
        // just there, the user said, near and at once).
        internal static IEnumerator Coming(Player player, Ship ship)
        {
            if (ZoneSystem.instance == null) yield break;
            float water = ZoneSystem.instance.m_waterLevel;
            Transform from = ship != null ? ship.transform : player.transform;
            Vector3 ahead = from.forward;
            ahead.y = 0f;
            ahead = ahead.sqrMagnitude > 0.01f ? ahead.normalized : Vector3.forward;
            Vector3 at = from.position + ahead * 60f;
            for (int i = 0; i < 5; i++)
            {
                Vector3 p = at + new Vector3(Random.Range(-5f, 5f), 0f, Random.Range(-5f, 5f));
                BossKit.Effect(i % 2 == 0 ? "vfx_WaterImpact_Karve" : "vfx_WaterImpact_VikingShip", new Vector3(p.x, water, p.z));
                yield return new WaitForSeconds(0.6f);
            }
            if (player == null) yield break;
            Come(player, at, ahead);
        }

        internal static bool devNow; // iov_p3 kolga: the next moment on the open sea, sent or not

        // Out of the deep at a place (ahead of the ship), coming up to it.
        static void Come(Player player, Vector3 at, Vector3 ahead)
        {
            GameObject prefab = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(Prefab) : null;
            if (prefab == null || ZoneSystem.instance == null) return;
            if (KolgaFight.Near(at, 400f) != null) return; // (she came up for someone else meanwhile)
            float water = ZoneSystem.instance.m_waterLevel;
            at.y = water - 10f;
            for (int i = 0; i < 3; i++) BossKit.Effect("vfx_WaterImpact_VikingShip", new Vector3(at.x, water, at.z) + ahead * (i * 5f - 5f));
            GameObject go = Object.Instantiate(prefab, at, Quaternion.LookRotation(-ahead));
            Character c = go.GetComponent<Character>();
            if (c != null) c.SetLevel(1);
            BaseAI ai = go.GetComponent<BaseAI>();
            if (ai != null) ai.Alert();
            MonsterAI mind = go.GetComponent<MonsterAI>();
            if (mind != null) RanNet.Field(mind, "m_targetCreature", player);
            Plugin.Log.LogInfo("Rán's price: Kólga comes, at " + at.ToString("F0"));
        }

        // ---- no ship is lost to her ----

        // Near her, a ship's hull never falls below a fifth: she can break it, not sink it (as at Rán's net).
        [HarmonyPatch(typeof(WearNTear), "ApplyDamage")]
        static class KeepAfloatPatch
        {
            static void Prefix(WearNTear __instance, ref float damage)
            {
                if (damage <= 0f || __instance.GetComponent<Ship>() == null || KolgaFight.Near(__instance.transform.position, 120f) == null) return;
                ZNetView view = __instance.GetComponent<ZNetView>();
                if (view == null || !view.IsValid()) return;
                float health = view.GetZDO().GetFloat(ZDOVars.s_health, __instance.m_health);
                float most = Mathf.Max(0f, health - __instance.m_health * 0.2f);
                if (damage > most) damage = most;
            }
        }

        // Nothing pushes her back (a serpent's light body: each arrow stopped it), and while she goes she can't be
        // hurt.
        [HarmonyPatch(typeof(Character), "ApplyPushback", new[] { typeof(Vector3), typeof(float) })]
        static class NoPushbackPatch
        {
            static bool Prefix(Character __instance) { return __instance == null || __instance.GetComponent<KolgaFight>() == null; }
        }

        [HarmonyPatch(typeof(Character), "Damage")]
        static class GoingPatch
        {
            static bool Prefix(Character __instance, HitData hit)
            {
                KolgaFight k = __instance != null ? __instance.GetComponent<KolgaFight>() : null;
                if (k != null && k.Going) return false;
                // (nor does she hurt anyone once she has drawn back)
                Character from = hit != null ? hit.GetAttacker() : null;
                KolgaFight attacker = from != null ? from.GetComponent<KolgaFight>() : null;
                return attacker == null || !attacker.Going;
            }
        }

        // She never dies: at the last she draws back all the same.
        [HarmonyPatch(typeof(Character), "CheckDeath")]
        static class NoDeathPatch
        {
            static bool Prefix(Character __instance)
            {
                if (__instance.IsDead() || __instance.GetHealth() > 0f) return true;
                KolgaFight k = __instance.GetComponent<KolgaFight>();
                if (k == null) return true;
                __instance.SetHealth(1f);
                k.DrawBack();
                return false;
            }
        }
    }

    // Kólga's fight (BossFight: stages by health, in her ZDO). Stage 1 at half: her taunt. Stage 2 at a quarter:
    // she draws back.
    class KolgaFight : BossFight
    {
        static readonly float[] stages = { 0.5f, 0.25f };
        protected override string StageKey { get { return "IoV_KolgaStage"; } }
        protected override float[] Thresholds { get { return stages; } }
        protected override float StageGap { get { return 3f; } }

        const string WaveKey = "IoV_KolgaWave", WaveAtKey = "IoV_KolgaWaveAt", HoldKey = "IoV_KolgaHold", HoldAtKey = "IoV_KolgaHoldAt", GoingKey = "IoV_KolgaGoing";
        const float WaveEvery = 15f, RingEvery = 25f, HoldFor = 6f, OnShip = 14f;
        // her blow on the deck (2.1.32, the user's: her bites went for the ship, never the one on it): a spot by
        // someone on board frosts over, and 1.6 s on her head comes down on it; out of the way in time, you're
        // spared
        const string StrikeKey = "IoV_KolgaStrike", StrikeAtKey = "IoV_KolgaStrikeAt";
        const float StrikeEvery = 15f, StrikeEveryFierce = 12f, StrikeWarn = 1.6f, StrikeReach = 3f, StrikeFrom = 35f;
        // (2.1.32's 40 + 20 came to some 6 through the user's 144 armour: the game takes a blow under twice your armour
        // down by its square, dmg²/(4·armour). From 2.1.34 each is measured to the one it lands on, the user's wish:
        // felt, not a torment at sea. Her blow takes a quarter of your health bare, less in good armour, down to
        // under a fifth; the cold wave a scratch. Each client hurts its own player, who alone knows their armour.)
        // (2.1.35: 2.1.34's quarter was too hard, the user said, near to dying but for god mode, and a dodge roll didn't
        // spare you: now a roll does, and a blow takes a seventh bare, a tenth in good armour, less often)
        const float StrikeShareBare = 0.15f, StrikeShareArmoured = 0.1f, ArmourFull = 150f, StrikePush = 30f;
        const float WaveShare = 0.03f;

        // The blow, measured to this client's own player, if it's there.
        void HurtMe(Vector3 from, float reach, float share, float push, int effect)
        {
            Player me = Player.m_localPlayer;
            if (me == null || me.IsDead() || body == null || Vector3.Distance(me.transform.position, from) > reach) return;
            float armour = me.GetBodyArmor();
            float taken = me.GetMaxHealth() * share;
            // (what lands, before armour, so that this much comes through it)
            float raw = armour <= 0f ? taken : taken >= armour ? taken + armour : Mathf.Sqrt(4f * armour * taken);
            HitData hit = new HitData();
            hit.m_damage.m_blunt = raw;
            hit.m_pushForce = push;
            hit.m_dodgeable = push > 0f; // (her blow: a roll at the right moment takes you out of it; not the wave)
            hit.m_point = me.transform.position;
            Vector3 dir = me.transform.position - from;
            dir.y = 0f;
            hit.m_dir = dir.sqrMagnitude > 0.01f ? dir.normalized : (me.transform.position - transform.position).normalized;
            if (effect != 0) hit.m_statusEffectHash = effect;
            hit.SetAttacker(body);
            me.Damage(hit);
        }

        internal static float ShareFor(float armour) { return Mathf.Lerp(StrikeShareBare, StrikeShareArmoured, Mathf.Clamp01(armour / ArmourFull)); }

        static readonly List<KolgaFight> loaded = new List<KolgaFight>();
        void OnEnable() { loaded.Add(this); }
        void OnDisable() { loaded.Remove(this); }

        internal static KolgaFight Near(Vector3 p, float range)
        {
            foreach (KolgaFight k in loaded)
                if (k != null && Utils.DistanceXZ(k.transform.position, p) < range) return k;
            return null;
        }

        internal bool Going { get { return nview != null && nview.IsValid() && nview.GetZDO().GetBool(GoingKey, false); } }

        float nextWave, nextRing, nextStrike;
        int seenWave = -1, seenStrike = -1;
        long seenHold = -1;
        bool introduced, saidGoing, sinking, playingOurs;

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (playingOurs) RanMusic.Want(null);
        }
        int saidStage;

        protected override void Awake()
        {
            base.Awake();
            nextWave = Time.time + 10f;
            nextRing = Time.time + 18f;
            nextStrike = Time.time + 6f;
            Kolga.IconCold();
        }

        // ---- every client ----

        protected override void Everywhere(int stage)
        {
            Shine(stage >= 1, 2.5f, 8f);
            Player me = Player.m_localPlayer;
            bool near = me != null && Vector3.Distance(me.transform.position, transform.position) < 150f;
            // her words: as she comes; at half; as she goes
            if (!introduced && near)
            {
                introduced = true;
                saidStage = stage;
                if (stage == 0 && !Going)
                {
                    RanVoice.Say(me, "$iov_p3_kolga_f1", 5f);
                    RanVoice.Say(me, "$iov_p3_kolga_f2", 4.5f);
                }
            }
            if (near && stage > saidStage)
            {
                saidStage = stage;
                if (stage == 1) RanVoice.Say(me, "$iov_p3_kolga_f3", 4.5f);
            }
            if (Going && !saidGoing)
            {
                saidGoing = true;
                if (near)
                {
                    RanVoice.Say(me, "$iov_p3_kolga_f4", 4.5f);
                    RanVoice.Say(me, "$iov_p3_kolga_f5", 6f);
                }
            }
            // her music, near her, till she goes (RanMusic, as Hafgufa's): only ever undoing our own
            bool music = near && !Going;
            if (music) { RanMusic.Want(stage >= 1 ? RanMusic.KolgaFierce : RanMusic.KolgaCold); playingOurs = true; }
            else if (playingOurs) { RanMusic.Want(null); playingOurs = false; }
            if (nview == null || !nview.IsValid()) return;
            ZDO zdo = nview.GetZDO();
            // the cold wave, where it broke
            int wave = zdo.GetInt(WaveKey, 0);
            if (seenWave < 0) seenWave = wave;
            else if (wave != seenWave)
            {
                seenWave = wave;
                Vector3 at = zdo.GetVec3(WaveAtKey, transform.position);
                KolgaMaiden maiden = GetComponent<KolgaMaiden>();
                if (maiden != null && !Going) maiden.Wave();
                // over the ship as it is now, on whoever of you is aboard (slowed near to a standstill, a scratch)
                Ship over = NearestShip(at, 30f);
                if (!Going) HurtMe(over != null ? over.transform.position : at, OnShip, WaveShare, 0f, Kolga.ColdWave.GetStableHashCode());
                float water = ZoneSystem.instance != null ? ZoneSystem.instance.m_waterLevel : at.y;
                for (int i = 0; i < 4; i++)
                {
                    float a = i * Mathf.PI * 0.5f + 0.4f;
                    BossKit.Effect("vfx_WaterImpact_VikingShip", new Vector3(at.x + Mathf.Cos(a) * 4f, water, at.z + Mathf.Sin(a) * 4f));
                }
            }
            // the foam ring, holding the ship
            long hold = zdo.GetLong(HoldKey, 0L);
            if (seenHold < 0) seenHold = hold;
            else if (hold != seenHold)
            {
                seenHold = hold;
                if (hold > 0L) StartCoroutine(Ring(zdo.GetVec3(HoldAtKey, transform.position)));
            }
            // her blow on the deck
            int strike = zdo.GetInt(StrikeKey, 0);
            if (seenStrike < 0) seenStrike = strike;
            else if (strike != seenStrike)
            {
                seenStrike = strike;
                if (!Going) StartCoroutine(Strike(zdo.GetVec3(StrikeAtKey, transform.position)));
            }
        }

        // The spot frosts over (on the ship: it moves with it), a cold hiss; her head rears; it comes down.
        IEnumerator Strike(Vector3 at)
        {
            Ship ship = NearestShip(at, 15f);
            Vector3 local = ship != null ? ship.transform.InverseTransformPoint(at) : at;
            System.Func<Vector3> spot = () => ship != null ? ship.transform.TransformPoint(local) : at;
            KolgaMaiden maiden = GetComponent<KolgaMaiden>();
            if (maiden != null) maiden.Strike(StrikeWarn);
            BossKit.Effect("vfx_prespawn", spot());
            BossKit.Effect("fx_frostcloud", spot());
            BossKit.Effect("sfx_dverger_ice_aoe_start", spot());
            yield return new WaitForSeconds(StrikeWarn * 0.5f);
            BossKit.Effect("vfx_prespawn", spot());
            if (Owner && !Going && !string.IsNullOrEmpty(Kolga.BiteMotion))
            {
                ZSyncAnimation anim = GetComponent<ZSyncAnimation>();
                if (anim != null) anim.SetTrigger(Kolga.BiteMotion);
            }
            yield return new WaitForSeconds(StrikeWarn * 0.5f);
            if (Going) yield break;
            Vector3 p = spot();
            BossKit.Effect("vfx_WaterImpact_VikingShip", p);
            BossKit.Effect("fx_fenring_icenova", p);
            BossKit.Effect("vfx_ice_destroyed", p);
            Player me = Player.m_localPlayer;
            if (me != null) HurtMe(p, StrikeReach, ShareFor(me.GetBodyArmor()), StrikePush, 0);
            Plugin.Debug("Kólga: her blow on the deck");
        }

        // The sea breaking all round the ship at once, again and again while it's held (as Kólga's call, step 1).
        IEnumerator Ring(Vector3 around)
        {
            float water = ZoneSystem.instance != null ? ZoneSystem.instance.m_waterLevel : around.y;
            // (lighter than the call's, the user asked: three times, eight places)
            for (float t = 0f; t < HoldFor; t += 2.2f)
            {
                Ship ship = NearestShip(around, 30f);
                Vector3 c = ship != null ? ship.transform.position : around;
                float r = 12f, turn = t * 20f;
                for (int i = 0; i < 8; i++)
                {
                    float a = (turn + i * 45f) * Mathf.Deg2Rad;
                    BossKit.Effect("vfx_WaterImpact_Karve", new Vector3(c.x + Mathf.Sin(a) * r, water, c.z + Mathf.Cos(a) * r));
                }
                yield return new WaitForSeconds(2.2f);
            }
        }

        // The ship this client steers, while the sea holds it.
        void FixedUpdate()
        {
            if (nview == null || !nview.IsValid() || ZNet.instance == null) return;
            long hold = nview.GetZDO().GetLong(HoldKey, 0L);
            if (hold <= 0L || ZNet.instance.GetTime().Ticks > hold) return;
            Ship ship = Ship.GetLocalShip();
            if (ship == null || Vector3.Distance(ship.transform.position, nview.GetZDO().GetVec3(HoldAtKey, transform.position)) > 40f) return;
            ZNetView view = ship.GetComponent<ZNetView>();
            Rigidbody body = ship.GetComponent<Rigidbody>();
            if (view == null || !view.IsValid() || !view.IsOwner() || body == null) return;
            float keep = Mathf.Clamp01(1f - 5f * Time.fixedDeltaTime);
            Vector3 v = body.velocity;
            body.velocity = new Vector3(v.x * keep, v.y, v.z * keep);
        }

        static readonly List<Ship> ships = new List<Ship>();
        static float shipsAt = -10f;

        static Ship NearestShip(Vector3 p, float range)
        {
            if (Time.time - shipsAt > 2f)
            {
                shipsAt = Time.time;
                ships.Clear();
                ships.AddRange(Object.FindObjectsByType<Ship>(FindObjectsSortMode.None));
            }
            Ship best = null;
            float closest = range;
            foreach (Ship s in ships)
            {
                if (s == null) continue;
                float d = Vector3.Distance(s.transform.position, p);
                if (d < closest) { closest = d; best = s; }
            }
            return best;
        }

        // ---- the client that runs her ----

        protected override void Run(int stage)
        {
            // (2.3.2: whoever runs her finishes her going down. If she changed hands while she sank, the new one
            // never did, and she stayed there, Going, for good.)
            if (Going || stage >= 2) { if (!sinking) DrawBack(); return; }
            Character target = Target(80f);
            if (target == null) return;
            Ship ship = NearestShip(target.transform.position, 12f);
            if (ship == null) return; // (her sea-strengths are for a ship)
            ZDO zdo = nview.GetZDO();
            if (Time.time >= nextWave)
            {
                nextWave = Time.time + WaveEvery;
                zdo.Set(WaveAtKey, ship.transform.position);
                zdo.Set(WaveKey, zdo.GetInt(WaveKey, 0) + 1); // (each on board takes it on their own client: Everywhere)
                Plugin.Debug("Kólga: a cold wave over the ship");
            }
            if (Time.time >= nextRing && ZNet.instance != null)
            {
                nextRing = Time.time + RingEvery;
                zdo.Set(HoldAtKey, ship.transform.position);
                zdo.Set(HoldKey, ZNet.instance.GetTime().Ticks + System.TimeSpan.FromSeconds(HoldFor).Ticks);
                Plugin.Debug("Kólga: the sea holds the ship");
            }
            if (Time.time >= nextStrike && Vector3.Distance(transform.position, ship.transform.position) < StrikeFrom)
            {
                nextStrike = Time.time + (stage >= 1 ? StrikeEveryFierce : StrikeEvery);
                // (at the one she's after, if on board; else anyone on board)
                Player aim = target as Player;
                if (aim == null || Vector3.Distance(aim.transform.position, ship.transform.position) > OnShip) aim = Player.GetClosestPlayer(ship.transform.position, OnShip);
                if (aim != null)
                {
                    zdo.Set(StrikeAtKey, aim.transform.position);
                    zdo.Set(StrikeKey, zdo.GetInt(StrikeKey, 0) + 1);
                }
            }
        }

        protected override void Begin(int stage)
        {
            if (stage >= 2) DrawBack();
        }

        // Enough: she says so, sinks away out of reach, and where she went down the whirlpool turns.
        internal void DrawBack()
        {
            if (nview == null || !nview.IsValid() || !nview.IsOwner() || sinking) return;
            sinking = true;
            nview.GetZDO().Set(GoingKey, true);
            // the fight is over at once: no more of her mind (2.1.29 kept it while her last words were read, and she
            // went on attacking the user); a blow of hers already on its way is stopped (GoingPatch)
            BaseAI ai = GetComponent<BaseAI>();
            if (ai != null) ai.enabled = false;
            Plugin.Log.LogInfo("Rán's price: Kólga draws back");
            StartCoroutine(Sinking());
        }

        IEnumerator Sinking()
        {
            yield return new WaitForSeconds(9f); // (her last words read first, the fight stilled)
            Rigidbody rb = GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = true;
            float water = ZoneSystem.instance != null ? ZoneSystem.instance.m_waterLevel : transform.position.y;
            Vector3 down = new Vector3(transform.position.x, water, transform.position.z);
            for (int i = 0; i < 3; i++) BossKit.Effect("vfx_WaterImpact_VikingShip", down + transform.forward * (i * 5f - 5f));
            for (float t = 0f; t < 4f; t += Time.deltaTime)
            {
                transform.position += Vector3.down * 3f * Time.deltaTime;
                yield return null;
            }
            Kolga.SetPool(down);
            Story.Set(Kolga.DoneKey);
            if (nview != null && nview.IsValid() && nview.IsOwner() && ZNetScene.instance != null) { NetRelease.Children(gameObject); ZNetScene.instance.Destroy(gameObject); }
        }

        // (should she die all the same: she has drawn back)
        internal override void Fallen()
        {
            Kolga.SetPool(new Vector3(transform.position.x, ZoneSystem.instance != null ? ZoneSystem.instance.m_waterLevel : transform.position.y, transform.position.z));
            Story.Set(Kolga.DoneKey);
        }
    }

    // The whirlpool where Kólga went down (each client's own, near it): foam winding in about a dark heart on the
    // water, slow at its rim and quick near the middle as a real one turns, the sea about it churned darker, breaking
    // now and then round its rim; a ship that comes close is drawn round and in, gently (2.1.31, the user asked for
    // it better).
    class Whirlpool : MonoBehaviour
    {
        const float Radius = 10f;
        const float PullReach = 28f;
        Transform churn, heart, foam, inner;
        float nextSplash;
        static Texture2D churnTex, spiral, innerTex, core;

        // still: a small one of its own size, on a floor (the way up out of Ægir's hall): turning only, no sea under
        // it to ride, no splashes, no pull
        bool still;

        internal static Whirlpool Make(Vector3 at, float size = 1f, bool still = false)
        {
            GameObject go = new GameObject("IoV_Whirlpool");
            go.transform.position = at;
            Whirlpool w = go.AddComponent<Whirlpool>();
            w.still = still;
            float r = Radius * size;
            // (2.1.33: the foam out to the churned ring's edge, the user asked; all of it a little wider with it)
            w.churn = Disc(go.transform, "IoV_WhirlpoolChurn", Churn(), r * 1.6f, 0.03f * size, 3100);
            w.heart = Disc(go.transform, "IoV_WhirlpoolHeart", Core(), r * 0.65f, 0.06f * size, 3101);
            w.foam = Disc(go.transform, "IoV_WhirlpoolFoam", Spiral(), r * 1.5f, 0.12f * size, 3102);
            w.inner = Disc(go.transform, "IoV_WhirlpoolInner", Inner(), r * 0.6f, 0.16f * size, 3103);
            return w;
        }

        static Transform Disc(Transform parent, string name, Texture2D texture, float radius, float lift, int queue)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            Object.Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = Vector3.up * lift;
            quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);
            Shader shader = null;
            foreach (Shader s in Resources.FindObjectsOfTypeAll<Shader>()) if (s != null && s.name == "Sprites/Default") { shader = s; break; }
            Renderer r = quad.GetComponent<Renderer>();
            if (shader != null)
            {
                Material m = new Material(shader);
                m.mainTexture = texture;
                m.renderQueue = queue; // (over the sea)
                r.sharedMaterial = m;
            }
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return quad.transform;
        }

        delegate Color Pixel(float u, float v, float r, float a);

        static Texture2D Bake(int size, Pixel pixel)
        {
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v);
                    px[y * size + x] = r > 1f ? new Color(1f, 1f, 1f, 0f) : pixel(u, v, r, Mathf.Atan2(v, u));
                }
            t.SetPixels(px);
            t.Apply(true, false);
            t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }

        // (soft breaks in the foam, so it isn't drawn with a ruler)
        static float Noise(float u, float v, float scale, float seed)
        {
            return Mathf.PerlinNoise(u * scale + seed, v * scale + seed * 1.7f);
        }

        static float Arm(float a, float r, float wind, int arms, float shift)
        {
            return Mathf.Repeat((a + Mathf.Log(Mathf.Max(r, 0.001f)) * wind) * arms / (Mathf.PI * 2f) + shift, 1f);
        }

        static readonly Color FoamWhite = new Color(0.9f, 0.97f, 1f), FoamGreen = new Color(0.55f, 0.78f, 0.78f);

        // Foam in five broad arms winding in to the middle, broken here and there, with fine streaks between them,
        // fading at the rim.
        static Texture2D Spiral()
        {
            if (spiral != null) return spiral;
            spiral = Bake(512, (u, v, r, a) =>
            {
                if (r < 0.02f) return new Color(1f, 1f, 1f, 0f);
                float n = Noise(u, v, 4f, 3.1f), fine = Noise(u, v, 11f, 7.3f);
                float arm = Arm(a, r, 3.2f, 5, (n - 0.5f) * 0.18f);
                float line = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(arm - 0.5f) * (2.2f + n * 1.6f)), 2f);
                float streak = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(Arm(a, r, 3.4f, 13, 0.3f) - 0.5f) * 5f), 3f) * fine;
                float edge = Mathf.SmoothStep(1f, 0.72f, r) * Mathf.SmoothStep(0.05f, 0.25f, r);
                float alpha = Mathf.Clamp01(line * (0.45f + 0.7f * n) + streak * 0.35f) * edge * 0.75f;
                return new Color(Mathf.Lerp(FoamGreen.r, FoamWhite.r, line), Mathf.Lerp(FoamGreen.g, FoamWhite.g, line), Mathf.Lerp(FoamGreen.b, FoamWhite.b, line), alpha);
            });
            return spiral;
        }

        // Near the middle the water runs quick and tight: three thin, bright arms, wound hard.
        static Texture2D Inner()
        {
            if (innerTex != null) return innerTex;
            innerTex = Bake(256, (u, v, r, a) =>
            {
                float n = Noise(u, v, 6f, 5.9f);
                float line = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(Arm(a, r, 4.6f, 3, 0.1f) - 0.5f) * (3.2f + n * 2f)), 2f);
                float edge = Mathf.SmoothStep(1f, 0.6f, r) * Mathf.SmoothStep(0.06f, 0.3f, r);
                return new Color(FoamWhite.r, FoamWhite.g, FoamWhite.b, line * (0.5f + 0.5f * n) * edge * 0.7f);
            });
            return innerTex;
        }

        // The deep at its heart: dark sea-blue, darkest in the middle, soft at its edge, a little lighter at its lip.
        static Texture2D Core()
        {
            if (core != null) return core;
            core = Bake(128, (u, v, r, a) =>
            {
                float deep = Mathf.SmoothStep(1f, 0f, r) * 0.85f;
                float lip = Mathf.Clamp01(1f - Mathf.Abs(r - 0.78f) * 9f) * 0.25f;
                Color c = Color.Lerp(new Color(0.02f, 0.07f, 0.12f), new Color(0.2f, 0.42f, 0.44f), lip / 0.25f * 0.6f);
                return new Color(c.r, c.g, c.b, Mathf.Max(deep, lip));
            });
            return core;
        }

        // The sea about it, churned: a darker, greener ring, ragged at its outer edge.
        static Texture2D Churn()
        {
            if (churnTex != null) return churnTex;
            churnTex = Bake(256, (u, v, r, a) =>
            {
                float n = Noise(u, v, 5f, 1.3f);
                float ring = Mathf.SmoothStep(0.3f, 0.6f, r) * Mathf.SmoothStep(1f, 0.7f - n * 0.15f, r);
                return new Color(0.06f, 0.22f, 0.24f, ring * (0.18f + 0.14f * n));
            });
            return churnTex;
        }

        // ---- the Heart given back (the user's, 2026-11-27): it turns slow and calm, its heart a soft gold light, and
        // over it by night a thin column of gold seen far over the sea: Ægir's hall is here. Still the way down. ----
        bool gilded;
        Light shine;
        GameObject column;
        Material columnLook;
        float night;
        static Texture2D goldCore;

        static Texture2D GoldCore()
        {
            if (goldCore != null) return goldCore;
            goldCore = Bake(128, (u, v, r, a) =>
            {
                float glow = Mathf.SmoothStep(1f, 0f, r);
                Color c = Color.Lerp(new Color(0.85f, 0.62f, 0.25f), new Color(1f, 0.92f, 0.62f), glow);
                return new Color(c.r, c.g, c.b, glow * 0.8f);
            });
            return goldCore;
        }

        static void Tint(Transform disc, Color colour, Texture2D texture = null)
        {
            Renderer r = disc != null ? disc.GetComponent<Renderer>() : null;
            if (r == null || r.sharedMaterial == null) return;
            r.sharedMaterial.color = colour;
            if (texture != null) r.sharedMaterial.mainTexture = texture;
        }

        void Gild(bool on)
        {
            gilded = on;
            Tint(heart, Color.white, on ? GoldCore() : Core());
            Tint(foam, on ? new Color(1f, 0.95f, 0.82f, 0.85f) : Color.white);
            Tint(inner, on ? new Color(1f, 0.93f, 0.75f, 0.7f) : Color.white);
            Tint(churn, on ? new Color(1f, 1f, 1f, 0.45f) : Color.white);
            if (on && shine == null)
            {
                GameObject lamp = new GameObject("IoV_WhirlpoolGold");
                lamp.transform.SetParent(transform, false);
                lamp.transform.localPosition = Vector3.up * 1.5f;
                shine = lamp.AddComponent<Light>();
                shine.type = LightType.Point;
                shine.color = new Color(1f, 0.82f, 0.5f);
                shine.range = still ? 10f : 18f;
                shine.intensity = 1.6f;
                shine.shadows = LightShadows.None;
            }
            else if (!on && shine != null) { Destroy(shine.gameObject); shine = null; }
            if (on && column == null && !still) Column();
            else if (!on && column != null) { Destroy(column); column = null; }
        }

        // Two crossed sheets and two thinner inside, soft at their sides and fading up into the sky (LightBeam's look).
        void Column()
        {
            Shader shader = null;
            foreach (string name in new[] { "Sprites/Default", "Legacy Shaders/Particles/Additive", "Unlit/Transparent" })
                if ((shader = Shader.Find(name)) != null) break;
            if (shader == null) return;
            const float High = 90f, Wide = 3.2f;
            column = new GameObject("IoV_WhirlpoolColumn");
            column.transform.SetParent(transform, false);
            columnLook = new Material(shader);
            columnLook.mainTexture = LightBeam.Soft();
            columnLook.color = new Color(1f, 0.86f, 0.55f, 0f);
            columnLook.renderQueue = 3105;
            for (int i = 0; i < 4; i++)
            {
                GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(quad.GetComponent<Collider>());
                quad.transform.SetParent(column.transform, false);
                bool core = i >= 2;
                quad.transform.localPosition = new Vector3(0f, High * 0.5f, 0f);
                quad.transform.localRotation = Quaternion.Euler(0f, (i % 2) * 90f + (core ? 45f : 0f), 0f);
                quad.transform.localScale = new Vector3(core ? Wide * 0.45f : Wide, High, 1f);
                Renderer r = quad.GetComponent<Renderer>();
                r.sharedMaterial = columnLook;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }

        void OnDestroy() { if (columnLook != null) Destroy(columnLook); }

        void Update()
        {
            if (RanPrice.Gave != gilded) Gild(RanPrice.Gave);
            float pace = gilded ? 0.45f : 1f; // (calm)
            if (columnLook != null)
            {
                // by night only, coming and going softly with the dusk and the dawn
                night = Mathf.MoveTowards(night, EnvMan.instance != null && EnvMan.IsNight() ? 1f : 0f, Time.deltaTime / 6f);
                columnLook.color = new Color(1f, 0.86f, 0.55f, 0.42f * night);
                column.SetActive(night > 0.01f);
            }
            if (churn != null) churn.Rotate(Vector3.forward, 8f * pace * Time.deltaTime, Space.Self);
            if (foam != null) foam.Rotate(Vector3.forward, 24f * pace * Time.deltaTime, Space.Self);
            if (inner != null) inner.Rotate(Vector3.forward, 70f * pace * Time.deltaTime, Space.Self);
            if (heart != null) heart.Rotate(Vector3.forward, 30f * pace * Time.deltaTime, Space.Self);
            if (still) return;
            // on the sea itself, rising and falling with its swell there (2.1.26 sat at the calm sea's level, and
            // looked to the user to float above the waves)
            float water = ZoneSystem.instance != null ? ZoneSystem.instance.m_waterLevel : transform.position.y;
            float swell = Floating.GetLiquidLevel(transform.position, 1f, LiquidType.Water);
            if (swell < water - 5f || swell > water + 5f) swell = water;
            transform.position = new Vector3(transform.position.x, swell - 0.05f, transform.position.z);
            // the sea breaking at its rim now and then, small (2.1.26's often and big hid it, the user said)
            Camera cam = Utils.GetMainCamera();
            if (gilded || Time.time < nextSplash || cam == null || Vector3.Distance(cam.transform.position, transform.position) > 90f) return; // (calm: no breaking)
            nextSplash = Time.time + Random.Range(4f, 6.5f);
            float a = Random.Range(0f, Mathf.PI * 2f);
            BossKit.Effect("vfx_WaterImpact_Raft", transform.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Radius * Random.Range(1.3f, 1.5f));
        }

        // The ship this client steers, near it, is drawn round it and in: gently, more so the nearer, and never
        // so hard the oars can't take it away.
        void FixedUpdate()
        {
            if (still) return;
            Ship ship = Ship.GetLocalShip();
            if (ship == null) return;
            Vector3 off = ship.transform.position - transform.position;
            off.y = 0f;
            float d = off.magnitude;
            if (d > PullReach || d < 0.5f) return;
            ZNetView view = ship.GetComponent<ZNetView>();
            Rigidbody body = ship.GetComponent<Rigidbody>();
            if (view == null || !view.IsValid() || !view.IsOwner() || body == null) return;
            float k = 1f - d / PullReach;
            Vector3 inward = -off / d;
            Vector3 round = Vector3.Cross(Vector3.up, inward); // (anticlockwise from above: the way the foam turns)
            body.velocity += (inward * 0.5f + round * 0.8f) * k * Time.fixedDeltaTime;
            Vector3 spin = body.angularVelocity; // (the bow turned the same way: anticlockwise is -y)
            if (spin.y > -0.25f) body.angularVelocity = new Vector3(spin.x, spin.y - 0.15f * k * Time.fixedDeltaTime, spin.z);
        }
    }
}
