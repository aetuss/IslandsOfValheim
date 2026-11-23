using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;

namespace IslandsOfValheim
{
    // Ægir's hall itself: roofed with the ships Rán has taken (2.1.59, the user's pick, A; 2.1.58's longhouse of
    // Valhalla's own pieces was "beklentimin çok altında": the same as Valhalla, nothing of its own).
    // Three longships turned keel up side by side make its roof, their dragon posts hanging at the ends; under
    // them old stone walls out to the stone floor's edges, the drowned crews' shields hung along them, an arched
    // door to the path. No fire: in the old tales Ægir's hall is lit by shining gold, not fire, and its light is
    // what was lost (the Heart): it's dark, but for the glow of the sea's caps along its walls and a cold light
    // on the empty hook. Inside, the drowned's tables in the side aisles with sea chests to sit on, the middle
    // aisle free from the door to the hook and Ægir's seat (a great chest, a ship's carved prow its back), his
    // cauldron and the gold of the drowned by it. (The people come next; the choice after.)
    static partial class IsletBuilder
    {
        // its walls: x ±LongW, from its front (z LongStart, the door) to its back (LongEnd), LongWall high
        const float LongW = 12.2f, LongStart = 25f, LongEnd = 49f, LongWall = 4.2f;
        // the ships over it, laid across the hall side by side down its length (their middles along it): a ship's
        // rim rises to its ends, so keel up it's highest in its middle and dips at its ends: across the hall, its ends
        // come down on the long walls and its middle is the hall's height (2.1.60 laid three along it: their dipping
        // ends and high middles left the walls' tops open to the sea all along, seen on the tour's pictures)
        // (five, close: a keel-up ship's deck is its ceiling, about 5 m across; spaced by that, the decks meet into one
        // ceiling 8 m up, their sides hanging between: 4 at 6 m apart left the sea open between them, the tour measured)
        static readonly float[] HullAt = { 27.4f, 32.2f, 37f, 41.8f, 46.6f };
        // how high the walls stand: along the sides up under the ships' dipping ends, across the ends up to their decks
        // (the sides too: at 6.6 m the sea showed in triangles between the ships' narrowing ends over them, the tour saw)
        const float SideWall = 8f, EndWall = 8f;
        const float HullBeam = 6.1f, HullLength = 26f;
        internal static float LongFloor; // the floor's top (the stone pad's)
        static float hullRim; // the ships' rims' lowest, where they rest on the walls

