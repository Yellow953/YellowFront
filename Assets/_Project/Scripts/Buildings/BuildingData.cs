using System.Collections.Generic;
using UnityEngine;
using YellowFront.Economy;
using YellowFront.Units;

namespace YellowFront.Buildings
{
    [CreateAssetMenu(menuName = "YellowFront/Building Data", fileName = "NewBuildingData")]
    public class BuildingData : ScriptableObject
    {
        public string displayName = "Building";
        public Faction faction;
        public GameObject prefab;
        public Sprite icon;
        public Cost cost;
        public float maxHealth = 1000f;
        [Tooltip("Seconds a dozer needs to construct it")]
        public float buildTime = 20f;
        public Vector2 footprint = new(10f, 10f);
        public float visionRange = 35f;
        public bool isHQ;
        public int aircraftSlots;             // > 0 = an airfield
        [Header("Defence")]
        public UnitData weapon;               // set = a static defence that fires by itself (stats only, never spawned)
        [Header("Repair and healing")]
        public float repairRadius;            // > 0 = mends friendly troops this close to its walls
        public bool healsInfantry;
        public bool repairsVehicles;
        [Tooltip("0 = no limit")]
        public int maxCount;
        [Header("Economy")]
        public bool isDropOff;               // supply trucks unload here
        public float dollarsPerSecond;
        public float deliveryBonus;          // added value of every truck load, 0.25 = +25%
        public UnitData freeUnit;            // arrives when construction finishes
        public List<UnitData> produces = new();
    }
}
