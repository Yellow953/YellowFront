using System;

namespace YellowFront.Economy
{
    [Serializable]
    public struct Cost
    {
        public int manpower;
        public int supplies;

        public Cost(int manpower, int supplies) { this.manpower = manpower; this.supplies = supplies; }

        public override string ToString()
        {
            if (manpower > 0 && supplies > 0) return $"{supplies} SUP  {manpower} MP";
            if (supplies > 0) return $"{supplies} SUP";
            return $"{manpower} MP";
        }
    }
}
