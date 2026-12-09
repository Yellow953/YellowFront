namespace YellowFront.Units
{
    public enum Faction { USSR, Germany }
    public enum ArmorType { Infantry, LightArmor, HeavyArmor, Structure }
    public enum DamageType { SmallArms, AntiTank }

    /// <summary>Damage multiplier by damage type vs armour type. Move into a ScriptableObject when balancing needs live tuning.</summary>
    public static class DamageTable
    {
        //                               Infantry LightArmor HeavyArmor Structure
        static readonly float[,] table = {
            /* SmallArms */ { 1.00f, 0.25f, 0.05f, 0.30f },
            /* AntiTank  */ { 0.40f, 1.20f, 1.00f, 0.80f },
        };

        public static float Multiplier(DamageType damage, ArmorType armor) => table[(int)damage, (int)armor];
    }
}
