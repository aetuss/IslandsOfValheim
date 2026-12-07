using System.Collections.Generic;
using System.Text;
using HarmonyLib;

namespace IslandsOfValheim
{
    // The compendium's pages of ours, kept together (the user's, 2026-11-25: the game lists every page by its
    // title alone, ours scattered among its own): a folder for each part of the tale, opened and closed by choosing
    // it, its pages under it in the tale's own order. Its own page is a list of what's in it. The game's pages and
    // other mods' are left as they are.
    static class CompendiumFolders
    {
        static readonly string[] Titles = { "$iov_folder_part1", "$iov_folder_part2", "$iov_folder_part3" };

        // Each part's pages, in the tale's order (anything else of ours by its key: the third part's, or the second).
        static readonly string[][] Order =
        {
            new[]
            {
                "$iov_lore_brim", "$iov_lore_ketill", "$iov_lore_sigrun", "$iov_lore_ormr", "$iov_lore_dvergr", "$iov_lore_hafdis", "$iov_lore_light",
                "$iov_stone_harbour_label", "$iov_stone_ketill1_label", "$iov_stone_ketill2_label", "$iov_stone_ketill3_label",
                "$iov_stone_sigrun1_label", "$iov_stone_sigrun2_label", "$iov_stone_sigrun3_label",
                "$iov_stone_ormr1_label", "$iov_stone_ormr2_label", "$iov_stone_ormr3_label",
                "$iov_stone_hafdis1_label", "$iov_stone_hafdis2_label", "$iov_stone_hafdis3_label", "$iov_stone_hidden_label",
                "$iov_kept_page",
            },
            new[]
            {
                "$iov_t2_ketill_page", "$iov_t2_sigrun_page", "$iov_t2_ormr_page", "$iov_t2_grimr_page",
                "$iov_t3_page", "$iov_t4_page", "$iov_t5_page", "$iov_lore_scattered",
                "$iov_oath_page", "$iov_debt_page", "$iov_brimgifts_page", "$iov_blessing_page", "$iov_saga_page",
            },
            new[] { "$iov_p3_page" },
        };

        static readonly HashSet<int> open = new HashSet<int>(); // (for the game's session)
        static readonly Dictionary<TextsDialog.TextInfo, int> folders = new Dictionary<TextsDialog.TextInfo, int>();
        static bool refilling;

        static int Part(string key)
        {
            for (int p = 0; p < Order.Length; p++)
                if (System.Array.IndexOf(Order[p], key) >= 0) return p;
            // (the keys' beginnings only: whole keys are what the build's translation check looks for)
            const string Ours = "$iov_";
            if (key.StartsWith(Ours + "p3")) return 2;
            if (key.StartsWith(Ours + "stone") || key.StartsWith(Ours + "lore")) return 0;
            return 1;
        }

        static int Place(int part, string key)
        {
            int i = System.Array.IndexOf(Order[part], key);
            return i >= 0 ? i : 1000;
        }

        [HarmonyPatch(typeof(TextsDialog), "UpdateTextsList")]
        static class Gather
        {
            static void Postfix(List<TextsDialog.TextInfo> ___m_texts)
            {
                folders.Clear();
                Player player = Player.m_localPlayer;
                if (player == null || ___m_texts == null || Localization.instance == null) return;
                // ours, as the game lists them (its title and text in your language)
                var mine = new List<KeyValuePair<string, TextsDialog.TextInfo>>();
                var titles = new HashSet<string>();
                foreach (KeyValuePair<string, string> known in player.GetKnownTexts())
                {
                    string key = known.Key.Replace("\u0016", "");
                    if (!key.StartsWith("$iov_")) continue;
                    string topic = Localization.instance.Localize(key), text = Localization.instance.Localize(known.Value.Replace("\u0016", ""));
                    titles.Add(topic + "\n" + text);
                    mine.Add(new KeyValuePair<string, TextsDialog.TextInfo>(key, null));
                }
                if (mine.Count == 0) return;
                // taken out of the game's list (each the first entry with its title and text), where the first was
                int at = -1;
                var found = new Dictionary<string, TextsDialog.TextInfo>();
                for (int i = ___m_texts.Count - 1; i >= 0; i--)
                {
                    TextsDialog.TextInfo t = ___m_texts[i];
                    string both = t.m_topic + "\n" + t.m_text;
                    if (!titles.Contains(both)) continue;
                    found[both] = t;
                    ___m_texts.RemoveAt(i);
                    at = i;
                }
                if (at < 0) return;
                var parts = new List<KeyValuePair<string, TextsDialog.TextInfo>>[Titles.Length];
                for (int p = 0; p < parts.Length; p++) parts[p] = new List<KeyValuePair<string, TextsDialog.TextInfo>>();
                foreach (KeyValuePair<string, string> known in player.GetKnownTexts())
                {
                    string key = known.Key.Replace("\u0016", "");
                    if (!key.StartsWith("$iov_")) continue;
                    string both = Localization.instance.Localize(key) + "\n" + Localization.instance.Localize(known.Value.Replace("\u0016", ""));
                    TextsDialog.TextInfo t;
                    if (!found.TryGetValue(both, out t)) continue;
                    found.Remove(both); // (once each)
                    parts[Part(key)].Add(new KeyValuePair<string, TextsDialog.TextInfo>(key, t));
                }
                var list = new List<TextsDialog.TextInfo>();
                for (int p = 0; p < parts.Length; p++)
                {
                    if (parts[p].Count == 0) continue;
                    int part = p;
                    parts[p].Sort((a, b) => Place(part, a.Key) != Place(part, b.Key) ? Place(part, a.Key).CompareTo(Place(part, b.Key)) : string.CompareOrdinal(a.Value.m_topic, b.Value.m_topic));
                    bool isOpen = open.Contains(p);
                    string title = Localization.instance.Localize(Titles[p]);
                    StringBuilder contents = new StringBuilder();
                    foreach (KeyValuePair<string, TextsDialog.TextInfo> page in parts[p]) contents.Append("• ").Append(page.Value.m_topic).Append('\n');
                    TextsDialog.TextInfo folder = new TextsDialog.TextInfo(
                        "<color=#E8C66A>" + (isOpen ? "- " : "+ ") + title + "</color>", // (no count: the long titles were drawn smaller for it)
                        contents.ToString());
                    folders[folder] = p;
                    list.Add(folder);
                    if (!isOpen) continue;
                    foreach (KeyValuePair<string, TextsDialog.TextInfo> page in parts[p])
                    {
                        page.Value.m_topic = "<indent=8%>" + page.Value.m_topic + "</indent>";
                        list.Add(page.Value);
                    }
                }
                ___m_texts.InsertRange(System.Math.Min(at, ___m_texts.Count), list);
            }
        }

