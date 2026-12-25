using UnityEngine;
using YellowFront.Buildings;
using YellowFront.Core;

namespace YellowFront.Units
{
    /// <summary>
    /// A dozer. It drives to a building site and works there: construction only advances while a dozer is at it.
    /// It repairs damaged buildings the same way, and one of the player's that is left idle goes to mend them unasked.
    /// </summary>
    [RequireComponent(typeof(Unit), typeof(UnitMover))]
    public class Builder : MonoBehaviour, IWorker
    {
        const float Reach = 4f;   // from the edge of the footprint

        const float LookRange = 40f;   // how far an idle dozer notices damage

        UnitMover mover;
        Unit unit;
        float nextPath, nextLook;

        public Building Job { get; private set; }
        public bool IsIdle => Job == null;
        public bool IsWorking { get; private set; }

        void Awake()
        {
            mover = GetComponent<UnitMover>();
            unit = GetComponent<Unit>();
        }

        // Only when it has nothing to do and has stopped, so it never overrides a move order. The AI assigns its own.
        void LookForDamage()
        {
            if (Time.time < nextLook || !mover.HasArrived) return;
            nextLook = Time.time + 1f;
            if (GameContext.Instance == null || unit.Team != GameContext.Instance.PlayerTeam) return;
            float best = LookRange;
            foreach (var b in Building.All)
            {
                if (b.Team != unit.Team || !b.IsConstructed || !b.NeedsWork) continue;
                float d = b.EdgeDistance(transform.position);
                if (d < best) { best = d; Assign(b); }
            }
        }

        public void Assign(Building building)
        {
            Job = building;
            IsWorking = false;
            nextPath = 0f;
        }

        public void Release()
        {
            Job = null;
            IsWorking = false;
        }

        void Update()
        {
            IsWorking = false;
            if (Job == null) { LookForDamage(); return; }
            if (!Job.NeedsWork) { Job = null; mover.Stop(); return; }

            if (Job.EdgeDistance(transform.position) <= Reach)
            {
                mover.Stop();
                var to = Job.transform.position - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), 180f * Time.deltaTime);
                IsWorking = true;
                Job.Work(Time.deltaTime);
            }
            else if (Time.time >= nextPath)
            {
                nextPath = Time.time + 1f;
                mover.MoveTo(Job.Approach(transform.position), 10f);
            }
        }
    }
}
