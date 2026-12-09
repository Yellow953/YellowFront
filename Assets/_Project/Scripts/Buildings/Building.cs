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
        [SerializeField] Transform visual; // scaled up while under construction

        readonly List<QueueItem> queue = new();
        Selectable selectable;

        public BuildingData Data => data;
        public Health Health { get; private set; }
        public int Team => selectable.TeamId;
        public IReadOnlyList<QueueItem> Queue => queue;
        public Vector3 RallyPoint { get; set; }
        public event Action QueueChanged;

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

        /// <param name="underConstruction">New buildings take BuildingData.buildTime to finish; pass false for instant ones.</param>
        public static Building Spawn(BuildingData d, int team, Vector3 pos, bool underConstruction = true)
        {
            var go = Instantiate(d.prefab, pos, Quaternion.LookRotation(team == 0 ? Vector3.forward : Vector3.back));
            go.GetComponent<Selectable>().TeamId = team;
            var b = go.GetComponent<Building>();
            if (GameContext.Instance != null) b.ApplyTeamMaterial(GameContext.Instance.TeamMaterial(team));
            if (underConstruction) b.BeginConstruction();
            return b;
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
            if (visual != null) visual.localScale = new Vector3(1f, Mathf.Lerp(0.15f, 1f, progress), 1f);
        }

        public bool Enqueue(UnitData unit)
        {
            if (!IsConstructed) return false;
            if (queue.Count >= MaxQueue || !data.produces.Contains(unit)) return false;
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

        /// <summary>0..1 progress of the item at the front of the queue.</summary>
        public float FrontProgress => queue.Count == 0 ? 0f : 1f - queue[0].Remaining / Mathf.Max(0.01f, queue[0].Unit.buildTime);

        void Update()
        {
            if (!IsConstructed)
            {
                built += Time.deltaTime;
                Health.Heal(data.maxHealth * 0.8f * Time.deltaTime / data.buildTime);
                if (built >= data.buildTime)
                {
                    IsConstructed = true;
                    if (Team == GameContext.Instance.PlayerTeam) Sfx.PlayUI(SfxKind.BuildDone);
                    SetVisualHeight(1f);
                }
                else SetVisualHeight(built / data.buildTime);
                return;
            }

            if (queue.Count == 0) return;
            var item = queue[0];
            item.Remaining -= Time.deltaTime;
            if (item.Remaining > 0f) return;

            queue.RemoveAt(0);
            var unit = UnitSpawner.Spawn(item.Unit, Team, spawnPoint.position, spawnPoint.rotation);
            unit.GetComponent<UnitCombat>().OrderMove(RallyPoint);
            QueueChanged?.Invoke();
        }
    }
}
