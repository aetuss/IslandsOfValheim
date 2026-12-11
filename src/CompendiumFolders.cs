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

        // ---- RuneheimUI (2.3.3) ----
        // It draws the compendium in a window of its own: its list is made from the game's (UpdateTextsList, so the
        // folders are there), but a row clicked goes to its own Pick, never to the game's OnSelectText, so a folder
        // never opened and its pages couldn't be read (the user saw it in a streamer's modpack, 2026-12-07). With
        // it installed, its Pick of one of our folders on a click opens or closes it: its list made again (its
        // Reload), and the folder chosen in it. Only when it's chosen, not when its Reload picks the last topic again.
        const string RuneheimGuid = "daytreee.runeheimui";
        static System.Reflection.MethodInfo runeReload, runePick;
        static bool runeTried, inRunePick;

        [HarmonyPatch(typeof(Game), "Start")]
        static class RuneheimHook
        {
            static void Postfix()
            {
                if (runeTried) return;
                runeTried = true;
                // (only where RuneheimUI is installed, its type looked for in its own assembly: a search of every
                // assembly would put a warning in everyone else's log, the Fable review of 2026-12-07)
                BepInEx.PluginInfo info;
                if (!BepInEx.Bootstrap.Chainloader.PluginInfos.TryGetValue(RuneheimGuid, out info) || info.Instance == null) return;
                try
                {
                    System.Type window = info.Instance.GetType().Assembly.GetType("RuneheimUI.CompendiumWindow");
                    runePick = window != null ? AccessTools.Method(window, "Pick", new[] { typeof(TextsDialog.TextInfo) }) : null;
                    runeReload = window != null ? AccessTools.Method(window, "Reload", new System.Type[0]) : null;
                    if (runePick == null || runeReload == null) { Plugin.Log.LogWarning("RuneheimUI's compendium isn't the one the mod knows: the tale's folders open only in the game's own list."); return; }
                    Harmony harmony = new Harmony(Plugin.Guid + ".runeheim");
                    harmony.Patch(runeReload, prefix: new HarmonyMethod(typeof(CompendiumFolders), "RuneReloadPrefix"), finalizer: new HarmonyMethod(typeof(CompendiumFolders), "RuneReloadFinalizer"));
                    harmony.Patch(runePick, prefix: new HarmonyMethod(typeof(CompendiumFolders), "RunePickPrefix"));
                    Plugin.Log.LogInfo("RuneheimUI's compendium: the tale's folders open in it too");
                }
                catch (System.Exception e) { Plugin.Log.LogWarning("Couldn't hook RuneheimUI's compendium: " + e.Message); }
            }
        }

        // (its own Reload picks the last topic again by itself: not a click, nothing toggled)
        static bool inRuneReload;
        static void RuneReloadPrefix() { inRuneReload = true; }
        // (a finalizer: run however Reload ends, so the flag can't stay set if it throws; its exception goes on)
        static System.Exception RuneReloadFinalizer(System.Exception __exception) { inRuneReload = false; return __exception; }

        static bool RunePickPrefix(object __instance, TextsDialog.TextInfo __0)
        {
            int part;
            if (inRunePick || inRuneReload || __0 == null || !folders.TryGetValue(__0, out part)) return true;
            if (UnityEngine.Time.unscaledTime - toggledAt < 0.25f) return true;
            toggledAt = UnityEngine.Time.unscaledTime;
            if (!open.Remove(part)) open.Add(part);
            inRunePick = true;
            try
            {
                runeReload.Invoke(__instance, null); // (its list anew, from the game's, our folders in it as they are now)
                foreach (KeyValuePair<TextsDialog.TextInfo, int> f in folders)
                    if (f.Value == part) { runePick.Invoke(__instance, new object[] { f.Key }); break; }
            }
            catch (System.Exception e) { Plugin.Log.LogWarning("RuneheimUI's compendium: " + (e.InnerException ?? e).Message); }
            finally { inRunePick = false; }
            return false;
        }

        // ---- ImmersiveTrader (1.7.3) ----
        // Its "Valheim Compendium" window does as RuneheimUI's did (and stands in for the game's list where RuneheimUI
        // isn't installed): its list is copied from the game's (its Collect, so the folders are there, as titles and
        // texts), and a row clicked goes to its own Pick(index), never to the game's: a folder showed only what's in
        // it and never opened (the user saw it in the streamer's new pack, 2026-12-11). With it installed, its Pick of
        // one of our folders opens or closes it: its list made again (Collect, ShowTab) and the folder chosen in it.
        // Not when its ShowTab or its gamepad's Step picks (showing a tab, or passing a row: passing a folder mustn't
        // open it, as in the game's own list).
        const string ImmersiveTraderGuid = "p0kahontazz.immersivetrader";
        static System.Reflection.MethodInfo itCollect, itShowTab, itPick;
        static System.Reflection.FieldInfo itPages, itTab, itTitle;
        static bool itTried, inItPick, inItShow;

        [HarmonyPatch(typeof(Game), "Start")]
        static class ImmersiveTraderHook
        {
            static void Postfix()
            {
                if (itTried) return;
                itTried = true;
                BepInEx.PluginInfo info;
                if (!BepInEx.Bootstrap.Chainloader.PluginInfos.TryGetValue(ImmersiveTraderGuid, out info) || info.Instance == null) return;
                try
                {
                    System.Type window = info.Instance.GetType().Assembly.GetType("ImmersiveTrader.CompendiumWindow");
                    System.Type topic = window != null ? window.GetNestedType("Topic", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic) : null;
                    itCollect = window != null ? AccessTools.Method(window, "Collect", new System.Type[0]) : null;
                    itShowTab = window != null ? AccessTools.Method(window, "ShowTab", new[] { typeof(int) }) : null;
                    itPick = window != null ? AccessTools.Method(window, "Pick", new[] { typeof(int) }) : null;
                    itPages = window != null ? AccessTools.Field(window, "Pages") : null;
                    itTab = window != null ? AccessTools.Field(window, "tab") : null;
                    itTitle = topic != null ? AccessTools.Field(topic, "Title") : null;
                    System.Reflection.MethodInfo step = window != null ? AccessTools.Method(window.GetNestedType("GamepadKeys", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic), "Step") : null;
                    if (itCollect == null || itShowTab == null || itPick == null || itPages == null || itTab == null || itTitle == null || !itPick.IsStatic)
                    {
                        Plugin.Log.LogWarning("ImmersiveTrader's compendium isn't the one the mod knows: the tale's folders open only in the game's own list.");
                        return;
                    }
                    Harmony harmony = new Harmony(Plugin.Guid + ".immersivetrader");
                    HarmonyMethod quietPrefix = new HarmonyMethod(typeof(CompendiumFolders), "ItShowPrefix"), quietFinalizer = new HarmonyMethod(typeof(CompendiumFolders), "ItShowFinalizer");
                    harmony.Patch(itShowTab, prefix: quietPrefix, finalizer: quietFinalizer);
                    if (step != null) harmony.Patch(step, prefix: quietPrefix, finalizer: quietFinalizer);
                    harmony.Patch(itPick, prefix: new HarmonyMethod(typeof(CompendiumFolders), "ItPickPrefix"));
                    Plugin.Log.LogInfo("ImmersiveTrader's compendium: the tale's folders open in it too");
                }
                catch (System.Exception e) { Plugin.Log.LogWarning("Couldn't hook ImmersiveTrader's compendium: " + e.Message); }
            }
        }

        // (its ShowTab and its gamepad's Step pick by themselves: not a click, nothing toggled)
        static void ItShowPrefix() { inItShow = true; }
        static System.Exception ItShowFinalizer(System.Exception __exception) { inItShow = false; return __exception; }

        // Which of our folders a row of its list is (by the title it copied from the game's list), or -1.
        static int ItFolder(int index)
        {
            System.Collections.IList[] pages = itPages.GetValue(null) as System.Collections.IList[];
            int tab = (int)itTab.GetValue(null);
            if (pages == null || tab < 0 || tab >= pages.Length || pages[tab] == null || index < 0 || index >= pages[tab].Count) return -1;
            string title = itTitle.GetValue(pages[tab][index]) as string;
            if (title == null) return -1;
            foreach (KeyValuePair<TextsDialog.TextInfo, int> f in folders)
                if (title == f.Key.m_topic || title == Localization.instance.Localize(f.Key.m_topic)) return f.Value;
            return -1;
        }

