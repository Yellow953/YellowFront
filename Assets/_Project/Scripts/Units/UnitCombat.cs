using UnityEngine;
using UnityEngine.AI;

namespace YellowFront.Units
{
    /// <summary>
    /// Orders, auto-targeting, chasing and firing.
    /// Move orders ignore enemies until the unit arrives. Attack orders chase the target.
    /// With no order the unit engages the nearest enemy inside its sight range.
    /// </summary>
    [RequireComponent(typeof(Unit), typeof(UnitMover))]
    public class UnitCombat : MonoBehaviour
    {
        enum Order { None, Move, Attack }

        [SerializeField] Material tracerMaterial;
        [SerializeField] float tracerDuration = 0.08f;

        Unit unit;
        UnitMover mover;
        NavMeshAgent agent;
        LineRenderer tracer;
        Order order;
        Unit target;
        float nextAttack, nextScan, nextRepath, tracerOffTime;

        UnitData Data => unit.Data;

        void Awake()
        {
            unit = GetComponent<Unit>();
            mover = GetComponent<UnitMover>();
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

        public void OrderMove(Vector3 point)
        {
            order = Order.Move;
            target = null;
            mover.MoveTo(point);
        }

        public void OrderAttack(Unit enemy)
        {
            order = Order.Attack;
            target = enemy;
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

            if (!TargetValid(target))
            {
                target = null;
                if (order == Order.Attack) order = Order.None;
                if (Time.time >= nextScan)
                {
                    nextScan = Time.time + 0.25f;
                    target = FindNearestEnemy();
                }
            }
            else if (order == Order.None && Flat(target.transform.position - transform.position).magnitude > Data.sightRange * 1.2f)
            {
                target = null; // auto-target wandered out of sight; give up
            }

            if (target == null) return;

            float dist = Flat(target.transform.position - transform.position).magnitude - target.Radius;
            if (dist > Data.attackRange)
            {
                agent.stoppingDistance = Data.attackRange * 0.85f;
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

        static bool TargetValid(Unit t) => t != null && !t.Health.IsDead;
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        Unit FindNearestEnemy()
        {
            Unit best = null;
            float bestSqr = Data.sightRange * Data.sightRange;
            Vector3 me = transform.position;
            foreach (var u in Unit.All)
            {
                if (u.Team == unit.Team) continue;
                float sqr = Flat(u.transform.position - me).sqrMagnitude;
                if (sqr < bestSqr) { bestSqr = sqr; best = u; }
            }
            return best;
        }

        void FaceTarget()
        {
            Vector3 dir = Flat(target.transform.position - transform.position);
            if (dir.sqrMagnitude < 0.001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), 360f * Time.deltaTime);
        }

        void Fire()
        {
            nextAttack = Time.time + Data.attackInterval;
            float dmg = Data.damage * DamageTable.Multiplier(Data.damageType, target.Data.armor);
            Vector3 from = transform.position + Vector3.up * 1f;
            Vector3 to = target.transform.position + Vector3.up * 1f;
            tracer.SetPosition(0, from);
            tracer.SetPosition(1, to);
            tracer.enabled = true;
            tracerOffTime = Time.time + tracerDuration;
            target.Health.TakeDamage(dmg, unit);
        }
    }
}
