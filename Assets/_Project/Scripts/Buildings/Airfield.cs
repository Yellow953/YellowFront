using UnityEngine;

namespace YellowFront.Buildings
{
    /// <summary>
    /// The ground plan of an airfield, in its own space (x along the runway, z towards the front). The Blender model
    /// (Tools/Blender/models/airfield.py) is drawn to the same numbers, so change both together.
    /// Planes always take off and land towards +x.
    /// </summary>
    public static class Airfield
    {
        public const float Width = 56f, Depth = 36f;
        public const float Deck = 0.15f;                       // height of the rolled ground above the pad's origin
        public const float RunwayZ = 10f, TaxiZ = 1f, SlotZ = -6f;
        public const float RunwayStart = -24f, RunwayEnd = 27f, Touchdown = -20f, RollOut = 22f;

        /// <summary>Parking spots on the apron, one before each hangar bay.</summary>
        public static readonly float[] SlotX = { -15f, -4f, 7f, 18f };

        public static Vector3 Point(Building field, float x, float z, float height = 0f) =>
            field.transform.TransformPoint(new Vector3(x, Deck + height, z));
    }
}
