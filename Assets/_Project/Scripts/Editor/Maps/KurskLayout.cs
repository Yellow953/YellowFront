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
        public static readonly Vector2 Church = new(102f, -17f), Windmill = new(-74f, 36f);
        public static readonly Vector2[] ChurchTrees = { new(112f, -19f), new(92f, -23f), new(104f, -27f) };

        // trees: balkas ~25 (thin), village ~10, church 3, lone 3, four small clumps of 2-3 = ~50
        public static readonly Vector2[] LoneTrees = { new(-62f, -98f), new(70f, -104f), new(-20f, 120f) };
        public static readonly Vector3[] Clumps = { new(-100f, -30f, 3f), new(100f, -30f, 2f), new(-100f, 40f, 2f), new(100f, 40f, 3f) };   // x, z, trees; each keeps a small blocker

        // hills: a clear gentle rise under Hill 252 (the objective), a small one under the windmill
        public static readonly Vector4[] Hills = { new(-11f, 9f, 36f, 2.8f), new(-74f, 36f, 13f, 2.2f) };

        // props: 5 clusters in total
        public static readonly Vector2[] Dumps = { new(22f, -92f), new(-22f, 102f) };         // one per base, on its quiet flank
        public static readonly Vector2[] Defences = { new(-11f, 17f) };                      // the line on Hill 252's crest: the main landmark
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
            new[] { new Vector2(-136f, -96f), new Vector2(-118f, -80f), new Vector2(-96f, -64f) },
            new[] { new Vector2(64f, 38f), new Vector2(84f, 50f), new Vector2(100f, 59f) },
            new[] { new Vector2(136f, 96f), new Vector2(120f, 80f), new Vector2(104f, 62f) },
        };


        // curved earth folds: low, natural, of varied length and bend; the two sides differ in shape but carry the same cover (length ~29 m, same width and height)
        static Vector2 V(float x, float z) => new(x, z);
        public static readonly MapDef.Fold[] Folds =
        {
            new(5.5f, 1.00f, V(-46f, -49f), V(-38f, -40f), V(-39f, -30f), V(-45f, -21f)),
            new(5.5f, 0.96f, V(37f, -48f), V(43f, -39f), V(41f, -31f), V(33f, -23f)),
            new(5.5f, 1.04f, V(-44f, 32f), V(-38f, 41f), V(-40f, 50f), V(-46f, 57f)),
            new(5.5f, 1.00f, V(35f, 31f), V(41f, 39f), V(42f, 47f), V(36f, 57f)),
            // beside the hill: shorter folds where the old groves stood
            new(4.2f, 0.90f, V(-26f, -45f), V(-21f, -38f), V(-24f, -31f)),
            new(4.2f, 0.94f, V(19f, -44f), V(25f, -38f), V(23f, -31f)),
            new(4.2f, 0.92f, V(-27f, 41f), V(-21f, 48f), V(-23f, 55f)),
            new(4.2f, 0.90f, V(20f, 42f), V(26f, 47f), V(21f, 55f)),
        };

        /// <summary>Shell holes are bowls in the heightmap with a decal on top; on a fold's slope the decal clips into hard-edged dark wedges, so none sit near one.</summary>
        public static Vector2[] AwayFromFolds(Vector2[] craters)
        {
            var keep = new System.Collections.Generic.List<Vector2>();
            foreach (var c in craters)
            {
                bool ok = true;
                foreach (var f in Folds)
                    for (int i = 0; i + 1 < f.pts.Length && ok; i++)
                    {
                        Vector2 a = f.pts[i], b = f.pts[i + 1], ab = b - a;
                        float t = Mathf.Clamp01(Vector2.Dot(c - a, ab) / ab.sqrMagnitude);
                        if ((c - (a + ab * t)).magnitude < f.halfWidth + 8f) ok = false;
                    }
                if (ok) keep.Add(c);
            }
            return keep.ToArray();
        }

        // balkas: winding, with short side gullies reaching into the fields (two off the west one, one off the east)
        public static readonly Vector2[][] Ravines =
        {
            new[] { V(-150f, 138f), V(-141f, 112f), V(-152f, 88f), V(-139f, 62f), V(-150f, 36f), V(-158f, 10f), V(-146f, -14f), V(-138f, -40f), V(-152f, -66f), V(-159f, -92f), V(-144f, -114f), V(-150f, -138f) },
            new[] { V(150f, -138f), V(139f, -110f), V(148f, -86f), V(157f, -60f), V(145f, -34f), V(152f, -8f), V(160f, 16f), V(147f, 38f), V(140f, 62f), V(152f, 88f), V(158f, 110f), V(146f, 138f) },
            new[] { V(-139f, 62f), V(-126f, 56f), V(-114f, 60f), V(-104f, 54f) },
            new[] { V(-138f, -40f), V(-126f, -48f), V(-114f, -45f), V(-106f, -52f) },
            new[] { V(147f, 38f), V(134f, 30f), V(122f, 34f), V(114f, 26f) },
        };

        // fire streaks: x, z, half length, half width, yaw of the wind
        public static readonly float[][] Burns =
        {
            new[] { -122f, -100f, 9f, 3.0f, 10f }, new[] { 22f, -122f, 10f, 3.2f, -6f }, new[] { 72f, 98f, 9f, 3.0f, 14f }, new[] { -18f, 126f, 8f, 2.6f, 4f },
        };

        // x, z, kind, yaw. kinds: 0 wheat, 2 fallow, 3 sunflowers, 4 rye, 5 tall steppe grass, 6 meadow
        public static readonly Vector4[] Seeds =
        {
            new(-105f, -75f, 0f, 8f), new(-100f, 72f, 4f, 5f), new(0f, -142f, 5f, -4f), new(-56f, -38f, 5f, 12f), new(-40f, 48f, 0f, -7f),
            new(40f, -45f, 0f, 6f), new(42f, 45f, 5f, -10f), new(108f, -68f, 3f, -6f), new(108f, 72f, 0f, 14f), new(0f, 142f, 0f, -3f), new(150f, -135f, 2f, 9f),
            new(-98f, 30f, 6f, 3f), new(58f, -108f, 6f, -5f), new(-46f, 112f, 5f, 8f), new(-36f, -132f, 6f, 4f), new(38f, 136f, 6f, -6f),
        };

        // no crop here: village garden plots, church, windmill (indices 0-6), then the four lane clumps (7-10)
        public static readonly Vector3[] NoCrop =
        {
            new(-130f, 13f, 9f), new(-108f, -14f, 9f), new(-86f, 14f, 9f), new(-66f, -19f, 9f), new(-44f, 16f, 9f), new(102f, -17f, 14f), new(-74f, 36f, 9f),
            new(-100f, -30f, 6f), new(100f, -30f, 6f), new(-100f, 40f, 6f), new(100f, 40f, 6f),
        };
    }
}
