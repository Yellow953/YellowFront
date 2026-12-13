using UnityEngine;
using YellowFront.Units;

namespace YellowFront.Core
{
    /// <summary>The choices made on the skirmish screen, remembered between sessions and read when a match starts.</summary>
    public static class MatchSettings
    {
        public static readonly string[] Sides = { "Germany", "Soviet Union" };
        public static readonly string[] Armies = { "Small", "Standard", "Large" };
        public static readonly string[] Resources = { "Low", "Standard", "High" };
        public static readonly string[] Incomes = { "Slow", "Normal", "Fast" };

        static readonly float[] ResourceScales = { 0.5f, 1f, 3f };
        static readonly float[] IncomeScales = { 0.6f, 1f, 1.8f };
        static readonly int[] Infantry = { 4, 8, 16 };
        static readonly int[] Tanks = { 0, 2, 5 };

        static int Get(string key, int fallback, int count) => Mathf.Clamp(PlayerPrefs.GetInt(key, fallback), 0, count - 1);
        static void Set(string key, int value) { PlayerPrefs.SetInt(key, value); PlayerPrefs.Save(); }

        public static int Side { get => Get("match_side", 0, 2); set => Set("match_side", value); }
        public static int Army { get => Get("match_army", 1, 3); set => Set("match_army", value); }
        public static int Resource { get => Get("match_resources", 1, 3); set => Set("match_resources", value); }
        public static int Income { get => Get("match_income", 1, 3); set => Set("match_income", value); }
        public static bool Fog { get => Get("match_fog", 1, 2) == 1; set => Set("match_fog", value ? 1 : 0); }
        public static bool Abilities { get => Get("match_abilities", 1, 2) == 1; set => Set("match_abilities", value ? 1 : 0); }

        public static Faction PlayerFaction => Side == 0 ? Faction.Germany : Faction.USSR;
        public static float ResourceScale => ResourceScales[Resource];
        public static float IncomeScale => IncomeScales[Income];
        public static int StartInfantry => Infantry[Army];
        public static int StartTanks => Tanks[Army];
    }
}
