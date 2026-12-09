using UnityEngine;

namespace YellowFront.AI
{
    public enum AIDifficulty { Easy, Normal, Hard }

    /// <summary>Chosen on the main menu, remembered between sessions, read by AIPlayer when a match starts.</summary>
    public static class Difficulty
    {
        const string Key = "ai_difficulty";

        public static AIDifficulty Current
        {
            get => (AIDifficulty)Mathf.Clamp(PlayerPrefs.GetInt(Key, (int)AIDifficulty.Normal), 0, 2);
            set { PlayerPrefs.SetInt(Key, (int)value); PlayerPrefs.Save(); }
        }
    }
}
