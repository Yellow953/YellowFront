using UnityEngine;
using YellowFront.Buildings;

namespace YellowFront.Economy
{
    /// <summary>
    /// Per-team Supplies and Manpower. Supplies are hauled by trucks from supply piles to a depot (processing plants
    /// raise the value of each load and add a small trickle). Manpower comes from the headquarters and from houses.
    /// </summary>
    public class EconomyManager : MonoBehaviour
    {
        public static EconomyManager Instance { get; private set; }

        [SerializeField] int teamCount = 2;
        [SerializeField] int startSupplies = 800;
        [SerializeField] int startManpower = 200;

        float[] manpower, supplies, handicap;

        /// <summary>The income setting of this match.</summary>
        public float IncomeScale { get; private set; } = 1f;

        void Awake()
        {
            Instance = this;
            IncomeScale = YellowFront.Core.MatchSettings.IncomeScale;
            float stock = YellowFront.Core.MatchSettings.ResourceScale;
            manpower = new float[teamCount];
            supplies = new float[teamCount];
            handicap = new float[teamCount];
            for (int i = 0; i < teamCount; i++) { manpower[i] = startManpower * stock; supplies[i] = startSupplies * stock; handicap[i] = 1f; }
        }

        void Update()
        {
            for (int t = 0; t < teamCount; t++)
            {
                var inc = PassiveIncome(t) * Time.deltaTime;
                supplies[t] += inc.x;
                manpower[t] += inc.y;
            }
        }

        public int Manpower(int team) => Mathf.FloorToInt(manpower[team]);
        public int Supplies(int team) => Mathf.FloorToInt(supplies[team]);

        /// <summary>Multiplies everything a team earns (AI difficulty).</summary>
        public void SetHandicap(int team, float scale) => handicap[team] = scale;

        /// <summary>Income per second that needs no hauling: x = Supplies, y = Manpower.</summary>
        public Vector2 PassiveIncome(int team)
        {
            var inc = Vector2.zero;
            foreach (var b in Building.All)
                if (b.Team == team && b.IsConstructed) inc += new Vector2(b.Data.suppliesPerSecond, b.Data.manpowerPerSecond);
            return inc * (IncomeScale * handicap[team]);
        }

        /// <summary>A truck unloading at a depot.</summary>
        public void Deliver(int team, float load)
        {
            float bonus = 0f;
            foreach (var b in Building.All)
                if (b.Team == team && b.IsConstructed) bonus += b.Data.deliveryBonus;
            supplies[team] += load * (1f + bonus) * IncomeScale * handicap[team];
        }

        public bool CanAfford(int team, Cost c) => manpower[team] >= c.manpower && supplies[team] >= c.supplies;

        public bool TrySpend(int team, Cost c)
        {
            if (!CanAfford(team, c)) return false;
            manpower[team] -= c.manpower;
            supplies[team] -= c.supplies;
            return true;
        }

        public void Refund(int team, Cost c)
        {
            manpower[team] += c.manpower;
            supplies[team] += c.supplies;
        }
    }
}
