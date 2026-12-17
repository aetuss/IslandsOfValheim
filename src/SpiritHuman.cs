using System.Collections.Generic;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.Rendering;

namespace IslandsOfValheim
{
    // A spirit of the Brim Folk in human form (the Valhalla arc): the player's own body, dressed and with hair
    // and beard, that stands or sits where it's put and does nothing else. Its looks are the game's own
    // (VisEquipment, as on a player); everything that makes a player a player is taken out. As a ghost, its
    // body and clothes are drawn see-through and pale, with a soft light about it.
    //
    // Its look and pose are kept in its ZDO, so every client shows the same spirit.
    class SpiritHuman : MonoBehaviour
    {
        internal const string PrefabName = "IoV_Spirit";

        // How a spirit is dressed. Items are prefab names (empty: none).
        internal class Look
        {
            internal int Model;              // 0 man, 1 woman
            internal string Hair = "", Beard = "", Helmet = "", Chest = "", Legs = "", Shoulder = "";
            internal Vector3 HairColor = new Vector3(0.6f, 0.45f, 0.3f);
            internal Vector3 SkinColor = Vector3.one;
            internal bool GhostHairColour; // (a ghost's hair in its own colour, not washed out: the echoes' Hafdís)
            // (how much of the ghost's pale blue is in it, and how see-through: Hafdís's as she was; the drowned
            // at the sea floor's hair and beards stood out too much so, 2.1.53: paler and fainter there)
            internal float GhostHairPale = 0.35f, GhostHairAlpha = 0.62f;
        }

        internal const int Stand = 0, Sit = 1;

        // How the ghost is drawn. The game leaves out the Standard shader's see-through kind, so these use the
        // shader Odin's light beam uses, which it does draw see-through. Soft: its clothes and face, washed pale
        // blue. Shade: a pale shape only. (Tried and dropped: a lit see-through shader, which the game hasn't, and
        // Unlit/DepthWrite for the depth twin, which paints colour too: they came out purple.)
        internal const int Solid = 0, GhostSoft = 1, GhostShade = 3;

        // Set before Instantiate: the next spirit made here takes these (its owner writes them to its ZDO).
        internal static Look NextLook;
        internal static int NextPose;
        internal static string NextSitAnimation = "";
        internal static int NextGhost = GhostSoft;
        internal static Color? NextTint; // (a local shade's own colour, and its glow's: Rán's daughters are sea-green)

        const string KeySet = "IoVSpirit.set", KeyPose = "IoVSpirit.pose", KeySitAnim = "IoVSpirit.sitanim", KeyGhost = "IoVSpirit.ghost";

        internal static void Register()
        {
            GameObject source = PrefabManager.Instance.GetPrefab("Player");
            if (source == null) { Plugin.Log.LogWarning("Spirits: no Player prefab"); return; }
            GameObject go = PrefabManager.Instance.CreateClonedPrefab(PrefabName, source);
            for (int pass = 0; pass < 6; pass++)
            {
                bool any = false;
                MonoBehaviour[] scripts = go.GetComponentsInChildren<MonoBehaviour>(true);
                for (int i = scripts.Length - 1; i >= 0; i--)
                {
                    if (scripts[i] is ZNetView || scripts[i] is VisEquipment) continue;
                    Object.DestroyImmediate(scripts[i]);
                    any = true;
                }
                if (!any) break;
            }
            foreach (Rigidbody body in go.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(body);
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c); // a ghost: walked through
            foreach (Animator animator in go.GetComponentsInChildren<Animator>(true)) animator.applyRootMotion = false;
            ZNetView nview = go.GetComponent<ZNetView>();
            nview.m_persistent = true;
            VisEquipment vis = go.GetComponent<VisEquipment>();
            if (vis != null) vis.m_playerComponent = null;
            go.AddComponent<SpiritHuman>();
            PrefabManager.Instance.AddPrefab(new CustomPrefab(go, false));
            Plugin.Log.LogInfo("Spirits: " + PrefabName + " made from the player's body (" + go.GetComponentsInChildren<Renderer>(true).Length + " renderers)");
        }

        ZNetView nview;
        VisEquipment vis;
        Animator animator;
        Light glow;
        int pose, ghost;
        internal int GhostStyle { get { return ghost; } } // (the story run's)
        Color? tint;
        string sitAnim = "";
        Look look; // a local one's (no ZDO)
        internal float walking; // how fast it walks now (m/s; 0: stands), for its legs
        readonly HashSet<Renderer> ghosted = new HashSet<Renderer>();
        float nextGhostCheck;

        void Awake()
        {
            nextGhostCheck = Time.time + 1f; // its clothes are put on first
            nview = GetComponent<ZNetView>();
            vis = GetComponent<VisEquipment>();
            animator = GetComponentInChildren<Animator>(true);
            if (animator != null) animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms; // unseen: not posed
            if (nview == null || nview.GetZDO() == null)
            {
                // Made here only (MakeLocal): nothing to share, everything from what was set.
                look = NextLook ?? new Look { Hair = "Hair3", Beard = "Beard5" };
                pose = NextPose;
                sitAnim = NextSitAnimation ?? "";
                ghost = NextGhost;
                tint = NextTint;
                NextLook = null; NextPose = Stand; NextSitAnimation = ""; NextGhost = GhostSoft; NextTint = null;
                Dress(look);
                if (ghost != Solid) AddGlow();
                return;
            }
            ZDO zdo = nview.GetZDO();
            if (nview.IsOwner() && !zdo.GetBool(KeySet, false))
            {
                zdo.Set(KeySet, true);
                zdo.Set(KeyPose, NextPose);
                zdo.Set(KeySitAnim, NextSitAnimation ?? "");
                zdo.Set(KeyGhost, NextGhost);
                Dress(NextLook ?? new Look { Hair = "Hair3", Beard = "Beard5" });
                NextLook = null; NextPose = Stand; NextSitAnimation = ""; NextGhost = GhostSoft;
            }
            NextTint = null;
            pose = zdo.GetInt(KeyPose, Stand);
            sitAnim = zdo.GetString(KeySitAnim, "");
            ghost = zdo.GetInt(KeyGhost, GhostSoft);
            if (ghost != Solid) AddGlow();
        }

