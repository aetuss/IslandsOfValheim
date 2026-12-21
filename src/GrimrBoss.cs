using System.Collections.Generic;
using UnityEngine;

namespace IslandsOfValheim
{
    // Grímr, the son, first of the hidden islet's keepers: grown up guarding the treasure for his mother,
    // cold as the north. A Jotun warrior in frost colours with a pale blue light on his chest.
    //   0. full: now and then a cold sound warns of it, and his blow brings ice up from the ground
    //      around his feet (the Fenring's frost nova, his size): it hurts, and Grímr's frost stiffens you
    //      for a few seconds;
    //   1. three quarters: a frost shield (the staff of protection's), which takes the hurt until it
    //      breaks or runs out;
    //   2. half: rage: a burst of frost, a cold mist about him from then on; faster, harder blows, each of
    //      which stiffens you, and the ice comes more often;
    //   3. a quarter: the shield once more.
    static class GrimrBoss
    {
        internal const string Nova = "IoV_GrimrNova";
        internal const string Chill = "IoV_SE_GrimrChill";
        internal const string LastLight = "IoV_GrimrLastLight";
        internal static bool OwnBody; // (dressed in his own body: his light dimmer)
        internal const float Scale = 1.4f; // (2026-12-13, the user: taller than 1.1 was; a 5.4 m giant)
        internal static readonly Color Glow = new Color(0.6f, 0.85f, 1f);
        internal static SE_Stats chill;

        internal static void Setup(GameObject go)
        {
            go.transform.localScale = go.transform.localScale * Scale;
            Character body = go.GetComponent<Character>();
            BossKit.Steady(body, "Grímr");
            // his own body (models/grimr.py, 2026-12-13: no one should know the Jotun in him): its armour, clothes, hair
            // and horns off, his own great axe (models/grimraxe.py) in the Jotun's in its place; else the old repaint:
            // frozen, deep navy, ice-white, a cold blue glow
            bool own = Models.CreatureBody(go, "grimr");
            OwnBody = own;
            if (own)
            {
                // (the Jotun draws one of two sets, a great sword's or a great axe's, an item for each blow: he keeps the
                // axe's alone, each blow's item his own axe)
                Humanoid h = go.GetComponent<Humanoid>();
                Models.DropItems(h, "JotunHair"); // (its hair, beard and horns: worn items)
                if (h != null && h.m_randomSets != null)
                {
                    List<Humanoid.ItemSet> sets = new List<Humanoid.ItemSet>();
                    foreach (Humanoid.ItemSet set in h.m_randomSets)
                    {
                        bool sword = false;
                        if (set != null && set.m_items != null)
                            foreach (GameObject i in set.m_items) if (i != null && i.name.StartsWith("JotunWarrior2HSword")) sword = true;
                        if (!sword) sets.Add(set);
                    }
                    if (sets.Count > 0) h.m_randomSets = sets.ToArray();
                }
                foreach (string blow in new[] { "slash", "dodge", "cleave", "charge" })
                    Models.OwnWeapon(h, "JotunWarrior2HAxe_attack_" + blow, "IoV_GrimrAxe_" + blow, "grimraxe");
            }
            else BossKit.TwoTone(go, "Grímr", new Color(0.03f, 0.06f, 0.14f), new Color(0.18f, 0.3f, 0.5f), new Color(0.62f, 0.72f, 0.84f), Glow * 0.6f, 0.35f);
            BossKit.AddGlow(go, Glow, 4f, 1.4f, "Grímr");
            Transform glow = BossKit.Bone(go.transform, BossKit.GlowChild), on;
            Vector3 at;
            if (own && glow != null && Models.BodyPoint(go, "grimr", "@glowat", "Spine2", out on, out at))
            {
                glow.SetParent(on, true);
                glow.position = at; // (before the plate's cracks, where his light shows)
                Light l = glow.GetComponent<Light>();
                if (l != null) { l.range = 2.4f; l.intensity = 0.7f; } // (smaller: a cyan pool on his chest, Fable's seventh review)
            }
            go.AddComponent<GrimrFight>();
            BossKit.RegisterLight(LastLight, Glow, 6f, 3f, 6f);

            // Grímr's frost: slower for a few seconds, the game's frost on you while it lasts. (The game's
            // own chill from frost damage is over in a moment.)
            chill = SeafarerGear.Effect(Chill, "iov_se_grimrchill", false);
            chill.m_ttl = 5f;
            chill.m_speedModifier = -0.35f;
            GameObject frost = Jotunn.Managers.PrefabManager.Instance.GetPrefab("vfx_Frost");
            if (frost != null)
            {
                EffectList.EffectData look = new EffectList.EffectData();
                look.m_prefab = frost;
                look.m_enabled = true;
                look.m_attach = true;
                chill.m_startEffects = new EffectList();
                chill.m_startEffects.m_effectPrefabs = new[] { look };
            }

            HitData.DamageTypes damage = new HitData.DamageTypes();
            damage.m_frost = 45f;
            damage.m_blunt = 20f;
            BossKit.RegisterHurt(Nova, "FenringIceNova_aoe", damage, 0f, 30f);
            GameObject nova = Jotunn.Managers.PrefabManager.Instance.GetPrefab(Nova);
            if (nova != null)
                foreach (Aoe aoe in nova.GetComponentsInChildren<Aoe>(true))
                {
                    aoe.m_statusEffect = Chill;
                    OneShot(aoe);
                }
        }

