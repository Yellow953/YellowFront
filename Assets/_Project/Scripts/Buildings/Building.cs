using System;
using System.Collections.Generic;
using UnityEngine;
using YellowFront.Core;
using YellowFront.Economy;
using YellowFront.Units;

namespace YellowFront.Buildings
{
    /// <summary>A player structure: health, team and a unit production queue.</summary>
    [RequireComponent(typeof(Selectable), typeof(Health), typeof(Targetable))]
    public class Building : MonoBehaviour
    {
        public static readonly List<Building> All = new();
        public const int MaxQueue = 6;

        public class QueueItem
        {
            public UnitData Unit;
            public float Remaining;
        }

        [SerializeField] BuildingData data;
        [SerializeField] Renderer[] teamRenderers;
        [SerializeField] Transform spawnPoint;
        [SerializeField] Transform visual;   // rises out of the ground while under construction
        [SerializeField] GameObject scaffold; // stands round the site until the building is finished
        [SerializeField] float height = 4f;

        readonly List<QueueItem> queue = new();
        Selectable selectable;

        public BuildingData Data => data;
        public Health Health { get; private set; }
        public int Team => selectable.TeamId;
        public IReadOnlyList<QueueItem> Queue => queue;
        public Vector3 RallyPoint { get; set; }
        public event Action QueueChanged;
        /// <summary>A unit left the production line / a construction finished (for the HUD's event feed).</summary>
        public static event Action<Building, UnitData> UnitReady;
        public static event Action<Building> Completed;

        float built;
        public bool IsConstructed { get; private set; } = true;
        public float ConstructionProgress => IsConstructed || data.buildTime <= 0f ? 1f : Mathf.Clamp01(built / data.buildTime);

