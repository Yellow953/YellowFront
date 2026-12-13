using UnityEngine;
using YellowFront.Buildings;
using YellowFront.Economy;

namespace YellowFront.Units
{
    /// <summary>
    /// A supply truck's round trip: load at a supply pile, unload at a friendly depot, repeat. It starts by itself;
    /// a direct order releases it until it is sent to a pile or back to a depot.
    /// </summary>
    [RequireComponent(typeof(Unit), typeof(UnitMover))]
    public class SupplyHauler : MonoBehaviour, IWorker
    {
        const float LoadSeconds = 3f, UnloadSeconds = 1.5f;
        const float PileReach = 7f, DepotReach = 4f;

        Unit unit;
        UnitMover mover;
        SupplyPile pile;
        float timer, nextPath;

        public float Load { get; private set; }
        public bool Active { get; private set; } = true;

        void Awake()
        {
            unit = GetComponent<Unit>();
            mover = GetComponent<UnitMover>();
        }

        public void Release() => Active = false;

        /// <summary>Back to work, optionally from a particular pile.</summary>
        public void Resume(SupplyPile from = null)
        {
            Active = true;
            if (from != null) pile = from;
            timer = 0f;
            nextPath = 0f;
        }

        void Update()
        {
            if (!Active) return;
            var depot = NearestDepot(Load > 0f || pile == null ? transform.position : pile.transform.position);

            if (Load <= 0f)
            {
                if (depot == null) return; // nowhere to take it
                if (pile == null) pile = NearestPile(depot.transform.position);
                if (pile == null) return;
                var d = pile.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude > PileReach) { GoTo(pile.transform.position); return; }
                if (!Waited(LoadSeconds)) return;
                Load = pile.Take(unit.Data.cargo);
            }
            else
            {
                if (depot == null) return;
                if (depot.EdgeDistance(transform.position) > DepotReach) { GoTo(depot.Approach(transform.position)); return; }
                if (!Waited(UnloadSeconds)) return;
                EconomyManager.Instance.Deliver(unit.Team, Load);
                Load = 0f;
            }
        }

        bool Waited(float seconds)
        {
            mover.Stop();
            timer += Time.deltaTime;
            if (timer < seconds) return false;
            timer = 0f;
            nextPath = 0f;
            return true;
        }

        void GoTo(Vector3 point)
        {
            timer = 0f;
            if (Time.time < nextPath) return;
            nextPath = Time.time + 1f;
            mover.MoveTo(point, 10f);
        }

        Building NearestDepot(Vector3 from)
        {
            Building best = null;
            float bestDistance = float.MaxValue;
            foreach (var b in Building.All)
            {
                if (b.Team != unit.Team || !b.Data.isDropOff || !b.IsConstructed) continue;
                float d = (b.transform.position - from).sqrMagnitude;
                if (d < bestDistance) { best = b; bestDistance = d; }
            }
            return best;
        }

        static SupplyPile NearestPile(Vector3 from)
        {
            SupplyPile best = null;
            float bestDistance = float.MaxValue;
            foreach (var p in SupplyPile.All)
            {
                float d = (p.transform.position - from).sqrMagnitude;
                if (d < bestDistance) { best = p; bestDistance = d; }
            }
            return best;
        }
    }
}