        static void AegirLonghouse()
        {
            int before = built;
            float top = 0f;
            LongFloor = top;
            hullRim = top + LongWall - 0.35f;
            Color sea = new Color(0.5f, 0.6f, 0.56f);
            if (Stave) { StaveHall(); return; } // (2.1.62: the stave hall; the ships and stone below kept for now, unused)
            if (TwinTrial) { TwinShips(top); return; }

            // The walls: old stone, two courses high, along both sides and across the ends, the door in the
            // front's middle under an arch.
            foreach (float side in new[] { -1f, 1f })
                for (float z = LongStart + 2f; z < LongEnd; z += 4f)
                    StoneCourse(side * LongW, z, top, true, sea, SideWall);
            foreach (float z in new[] { LongStart, LongEnd })
                foreach (float x in z == LongStart ? new[] { -10.2f, -6.2f, -4f, 4f, 6.2f, 10.2f } : new[] { -10.2f, -6.2f, -2.1f, 2.1f, 6.2f, 10.2f })
                    StoneCourse(x, z, top, false, sea, EndWall); // (the front's door 4 m wide between -2 and 2)
            // over the door, from the arch up to the decks
            StoneCourse(0f, LongStart, top + LongWall, false, sea, EndWall - LongWall);
            // a ledge along the side walls' inner tops, under the ships' narrowing ends (the sea showed in slits between
            // them there, 2 m in from the walls, the tour measured)
            foreach (float side in new[] { -1f, 1f })
                foreach (float x in new[] { 8.7f, 9.5f, 10.3f, 11.1f })
                    for (float z = LongStart + 2f; z < LongEnd; z += 4f)
                        StoneCourse(side * x, z, top + SideWall - 1.2f, true, sea, 2.3f);
            // (the front's pieces either side of the door cover -6..-2 and 2..6: the door's 4 m between)
            GameObject arch = SkyProp(First("stone_arch") ?? "stone_arch", new Vector3(0f, top + LongWall, LongStart), Vector3.zero, true);
            if (arch != null)
            {
                AlongX(arch, new Vector3(0f, top + LongWall, LongStart));
                Put(arch, new Vector3(0f, top + LongWall, LongStart), true);
                Soaked(arch, sea);
                Plugin.Debug("Ægir's hall: the door's arch " + SkyBounds(arch).size.ToString("F1"));
            }

            // The roof: four longships keel up across it, turned about in turn.
            float keel = hullRim;
            for (int i = 0; i < HullAt.Length; i++)
            {
                GameObject hull = UpturnedHull(HullAt[i], HullBeam, HullLength, hullRim, i % 2 == 0);
                if (hull != null) keel = Mathf.Max(keel, SkyBounds(hull).max.y);
            }

            // The drowned crews' shields along the walls, outside along their tops (under the ships' rims) and
            // inside a little lower.
            int n = 0;
            foreach (float side in new[] { -1f, 1f })
                for (float z = LongStart + 1.5f; z < LongEnd - 1f; z += 2.1f)
                {
                    float outer = side * (LongW + WallHalf), inner = side * (LongW - WallHalf);
                    Vector3 o = new Vector3(outer + side * 0.3f, top + LongWall - 0.9f, z);
                    PutAgainst(SkyItem(ShieldNames[(n * 5 + 1) % ShieldNames.Length], o, new Vector3(side, 0f, 0f), Vector3.up, false), o, new Vector3(-side, 0f, 0f), outer);
                    if (n % 2 == 0)
                    {
                        Vector3 i2 = new Vector3(inner - side * 0.3f, top + 2.4f, z);
                        PutAgainst(SkyItem(ShieldNames[(n * 3 + 2) % ShieldNames.Length], i2, new Vector3(-side, 0f, 0f), Vector3.up, false), i2, new Vector3(side, 0f, 0f), inner);
                    }
                    n++;
                }


            LongInside(top, keel);
            Plugin.Log.LogInfo("Ægir's hall: the ship-roofed hall, " + (built - before) + " pieces; walls x ±" + LongW + " z " + LongStart + ".." + LongEnd + ", " + LongWall +
                " m high; the ships' rims at " + hullRim.ToString("F1") + ", keels up to " + keel.ToString("F1"));
        }

        static float WallHalf = 0.5f; // half a wall's thickness, as measured

        // ---- trial (development): two great ships mouth to mouth, the lower sunk in the sand, the upper keel up on it ----
        // (2.1.61's tours: ships side by side over stone walls either left the sea showing between their curved
        // sides and narrowing ends, or, closed with stone, made a stone box with the ships unseen. A ship and its own
        // mirror meet rim to rim all along, whatever its rim's curve: no gap by their own shape.)
        const bool TwinTrial = false, Stave = true;
        const float TwinMid = 37f, TwinBeam = 11f, TwinLength = 36f, TwinDeep = 2f;

