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

        // main village: a thin strip of 5 houses along the east-west road, each with a small garden plot; the church stands alone by the road
        public static readonly House[] Village =
        {
            new(-130f, 13f, 180f, State.Intact, "Izba"), new(-108f, -14f, 0f, State.Damaged, "RuinHouseA"), new(-86f, 14f, 180f, State.Burnt, "Chimney"),
            new(-66f, -19f, 0f, State.Intact, "IzbaC"), new(-44f, 16f, 180f, State.Damaged, "RuinHouseD"),
        };
        public static readonly House[] Hamlet = { };
        public static readonly Vector2 Church = new(102f, -17f), Windmill = new(-48f, 44f);
        public static readonly Vector2[] ChurchTrees = { new(112f, -19f), new(92f, -23f), new(104f, -27f) };

        // trees: balkas ~25 (thin), village ~10, church 3, lone 3, four small clumps of 2-3 = ~50
        public static readonly Vector2[] LoneTrees = { new(-62f, -98f), new(70f, -104f), new(-20f, 120f) };
        public static readonly Vector3[] Clumps = { new(-100f, -30f, 3f), new(100f, -30f, 2f), new(-100f, 40f, 2f), new(100f, 40f, 3f) };   // x, z, trees; each keeps a small blocker

        // hills: a clear gentle rise under Hill 252 (the objective), a small one under the windmill
        public static readonly Vector4[] Hills = { new(-11f, 9f, 36f, 2.8f), new(-48f, 44f, 13f, 2.2f) };

        // props: 5 clusters in total
        public static readonly Vector2[] Dumps = { new(22f, -92f), new(-22f, 102f) };         // one per base, on its quiet flank
        public static readonly Vector2[] Defences = { new(-11f, 18f) };                      // the line on Hill 252's crest: the main landmark
        public static readonly Vector2[] WreckSites = { new(-94f, -62f), new(102f, 60f) };

        // knocked-out armour: model, position, yaw, burning
        public struct Wreck { public string model; public float x, z, yaw; public bool burning; public Wreck(string m, float x, float z, float yaw, bool b) { model = m; this.x = x; this.z = z; this.yaw = yaw; burning = b; } }
        public static readonly Wreck[] Wrecks =
        {
            new("SovietT34", -96f, -60f, 40f, true), new("GermanPanzerIV", -88f, -66f, 215f, false), new("GermanPanzerIV", 102f, 60f, 300f, true),
        };

        // tank tracks, each leading to a wreck
        public static readonly Vector2[][] Trails =
        {
            new[] { new Vector2(-76f, -26f), new Vector2(-84f, -44f), new Vector2(-93f, -60f) },
            new[] { new Vector2(-150f, -100f), new Vector2(-122f, -82f), new Vector2(-96f, -64f) },
            new[] { new Vector2(64f, 38f), new Vector2(84f, 50f), new Vector2(100f, 59f) },
            new[] { new Vector2(140f, 98f), new Vector2(122f, 80f), new Vector2(104f, 62f) },
        };

        public static readonly Vector4[] Seeds =
        {
            new(-105f, -75f, 0f, 8f), new(-100f, 72f, 4f, 5f), new(0f, -142f, 0f, -4f), new(-42f, -40f, 0f, 12f), new(-40f, 48f, 0f, -7f),
            new(40f, -45f, 0f, 6f), new(42f, 45f, 0f, -10f), new(108f, -68f, 3f, -6f), new(108f, 72f, 0f, 14f), new(0f, 142f, 0f, -3f), new(150f, -135f, 2f, 9f),
        };

        // no crop here: village garden plots, church, windmill (indices 0-6), then the four lane clumps (7-10)
        public static readonly Vector3[] NoCrop =
        {
            new(-130f, 13f, 9f), new(-108f, -14f, 9f), new(-86f, 14f, 9f), new(-66f, -19f, 9f), new(-44f, 16f, 9f), new(102f, -17f, 11f), new(-48f, 44f, 9f),
            new(-100f, -30f, 6f), new(100f, -30f, 6f), new(-100f, 40f, 6f), new(100f, 40f, 6f),
        };
    }
}
