using UnityEngine;
using UnityEngine.AI;
using YellowFront.Core;

namespace YellowFront.Units
{
    /// <summary>
    /// Orders, auto-targeting, chasing and firing.
    /// Move: ignore enemies until arrival. Attack: chase one target. AttackMove: walk to a point, engaging anything met on the way.
    /// With no order the unit engages the nearest enemy inside its sight range (units are preferred over buildings).
    /// A unit under fire goes after its attacker, even one beyond its sight, and so do idle comrades next to it.
    /// </summary>
    [RequireComponent(typeof(Unit))]
    public class UnitCombat : MonoBehaviour
    {
        enum Order { None, Move, Attack, AttackMove, Guard }

        // Attack-move points are often building centres (inside a carved hole), so search wider for walkable ground.
        const float AttackMoveSampleRadius = 30f;
        const float ProvokedTime = 5f;   // how long a unit keeps after an attacker it cannot see
        const float AlertRadius = 12f;   // comrades this close to a victim react too
        const float GuardSlack = 14f;    // how far past weapon range a guard chases from its post

        [SerializeField] Material tracerMaterial;
        [SerializeField] float tracerDuration = 0.08f;

        protected Unit unit;
        UnitMover mover;
        NavMeshAgent agent;
        LineRenderer tracer;
        Order order;
        Targetable target;
        Vector3 attackMoveDest;
        bool engaged; // AttackMove only: currently fighting something on the way
        float nextAttack, nextScan, nextRepath, tracerOffTime;
        float provokedUntil, stalled, movedAt = -100f;
        Vector3 post, postOffset;   // Guard: where to stand, or the offset from the one being guarded
        Targetable ward;
        float nextPost;

        public bool Guarding => order == Order.Guard;
        Vector3 Post => ward != null ? ward.transform.position + postOffset : post;
        public float GuardRadius => Mathf.Max(Data.sightRange, Data.attackRange);

        protected UnitData Data => unit.Data;
        public virtual bool IsIdle => order == Order.None && target == null;
        /// <summary>Hold position: fires at anything in range but never chases. Any move, attack or stop order ends it.</summary>
        public bool Holding { get; protected set; }

        /// <summary>Drops the current order and stands still.</summary>
        public virtual void Stop()
        {
            unit.Pending = null;
            order = Order.None;
            target = null;
            engaged = false;
            Holding = false;
            mover.Stop();
        }

        public virtual void HoldPosition()
        {
            Stop();
            Holding = true;
        }

        /// <summary>
        /// Generals-style guard: stay by a spot (or follow a friend), go after anything that comes near, then come back.
        /// </summary>
        /// <param name="friend">Unit or building to guard; null guards the point itself.</param>
        public virtual void OrderGuard(Vector3 point, Targetable friend = null)
        {
            Stop();
            order = Order.Guard;
            ward = friend != null && friend.gameObject != gameObject ? friend : null;
            post = point;
            postOffset = Vector3.zero;
            if (ward != null)
            {
                var away = Flat(point - ward.transform.position);
                if (away.magnitude < ward.Radius + Data.radius + 2f) away = (away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward) * (ward.Radius + Data.radius + 2f);
                postOffset = away;
            }
            nextPost = 0f;
        }

        /// <summary>True if a guard may go after this enemy without leaving its post too far.</summary>
        bool WorthGuarding(Targetable t)
        {
            float fromPost = Flat(t.transform.position - Post).magnitude - t.Radius;
            return fromPost <= GuardRadius && Flat(transform.position - Post).magnitude <= Data.attackRange + GuardSlack
                   || EdgeDistance(t) <= Weapons.Range(Data, t);
        }

        void ReturnToPost()
        {
            if (Time.time < nextPost) return;
            nextPost = Time.time + 0.5f;
            float off = Flat(transform.position - Post).magnitude;
            if (off > (ward != null ? 3f : 2.5f)) mover.MoveTo(Post, AttackMoveSampleRadius);
        }

