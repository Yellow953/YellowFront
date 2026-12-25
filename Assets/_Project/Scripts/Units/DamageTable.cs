namespace YellowFront.Units
{
    public enum Faction { USSR, Germany }
    public enum ArmorType { Infantry, LightArmor, HeavyArmor, Structure, Aircraft }
    public enum DamageType { SmallArms, AntiTank, Explosive, Flak }

    /// <summary>Damage multiplier by damage type vs armour type. Move into a ScriptableObject when balancing needs live tuning.</summary>
    public static class DamageTable
    {
        //                               Infantry LightArmor HeavyArmor Structure Aircraft
        static readonly float[,] table = {
            /* SmallArms */ { 1.00f, 0.25f, 0.05f, 0.30f, 0.50f },
            /* AntiTank  */ { 0.40f, 1.20f, 1.00f, 0.80f, 0.10f },
            /* Explosive */ { 1.10f, 0.80f, 0.40f, 0.90f, 0.00f },
            /* Flak      */ { 0.60f, 0.50f, 0.08f, 0.15f, 1.00f },
        };

        public static float Multiplier(DamageType damage, ArmorType armor) => table[(int)damage, (int)armor];
    }
}
