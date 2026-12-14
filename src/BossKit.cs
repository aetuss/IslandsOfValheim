using System.Collections.Generic;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;

namespace IslandsOfValheim
{
    // What the tale's keepers share as bosses of their own (Ketill came first and has his own, KetillBoss):
    // their looks made of the game's own (a colour cast, a glow on the chest) and a fight in stages by
    // health. The client that runs a keeper decides (stages, abilities); the stage is in its ZDO, so every
    // client shows the words and the looks that go with it.
    static class BossKit
    {
        internal const string GlowChild = "IoV_BossGlow";

        // Every texture of its body pulled towards a colour (Recolor's way: a copy on the GPU), and a
        // little gloss where asked. Nothing on a dedicated server.
        internal static void Tint(GameObject go, Recolor.Shift shift, float gloss, string who)
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            try
            {
                foreach (Renderer renderer in go.GetComponentsInChildren<Renderer>(true))
                {
                    if (renderer is ParticleSystemRenderer) continue;
                    Material[] materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                    {
                        Material copy = Recolor.Material(materials[i], shift);
                        if (copy == null) continue;
                        if (gloss > 0f && copy.HasProperty("_Glossiness")) copy.SetFloat("_Glossiness", Mathf.Max(copy.GetFloat("_Glossiness"), gloss));
                        materials[i] = copy;
                    }
                    renderer.sharedMaterials = materials;
                }
            }
            catch (System.Exception e)
            {
                Plugin.Log.LogWarning("Could not give " + who + " their look: " + e.Message);
            }
        }

        // A keeper's own look, as Hafgufa's (HafgufaLooks): its body repainted in two tones from its own light
        // and shade (dark, middle, light), read gently (see Palette: its small textures). (Before 2.1.5, a
        // colour cast over its vanilla colours, which kept it looking like the vanilla creature.)
        // (keepLight: the game's own lightness kept, only the colours changed, for the smallest, blockiest
        // textures; brightness scales it)
        internal static void TwoTone(GameObject go, string who, Color dark, Color mid, Color pale, Color glow, float gloss, bool keepLight = false, float brightness = 1f,
            float saturation = 1f)
        {
            try { HafgufaLooks.Repaint(go, new HafgufaLooks.Palette { who = who, dark = dark, mid = mid, pale = pale, glow = glow, gloss = gloss, keepOwnGlow = true,
                low = 0.02f, high = 0.99f, smooth = false, glowParts = false, keepLight = keepLight, brightness = brightness, saturation = saturation }); }
            catch (System.Exception e) { Plugin.Log.LogWarning("Could not give " + who + " their look: " + e.Message); }
        }

        // A colour cast: every colour pulled part of the way towards one, keeping its light and shade.
        internal static Recolor.Shift Cast(Color towards, float amount, float brightness)
        {
            return c =>
            {
                float light = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                Color target = towards * (0.5f + light * 1.2f);
                Color result = Color.Lerp(c, target, amount) * brightness;
                result.a = c.a;
                return result;
            };
        }

        // A boss isn't so easily knocked off its feet: the hurt it takes before it staggers is a share of its
        // health (m_staggerDamageFactor), made two and a half times what the vanilla body takes. (A body
        // that never staggers stays so.)
        internal static void Steady(Character body, string who)
        {
            if (body == null || body.m_staggerDamageFactor <= 0f) return;
            Plugin.Debug(who + " staggers after " + Mathf.RoundToInt(body.m_staggerDamageFactor * 100f) + "% of their health in vanilla; now " + Mathf.RoundToInt(body.m_staggerDamageFactor * 250f) + "%");
            body.m_staggerDamageFactor *= 2.5f;
        }

        // A light on the chest that moves with the body.
        internal static void AddGlow(GameObject go, Color color, float range, float intensity, string who)
        {
            Transform chest = Bone(go.transform, "Spine2") ?? Bone(go.transform, "Spine1") ?? Bone(go.transform, "Spine") ?? BoneLike(go.transform, "chest") ?? BoneLike(go.transform, "spine");
            GameObject glow = new GameObject(GlowChild);
            if (chest != null)
            {
                glow.transform.SetParent(chest, false);
                glow.transform.localPosition = Vector3.zero;
            }
            else
            {
                CapsuleCollider capsule = go.GetComponent<CapsuleCollider>();
                glow.transform.SetParent(go.transform, false);
                glow.transform.localPosition = new Vector3(0f, capsule != null ? capsule.height * 0.65f : 1.4f, 0.25f);
            }
            Light light = glow.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            Plugin.Debug(who + "'s glow on " + (chest != null ? chest.name : "their root"));
        }