        void Dress(Look look)
        {
            if (vis == null) return;
            vis.SetModel(look.Model);
            vis.SetSkinColor(look.SkinColor);
            vis.SetHairColor(look.HairColor);
            vis.SetHairItem(Hash(look.Hair));
            vis.SetBeardItem(Hash(look.Beard));
            vis.SetHelmetItem(Hash(look.Helmet));
            vis.SetChestItem(Hash(look.Chest));
            vis.SetLegItem(Hash(look.Legs));
            vis.SetShoulderItem(Hash(look.Shoulder), 0, 1);
        }

        static int Hash(string name) { return string.IsNullOrEmpty(name) ? 0 : name.GetStableHashCode(); }

        void AddGlow()
        {
            GameObject light = new GameObject("IoV_SpiritGlow");
            light.transform.SetParent(transform, false);
            light.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            glow = light.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = tint.HasValue ? new Color(tint.Value.r, tint.Value.g, tint.Value.b) : new Color(0.65f, 0.85f, 1f);
            glow.range = 3.5f;
            glow.intensity = tint.HasValue ? 0.35f : 0.9f; // (Kólga's lit her own top half paler than her skirt, 2.1.11)
            glowFull = glow.intensity;
            glow.shadows = LightShadows.None;
        }

        void Update()
        {
            Settle();
            Land();
            Clanging();
            if (animator == null || !animator.enabled) { if (ghost == Solid) return; }
            else
            {
                // (up at once: the player's body starts out as a player does coming into the world, sitting on
                // the ground and getting up; one made in front of you, as those come to watch Hafdís's bout, was
                // seen so)
                bool first = !up;
                if (first) { SetBool("wakeup", false); up = true; }
                // As a player on the ground, walking as fast as it's moved (or standing); seated if it was put on
                // a seat; standing as its weapons have it stand.
                SetBool("onGround", true);
                SetFloat("forward_speed", walking);
                SetFloat("sideway_speed", 0f);
                if (pose == Sit && sitAnim.Length > 0) SetBool(sitAnim, true);
                if (stance >= 0) { SetInt("statei", stance); SetFloat("statef", stance); }
                SetBool("blocking", blocking || Time.time < knockUntil);
                Emoting(first);
                // and its getting up played through at once, unseen: told to get up, the body still sat up
                // from the ground in front of you (1.10.111-118: the witnesses, the drowned at the ship), so it
                // comes already in its pose (standing, or seated if it was put on a seat)
                if (first) { animator.Update(2.5f); animator.Update(2.5f); }
            }
            if (ghost == Solid) return;
            // Unseen until it's dressed and made a ghost: no glimpse of a living man first.
            if (!shown)
                foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
                    if (r != null && !ghosted.Contains(r)) r.forceRenderingOff = true;
            // (its clothes come a little after it's made: looked over twice a second for a while, then left be;
            // a score of ghosts at the Brim Folk's feast went through all their parts twice a second for ever)
            if (Time.time >= nextGhostCheck && (ghostSince < 0f || Time.time - ghostSince < 10f))
            {
                nextGhostCheck = Time.time + 0.5f;
                if (ghostSince < 0f) ghostSince = Time.time;
                Ghostly();
                shown = true;
            }
        }

        bool shown, up;
        float ghostSince = -1f;

        // Dressed, a local one's looks never change again, but the game's VisEquipment would dress it anew every
        // frame (its colours, hair and beard looked up, every piece checked), for each of dozens of people. So
        // it's switched off once its clothes are on and, a ghost, made pale (Ghostly looks it over for 10 s).
        float settleAt = -1f;
        internal static bool KeepDressing; // (development: iov_perf, dressed every frame as before)

        void Settle()
        {
            if (KeepDressing || look == null || vis == null || !vis.enabled) return;
            if (settleAt < 0f) settleAt = Time.time + 8f;
            // (its capes told as they come, so none is seen blown about and then stilled at once)
            if (Time.time >= nextCapeLook) { nextCapeLook = Time.time + 0.5f; CapesSettleFar(); }
            if (Time.time < settleAt) return;
            if (ghost != Solid && (ghostSince < 0f || Time.time - ghostSince < 11f)) return;
            vis.enabled = false;
            CapesSettleFar();
        }

        // Most of the game's capes now are MagicaCloth (set up as VisEquipment puts them on), which Detail's
        // Unity Cloth list never sees: dozens of them blown about at any distance. Each is told, as it comes,
        // to settle by itself past the distance Detail stills the others at: the cloth's own distance culling,
        // which blends it back to its plain pose over its last few metres and stops working it there; it moves
        // again as you come near. Not a soft ghost's: its depth twin is a copy of the cape's mesh as the cloth
        // drew it, and wouldn't follow the plain one back.
        const float CapeStill = 14f, CapeFade = 0.2f;
        static bool magicaLooked;
        static System.Type magicaType;
        static System.Reflection.PropertyInfo magicaData;
        static System.Reflection.FieldInfo magicaCulling, cullingLength, cullingFade, sliderUse, sliderValue;
        static System.Reflection.MethodInfo magicaChanged;
        readonly HashSet<Component> capesTold = new HashSet<Component>();
        float nextCapeLook;