        // The Fenring's nova keeps hurting whoever stands in it for as long as it lasts, which kept the
        // chill going after the ring had gone. Grímr's hits once, as the ring rises, over the ring's reach.
        static void OneShot(Aoe aoe)
        {
            SphereCollider sphere = aoe.GetComponent<SphereCollider>();
            Plugin.Debug("Grímr's nova was: triggers " + aoe.m_useTriggers + ", radius " + aoe.m_radius + ", collider " + (sphere != null ? sphere.radius.ToString() : "none") +
                ", delay " + aoe.m_activationDelay + ", interval " + aoe.m_hitInterval + ", ttl " + aoe.m_ttl);
            if (aoe.m_useTriggers && sphere != null) aoe.m_radius = Mathf.Max(aoe.m_radius, sphere.radius * aoe.transform.lossyScale.x);
            if (aoe.m_radius <= 0.5f) aoe.m_radius = 4f;
            aoe.m_useTriggers = false;
            aoe.m_triggerEnterOnly = false;
            aoe.m_hitInterval = 0f;
            aoe.m_hitAfterTtl = false;
            if (sphere != null) sphere.enabled = false;
            Plugin.Debug("Grímr's nova now hits once within " + aoe.m_radius + " m");
        }

        // The chill's icon: the game's own frost, once the game's status effects are there.
        internal static void IconChill()
        {
            if (chill == null || chill.m_icon != null || ObjectDB.instance == null) return;
            StatusEffect frost = ObjectDB.instance.GetStatusEffect("Frost".GetStableHashCode());
            if (frost != null) chill.m_icon = frost.m_icon;
        }

        static SE_Shield shield;

        // The staff of protection's shield, made his: it takes a set amount of hurt, for a few seconds.
        internal static SE_Shield Shield()
        {
            if (shield != null) return shield;
            GameObject staff = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab("staff_shield_aoe") : null;
            Aoe aoe = staff != null ? staff.GetComponentInChildren<Aoe>(true) : null;
            SE_Shield vanilla = aoe != null && ObjectDB.instance != null ? ObjectDB.instance.GetStatusEffect(aoe.m_statusEffect.GetStableHashCode()) as SE_Shield : null;
            if (vanilla == null) { Plugin.Log.LogWarning("Grímr: the staff of protection's shield wasn't found; he fights without it."); return null; }
            shield = Object.Instantiate(vanilla);
            shield.name = "IoV_SE_GrimrShield";
            shield.m_ttl = 8f;
            shield.m_ttlPerItemLevel = 0;
            shield.m_absorbDamage = 400f; // (set to his health as he raises it: GrimrFight)
            shield.m_absorbDamagePerSkillLevel = 0f;
            shield.m_absorbDamageWorldLevel = 0f;
            // The staff's casting flash is made for a player: on him it showed small, up behind his head.
            // Only the shield itself stays (the dome round him); a cold sound marks it coming up.
            if (shield.m_startEffects != null && shield.m_startEffects.m_effectPrefabs != null)
            {
                System.Collections.Generic.List<EffectList.EffectData> keep = new System.Collections.Generic.List<EffectList.EffectData>();
                foreach (EffectList.EffectData e in shield.m_startEffects.m_effectPrefabs)
                {
                    string fx = e != null && e.m_prefab != null ? e.m_prefab.name : "";
                    bool dome = fx.IndexOf("StaffShield", System.StringComparison.OrdinalIgnoreCase) >= 0 && fx.IndexOf("start", System.StringComparison.OrdinalIgnoreCase) < 0;
                    Plugin.Debug("Grímr's shield start effect " + fx + (dome ? ": kept" : ": left out"));
                    if (dome) keep.Add(e);
                }
                EffectList start = new EffectList();
                start.m_effectPrefabs = keep.ToArray();
                shield.m_startEffects = start;
            }
            Plugin.Debug("Grímr's shield from " + vanilla.name);
            return shield;
        }
    }

