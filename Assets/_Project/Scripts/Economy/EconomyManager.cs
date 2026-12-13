using UnityEngine;

namespace YellowFront.Economy
{
    /// <summary>Per-team Manpower and Materiel. Income comes from a small base trickle plus owned sectors.</summary>
    public class EconomyManager : MonoBehaviour
    {
        public static EconomyManager Instance { get; private set; }

        [SerializeField] int teamCount = 2;
        [SerializeField] int startManpower = 300;
        [SerializeField] int startMateriel = 200;
        [SerializeField] int startSupply = 150;
        [SerializeField] float baseManpowerPerSecond = 0.5f;
        [SerializeField] float baseMaterielPerSecond = 0.25f;
        [SerializeField] float baseSupplyPerSecond = 0.5f;

        float[] manpower, materiel, supply;

        /// <summary>The income setting of this match; sectors apply it too.</summary>
        public float IncomeScale { get; private set; } = 1f;

        void Awake()
        {
            Instance = this;
            IncomeScale = YellowFront.Core.MatchSettings.IncomeScale;
            float stock = YellowFront.Core.MatchSettings.ResourceScale;
            manpower = new float[teamCount];
            materiel = new float[teamCount];
            supply = new float[teamCount];
            for (int i = 0; i < teamCount; i++) { manpower[i] = startManpower * stock; materiel[i] = startMateriel * stock; supply[i] = startSupply * stock; }
        }

        void Update()
        {
            for (int t = 0; t < teamCount; t++)
            {
                manpower[t] += baseManpowerPerSecond * IncomeScale * Time.deltaTime;
                materiel[t] += baseMaterielPerSecond * IncomeScale * Time.deltaTime;
                supply[t] += baseSupplyPerSecond * IncomeScale * Time.deltaTime;
            }
        }

        public int Manpower(int team) => Mathf.FloorToInt(manpower[team]);
        public int Materiel(int team) => Mathf.FloorToInt(materiel[team]);
        public int Supply(int team) => Mathf.FloorToInt(supply[team]);

        /// <summary>Takes up to <paramref name="amount"/> supply from the stockpile and returns how much was actually granted.</summary>
        public float TakeSupply(int team, float amount)
        {
            float got = Mathf.Min(amount, supply[team]);
            supply[team] -= got;
            return got;
        }

        public bool CanAfford(int team, Cost c) => manpower[team] >= c.manpower && materiel[team] >= c.materiel;

        public bool TrySpend(int team, Cost c)
        {
            if (!CanAfford(team, c)) return false;
            manpower[team] -= c.manpower;
            materiel[team] -= c.materiel;
            return true;
        }

        public void Refund(int team, Cost c) => AddIncome(team, c.manpower, c.materiel);

        public void AddIncome(int team, float mp, float mat, float sup = 0f)
        {
            if (team < 0 || team >= teamCount) return;
            manpower[team] += mp;
            materiel[team] += mat;
            supply[team] += sup;
        }

        /// <summary>Current income per second for a team: x = Manpower, y = Materiel, z = Supply (base + sectors).</summary>
        public Vector3 IncomePerSecond(int team)
        {
            var inc = new Vector3(baseManpowerPerSecond, baseMaterielPerSecond, baseSupplyPerSecond);
            foreach (var s in Sector.All)
                if (s.Owner == team) inc += new Vector3(s.manpowerPerSecond, s.materielPerSecond, s.supplyPerSecond);
            return inc * IncomeScale;
        }
    }
}