        void CapesSettleFar()
        {
            if (ghost == GhostSoft) return;
            if (!magicaLooked)
            {
                magicaLooked = true;
                foreach (System.Reflection.Assembly a in System.AppDomain.CurrentDomain.GetAssemblies())
                    if (a.GetName().Name == "MagicaClothV2") { magicaType = a.GetType("MagicaCloth2.MagicaCloth"); break; }
                if (magicaType != null)
                {
                    magicaData = magicaType.GetProperty("SerializeData");
                    magicaChanged = magicaType.GetMethod("SetParameterChange", System.Type.EmptyTypes);
                    magicaCulling = magicaData != null ? magicaData.PropertyType.GetField("cullingSettings") : null;
                    cullingLength = magicaCulling != null ? magicaCulling.FieldType.GetField("distanceCullingLength") : null;
                    cullingFade = magicaCulling != null ? magicaCulling.FieldType.GetField("distanceCullingFadeRatio") : null;
                    sliderUse = cullingLength != null ? cullingLength.FieldType.GetField("use") : null;
                    sliderValue = cullingLength != null ? cullingLength.FieldType.GetField("value") : null;
                }
                bool ready = magicaChanged != null && sliderUse != null && sliderValue != null && cullingFade != null;
                Plugin.Debug("Spirits: MagicaCloth capes " + (ready ? "settle past " + CapeStill + " m" : "left as they are (not found)"));
                if (!ready) magicaType = null;
            }
            if (magicaType == null) return;
            foreach (Component cape in GetComponentsInChildren(magicaType, true))
            {
                if (cape == null || capesTold.Contains(cape)) continue;
                try
                {
                    object data = magicaData.GetValue(cape, null);
                    object culling = data != null ? magicaCulling.GetValue(data) : null;
                    object length = culling != null ? cullingLength.GetValue(culling) : null;
                    if (length == null) continue;
                    sliderUse.SetValue(length, true);
                    sliderValue.SetValue(length, CapeStill);
                    cullingFade.SetValue(culling, CapeFade);
                    magicaChanged.Invoke(cape, null);
                    capesTold.Add(cape);
                }
                catch (System.Exception e) { Plugin.Debug("Spirits: a cape left as it is (" + e.Message + ")"); }
            }
        }

        // The game keeps a player's hair and beard from casting shadows when it's set to (VisEquipment, every
        // frame); with that switched off once dressed, Detail keeps them so itself.
        static readonly System.Reflection.FieldInfo hairWorn = HarmonyLib.AccessTools.Field(typeof(VisEquipment), "m_hairItemInstance");
        static readonly System.Reflection.FieldInfo beardWorn = HarmonyLib.AccessTools.Field(typeof(VisEquipment), "m_beardItemInstance");

        bool HairUnshadowed(Renderer r)
        {
            if (vis == null || !vis.m_disableHairShadows) return false;
            GameObject hair = hairWorn != null ? hairWorn.GetValue(vis) as GameObject : null;
            GameObject beard = beardWorn != null ? beardWorn.GetValue(vis) as GameObject : null;
            return (hair != null && r.transform.IsChildOf(hair.transform)) || (beard != null && r.transform.IsChildOf(beard.transform));
        }

        bool HairOrBeard(Renderer r)
        {
            if (vis == null) return false;
            GameObject hair = hairWorn != null ? hairWorn.GetValue(vis) as GameObject : null;
            GameObject beard = beardWorn != null ? beardWorn.GetValue(vis) as GameObject : null;
            return (hair != null && r.transform.IsChildOf(hair.transform)) || (beard != null && r.transform.IsChildOf(beard.transform));
        }

        // A ghost's own materials (made for it alone) go with it.
        readonly List<Material> made = new List<Material>();

        // How much of a ghost is still there (1: all; 0: faded away): its see-through colours and its glow. For
        // those that fade away as they go (Kólga into the sea; the echoes of the past).
        float fade = 1f, glowFull;
        readonly Dictionary<Material, float> fullAlpha = new Dictionary<Material, float>();

        // (Set on what each part really draws with now, every time it's called: VisEquipment, while still at work,
        // asks the body for its materials every frame, and the game hands it copies of ours, so 2.1.15 faded
        // materials no longer drawn: the body stayed as faint as it was at its first second, the fallen crew's
        // never showed at all, and as the echoes went their clothes and hair faded from a body that didn't. The
        // Fable read of 2026-11-22 found it.)
        float FullAlpha { get { return tint.HasValue ? tint.Value.a : ghost == GhostShade ? 0.32f : 0.42f; } }
        const float HairAlpha = 0.62f;

        bool fades; // (one of the scenes' ghosts, that come and go by Fade: Valhalla's crowd never does)

        internal void Fade(float k)
        {
            k = Mathf.Clamp01(k);
            fade = k;
            fades = true;
            foreach (Renderer r in ghosted)
            {
                if (r == null) continue;
                foreach (Material m in r.sharedMaterials)
                {
                    if (m == null || sprite == null || m.shader != sprite) continue;
                    // (its own, if it's one of ours still: a coloured hair's; else the ghost's)
                    float full;
                    float a = (fullAlpha.TryGetValue(m, out full) ? full : FullAlpha) * k;
                    Color c = m.color;
                    if (Mathf.Approximately(c.a, a)) continue;
                    c.a = a;
                    m.color = c;
                }
            }
            if (glow != null) glow.intensity = glowFull * k;
        }

        void OnDestroy()
        {
            // (and the copies the game made of ours, see Fade)
            foreach (Renderer r in ghosted)
                if (r != null)
                    foreach (Material m in r.sharedMaterials)
                        if (m != null && sprite != null && m.shader == sprite && !made.Contains(m)) Destroy(m);
            foreach (Material m in made) if (m != null) Destroy(m);
            made.Clear();
        }

        // The body's animator parameters, read once (they're the same for everyone; asking the animator for them
        // makes a new list of 170 each time, which, every frame for dozens of people, cost real frame rate).
        static Dictionary<string, AnimatorControllerParameterType> parameters;

        bool Has(string name, AnimatorControllerParameterType type)
        {
            if (parameters == null)
            {
                parameters = new Dictionary<string, AnimatorControllerParameterType>();
                foreach (AnimatorControllerParameter p in animator.parameters) parameters[p.name] = p.type;
            }
            AnimatorControllerParameterType t;
            return parameters.TryGetValue(name, out t) && t == type;
        }

        void SetBool(string name, bool value) { if (Has(name, AnimatorControllerParameterType.Bool)) animator.SetBool(name, value); }
        void SetFloat(string name, float value) { if (Has(name, AnimatorControllerParameterType.Float)) animator.SetFloat(name, value); }
        void SetInt(string name, int value) { if (Has(name, AnimatorControllerParameterType.Int)) animator.SetInteger(name, value); }