        protected virtual void Awake()
        {
            unit = GetComponent<Unit>();
            mover = GetComponent<UnitMover>();
            agent = GetComponent<NavMeshAgent>();
            if (agent != null) { agent.speed = Data.moveSpeed; agent.radius = Data.radius; }

            tracer = Weapons.MakeTracer(gameObject, tracerMaterial);
            nextScan = Time.time + Random.value * 0.25f;
            GetComponent<Health>().Damaged += OnDamaged;
        }

        void OnDamaged(Unit attacker)
        {
            if (attacker == null || attacker.Team == unit.Team) return;
            foreach (var u in Unit.All)
                if (u.Team == unit.Team && (u.transform.position - transform.position).sqrMagnitude <= AlertRadius * AlertRadius
                    && u.TryGetComponent<UnitCombat>(out var combat))
                    combat.Retaliate(attacker);
        }

        /// <summary>Turns on an attacker. A player's move or attack order is left alone.</summary>
        void Retaliate(Unit attacker)
        {
            if (!Data.CanAttack || order == Order.Move || order == Order.Attack) return;
            var enemy = attacker.Shelter != null ? attacker.Shelter.Target : attacker.GetComponent<Targetable>();
            if (enemy == null || !enemy.isActiveAndEnabled || !CanHit(enemy)) return;
            if (order == Order.Guard && !WorthGuarding(enemy)) return;
            // already trading fire with another unit: finish that fight first
            if (TargetValid(target) && target != enemy && (!target.IsBuilding || target.Armed)
                && EdgeDistance(target) <= Weapons.Range(Data, target) && HasLineOfSight(target)) return;
            if (target != enemy) nextRepath = 0f;
            target = enemy;
            provokedUntil = Time.time + ProvokedTime;
            if (order == Order.AttackMove) engaged = true;
        }

        /// <summary>
        /// Arrived, or as close as it will get: in a group, units block each other short of their
        /// destinations, and would otherwise keep "moving" (and ignoring enemies) for ever.
        /// </summary>
        bool MoveFinished()
        {
            if (mover.HasArrived) return true;
            bool stuckNearEnd = !agent.pathPending && agent.remainingDistance < 8f && agent.velocity.sqrMagnitude < 0.5f;
            stalled = stuckNearEnd ? stalled + Time.deltaTime : 0f;
            if (stalled < 1f) return false;
            mover.Stop();
            return true;
        }

        /// <param name="sampleRadius">Raise this when the point may be a building centre (inside a carved NavMesh hole).</param>
        public virtual void OrderMove(Vector3 point, float sampleRadius = 5f)
        {
            unit.Pending = null;
            Holding = false;
            order = Order.Move;
            stalled = 0f;
            target = null;
            engaged = false;
            mover.MoveTo(point, sampleRadius);
        }

        public virtual void OrderAttackMove(Vector3 point)
        {
            unit.Pending = null;
            Holding = false;
            order = Order.AttackMove;
            attackMoveDest = point;
            target = null;
            engaged = false;
            mover.MoveTo(point, AttackMoveSampleRadius);
        }

        public virtual void OrderAttack(Targetable enemy)
        {
            if (!CanHit(enemy)) return; // e.g. supply trucks, or a rifle against a plane
            unit.Pending = null;
            Holding = false;
            order = Order.Attack;
            target = enemy;
            engaged = false;
            nextRepath = 0f;
        }

        public bool CanHit(Targetable t) => Data.CanAttack && t != null && (!t.Airborne || Data.canHitAir);

        protected void FadeTracer() { if (tracer.enabled && Time.time >= tracerOffTime) tracer.enabled = false; }

