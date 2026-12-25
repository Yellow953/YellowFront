using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using YellowFront.Core;

namespace YellowFront.Units
{
    public enum Round { Shell, Rocket, Bomb }

    /// <summary>
    /// Artillery shells, rockets and bombs: seen in flight, then they burst and hurt every enemy near the impact,
    /// hardest at the centre.
    /// </summary>
    public class Shellfire : MonoBehaviour
    {
        const float EdgeDamage = 0.6f;   // share of the damage left at the rim of the blast

        static readonly Mesh[] meshes = new Mesh[3];
        static Material body, streak;
        static readonly List<Targetable> hits = new();

        public static Round RoundFor(UnitData w) =>
            w.isAircraft && w.salvo == 1 ? Round.Bomb : w.salvo > 1 ? Round.Rocket : Round.Shell;

        public static void Salvo(Unit shooter, int team, Vector3 from, Vector3 aim, int count, float damage, float radius, DamageType type, Round kind)
        {
            var go = new GameObject("Salvo");
            go.AddComponent<Shellfire>().StartCoroutine(Run(go, shooter, team, from, aim, count, damage, radius, type, kind));
        }

        static IEnumerator Run(GameObject host, Unit shooter, int team, Vector3 from, Vector3 aim, int count, float damage, float radius, DamageType type, Round kind)
        {
            var runner = host.GetComponent<Shellfire>();
            float scatter = count > 1 ? radius * 1.1f : kind == Round.Bomb ? 0.8f : radius * 0.35f;
            int flying = 0;
            for (int i = 0; i < count; i++)
            {
                var o = Random.insideUnitCircle * scatter;
                var to = aim + new Vector3(o.x, 0f, o.y);
                if (Terrain.activeTerrain != null) to.y = Terrain.activeTerrain.SampleHeight(to) + Terrain.activeTerrain.transform.position.y;
                flying++;
                runner.StartCoroutine(Fly(from, to, kind, () => { Burst(shooter, team, to, damage, radius, type, kind); flying--; }));
                if (kind == Round.Shell)
                {
                    Fx.Play("MuzzleHowitzer", from, Quaternion.LookRotation(Vector3.up + (to - from).normalized));
                    Sfx.Play(SfxKind.Howitzer, from, 0.15f);
                }
                else if (kind == Round.Rocket)
                {
                    Fx.Play("MuzzleCannon", from, Quaternion.LookRotation(Vector3.up + (to - from).normalized));
                    Sfx.Play(SfxKind.Rocket, from, 0.1f);
                }
                else Sfx.Play(SfxKind.Whistle, from, 0.3f);
                yield return new WaitForSeconds(count > 1 ? 0.18f : 0f);
            }
            while (flying > 0) yield return null;
            Destroy(host);
        }

        static IEnumerator Fly(Vector3 from, Vector3 to, Round kind, System.Action land)
        {
            var round = MakeRound(kind, out var trail, out var smoke);
            float dist = Vector3.Distance(from, to);
            float time = kind == Round.Bomb ? Mathf.Clamp(Mathf.Sqrt(Mathf.Max(1f, from.y - to.y) / 9f), 0.7f, 1.6f)
                : kind == Round.Rocket ? Mathf.Lerp(0.9f, 1.7f, dist / 60f) : Mathf.Lerp(1.3f, 2.5f, dist / 80f);
            float arc = kind == Round.Bomb ? 0f : dist * (kind == Round.Rocket ? 0.17f : 0.3f);
            var wobble = Random.insideUnitSphere * (kind == Round.Rocket ? 0.5f : 0f);
            var last = from;
            round.transform.position = from;
            if (trail != null) trail.Clear();
            for (float t = 0f; t < 1f; t += Time.deltaTime / time)
            {
                // rockets gather speed; bombs keep the plane's way on them and fall ever faster
                float k = kind == Round.Rocket ? Mathf.Lerp(t, t * t, 0.45f) : t;
                var p = Vector3.Lerp(from, to, k);
                if (kind == Round.Bomb) p.y = Mathf.Lerp(from.y, to.y, t * t);
                else p.y += 4f * arc * k * (1f - k);
                p += wobble * Mathf.Sin(t * 21f) * (1f - t);
                round.transform.position = p;
                if (smoke != null) smoke.transform.position = p;
                if ((p - last).sqrMagnitude > 0.0001f) round.transform.rotation = Quaternion.LookRotation(p - last);
                last = p;
                yield return null;
            }
            if (smoke != null) smoke.GetComponent<ParticleSystem>()?.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (smoke != null) Destroy(smoke, 3f);
            Destroy(round);
            land();
        }

