using UnityEngine;

namespace IslandsOfValheim
{
    // Rán's price, step 5a: the choice, in Ægir's hall, once its scene is seen and with the Heart of the Sea on you
    // (the user's picks, 2026-11-24/25): give it to Rán (her alt use key), or, opening the hall's door to go out, take it
    // with you (keep). Each asks first, the game's own yes/no, and says it can't be undone. The world's keys
    // RanPrice.GaveKey / KeptKey hold what was chosen.
    static class RanChoice
    {
        // Whether this player can choose now: the hall's scene seen, nothing chosen, the Heart on them.
        internal static bool CanChoose(Player player)
        {
            return player != null && player == Player.m_localPlayer && Kolga.Done && !RanPrice.Chosen && RanPrice.Seen(player, AegirScene.SeenBase) &&
                Story.Has(player, Story.BrimHeart) && AegirScene.Instance != null;
        }

        // The game's yes/no, under the tale's name.
        internal static void Ask(string text, System.Action yes, System.Action no = null)
        {
            if (!UnifiedPopup.IsAvailable()) { Plugin.Log.LogWarning("Rán's price: no popup to ask with"); return; }
            UnifiedPopup.Push(new YesNoPopup("$iov_p3_page", text, () => { UnifiedPopup.Pop(); if (yes != null) yes(); }, () => { UnifiedPopup.Pop(); if (no != null) no(); }, true, true));
        }

        // To Rán (her alt use key): give it.
        internal static void Give(Player player)
        {
            if (!CanChoose(player) || AegirScene.Instance.Busy) return;
            Ask("$iov_p3_give_confirm", () =>
            {
                if (!CanChoose(player)) return;
                Story.Take(player, Story.BrimHeart);
                Story.Set(RanPrice.GaveKey);
                RanPrice.ChoseHere(true);
                Plugin.Log.LogInfo("Rán's price: the Heart of the Sea hung back on its hook (given)");
                AegirScene.Instance.Gave(player);
            });
        }

        // At the hall's door, opening it from inside: will you take it with you? (no: it stays shut; yes: are you
        // sure? then it's yours) Whether it asked (else the door opens as ever).
        internal static bool AskKeep(Player player)
        {
            if (!CanChoose(player) || AegirScene.Instance.Busy) return false;
            Ask("$iov_p3_keep_ask", () => Ask("$iov_p3_keep_confirm", () =>
            {
                if (!CanChoose(player)) return;
                Story.Set(RanPrice.KeptKey);
                RanPrice.ChoseHere(false);
                Story.AwakenHeart();
                Plugin.Log.LogInfo("Rán's price: the Heart of the Sea kept");
                AegirScene.Instance.Kept(player);
            }));
            return true;
        }

        // Each second (RanPrice): the Heart awake in a world where it was kept (and asleep in one where it wasn't);
        // the one you wear made anew so it's the awake one; its light about you.
        internal static void Tick(Player player)
        {
            bool kept = RanPrice.Kept; // (given wins, and this client's own choice before its key comes back)
            if (kept) Story.AwakenHeart(); else Story.SleepHeart();
            if (player == null) return;
            // (the page with the choice's own paragraph, whoever chose it and wherever you are)
            if (RanPrice.Chosen) RanPrice.WritePage(player);
            SEMan effects = player.GetSEMan();
            StatusEffect worn = effects != null && Story.HeartEffect != 0 ? effects.GetStatusEffect(Story.HeartEffect) : null;
            SE_Stats stats = worn as SE_Stats;
            if (stats != null && Mathf.Abs(stats.m_swimSpeedModifier - (Story.HeartAwake ? 0.5f : 0.3f)) > 0.01f)
            {
                effects.RemoveStatusEffect(Story.HeartEffect, true);
                effects.AddStatusEffect(Story.HeartEffect, true);
            }
            HeartLight.Keep(player, worn != null && Story.HeartAwake);
        }
    }

    // The empty hook in Ægir's hall (AegirHall.Hook puts it on it): while you can choose, hang the Heart on it.
    public class HallHook : MonoBehaviour, Hoverable, Interactable
    {
        public string GetHoverName() { return Localization.instance.Localize("$iov_p3_hook"); }
        public float GetHoverOffset() { return 0f; }

        public string GetHoverText()
        {
            return RanChoice.CanChoose(Player.m_localPlayer) ? Localization.instance.Localize("[<color=yellow><b>$KEY_Use</b></color>] $iov_p3_hook") : "";
        }

        public bool Interact(Humanoid user, bool hold, bool alt)
        {
            Player player = user as Player;
            if (hold || player == null || !RanChoice.CanChoose(player)) return false;
            RanChoice.Give(player);
            return true;
        }

        public bool UseItem(Humanoid user, ItemDrop.ItemData item) { return false; }
    }

    // The awake Heart's light about whoever wears it (this client's own player): soft, sea-green and gold.
    class HeartLight : MonoBehaviour
    {
        const string Name = "IoV_HeartLight";

        internal static void Keep(Player player, bool on)
        {
            Transform have = player.transform.Find(Name);
            if (on && have == null)
            {
                GameObject go = new GameObject(Name);
                go.transform.SetParent(player.transform, false);
                go.transform.localPosition = new Vector3(0f, 1.3f, 0.2f);
                Light light = go.AddComponent<Light>();
                light.type = LightType.Point;
                // (2.1.73's, range 9 at 1.1, couldn't be felt at all, the user said)
                light.color = new Color(0.78f, 1f, 0.86f);
                light.range = 16f;
                light.intensity = 2.6f;
                light.shadows = LightShadows.None;
                light.renderMode = LightRenderMode.ForcePixel; // (not dropped among brighter lights)
                go.AddComponent<HeartLight>();
            }
            else if (!on && have != null) Object.Destroy(have.gameObject);
        }
    }
}