    class GrimrFight : BossFight
    {
        const float NovaEvery = 18f, NovaEveryRaging = 10f, NovaReach = 5f;
        const float RageHarder = 1.2f, RageFrost = 20f, ShieldShare = 2f / 15f;
        const int ShieldStage = 1, RageStage = 2, ShieldAgainStage = 3;
        static readonly float[] stages = { 0.75f, 0.5f, 0.25f };

        bool raging, novaPending;
        float nextNova;
        GameObject aura;

        protected override string StageKey { get { return "IoV_GrimrStage"; } }
        protected override float[] Thresholds { get { return stages; } }

        protected override string LineFor(int stage)
        {
            if (stage == ShieldStage) return "$iov_grimr_stage_1";
            if (stage == RageStage) return "$iov_grimr_stage_3";
            return null;
        }

        protected override void Awake()
        {
            base.Awake();
            nextNova = Time.time + 8f;
            GrimrBoss.IconChill();
        }

        protected override void Everywhere(int stage)
        {
            bool rage = stage >= RageStage;
            Shine(rage, GrimrBoss.OwnBody ? 0.8f : 1.4f, GrimrBoss.OwnBody ? 2.2f : 4f); // (his own body: at 1.4 the night made his chest a cyan pool, Fable)
            if (rage && !raging)
            {
                raging = true;
                Pace(1.3f);
                aura = BossKit.LocalEffect("vfx_Frost", transform); // a cold mist about him, on every client
            }
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (aura != null) Destroy(aura);
        }

        protected override void Begin(int stage)
        {
            if (stage == RageStage)
            {
                Vector3 at = BossKit.Ground(transform.position) ?? transform.position;
                BossKit.Effect("vfx_frosttroll_hit", transform.position + Vector3.up * 1.5f); // a burst of frost, his size
                BossKit.Effect("fx_fenring_icenova", at);
                BossKit.Spawn(GrimrBoss.Nova, at, body);
                nextNova = Time.time + NovaEveryRaging;
                Plugin.Debug("Grímr rages");
                return;
            }
            if (stage != ShieldStage && stage != ShieldAgainStage) return;
            SE_Shield se = GrimrBoss.Shield();
            if (se == null) return;
            se.m_absorbDamage = body.GetMaxHealth() * ShieldShare; // (a share, so it holds whatever another mod makes of his health)
            body.GetSEMan().AddStatusEffect(se, true, 0, 0f, (short)0);
            BossKit.Effect("sfx_dverger_ice_aoe_start", transform.position);
            Plugin.Debug("Grímr raises his shield");
        }

        // ---- the frost nova, with one of his blows ----

        internal override void AttackStarted()
        {
            if (!Owner || Time.time < nextNova) return;
            Character target = Target(30f);
            if (target == null || Vector3.Distance(target.transform.position, transform.position) > NovaReach) return;
            novaPending = true;
            nextNova = Time.time + (Stage >= RageStage ? NovaEveryRaging : NovaEvery);
            BossKit.Effect("sfx_dverger_ice_aoe_start", transform.position); // the sound gives it away
        }

        internal override void AttackLanded()
        {
            if (!novaPending) return;
            novaPending = false;
            if (!Owner) return;
            Vector3 at = BossKit.Ground(transform.position) ?? transform.position;
            BossKit.Effect("fx_fenring_icenova", at);
            BossKit.Spawn(GrimrBoss.Nova, at, body);
            Plugin.Debug("Grímr: frost nova");
        }

        // ---- his end: the ice about him breaks apart, his cold light goes out ----

        protected override string LastLight { get { return GrimrBoss.LastLight; } }

        internal override void Fallen()
        {
            base.Fallen();
            Vector3 at = BossKit.Ground(transform.position) ?? transform.position;
            BossKit.Effect("vfx_ice_destroyed", at);
            BossKit.Effect("vfx_icecube_destroyed", transform.position + Vector3.up * 1.5f);
            BossKit.Effect("vfx_frosttroll_hit", transform.position + Vector3.up * 1.5f); // a last burst of frost, his size
        }

        // A starred Jotun warrior took 50-60 of 200 health through Ask armour in one blow and all of it in
        // another: his blows land at six tenths of that (the rage adds a fifth back).
        internal override float HurtScale(HitData hit) { return 0.6f; }

        // ---- in his rage every blow is harder and stiffens you ----

        internal override void Dealing(Character target, HitData hit)
        {
            if (Stage < RageStage || hit.m_damage.GetTotalPhysicalDamage() <= 0f) return;
            hit.m_damage.Modify(RageHarder);
            hit.m_damage.m_frost += RageFrost;
            hit.m_statusEffectHash = GrimrBoss.Chill.GetStableHashCode();
        }
    }
}