        // One of the player's emotes, held (the drowned on the sea floor: kneeling, sitting, in despair), as the game
        // plays them (Player.UpdateEmote): a lasting one by its bool, kept on; a one-time one by its trigger, played
        // again every so often.
        internal string emote = "";
        bool settle;
        static readonly HashSet<string> emoteMissing = new HashSet<string>();

        void Emoting(bool first)
        {
            if (string.IsNullOrEmpty(emote)) return;
            string param = "emote_" + emote;
            if (Has(param, AnimatorControllerParameterType.Bool))
            {
                animator.SetBool(param, true);
                if (settle) { settle = false; animator.Update(2.5f); animator.Update(2.5f); }
                return;
            }
            settle = false;
            if (Has(param, AnimatorControllerParameterType.Trigger))
            {
                // A one-time one (kneel, bow, despair) played once and held in its pose: played again every few
                // seconds, they knelt and got up in a blink now and then, near or far (2.1.53). Held by its own
                // loop if it has one; else stopped where the pose is (a ghost, still: kneeling, bowed, head in hands).
                if (emoteHeld) return;
                if (emoteTime < 0f)
                {
                    emoteIdle = animator.GetCurrentAnimatorStateInfo(0).fullPathHash;
                    animator.ResetTrigger("emote_stop");
                    animator.SetTrigger(param);
                    emoteTime = 0f;
                    // (the first time: into the pose at once, unseen)
                    if (first) for (int n = 0; n < 60 && !emoteHeld; n++) { animator.Update(0.1f); emoteTime += 0.1f; Holding(); }
                    return;
                }
                emoteTime += Time.deltaTime;
                Holding();
                return;
            }
            if (emoteMissing.Add(emote)) Plugin.Debug("Spirits: the body has no emote " + emote);
        }

        float emoteTime = -1f;
        int emoteIdle;
        bool emoteHeld;
        // (where in it each is held: kneeling down, the bow at its lowest, the head in the hands; guessed)
        static float HoldAt(string emote) { return emote == "bow" ? 0.9f : 1.8f; }

        void Holding()
        {
            if (animator.IsInTransition(0)) return;
            AnimatorStateInfo now = animator.GetCurrentAnimatorStateInfo(0);
            if (now.fullPathHash == emoteIdle)
            {
                if (emoteTime > 1.5f) emoteTime = -1f; // (never went into it: tried again)
                return;
            }
            if (now.loop)
            {
                emoteHeld = true;
                if (emoteMissing.Add("~" + emote)) Plugin.Debug("Spirits: emote " + emote + " held by its own loop");
                return;
            }
            if (emoteTime < HoldAt(emote)) return;
            animator.speed = 0f;
            emoteHeld = true;
            if (emoteMissing.Add("~" + emote)) Plugin.Debug("Spirits: emote " + emote + " held still at " + emoteTime.ToString("0.0") + " s (" + (now.normalizedTime * 100f).ToString("0") + "% in)");
        }

        internal void Trigger(string name)
        {
            if (animator != null && animator.enabled && Has(name, AnimatorControllerParameterType.Trigger)) animator.SetTrigger(name);
        }

        // ---- holding things, and using them ----

        int stance = -1;          // the weapon stance (statei/statef), as a Humanoid sets it from what it holds
        string attack = "";       // its weapon's swing
        int chain;                // in how many steps (a sword's three swings)
        internal bool blocking;

        ItemDrop.ItemData.SharedData rightShared, leftShared;

        // What it holds decides how it stands: the left hand's item (a shield) first, as the game does.
        internal void Holding(string right, string left)
        {
            ItemDrop.ItemData.SharedData r = Shared(right), l = Shared(left);
            rightShared = r;
            leftShared = l;
            if (l != null) stance = (int)l.m_itemType == 15 ? 6 : (int)l.m_animationState;
            else if (r != null) stance = (int)r.m_animationState;
            if (r != null && r.m_attack != null) { attack = r.m_attack.m_attackAnimation ?? ""; chain = r.m_attack.m_attackChainLevels; }
        }

        static ItemDrop.ItemData.SharedData Shared(string name)
        {
            if (string.IsNullOrEmpty(name) || ObjectDB.instance == null) return null;
            GameObject item = ObjectDB.instance.GetItemPrefab(name);
            ItemDrop drop = item != null ? item.GetComponent<ItemDrop>() : null;
            return drop != null ? drop.m_itemData.m_shared : null;
        }

        // One swing of its weapon (step n of its chain), with the weapon's own sounds: its swing as it starts,
        // its whoosh as it comes round, and as it lands either the guard's block (his shield, or his weapon
        // parrying) or, with no one in the way (a training dummy), the weapon's hit.
        internal void Strike(int n, SpiritHuman guard)
        {
            if (attack.Length == 0) return;
            Trigger(chain > 1 ? attack + (n % chain) : attack);
            if (!Near || rightShared == null || rightShared.m_attack == null) return;
            Sound(rightShared.m_attack.m_startEffect, Hand());
            swingLands = Time.time + 0.38f;
            swingGuard = guard;
        }

        float swingLands = -1f;
        SpiritHuman swingGuard;

        // Weapon knocked on shield, a moment from now (one watching a duel, cheering it on): the shield's own
        // sound when it's struck.
        // (times: how many knocks, each its own small while after the last, so no two of them keep time)
        internal void Clang(float after, int times = 1)
        {
            if (!Near || clangsLeft > 0) return;
            clangAt = Time.time + after;
            clangsLeft = times;
        }

        float clangAt = -1f, knockUntil = -1f;
        int clangsLeft;

        // Each knock: the shield brought up before him (the game's guard pose) and struck, then lowered again;
        // knocks far enough apart that it's seen coming down between them.
        void Clanging()
        {
            if (clangsLeft <= 0 || Time.time < clangAt) return;
            clangsLeft--;
            clangAt = Time.time + Random.Range(0.55f, 0.8f);
            knockUntil = Time.time + 0.32f;
            ItemDrop.ItemData.SharedData own = leftShared ?? rightShared;
            if (own != null) Sound(own.m_blockEffect, transform.position + Vector3.up * 1.2f + transform.forward * 0.4f);
        }

