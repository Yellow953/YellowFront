using UnityEngine;
using UnityEngine.AI;
using YellowFront.Core;

namespace YellowFront.Units
{
    /// <summary>
    /// Orders, auto-targeting, chasing and firing.
    /// Move: ignore enemies until arrival. Attack: chase one target. AttackMove: walk to a point, engaging anything met on the way.
    /// With no order the unit engages the nearest enemy inside its sight range (units are preferred over buildings).
    /// </summary>
    [RequireComponent(typeof(Unit), typeof(UnitMover))]
    public class UnitCombat : MonoBehaviour
    {
        enum Order { None, Move, Attack, AttackMove }

        // Attack-move points are often building centres (inside a carved hole), so search wider for walkable ground.
        const float AttackMoveSampleRadius = 30f;

        [SerializeField] Material tracerMaterial;
        [SerializeField] float tracerDuration = 0.08f;

        Unit unit;
        UnitMover mover;
        NavMeshAgent agent;
        LineRenderer tracer;
        Order order;
        Targetable target;
        Vector3 attackMoveDest;
        bool engaged; // AttackMove only: currently fighting something on the way
        float nextAttack, nextScan, nextRepath, tracerOffTime;

        UnitSupply supply;

        UnitData Data => unit.Data;
        public bool IsIdle => order == Order.None && target == null;

        void Awake()
        {
            unit = GetComponent<Unit>();
            mover = GetComponent<UnitMover>();
            supply = GetComponent<UnitSupply>();
            agent = GetComponent<NavMeshAgent>();
            agent.speed = Data.moveSpeed;
            agent.radius = Data.radius;

            tracer = gameObject.AddComponent<LineRenderer>();
            tracer.positionCount = 2;
            tracer.widthMultiplier = 0.08f;
            tracer.useWorldSpace = true;
            tracer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tracer.sharedMaterial = tracerMaterial;
            tracer.enabled = false;
            nextScan = Time.time + Random.value * 0.25f;
        }

        /// <param name="sampleRadius">Raise this when the point may be a building centre (inside a carved NavMesh hole).</param>
        public void OrderMove(Vector3 point, float sampleRadius = 5f)
        {
            order = Order.Move;
            target = null;
            engaged = false;
            mover.MoveTo(point, sampleRadius);
        }

        public void OrderAttackMove(Vector3 point)
        {
            order = Order.AttackMove;
            attackMoveDest = point;
            target = null;
            engaged = false;
            mover.MoveTo(point, AttackMoveSampleRadius);
        }

        public void OrderAttack(Targetable enemy)
        {
            if (!Data.CanAttack) return; // e.g. supply trucks
            order = Order.Attack;
            target = enemy;
            engaged = false;
            nextRepath = 0f;
        }

        void Update()
        {
            if (tracer.enabled && Time.time >= tracerOffTime) tracer.enabled = false;

            if (order == Order.Move)
            {
                if (!mover.HasArrived) return;
                order = Order.None;
            }

            if (!Data.CanAttack)
            {
                if (order == Order.AttackMove && mover.HasArrived) order = Order.None;
                return;
            }

            if (!TargetValid(target))
            {
                target = null;
                if (order == Order.Attack) order = Order.None;
                if (order == Order.AttackMove && engaged) ResumeAttackMove();
                if (Time.time >= nextScan)
                {
                    nextScan = Time.time + 0.25f;
                    target = FindNearestEnemy();
                    if (target != null && order == Order.AttackMove) engaged = true;
                }
            }
            else if (order != Order.Attack && EdgeDistance(target) > Data.sightRange * 1.2f)
            {
                target = null; // wandered out of sight; give up
                if (order == Order.AttackMove && engaged) ResumeAttackMove();
            }

            if (target == null)
            {
                if (order == Order.AttackMove && !engaged && mover.HasArrived) order = Order.None;
                return;
            }

            if (supply != null && !supply.HasAmmo) return; // out of ammo: hold position, do not chase

            float dist = EdgeDistance(target);
            bool clearShot = HasLineOfSight(target);
            if (dist > Data.attackRange || !clearShot)
            {
                // Out of range, or terrain is in the way: move (around it) until we have a shot.
                agent.stoppingDistance = clearShot ? Data.attackRange * 0.85f + target.Radius : 1f;
                if (Time.time >= nextRepath)
                {
                    nextRepath = Time.time + 0.3f;
                    agent.SetDestination(target.transform.position);
                }
                return;
            }

            if (agent.hasPath) agent.ResetPath();
            FaceTarget();
            if (Time.time >= nextAttack) Fire();
        }

        void ResumeAttackMove()
        {
            engaged = false;
            mover.MoveTo(attackMoveDest, AttackMoveSampleRadius);
        }

        bool HasLineOfSight(Targetable t) =>
            MapGrid.Instance == null || MapGrid.Instance.HasLineOfSight(transform.position, t.transform.position);

        static bool TargetValid(Targetable t) => t != null && !t.Health.IsDead;
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
        float EdgeDistance(Targetable t) => Flat(t.transform.position - transform.position).magnitude - t.Radius;

        Targetable FindNearestEnemy()
        {
            Targetable bestUnit = null, bestBuilding = null;
            float bu = Data.sightRange, bb = Data.sightRange;
            foreach (var t in Targetable.All)
            {
                if (t.Team == unit.Team || t.Health.IsDead) continue;
                float d = EdgeDistance(t);
                if (t.IsBuilding) { if (d < bb && HasLineOfSight(t)) { bb = d; bestBuilding = t; } }
                else if (d < bu && HasLineOfSight(t)) { bu = d; bestUnit = t; }
            }
            return bestUnit != null ? bestUnit : bestBuilding;
        }

        void FaceTarget()
        {
            Vector3 dir = Flat(target.transform.position - transform.position);
            if (dir.sqrMagnitude < 0.001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), 360f * Time.deltaTime);
        }

        void Fire()
        {
            if (supply != null && !supply.TryUseAmmo()) return;
            nextAttack = Time.time + Data.attackInterval;
            float dmg = Data.damage * DamageTable.Multiplier(Data.damageType, target.Armor);
            Vector3 from = transform.position + Vector3.up * 1f;
            Vector3 to = target.transform.position + Vector3.up * 1f;
            tracer.SetPosition(0, from);
            tracer.SetPosition(1, to);
            tracer.enabled = true;
            tracerOffTime = Time.time + tracerDuration;
            Sfx.Play(Data.damageType == DamageType.AntiTank ? SfxKind.Cannon : SfxKind.Rifle, transform.position, 0.04f);
            target.Health.TakeDamage(dmg, unit);
        }
    }
}
