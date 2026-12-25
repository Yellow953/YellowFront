using System.Collections.Generic;
using UnityEngine;
using YellowFront.Buildings;
using YellowFront.Core;
using YellowFront.Economy;
using YellowFront.Units;

namespace YellowFront.AI
{
    /// <summary>
    /// Skirmish AI. It plays by the same rules as the player: same costs, same placement validation, same queues.
    /// Loop: keep a dozer working through the build order (house, depot, barracks, war factory, more), keep the trucks
    /// hauling and the production queues busy, defend the HQ, and attack the enemy HQ in waves that grow over time.
    /// It respects fog of war: it only reacts to enemies seen by its own units/buildings, remembers enemy buildings
    /// it has found, and until it finds the enemy base it assumes it sits opposite its own HQ.
    /// </summary>
    public class AIPlayer : MonoBehaviour
    {
        [SerializeField] int team = 1;
        [SerializeField] BuildingData barracks;
        [SerializeField] BuildingData motorPool;
        [SerializeField] BuildingData supplyDepot;
        [SerializeField] BuildingData house;
        [SerializeField] BuildingData plant;
        [SerializeField] BuildingData airfield;
        [SerializeField] BuildingData mgNest, atGun, flakGun;
        [Header("Tuning")]
        [SerializeField] float startDelay = 45f;
        [SerializeField] float thinkInterval = 1.5f;
        [SerializeField] int maxBarracks = 2;
        [SerializeField] int maxMotorPools = 2;
        [SerializeField] int maxHouses = 6;
        [SerializeField] int maxPlants = 1;
        [SerializeField] int dozers = 1;
        [SerializeField] int trucksPerDepot = 3;
        [SerializeField] int firstWaveSize = 10;
        [SerializeField] int waveGrowth = 3;
        [SerializeField] int maxWaveSize = 30;
        [SerializeField] float defendRadius = 45f;

        readonly List<Building> knownEnemyBuildings = new();
        readonly List<(Vector3 pos, float range)> eyes = new();
        float nextThink;
        int waveSize;
        BuildingData wanted; // next building we are saving up for (production keeps a reserve for it)

        public int WavesSent { get; private set; }
        float lastWaveAt;
        float waveInterval = 110f;
        public int KnownEnemyBuildings => knownEnemyBuildings.Count;

        float incomeBonus; // Hard gets +20% income, Easy -30%; Normal plays the exact same economy as the player

        public void Configure(BuildingData barracksData, BuildingData motorPoolData, BuildingData depotData, BuildingData houseData, BuildingData plantData, BuildingData airfieldData)
        {
            barracks = barracksData; motorPool = motorPoolData; supplyDepot = depotData; house = houseData; plant = plantData; airfield = airfieldData;
        }

        public void ConfigureDefences(BuildingData mg, BuildingData at, BuildingData flak) { mgNest = mg; atGun = at; flakGun = flak; }

        /// <summary>A few gun positions between home and the enemy, once the economy and army stand.</summary>
        BuildingData WantedDefence()
        {
            if (Time.timeSinceLevelLoad < defencesAfter) return null;
            int each = Difficulty.Current == AIDifficulty.Hard ? 2 : Difficulty.Current == AIDifficulty.Easy ? 0 : 1;
            if (each == 0) return mgNest != null && CountOwn(mgNest) < 1 ? mgNest : null;
            if (flakGun != null && EnemyPlane() && CountOwn(flakGun) < each + 1) return flakGun;
            if (mgNest != null && CountOwn(mgNest) < each) return mgNest;
            if (atGun != null && CountOwn(atGun) < each) return atGun;
            return null;
        }

        void ApplyDifficulty()
        {
            incomeBonus = 0.2f;   // Normal: a small edge to make up for having no human cunning
            switch (Difficulty.Current)
            {
                case AIDifficulty.Easy:
                    startDelay = 120f; thinkInterval = 3f; maxBarracks = 1; maxMotorPools = 1; maxHouses = 3; maxPlants = 0; trucksPerDepot = 2;
                    firstWaveSize = 18; waveGrowth = 1; maxWaveSize = 24; incomeBonus = -0.3f; waveInterval = 260f;
                    break;
                case AIDifficulty.Hard:
                    startDelay = 25f; thinkInterval = 1f; maxBarracks = 3; maxMotorPools = 2; maxHouses = 8; maxPlants = 2; dozers = 2; trucksPerDepot = 4;
                    firstWaveSize = 8; waveGrowth = 4; maxWaveSize = 40; incomeBonus = 0.6f; waveInterval = 80f;
                    break;
            }
        }

