using UnityEngine;

namespace YellowFront.EditorTools
{
    /// <summary>Berlin, April 1945: a shattered city under a smoke-filled sky, fighting up to the Brandenburg Gate.</summary>
    public static class Berlin
    {
        static readonly string[] Trees = { "OakA", "BirchA", "OakB", "BirchB", "OakA", "BurntTreeA" };
        static readonly string[] Shrubs = { "BushB" };

        public static MapDef Def => new()
        {
            id = "Berlin",
            title = "Berlin",
            tagline = "April 1945  -  the last battle in the ruins",
            roads = City.Streets(),
            roadWidth = 3.6f,
            tyreRuts = false,
            supplies = City.Supplies("Anhalt Station", "Stettin Station", "Zoo Flak Tower", "Spree Works", "Pariser Platz"),
            craters = new Vector2[]
            {
                new(-18, -26), new(14, -52), new(26, 18), new(-30, 34), new(8, -12), new(-12, 50), new(52, -18), new(-56, 20),
                new(20, 60), new(-22, -60), new(34, -34), new(-52, -30), new(0, -30), new(-8, 22), new(12, 34), new(-34, -8),
                new(54, 30), new(-14, -44), new(4, 66), new(-40, 56), new(38, 4), new(-3, 4),
                new(-46, -27), new(-41, -53), new(-60, -40),   // under the golden patch's crater rims
            },
            amplitude = 0.7f,
            patchiness = 0.8f,
            urban = true,
            layers = new[] { "Plaza", "Dirt", "Cobble", "Pavement", "Scorched", "Grass" },
            tiles = new[] { 7f, 8f, 6f, 5f, 6f, 8f },
            clouds = 0.15f,
            weather = "Ash",
            // overcast smoky afternoon: the sun is a pale disc behind haze (soft, weak shadows), light comes mostly from the sky
            sunAngles = new Vector3(46f, 225f, 0f),
            sunColor = new Color(1f, 0.93f, 0.80f),
            sunIntensity = 1.8f,
            shadowStrength = 0.6f,
            skyAmbient = new Color(0.74f, 0.73f, 0.72f),
            equatorAmbient = new Color(0.70f, 0.65f, 0.58f),
            groundAmbient = new Color(0.46f, 0.40f, 0.33f),
            fogColor = new Color(0.68f, 0.62f, 0.53f),   // grey-ochre smoke haze
            fogStart = 70f, fogEnd = 360f,
            exposure = 0.6f, contrast = 11f, saturation = -12f, temperature = 3f, vignette = 0.1f,
            shadowTint = new Color(0.98f, 0.97f, 1.0f), highlightTint = new Color(1.03f, 1.0f, 0.94f),
            populate = Populate,
        };