        void Land()
        {
            if (swingLands < 0f || Time.time < swingLands) return;
            swingLands = -1f;
            if (rightShared == null || rightShared.m_attack == null) return;
            Sound(rightShared.m_attack.m_triggerEffect, Hand());
            if (swingGuard != null)
            {
                ItemDrop.ItemData.SharedData guardsOwn = swingGuard.leftShared ?? swingGuard.rightShared;
                if (guardsOwn != null) Sound(guardsOwn.m_blockEffect, swingGuard.transform.position + Vector3.up * 1.2f + swingGuard.transform.forward * 0.4f);
            }
            else Sound(rightShared.m_hitEffect, transform.position + Vector3.up * 1.1f + transform.forward * 1.6f);
        }

        // A bite: the eating, and the game's own sound of it (a player's, when eating).
        internal void Eat()
        {
            Trigger("eat");
            if (!Near) return;
            if (eating == null)
            {
                GameObject player = PrefabManager.Instance.GetPrefab("Player");
                Humanoid body = player != null ? player.GetComponent<Humanoid>() : null;
                eating = body != null && body.m_consumeItemEffects != null ? body.m_consumeItemEffects : new EffectList();
            }
            Sound(eating, transform.position + Vector3.up * 1.4f);
        }

        static EffectList eating;

        // After a drink, now and then: the game's mead burp (heard close by only).
        internal void Burp()
        {
            if (!Near) return;
            GameObject burp = PrefabManager.Instance.GetPrefab("sfx_MeadBurp");
            if (burp != null) Object.Instantiate(burp, transform.position + Vector3.up * 1.5f, Quaternion.identity);
        }

        Vector3 Hand() { return transform.position + Vector3.up * 1.3f + transform.forward * 0.6f; }

        // Effects played here alone (they're the game's sounds and sparks, nothing in them is shared).
        static void Sound(EffectList effects, Vector3 at)
        {
            if (effects == null || effects.m_effectPrefabs == null || effects.m_effectPrefabs.Length == 0) return;
            effects.Create(at, Quaternion.identity);
        }

        bool Near { get { return detail >= 0 && detail <= 1; } }

        // ---- detail by distance (what keeps dozens of them cheap) ----

        readonly List<Renderer> parts = new List<Renderer>();
        readonly List<Cloth> capes = new List<Cloth>();
        float born = -1f, scanned;
        int detail = -1;
        internal bool keepMoving; // a walker: its legs keep going further off
        bool unseen;

        // Not drawn a while (another stands in his place: a watcher become a fighter in the ring's bout), kept as
        // he is (switched off, his animator would start again from the top, sitting up from the ground).
        internal bool Unseen
        {
            get { return unseen; }
            set
            {
                if (unseen == value) return;
                unseen = value;
                foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
                    if (r != null && !(r is ParticleSystemRenderer)) r.forceRenderingOff = value || detail == 3;
                foreach (Collider c in GetComponentsInChildren<Collider>(true)) if (c != null) c.enabled = !value;
            }
        }

        // Near: everything. Further: no shadows, capes not blown about. Far: its pose held still (the animator
        // off). Very far: not drawn at all. Ghosts (now a score of them at the Brim Folk's feast) alike, and
        // their glow only near.
        internal void Detail(float distance)
        {
            if (animator == null) return;
            if (ghost != Solid) { GhostDetail(distance); return; }
            if (born < 0f) born = Time.time;
            int want = distance < 14f ? 0 : distance < 38f ? 1 : distance < 70f ? 2 : 3;
            // its clothes come a moment after it's made: look again for a while
            bool rescan = Time.time - born < 6f && Time.time - scanned > 1f;
            if (want == detail && !rescan) return;
            if (rescan || parts.Count == 0)
            {
                scanned = Time.time;
                parts.Clear();
                capes.Clear();
                foreach (Renderer r in GetComponentsInChildren<Renderer>(true)) if (r != null && !(r is ParticleSystemRenderer)) parts.Add(r);
                foreach (Cloth c in GetComponentsInChildren<Cloth>(true)) capes.Add(c);
            }
            detail = want;
            foreach (Renderer r in parts)
            {
                if (r == null) continue;
                r.forceRenderingOff = want == 3 || unseen;
                r.shadowCastingMode = want == 0 && !HairUnshadowed(r) ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
            foreach (Cloth c in capes) if (c != null) c.enabled = want == 0;
            animator.enabled = want <= 1 || (keepMoving && want == 2);
        }

        void GhostDetail(float distance)
        {
            if (glow != null) glow.enabled = distance < 25f;
            int want = distance < 38f ? 1 : distance < 70f ? 2 : 3;
            if (want == detail || !shown) return; // (not before it's made pale: no glimpse of the living)
            detail = want;
            foreach (Renderer r in ghosted) if (r != null) r.forceRenderingOff = want == 3;
            bool was = animator.enabled;
            animator.keepAnimatorStateOnDisable = true;
            animator.enabled = want <= 1 || (keepMoving && want == 2);
            // (woken again while at an emote: straight back into it, unseen, not getting up and sitting down again
            // in front of you: the drowned at the sea floor were seen so, 2.1.52)
            if (!was && animator.enabled && !string.IsNullOrEmpty(emote)) settle = true;
        }

        // Every part of it (body, hair, beard, clothes: they come and go as VisEquipment builds them) drawn
        // see-through and pale.
        void Ghostly()
        {
            // (first: the body's picture is painted with them, before any material is made)
            Look4Shaders();
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || r is ParticleSystemRenderer || ghosted.Contains(r)) continue;
                ghosted.Add(r);
                r.forceRenderingOff = false;
                // The underwear's own little mesh: under clothes drawn see-through it would show white.
                if (r.name == "shorts") { r.enabled = false; continue; }
                Material[] mats = r.materials;
                // More materials than the mesh has parts draws its last part again, once per extra material:
                // solid, no one sees it; see-through, every layer thickens it.
                Mesh mesh = r is SkinnedMeshRenderer ? ((SkinnedMeshRenderer)r).sharedMesh
                    : r.GetComponent<MeshFilter>() != null ? r.GetComponent<MeshFilter>().sharedMesh : null;
                int parts = mesh != null ? Mathf.Max(1, mesh.subMeshCount) : mats.Length;
                if (mats.Length > parts) System.Array.Resize(ref mats, parts);
                for (int i = 0; i < mats.Length; i++)
                {
                    Material ghostly = GhostMaterial(mats[i], ghost, BodyTexture(mats[i]), tint);
                    if (ghostly != mats[i] && ghostly != null)
                    {
                        made.Add(ghostly);
                        if (tint.HasValue) ghostly.renderQueue = GhostQueue; // (after its depth twin)
                        if (look != null && look.GhostHairColour && HairOrBeard(r))
                        {
                            // (the game colours hair by a setting the see-through shader doesn't read: washed
                            // pale, Hafdís's read as no hair at all against the sky, 2.1.17)
                            // (and deeper and less see-through than the rest: pale gold at the ghost's 0.42 still
                            // read as a bare head, 2.1.18)
                            // (and not washed: its own picture in its own colour, near solid, as the living one in
                            // Valhalla has it: 2.1.19's washed gold still read as a bare scalp; the user wants her
                            // hair as it is there)
                            if (mats[i] != null && mats[i].HasProperty("_MainTex") && mats[i].mainTexture != null) ghostly.mainTexture = mats[i].mainTexture;
                            // (2.1.20's near-solid gold stood out too much from the pale ghost, the user said: a little
                            // of the ghost's pale blue in it, and more see-through)
                            Color own = new Color(look.HairColor.x * 0.88f, look.HairColor.y * 0.85f, look.HairColor.z * 0.8f);
                            Color hair = Color.Lerp(own, new Color(Wash.r, Wash.g, Wash.b), look.GhostHairPale);
                            ghostly.color = new Color(hair.r, hair.g, hair.b, look.GhostHairAlpha);
                            Plugin.Debug("Ghost hair: " + r.name + " in its own colour"); // (a score of lines on each arrival at the sea floor else)
                        }
                        fullAlpha[ghostly] = ghostly.color.a;
                        if (fade < 1f) { Color c = ghostly.color; c.a *= fade; ghostly.color = c; }
                    }
                    mats[i] = ghostly;
                }
                r.materials = mats;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                // (a coloured shade too: Kólga's robe, arms and body showed through each other, 2.1.10)
                // (not for hair or beard: their cards are mostly see-through, and a twin of the whole card hid
                // what was behind it)
                Renderer depth = fades && HairOrBeard(r) ? null : DepthTwin(r, mesh, parts, tint.HasValue ? GhostSoft : ghost);
                if (depth != null)
                {
                    ghosted.Add(depth);
                    if (depth.sharedMaterial != null) made.Add(depth.sharedMaterial);
                }
            }
        }