        // Choosing a folder (a click on it, or the gamepad's A on it) opens it, or closes it, and shows what's in it.
        // (2.1.84-91 opened it as soon as it was shown, and the gamepad's up and down show each in turn: every folder
        // passed opened, the Fable review of 2026-11-26. Passing one now only shows what's in it.)
        static float toggledAt = -100f;

        // The folder anew (the list made again with it opened or closed), chosen; null if not now.
        static TextsDialog.TextInfo Toggle(TextsDialog dialog, int part)
        {
            if (refilling || UnityEngine.Time.unscaledTime - toggledAt < 0.25f) return null; // (one press, one toggle)
            toggledAt = UnityEngine.Time.unscaledTime;
            if (!open.Remove(part)) open.Add(part);
            refilling = true;
            try
            {
                Traverse.Create(dialog).Method("FillTextList").GetValue();
                List<TextsDialog.TextInfo> texts = Traverse.Create(dialog).Field("m_texts").GetValue<List<TextsDialog.TextInfo>>();
                foreach (KeyValuePair<TextsDialog.TextInfo, int> f in folders)
                    if (f.Value == part)
                    {
                        if (texts != null) Traverse.Create(dialog).Field("m_selectionIndex").SetValue(texts.IndexOf(f.Key));
                        return f.Key;
                    }
            }
            finally { refilling = false; }
            return null;
        }

        [HarmonyPatch(typeof(TextsDialog), "OnSelectText")]
        static class Click
        {
            static void Prefix(TextsDialog __instance, ref TextsDialog.TextInfo text)
            {
                int part;
                if (text == null || !folders.TryGetValue(text, out part)) return;
                TextsDialog.TextInfo anew = Toggle(__instance, part);
                if (anew != null) text = anew;
            }
        }

        // (2.3.3) Interfaces that draw the compendium their own way (RuneheimUI) show a page straight away when it's
        // clicked, without OnSelectText: there a folder never opened, and its pages couldn't be read. So a folder shown
        // on a real press (the mouse, or the gamepad's A) opens too. Only on a press: passing a folder with the
        // gamepad's up and down shows it but leaves it as it is. (With the game's own list, OnSelectText has toggled
        // it already, a moment before, and Toggle doesn't toggle it twice.)
        [HarmonyPatch(typeof(TextsDialog), "ShowText", new[] { typeof(TextsDialog.TextInfo) })]
        [HarmonyPriority(Priority.First)]
        static class Shown
        {
            static void Prefix(TextsDialog __instance, ref TextsDialog.TextInfo text)
            {
                int part;
                if (refilling || text == null || !folders.TryGetValue(text, out part)) return;
                bool pressed = ZInput.GetMouseButtonDown(0) || ZInput.GetMouseButtonUp(0) || ZInput.GetButtonDown("JoyButtonA");
                if (!pressed) return;
                TextsDialog.TextInfo anew = Toggle(__instance, part);
                if (anew != null) text = anew;
            }
        }

        [HarmonyPatch(typeof(TextsDialog), "UpdateGamepadInput")]
        static class Pad
        {
            static void Postfix(TextsDialog __instance, List<TextsDialog.TextInfo> ___m_texts, int ___m_selectionIndex)
            {
                if (folders.Count == 0 || !ZInput.IsExclusiveGamepadActive() || !ZInput.GetButtonDown("JoyButtonA")) return;
                if (___m_texts == null || ___m_selectionIndex < 0 || ___m_selectionIndex >= ___m_texts.Count) return;
                int part;
                if (!folders.TryGetValue(___m_texts[___m_selectionIndex], out part)) return;
                TextsDialog.TextInfo anew = Toggle(__instance, part);
                if (anew != null) Traverse.Create(__instance).Method("ShowText", new[] { typeof(TextsDialog.TextInfo) }).GetValue(anew);
            }
        }
    }
}