        protected virtual void Update()
        {
            if (agent.velocity.sqrMagnitude > 0.2f) movedAt = Time.time;
            if (tracer.enabled && Time.time >= tracerOffTime) tracer.enabled = false;

            if (order == Order.Move)
            {
                if (!MoveFinished()) return;
                order = Order.None;
            }

            if (!Data.CanAttack)
            {
                if (order == Order.AttackMove && mover.HasArrived) order = Order.None;
                return;
            }

            if (!TargetValid(target) || !CanHit(target))
            {
                target = null;
                if (order == Order.Attack) order = Order.None;
                if (order == Order.AttackMove && engaged) ResumeAttackMove();
                if (Time.time >= nextScan)
                {
                    nextScan = Time.time + 0.25f;
                    target = FindNearestEnemy();
                    if (target != null && order == Order.AttackMove) engaged = true;
                    if (target != null && order == Order.Guard) nextRepath = 0f;
                }
            }
            else if (order == Order.Guard && !WorthGuarding(target))
                target = null;
            else if (order != Order.Attack && order != Order.Guard && Time.time >= provokedUntil && EdgeDistance(target) > Data.sightRange * 1.2f
                     && EdgeDistance(target) > Weapons.Range(Data, target))
            {
                target = null; // wandered out of sight; give up
                if (order == Order.AttackMove && engaged) ResumeAttackMove();
            }

            if (target == null)
            {
                RestTurret();
                if (order == Order.AttackMove && !engaged && mover.HasArrived) order = Order.None;
                if (order == Order.Guard) ReturnToPost();
                return;
            }

            float dist = EdgeDistance(target);
            float range = Weapons.Range(Data, target);
            bool clearShot = HasLineOfSight(target);
            if (Holding && (dist > range || !clearShot)) { target = null; return; }   // holds the ground: no chasing
            if (dist < Data.minRange)
            {
                // too close for artillery: a direct order backs off, otherwise look for something further away
                if (order != Order.Attack) { target = null; return; }
                if (Time.time >= nextRepath)
                {
                    nextRepath = Time.time + 1f;
                    var away = Flat(transform.position - target.transform.position).normalized;
                    agent.stoppingDistance = 0.3f;
                    mover.MoveTo(target.transform.position + away * (Data.minRange + 6f), 12f);
                }
                return;
            }
            if (dist > range || !clearShot)
            {
                // Out of range, or terrain is in the way: move (around it) until we have a shot.
                agent.stoppingDistance = clearShot ? range * 0.85f + target.Radius : 1f;
                if (Time.time >= nextRepath)
                {
                    nextRepath = Time.time + 0.3f;
                    agent.SetDestination(target.transform.position);
                }
                return;
            }

            if (agent.hasPath) agent.ResetPath();
            bool aimed = FaceTarget();
            if (aimed && Time.time >= nextAttack && Time.time - movedAt >= Data.setupTime) Fire(target);
        }

        void ResumeAttackMove()
        {
            engaged = false;
            mover.MoveTo(attackMoveDest, AttackMoveSampleRadius);
        }

        bool HasLineOfSight(Targetable t) =>
            t.Airborne || Data.splashRadius > 0f || MapGrid.Instance == null || MapGrid.Instance.HasLineOfSight(transform.position, t.transform.position);

        protected static bool TargetValid(Targetable t) => t != null && !t.Health.IsDead;
        protected static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
        float EdgeDistance(Targetable t) => Flat(t.transform.position - transform.position).magnitude - t.Radius;

        Targetable FindNearestEnemy()
        {
            Targetable bestPlane = null, bestUnit = null, bestBuilding = null;
            bool artillery = Data.splashRadius > 0f;   // fires as far as its comrades can see
            float reach = artillery ? Data.attackRange : Data.sightRange;
            float bp = Mathf.Max(reach, Data.airRange), bu = reach, bb = reach;
            foreach (var t in Targetable.All)
            {
                if (t.Team == unit.Team || t.Team < 0 || t.Health.IsDead || !CanHit(t)) continue;
                float d = EdgeDistance(t);
                if (d < Data.minRange || (artillery && d > Data.sightRange && !Spotted(t))) continue;
                if (order == Order.Guard && !WorthGuarding(t)) continue;
                if (Data.antiAir && t.Airborne) { if (d < bp) { bp = d; bestPlane = t; } }
                else if (t.IsBuilding && !t.Armed) { if (d < bb && HasLineOfSight(t)) { bb = d; bestBuilding = t; } }
                else if (d < bu && HasLineOfSight(t)) { bu = d; bestUnit = t; }
            }
            return bestPlane != null ? bestPlane : bestUnit != null ? bestUnit : bestBuilding;
        }