        // ---- how a ghost is drawn ----

        static bool looked;
        static Shader sprite, blend, invisible;
        // Ghosts are drawn after the world's other see-through things (water, smoke), so the depth their twins
        // write hides none of those behind them; twin first, then the ghost.
        const int TwinQueue = 3500, GhostQueue = 3501;
        static Material painter, washer;
        static readonly Dictionary<string, Texture> painted = new Dictionary<string, Texture>();
        static readonly Color Wash = new Color(0.62f, 0.82f, 1f, 0.4f); // the pale blue over everything it wears

        // Shader.Find misses some of what the game has loaded; this doesn't.
        static Shader Loaded(string name)
        {
            foreach (Shader s in Resources.FindObjectsOfTypeAll<Shader>())
                if (s != null && s.name == name && s.isSupported) return s;
            return null;
        }

        static void Look4Shaders()
        {
            if (looked) return;
            looked = true;
            sprite = Loaded("Sprites/Default");
            blend = Loaded("Legacy Shaders/Particles/Alpha Blended");
            invisible = Loaded("Unlit/Invis");
            Plugin.Debug("Spirits: shaders: see-through " + Name(sprite) + ", wash " + Name(blend) + ", depth " + Name(invisible));
        }

        static string Name(Shader s) { return s != null ? s.name : "none"; }

        static Material GhostMaterial(Material source, int style, Texture body, Color? tint = null)
        {
            if (source == null) return source;
            Look4Shaders();
            if (sprite == null) return source;
            Material m = new Material(sprite);
            if (style == GhostShade) // no clothes' pattern at all: a pale see-through shape (pale blue, or its own colour)
                m.color = tint ?? new Color(0.62f, 0.8f, 1f, 0.32f);
            else // its clothes and face, washed pale blue (or its own colour, more strongly), see-through
            {
                Texture texture = body != null ? body : source.HasProperty("_MainTex") ? source.mainTexture : null;
                m.mainTexture = Paint(texture != null ? texture : Texture2D.whiteTexture, true, tint);
                m.color = new Color(1f, 1f, 1f, tint.HasValue ? tint.Value.a : 0.42f);
            }
            m.renderQueue = style == GhostShade ? 3000 : GhostQueue;
            return m;
        }

        // Its own shape drawn first into the depth only (the game's invisible shader), so only its nearest side
        // is drawn see-through: the far side of its body and the arm behind it don't show through and thicken it.
        static Renderer DepthTwin(Renderer r, Mesh mesh, int parts, int style)
        {
            if (style != GhostSoft || invisible == null || mesh == null) return null;
            Material m = new Material(invisible);
            m.renderQueue = TwinQueue;
            Material[] mats = new Material[parts];
            for (int i = 0; i < parts; i++) mats[i] = m;
            GameObject twin = new GameObject("IoV_GhostDepth");
            twin.transform.SetParent(r.transform, false);
            Renderer made;
            SkinnedMeshRenderer skinned = r as SkinnedMeshRenderer;
            if (skinned != null)
            {
                SkinnedMeshRenderer s = twin.AddComponent<SkinnedMeshRenderer>();
                s.sharedMesh = skinned.sharedMesh;
                s.rootBone = skinned.rootBone;
                s.bones = skinned.bones;
                s.localBounds = skinned.localBounds;
                s.updateWhenOffscreen = skinned.updateWhenOffscreen;
                made = s;
            }
            else
            {
                twin.AddComponent<MeshFilter>().sharedMesh = mesh;
                made = twin.AddComponent<MeshRenderer>();
            }
            made.sharedMaterials = mats;
            made.shadowCastingMode = ShadowCastingMode.Off;
            made.receiveShadows = false;
            return made;
        }

