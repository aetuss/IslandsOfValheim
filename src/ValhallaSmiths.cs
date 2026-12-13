using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;

namespace IslandsOfValheim
{
    // Eitri and Brokkr, the dwarf smiths (Skáldskaparmál: they made Gullinbursti, Draupnir and Mjölnir, Brokkr
    // at the bellows, Loki as a fly stinging him), at their forge west of the einherjar's yard: Eitri hammering at
    // the anvil, Brokkr at the bellows (the forge's fire flares as he works them). Short and broad (the player's
    // body, squat), long-bearded. Ask Eitri for dwarf-work (DwarfWork): once a day.
    partial class ValhallaPeople
    {
        SpiritHuman eitri, brokkr;
        readonly List<Light> forgeFire = new List<Light>();
        readonly List<float> forgeFireWas = new List<float>();
        long smithBeat = long.MinValue;
        float flareAt = -1f;
        static GameObject clang;
        float clangAt = -1f;

        // a dwarf: short, the same all over (stretched wider than tall, 2.0.25-2.0.27, his head was too, his face
        // squashed flat and broad: the user saw it was wrong; and he looked sunk to the knees)
        static readonly Vector3 Squat = Vector3.one * 0.84f;

        void Smiths()
        {
            Vector2 c = IsletBuilder.Smithy;
            // each by his own work, put by its real size (2.0.25 put them by a guess: Brokkr's head was in the
            // bellows; 2.0.26 had them back to back): Eitri just west of the smith's anvil, facing it; Brokkr just
            // east of the bellows (on the floor's side of them), facing them; and wherever that comes out, never off the
            // floor (2.0.27-2.0.29 had him west of them, hidden behind their frame; 2.0.30-2.0.31 north of them, off the
            // floor's edge and among the works on show: the user)
            Vector2 anvil = c + IsletBuilder.SmithAnvil, bellows = c + IsletBuilder.SmithBellows;
            Vector2 eitriAt = new Vector2(anvil.x - 1f, anvil.y), brokkrAt = new Vector2(bellows.x + 1f, bellows.y);
            Vector3 lo, hi;
            if (Box("forge_ext4", out lo, out hi)) eitriAt = new Vector2(lo.x - 0.45f, (lo.z + hi.z) * 0.5f);
            if (Box("forge_ext1", out lo, out hi)) brokkrAt = new Vector2(hi.x + 0.45f, (lo.z + hi.z) * 0.5f);
            brokkrAt = OnFloor(brokkrAt, c);
            eitriAt = OnFloor(eitriAt, c);
            eitri = Stand(new SpiritHuman.Look
            {
                Hair = "Hair5", Beard = "Beard10", HairColor = new Vector3(0.55f, 0.28f, 0.14f), SkinColor = Vector3.one * 0.9f,
                Chest = "ArmorLeatherChest", Legs = "ArmorLeatherLegs",
            }, new Vector3(eitriAt.x, 0f, eitriAt.y), Vector3.right, 4f, SmithHammer());
            brokkr = Stand(new SpiritHuman.Look
            {
                Hair = "Hair17", Beard = "Beard12", // (Neat Braids: 2.0.25-2.0.29's Old One-Eye looked a strip on a bald head) HairColor = new Vector3(0.12f, 0.1f, 0.09f), SkinColor = Vector3.one * 0.88f,
                Chest = "ArmorRagsChest", Legs = "ArmorLeatherLegs",
            }, new Vector3(brokkrAt.x, 0f, brokkrAt.y), Vector3.left, 4f);
            foreach (SpiritHuman d in new[] { eitri, brokkr })
                if (d != null)
                {
                    d.transform.localScale = Vector3.Scale(d.transform.localScale, Squat);
                    Vector3 feet = transform.InverseTransformPoint(d.transform.position);
                    Plugin.Debug("Valhalla: " + (d == eitri ? "Eitri" : "Brokkr") + "'s feet at " + feet.ToString("F2") + ", the ground there " + IsletBuilder.SkyGround(feet.x, feet.z).ToString("F2"));
                }
            Speaks(eitri, ValhallaSpeaker.Eitri, 1.8f);
            Speaks(brokkr, ValhallaSpeaker.Brokkr, 1.8f);
            if (brokkr != null) BrokkrGoods.Store(brokkr.transform); // (his goods: the two sets of war-gear, once Starkaðr is beaten)
            // the forge's own fire (its lights), and one ring of hammer on iron for each blow
            forgeFire.Clear();
            forgeFireWas.Clear();
            foreach (Transform forge in Children("forge"))
            {
                foreach (Light l in forge.GetComponentsInChildren<Light>(true)) { forgeFire.Add(l); forgeFireWas.Add(l.intensity); }
                break;
            }
            if (clang == null)
                foreach (string name in new[] { "sfx_build_hammer_metal", "sfx_metal_blocked", "sfx_HammerHit" })
                    if ((clang = PrefabManager.Instance.GetPrefab(name)) != null) { Plugin.Debug("Valhalla: Eitri's anvil rings with " + name); break; }
            // Gullinbursti, Freyr's golden boar cast small, on his plinth by the north steps (the daises, Mjölnir and
            // Draupnir: IsletBuilder.SmithWorks), still as a casting, his bristles glowing
            Vector2 gb = c + IsletBuilder.GullinburstiAt;
            GameObject boar = Beast("Boar", new Vector3(gb.x, 0f, gb.y), Vector3.left, 4f, 0.8f, new Color(1f, 0.76f, 0.22f), "");
            if (boar != null)
            {
                boar.AddComponent<ValhallaWork>().token = "iov_gullinbursti";
                Gilded(boar);
                GameObject glow = new GameObject("IoV_GullinburstiGlow");
                glow.transform.SetParent(boar.transform, false);
                glow.transform.localPosition = Vector3.up * 0.8f;
                Light light = glow.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, 0.78f, 0.35f);
                light.range = 3f;
                light.intensity = 1.1f;
                light.shadows = LightShadows.None;
                StartCoroutine(Cast(boar));
            }
            Plugin.Debug("Valhalla: Eitri and Brokkr at their forge (" + forgeFire.Count + " lights in its fire)" + (boar != null ? ", Gullinbursti by it" : ""));
        }

