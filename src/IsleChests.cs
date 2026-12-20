using UnityEngine;

namespace IslandsOfValheim
{
    // Our chests' lids open and close (the user's 9th principle, 2026-12-20: "our chests need an open and close
    // animation"; Fable's plan: the lid its own part, turning on its hinge in half a second, the game's own sound).
    // The model gives the lid as parts named Lid* and its hinge as LidHingeMark (models/seachest.py): the lid parts are
    // hung on a pivot there when the prefab is made, and the pivot turns while the chest is in use, as the game's own
    // chests show their open state (Container.IsInUse: the chest's ZDO, so everyone near sees it open). The game's
    // open and close sounds are the chest's own (its Container's effects, kept from the chest it's cloned from).
    class IsleChestLid : MonoBehaviour
    {
        public Transform Pivot;
        public Vector3 Axis = Vector3.right;
        public float Open = 100f;     // how far it opens, degrees, signed so it lifts
        const float Speed = 220f;     // degrees a second: about half a second from shut to open
        Container container;
        float angle;

        // When the prefab is made: the lid's parts hung on a pivot at its hinge. False if the model has no lid of its own.
        internal static bool Setup(GameObject root, Transform model)
        {
            Transform hinge = null;
            System.Collections.Generic.List<Transform> lid = new System.Collections.Generic.List<Transform>();
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "LidHingeMark") hinge = t;
                else if (t.name.StartsWith("Lid") && t.GetComponent<Renderer>() != null) lid.Add(t);
            }
            if (hinge == null || lid.Count == 0) { Plugin.Log.LogWarning("Chest " + root.name + ": no lid of its own (" + lid.Count + " lid parts, hinge " + (hinge != null) + "); it doesn't open"); return false; }
            GameObject pivot = new GameObject("IoV_LidPivot");
            pivot.layer = model.gameObject.layer;
            pivot.transform.SetParent(hinge.parent, false);
            pivot.transform.localPosition = hinge.localPosition;
            pivot.transform.localRotation = Quaternion.identity;
            Bounds b = new Bounds();
            bool any = false;
            foreach (Transform t in lid)
            {
                t.SetParent(pivot.transform, true);
                MeshFilter f = t.GetComponent<MeshFilter>();
                if (f == null || f.sharedMesh == null) continue;
                Bounds m = f.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 c = m.center + Vector3.Scale(m.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 p = pivot.transform.InverseTransformPoint(t.TransformPoint(c));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                }
            }
            IsleChestLid opener = root.AddComponent<IsleChestLid>();
            opener.Pivot = pivot.transform;
            // the hinge runs along the lid's long side; it opens the way that lifts the lid's middle
            Vector3 up = pivot.transform.InverseTransformDirection(root.transform.up);
            Vector3 along = b.size.x >= b.size.z ? Vector3.right : Vector3.forward;
            opener.Axis = along;
            Vector3 lifted = Quaternion.AngleAxis(opener.Open, along) * b.center;
            if (Vector3.Dot(lifted - b.center, up) < 0f) opener.Open = -opener.Open;
            Plugin.Debug("Chest " + root.name + ": " + lid.Count + " lid parts on a hinge at " + hinge.localPosition.ToString("F2") + ", along " + along + ", opens " + opener.Open + " degrees");
            return true;
        }

        void Awake() { container = GetComponentInParent<Container>(); }

        void Update()
        {
            if (Pivot == null || container == null) return;
            float want = container.IsInUse() ? Open : 0f;
            if (Mathf.Approximately(angle, want)) return;
            angle = Mathf.MoveTowards(angle, want, Speed * Time.deltaTime);
            Pivot.localRotation = Quaternion.AngleAxis(angle, Axis);
        }
    }
}