        void Start()
        {
            ApplyDifficulty();
            EconomyManager.Instance.SetHandicap(team, 1f + incomeBonus);
            waveSize = firstWaveSize;
            lastWaveAt = Time.time + startDelay;
        }

        void Update()
        {
            if (Time.time < nextThink) return;
            nextThink = Time.time + thinkInterval;
            var hq = FindOwn(b => b.Data.isHQ);
            if (hq == null) return; // lost the HQ
            UpdateKnowledge();
            ManageBuildings(hq);
            ManageProduction(hq);
            ManageAircraft(hq);
            ManageUnits(hq);
            ManageAbilities();
        }

        // ---------- commander abilities ----------

        float nextBarrage = 150f;

        /// <summary>Shells the thickest cluster of enemy troops it can see, and calls up reserves when it can spare the men.</summary>
        void ManageAbilities()
        {
            var abilities = Abilities.Instance;
            if (abilities == null || Difficulty.Current == AIDifficulty.Easy) return;
            if (EconomyManager.Instance.Dollars(team) > 700) abilities.Use(team, AbilityKind.Reinforce, Vector3.zero);
            if (Time.timeSinceLevelLoad < nextBarrage || !abilities.Ready(team, AbilityKind.Artillery)) return;
            int needed = Difficulty.Current == AIDifficulty.Hard ? 4 : 6;
            foreach (var u in Unit.All)
            {
                if (u.Team == team || !Seen(u.transform.position)) continue;
                int near = 0;
                bool ownTroopsThere = false;
                foreach (var o in Unit.All)
                {
                    if ((o.transform.position - u.transform.position).sqrMagnitude > 144f) continue;
                    if (o.Team == team) ownTroopsThere = true; else near++;
                }
                if (near < needed || ownTroopsThere) continue;
                abilities.Use(team, AbilityKind.Artillery, u.transform.position);
                nextBarrage = Time.timeSinceLevelLoad + 100f;
                return;
            }
        }

        bool Seen(Vector3 p)
        {
            foreach (var (pos, range) in eyes)
                if ((pos - p).sqrMagnitude <= range * range) return true;
            return false;
        }

        // ---------- buildings ----------

        void ManageBuildings(Building hq)
        {
            wanted = null;
            var builders = new List<Builder>();
            foreach (var u in Unit.All)
                if (u.Team == team && u.TryGetComponent<Builder>(out var b)) builders.Add(b);

            // finish what was started before starting anything new
            foreach (var site in Building.All)
            {
                if (site.Team != team || !site.NeedsWork || builders.Exists(b => b.Job == site)) continue;
                var free = builders.Find(b => b.IsIdle);
                if (free != null) free.Assign(site);
            }

            int nBarracks = CountOwn(barracks), nMotor = CountOwn(motorPool), nDepot = CountOwn(supplyDepot), nHouse = CountOwn(house);
            var pile = PileNeedingDepot(hq.transform.position, nDepot);
            if (nDepot == 0) wanted = supplyDepot;
            else if (nHouse == 0) wanted = house;
            else if (nBarracks == 0) wanted = barracks;
            else if (nHouse < Mathf.Min(2, maxHouses)) wanted = house;
            else if (nMotor == 0) wanted = motorPool;
            else if (pile != null) wanted = supplyDepot;
            else if (nHouse < maxHouses / 2 + 1) wanted = house;
            else if (nBarracks < maxBarracks) wanted = barracks;
            else if (CountOwn(plant) < maxPlants) wanted = plant;
            else if (nMotor < maxMotorPools) wanted = motorPool;
            else if (nHouse < maxHouses) wanted = house;
            // air power once the army and economy stand (not on Easy)
            if (Difficulty.Current != AIDifficulty.Easy && airfield != null && nMotor > 0 && CountOwn(airfield) == 0 && Time.timeSinceLevelLoad > airfieldAfter) wanted = airfield;
            var gun = nMotor > 0 ? WantedDefence() : null;
            // a machine gun nest is cheap, so the first one does not wait behind the airfield
            if (gun != null && (wanted == null || (wanted == airfield && gun == mgNest))) wanted = gun;
            if (wanted == null) return;

            var idle = builders.Find(b => b.IsIdle);
            var eco = EconomyManager.Instance;
            if (idle == null || !eco.CanAfford(team, wanted.cost)) return;

            Vector3 pos;
            bool found = wanted == supplyDepot && pile != null
                ? TryFindSiteNear(wanted, pile.transform.position, 10f, 26f, out pos) || TryFindSite(wanted, hq, out pos)
                : wanted.weapon != null ? TryFindDefenceSite(wanted, hq, out pos)
                : TryFindSite(wanted, hq, out pos);
            if (found && eco.TrySpend(team, wanted.cost))
                idle.Assign(Building.Spawn(wanted, team, pos));
        }