        static GameObject MakeRound(Round kind, out TrailRenderer trail, out GameObject smoke)
        {
            if (body == null) body = Resources.Load<Material>("Fx/Ordnance");
            if (streak == null) streak = Resources.Load<Material>("Fx/Streak");
            var go = new GameObject(kind.ToString(), typeof(MeshFilter), typeof(MeshRenderer));
            go.GetComponent<MeshFilter>().sharedMesh = MeshFor(kind);
            var renderer = go.GetComponent<MeshRenderer>();
            if (body != null) renderer.sharedMaterial = body;

            trail = null;
            smoke = null;
            if (kind != Round.Bomb && streak != null)
            {
                trail = go.AddComponent<TrailRenderer>();
                trail.sharedMaterial = streak;
                trail.time = kind == Round.Rocket ? 0.12f : 0.09f;
                trail.startWidth = kind == Round.Rocket ? 0.6f : 0.34f;
                trail.endWidth = 0f;
                trail.startColor = new Color(1f, 0.82f, 0.45f, 0.95f);
                trail.endColor = new Color(1f, 0.45f, 0.1f, 0f);
                trail.minVertexDistance = 0.25f;
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if (kind == Round.Rocket)
            {
                var prefab = Resources.Load<GameObject>("Fx/RocketTrail");
                if (prefab != null) smoke = Instantiate(prefab);
            }
            return go;
        }

        /// <summary>A body of revolution along +z, with four tail fins for rockets and bombs.</summary>
        static Mesh MeshFor(Round kind)
        {
            if (meshes[(int)kind] != null) return meshes[(int)kind];
            // (z, radius) from tail to nose
            var profile = kind == Round.Shell
                ? new[] { (-0.55f, 0f), (-0.55f, 0.13f), (0.1f, 0.15f), (0.38f, 0.11f), (0.62f, 0f) }
                : kind == Round.Rocket
                    ? new[] { (-0.85f, 0f), (-0.85f, 0.09f), (0.35f, 0.1f), (0.5f, 0.17f), (0.75f, 0.15f), (1.05f, 0f) }
                    : new[] { (-0.95f, 0f), (-0.95f, 0.07f), (-0.45f, 0.2f), (0.15f, 0.32f), (0.6f, 0.27f), (0.85f, 0.15f), (0.95f, 0f) };
            const int sides = 10;
            var v = new List<Vector3>();
            var tri = new List<int>();
            for (int i = 0; i < profile.Length; i++)
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    v.Add(new Vector3(Mathf.Cos(a) * profile[i].Item2, Mathf.Sin(a) * profile[i].Item2, profile[i].Item1));
                }
            for (int i = 0; i < profile.Length - 1; i++)
                for (int s = 0; s < sides; s++)
                {
                    int a = i * sides + s, b = i * sides + (s + 1) % sides, c = a + sides, d = b + sides;
                    tri.AddRange(new[] { a, b, c, b, d, c });
                }
            if (kind != Round.Shell)
            {
                float z0 = profile[0].Item1, span = kind == Round.Bomb ? 0.38f : 0.3f;
                for (int f = 0; f < 4; f++)
                {
                    var dir = Quaternion.Euler(0f, 0f, 90f * f + 45f) * Vector3.right;
                    int n = v.Count;
                    v.Add(new Vector3(0f, 0f, z0)); v.Add(dir * span + new Vector3(0f, 0f, z0));
                    v.Add(dir * span + new Vector3(0f, 0f, z0 + 0.22f)); v.Add(new Vector3(0f, 0f, z0 + 0.45f));
                    tri.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3, n, n + 2, n + 1, n, n + 3, n + 2 });
                }
            }
            var mesh = new Mesh { name = kind.ToString() };
            mesh.SetVertices(v);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return meshes[(int)kind] = mesh;
        }

        static void Burst(Unit shooter, int team, Vector3 at, float damage, float radius, DamageType type, Round kind)
        {
            Fx.Play(kind == Round.Bomb ? "BlastBomb" : kind == Round.Shell ? "BlastShell" : "BlastRocket", at + Vector3.up * 0.3f, Quaternion.identity);
            Sfx.Play(kind == Round.Bomb ? SfxKind.ExplosionBig : SfxKind.ExplosionSmall, at, 0.06f);
            if (Terrain.activeTerrain != null && kind != Round.Rocket || Random.value < 0.35f) RuntimeDecals.Explosion(at);
            RTSCamera.Shake(at, kind == Round.Bomb ? 0.9f : kind == Round.Shell ? 0.45f : 0.15f);

            hits.Clear();
            foreach (var t in Targetable.All)
            {
                if (t.Team == team || t.Team < 0 || t.Airborne) continue;
                var d = t.transform.position - at;
                d.y = 0f;
                if (d.magnitude - t.Radius < radius) hits.Add(t);
            }
            foreach (var t in hits)
            {
                if (t == null || t.Health.IsDead) continue;
                var d = t.transform.position - at;
                d.y = 0f;
                float falloff = Mathf.Lerp(1f, EdgeDamage, Mathf.InverseLerp(radius * 0.4f, radius, d.magnitude - t.Radius));
                t.Health.TakeDamage(damage * falloff * DamageTable.Multiplier(type, t.Armor), shooter);
            }
        }
    }
}
