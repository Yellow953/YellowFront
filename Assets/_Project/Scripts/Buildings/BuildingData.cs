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
        public Cost cost;
        public float maxHealth = 1000f;
        public Vector2 footprint = new(10f, 10f);
        public float visionRange = 35f;
        public bool isHQ;
        public List<UnitData> produces = new();
    }
}