        static void TwinShips(float top)
        {
            GameObject low = Copy(new[] { "VikingShip" }, Vector3.zero, 0f, true);
            if (low == null) return;
            foreach (Cloth c in low.GetComponentsInChildren<Cloth>(true)) c.gameObject.SetActive(false);
            foreach (ParticleSystem p in low.GetComponentsInChildren<ParticleSystem>(true)) p.gameObject.SetActive(false);
            foreach (AudioSource a in low.GetComponentsInChildren<AudioSource>(true)) Object.DestroyImmediate(a);
            foreach (Light l in low.GetComponentsInChildren<Light>(true)) l.gameObject.SetActive(false);
            string[] words = { "sail", "oar", "mask", "water", "ladder", "cloth", "flare", "lamp", "light", "insect" }; // (the trial: its mast, rigging, tent and shields kept)
            foreach (Transform t in low.GetComponentsInChildren<Transform>(true))
            {
                if (t == low.transform || !t.gameObject.activeSelf) continue;
                string name = t.name.ToLowerInvariant();
                foreach (string word in words) if (name.Contains(word)) { t.gameObject.SetActive(false); break; }
            }
            Bounds b = LocalBounds(low);
            bool longX = b.size.x > b.size.z;
            float shipLong = longX ? b.size.x : b.size.z, shipBeam = longX ? b.size.z : b.size.x;
            float kb = TwinBeam / shipBeam, kl = TwinLength / shipLong;
            Vector3 s = low.transform.localScale;
            low.transform.localScale = longX ? new Vector3(s.x * kl, s.y * TwinDeep, s.z * kb) : new Vector3(s.x * kb, s.y * TwinDeep, s.z * kl);
            low.transform.localRotation = Quaternion.Euler(0f, longX ? 90f : 0f, 0f);
            low.transform.localPosition = Vector3.zero;
            Bounds drawn = SkyBounds(low);
            Move(low, drawn, new Vector3(0f, top - 1.5f, TwinMid), false);
            Soaked(low, new Color(0.55f, 0.62f, 0.58f));
            drawn = SkyBounds(low);
            Plugin.Log.LogInfo("Ægir's hall trial: the lower ship (" + shipLong.ToString("F1") + " x " + shipBeam.ToString("F1") + " as made, " + b.size.y.ToString("F1") + " high) scaled " +
                kb.ToString("F2") + " across, " + kl.ToString("F2") + " along, " + TwinDeep + " up: drawn x " + drawn.min.x.ToString("F1") + ".." + drawn.max.x.ToString("F1") +
                " y " + drawn.min.y.ToString("F1") + ".." + drawn.max.y.ToString("F1") + " z " + drawn.min.z.ToString("F1") + ".." + drawn.max.z.ToString("F1") + "; pivot y " + low.transform.localPosition.y.ToString("F2"));
            // its parts, where each is (for a way in: a gap of planks taken out of its side)
            foreach (Renderer r in low.GetComponentsInChildren<Renderer>(true))
            {
                if (!ActiveBelow(r.transform, low.transform)) continue;
                MeshFilter f = r.GetComponent<MeshFilter>();
                if (f == null || f.sharedMesh == null) continue;
                Bounds pb = f.sharedMesh.bounds;
                Vector3 c = parent.InverseTransformPoint(r.transform.TransformPoint(pb.center));
                Plugin.Log.LogInfo("Ægir's hall trial: part " + r.name + " (" + r.transform.parent.name + ") at " + c.ToString("F1") + ", mesh " + pb.size.ToString("F1"));
            }
        }

        // Two courses of the game's 4 by 2 m stone wall, its middle at (x, z) on the floor, along z (or x).
        static void StoneCourse(float x, float z, float floor, bool alongZ, Color shade, float high = LongWall)
        {
            float y = floor;
            for (int k = 0; k < 6 && y < floor + high - 0.2f; k++)
            {
                Vector3 at = new Vector3(x, y, z);
                GameObject stone = SkyProp("stone_wall_4x2", at, Vector3.zero);
                if (stone == null) return;
                if (alongZ) AlongZ(stone, at); else AlongX(stone, at);
                Bounds b = SkyBounds(stone);
                WallHalf = (alongZ ? b.size.x : b.size.z) * 0.5f;
                // (the top course cut to the wall's height: stretched down if it'd stand over)
                if (b.max.y > floor + high + 0.05f)
                {
                    float want = floor + high - y;
                    stone.transform.localScale = Vector3.Scale(stone.transform.localScale, new Vector3(1f, want / Mathf.Max(0.1f, b.size.y), 1f));
                    Put(stone, at, false);
                    b = SkyBounds(stone);
                }
                Soaked(stone, shade);
                y = b.max.y;
            }
        }

