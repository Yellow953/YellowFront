using UnityEngine;
using YellowFront.Units;

namespace YellowFront.Core
{
    /// <summary>Scene-level match settings: who the player is, team factions and team materials.</summary>
    public class GameContext : MonoBehaviour
    {
        public static GameContext Instance { get; private set; }

        public int PlayerTeam = 0;
        [SerializeField] Faction[] teamFactions = { Faction.Germany, Faction.USSR };
        [SerializeField] Material[] teamMaterials;
        [SerializeField] Material[] teamUnlit;
        [SerializeField] Material neutralUnlit;
        public Material ghostValid;
        public Material ghostInvalid;

        void Awake() => Instance = this;

        /// <summary>Who plays which nation, decided as the match starts. Arrays are indexed by team.</summary>
        public void Configure(Faction[] factions, Material[] paint, Material[] unlit)
        {
            teamFactions = factions; teamMaterials = paint; teamUnlit = unlit;
        }

        public Faction FactionOf(int team) => teamFactions[Mathf.Clamp(team, 0, teamFactions.Length - 1)];
        public Material TeamMaterial(int team) => teamMaterials[Mathf.Clamp(team, 0, teamMaterials.Length - 1)];
        public Material TeamUnlit(int team) => team >= 0 && team < teamUnlit.Length ? teamUnlit[team] : neutralUnlit;
    }
}
