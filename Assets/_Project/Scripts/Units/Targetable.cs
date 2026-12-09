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

        Selectable selectable;
        Health health;

        public int Team => (selectable != null ? selectable : (selectable = GetComponent<Selectable>())).TeamId;
        public Health Health => health != null ? health : (health = GetComponent<Health>());
        public ArmorType Armor => armor;
        public float Radius => radius;
        public bool IsBuilding => isBuilding;

        public void Configure(ArmorType armor, float radius, bool isBuilding)
        {
            this.armor = armor; this.radius = radius; this.isBuilding = isBuilding;
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);
    }
}
