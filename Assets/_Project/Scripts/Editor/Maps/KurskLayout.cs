using UnityEngine;

namespace YellowFront.EditorTools
{
    /// <summary>
    /// Kursk's dressing plan as data, so the plan image and the dressing code read the same numbers.
    /// Budgets: trees &lt;= ~120, props &lt;= 8 clusters, buildings = 1 village + 1 hamlet + church + windmill, 3-4 wrecked tanks.
    /// </summary>
    public static class KurskLayout
    {
        public enum State { Intact, Damaged, Burnt }

        public struct House { public float x, z, yaw; public State state; public string model; public House(float x, float z, float yaw, State s, string model) { this.x = x; this.z = z; this.yaw = yaw; state = s; this.model = model; } }

        // main village strung along the east-west road (2 rows facing it, 20-40 m apart), then the hamlet round the works
        public static readonly House[] Village =
        {
            new(-134f, 15f, 180f, State.Intact, "Izba"),   new(-108f, 15f, 180f, State.Damaged, "RuinHouseA"), new(-82f, 15f, 175f, State.Intact, "IzbaC"),
            new(-62f, 27f, 185f, State.Burnt, "Chimney"),  new(-44f, 17f, 180f, State.Damaged, "RuinHouseD"),
            new(-121f, -15f, 0f, State.Intact, "IzbaB"),   new(-95f, -14f, 5f, State.Burnt, "Chimney"),       new(-69f, -22f, 0f, State.Damaged, "RuinHouseB"),
            new(-40f, -18f, 355f, State.Intact, "IzbaE"),
        };
        public static readonly House[] Hamlet =
        {
            new(56f, -15f, 0f, State.Intact, "IzbaD"), new(84f, -14f, 5f, State.Damaged, "RuinHouseC"), new(58f, 18f, 180f, State.Burnt, "Chimney"), new(86f, 16f, 180f, State.Intact, "IzbaF"),
        };
        public static readonly Vector2 Church = new(88f, -36f), Windmill = new(-48f, 44f);

        // orchard: slightly irregular rows, one block behind the village
        public static readonly Vector2 Orchard = new(-110f, 40f);
        public const int OrchardCols = 5, OrchardRows = 4;
        // poplars along the east end of the main road
        public static readonly Vector2 PoplarFrom = new(92f, 0f), PoplarTo = new(150f, 0f);
        public static readonly Vector2[] LoneTrees = { new(-62f, -98f), new(70f, -104f), new(24f, -125f), new(-20f, 120f), new(62f, 112f), new(-135f, -128f) };

        // props: at most 8 clusters in total
        public static readonly Vector2[] Dumps = { new(22f, -92f), new(-22f, 102f) };         // one per base, on its quiet flank
        public static readonly Vector2[] Defences = { new(-14f, -25f), new(14f, 33f), new(-40f, -8f) };   // Hill 252 south and north faces, west village edge
        public static readonly Vector2[] WreckSites = { new(-94f, -62f), new(102f, 60f), new(36f, -44f) };

        // knocked-out armour: model, position, yaw, burning
        public struct Wreck { public string model; public float x, z, yaw; public bool burning; public Wreck(string m, float x, float z, float yaw, bool b) { model = m; this.x = x; this.z = z; this.yaw = yaw; burning = b; } }
        public static readonly Wreck[] Wrecks =
        {
            new("SovietT34", -96f, -60f, 40f, true), new("GermanPanzerIV", -88f, -66f, 215f, false), new("GermanPanzerIV", 102f, 60f, 300f, true), new("SovietT34", 36f, -44f, 120f, false),
        };

        // tank tracks: each leads to a wreck, plus two columns that crossed the big fields
        public static readonly Vector2[][] Trails =
        {
            new[] { new Vector2(-76f, -26f), new Vector2(-84f, -44f), new Vector2(-93f, -60f) },
            new[] { new Vector2(-150f, -100f), new Vector2(-122f, -82f), new Vector2(-96f, -64f) },
            new[] { new Vector2(64f, 38f), new Vector2(84f, 50f), new Vector2(100f, 59f) },
            new[] { new Vector2(8f, -50f), new Vector2(22f, -47f), new Vector2(35f, -44f) },
            new[] { new Vector2(150f, -20f), new Vector2(128f, -48f), new Vector2(104f, -66f) },
            new[] { new Vector2(-30f, 118f), new Vector2(-62f, 96f), new Vector2(-100f, 78f) },
        };

        public static readonly Vector4[] Seeds =
        {
            new(-105f, -75f, 0f, 8f), new(-100f, 72f, 4f, 5f), new(0f, -142f, 0f, -4f), new(-42f, -40f, 0f, 12f), new(-40f, 48f, 2f, -7f),
            new(40f, -45f, 0f, 6f), new(42f, 45f, 0f, -10f), new(108f, -68f, 3f, -6f), new(108f, 72f, 0f, 14f), new(0f, 142f, 0f, -3f),
        };

        // no crop here: village + gardens, hamlet, church, windmill, orchard, and the lane groves that stay (they are lane blockers)
        public static readonly Vector3[] NoCrop =
        {
            new(-125f, 2f, 22f), new(-100f, 0f, 24f), new(-76f, 3f, 24f), new(-52f, 5f, 24f), new(-62f, 27f, 8f), new(70f, 0f, 27f), new(88f, -36f, 13f), new(-48f, 44f, 10f), new(-110f, 40f, 20f),
            new(-100f, -30f, 12f), new(100f, -30f, 12f), new(-100f, 40f, 12f), new(100f, 40f, 12f), new(-22f, -38f, 9f), new(22f, -38f, 9f), new(-22f, 48f, 9f), new(22f, 48f, 9f),
        };
    }
}
