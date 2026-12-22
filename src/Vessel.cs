using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using UnityEngine;

namespace IslandsOfValheim
{
    // A boat, whichever mod it's from (2.4.3). ValheimRAFT's vehicles aren't the game's ships (their controller is a
    // behaviour of its own), so to Ship.GetLocalShip someone on one stood in open water: Kólga never called and never came,
    // and the tale's third part stopped there. By reflection: without that mod only the game's ships are asked.
    // A boat is given as a transform that looks where the boat goes: the ship itself, or a vehicle's ShipDirection.
    static class Vessel
    {
        const string Space = "ValheimVehicles.Controllers.";
        const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy;
        static bool looked;
        static BepInEx.Configuration.ConfigEntry<bool> boats;

        // (at the main menu, so F1 shows it, and on a server; only with ValheimRAFT there)
        [HarmonyLib.HarmonyPatch(typeof(FejdStartup), "Awake")]
        static class MenuPatch
        {
            static void Postfix() { Bind(); }
        }

        [HarmonyLib.HarmonyPatch(typeof(ZoneSystem), "Start")]
        static class StartPatch
        {
            static void Postfix() { Bind(); }
        }

        static void Bind()
        {
            if (boats != null || Plugin.Instance == null || !Look()) return;
            boats = Plugin.Instance.Config.Bind("4 - Other mods", "ValheimRaftBoats", true,
                new BepInEx.Configuration.ConfigDescription("ValheimRAFT is installed, so this is here, and on by itself. On: its boats count as ships at sea. Kólga calls and comes to them, and neither she nor Hafgufa can break them apart. Off: only the game's own ships count, so the last part of the tale needs one of those." + Settings.Now + Settings.Server, null, new ConfigurationManagerAttributes { IsAdminOnly = true }));
        }

        static bool Counts() { return Look() && (boats == null || boats.Value); }
        static Type vehicle, pieces;
        static MethodInfo local;
        static PropertyInfo bodyOf, viewOf, headingOf, floatOf;

        static bool Look()
        {
            if (looked) return vehicle != null;
            looked = true;
            foreach (PluginInfo info in Chainloader.PluginInfos.Values)
            {
                if (info == null || info.Instance == null) continue;
                Assembly a = info.Instance.GetType().Assembly;
                if (a.GetName().Name != "ValheimRAFT" && a.GetName().Name != "ValheimVehicles") continue;
                foreach (Assembly loaded in AppDomain.CurrentDomain.GetAssemblies())
                {
                    if (loaded.GetName().Name != "ValheimVehicles") continue;
                    Type t = loaded.GetType(Space + "VehicleMovementController"), parent = loaded.GetType(Space + "ValheimBaseGameShip");
                    if (t == null || parent == null) continue;
                    local = parent.GetMethod("GetLocalShip", Any, null, Type.EmptyTypes, null);
                    bodyOf = parent.GetProperty("m_body", Any);
                    viewOf = parent.GetProperty("m_nview", Any | BindingFlags.DeclaredOnly);
                    headingOf = t.GetProperty("ShipDirection", Any);
                    floatOf = t.GetProperty("FloatCollider", Any);
                    pieces = loaded.GetType(Space + "VehiclePiecesController");
                    bool read = local != null && bodyOf != null && viewOf != null;
                    if (read) vehicle = t;
                    if (read) Plugin.Log.LogInfo("ValheimRAFT found: its boats count as ships at sea");
                    else Plugin.Log.LogWarning("ValheimRAFT found, but its boats can't be read: Kólga comes only to the game's own ships");
                    return read;
                }
            }
            return false;
        }

        static T Get<T>(PropertyInfo of, Component c) where T : class { return of != null && of.DeclaringType.IsInstanceOfType(c) ? of.GetValue(c, null) as T : null; }

        static Transform Heading(Component c)
        {
            Transform t = Get<Transform>(headingOf, c);
            if (t != null) return t;
            Rigidbody body = Get<Rigidbody>(bodyOf, c);
            return body != null ? body.transform : c.transform;
        }

