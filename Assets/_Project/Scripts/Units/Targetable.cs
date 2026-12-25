using System.Collections.Generic;
using UnityEngine;

namespace YellowFront.Units
{
    /// <summary>Anything that can be attacked (units and buildings). Combat targets this, not Unit.</summary>
    [RequireComponent(typeof(Selectable), typeof(Health))]
    public class Targetable : MonoBehaviour
    {
        public static readonly List<Targetable> All = new();

        [SerializeField] ArmorType armor;
        [SerializeField] float radius = 0.5f;
        [SerializeField] bool isBuilding;
        [SerializeField] float visionRange = 28f;

        Selectable selectable;
        Health health;
        Renderer[] renderers;

        public int Team => (selectable != null ? selectable : (selectable = GetComponent<Selectable>())).TeamId;
        public Health Health => health != null ? health : (health = GetComponent<Health>());
        public ArmorType Armor => Airborne ? ArmorType.Aircraft : armor;
        /// <summary>A plane in the air: only anti-air weapons reach it.</summary>
        public bool Airborne { get; set; }
        public float Radius => radius;
        public bool IsBuilding => isBuilding;
        /// <summary>A defence that shoots back: picked as readily as a unit, unlike other buildings.</summary>
        public bool Armed { get; set; }
        public float VisionRange => visionRange;

        /// <summary>True while fog of war hides this object from the player. Hidden objects cannot be targeted by the player.</summary>
        public bool Hidden { get; private set; }

        public void SetHidden(bool hidden)
        {
            if (hidden == Hidden) return;
            Hidden = hidden;
            if (renderers == null) renderers = GetComponentsInChildren<Renderer>(true);
            foreach (var r in renderers) if (r != null) r.forceRenderingOff = hidden;
        }

        public void Configure(ArmorType armor, float radius, bool isBuilding, float visionRange)
        {
            this.armor = armor; this.radius = radius; this.isBuilding = isBuilding; this.visionRange = visionRange;
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);
    }
}
