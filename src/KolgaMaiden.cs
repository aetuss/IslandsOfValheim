using UnityEngine;

namespace IslandsOfValheim
{
    // The ice maiden on Kólga's skull, alive (2026-12-22, the user: she stood on the serpent "like a pole"). Her figure has
    // joints of its own (models/kolga.py: waist, chest, head, hair, right arm), which the game's serpent hasn't, so none
    // of its animations move them: here, on every client for itself (only looks, nothing sent). She keeps her balance as
    // the serpent's head pitches under her, breathes and sways, looks to you when you're near, her hair trailing. Her right
    // arm hangs easy at her side (up all the time it looked stuck, the user); it goes up before the blow on the deck and
    // comes down with it, and sweeps out over the sea with the cold wave.
    class KolgaMaiden : MonoBehaviour
    {
        const float LookFrom = 70f, SeenFrom = 160f;
        Transform waist, chest, head, hair, arm, fore;
        Quaternion waist0, chest0, head0, hair0, arm0, fore0;
        static readonly Vector3 up0 = Vector3.forward; // (her up in her joints' space: they're turned as the body mesh is, and the serpent's is made lying, its z up)
        Quaternion balance = Quaternion.identity, look = Quaternion.identity;
        Quaternion hairWas;
        float seed, strikeAt = -100f, strikeFor = 1f, waveAt = -100f;
        bool settled;

        void Awake()
        {
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
                switch (t.name)
                {
                    case "IoV_Waist": waist = t; break;
                    case "IoV_Chest": chest = t; break;
                    case "IoV_Head": head = t; break;
                    case "IoV_Hair": hair = t; break;
                    case "IoV_Arm": arm = t; break;
                    case "IoV_Fore": fore = t; break;
                }
            if (waist == null || chest == null || head == null || hair == null || arm == null || fore == null) { enabled = false; return; }
            waist0 = waist.localRotation; chest0 = chest.localRotation; head0 = head.localRotation;
            hair0 = hair.localRotation; arm0 = arm.localRotation; fore0 = fore.localRotation;
            seed = Random.value * 50f;
        }

        // her blow on the deck, landing in so many seconds
        internal void Strike(float lands) { strikeAt = Time.time; strikeFor = Mathf.Max(0.2f, lands); }
        // the cold wave: a sweep of her arm
        internal void Wave() { waveAt = Time.time; }