        static BoxCollider Hull(Component c) { return Get<BoxCollider>(floatOf, c); }

        // (its cars and airships aren't boats)
        static bool Afloat(Component c)
        {
            BoxCollider hull = Hull(c);
            float y = hull != null ? hull.bounds.center.y : Heading(c).position.y;
            return ZoneSystem.instance != null && Mathf.Abs(y - ZoneSystem.instance.m_waterLevel) < 6f;
        }

        // The boat this client's player is aboard, with its body and its view; null if on none.
        internal static Transform Local(out Rigidbody body, out ZNetView view)
        {
            body = null;
            view = null;
            Ship ship = Ship.GetLocalShip();
            if (ship != null)
            {
                body = ship.GetComponent<Rigidbody>();
                view = ship.GetComponent<ZNetView>();
                return ship.transform;
            }
            if (!Counts()) return null;
            try
            {
                Component c = local.Invoke(null, null) as Component;
                if (c == null || !Afloat(c)) return null;
                body = Get<Rigidbody>(bodyOf, c);
                view = Get<ZNetView>(viewOf, c);
                return Heading(c);
            }
            catch (Exception e) { GiveUp(e); body = null; view = null; return null; }
        }

        internal static Transform Local()
        {
            Rigidbody body;
            ZNetView view;
            return Local(out body, out view);
        }

        static void GiveUp(Exception e)
        {
            Plugin.Log.LogWarning("ValheimRAFT's boats couldn't be read: " + (e.InnerException ?? e).Message);
            vehicle = null; // (once is enough)
        }

        static readonly List<Ship> ships = new List<Ship>();
        static readonly List<Component> vehicles = new List<Component>();
        static float listedAt = -10f;

        // The boat nearest a place, within range (to a vehicle's hull: some are as big as a village).
        internal static Transform Near(Vector3 p, float range)
        {
            if (Time.time - listedAt > 2f || Time.time < listedAt)
            {
                listedAt = Time.time;
                ships.Clear();
                ships.AddRange(UnityEngine.Object.FindObjectsByType<Ship>(FindObjectsSortMode.None));
                vehicles.Clear();
                if (Counts())
                    foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsByType(vehicle, FindObjectsSortMode.None)) vehicles.Add(o as Component);
            }
            Transform best = null;
            float closest = range;
            foreach (Ship s in ships)
            {
                if (s == null) continue;
                float d = Vector3.Distance(s.transform.position, p);
                if (d < closest) { closest = d; best = s.transform; }
            }
            try
            {
                foreach (Component c in vehicles)
                {
                    if (c == null || !Afloat(c)) continue;
                    BoxCollider hull = Hull(c);
                    float d = Vector3.Distance(hull != null ? hull.ClosestPointOnBounds(p) : Heading(c).position, p);
                    if (d < closest) { closest = d; best = Heading(c); }
                }
            }
            catch (Exception e) { GiveUp(e); vehicles.Clear(); }
            return best;
        }

        // Whether a thing that breaks is a boat, or built on one.
        internal static bool IsOf(WearNTear thing)
        {
            if (thing.GetComponent<Ship>() != null) return true;
            return Counts() && pieces != null && thing.GetComponentInParent(pieces) != null;
        }

        // A boat's size, in its own space.
        internal static Bounds Size(Transform boat)
        {
            if (boat.GetComponent<Ship>() != null || !Counts()) return ValhallaGifts.ShipBounds(boat);
            Bounds b = new Bounds(Vector3.zero, new Vector3(4f, 2f, 8f));
            try
            {
                Component c = local.Invoke(null, null) as Component;
                BoxCollider hull = c != null ? Hull(c) : null;
                if (hull == null) return b;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = hull.center + Vector3.Scale(hull.size * 0.5f, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                    Vector3 at = boat.InverseTransformPoint(hull.transform.TransformPoint(corner));
                    if (i == 0) b = new Bounds(at, Vector3.zero);
                    else b.Encapsulate(at);
                }
            }
            catch (Exception e) { GiveUp(e); }
            return b;
        }
    }
}