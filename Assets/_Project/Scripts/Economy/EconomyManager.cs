using UnityEngine;
using YellowFront.Buildings;

namespace YellowFront.Economy
{
    /// <summary>
    /// Per-team money. Supply trucks haul crates from supply piles to a depot and each load is sold for dollars
    /// (processing plants raise the value and add a small trickle). The headquarters and houses pay a steady income.
    /// </summary>
    public class EconomyManager : MonoBehaviour
    {
        public static EconomyManager Instance { get; private set; }

        [SerializeField] int teamCount = 2;
        [SerializeField] int startDollars = 1000;

        float[] dollars, handicap;

        /// <summary>The income setting of this match.</summary>
        public float IncomeScale { get; private set; } = 1f;

        void Awake()
        {
            Instance = this;
            IncomeScale = YellowFront.Core.MatchSettings.IncomeScale;
            float stock = YellowFront.Core.MatchSettings.ResourceScale;
            dollars = new float[teamCount];
            handicap = new float[teamCount];
            for (int i = 0; i < teamCount; i++) { dollars[i] = startDollars * stock; handicap[i] = 1f; }
        }

        void Update()
        {
            for (int t = 0; t < teamCount; t++)
            {
                dollars[t] += PassiveIncome(t) * Time.deltaTime;
            }
        }

        public int Dollars(int team) => Mathf.FloorToInt(dollars[team]);

        /// <summary>Multiplies everything a team earns (AI difficulty).</summary>
        public void SetHandicap(int team, float scale) => handicap[team] = scale;

        /// <summary>Dollars per second that need no hauling.</summary>
        public float PassiveIncome(int team)
        {
            float inc = 0f;
            foreach (var b in Building.All)
                if (b.Team == team && b.IsConstructed) inc += b.Data.dollarsPerSecond;
            return inc * IncomeScale * handicap[team];
        }

        /// <summary>A truck unloading at a depot.</summary>
        public void Deliver(int team, float load)
        {
            float bonus = 0f;
            foreach (var b in Building.All)
                if (b.Team == team && b.IsConstructed) bonus += b.Data.deliveryBonus;
            dollars[team] += load * (1f + bonus) * IncomeScale * handicap[team];
        }

        public bool CanAfford(int team, Cost c) => dollars[team] >= c.dollars;

        public bool TrySpend(int team, Cost c)
        {
            if (!CanAfford(team, c)) return false;
            dollars[team] -= c.dollars;
            return true;
        }

        public void Refund(int team, Cost c) => dollars[team] += c.dollars;
    }
}
