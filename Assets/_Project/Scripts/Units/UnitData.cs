using UnityEngine;
using YellowFront.Economy;

namespace YellowFront.Units
{
    /// <summary>Static stats for a unit type. One asset per unit type; the prefab is what gets spawned.</summary>
    [CreateAssetMenu(menuName = "YellowFront/Unit Data", fileName = "NewUnitData")]
    public class UnitData : ScriptableObject
    {
        public string displayName = "Unit";
        public Faction faction;
        public GameObject prefab;
        public Sprite icon;

        [Header("Production")]
        public Cost cost = new(30, 0);
        public float buildTime = 5f;

        [Header("Durability")]
        public float maxHealth = 100f;
        public ArmorType armor = ArmorType.Infantry;
        public float radius = 0.5f;

        [Header("Weapon")]
        public DamageType damageType = DamageType.SmallArms;
        public float damage = 10f;
        public float attackInterval = 1f;
        public float attackRange = 18f;

        [Header("Supply (0 capacity = unlimited)")]
        public float ammoCapacity = 0f;      // rounds
        public float ammoSupplyCost = 0f;    // supply points for a full refill
        public float fuelCapacity = 0f;      // metres of travel
        public float fuelSupplyCost = 0f;    // supply points for a full refill
        [Tooltip("Supply trucks resupply friendly units within this range (0 = not a supply source)")]
        public float supplyRange = 0f;
        public float supplyRate = 0f;        // supply points per second the truck can hand out

        [Header("Movement & Senses")]
        public float moveSpeed = 5f;
        public float sightRange = 28f;

        public bool IsSupplyTruck => supplyRange > 0f;
        public bool CanAttack => damage > 0f;
    }
}