        // One of the game's longships turned keel up, fitted to beam and length, its middle across at x and along
        // the hall's middle; its rim at rim. Its sail, mast, ropes, oars, tent and its water mask (what keeps the sea
        // out of a ship's hull) taken off; darkened by the sea.
        static GameObject UpturnedHull(float z, float beam, float length, float rim, bool bowEast)
        {
            GameObject go = Copy(new[] { "VikingShip", "Karve" }, Vector3.zero, 0f, true);
            if (go == null) { Plugin.Log.LogWarning("Ægir's hall: no longship to roof it with"); return null; }
            Ship ship = go.GetComponent<Ship>();
            if (ship != null && ship.m_sailObject != null) ship.m_sailObject.SetActive(false);
            foreach (Cloth c in go.GetComponentsInChildren<Cloth>(true)) c.gameObject.SetActive(false);
            foreach (ParticleSystem p in go.GetComponentsInChildren<ParticleSystem>(true)) p.gameObject.SetActive(false);
            foreach (AudioSource a in go.GetComponentsInChildren<AudioSource>(true)) Object.DestroyImmediate(a);
            List<string> off = new List<string>(), kept = new List<string>();
            // (whole parts by name too, colliders and all: 2.1.59 kept the sail's cloth collider, 9.5 m over the ship,
            // and rested the ship by it: keel up, that hung them 10 m over the walls, the user saw; and its lamp,
            // flare and insects hung under them)
            string[] words = { "sail", "mast", "rope", "oar", "tent", "mask", "water", "ladder", "cloth", "flare", "lamp", "light", "insect", "rudder" };
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            {
                if (t == go.transform || !t.gameObject.activeSelf) continue;
                string name = t.name.ToLowerInvariant();
                foreach (string word in words) if (name.Contains(word)) { off.Add(t.name); t.gameObject.SetActive(false); break; }
            }
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (!ActiveBelow(r.transform, go.transform)) continue;
                string name = r.name.ToLowerInvariant();
                foreach (Material m in r.sharedMaterials) if (m != null) name += " " + m.name.ToLowerInvariant() + " " + (m.shader != null ? m.shader.name.ToLowerInvariant() : "");
                bool drop = false;
                foreach (string word in words)
                    if (name.Contains(word)) { drop = true; break; }
                if (drop) { off.Add(r.name); r.gameObject.SetActive(false); }
                else kept.Add(r.name);
            }
            foreach (Light l in go.GetComponentsInChildren<Light>(true)) l.gameObject.SetActive(false);
            // Measured as it is, then fitted and turned (the game's ships are long along their own z).
            Bounds b = LocalBounds(go);
            bool longX = b.size.x > b.size.z;
            float shipLong = longX ? b.size.x : b.size.z, shipBeam = longX ? b.size.z : b.size.x;
            // (no taller than its length is scaled: 2.1.59's, deeper too, were bells)
            float kb = beam / Mathf.Max(0.5f, shipBeam), kl = length / Mathf.Max(1f, shipLong), ky = kl;
            Vector3 s = go.transform.localScale;
            go.transform.localScale = longX ? new Vector3(s.x * kl, s.y * ky, s.z * kb) : new Vector3(s.x * kb, s.y * ky, s.z * kl);
            // (rolled over about its own length, then turned to lie along the hall)
            // (across the hall: its length along x)
            go.transform.localRotation = Quaternion.Euler(0f, (longX ? 0f : 90f) + (bowEast ? 0f : 180f), 0f) * (longX ? Quaternion.Euler(180f, 0f, 0f) : Quaternion.Euler(0f, 0f, 180f));
            // Rested by its rim (its solid shape: its carved posts reach down further, past the walls at its ends).
            go.transform.localPosition = Vector3.zero;
            Bounds solid = SkySolid(go);
            if (solid.size == Vector3.zero) solid = SkyBounds(go);
            Move(go, solid, new Vector3(0f, rim, z), false);
            Soaked(go, new Color(0.55f, 0.62f, 0.58f));
            Bounds drawn = SkyBounds(go);
            // (a check: what's drawn starts at the rim or below it (its posts hang lower); never up off the walls)
            if (drawn.min.y > rim + 0.5f)
            {
                Plugin.Log.LogWarning("Ægir's hall: a longship's solid shape gave its rim " + (drawn.min.y - rim).ToString("F1") + " m too high; set down by what's drawn");
                go.transform.localPosition -= new Vector3(0f, drawn.min.y - rim, 0f);
                drawn = SkyBounds(go);
            }
            Plugin.Log.LogInfo("Ægir's hall: a longship (" + go.name + ", " + shipLong.ToString("F1") + " x " + shipBeam.ToString("F1") + " m as made) keel up across at z " + z.ToString("F1") +
                ", scaled " + kb.ToString("F2") + " across, " + kl.ToString("F2") + " along; drawn x " + drawn.min.x.ToString("F1") + ".." + drawn.max.x.ToString("F1") + " y " + drawn.min.y.ToString("F1") + ".." + drawn.max.y.ToString("F1") +
                " z " + drawn.min.z.ToString("F1") + ".." + drawn.max.z.ToString("F1") + "; solid from y " + SkySolid(go).min.y.ToString("F1"));
            Plugin.Debug("Ægir's hall: the longship's parts kept: " + string.Join(", ", kept.ToArray()) + "; taken off: " + string.Join(", ", off.ToArray()));
            return go;
        }

        // (one darkened copy of each of the game's materials, per shade: a property block wouldn't last, the hall
        // being copied from its prefab)
        static readonly Dictionary<string, Material> soaked = new Dictionary<string, Material>();

