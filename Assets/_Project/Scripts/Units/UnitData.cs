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
        public Cost cost = new(30);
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

        public float minRange;              // artillery cannot fire closer than this
        public float splashRadius;          // > 0 = shells / rockets / bombs that hurt everything near the impact
        public int salvo = 1;               // projectiles per shot
        public bool canHitAir;
        public bool antiAir;                // picks planes before anything on the ground
        public float airRange;              // 0 = the same as attackRange
        public bool heavyGun;               // cannon sound and muzzle blast on a model without a turret
        public float turnSpeed;             // > 0 = a fixed gun: the whole hull turns this fast (degrees per second) to aim
        public float setupTime;             // seconds standing still before it can fire

        [Header("Aircraft")]
        public bool isAircraft;
        public int ammo;                    // attack passes / bursts per sortie

        [TextArea] public string description;

        [Header("Work")]
        public bool isBuilder;       // a dozer: constructs and repairs buildings
        public float cargo;          // > 0 = supply truck, supplies carried per trip

        [Header("Movement & Senses")]
        public float moveSpeed = 5f;
        public float sightRange = 28f;

        public bool IsSupplyTruck => cargo > 0f;
        public bool CanAttack => damage > 0f;
    }
}