#if IOV_DEV
        // (the dev tour: a click on one of our folders in ImmersiveTrader's window, as the player's; false if it isn't there)
        internal static bool ItClick(int part)
        {
            if (itPick == null) return false;
            System.Collections.IList[] pages = itPages.GetValue(null) as System.Collections.IList[];
            int tab = (int)itTab.GetValue(null);
            if (pages == null || tab >= pages.Length || pages[tab] == null) return false;
            for (int i = 0; i < pages[tab].Count; i++)
                if (ItFolder(i) == part) { toggledAt = -100f; itPick.Invoke(null, new object[] { i }); return true; }
            return false;
        }
#endif

        static bool ItPickPrefix(int __0)
        {
            if (inItPick || inItShow || folders.Count == 0) return true;
            int part;
            try { part = ItFolder(__0); }
            catch (System.Exception e) { Plugin.Log.LogWarning("ImmersiveTrader's compendium: " + e.Message); return true; }
            if (part < 0) return true;
            if (UnityEngine.Time.unscaledTime - toggledAt < 0.25f) return true;
            toggledAt = UnityEngine.Time.unscaledTime;
            if (!open.Remove(part)) open.Add(part);
            inItPick = true;
            try
            {
                int tab = (int)itTab.GetValue(null);
                itCollect.Invoke(null, null);                 // (its list anew, from the game's, our folders in it as they are now)
                itShowTab.Invoke(null, new object[] { tab }); // (its rows drawn anew)
                System.Collections.IList[] pages = itPages.GetValue(null) as System.Collections.IList[];
                if (pages != null && tab < pages.Length && pages[tab] != null)
                    for (int i = 0; i < pages[tab].Count; i++)
                        if (ItFolder(i) == part) { itPick.Invoke(null, new object[] { i }); break; }
            }
            catch (System.Exception e) { Plugin.Log.LogWarning("ImmersiveTrader's compendium: " + (e.InnerException ?? e).Message); }
            finally { inItPick = false; }
            return false;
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
