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
            roads = BerlinPlan.Streets,
            canal = BerlinPlan.Canal,
            canalDepth = 3.4f, canalHalf = 4f, canalBank = 2.6f,
            canalCrossings = new[] { new Rect(-30f, -3f, 36f, 16f) },   // the centre bridge plaza (-12, 5), 36 x 16 m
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

            BerlinCity.Dress(m);
            BerlinCity.Props(m);
            BerlinCity.Landmarks(m);
            m.Solid("Brandenburg", 0f, 40f, 180f, new Vector3(1.8f, 10f, 6f), 0f, false);   // centre pier only: the avenue runs through

            m.BaseCamp(MapBuilder.PlayerHq, 1f);
            m.BaseCamp(MapBuilder.EnemyHq, -1f);

            foreach (var c in m.Def.craters) m.Put("Debris", c.x + m.R(-2f, 2f), c.y + m.R(-2f, 2f), m.R(0f, 360f), m.R(0.6f, 1.1f));
            City.Dress(m, false, true);
            City.Grime(m, false);
            m.Gardens(Trees, new[] { "BushA", "BushB" });
            m.Scatter(new[] { "Debris" }, 45, 2, 3f, 0.2f, 0.6f);
            m.Scatter(new[] { "Boulder" }, 50, 5, 2f, 0.08f, 0.24f);
            m.Scatter(Shrubs, 50, 3, 2f, 0.4f, 0.8f);
            m.Scatter(Trees, 30, 2, 4f, 0.6f, 0.9f);
            m.Border(Trees, 700);

        }
    }
}
