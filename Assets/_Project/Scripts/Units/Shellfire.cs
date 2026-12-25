using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using YellowFront.Core;

namespace YellowFront.Units
{
    /// <summary>Rockets and bombs: they are seen in flight, then burst and hurt every enemy near the impact.</summary>
    public class Shellfire : MonoBehaviour
    {
        static Material body;
        static readonly List<Targetable> hits = new();

        /// <param name="dropped">True for bombs from a plane: they fall instead of being lobbed.</param>
        public static void Salvo(Unit shooter, Vector3 from, Vector3 aim, int count, float damage, float radius, DamageType type, bool dropped)
        {
            var go = new GameObject("Salvo");
            go.AddComponent<Shellfire>().StartCoroutine(Run(go, shooter, shooter.Team, from, aim, count, damage, radius, type, dropped));
        }

        static IEnumerator Run(GameObject host, Unit shooter, int team, Vector3 from, Vector3 aim, int count, float damage, float radius, DamageType type, bool dropped)
        {
            var runner = host.GetComponent<Shellfire>();
            float scatter = count > 1 ? radius * 1.1f : 1f;
            int flying = 0;
            for (int i = 0; i < count; i++)
            {
                var o = Random.insideUnitCircle * scatter;
                var to = aim + new Vector3(o.x, 0f, o.y);
                if (Terrain.activeTerrain != null) to.y = Terrain.activeTerrain.SampleHeight(to) + Terrain.activeTerrain.transform.position.y;
                flying++;
                runner.StartCoroutine(Fly(from, to, dropped, () => { Burst(shooter, team, to, damage, radius, type, dropped); flying--; }));
                if (!dropped) Fx.Play("MuzzleCannon", from, Quaternion.LookRotation(Vector3.up + (to - from).normalized));
                Sfx.Play(SfxKind.Cannon, from, 0.2f);
                yield return new WaitForSeconds(count > 1 ? 0.18f : 0f);
            }
            while (flying > 0) yield return null;
            Destroy(host);
        }

        static IEnumerator Fly(Vector3 from, Vector3 to, bool dropped, System.Action land)
        {
            if (body == null) body = Resources.Load<Material>("Fx/RankGold");
            var round = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Destroy(round.GetComponent<Collider>());
            round.transform.localScale = dropped ? new Vector3(0.35f, 0.6f, 0.35f) : new Vector3(0.2f, 0.7f, 0.2f);
            var renderer = round.GetComponent<MeshRenderer>();
            if (body != null) renderer.sharedMaterial = body;
            float time = dropped ? 0.8f : Mathf.Lerp(0.9f, 1.8f, Vector3.Distance(from, to) / 60f);
            float arc = dropped ? 0f : Vector3.Distance(from, to) * 0.22f;
            var last = from;
            for (float t = 0f; t < 1f; t += Time.deltaTime / time)
            {
                var p = Vector3.Lerp(from, to, t);
                p.y = dropped ? Mathf.Lerp(from.y, to.y, t * t) : p.y + Mathf.Sin(t * Mathf.PI) * arc;
                round.transform.position = p;
                if ((p - last).sqrMagnitude > 0.0001f) round.transform.rotation = Quaternion.LookRotation(p - last) * Quaternion.Euler(90f, 0f, 0f);
                last = p;
                yield return null;
            }
            Destroy(round);
            land();
        }

        static void Burst(Unit shooter, int team, Vector3 at, float damage, float radius, DamageType type, bool big)
        {
            Fx.Play(big ? "Explosion" : "HitCannon", at + Vector3.up * 0.3f, big ? Quaternion.identity : Quaternion.Euler(-90f, 0f, 0f));
            Sfx.Play(SfxKind.ExplosionSmall, at, 0.05f);
            hits.Clear();
            foreach (var t in Targetable.All)
            {
                if (t.Team == team || t.Team < 0 || t.Airborne) continue;
                var d = t.transform.position - at;
                d.y = 0f;
                if (d.magnitude - t.Radius < radius) hits.Add(t);
            }
            foreach (var t in hits)
                if (t != null && !t.Health.IsDead) t.Health.TakeDamage(damage * DamageTable.Multiplier(type, t.Armor), shooter);
        }
    }
}
