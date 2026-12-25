using UnityEngine;
using YellowFront.Core;
using YellowFront.Units;

namespace YellowFront.Buildings
{
    /// <summary>
    /// A static defence: once built it picks its own targets and fires. Its weapon is a UnitData (never spawned), so it
    /// shares ranges, damage types and effects with the units. A child node called "turret" swings to face the target.
    /// </summary>
    [RequireComponent(typeof(Building), typeof(Targetable))]
    public class Emplacement : MonoBehaviour
    {
        const float TurnSpeed = 140f;

        [SerializeField] Material tracerMaterial;

        Building building;
        Targetable self, target;
        Transform turret;
        LineRenderer tracer;
        float nextScan, nextAttack, tracerOff;

        UnitData Weapon => building.Data.weapon;
        public Targetable Target => target;

        void Awake()
        {
            building = GetComponent<Building>();
            self = GetComponent<Targetable>();
            self.Armed = true;
            tracer = Weapons.MakeTracer(gameObject, tracerMaterial);
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name == "turret") { turret = t; break; }
            nextScan = Time.time + Random.value * 0.3f;
        }

        void Update()
        {
            if (tracer.enabled && Time.time >= tracerOff) tracer.enabled = false;
            var w = Weapon;
            if (w == null || !building.IsConstructed) return;

            if (Time.time >= nextScan)
            {
                nextScan = Time.time + 0.3f;
                if (!InReach(target)) target = Pick();
                else if (w.antiAir && !target.Airborne) { var better = Pick(); if (better != null && better.Airborne) target = better; }
            }
            if (!InReach(target)) return;

            Vector3 dir = target.transform.position - transform.position;
            dir.y = 0f;
            bool aimed = true;
            if (turret != null && dir.sqrMagnitude > 0.01f)
            {
                float want = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                float next = Mathf.MoveTowardsAngle(turret.eulerAngles.y, want, TurnSpeed * Time.deltaTime);
                turret.rotation = Quaternion.Euler(0f, next, 0f);
                aimed = Mathf.Abs(Mathf.DeltaAngle(next, want)) < 8f;
            }
            if (!aimed || Time.time < nextAttack) return;
            nextAttack = Time.time + w.attackInterval;
            var forward = turret != null ? turret.forward : dir.normalized;
            var from = transform.position + Vector3.up * 1.8f + forward * 2f;
            bool cannon = w.damageType == DamageType.AntiTank;
            Weapons.Fire(w, null, building.Team, from, target, cannon, tracer, 1f);
            tracerOff = Time.time + 0.08f;
        }

        float Distance(Targetable t)
        {
            var d = t.transform.position - transform.position;
            d.y = 0f;
            return d.magnitude - t.Radius;
        }

        bool InReach(Targetable t) =>
            t != null && t.isActiveAndEnabled && !t.Health.IsDead && (!t.Airborne || Weapon.canHitAir) && Distance(t) <= Weapons.Range(Weapon, t);

        /// <summary>Planes first for anti-air, then the nearest unit, then anything else.</summary>
        Targetable Pick()
        {
            Targetable best = null;
            float score = float.MaxValue;
            foreach (var t in Targetable.All)
            {
                if (t.Team == building.Team || t.Team < 0 || !InReach(t)) continue;
                if (!t.Airborne && MapGrid.Instance != null && !MapGrid.Instance.HasLineOfSight(transform.position, t.transform.position)) continue;
                float s = Distance(t) + (Weapon.antiAir && t.Airborne ? 0f : 1000f) + (t.IsBuilding && !t.Armed ? 1000f : 0f);
                if (s < score) { score = s; best = t; }
            }
            return best;
        }
    }
}
