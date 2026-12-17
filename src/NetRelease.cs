using HarmonyLib;
using UnityEngine;

namespace IslandsOfValheim
{
    // (2.4.1) Before one of our characters is taken away: the networked things hanging on it let go first.
    // An attack's sound (sfx_sword_swing) is made as the swinger's child and has a ZNetView of its own. When the
    // swinger was destroyed mid-swing, Unity destroyed the sound with it, but the game kept its object (ZNetScene's
    // instances: only ZNetScene.Destroy forgets one) and never makes it again. From then on the place counted as
    // never ready (ZNetScene.IsAreaReady), and any teleport there, Valhalla's gate or a portal, hung in its tunnel
    // for the rest of the session. Let go, the sound plays out and goes the game's own way.
    static class NetRelease
    {
        internal static void Children(GameObject go)
        {
            if (go == null) return;
            foreach (ZNetView child in go.GetComponentsInChildren<ZNetView>(true))
                if (child != null && child.gameObject != go && child.IsValid()) child.transform.SetParent(null, true);
        }

        // Another player's client takes ours away through the world's record (ZNetScene.OnZDODestroyed, a plain
        // Destroy): the sound swung there hangs on it the same way. Only our own characters (Fable's review).
        [HarmonyPatch(typeof(ZNetScene), "OnZDODestroyed")]
        static class TakenAwayPatch
        {
            static void Prefix(ZNetScene __instance, ZDO zdo)
            {
                try
                {
                    ZNetView view = zdo != null ? __instance.FindInstance(zdo) : null;
                    if (view == null || view.GetComponent<Character>() == null) return;
                    if (!Utils.GetPrefabName(view.gameObject).StartsWith("IoV_")) return;
                    Children(view.gameObject);
                }
                catch (System.Exception) { }
            }
        }
    }
}
