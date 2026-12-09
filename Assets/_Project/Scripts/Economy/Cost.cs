using System;

namespace YellowFront.Economy
{
    [Serializable]
    public struct Cost
    {
        public int manpower;
        public int materiel;

        public Cost(int manpower, int materiel) { this.manpower = manpower; this.materiel = materiel; }

        public override string ToString()
        {
            if (manpower > 0 && materiel > 0) return $"{manpower} MP  {materiel} MAT";
            if (materiel > 0) return $"{materiel} MAT";
            return $"{manpower} MP";
        }
    }
}
