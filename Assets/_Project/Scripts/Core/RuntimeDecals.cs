using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using YellowFront.Units;

namespace YellowFront.Core
{
    /// <summary>
    /// Pooled, capped, fading ground decals made while playing: shell craters and scorch from explosions,
    /// track marks behind moving vehicles. Materials come from Resources/Decals (built by Editor/Decals).
    /// </summary>
    public sealed class RuntimeDecals : MonoBehaviour
    {
        const int MaxBlast = 70, MaxTracks = 220;
        const float BlastLife = 90f, TrackLife = 40f, FadeTime = 10f, StampStep = 1.1f;

        class Mark { public DecalProjector p; public float born, life; public float maxFade = 1f; }

        static RuntimeDecals inst;
        static readonly Dictionary<string, Material> mats = new();
        readonly Queue<Mark> blasts = new(), tracks = new();
        readonly List<Mark> live = new();
        readonly Dictionary<Unit, Vector3> last = new();
        float nextTrackScan;

        static RuntimeDecals Instance
        {
            get
            {
                if (inst == null) { inst = new GameObject("RuntimeDecals").AddComponent<RuntimeDecals>(); }
                return inst;
            }
        }

        static Material Mat(string name)
        {
            if (!mats.TryGetValue(name, out var m) || m == null) mats[name] = m = Resources.Load<Material>($"Decals/{name}");
            return m;
        }

        /// <summary>A shell hit: a crater plus a scorch halo. Skipped when nothing could draw it.</summary>
        public static void Explosion(Vector3 pos)
        {
            if (Terrain.activeTerrain == null) return;
            var i = Instance;
            float size = Random.Range(3.2f, 5.2f);
            i.Stamp(i.blasts, MaxBlast, "Crater", pos, Random.Range(0f, 360f), size, size, BlastLife, 0.85f);
            i.Stamp(i.blasts, MaxBlast, "Blast", pos, Random.Range(0f, 360f), size * 1.7f, size * 1.7f, BlastLife * 1.3f, 0.7f);
        }

        void Stamp(Queue<Mark> queue, int cap, string mat, Vector3 pos, float yaw, float w, float h, float life, float strength)
        {
            var m = Mat(mat);
            if (m == null) return;
            Mark mark;
            if (queue.Count >= cap) mark = queue.Dequeue();
            else
            {
                var go = new GameObject("Decal"); go.transform.SetParent(transform, false);
                mark = new Mark { p = go.AddComponent<DecalProjector>() };
                mark.p.drawDistance = 160f; mark.p.fadeScale = 0.9f; mark.p.startAngleFade = 70f; mark.p.endAngleFade = 90f;
                live.Add(mark);
            }
            mark.p.material = m;
            mark.p.size = new Vector3(w, h, 3f); mark.p.pivot = new Vector3(0f, 0f, 1.2f);
            mark.p.transform.SetPositionAndRotation(pos + Vector3.up * 0.8f, Quaternion.Euler(90f, yaw, 0f));
            mark.born = Time.time; mark.life = life; mark.maxFade = strength;
            mark.p.fadeFactor = strength; mark.p.gameObject.SetActive(true);
            queue.Enqueue(mark);
        }

        void Update()
        {
            float now = Time.time;
            foreach (var m in live)
            {
                if (!m.p.gameObject.activeSelf) continue;
                float age = now - m.born, left = m.life - age;
                if (left <= 0f) { m.p.gameObject.SetActive(false); continue; }
                if (left < FadeTime) m.p.fadeFactor = m.maxFade * left / FadeTime;
            }
            if (now < nextTrackScan) return;
            nextTrackScan = now + 0.12f;
            foreach (var u in Unit.All)
            {
                if (u == null || u.Data == null || u.Data.armor == ArmorType.Infantry) continue;
                var p = u.transform.position;
                if (!last.TryGetValue(u, out var prev)) { last[u] = p; continue; }
                var d = p - prev; d.y = 0f;
                if (d.magnitude < StampStep) continue;
                last[u] = p;
                var fog = FogOfWar.Instance;
                if (fog != null && fog.FogEnabled && !fog.IsVisible(p)) continue;
                float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                float width = u.Data.armor == ArmorType.HeavyArmor ? 3.6f : 2.6f;
                Stamp(tracks, MaxTracks, "Track", Vector3.Lerp(prev, p, 0.5f), yaw + 180f, width, d.magnitude * 1.25f, TrackLife, 0.7f);
            }
        }

        void OnDestroy() { if (inst == this) inst = null; mats.Clear(); }
    }
}