        // A player's shirt and trousers aren't things of their own: the player's shader paints them over the
        // skin (_ChestTex, _LegsTex). The see-through shader can't, so for the body they're painted together
        // once, here, into one picture: skin, then trousers, then shirt.
        Texture BodyTexture(Material source)
        {
            if (source == null || !source.HasProperty("_ChestTex")) return null;
            ZDO zdo = nview != null ? nview.GetZDO() : null;
            if (zdo == null && look == null) return null;
            Texture skin = source.mainTexture;
            int model = zdo != null ? zdo.GetInt(ZDOVars.s_modelIndex, 0) : look.Model;
            if (vis != null && vis.m_models != null && model >= 0 && model < vis.m_models.Length && vis.m_models[model].m_baseMaterial != null
                && vis.m_models[model].m_baseMaterial.mainTexture != null)
                skin = vis.m_models[model].m_baseMaterial.mainTexture;
            if (skin == null) return null;
            Texture legs = ArmorTexture(zdo != null ? zdo.GetInt(ZDOVars.s_legItem, 0) : Hash(look.Legs), "_LegsTex");
            Texture chest = ArmorTexture(zdo != null ? zdo.GetInt(ZDOVars.s_chestItem, 0) : Hash(look.Chest), "_ChestTex");
            if (legs == null && chest == null) return skin;
            return Paint(skin, false, null, legs, chest);
        }

        static Texture ArmorTexture(int hash, string property)
        {
            if (hash == 0 || ObjectDB.instance == null) return null;
            GameObject item = ObjectDB.instance.GetItemPrefab(hash);
            ItemDrop drop = item != null ? item.GetComponent<ItemDrop>() : null;
            Material armor = drop != null ? drop.m_itemData.m_shared.m_armorMaterial : null;
            return armor != null && armor.HasProperty(property) ? armor.GetTexture(property) : null;
        }

        // Paints the layers over the base into a new picture (kept, so each picture is painted once). Washed:
        // pale blue laid over its colours alone, so what was see-through in it (hair's edges) stays so.
        static Texture Paint(Texture under, bool wash, Color? washWith, params Texture[] over)
        {
            // (a wash of its own colour: laid on more strongly, so the colour is the ghost's, its face and clothes
            // still to be made out under it)
            Color tone = washWith.HasValue ? new Color(washWith.Value.r, washWith.Value.g, washWith.Value.b, 0.7f) : Wash;
            string key = under.GetInstanceID() + (wash ? "w" + (washWith.HasValue ? ColorUtility.ToHtmlStringRGB(tone) : "") : "");
            foreach (Texture layer in over) key += "/" + (layer != null ? layer.GetInstanceID() : 0);
            Texture made;
            if (painted.TryGetValue(key, out made) && made != null) return made;
            if (wash && blend == null) return under;
            if (sprite == null) return under; // nothing to paint with
            // (2.3.2: nor on a server with no screen, where it would only be work for nothing)
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return under;
            int size = under.width; // as sharp as its sharpest layer (the skin's own picture is small)
            foreach (Texture layer in over) if (layer != null) size = Mathf.Max(size, layer.width);
            size = Mathf.Clamp(size, 16, 2048);
            int height = over.Length == 0 ? Mathf.Clamp(under.height, 16, 2048) : size;
            RenderTexture target = new RenderTexture(size, height, 0, RenderTextureFormat.ARGB32);
            target.Create();
            Graphics.Blit(under, target);
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = target;
            GL.PushMatrix();
            GL.LoadOrtho();
            foreach (Texture layer in over)
            {
                if (layer == null) continue;
                if (painter == null) painter = new Material(sprite);
                painter.mainTexture = layer;
                painter.color = Color.white;
                Quad(painter);
            }
            if (wash)
            {
                // The particle shader leaves the picture's see-through alone and doubles what it's given.
                if (washer == null) washer = new Material(blend);
                washer.mainTexture = Texture2D.whiteTexture;
                washer.SetColor("_TintColor", new Color(tone.r * 0.5f, tone.g * 0.5f, tone.b * 0.5f, tone.a * 0.5f));
                Quad(washer);
            }
            GL.PopMatrix();
            RenderTexture.active = before;
            painted[key] = target;
            return target;
        }

        static void Quad(Material m)
        {
            m.SetPass(0);
            GL.Begin(GL.QUADS);
            GL.Color(Color.white);
            GL.TexCoord2(0f, 0f); GL.Vertex3(0f, 0f, 0f);
            GL.TexCoord2(0f, 1f); GL.Vertex3(0f, 1f, 0f);
            GL.TexCoord2(1f, 1f); GL.Vertex3(1f, 1f, 0f);
            GL.TexCoord2(1f, 0f); GL.Vertex3(1f, 0f, 0f);
            GL.End();
        }

        // ---- made here only ----

        // A person (or ghost) that exists on this client alone: not saved, not sent to anyone, gone when it's
        // destroyed. For places where everyone works out the same people by themselves (Valhalla's: same
        // places, same looks, moving by the world's clock). A solid one gets a body you can't walk through.
        internal static SpiritHuman MakeLocal(Look look, int pose, string sitAnimation, int ghost, Transform under, Vector3 at, Quaternion turn,
            string rightHand = "", string leftHand = "")
        {
            GameObject prefab = PrefabManager.Instance.GetPrefab(PrefabName);
            if (prefab == null) return null;
            NextLook = look; NextPose = pose; NextSitAnimation = sitAnimation; NextGhost = ghost;
            GameObject go;
            ZNetView.m_forceDisableInit = true; // the game's own way of making a networked thing local (its build ghosts)
            try { go = Object.Instantiate(prefab, at, turn, under); }
            finally { ZNetView.m_forceDisableInit = false; }
            go.name = PrefabName + "_local";
            SpiritHuman person = go.GetComponent<SpiritHuman>();
            VisEquipment vis = go.GetComponent<VisEquipment>();
            if (vis != null)
            {
                if (rightHand.Length > 0) vis.SetRightItem(Hash(rightHand), 1);
                if (leftHand.Length > 0) vis.SetLeftItem(Hash(leftHand), 0, 1);
            }
            if (person != null) person.Holding(rightHand, leftHand);
            if (ghost == Solid)
            {
                CapsuleCollider body = go.AddComponent<CapsuleCollider>();
                bool seated = pose == Sit;
                body.center = seated ? new Vector3(0f, 0.45f, 0.1f) : new Vector3(0f, 0.95f, 0f);
                body.height = seated ? 1.3f : 1.9f;
                body.radius = 0.33f;
                go.layer = LayerMask.NameToLayer("character");
            }
            return person;
        }