        // The first depot goes by the pile nearest home. Another follows once that one is running low.
        SupplyPile PileNeedingDepot(Vector3 home, int depots)
        {
            float stock = 0f;
            foreach (var p in SupplyPile.All)
                if (HasDepotNear(p.transform.position)) stock += p.Remaining;
            if (depots > 0 && (stock > 2500f || depots >= 3)) return null;

            SupplyPile best = null;
            float bestDistance = float.MaxValue;
            foreach (var p in SupplyPile.All)
            {
                float d = Vector3.Distance(home, p.transform.position);
                if (d < bestDistance && !HasDepotNear(p.transform.position)) { best = p; bestDistance = d; }
            }
            return best;
        }

        bool HasDepotNear(Vector3 p)
        {
            foreach (var b in Building.All)
                if (b.Team == team && b.Data == supplyDepot && Vector3.Distance(b.transform.position, p) < 40f) return true;
            return false;
        }

        bool TryFindSiteNear(BuildingData d, Vector3 center, float rMin, float rMax, out Vector3 site)
        {
            var placer = BuildPlacer.Instance;
            for (float r = rMin; r <= rMax; r += 4f)
            {
                for (int a = 0; a < 360; a += 30)
                {
                    float rad = a * Mathf.Deg2Rad;
                    var p = center + new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad)) * r;
                    p.x = Mathf.Round(p.x / 2f) * 2f;
                    p.z = Mathf.Round(p.z / 2f) * 2f;
                    if (placer.IsValid(d, p, team, out _)) { site = p; return true; }
                }
            }
            site = default;
            return false;
        }

        // gun positions face the enemy: out in front of the base, fanned left and right
        bool TryFindDefenceSite(BuildingData d, Building hq, out Vector3 site)
        {
            var placer = BuildPlacer.Instance;
            float ahead = hq.transform.position.z > 0f ? 180f : 0f;
            for (float r = 34f; r <= 62f; r += 7f)
                foreach (float a in new[] { -40f, 40f, -65f, 65f, -20f, 20f })
                {
                    var p = hq.transform.position + Quaternion.Euler(0f, ahead + a, 0f) * Vector3.forward * r;
                    p.x = Mathf.Round(p.x / 2f) * 2f;
                    p.z = Mathf.Round(p.z / 2f) * 2f;
                    if (placer.IsValid(d, p, team, out _)) { site = p; return true; }
                }
            return TryFindSite(d, hq, out site);
        }

        bool TryFindSite(BuildingData d, Building hq, out Vector3 site)
        {
            var placer = BuildPlacer.Instance;
            Vector3 front = team == 0 ? Vector3.forward : Vector3.back;
            Vector3 c = hq.transform.position;
            float far = d.aircraftSlots > 0 ? 150f : 62f;   // a runway needs far more room
            int step = d.aircraftSlots > 0 ? 15 : 30;
            for (float r = 22f; r <= far; r += 8f)
            {
                for (int a = 0; a < 360; a += step)
                {
                    float rad = a * Mathf.Deg2Rad;
                    var off = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
                    // keep the front of the HQ clear so units can leave
                    if (Vector3.Dot(off, front) > 0.7f) continue;
                    var p = c + off * r;
                    p.x = Mathf.Round(p.x / 2f) * 2f;
                    p.z = Mathf.Round(p.z / 2f) * 2f;
                    if (placer.IsValid(d, p, team, out _)) { site = p; return true; }
                }
            }
            site = default;
            return false;
        }

        // ---------- production ----------

        void ManageProduction(Building hq)
        {
            var eco = EconomyManager.Instance;

            // dozers and trucks first: without them there is no economy to save for
            if (CountUnits(u => u.isBuilder) < dozers) Train(hq);
            int depots = CountOwn(supplyDepot);
            if (CountUnits(u => u.IsSupplyTruck) < depots * trucksPerDepot)
                foreach (var b in Building.All)
                    if (b.Team == team && b.Data == supplyDepot) Train(b);

            // planes are dear: put money by for one now and then, or tanks and infantry spend it all first
            int planeSavings = 0;
            foreach (var b in Building.All)
            {
                if (Time.time < nextPlaneAt || b.Team != team || b.Data != airfield || !b.IsConstructed || b.Queue.Count >= 1 || b.FreeAircraftSlots <= 0) continue;
                if (CountUnits(u => u.isAircraft) >= 4) continue;
                // two fighters and two attackers; fighters first when the enemy has planes up
                var fighter = b.Data.produces[0];
                var attacker = b.Data.produces[1];
                int fighters = CountUnits(u => u == fighter), attackers = CountUnits(u => u == attacker);
                var next = fighters < attackers || (EnemyPlane() && fighters < 3) ? fighter : attacker;
                if (!CanSpendKeepingReserve(eco, next.cost, 0)) planeSavings = next.cost.dollars;
                else if (b.Enqueue(next)) nextPlaneAt = Time.time + 45f;
            }

            int tankSavings = planeSavings; // money being saved for tanks so cheap infantry cannot starve them
            foreach (var b in Building.All)
            {
                if (b.Team != team || b.Data != motorPool || !b.IsConstructed || b.Queue.Count >= 2) continue;
                var tank = Pick(b, VehicleMix, vehiclesBuilt);
                // enemy planes about and too little flak: that comes first
                if (EnemyPlane() && CountUnits(u => u.antiAir) < 2 && b.Data.produces.Count > 6) tank = b.Data.produces[6];
                if (CanSpendKeepingReserve(eco, tank.cost, planeSavings)) { if (b.Enqueue(tank)) vehiclesBuilt++; }
                else tankSavings += tank.cost.dollars;
            }
            foreach (var b in Building.All)
            {
                if (b.Team != team || b.Data != barracks || b.Queue.Count >= 2) continue;
                var infantry = Pick(b, InfantryMix, infantryBuilt);
                // a small guard is always worth buying; beyond that, save for the next building and tanks first
                bool thin = CountUnits(u => b.Data.produces.Contains(u)) < MinInfantry;
                if (thin ? eco.CanAfford(team, infantry.cost) : CanSpendKeepingReserve(eco, infantry.cost, tankSavings))
                { if (b.Enqueue(infantry)) infantryBuilt++; }
            }
        }

        const int MinInfantry = 8;

        // indices into the building's production list: mostly riflemen and medium tanks, with support mixed in
        static readonly int[] InfantryMix = { 0, 0, 2, 0, 1, 0, 0, 2 };
        static readonly int[] VehicleMix = { 0, 2, 1, 6, 0, 3, 4, 0, 5, 7 };
        int infantryBuilt, vehiclesBuilt;
        float airfieldAfter = 240f;
        float defencesAfter = 200f;
        float nextAirRaid, nextPlaneAt;

        static UnitData Pick(Building b, int[] mix, int n)
        {
            int i = mix[n % mix.Length];
            return b.Data.produces[i < b.Data.produces.Count ? i : 0];
        }

        bool EnemyPlane()
        {
            foreach (var u in Unit.All) if (u.Team != team && u.Data.isAircraft) return true;
            return false;
        }

        /// <summary>Sends rested attack planes against something the AI knows about; fighters mostly look after themselves.</summary>
        void ManageAircraft(Building hq)
        {
            if (Time.time < nextAirRaid) return;
            foreach (var u in Unit.All)
            {
                if (u.Team != team || !u.TryGetComponent<Aircraft>(out var plane) || !plane.IsIdle || plane.Holding) continue;
                Targetable best = null;
                float bd = float.MaxValue;
                foreach (var t in Targetable.All)
                {
                    if (t.Team == team || t.Team < 0 || t.Airborne || t.IsBuilding || !IsSeen(t.transform.position)) continue;
                    float d = (t.transform.position - hq.transform.position).sqrMagnitude;
                    if (d < bd) { bd = d; best = t; }
                }
                if (best != null) plane.OrderAttack(best);
                else if (!u.Data.canHitAir && TryEnemyBase(out var dest)) plane.OrderAttackMove(dest);
                nextAirRaid = Time.time + 12f;
            }
        }

        static void Train(Building b)
        {
            if (b.IsConstructed && b.Queue.Count == 0 && b.Data.produces.Count > 0) b.Enqueue(b.Data.produces[0]);
        }

        int CountUnits(System.Predicate<UnitData> match)
        {
            int n = 0;
            foreach (var u in Unit.All) if (u.Team == team && match(u.Data)) n++;
            foreach (var b in Building.All)
                if (b.Team == team)
                    foreach (var q in b.Queue) if (match(q.Unit)) n++;
            return n;
        }

        // Do not starve the next building: buy only if its price (plus any extra savings) is still there afterwards.
        bool CanSpendKeepingReserve(EconomyManager eco, Cost c, int extraReserve)
        {
            int reserve = (wanted != null ? wanted.cost.dollars : 0) + extraReserve;
            return eco.Dollars(team) >= c.dollars + reserve;
        }

        // ---------- units ----------

        void ManageUnits(Building hq)
        {
            // fighting units with nothing to do
            var idle = new List<Unit>();
            foreach (var u in Unit.All)
            {
                if (u.Team != team || !u.Data.CanAttack || u.Data.isAircraft) continue;
                var combat = u.GetComponent<UnitCombat>();
                if (combat != null && combat.IsIdle) idle.Add(u);
            }

            // 1. Defend the HQ
            Unit threat = null;
            float best = defendRadius;
            foreach (var u in Unit.All)
            {
                if (u.Team == team) continue;
                float d = Vector3.Distance(u.transform.position, hq.transform.position);
                if (d < best && IsSeen(u.transform.position)) { best = d; threat = u; }
            }
            if (threat != null)
            {
                foreach (var u in idle) u.GetComponent<UnitCombat>().OrderAttackMove(threat.transform.position);
                return;
            }

            // 2. Attack wave
            if (Time.timeSinceLevelLoad < startDelay) return;
            int ready = idle.Count;
            // A full wave goes at once; after a long lull a smaller one goes anyway, so the pressure never stops.
            bool overdue = Time.time - lastWaveAt > waveInterval && ready >= Mathf.Max(6, firstWaveSize - 3);
            if (ready >= waveSize || overdue)
            {
                if (!TryEnemyBase(out var dest)) return;
                foreach (var u in idle) u.GetComponent<UnitCombat>().OrderAttackMove(dest);
                WavesSent++;
                lastWaveAt = Time.time;
                waveSize = Mathf.Min(maxWaveSize, waveSize + waveGrowth);
            }
        }

        // Known enemy HQ first, then any known enemy building, otherwise guess the spot opposite our own HQ.
        bool TryEnemyBase(out Vector3 pos)
        {
            foreach (var b in knownEnemyBuildings)
                if (b != null && b.Data.isHQ) { pos = b.transform.position; return true; }
            foreach (var b in knownEnemyBuildings)
                if (b != null) { pos = b.transform.position; return true; }
            var hq = FindOwn(x => x.Data.isHQ);
            if (hq != null)
            {
                var p = hq.transform.position;
                pos = new Vector3(-p.x, 0f, -p.z);
                return true;
            }
            pos = default;
            return false;
        }

        // ---------- knowledge (fog of war) ----------

        /// <summary>True if any of our units or buildings can currently see this point.</summary>
        public bool IsSeen(Vector3 p)
        {
            foreach (var e in eyes)
            {
                float dx = e.pos.x - p.x, dz = e.pos.z - p.z;
                if (dx * dx + dz * dz > e.range * e.range) continue;
                if (MapGrid.Instance == null || MapGrid.Instance.HasLineOfSight(e.pos, p)) return true;
            }
            return false;
        }

        void UpdateKnowledge()
        {
            eyes.Clear();
            foreach (var t in Targetable.All)
                if (t.Team == team) eyes.Add((t.transform.position, t.VisionRange));

            knownEnemyBuildings.RemoveAll(b => b == null);
            foreach (var b in Building.All)
            {
                if (b.Team == team || knownEnemyBuildings.Contains(b)) continue;
                if (IsSeen(b.transform.position)) knownEnemyBuildings.Add(b);
            }
        }

        // ---------- helpers ----------

        Building FindOwn(System.Predicate<Building> match)
        {
            foreach (var b in Building.All) if (b.Team == team && match(b)) return b;
            return null;
        }

        int CountOwn(BuildingData d)
        {
            int n = 0;
            foreach (var b in Building.All) if (b.Team == team && b.Data == d) n++;
            return n;
        }
    }
}
