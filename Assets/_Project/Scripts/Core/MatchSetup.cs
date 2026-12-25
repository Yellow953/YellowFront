using System;
using UnityEngine;
using YellowFront.AI;
using YellowFront.Buildings;
using YellowFront.Units;

namespace YellowFront.Core
{
    /// <summary>
    /// Puts the two sides on the map when a match starts. The player is always team 0 in the south;
    /// which nation that is comes from the skirmish screen.
    /// </summary>
    [DefaultExecutionOrder(-100)]   // before the HUD asks who the player is
    public class MatchSetup : MonoBehaviour
    {
        [Serializable]
        public class Nation
        {
            public Faction faction;
            public BuildingData hq, barracks, motorPool, supplyDepot, house, plant, airfield, mgNest, atGun, flakGun;
            public UnitData infantry, tank, dozer;
            public Material paint, unlit;
        }

        [SerializeField] Nation[] nations;          // Germany, USSR
        [SerializeField] GameContext context;
        [SerializeField] AIPlayer ai;
        [SerializeField] Abilities abilities;
        [SerializeField] Vector3 playerHq, enemyHq, playerArmy, enemyArmy;

        Nation[] teams;

        void Awake()
        {
            int side = MatchSettings.Side;
            teams = new[] { nations[side], nations[1 - side] };
            context.Configure(new[] { teams[0].faction, teams[1].faction },
                              new[] { teams[0].paint, teams[1].paint }, new[] { teams[0].unlit, teams[1].unlit });
            ai.Configure(teams[1].barracks, teams[1].motorPool, teams[1].supplyDepot, teams[1].house, teams[1].plant, teams[1].airfield);
            ai.ConfigureDefences(teams[1].mgNest, teams[1].atGun, teams[1].flakGun);
            abilities.Configure(new[] { teams[0].infantry, teams[1].infantry });
        }

        void Start()
        {
            Deploy(0, playerHq, playerArmy, 1f);
            Deploy(1, enemyHq, enemyArmy, -1f);
        }

        void Deploy(int team, Vector3 hq, Vector3 centre, float facing)
        {
            Building.Spawn(teams[team].hq, team, hq, false);
            var rotation = Quaternion.LookRotation(Vector3.forward * facing);
            UnitSpawner.Spawn(teams[team].dozer, team, hq + new Vector3(16f, 0f, 8f * facing), rotation);
            // a large army stands in wider ranks, so it does not spill back into the headquarters
            int ranks = MatchSettings.StartInfantry > 8 ? 8 : 4;
            for (int i = 0; i < MatchSettings.StartInfantry; i++)
                UnitSpawner.Spawn(teams[team].infantry, team, centre + new Vector3((i % ranks - (ranks - 1) / 2f) * 3f, 0f, (i / ranks) * 3f * -facing), rotation);
            int tanks = MatchSettings.StartTanks;
            for (int i = 0; i < tanks; i++)
                UnitSpawner.Spawn(teams[team].tank, team, centre + new Vector3((i - (tanks - 1) / 2f) * 7f, 0f, -9f * facing), rotation);
        }
    }
}
