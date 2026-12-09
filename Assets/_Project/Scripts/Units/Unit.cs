using System.Collections.Generic;
using UnityEngine;

namespace YellowFront.Units
{
    /// <summary>Core identity of a combat unit: stats, team, health. Team lives on Selectable.TeamId.</summary>
    [RequireComponent(typeof(Selectable), typeof(Health), typeof(Targetable))]
    public class Unit : MonoBehaviour
    {
        public static readonly List<Unit> All = new();

        [SerializeField] UnitData data;
        [SerializeField] Renderer[] teamRenderers;

        Selectable selectable;
        public UnitData Data => data;
        public Health Health { get; private set; }
        public int Team => selectable.TeamId;
        public float Radius => data.radius;

        void Awake()
        {
            selectable = GetComponent<Selectable>();
            Health = GetComponent<Health>();
            Health.Init(data.maxHealth);
            GetComponent<Targetable>().Configure(data.armor, data.radius, false, data.sightRange);
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public void ApplyTeamMaterial(Material material)
        {
            foreach (var r in teamRenderers) r.sharedMaterial = material;
        }
    }
}