        void Awake()
        {
            selectable = GetComponent<Selectable>();
            Health = GetComponent<Health>();
            Health.Init(data.maxHealth);
            GetComponent<Targetable>().Configure(ArmorType.Structure, Mathf.Max(data.footprint.x, data.footprint.y) * 0.5f, true, data.visionRange);
            RallyPoint = spawnPoint.position + spawnPoint.forward * 8f;
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        /// <param name="underConstruction">A new site stands unfinished until a dozer has worked on it; pass false for instant ones.</param>
        public static Building Spawn(BuildingData d, int team, Vector3 pos, bool underConstruction = true)
        {
            pos.y = SiteHeight(d, pos);
            var go = Instantiate(d.prefab, pos, Quaternion.LookRotation(team == 0 ? Vector3.forward : Vector3.back));
            go.GetComponent<Selectable>().TeamId = team;
            var b = go.GetComponent<Building>();
            if (GameContext.Instance != null) b.ApplyTeamMaterial(GameContext.Instance.TeamMaterial(team));
            if (underConstruction) b.BeginConstruction();
            return b;
        }

        /// <summary>Height of the battlefield under a point: not all of it is as flat as the bases.</summary>
        public static float GroundHeight(Vector3 p) =>
            Terrain.activeTerrain != null ? Terrain.activeTerrain.SampleHeight(p) + Terrain.activeTerrain.transform.position.y : p.y;

        /// <summary>Height a building stands at. An airfield is one wide flat pad, so it sits on the highest ground under it.</summary>
        public static float SiteHeight(BuildingData d, Vector3 p)
        {
            if (d.aircraftSlots <= 0) return GroundHeight(p);
            GroundRange(p, d.footprint, out _, out float high);
            return high;
        }

        public static void GroundRange(Vector3 p, Vector2 footprint, out float low, out float high)
        {
            low = float.MaxValue; high = float.MinValue;
            for (int x = -3; x <= 3; x++)
                for (int z = -3; z <= 3; z++)
                {
                    float h = GroundHeight(p + new Vector3(footprint.x * x / 6f, 0f, footprint.y * z / 6f));
                    low = Mathf.Min(low, h); high = Mathf.Max(high, h);
                }
        }

        public static int Count(int team, BuildingData d)
        {
            int n = 0;
            foreach (var b in All) if (b.Team == team && b.data == d) n++;
            return n;
        }

        /// <summary>Unfinished or damaged: something for a dozer to do.</summary>
        public bool NeedsWork => !IsConstructed || Health.Current < Health.Max - 0.5f;

        /// <summary>Distance on the ground from a point to the edge of the footprint.</summary>
        public float EdgeDistance(Vector3 p)
        {
            float dx = Mathf.Abs(p.x - transform.position.x) - data.footprint.x * 0.5f;
            float dz = Mathf.Abs(p.z - transform.position.z) - data.footprint.y * 0.5f;
            return new Vector2(Mathf.Max(0f, dx), Mathf.Max(0f, dz)).magnitude;
        }

        /// <summary>A spot just outside the walls on the side nearest to the caller.</summary>
        public Vector3 Approach(Vector3 from)
        {
            var c = transform.position;
            float hx = data.footprint.x * 0.5f + 2f, hz = data.footprint.y * 0.5f + 2f;
            var p = new Vector3(Mathf.Clamp(from.x, c.x - hx, c.x + hx), c.y, Mathf.Clamp(from.z, c.z - hz, c.z + hz));
            if (Mathf.Abs(p.x - c.x) < hx && Mathf.Abs(p.z - c.z) < hz) p.z = c.z + (from.z < c.z ? -hz : hz);
            return p;
        }

        /// <summary>A dozer at work: advances construction, or repairs a finished building.</summary>
        public void Work(float seconds)
        {
            if (IsConstructed) { Health.Heal(data.maxHealth * 0.02f * seconds); return; }
            built += seconds;
            Health.Heal(data.maxHealth * 0.8f * seconds / data.buildTime);
            if (built >= data.buildTime) Finish();
            else SetVisualHeight(built / data.buildTime);
        }

        void Finish()
        {
            IsConstructed = true;
            SetVisualHeight(1f);
            Completed?.Invoke(this);
            if (Team == GameContext.Instance.PlayerTeam) Sfx.PlayUI(SfxKind.BuildDone);
            if (data.freeUnit != null) UnitSpawner.Spawn(data.freeUnit, Team, spawnPoint.position, spawnPoint.rotation);
        }

        /// <summary>Scraps an unfinished building and returns its full price.</summary>
        public void CancelConstruction()
        {
            if (IsConstructed) return;
            EconomyManager.Instance.Refund(Team, data.cost);
            Destroy(gameObject);
        }

        public void ApplyTeamMaterial(Material m)
        {
            TeamMaterials.Apply(teamRenderers, m);
        }

        void BeginConstruction()
        {
            if (data.buildTime <= 0f) return;
            IsConstructed = false;
            built = 0f;
            Health.SetCurrent(data.maxHealth * 0.2f);
            SetVisualHeight(0f);
        }

        void SetVisualHeight(float progress)
        {
            if (scaffold != null) scaffold.SetActive(!IsConstructed);
            if (visual != null && !TryGetComponent<BuildingStates>(out _)) visual.localPosition = Vector3.down * (height * 0.85f * (1f - progress));
        }

        public bool Enqueue(UnitData unit)
        {
            if (!IsConstructed) return false;
            if (queue.Count >= MaxQueue || !data.produces.Contains(unit)) return false;
            if (unit.isAircraft && FreeAircraftSlots <= 0) return false;
            if (!EconomyManager.Instance.TrySpend(Team, unit.cost)) return false;
            queue.Add(new QueueItem { Unit = unit, Remaining = unit.buildTime });
            QueueChanged?.Invoke();
            return true;
        }

        public void CancelAt(int index)
        {
            if (index < 0 || index >= queue.Count) return;
            EconomyManager.Instance.Refund(Team, queue[index].Unit.cost);
            queue.RemoveAt(index);
            QueueChanged?.Invoke();
        }

        // ---------- airfields ----------

        // parking spots in the airfield's own space: three along the strip, one on the hardstand
        static readonly Vector3[] Slots = { new(-8f, 0.15f, 6.4f), new(0.5f, 0.15f, 6.4f), new(8.5f, 0.15f, 6.4f), new(-4.6f, 0.15f, -1.4f) };
        readonly Aircraft[] parked = new Aircraft[4];

        /// <summary>Spots not taken by a plane or by one on order.</summary>
        public int FreeAircraftSlots
        {
            get
            {
                int free = 0;
                for (int i = 0; i < data.aircraftSlots && i < parked.Length; i++) if (parked[i] == null) free++;
                foreach (var q in queue) if (q.Unit.isAircraft) free--;
                return free;
            }
        }

        /// <summary>Gives a plane its spot, or -1 when the field is full.</summary>
        public int ClaimSlot(Aircraft plane)
        {
            for (int i = 0; i < data.aircraftSlots && i < parked.Length; i++)
                if (parked[i] == null || parked[i] == plane) { parked[i] = plane; return i; }
            return -1;
        }

        public Vector3 SlotPosition(int slot) => transform.TransformPoint(Slots[Mathf.Clamp(slot, 0, Slots.Length - 1)]);

        /// <summary>0..1 progress of the item at the front of the queue.</summary>
        public float FrontProgress => queue.Count == 0 ? 0f : 1f - queue[0].Remaining / Mathf.Max(0.01f, queue[0].Unit.buildTime);

        void Update()
        {
            if (!IsConstructed || queue.Count == 0) return;
            var item = queue[0];
            item.Remaining -= Time.deltaTime;
            if (item.Remaining > 0f) return;

            queue.RemoveAt(0);
            var unit = UnitSpawner.Spawn(item.Unit, Team, spawnPoint.position, spawnPoint.rotation);
            if (unit.TryGetComponent<Aircraft>(out var plane)) plane.Park(this, ClaimSlot(plane));
            else if (!unit.TryGetComponent<SupplyHauler>(out _)) unit.GetComponent<UnitCombat>().OrderMove(RallyPoint);
            UnitReady?.Invoke(this, item.Unit);
            QueueChanged?.Invoke();
        }
    }
}
