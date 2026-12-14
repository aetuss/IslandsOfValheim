using System.Collections;
using UnityEngine;

namespace IslandsOfValheim
{
    // Hafdís, the sea's guardian, last of the hidden islet's keepers. She offers you her place first
    // (FinalStand); struck, she fights, a Fallen Valkyrie in pale gold and white with a sea light about her.
    //   0. full: feather rain: her own feathers come down where you stand, a mist marking the spot first;
    //   1. two thirds: the sea pulls: a warning cry, she drags you to her and spins;
    //   2. one third: she calls the storm: the sky darkens, and the rain and the pull come oftener and
    //      harder.
    // Nothing of this while she still makes her offer (her side is the dvergr's until struck).
    static class HafdisBoss
    {
        internal const float Scale = 1f;
        internal const string Mark = "IoV_HafdisMark"; // where her feathers will come down: a gold light on the ground
        internal static readonly Color Glow = new Color(1f, 0.9f, 0.62f);

        internal static void Setup(GameObject go)
        {
            Character body = go.GetComponent<Character>();
            BossKit.Steady(body, "Hafdís");
            // her own body (models/hafdis.py, 2026-12-13: no one should know the game's valkyrie in her), her light before
            // her chest; else the old repaint, a valkyrie's: dark bronze, pale gold, a warm gold glow
            bool own = Models.CreatureBody(go, "hafdis");
            if (!own) BossKit.TwoTone(go, "Hafdís", new Color(0.18f, 0.11f, 0.05f), new Color(0.55f, 0.38f, 0.16f), new Color(0.98f, 0.88f, 0.6f), Glow * 0.55f, 0.3f);
            BossKit.AddGlow(go, Glow, own ? 4f : 6f, 2f, "Hafdís");
            Transform glow = BossKit.Bone(go.transform, BossKit.GlowChild), on;
            Vector3 at;
            if (own && glow != null && Models.BodyPoint(go, "hafdis", "@glowat", "spine2", out on, out at))
            {
                glow.SetParent(on, true);
                glow.position = at;
            }
            go.AddComponent<HafdisFight>();
            BossKit.RegisterLight(Mark, Glow, 3.5f, 4f, 1.8f);
            BossKit.RegisterLight(LastLight, Glow, 7f, 3.5f, 6f);
            BossKit.RegisterBeam(Beam, 7f, 1.4f, 2.5f); // soft-edged, so a little wider to look as thin
            // Armour takes dmg²/(4·armour) once it's more than half the blow.
            HitData.DamageTypes claws = new HitData.DamageTypes();
            claws.m_slash = ClawSlash;
            BossKit.RegisterHurt(Claws, "troll_groundslam_aoe", claws, 1.8f, 8f);
        }

        internal const string Claws = "IoV_HafdisClaws"; // her claws' hurt, reaching under her
        internal const float ClawSlash = 110f;           // about 30 of 200 health through Ask armour (100)
        internal const string LastLight = "IoV_HafdisLastLight";
        internal const string Beam = "IoV_HafdisBeam"; // a thin beam from the sky where she fell: the light at the tale's end, foretold
    }

    class HafdisFight : BossFight
    {
        const string PullsKey = "IoV_HafdisPulls", PullWhoKey = "IoV_HafdisPullWho";
        // Feathers start lower (a roof over her hall can catch them from high up), closer together, and
        // aimed a little further ahead of where you're going.
        const float RainEvery = 14f, RainEveryStorm = 9f, RainReach = 25f, RainWarning = 1.4f, RainHeight = 8f, RainSpread = 1.6f, RainLead = 0.8f;
        const int Feathers = 5, FeathersStorm = 8;
        const float FeatherPierce = 100f; // about 25 of 200 health through Ask armour (100)
        const float PullEvery = 16f, PullEveryStorm = 10f, PullReach = 18f, PullWarning = 1.2f, PullSpeed = 1.6f, PullMax = 15f, PullStormFactor = 1.25f;
        static readonly int wet = "Wet".GetStableHashCode();
        const int PullStage = 1, StormStage = 2;
        static readonly float[] stages = { 2f / 3f, 1f / 3f };

        Story.Keeper keeper;
        float nextRain, nextPull;
        int seenPulls = -1;
        bool busy;

        protected override string StageKey { get { return "IoV_HafdisStage"; } }
        protected override float[] Thresholds { get { return stages; } }

