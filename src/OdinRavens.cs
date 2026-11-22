using System.Collections;
using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;

namespace IslandsOfValheim
{
    // The Allfather's ravens (Rán's price; the user's, 2026-11-22: Odin's comings and goings by ravens, as the light
    // is): the game's own black birds (its crows, a little bigger), on this client only, flying as told, not as the
    // game's birds wander; their wings and calls the game's raven sounds; gone in the puff Hugin leaves in.
    static class OdinRavens
    {
        static readonly string[] Birds = { "Crow", "AshCrow" };
        static GameObject holder;
        static bool told;

        // A raven at a place, flying (its mind and body taken out: only its looks and wings).
        internal static GameObject Make(Vector3 at)
        {
            GameObject prefab = null;
            foreach (string name in Birds) if ((prefab = PrefabManager.Instance.GetPrefab(name)) != null) break;
            if (prefab == null) { Plugin.Log.LogWarning("Odin's ravens: no bird of the game's to make them from"); return null; }
            if (holder == null) { holder = new GameObject("IoV_RavenHolder"); holder.SetActive(false); Object.DontDestroyOnLoad(holder); }
            GameObject go = Object.Instantiate(prefab, holder.transform, false);
            go.name = "IoV_Raven";
            for (int pass = 0; pass < 6; pass++)
            {
                bool any = false;
                MonoBehaviour[] scripts = go.GetComponentsInChildren<MonoBehaviour>(true);
                for (int i = scripts.Length - 1; i >= 0; i--) { Object.DestroyImmediate(scripts[i]); any = true; }
                if (!any) break;
            }
            foreach (Rigidbody body in go.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(body);
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            go.transform.SetParent(null, false);
            go.transform.position = at;
            go.transform.localScale = prefab.transform.localScale * 1.3f; // (a raven, not a crow)
            Animator animator = go.GetComponentInChildren<Animator>(true);
            if (animator != null)
            {
                // on the wing: whatever the bird's own way of saying so is
                foreach (AnimatorControllerParameter p in animator.parameters)
                {
                    if (p.type != AnimatorControllerParameterType.Bool) continue;
                    string n = p.name.ToLowerInvariant();
                    if (n.Contains("fly") || n.Contains("flap")) animator.SetBool(p.name, true);
                    else if (n.Contains("land") || n.Contains("idle") || n.Contains("sit")) animator.SetBool(p.name, false);
                }
                if (!told)
                {
                    told = true;
                    List<string> names = new List<string>();
                    foreach (AnimatorControllerParameter p in animator.parameters) names.Add(p.name + ":" + p.type);
                    Plugin.Log.LogInfo("Odin's ravens: made from " + prefab.name + ", its wings: " + string.Join(", ", names.ToArray()));
                }
            }
            go.SetActive(true);
            return go;
        }

        static void Sound(string name, Vector3 at) { RanPrice.LocalFx(name, at); }

        // A few ravens about a place for a while, circling it at their own heights and speeds, now and then one
        // calling; then they scatter up and away, wings beating, and are gone. (Odin's light in the echo of
        // Hafdís's shore.)
        internal static IEnumerator Circle(Vector3 centre, float seconds, int count, float radius = 1.8f, float low = 2.4f, float high = 5.2f)
        {
            List<GameObject> birds = new List<GameObject>();
            float[] phase = new float[count], speed = new float[count], height = new float[count], reach = new float[count], born = new float[count];
            for (int i = 0; i < count; i++)
            {
                phase[i] = i * Mathf.PI * 2f / count;
                speed[i] = (i % 2 == 0 ? 1f : -1f) * Random.Range(1.1f, 1.6f);
                height[i] = Mathf.Lerp(low, high, count > 1 ? i / (float)(count - 1) : 0.5f);
                reach[i] = radius * Random.Range(0.8f, 1.25f);
                born[i] = 0.2f + i * 0.4f;
                birds.Add(null);
            }
            float nextCall = Random.Range(3f, 5f);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                for (int i = 0; i < birds.Count; i++)
                {
                    float a = phase[i] + speed[i] * t;
                    Vector3 p = centre + new Vector3(Mathf.Cos(a) * reach[i], height[i] + 0.3f * Mathf.Sin(t * 2f + i), Mathf.Sin(a) * reach[i]);
                    // they come one by one out of a burst of black smoke and feathers, in their places on the round
                    // (the user asked for a coming as there is a going; 2.1.22's flew down from high out of sight)
                    if (birds[i] == null && t >= born[i])
                    {
                        Sound("fx_raven_despawn", p);
                        Sound("vfx_raven_feathers", p);
                        Sound("sfx_raven_flap", p);
                        if (i == 0) Sound("sfx_raven_kaw", p);
                        birds[i] = Make(p);
                    }
                    if (birds[i] == null) continue;
                    Vector3 step = p - birds[i].transform.position;
                    birds[i].transform.position = p;
                    if (step.sqrMagnitude > 0.0001f) birds[i].transform.rotation = Quaternion.LookRotation(step.normalized);
                }
                if (t >= nextCall)
                {
                    nextCall = t + Random.Range(3.5f, 6f);
                    Sound("sfx_raven_kaw", centre + Vector3.up * high);
                }
                yield return null;
            }
            // and away: up and out, each its own way, gone in the puff the Allfather's ravens leave in
            Sound("sfx_raven_flap", centre + Vector3.up * high);
            Sound("sfx_raven_kaw", centre + Vector3.up * high);
            Vector3[] away = new Vector3[birds.Count];
            for (int i = 0; i < birds.Count; i++)
            {
                Vector3 out_ = birds[i] != null ? birds[i].transform.position - centre : Vector3.forward;
                out_.y = 0f;
                away[i] = (out_.sqrMagnitude > 0.01f ? out_.normalized : Vector3.forward) * 4f + Vector3.up * 5f;
            }
            for (float t = 0f; t < 2.2f; t += Time.deltaTime)
            {
                for (int i = 0; i < birds.Count; i++)
                {
                    if (birds[i] == null) continue;
                    birds[i].transform.position += away[i] * Time.deltaTime;
                    birds[i].transform.rotation = Quaternion.Slerp(birds[i].transform.rotation, Quaternion.LookRotation(away[i]), Time.deltaTime * 4f);
                }
                yield return null;
            }
            foreach (GameObject b in birds)
                if (b != null)
                {
                    Sound("fx_raven_despawn", b.transform.position);
                    Object.Destroy(b);
                }
        }
    }
}