        // Sat on a seat of the game's (a bench's, a throne's: its Chair read off the piece's own prefab, since the
        // copies have had their workings taken out), slid `along` the seat's own length for a second sitter.
        internal static SpiritHuman SitOn(Look look, Transform piece, float along, int ghost, Transform under, string rightHand = "")
        {
            if (piece == null) return null;
            string name = piece.name;
            int cut = name.IndexOf('(');
            if (cut >= 0) name = name.Substring(0, cut);
            GameObject prefab = PrefabManager.Instance.GetPrefab(name.Trim());
            Chair chair = prefab != null ? prefab.GetComponentInChildren<Chair>(true) : null;
            if (chair == null || chair.m_attachPoint == null) { Plugin.Debug("Spirits: " + piece.name + " has no seat"); return null; }
            Vector3 local = prefab.transform.InverseTransformPoint(chair.m_attachPoint.position);
            Quaternion turn = Quaternion.Inverse(prefab.transform.rotation) * chair.m_attachPoint.rotation;
            if (along != 0f) local += SeatAxis(prefab) * along;
            return MakeLocal(look, Sit, chair.m_attachAnimation, ghost, under, piece.TransformPoint(local), piece.rotation * turn, rightHand);
        }

        // A seat's long way, in its prefab's own space (its meshes measured there, so however the copy is turned).
        internal static Vector3 SeatAxis(GameObject prefab)
        {
            Bounds b = new Bounds();
            bool any = false;
            Matrix4x4 into = prefab.transform.worldToLocalMatrix;
            foreach (MeshFilter m in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                if (m.sharedMesh == null) continue;
                Bounds mb = m.sharedMesh.bounds;
                Matrix4x4 to = into * m.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                    Vector3 p = to.MultiplyPoint3x4(corner);
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
                    else b.Encapsulate(p);
                }
            }
            return b.size.x >= b.size.z ? Vector3.right : Vector3.forward;
        }

        // ---- the test (development builds): iov_spirits ----

        // In a row in front of you, left to right: the man solid (to compare), then the two ways of drawing a
        // ghost (soft, shade), then a woman seated on a bench (soft). The spirits a test made before,
        // near you, go first.
        internal static void SpawnTest(Terminal context)
        {
            Player player = Player.m_localPlayer;
            GameObject prefab = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(PrefabName) : null;
            if (player == null || prefab == null) { context.AddString("No spirit prefab."); return; }
            Vector3 p = player.transform.position, f = player.transform.forward, r = player.transform.right;
            f.y = 0f; f.Normalize(); r.y = 0f; r.Normalize();
            Quaternion facing = Quaternion.LookRotation(-f);

            int removed = 0;
            foreach (SpiritHuman old in Object.FindObjectsOfType<SpiritHuman>())
            {
                if (Vector3.Distance(old.transform.position, p) > 25f || old.nview == null || !old.nview.IsValid()) continue;
                old.nview.ClaimOwnership();
                { NetRelease.Children(old.gameObject); ZNetScene.instance.Destroy(old.gameObject); }
                removed++;
            }

            Look sailor = new Look { Hair = "Hair3", Beard = "Beard5", Helmet = SeafarerGear.Hat, Chest = SeafarerGear.Vest, Legs = SeafarerGear.Trousers, Shoulder = SeafarerGear.Cape };
            int[] styles = { Solid, GhostSoft, GhostShade };
            for (int i = 0; i < styles.Length; i++)
            {
                NextLook = sailor; NextPose = Stand; NextGhost = styles[i];
                Object.Instantiate(prefab, Ground(p + f * 4f + r * (i * 2.5f - 3.75f)), facing);
            }

            Look woman = new Look { Model = 1, Hair = "Hair12", Chest = SeafarerGear.Vest, Legs = SeafarerGear.Trousers, HairColor = new Vector3(0.85f, 0.75f, 0.55f) };
            GameObject bench = ZNetScene.instance.GetPrefab("piece_bench01");
            Chair chair = bench != null ? bench.GetComponentInChildren<Chair>(true) : null;
            if (bench != null && chair != null && chair.m_attachPoint != null)
            {
                Vector3 at = Ground(p + f * 4f + r * 4f);
                Quaternion turn = Quaternion.LookRotation(-f);
                Object.Instantiate(bench, at, turn);
                Vector3 seat = at + turn * bench.transform.InverseTransformPoint(chair.m_attachPoint.position);
                Quaternion seatRot = turn * (Quaternion.Inverse(bench.transform.rotation) * chair.m_attachPoint.rotation);
                NextLook = woman; NextPose = Sit; NextSitAnimation = chair.m_attachAnimation; NextGhost = GhostSoft;
                Object.Instantiate(prefab, seat, seatRot);
                Plugin.Log.LogInfo("Spirits: seated on piece_bench01 with " + chair.m_attachAnimation);
            }
            else context.AddString("No bench with a seat found.");

            context.AddString("Spirits (" + removed + " old ones removed), left to right: solid, soft, shade, and seated on a bench (soft).");
        }

        static Vector3 Ground(Vector3 p)
        {
            if (ZoneSystem.instance != null) p.y = ZoneSystem.instance.GetSolidHeight(p);
            return p;
        }
    }
}