        static void Populate(MapBuilder m)
        {
            // Stage 3: the golden patch is dressed first (kit buildings, street kit); the generic fill keeps out of it
            City.Exclude = BerlinDress.PatchRect;
            BerlinDress.Patch(m);

            var blocks = new[]
            {
                City.B("BerlinRuinA", 14f, 10f), City.B("BerlinRuinB", 11f, 8f), City.B("BerlinRuinC", 18f, 8f),
                City.B("BerlinRuinA", 14f, 10f), City.B("BerlinBlockA", 14f, 15f), City.B("BerlinBlockB", 12f, 12f),
                City.B("BerlinBlockC", 18f, 10f), City.B("BerlinBlockD", 11f, 13f),
                City.B("BerlinBlockE", 13f, 15f), City.B("BerlinBlockF", 15f, 12f), City.B("BerlinRuinD", 13f, 12f), City.B("BerlinRuinE", 11f, 9f),
            };
            City.Fill(m, blocks, City.Columns(), City.Rows(), 0.92f, (x, z, w) =>
            {
                for (int i = 0; i < 5; i++)
                    m.Put("Debris", x + m.R(-w, w) * 0.65f, z + (m.R() < 0.5f ? -1f : 1f) * m.R(5.5f, 8.5f), m.R(0f, 360f), m.R(0.45f, 1f));
                if (m.R() < 0.18f) m.Fire(x + m.R(-3f, 3f), z + m.R(-3f, 3f), 1f);
            });

            m.Solid("Brandenburg", 0f, 40f, 180f, new Vector3(1.8f, 10f, 6f), 0f, false);   // centre pier only: the avenue runs through
            m.Solid("Chimney", 84f, 18f, 0f, new Vector3(5f, 12f, 5f));

            for (float z = -66f; z <= 30f; z += 18f)
            {
                if (BerlinDress.InPatch(-5.4f, z, 2f)) continue;
                m.Put("StreetLamp", -5.4f, z, 90f);
                m.Put("StreetLamp", 5.4f, z + 9f, 90f);
            }
            foreach (var p in new[]
            {
                new Vector3(-5f, -22f, 10f), new Vector3(5f, -50f, -8f), new Vector3(-44f, -20f, 0f), new Vector3(44f, 22f, 0f),
                new Vector3(-22f, 2f, 90f), new Vector3(24f, -42f, 90f), new Vector3(-24f, 46f, 90f), new Vector3(7f, 24f, 15f),
            })
                if (!BerlinDress.InPatch(p.x, p.y, 2f)) m.Solid("Barricade", p.x, p.y, p.z, new Vector3(5.6f, 1.2f, 1.4f), 0f, false);
            if (!BerlinDress.InPatch(-44f, 28f)) m.Solid("TramWreck", -44f, 28f, 12f, new Vector3(2.8f, 3.4f, 9.6f), 0f, false);
            m.Solid("TramWreck", 30f, 2f, 76f, new Vector3(2.8f, 3.4f, 9.6f), 0f, false);
            m.Solid("TramWreck", 44f, -26f, -6f, new Vector3(2.8f, 3.4f, 9.6f), 0f, false);

            m.Wreck("SovietT34", -9f, -30f, 20f, true);
            m.Wreck("GermanPanzerIV", 9f, 24f, 160f, true);
            m.Wreck("GermanTruck", 36f, 46f, 260f, true);
            m.Wreck("SovietTruck", 38f, -34f, 40f, false);
            m.Wreck("SovietT34", 56f, 2f, 275f, true);

            foreach (var p in new[] { new Vector2(-24f, -30f), new Vector2(24f, -66f), new Vector2(-24f, 68f) })
                if (City.Fits(m, p.x, p.y, 6f, 6f)) m.Forest(p.x, p.y, 12f, 12f, Trees, "BushB");

            m.BaseCamp(MapBuilder.PlayerHq, 1f);
            m.BaseCamp(MapBuilder.EnemyHq, -1f);

            foreach (var c in m.Def.craters) m.Put("Debris", c.x + m.R(-2f, 2f), c.y + m.R(-2f, 2f), m.R(0f, 360f), m.R(0.6f, 1.1f));
            City.Infill(m, new[] { City.B("BerlinHouseA", 7.5f, 7f), City.B("BerlinHouseB", 8.5f, 10f), City.B("BerlinShed", 12f, 6f),
                City.B("BerlinHouseC", 8f, 10f), City.B("BerlinHouseD", 7f, 7f), City.B("BerlinHouseE", 9f, 7f), City.B("BerlinShedB", 10f, 6f) }, 0.75f);
            City.Dress(m, false, true);
            City.Grime(m, false);
            m.Gardens(Trees, new[] { "BushA", "BushB" });
            m.Scatter(new[] { "Debris" }, 45, 2, 3f, 0.2f, 0.6f);
            m.Scatter(new[] { "Boulder" }, 50, 5, 2f, 0.08f, 0.24f);
            m.Scatter(Shrubs, 50, 3, 2f, 0.4f, 0.8f);
            m.Scatter(Trees, 30, 2, 4f, 0.6f, 0.9f);
            m.Border(Trees, 700);

            // the burning city beyond the play area: distant smoke columns on the skyline
            foreach (var p in new[] { new Vector2(-230f, 120f), new Vector2(-250f, -70f), new Vector2(230f, 40f), new Vector2(250f, -150f),
                                      new Vector2(-120f, 245f), new Vector2(110f, 250f), new Vector2(-150f, -240f), new Vector2(170f, -235f) })
                m.SmokeColumn(p.x, p.y, 7f + m.R(0f, 3f));
        }
    }
}
