using UnityEngine;
using UnityEngine.AI;
using YellowFront.Core;

namespace YellowFront.Units
{
    public static class UnitSpawner
    {
        public static Unit Spawn(UnitData data, int team, Vector3 position, Quaternion rotation)
        {
            if (!data.isAircraft && NavMesh.SamplePosition(position, out var hit, 6f, NavMesh.AllAreas)) position = hit.position;
            var go = Object.Instantiate(data.prefab, position, rotation);
            go.GetComponent<Selectable>().TeamId = team;
            var unit = go.GetComponent<Unit>();
            if (GameContext.Instance != null) unit.ApplyTeamMaterial(GameContext.Instance.TeamMaterial(team));
            return unit;
        }
    }
}
