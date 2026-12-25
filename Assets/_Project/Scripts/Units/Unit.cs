using System.Collections.Generic;
using UnityEngine;
using YellowFront.Buildings;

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
        /// <summary>The building this soldier is inside, and the one he has been ordered to enter.</summary>
        public Garrison Shelter { get; set; }
        public Garrison Pending { get; set; }

        void Awake()
        {
            selectable = GetComponent<Selectable>();
            Health = GetComponent<Health>();
            Health.Init(data.maxHealth);
            GetComponent<Targetable>().Configure(data.armor, data.radius, false, data.sightRange);
        }

        // ---------- veterancy ----------

        public int Kills { get; private set; }
        public int Rank { get; private set; }   // 0 green, 1 veteran, 2 elite
        public float DamageBonus => 1f + 0.2f * Rank;
        public float Toughness => 1f - 0.12f * Rank;   // multiplies incoming damage

        public void AddKill()
        {
            Kills++;
            int rank = Kills >= 6 ? 2 : Kills >= 2 ? 1 : 0;
            if (rank == Rank) return;
            Rank = rank;
            RankPips.Show(this, rank);
            Health.Heal(Health.Max * 0.35f);
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public void ApplyTeamMaterial(Material material)
        {
            TeamMaterials.Apply(teamRenderers, material);
            // Behind-cover silhouette is off: it painted visible units blue. TeamSilhouette.Attach(this, team) turns it back on.
        }
    }
}