        void LateUpdate()
        {
            Camera cam = Utils.GetMainCamera();
            if (cam == null || Vector3.Distance(cam.transform.position, transform.position) > SeenFrom) { settled = false; return; }
            float dt = Mathf.Min(Time.deltaTime, 0.1f), t = Time.time + seed;
            Transform skull = waist.parent;
            Quaternion rest = skull.rotation * waist0;
            Vector3 up = rest * up0;
            Vector3 fwd = transform.forward, side = transform.right;

            // her balance: most of the way back to upright, no further than she could lean, and a little late
            Quaternion want = Quaternion.FromToRotation(up, Vector3.up);
            float angle; Vector3 axis;
            want.ToAngleAxis(out angle, out axis);
            if (angle > 180f) angle -= 360f;
            want = Mathf.Abs(angle) < 0.01f ? Quaternion.identity : Quaternion.AngleAxis(Mathf.Clamp(angle * 0.7f, -32f, 32f), axis);
            balance = settled ? Quaternion.Slerp(balance, want, 1f - Mathf.Exp(-5f * dt)) : want;
            float rise = Rise();
            Quaternion sway = Quaternion.AngleAxis(Mathf.Sin(t * 0.83f) * 3.5f, fwd) * Quaternion.AngleAxis(Mathf.Sin(t * 0.61f + 1f) * 2.5f - rise * 7f, side);
            Quaternion half = Quaternion.Slerp(Quaternion.identity, balance * sway, 0.5f);
            waist.rotation = half * rest;
            Quaternion breath = Quaternion.AngleAxis(Mathf.Sin(t * 1.55f) * 1.6f, side) * Quaternion.AngleAxis(Mathf.Sin(t * 0.47f + 2f) * 4f + rise * 8f, Vector3.up);
            chest.localRotation = chest0;
            chest.rotation = half * breath * chest.rotation;

            // her eyes on you
            head.localRotation = head0;
            Quaternion headRest = head.rotation;
            Quaternion to = Quaternion.AngleAxis(Mathf.Sin(t * 0.37f) * 9f, Vector3.up);
            Player me = Player.m_localPlayer;
            if (me != null && !me.IsDead() && Vector3.Distance(me.transform.position, head.position) < LookFrom)
            {
                Vector3 d = me.GetHeadPoint() - head.position;
                float yaw = Vector3.SignedAngle(new Vector3(fwd.x, 0f, fwd.z), new Vector3(d.x, 0f, d.z), Vector3.up);
                float pitch = Mathf.Atan2(-d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
                // (behind her: she doesn't wring her neck)
                if (Mathf.Abs(yaw) < 115f) to = Quaternion.AngleAxis(Mathf.Clamp(yaw, -58f, 58f), Vector3.up) * Quaternion.AngleAxis(Mathf.Clamp(pitch * 0.8f, -15f, 30f), side);
            }
            look = settled ? Quaternion.Slerp(look, to, 1f - Mathf.Exp(-2.5f * dt)) : to;
            head.rotation = look * headRest;

            // her right arm: easy at her side, drifting with her breath; high before the blow, then down before her; out
            // over the sea and across with the wave (the way her upper arm points, right, up and ahead of her)
            arm.localRotation = arm0;
            fore.localRotation = fore0;
            float w = Mathf.Clamp01((Time.time - waveAt) / 2.2f), sweep = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(1f - Mathf.Abs(w - 0.5f) * 2f) * 1.6f), high = Mathf.Max(0f, rise);
            Vector3 way = side * (0.52f + Mathf.Sin(t * 0.7f) * 0.04f) + Vector3.up * -0.80f + fwd * (0.30f + Mathf.Sin(t * 0.9f + 0.5f) * 0.07f);
            way = Vector3.Slerp(way.normalized, (side * Mathf.Lerp(0.95f, 0.25f, w) + Vector3.up * 0.12f + fwd * Mathf.Lerp(0.25f, 0.95f, w)).normalized, sweep);
            way = Vector3.Slerp(way, (side * 0.62f + Vector3.up * 0.70f + fwd * 0.30f).normalized, high);
            way = Vector3.Slerp(way, (side * 0.35f + Vector3.up * -0.35f + fwd * 0.87f).normalized, Mathf.Max(0f, -rise));
            arm.rotation = Quaternion.FromToRotation(fore.position - arm.position, way) * arm.rotation;
            fore.rotation = Quaternion.AngleAxis(Mathf.Sin(t * 1.3f + 1f) * 5f - high * 48f - sweep * 14f, side) * fore.rotation;

            // her hair: it follows late, and stirs in the wind
            hair.localRotation = hair0;
            Quaternion hairRest = hair.rotation;
            if (!settled) hairWas = hairRest;
            Quaternion lag = hairWas * Quaternion.Inverse(hairRest);
            lag.ToAngleAxis(out angle, out axis);
            if (angle > 180f) angle -= 360f;
            lag = Mathf.Abs(angle) < 0.01f ? Quaternion.identity : Quaternion.AngleAxis(Mathf.Clamp(angle, -24f, 24f), axis);
            hair.rotation = Quaternion.AngleAxis(Mathf.Sin(t * 1.9f) * 3.5f + Mathf.Sin(t * 3.1f) * 1.5f, fwd) * Quaternion.AngleAxis(Mathf.Sin(t * 1.4f + 1f) * 3f, side) * lag * hairRest;
            hairWas = Quaternion.Slerp(hairWas, hairRest, 1f - Mathf.Exp(-4f * dt));
            settled = true;
        }

        // 0 at rest, 1 her arm at its highest, below 0 as it comes down past where it was
        float Rise()
        {
            float s = Time.time - strikeAt;
            if (s < 0f || s > strikeFor + 1.6f) return 0f;
            float top = strikeFor * 0.75f;
            if (s < top) return Mathf.SmoothStep(0f, 1f, s / top);
            if (s < strikeFor) return Mathf.Lerp(1f, -0.8f, (s - top) / (strikeFor - top));
            return Mathf.SmoothStep(-0.8f, 0f, (s - strikeFor) / 1.6f);
        }
    }
}