        protected override string LineFor(int stage)
        {
            if (stage == PullStage) return "$iov_hafdis_stage_1";
            if (stage == StormStage) return "$iov_hafdis_stage_2";
            return null;
        }

        protected override void Awake()
        {
            base.Awake();
            keeper = Story.KeeperOf(body);
            nextRain = Time.time + 6f;
            nextPull = Time.time + 8f;
        }

        // Fighting, not offering: struck, she's back on her own side.
        bool Fighting
        {
            get { return keeper != null && body.m_faction == keeper.Faction; }
        }

        protected override void Everywhere(int stage)
        {
            Shine(stage >= StormStage, 1.6f, 5f);
            Storm(stage >= StormStage && !body.IsDead() && LocalPlayerWithin(60f));
            Pulled();
        }

        protected override void Run(int stage)
        {
            if (!Fighting || busy) return;
            Character target = Target(RainReach);
            if (target == null) return;
            float distance = Vector3.Distance(target.transform.position, transform.position);
            if (stage >= PullStage && Time.time >= nextPull && distance < PullReach && distance > 3f && target is Player)
            {
                nextPull = Time.time + (stage >= StormStage ? PullEveryStorm : PullEvery);
                StartCoroutine(Pull((Player)target));
            }
            else if (Time.time >= nextRain && distance < RainReach)
            {
                nextRain = Time.time + (stage >= StormStage ? RainEveryStorm : RainEvery);
                Vector3 ahead = target.transform.position + target.GetVelocity() * RainLead; // where you're going, not where you were
                ahead.y = target.transform.position.y;
                StartCoroutine(Rain(ahead, stage >= StormStage ? FeathersStorm : Feathers));
            }
        }

        // ---- her end: a thin beam from the sky, and her gold light going out ----

        protected override string LastLight { get { return HafdisBoss.LastLight; } }

        internal override void Fallen()
        {
            base.Fallen();
            Vector3 at = BossKit.Ground(transform.position) ?? transform.position;
            BossKit.Effect(HafdisBoss.Beam, at);
            BossKit.Effect("vfx_odin_despawn", at); // the Allfather's own going, where she fell
        }

        // ---- her claws reach you ----
        // Kept up to 3 m over her hall (FinalStand), her claws passed over your head; brought down for
        // them, her body only lifted you. So as her claws strike, they reach whoever stands under and
        // about her (her own claw hurt, sent as hers).
        const float ClawReach = 3f;
        bool clawing;