        internal static Transform Bone(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        // A bone whose name has this in it (rigs other than the humanoid one name theirs their own way):
        // the last one in the hierarchy, the highest up a spine.
        static Transform BoneLike(Transform root, string part)
        {
            Transform found = null;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name.IndexOf(part, System.StringComparison.OrdinalIgnoreCase) >= 0 && t.GetComponent<Renderer>() == null) found = t;
            return found;
        }

        // A networked light that shows for a moment and fades (a mark on the ground, a last glow).
        internal static void RegisterLight(string name, Color color, float range, float intensity, float seconds)
        {
            if (PrefabManager.Instance.GetPrefab(name) != null) return;
            GameObject go = PrefabManager.Instance.CreateEmptyPrefab(name, true);
            // CreateEmptyPrefab makes a cube; only the light should show.
            Object.DestroyImmediate(go.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(go.GetComponent<MeshFilter>());
            Object.DestroyImmediate(go.GetComponent<Collider>());
            Light light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            go.AddComponent<FadingLight>();
            TimedDestruction timed = go.AddComponent<TimedDestruction>();
            timed.m_timeout = seconds;
            timed.m_triggerOnAwake = true;
            PrefabManager.Instance.AddPrefab(new Jotunn.Entities.CustomPrefab(go, false));
        }

        // A game projectile thrown for one of our bosses leaves nothing to pick up where it lands: our bosses leave only
        // their piece of the tale (2.4.0, the user's: Hafdís's feathers left a Celestial feather). After its Setup.
        static readonly HashSet<string> told = new HashSet<string>();

        internal static void NoLoot(GameObject go)
        {
            Projectile p = go != null ? go.GetComponent<Projectile>() : null;
            if (p == null) return;
            List<string> gone = new List<string>();
            if (p.m_respawnItemOnHit || p.m_spawnItem != null) gone.Add("its item");
            p.m_respawnItemOnHit = false;
            p.m_spawnItem = null;
            if (Loot(p.m_spawnOnHit)) { gone.Add(p.m_spawnOnHit.name); p.m_spawnOnHit = null; }
            if (p.m_randomSpawnOnHit != null)
                for (int i = p.m_randomSpawnOnHit.Count - 1; i >= 0; i--)
                    if (Loot(p.m_randomSpawnOnHit[i])) { gone.Add(p.m_randomSpawnOnHit[i].name); p.m_randomSpawnOnHit.RemoveAt(i); }
            string name = go.name.Replace("(Clone)", "");
            if (told.Add(name)) Plugin.Debug(name + ": " + (gone.Count > 0 ? "leaves nothing behind now (was: " + string.Join(", ", gone.ToArray()) + ")" : "left nothing behind anyway"));
        }

        // ... and every projectile one of our bosses throws by the game's own attacks too (Hafdís keeps the Fallen
        // Valkyrie's own, whose feathers may be among them: Fable's review, 2026-12-14). Never skips the game's own.
        [HarmonyPatch(typeof(Projectile), "Setup")]
        static class NoLootOfOurs
        {
            static void Postfix(Projectile __instance, Character owner)
            {
                if (owner != null && PovCompat.IsOurs(owner)) NoLoot(__instance.gameObject);
            }
        }

        static bool Loot(GameObject thing)
        {
            return thing != null && (thing.GetComponentInChildren<ItemDrop>(true) != null || thing.GetComponentInChildren<Pickable>(true) != null ||
                thing.GetComponentInChildren<CharacterDrop>(true) != null || thing.GetComponentInChildren<DropOnDestroyed>(true) != null);
        }

        internal static void Effect(string name, Vector3 at)
        {
            GameObject fx = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(name) : null;
            if (fx != null) Object.Instantiate(fx, at, Quaternion.identity);
        }

        // A vanilla effect shown only here, on this client, following parent (its networking left out, so
        // it doesn't linger in the world after the boss is gone).
        internal static GameObject LocalEffect(string name, Transform parent)
        {
            GameObject prefab = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(name) : null;
            if (prefab == null) return null;
            ZNetView.m_forceDisableInit = true;
            GameObject go;
            try { go = Object.Instantiate(prefab, parent.position, parent.rotation, parent); }
            finally { ZNetView.m_forceDisableInit = false; }
            foreach (ZSyncTransform sync in go.GetComponentsInChildren<ZSyncTransform>(true)) Object.DestroyImmediate(sync);
            foreach (ZNetView view in go.GetComponentsInChildren<ZNetView>(true)) Object.DestroyImmediate(view);
            foreach (TimedDestruction timed in go.GetComponentsInChildren<TimedDestruction>(true)) Object.DestroyImmediate(timed);
            return go;
        }

        // A thing of ours that hurts, set up as the boss's own: it spares the boss and its side.
        internal static void Spawn(string name, Vector3 at, Character owner)
        {
            GameObject prefab = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(name) : null;
            if (prefab == null) return;
            GameObject go = Object.Instantiate(prefab, at, Quaternion.identity);
            foreach (Aoe aoe in go.GetComponentsInChildren<Aoe>(true))
                aoe.Setup(owner, Vector3.zero, -1f, null, null, null);
        }

        // A clone of a vanilla area hurt with nothing of its own to see, dealing what we say.
        internal static void RegisterHurt(string name, string baseName, HitData.DamageTypes damage, float radius, float push)
        {
            if (PrefabManager.Instance.GetPrefab(name) != null || PrefabManager.Instance.GetPrefab(baseName) == null) return;
            GameObject go = PrefabManager.Instance.CreateClonedPrefab(name, baseName);
            foreach (ParticleSystem ps in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.EmissionModule emission = ps.emission;
                emission.enabled = false;
                if (ps.gameObject != go) ps.gameObject.SetActive(false);
            }
            foreach (Light light in go.GetComponentsInChildren<Light>(true)) light.enabled = false;
            foreach (Aoe aoe in go.GetComponentsInChildren<Aoe>(true))
            {
                if (radius > 0f)
                {
                    Plugin.Debug(name + " from " + baseName + ": its reach was " + aoe.m_radius + " m, now " + radius + " m");
                    aoe.m_radius = radius;
                }
                aoe.m_damage = damage;
                aoe.m_damagePerLevel = new HitData.DamageTypes();
                if (push > 0f) aoe.m_attackForce = push;
                aoe.m_hitFriendly = false;
                aoe.m_hitOwner = false;
                aoe.m_useAttackSettings = false;
            }
            PrefabManager.Instance.AddPrefab(new Jotunn.Entities.CustomPrefab(go, false));
        }

        static readonly int groundMask = LayerMask.GetMask("Default", "static_solid", "terrain", "piece");

        // The ground under a point (islet ground is a mesh, not terrain), or null if there's only water.
        internal static Vector3? Ground(Vector3 p)
        {
            RaycastHit hit;
            if (!Physics.Raycast(p + Vector3.up * 8f, Vector3.down, out hit, 20f, groundMask)) return null;
            float water = ZoneSystem.instance != null ? ZoneSystem.instance.m_waterLevel : 30f;
            if (hit.point.y < water + 0.2f) return null;
            return hit.point;
        }

        static BossFight FightOf(Character character)
        {
            return character != null ? character.GetComponent<BossFight>() : null;
        }

        static readonly System.Reflection.FieldInfo attackCharacter = AccessTools.Field(typeof(Attack), "m_character");

        [HarmonyPatch(typeof(Attack), "Start")]
        static class AttackStartPatch
        {
            static void Postfix(Humanoid character, bool __result)
            {
                if (!__result) return;
                BossFight fight = FightOf(character);
                if (fight != null) fight.AttackStarted();
            }
        }

        [HarmonyPatch(typeof(Attack), "OnAttackTrigger")]
        static class AttackTriggerPatch
        {
            static void Postfix(Attack __instance)
            {
                if (attackCharacter == null) return;
                BossFight fight = FightOf(attackCharacter.GetValue(__instance) as Character);
                if (fight != null) fight.AttackLanded();
            }
        }

        // Our status effects' names sit a little higher over their icons, clear of them (a long name like
        // "Grímr's Frost" otherwise touches the icon). The list's rows are reused, so others are put back.
        static readonly System.Reflection.FieldInfo hudRows = AccessTools.Field(typeof(Hud), "m_statusEffects");
        static readonly System.Type textType = AccessTools.TypeByName("TMPro.TMP_Text");
        static readonly System.Collections.Generic.Dictionary<int, Vector2> namePlaces = new System.Collections.Generic.Dictionary<int, Vector2>();
        const float NameRaise = 5f, NameScale = 0.72f;
        static readonly System.Reflection.PropertyInfo autoSize = textType != null ? AccessTools.Property(textType, "enableAutoSizing") : null;
        static readonly System.Reflection.PropertyInfo fontSize = textType != null ? AccessTools.Property(textType, "fontSize") : null;
        static readonly System.Reflection.PropertyInfo fontSizeMax = textType != null ? AccessTools.Property(textType, "fontSizeMax") : null;
        static readonly System.Collections.Generic.Dictionary<int, float> nameSizes = new System.Collections.Generic.Dictionary<int, float>();

        // A name's size: ours one fixed size (a share of the largest the game would give it), the game's
        // own sized to fit as it does.
        static void Size(Component text, bool ours)
        {
            if (autoSize == null || fontSize == null || fontSizeMax == null) return;
            int id = text.GetInstanceID();
            if (!nameSizes.ContainsKey(id))
            {
                bool auto = (bool)autoSize.GetValue(text, null);
                nameSizes[id] = auto ? (float)fontSizeMax.GetValue(text, null) : (float)fontSize.GetValue(text, null);
                nameAuto[id] = auto;
                nameFixed[id] = (float)fontSize.GetValue(text, null);
            }
            if (ours)
            {
                autoSize.SetValue(text, false, null);
                fontSize.SetValue(text, nameSizes[id] * NameScale, null);
            }
            else
            {
                autoSize.SetValue(text, nameAuto[id], null);
                if (!nameAuto[id]) fontSize.SetValue(text, nameFixed[id], null);
            }
        }

        static readonly System.Collections.Generic.Dictionary<int, bool> nameAuto = new System.Collections.Generic.Dictionary<int, bool>();
        static readonly System.Collections.Generic.Dictionary<int, float> nameFixed = new System.Collections.Generic.Dictionary<int, float>();

        [HarmonyPatch(typeof(Hud), "UpdateStatusEffects")]
        static class StatusNamePatch
        {
            static void Postfix(Hud __instance, System.Collections.Generic.List<StatusEffect> statusEffects)
            {
                if (hudRows == null || textType == null || statusEffects == null) return;
                System.Collections.Generic.List<RectTransform> rows = hudRows.GetValue(__instance) as System.Collections.Generic.List<RectTransform>;
                if (rows == null) return;
                for (int i = 0; i < rows.Count && i < statusEffects.Count; i++)
                {
                    Component text = Text(rows[i]);
                    RectTransform place = text != null ? text.transform as RectTransform : null;
                    if (place == null) continue;
                    int id = place.GetInstanceID();
                    Vector2 home;
                    if (!namePlaces.TryGetValue(id, out home)) { home = place.anchoredPosition; namePlaces[id] = home; }
                    bool ours = Ours(statusEffects[i]);
                    place.anchoredPosition = ours ? home + new Vector2(0f, NameRaise) : home;
                    // Ours run long ("Denizin çocuğu"). The game sizes each name to fit, so a longer one came out
                    // smaller than its neighbour: ours all get one fixed, smaller size instead. (Set as a row
                    // turns ours or the game's again: nothing else changes it between.)
                    bool was;
                    if (!sizedOurs.TryGetValue(id, out was) || was != ours) { Size(text, ours); sizedOurs[id] = ours; }
                }
            }

            // (this runs every frame: each row's name found once, and whether an effect is ours told once)
            static readonly System.Collections.Generic.Dictionary<int, Component> rowTexts = new System.Collections.Generic.Dictionary<int, Component>();
            static readonly System.Collections.Generic.Dictionary<int, bool> oursById = new System.Collections.Generic.Dictionary<int, bool>();
            static readonly System.Collections.Generic.Dictionary<int, bool> sizedOurs = new System.Collections.Generic.Dictionary<int, bool>();

            static Component Text(RectTransform row)
            {
                if (row == null) return null;
                int id = row.GetInstanceID();
                Component text;
                if (rowTexts.TryGetValue(id, out text) && text != null) return text;
                text = row.GetComponentInChildren(textType);
                if (rowTexts.Count > 500) { rowTexts.Clear(); sizedOurs.Clear(); } // (rows made anew as the list's length changes)
                if (text != null) rowTexts[id] = text;
                return text;
            }

            static bool Ours(StatusEffect effect)
            {
                if (effect == null) return false;
                int id = effect.GetInstanceID();
                bool ours;
                if (oursById.TryGetValue(id, out ours)) return ours;
                if (oursById.Count > 2000) oursById.Clear(); // (each effect given is a copy of its own)
                ours = effect.name.StartsWith("IoV_SE_", System.StringComparison.Ordinal);
                oursById[id] = ours;
                return ours;
            }
        }

        // A keeper falls (on the client that ran it): its own end, beside the game's own death.
        [HarmonyPatch(typeof(Character), "OnDeath")]
        static class FallPatch
        {
            static void Prefix(Character __instance)
            {
                BossFight fight = FightOf(__instance);
                if (fight == null) return;
                try { fight.Fallen(); }
                catch (System.Exception e) { Plugin.Log.LogWarning(__instance.name + "'s end: " + e.Message); }
            }
        }

        // A creature let go by a fallen keeper's curse: it dies its own way. Where this client runs it, its
        // health simply runs out (no damage number over it); elsewhere a blow just big enough, sent to
        // whoever runs it.
        internal static void LetGo(Character c)
        {
            if (c == null || c.IsDead()) return;
            ZNetView view = c.GetComponent<ZNetView>();
            if (view != null && view.IsValid() && view.IsOwner()) { c.SetHealth(0f); return; }
            HitData end = new HitData();
            end.m_damage.m_damage = c.GetHealth() + 1f;
            end.m_point = c.transform.position;
            c.Damage(end);
        }

        // A networked mark that shows a beam of light from the sky on every client, then goes.
        internal static void RegisterBeam(string name, float seconds, float width, float fade)
        {
            if (PrefabManager.Instance.GetPrefab(name) != null) return;
            GameObject go = PrefabManager.Instance.CreateEmptyPrefab(name, true);
            Object.DestroyImmediate(go.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(go.GetComponent<MeshFilter>());
            Object.DestroyImmediate(go.GetComponent<Collider>());
            BeamHere beam = go.AddComponent<BeamHere>();
            beam.seconds = seconds;
            beam.width = width;
            beam.fade = fade;
            TimedDestruction timed = go.AddComponent<TimedDestruction>();
            timed.m_timeout = seconds + 1f;
            timed.m_triggerOnAwake = true;
            PrefabManager.Instance.AddPrefab(new Jotunn.Entities.CustomPrefab(go, false));
        }

        // A keeper's blow being dealt (on the client that runs it): its own touch (frost, a drain...).
        [HarmonyPatch(typeof(Character), "Damage")]
        static class DealPatch
        {
            static void Prefix(Character __instance, HitData hit)
            {
                if (hit == null) return;
                BossFight fight = FightOf(hit.GetAttacker());
                if (fight == null) return;
                float scale = fight.HurtScale(hit);
                if (!Mathf.Approximately(scale, 1f)) hit.m_damage.Modify(scale);
                fight.Dealing(__instance, hit);
            }
        }
    }

    // Shows a beam of light from the sky here, on this client, when it comes into the world (RegisterBeam).
    class BeamHere : MonoBehaviour
    {
        internal float seconds = 6f, width = 0.8f, fade = 1.5f;

        void Start()
        {
            LightBeam.Over(transform.position, seconds, width, 0.3f, fade, true); // there at once, with the fall
        }
    }

    // A keeper's fight in stages by health. Each keeper says what its stages are and what they do.
    abstract class BossFight : MonoBehaviour
    {
        protected Character body;
        protected ZNetView nview;
        protected Light glow;
        protected float walkSpeed, runSpeed;
        int seenStage = -1;
        float nextStageAllowed;
        protected virtual float StageGap { get { return 10f; } }

        protected abstract string StageKey { get; }
        protected abstract float[] Thresholds { get; } // health left at which stage 1, 2... begin
        protected virtual string LineFor(int stage) { return null; }

        protected virtual void Awake()
        {
            body = GetComponent<Character>();
            nview = GetComponent<ZNetView>();
            Transform t = BossKit.Bone(transform, BossKit.GlowChild);
            glow = t != null ? t.GetComponent<Light>() : null;
            if (body != null) { walkSpeed = body.m_speed; runSpeed = body.m_runSpeed; }
        }

        protected int Stage
        {
            get { return nview != null && nview.IsValid() ? nview.GetZDO().GetInt(StageKey, 0) : 0; }
        }

        void Update()
        {
            if (body == null || nview == null || !nview.IsValid()) return;
            int stage = Stage;
            if (seenStage < 0) seenStage = stage; // came into view mid-fight: no words for what's past
            else if (stage != seenStage)
            {
                seenStage = stage;
                string line = LineFor(stage);
                if (line != null) Say(line);
            }
            Everywhere(stage);
            if (!nview.IsOwner() || body.IsDead()) return;
            float[] thresholds = Thresholds;
            if (stage < thresholds.Length && body.GetHealthPercentage() <= thresholds[stage] && Time.time >= nextStageAllowed)
            {
                stage++;
                nextStageAllowed = Time.time + StageGap; // a heavy blow doesn't run two stages into one
                nview.GetZDO().Set(StageKey, stage);
                Plugin.Debug(name + ": stage " + stage + " at " + Mathf.RoundToInt(body.GetHealthPercentage() * 100f) + "% health");
                Begin(stage);
            }
            Run(stage);
        }

        // On every client, every frame: the looks of the stage.
        protected virtual void Everywhere(int stage) { }
        // On the client that runs it: a stage begins.
        protected virtual void Begin(int stage) { }
        // On the client that runs it, every frame.
        protected virtual void Run(int stage) { }
        // On the client that runs it: one of its attacks starts, or lands.
        internal virtual void AttackStarted() { }
        internal virtual void AttackLanded() { }
        // On the client that runs it: one of its blows is being dealt to target.
        internal virtual void Dealing(Character target, HitData hit) { }
        // How hard its own blows land next to the vanilla body's (a keeper with stars can hit far harder
        // than its tier's armour is made for).
        internal virtual float HurtScale(HitData hit) { return 1f; }
        // On the client that ran it: it falls. Its own glow goes out slowly where it fell (LastLight),
        // and whatever else it does.
        protected virtual string LastLight { get { return null; } }
        internal virtual void Fallen()
        {
            if (LastLight == null) return;
            GameObject prefab = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(LastLight) : null;
            if (prefab != null) Instantiate(prefab, glow != null ? glow.transform.position : transform.position + Vector3.up, Quaternion.identity);
        }

        protected bool Owner
        {
            get { return nview != null && nview.IsValid() && nview.IsOwner() && body != null && !body.IsDead(); }
        }

        protected bool Engaged()
        {
            BaseAI ai = body.GetBaseAI();
            return ai != null && (ai.IsAlerted() || ai.GetTargetCreature() != null);
        }

        protected Character Target(float range)
        {
            BaseAI ai = body.GetBaseAI();
            Character target = ai != null ? ai.GetTargetCreature() : null;
            if (target != null && !target.IsDead()) return target;
            return Engaged() ? Player.GetClosestPlayer(transform.position, range) : null;
        }

        protected bool LocalPlayerWithin(float range)
        {
            Player player = Player.m_localPlayer;
            return player != null && Vector3.Distance(player.transform.position, transform.position) < range;
        }

        protected void Say(string line)
        {
            if (Chat.instance == null || !LocalPlayerWithin(40f)) return;
            Chat.instance.SetNpcText(gameObject, Vector3.up * (body.GetHeight() + 0.6f), 40f, 7f, "", line, false);
        }

        // Faster on its feet (every client sets it: whoever runs it moves it).
        protected void Pace(float factor)
        {
            body.m_speed = walkSpeed * factor;
            body.m_runSpeed = runSpeed * factor;
        }

        // A storm over the fight, on this client. Only ever undoes its own, and leaves the weather alone
        // while the restless sea has it (the player carries a fragment).
        bool forcedStorm;

        protected void Storm(bool want)
        {
            EnvMan env = EnvMan.instance;
            Player player = Player.m_localPlayer;
            if (env == null || want == forcedStorm) return;
            if (want && player != null && Story.CarriesPiece(player)) return;
            forcedStorm = want;
            if (!want && player != null && Story.CarriesPiece(player)) return;
            env.SetForceEnvironment(want ? "ThunderStorm" : "");
            Plugin.Debug(name + "'s storm " + (want ? "comes" : "goes"));
        }

        protected virtual void OnDestroy()
        {
            Storm(false);
        }

        // The glow: a slow pulse, or a quicker, brighter one.
        protected void Shine(bool fierce, float baseIntensity, float baseRange)
        {
            if (glow == null) return;
            float pulse = Mathf.Sin(Time.time * (fierce ? 6f : 2f)) * 0.5f + 0.5f;
            glow.intensity = fierce ? baseIntensity * 1.8f + pulse * baseIntensity : baseIntensity * 0.8f + pulse * baseIntensity * 0.4f;
            glow.range = fierce ? baseRange * 1.6f : baseRange;
        }
    }
}