        bool Spotted(Targetable enemy)
        {
            foreach (var t in Targetable.All)
                if (t.Team == unit.Team && (t.transform.position - enemy.transform.position).sqrMagnitude <= t.VisionRange * t.VisionRange) return true;
            return false;
        }

        /// <summary>Turns the turret (or the whole unit if it has none) towards the target. True when aimed.</summary>
        bool FaceTarget()
        {
            Vector3 dir = Flat(target.transform.position - transform.position);
            if (dir.sqrMagnitude < 0.001f) return true;
            var tr = Turret;
            if (tr == null)
            {
                var want0 = Quaternion.LookRotation(dir);
                float rate = Data.turnSpeed > 0f ? Data.turnSpeed : 360f;
                transform.rotation = Quaternion.RotateTowards(transform.rotation, want0, rate * Time.deltaTime);
                return Data.turnSpeed <= 0f || Quaternion.Angle(transform.rotation, want0) <= AimTolerance;
            }
            float want = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            float have = tr.eulerAngles.y;
            float next = Mathf.MoveTowardsAngle(have, want, TurretSpeed * Time.deltaTime);
            tr.rotation = Quaternion.Euler(0f, next, 0f);
            return Mathf.Abs(Mathf.DeltaAngle(next, want)) <= AimTolerance;
        }

        /// <summary>Between fights the turret swings back to face the front of the hull.</summary>
        void RestTurret()
        {
            var tr = Turret;
            if (tr == null) return;
            float next = Mathf.MoveTowardsAngle(tr.eulerAngles.y, transform.eulerAngles.y, TurretSpeed * 0.6f * Time.deltaTime);
            tr.rotation = Quaternion.Euler(0f, next, 0f);
        }

        public float LastShotTime { get; private set; } = -100f;
        /// <summary>How long a soldier keeps the weapon shouldered after a shot: until a little after the next one is due.</summary>
        public float AimHold => Data.attackInterval + 0.8f;

        Transform turret;
        bool turretSearched;
        const float TurretSpeed = 100f;     // degrees per second
        const float AimTolerance = 6f;

        /// <summary>The model's separate "turret" node, if it has one (tanks): it aims on its own while the hull stays put.</summary>
        Transform Turret
        {
            get
            {
                if (!turretSearched)
                {
                    turretSearched = true;
                    foreach (var t in GetComponentsInChildren<Transform>(true))
                        if (t.name == "turret") { turret = t; break; }
                }
                return turret;
            }
        }

        protected void Fire(Targetable target)
        {
            nextAttack = Time.time + Data.attackInterval;
            LastShotTime = Time.time;
            var tr = Turret;
            bool cannon = Data.damageType != DamageType.Flak && Data.damageType != DamageType.SmallArms && (tr != null || Data.heavyGun);
            Vector3 from = tr != null ? tr.position + tr.forward * (cannon ? 3.8f : 2f) + Vector3.up * (cannon ? 0.3f : 0.8f)
                : Data.isAircraft ? transform.position + transform.forward * 3f
                : cannon ? transform.position + Vector3.up * 1.5f + transform.forward * 3f
                : transform.position + Vector3.up * 1.6f + transform.forward * 0.8f;
            Weapons.Fire(Data, unit, unit.Team, from, target, cannon, tracer, unit.DamageBonus);
            tracerOffTime = Time.time + tracerDuration;
        }
    }
}