        // Darkened as things long under the sea (the colour setting of the game's own shader on it, if it has one).
        static void Soaked(GameObject go, Color shade)
        {
            if (go == null) return;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material m = mats[i];
                    if (m == null || !m.HasProperty("_Color")) continue;
                    string key = m.GetInstanceID() + ":" + shade;
                    Material dark;
                    if (!soaked.TryGetValue(key, out dark) || dark == null)
                    {
                        dark = new Material(m) { name = m.name + " (soaked)" };
                        dark.color = m.color * shade;
                        soaked[key] = dark;
                    }
                    mats[i] = dark;
                    changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        // ---- inside ----

        static void LongInside(float top, float keel)
        {
            // The drowned's tables in the side aisles, sea chests either side to sit on.
            string table = First("piece_table", "piece_table_round");
            string chest = First("piece_chest_wood", "piece_chest");
            foreach (float side in new[] { -1f, 1f })
                foreach (float z in new[] { 30f, 35.5f, 41f })
                {
                    float x = side * 7.9f;
                    if (table != null)
                    {
                        GameObject t = SkyProp(table, new Vector3(x, top, z), Vector3.zero);
                        AlongZ(t, new Vector3(x, top, z));
                        Soaked(t, new Color(0.6f, 0.65f, 0.6f));
                    }
                    if (chest == null) continue;
                    foreach (float off in new[] { -1.35f, 1.35f })
                        foreach (float dz in new[] { -0.75f, 0.75f })
                        {
                            GameObject c = SkyProp(chest, new Vector3(x + off, top, z + dz), new Vector3(0f, off > 0f ? -90f : 90f, 0f));
                            Soaked(c, new Color(0.6f, 0.65f, 0.6f));
                        }
                }
            // The empty hook on its chain from the middle ship's keel, in the middle aisle before Ægir's seat.
            Hook(new Vector3(0f, top, 41.5f), keel - 1.2f - top);
            // Ægir's seat at the far end: a great chest, a ship's carved prow standing behind it for its back; his
            // cauldron by it (a little bigger than a man's), and the drowned's gold heaped before it, dull without light.
            GameObject seat = SkyProp(First("piece_chest", "piece_chest_wood") ?? "piece_chest", new Vector3(0f, top, 46.6f), new Vector3(0f, 180f, 0f));
            Soaked(seat, new Color(0.6f, 0.65f, 0.6f));
            GameObject prow = SkyProp("shipwreck_karve_dragonhead", new Vector3(0f, top, 47.8f), Vector3.zero);
            if (prow != null) Plugin.Debug("Ægir's hall: the seat's prow " + SkyBounds(prow).size.ToString("F1") + " at " + SkyBounds(prow).center.ToString("F1"));
            GameObject cauldron = SkyProp("piece_cauldron", new Vector3(3.3f, top, 45.8f), new Vector3(0f, -30f, 0f));
            if (cauldron != null)
            {
                cauldron.transform.localScale *= 1.25f;
                Put(cauldron, new Vector3(3.3f, top, 45.8f), false);
                HallLight(new Vector3(3.3f, SkyBounds(cauldron).max.y + 0.4f, 45.8f), new Color(0.45f, 1f, 0.7f), 3.5f, 0.7f);
            }
            for (int k = 0; k < 14; k++)
            {
                float a = k * 2.39996f, r = 0.4f + 1.2f * Mathf.Sqrt((k + 0.5f) / 14f);
                float gx = -2.4f + Mathf.Cos(a) * r, gz = 45.6f + Mathf.Sin(a) * r * 0.7f;
                SkyProp(Riches[k % Riches.Length], new Vector3(gx, top, gz), new Vector3(0f, k * 47f, 0f));
            }
            // The only light: the sea's glowing caps grown along the walls inside, and a dim cold light down the hall.
            int cluster = 0;
            foreach (float side in new[] { -1f, 1f })
                foreach (float z in new[] { 27.5f, 33f, 38.5f, 44.5f })
                {
                    float cx = side * (LongW - WallHalf - 0.6f), cz = z + side * 0.6f;
                    for (int k = 0; k < 5; k++)
                    {
                        float px = cx - side * (k % 2) * 0.35f, pz = cz + (k - 2) * 0.35f;
                        SkyProp("Pickable_Mushroom_Magecap", new Vector3(px, top - 0.05f, pz), new Vector3(0f, (k + cluster) * 70f, 0f));
                    }
                    HallLight(new Vector3(cx - side * 0.5f, top + 0.8f, cz), new Color(0.3f, 0.65f, 1f), 4.5f, 0.9f);
                    cluster++;
                }
            HallLight(new Vector3(0f, top + 5f, 31f), new Color(0.3f, 0.7f, 0.8f), 14f, 0.45f);
            HallLight(new Vector3(0f, top + 5f, 42f), new Color(0.3f, 0.7f, 0.8f), 14f, 0.45f);
        }
    }
}
