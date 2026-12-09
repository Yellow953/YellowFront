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
        [SerializeField] float baseManpowerPerSecond = 0.5f;
        [SerializeField] float baseMaterielPerSecond = 0.25f;

        float[] manpower, materiel;

        void Awake()
        {
            Instance = this;
            manpower = new float[teamCount];
            materiel = new float[teamCount];
            for (int i = 0; i < teamCount; i++) { manpower[i] = startManpower; materiel[i] = startMateriel; }
        }

        void Update()
        {
            for (int t = 0; t < teamCount; t++)
            {
                manpower[t] += baseManpowerPerSecond * Time.deltaTime;
                materiel[t] += baseMaterielPerSecond * Time.deltaTime;
            }
        }

        public int Manpower(int team) => Mathf.FloorToInt(manpower[team]);
        public int Materiel(int team) => Mathf.FloorToInt(materiel[team]);

        public bool CanAfford(int team, Cost c) => manpower[team] >= c.manpower && materiel[team] >= c.materiel;

        public bool TrySpend(int team, Cost c)
        {
            if (!CanAfford(team, c)) return false;
            manpower[team] -= c.manpower;
            materiel[team] -= c.materiel;
            return true;
        }

        public void Refund(int team, Cost c) => AddIncome(team, c.manpower, c.materiel);

        public void AddIncome(int team, float mp, float mat)
        {
            if (team < 0 || team >= teamCount) return;
            manpower[team] += mp;
            materiel[team] += mat;
        }

        /// <summary>Current income per second for a team (base + sectors).</summary>
        public Vector2 IncomePerSecond(int team)
        {
            var inc = new Vector2(baseManpowerPerSecond, baseMaterielPerSecond);
            foreach (var s in Sector.All)
                if (s.Owner == team) inc += new Vector2(s.manpowerPerSecond, s.materielPerSecond);
            return inc;
        }
    }
}
