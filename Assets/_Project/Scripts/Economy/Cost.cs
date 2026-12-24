using System;

namespace YellowFront.Economy
{
    [Serializable]
    public struct Cost
    {
        public int dollars;

        public Cost(int dollars) { this.dollars = dollars; }

        public override string ToString() => $"${dollars}";
    }
}
