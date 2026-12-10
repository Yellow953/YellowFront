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
        [Tooltip("Seconds to construct after placement (0 = ready immediately, e.g. the starting HQ)")]
        public float buildTime = 20f;
        public Vector2 footprint = new(10f, 10f);
        public float visionRange = 35f;
        public bool isHQ;
        [Header("Supply")]
        public float supplyRange = 0f;   // > 0 = resupply point
        public float supplyRate = 0f;    // supply points per second
        [Tooltip("May also be built near an owned sector, not only near the HQ")]
        public bool allowNearOwnedSector;
        public List<UnitData> produces = new();
    }
}