        // Gold all over: his own coat's picture taken off and gold put in its place (2.0.29 only tinted it, and
        // over a boar's dark bristles the tint came out a dull brown).
        static void Gilded(GameObject go)
        {
            Color gold = new Color(1f, 0.74f, 0.25f);
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                r.SetPropertyBlock(null);
                Material[] mats = r.materials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    if (mats[i].HasProperty("_MainTex")) mats[i].SetTexture("_MainTex", Texture2D.whiteTexture);
                    if (mats[i].HasProperty("_Color")) mats[i].SetColor("_Color", gold);
                    if (mats[i].HasProperty("_Metallic")) mats[i].SetFloat("_Metallic", 0.8f);
                    if (mats[i].HasProperty("_Glossiness")) mats[i].SetFloat("_Glossiness", 0.7f);
                    if (mats[i].HasProperty("_EmissionColor")) { mats[i].EnableKeyword("_EMISSION"); mats[i].SetColor("_EmissionColor", gold * 0.15f); }
                }
                r.materials = mats;
            }
        }

        // A casting: held in the pose it stands in a moment after it's made.
        static System.Collections.IEnumerator Cast(GameObject beast)
        {
            yield return new WaitForSeconds(0.6f);
            if (beast == null) yield break;
            foreach (Animator a in beast.GetComponentsInChildren<Animator>(true)) a.speed = 0f;
        }

        // Eitri: three blows on the anvil, a breath, again, each ringing once as it lands (2.0.25-2.0.26 played the
        // forge's whole crafting sound with each blow: it went on after the blow was done, the user heard); Brokkr's bellows:
        // now and then the fire flares up and dies down.
        void Smithing(double now)
        {
            if (eitri != null)
            {
                long beat = (long)(now / 0.95);
                if (beat != smithBeat)
                {
                    smithBeat = beat;
                    int k = (int)(beat % 6);
                    if (k < 3)
                    {
                        eitri.Strike(k, null);
                        clangAt = Time.time + 0.38f; // (as the blow lands: SpiritHuman.Land)
                    }
                }
                if (clangAt > 0f && Time.time >= clangAt)
                {
                    clangAt = -1f;
                    if (clang != null && Near(eitri.transform.position, 30f))
                        Instantiate(clang, eitri.transform.position + eitri.transform.forward * 0.8f + Vector3.up * 0.9f, Quaternion.identity);
                }
            }
            if (forgeFire.Count == 0) return;
            long breath = (long)(now / 5.0);
            float t = (float)(now - breath * 5.0);
            // a pump: up over half a second, down over two
            float flare = t < 0.5f ? t / 0.5f : t < 2.5f ? 1f - (t - 0.5f) / 2f : 0f;
            for (int i = 0; i < forgeFire.Count; i++)
                if (forgeFire[i] != null) forgeFire[i].intensity = forgeFireWas[i] * (1f + 0.9f * flare);
        }

        // A hammer in his hand: the game's own (the builder's), if it swings; else an iron mace (a smith's hammer
        // to look at).
        static string SmithHammer()
        {
            foreach (string name in new[] { "Hammer", "MaceIron" })
            {
                GameObject item = ObjectDB.instance != null ? ObjectDB.instance.GetItemPrefab(name) : null;
                ItemDrop drop = item != null ? item.GetComponent<ItemDrop>() : null;
                Attack swing = drop != null ? drop.m_itemData.m_shared.m_attack : null;
                if (swing != null && !string.IsNullOrEmpty(swing.m_attackAnimation)) return name;
            }
            return "MaceIron";
        }

        // Kept on the forge's floor (its middle c), half a metre in from its edges.
        static Vector2 OnFloor(Vector2 at, Vector2 c)
        {
            float half = IsletBuilder.SmithyHalfSize - 0.5f;
            return new Vector2(Mathf.Clamp(at.x, c.x - half, c.x + half), Mathf.Clamp(at.y, c.y - half, c.y + half));
        }

        // One of the layout's pieces (the first so named), its box in this floor's space.
        bool Box(string name, out Vector3 lo, out Vector3 hi)
        {
            lo = hi = Vector3.zero;
            foreach (Transform piece in Children(name))
            {
                bool any = false;
                foreach (Renderer r in piece.GetComponentsInChildren<Renderer>())
                {
                    if (r is ParticleSystemRenderer) continue;
                    Bounds b = r.bounds;
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 p = transform.InverseTransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                        if (!any) { lo = hi = p; any = true; }
                        else { lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); }
                    }
                }
                Plugin.Debug("Valhalla: " + name + " from " + lo.ToString("F2") + " to " + hi.ToString("F2"));
                return any;
            }
            return false;
        }

        bool Near(Vector3 at, float within)
        {
            Player player = Player.m_localPlayer;
            return player != null && Vector3.Distance(player.transform.position, at) < within;
        }
    }

    // Dwarf-work: once a day Eitri mends what you have on and works it over: for half an hour your gear takes no
    // wear, and your weapons strike a tenth harder (the game's own status effect, its icon at the top of the
    // screen while it lasts).
    static class DwarfWork
    {
        const string Effect = "IoV_SE_DwarfWork", DayKey = "IoV_DwarfDay";
        const float Lasts = 900f; // (a quarter of an hour: the user, 2.0.25's half hour)
        static int hash;

        internal static void Register()
        {
            SE_Stats effect = SeafarerGear.Effect(Effect, "iov_dwarfwork", false);
            effect.m_ttl = Lasts;
            effect.m_modifyAttackSkill = Skills.SkillType.All;
            effect.m_damageModifier = 1.1f;
            foreach (string icon in new[] { "Hammer", "SledgeIron" })
            {
                GameObject item = PrefabManager.Instance.GetPrefab(icon);
                ItemDrop drop = item != null ? item.GetComponent<ItemDrop>() : null;
                if (drop == null || drop.m_itemData.m_shared.m_icons == null || drop.m_itemData.m_shared.m_icons.Length == 0) continue;
                effect.m_icon = drop.m_itemData.m_shared.m_icons[0];
                break;
            }
            hash = Effect.GetStableHashCode();
        }

        internal static void Give(Player player, ValhallaSpeaker eitri)
        {
            if (ValhallaGifts.UsedToday(player, DayKey)) { eitri.Say("$iov_eitri_later"); return; }
            ValhallaGifts.Use(player, DayKey);
            int mended = 0;
            foreach (ItemDrop.ItemData item in player.GetInventory().GetEquippedItems())
            {
                if (item == null || !item.m_shared.m_useDurability) continue;
                if (item.m_durability < item.GetMaxDurability()) mended++;
                item.m_durability = item.GetMaxDurability();
            }
            kept.Clear();
            SEMan effects = player.GetSEMan();
            if (effects != null) effects.AddStatusEffect(hash, true, 0, 0f, (short)0);
            eitri.Say("$iov_eitri_given");
            Plugin.Debug("Valhalla: dwarf-work for " + player.GetPlayerName() + " (" + mended + " mended)");
        }

        // While it lasts: whatever you have on keeps the wear it had (worn down by anything: a blow, a block,
        // building, being hit), checked every frame.
        static readonly Dictionary<ItemDrop.ItemData, float> kept = new Dictionary<ItemDrop.ItemData, float>();

        internal static void Tick()
        {
            Player player = Player.m_localPlayer;
            SEMan effects = player != null ? player.GetSEMan() : null;
            if (effects == null || hash == 0 || !effects.HaveStatusEffect(hash)) { if (kept.Count > 0) kept.Clear(); return; }
            foreach (ItemDrop.ItemData item in player.GetInventory().GetEquippedItems())
            {
                if (item == null || !item.m_shared.m_useDurability) continue;
                float had;
                if (!kept.TryGetValue(item, out had) || item.m_durability > had) kept[item] = item.m_durability;
                else if (item.m_durability < had) item.m_durability = had;
            }
        }

        // (development: iov_gifts ready)
        internal static void Ready(Player player) { player.m_customData.Remove(DayKey); }
    }

    // One of the smiths' works on show (Mjölnir, Draupnir, Gullinbursti): its name and what it is, when you look
    // at it. (Its field is public so the location's copy keeps it.)
    class ValhallaWork : MonoBehaviour, Hoverable
    {
        public string token = "";

        public string GetHoverText() { return Localization.instance.Localize("$" + token + "\n<color=#c8c8c8>$" + token + "_desc</color>"); }
        public string GetHoverName() { return Localization.instance.Localize("$" + token); }
        public float GetHoverOffset() { return 0f; }
    }

    // Turning slowly round its up (Draupnir over its pedestal).
    class Spin : MonoBehaviour
    {
        public float degrees = 20f;

        void Update() { transform.Rotate(Vector3.up, degrees * Time.deltaTime, Space.World); }
    }
}