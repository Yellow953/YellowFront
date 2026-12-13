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
    /// Loop: build order (Barracks -> Motor Pool -> more), keep production queues busy, send small squads to capture
    /// sectors, defend the HQ, and attack the enemy HQ in waves that grow over time.
    /// It respects fog of war: it only reacts to enemies seen by its own units/buildings, remembers enemy buildings
    /// it has found, and until it finds the enemy base it assumes it sits opposite its own HQ.
    /// </summary>
    public class AIPlayer : MonoBehaviour
    {
        [SerializeField] int team = 1;
        [SerializeField] BuildingData barracks;
        [SerializeField] BuildingData motorPool;
        [SerializeField] BuildingData supplyDepot;
        [Header("Tuning")]
        [SerializeField] float startDelay = 45f;
        [SerializeField] float thinkInterval = 1.5f;
        [SerializeField] int maxBarracks = 2;
        [SerializeField] int maxMotorPools = 2;
        [SerializeField] int maxDepots = 3;
        [SerializeField] int captureSquadSize = 3;
        [SerializeField] int maxCaptureSquads = 2;
        [SerializeField] int firstWaveSize = 10;
        [SerializeField] int waveGrowth = 3;
        [SerializeField] int maxWaveSize = 30;
        [SerializeField] float defendRadius = 45f;

        readonly Dictionary<Sector, List<Unit>> captors = new();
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

        public void Configure(BuildingData barracksData, BuildingData motorPoolData, BuildingData depotData)
        {
            barracks = barracksData; motorPool = motorPoolData; supplyDepot = depotData;
        }

        void ApplyDifficulty()
        {
            incomeBonus = 0.2f;   // Normal: a small edge to make up for having no human cunning
            switch (Difficulty.Current)
            {
                case AIDifficulty.Easy:
                    startDelay = 120f; thinkInterval = 3f; maxBarracks = 1; maxMotorPools = 1; maxDepots = 1;
                    maxCaptureSquads = 1; firstWaveSize = 18; waveGrowth = 1; maxWaveSize = 24; incomeBonus = -0.3f; waveInterval = 260f;
                    break;
                case AIDifficulty.Hard:
                    startDelay = 25f; thinkInterval = 1f; maxBarracks = 3; maxMotorPools = 2; maxDepots = 4;
                    maxCaptureSquads = 3; firstWaveSize = 8; waveGrowth = 4; maxWaveSize = 40; incomeBonus = 0.6f; waveInterval = 80f;
                    break;
            }
        }

        void Start()
        {
            ApplyDifficulty();
            waveSize = firstWaveSize;
            nextThink = Time.time + startDelay;
            lastWaveAt = Time.time + startDelay;
        }

        void Update()
        {
            if (incomeBonus != 0f)
            {
                var inc = EconomyManager.Instance.IncomePerSecond(team) * (incomeBonus * Time.deltaTime);
                EconomyManager.Instance.AddIncome(team, inc.x, inc.y, inc.z);
            }
            if (Time.time < nextThink) return;
            nextThink = Time.time + thinkInterval;
            var hq = FindOwn(b => b.Data.isHQ);
            if (hq == null) return; // lost the HQ
            UpdateKnowledge();
            ManageBuildings(hq);
            ManageProduction();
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
            if (EconomyManager.Instance.Manpower(team) > 320) abilities.Use(team, AbilityKind.Reinforce, Vector3.zero);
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
            int nBarracks = CountOwn(barracks), nMotor = CountOwn(motorPool), nDepot = CountOwn(supplyDepot);
            Sector depotSector = nDepot > 0 ? SectorNeedingDepot() : null;
            wanted = null;
            if (nBarracks == 0) wanted = barracks;
            else if (nMotor == 0) wanted = motorPool;
            else if (nDepot == 0) wanted = supplyDepot;
            else if (nBarracks < maxBarracks) wanted = barracks;
            else if (nMotor < maxMotorPools) wanted = motorPool;
            else if (nDepot < maxDepots && depotSector != null) wanted = supplyDepot;
            if (wanted == null) return;

            var eco = EconomyManager.Instance;
            if (!eco.CanAfford(team, wanted.cost)) return;

            Vector3 pos;
            bool found = (wanted == supplyDepot && nDepot > 0)
                ? TryFindSiteNear(wanted, depotSector.transform.position, 6f, 18f, out pos)
                : TryFindSite(wanted, hq, out pos);
            if (found && eco.TrySpend(team, wanted.cost))
                Building.Spawn(wanted, team, pos);
        }

        // An owned sector with no friendly depot nearby: forward supply points keep the army fed.
        Sector SectorNeedingDepot()
        {
            foreach (var s in Sector.All)
            {
                if (s.Owner != team) continue;
                bool covered = false;
                foreach (var b in Building.All)
                {
                    if (b.Team != team || b.Data != supplyDepot) continue;
                    Vector3 d = b.transform.position - s.transform.position; d.y = 0f;
                    if (d.magnitude < 40f) { covered = true; break; }
                }
                if (!covered) return s;
            }
            return null;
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

        bool TryFindSite(BuildingData d, Building hq, out Vector3 site)
        {
            var placer = BuildPlacer.Instance;
            Vector3 front = team == 0 ? Vector3.forward : Vector3.back;
            Vector3 c = hq.transform.position;
            for (float r = 24f; r <= 44f; r += 8f)
            {
                for (int a = 0; a < 360; a += 30)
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

        void ManageProduction()
        {
            var eco = EconomyManager.Instance;
            int heavyMpReserve = 0; // Manpower being saved for heavy units (tanks) so cheap infantry cannot starve them

            // Pass 1: heavy producers (units that cost Materiel)
            foreach (var b in Building.All)
            {
                if (b.Team != team || b.Data.produces.Count == 0 || b.Queue.Count >= 2) continue;
                var unit = ChooseUnit(b);
                if (unit.cost.materiel <= 0) continue;
                if (unit.IsSupplyTruck && eco.CanAfford(team, unit.cost)) b.Enqueue(unit); // trucks are essential: skip the savings reserve
                else if (CanSpendKeepingReserve(eco, unit.cost, 0)) b.Enqueue(unit);
                else if (eco.Materiel(team) >= unit.cost.materiel) heavyMpReserve += unit.cost.manpower;
            }

            // Pass 2: cheap producers, leaving Manpower for the heavy units above
            foreach (var b in Building.All)
            {
                if (b.Team != team || b.Data.produces.Count == 0 || b.Queue.Count >= 2) continue;
                var unit = ChooseUnit(b);
                if (unit.cost.materiel > 0) continue;
                if (CanSpendKeepingReserve(eco, unit.cost, heavyMpReserve)) b.Enqueue(unit);
            }
        }

        // Mostly the main unit, but keep roughly one supply truck per 10 combat units.
        UnitData ChooseUnit(Building b)
        {
            UnitData truck = null, main = null;
            foreach (var u in b.Data.produces)
            {
                if (u.IsSupplyTruck) truck = u;
                else if (main == null) main = u;
            }
            if (truck == null) return main != null ? main : b.Data.produces[0];

            int trucks = 0, combat = 0;
            foreach (var u in Unit.All)
            {
                if (u.Team != team) continue;
                if (u.Data.IsSupplyTruck) trucks++; else combat++;
            }
            foreach (var building in Building.All)
            {
                if (building.Team != team) continue;
                foreach (var q in building.Queue) if (q.Unit.IsSupplyTruck) trucks++;
            }
            int wantedTrucks = Mathf.Min(4, 1 + combat / 10);
            return trucks < wantedTrucks ? truck : (main != null ? main : truck);
        }

        // Do not starve the next building: only keep a reserve in resources the unit actually spends.
        bool CanSpendKeepingReserve(EconomyManager eco, Cost c, int extraMpReserve)
        {
            int reserveMp = (wanted != null ? wanted.cost.manpower : 0) + extraMpReserve;
            int reserveMat = wanted != null ? wanted.cost.materiel : 0;
            if (c.manpower > 0 && eco.Manpower(team) < c.manpower + reserveMp) return false;
            if (c.materiel > 0 && eco.Materiel(team) < c.materiel + reserveMat) return false;
            return eco.CanAfford(team, c);
        }

        // ---------- units ----------

        void ManageUnits(Building hq)
        {
            // Own units, split into idle and busy
            var idle = new List<Unit>();
            foreach (var u in Unit.All)
            {
                if (u.Team != team) continue;
                var combat = u.GetComponent<UnitCombat>();
                if (combat != null && combat.IsIdle) idle.Add(u);
            }

            // 0. Units that ran out of ammo fall back to the nearest supply point
            foreach (var u in Unit.All)
            {
                if (u.Team != team) continue;
                var s = u.GetComponent<UnitSupply>();
                if (s == null || s.HasAmmo || !s.HasFuel) continue;
                if (TryNearestSupplyPoint(u.transform.position, out var sp, out float range) &&
                    Vector3.Distance(u.transform.position, sp) > range * 0.7f)
                {
                    u.GetComponent<UnitCombat>().OrderMove(sp, 30f);
                    idle.Remove(u);
                }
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

            // 2. Capture squads
            PruneCaptors();
            var assigned = new HashSet<Unit>();
            foreach (var list in captors.Values) foreach (var u in list) assigned.Add(u);
            idle.RemoveAll(u => assigned.Contains(u));

            if (captors.Count < maxCaptureSquads)
            {
                var sector = PickSector(hq.transform.position);
                if (sector != null)
                {
                    var infantry = idle.FindAll(u => u.Data.armor == ArmorType.Infantry);
                    if (infantry.Count >= 2)
                    {
                        infantry.Sort((a, b) => Vector3.Distance(a.transform.position, sector.transform.position)
                            .CompareTo(Vector3.Distance(b.transform.position, sector.transform.position)));
                        var squad = new List<Unit>();
                        for (int i = 0; i < infantry.Count && i < captureSquadSize; i++)
                        {
                            infantry[i].GetComponent<UnitCombat>().OrderAttackMove(sector.transform.position);
                            squad.Add(infantry[i]);
                            idle.Remove(infantry[i]);
                        }
                        captors[sector] = squad;
                    }
                }
            }

            // 3. Attack wave
            int idleCombat = idle.FindAll(u => u.Data.CanAttack).Count;
            // A full wave goes at once; after a long lull a smaller one goes anyway, so the pressure never stops.
            bool overdue = Time.time - lastWaveAt > waveInterval && idleCombat >= Mathf.Max(6, firstWaveSize - 3);
            if ((idleCombat >= waveSize || overdue) && (!HasTruckProducer() || OwnTruckCount() > 0 || overdue))
            {
                Vector3 dest;
                if (!TryEnemyBase(out dest)) return;
                foreach (var u in idle) u.GetComponent<UnitCombat>().OrderAttackMove(dest);
                WavesSent++;
                lastWaveAt = Time.time;
                waveSize = Mathf.Min(maxWaveSize, waveSize + waveGrowth);
            }
        }

        bool TryNearestSupplyPoint(Vector3 from, out Vector3 pos, out float range)
        {
            float best = float.MaxValue;
            pos = default; range = 0f;
            foreach (var b in Building.All)
            {
                if (b.Team != team || b.Data.supplyRange <= 0f) continue;
                float d = Vector3.Distance(from, b.transform.position);
                if (d < best) { best = d; pos = b.transform.position; range = b.Data.supplyRange; }
            }
            foreach (var u in Unit.All)
            {
                if (u.Team != team || !u.Data.IsSupplyTruck) continue;
                float d = Vector3.Distance(from, u.transform.position);
                if (d < best) { best = d; pos = u.transform.position; range = u.Data.supplyRange; }
            }
            return best < float.MaxValue;
        }

        bool HasTruckProducer()
        {
            foreach (var b in Building.All)
            {
                if (b.Team != team) continue;
                foreach (var u in b.Data.produces) if (u.IsSupplyTruck) return true;
            }
            return false;
        }

        int OwnTruckCount()
        {
            int n = 0;
            foreach (var u in Unit.All) if (u.Team == team && u.Data.IsSupplyTruck) n++;
            return n;
        }

        void PruneCaptors()
        {
            var done = new List<Sector>();
            foreach (var kv in captors)
            {
                kv.Value.RemoveAll(u => u == null);
                if (kv.Key.Owner == team || kv.Value.Count == 0) done.Add(kv.Key);
            }
            foreach (var s in done) captors.Remove(s);
        }

        // Prefer neutral sectors, then enemy-held ones; nearest to our HQ first.
        Sector PickSector(Vector3 from)
        {
            Sector best = null;
            float bestScore = float.MaxValue;
            foreach (var s in Sector.All)
            {
                if (s.Owner == team || captors.ContainsKey(s)) continue;
                float score = Vector3.Distance(from, s.transform.position) + (s.Owner == -1 ? 0f : 60f);
                if (score < bestScore) { bestScore = score; best = s; }
            }
            return best;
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