        internal override void AttackStarted()
        {
            Humanoid self = body as Humanoid;
            ItemDrop.ItemData weapon = self != null ? self.GetCurrentWeapon() : null;
            string prefab = weapon != null && weapon.m_dropPrefab != null ? weapon.m_dropPrefab.name : "";
            Plugin.Debug("Hafdís attacks: " + prefab);
            clawing = prefab.IndexOf("claw", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        internal override void AttackLanded()
        {
            if (!clawing || !Owner) return;
            Character target = Target(RainReach);
            if (target == null) return;
            Vector3 flat = target.transform.position - transform.position;
            flat.y = 0f;
            if (flat.magnitude > ClawReach || target.transform.position.y > transform.position.y + 1f) return;
            BossKit.Spawn(HafdisBoss.Claws, target.transform.position + Vector3.up * 0.5f, body);
            Plugin.Debug("Hafdís's claws reach " + target.m_name);
        }

        // Her own blows land at half the vanilla body's: her spin took all of 200 health through Ask
        // armour. (The feathers, ours, keep what they're given.)
        internal override float HurtScale(HitData hit)
        {
            bool ours = Mathf.Approximately(hit.m_damage.m_pierce, FeatherPierce) || Mathf.Approximately(hit.m_damage.m_slash, HafdisBoss.ClawSlash);
            return ours ? 1f : 0.5f;
        }

        // A feather finding its mark (logged, to see in tests that they hit).
        internal override void Dealing(Character target, HitData hit)
        {
            if (Mathf.Approximately(hit.m_damage.m_pierce, FeatherPierce)) Plugin.Debug("Hafdís's feather hits " + target.m_name);
        }

        // ---- feather rain ----

        IEnumerator Rain(Vector3 where, int count)
        {
            busy = true;
            Vector3 at = BossKit.Ground(where) ?? where;
            BossKit.Effect(HafdisBoss.Mark, at + Vector3.up * 0.4f);
            BossKit.Effect("vfx_prespawn", at);
            BossKit.Effect("sfx_fallenvalkyrie_attack_spit_charge", transform.position);
            yield return new WaitForSeconds(RainWarning);
            busy = false;
            GameObject feather = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab("fallenvalkyrie_feather_projectile") : null;
            if (!Owner || feather == null) yield break;
            for (int i = 0; i < count; i++)
            {
                Vector2 off = Random.insideUnitCircle * RainSpread;
                Vector3 from = at + new Vector3(off.x, RainHeight, off.y);
                Vector3 velocity = new Vector3(Random.Range(-0.5f, 0.5f), -28f, Random.Range(-0.5f, 0.5f));
                GameObject go = Instantiate(feather, from, Quaternion.LookRotation(velocity));
                IProjectile projectile = go.GetComponent<IProjectile>();
                if (projectile != null)
                {
                    HitData hit = new HitData();
                    hit.m_damage.m_pierce = FeatherPierce;
                    hit.m_pushForce = 10f;
                    hit.m_statusEffectHash = wet; // sea-soaked feathers: they leave you wet
                    hit.SetAttacker(body);
                    projectile.Setup(body, velocity, -1f, hit, null, null);
                }
                BossKit.NoLoot(go);
                yield return new WaitForSeconds(0.12f);
            }
            Plugin.Debug("Hafdís: feather rain (" + count + ")");
        }

        // ---- the sea pulls you to her, and she spins ----

        IEnumerator Pull(Player target)
        {
            busy = true;
            BossKit.Effect("sfx_fallenvalkyrie_attack_spin_charge", transform.position);
            BossKit.Effect("fx_float_hitwater", target.transform.position); // the sea takes hold of you
            yield return new WaitForSeconds(PullWarning);
            if (!Owner || target == null || target.IsDead()) { busy = false; yield break; }
            ZDO zdo = nview.GetZDO();
            zdo.Set(PullWhoKey, target.GetPlayerID());
            zdo.Set(PullsKey, zdo.GetInt(PullsKey, 0) + 1); // the player's own client pulls them (Pulled)
            yield return new WaitForSeconds(0.5f);
            Spin(target);
            busy = false;
            Plugin.Debug("Hafdís pulls " + target.GetPlayerName());
        }

        // On every client: if this pull is for the local player, the sea drags them towards her.
        void Pulled()
        {
            ZDO zdo = nview.GetZDO();
            int pulls = zdo.GetInt(PullsKey, 0);
            if (seenPulls < 0) { seenPulls = pulls; return; }
            if (pulls == seenPulls) return;
            seenPulls = pulls;
            Player player = Player.m_localPlayer;
            if (player == null || player.IsDead() || zdo.GetLong(PullWhoKey, 0L) != player.GetPlayerID()) return;
            Vector3 to = transform.position - player.transform.position;
            to.y = 0f;
            float distance = to.magnitude;
            if (distance < 2.5f) return;
            // Thrown at her: fast enough to land about at her feet (a shove fades too soon to carry you).
            float speed = Mathf.Min((distance - 1.5f) * PullSpeed, PullMax) * (Stage >= StormStage ? PullStormFactor : 1f);
            BossKit.Effect("vfx_WaterImpact_Raft", player.transform.position);
            BossKit.Effect("sfx_land_water", player.transform.position);
            player.ForceJump(to / distance * speed + Vector3.up * 4f, false);
            player.GetSEMan().AddStatusEffect(wet, true, 0, 0f, (short)0);
            StartCoroutine(Drip(player));
        }

        // The sea runs off you while it carries you to her.
        IEnumerator Drip(Player player)
        {
            GameObject drip = BossKit.LocalEffect("vfx_Wet", player.transform);
            yield return new WaitForSeconds(1.5f);
            if (drip != null) Destroy(drip);
        }

        // Her spin, now that you're close.
        void Spin(Character target)
        {
            Humanoid self = body as Humanoid;
            if (self == null) return;
            foreach (ItemDrop.ItemData item in self.GetInventory().GetAllItems())
            {
                string prefab = item.m_dropPrefab != null ? item.m_dropPrefab.name : "";
                if (prefab.IndexOf("spin", System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                self.EquipItem(item, false);
                self.StartAttack(target, false);
                return;
            }
        }
    }
}
