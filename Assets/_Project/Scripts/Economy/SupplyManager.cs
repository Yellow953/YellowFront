using System.Collections.Generic;
using UnityEngine;
using YellowFront.Buildings;
using YellowFront.Units;

namespace YellowFront.Economy
{
    /// <summary>
    /// Distributes supply from the team stockpile to units in range of a supply point
    /// (HQ, Supply Depot, Supply Truck). Each source can only hand out a limited rate per second, and
    /// nothing is delivered when the stockpile is empty.
    /// </summary>
    public class SupplyManager : MonoBehaviour
    {
        [SerializeField] float interval = 0.5f;

        readonly List<UnitSupply> needy = new();
        float next;

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + interval;
            Tick();
        }

        void Tick()
        {
            var eco = EconomyManager.Instance;
            if (eco == null) return;

            needy.Clear();
            foreach (var u in Unit.All)
            {
                var s = u.GetComponent<UnitSupply>();
                if (s != null && s.NeedCost > 0.01f) needy.Add(s);
            }
            if (needy.Count == 0) return;

            foreach (var b in Building.All)
                if (b.Data.supplyRange > 0f && b.IsConstructed) Serve(eco, b.Team, b.transform.position, b.Data.supplyRange, b.Data.supplyRate);
            foreach (var u in Unit.All)
                if (u.Data.supplyRange > 0f) Serve(eco, u.Team, u.transform.position, u.Data.supplyRange, u.Data.supplyRate);
        }

        void Serve(EconomyManager eco, int team, Vector3 pos, float range, float rate)
        {
            float budget = rate * interval;
            float r2 = range * range;
            foreach (var s in needy)
            {
                if (budget <= 0f) break;
                if (s == null || s.Team != team) continue;
                Vector3 d = s.transform.position - pos; d.y = 0f;
                if (d.sqrMagnitude > r2) continue;
                float need = s.NeedCost;
                if (need <= 0f) continue;
                float got = eco.TakeSupply(team, Mathf.Min(need, budget));
                if (got <= 0f) break; // stockpile is empty
                s.Receive(got);
                budget -= got;
            }
        }
    }
}
