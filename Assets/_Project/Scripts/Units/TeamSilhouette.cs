using System.Collections.Generic;
using UnityEngine;
using YellowFront.Core;
using YellowFront.Buildings;

namespace YellowFront.Units
{
    /// <summary>
    /// Company-of-Heroes style ghost: while cover (a building, a wall, a hill) lies between the camera and this unit, its meshes move to the
    /// TeamP1/TeamP2 layer, which the silhouette renderer features draw as a flat team-coloured shape on top of the scene. Otherwise they stay on Default.
    /// </summary>
    public class TeamSilhouette : MonoBehaviour
    {
        const float Interval = 0.12f;
        static readonly List<TeamSilhouette> all = new();
        static int mask = -1;
        static readonly RaycastHit[] hits = new RaycastHit[8];

        GameObject[] parts;
        int ghostLayer;
        bool ghosted;
        float next;
        Transform aim;

        public static void Attach(Unit unit, int team)
        {
            var ts = unit.GetComponent<TeamSilhouette>();
            if (ts == null) ts = unit.gameObject.AddComponent<TeamSilhouette>();
            ts.ghostLayer = 10 + Mathf.Clamp(team, 0, 1);
            var list = new List<GameObject>();
            foreach (var r in unit.GetComponentsInChildren<Renderer>(true))
                if ((r is MeshRenderer or SkinnedMeshRenderer) && r.name != "SelectionRing" && r.sharedMaterial != null && !r.sharedMaterial.shader.name.Contains("Unlit"))
                    list.Add(r.gameObject);
            ts.parts = list.ToArray();
            ts.aim = unit.transform;
            ts.next = Time.time + Random.value * Interval;
        }

        void OnEnable() { all.Add(this); }
        void OnDisable() { all.Remove(this); Set(false); }

        void Update()
        {
            if (Time.time < next || parts == null) return;
            next = Time.time + Interval;
            var cam = Camera.main;
            if (cam == null) return;
            if (mask < 0) mask = ~((1 << 10) | (1 << 11) | (1 << 2) | (1 << 4) | (1 << 5));   // not units, water, UI
            Vector3 from = cam.transform.position, to = aim.position + Vector3.up * 1.1f;
            Vector3 d = to - from;
            int n = Physics.RaycastNonAlloc(from, d.normalized, hits, d.magnitude - 0.5f, mask, QueryTriggerInteraction.Ignore);
            bool blocked = false;
            for (int i = 0; i < n && !blocked; i++)
                blocked = hits[i].collider.GetComponentInParent<VisionBlocker>() != null || hits[i].collider.GetComponentInParent<Building>() != null;
            Set(blocked);
        }

        void Set(bool on)
        {
            if (parts == null || on == ghosted) return;
            ghosted = on;
            int layer = on ? ghostLayer : 0;
            foreach (var p in parts) if (p != null) p.layer = layer;
        }
    }
}
