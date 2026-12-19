using UnityEngine;

namespace YellowFront.EditorTools
{
    /// <summary>Moscow, December 1941: snowbound streets, tenements and the domes of the old city.</summary>
    public static class Moscow
    {
        static readonly string[] Pines = { "SnowPineA", "SnowPineB", "SnowPineC" };
        static readonly string[] Park = { "SnowPineA", "WinterA", "SnowPineC", "WinterB" };
        static readonly string[] Shrubs = { "BushSnow" };

        public static MapDef Def => new()
        {
            id = "Moscow",
            title = "Moscow",
            tagline = "December 1941  -  the frozen gates of the capital",
            roads = City.Streets(),
            roadWidth = 3.4f,
            supplies = City.Supplies("Southern Station", "Northern Station", "Arbat Market", "Dynamo Works", "Red Square"),
            craters = new Vector2[]
            {
                new(-18, -26), new(14, -52), new(26, 18), new(-30, 34), new(8, -12), new(-12, 50), new(52, -18), new(-56, 20),
                new(20, 60), new(-22, -60), new(34, -34), new(-52, -30),
            },
            amplitude = 0.8f,
            patchiness = 0.55f,
            urban = true,
            drifts = 0.9f,
            layers = new[] { "Snow", "SnowDirty", "Cobble", "Pavement", "Scorched", "Snow" },
            tiles = new[] { 11f, 9f, 7f, 6f, 6f, 9f },
            grass = false,
            weather = "Snowfall",
            sunAngles = new Vector3(30f, 35f, 0f),
            sunColor = new Color(1f, 0.9f, 0.8f),
            sunIntensity = 1.5f,
            shadowStrength = 0.7f,
            skyAmbient = new Color(0.55f, 0.62f, 0.76f),
            equatorAmbient = new Color(0.46f, 0.49f, 0.56f),
            groundAmbient = new Color(0.36f, 0.38f, 0.42f),
            fogColor = new Color(0.68f, 0.72f, 0.78f),
            fogStart = 70f, fogEnd = 260f,
            exposure = -0.05f, contrast = 12f, saturation = -18f, temperature = -8f,
            populate = Populate,
        };

        static void Populate(MapBuilder m)
        {
            var blocks = new[]
            {
                City.B("MoscowBlockA", 14f, 12f), City.B("MoscowBlockB", 11f, 10f), City.B("MoscowBlockC", 18f, 10f),
                City.B("MoscowRuinA", 13f, 10f), City.B("MoscowBlockB", 11f, 10f),
                City.B("MoscowBlockD", 13f, 15f), City.B("MoscowBlockE", 15f, 12f), City.B("MoscowRuinB", 11f, 9f), City.B("MoscowRuinC", 14f, 12f),
            };
            City.Fill(m, blocks, City.Columns(), City.Rows(), 0.85f, (x, z, w) =>
            {
                for (int i = 0; i < 2; i++)
                    m.Put("Debris", x + m.R(-w, w) * 0.6f, z + (m.R() < 0.5f ? -1f : 1f) * m.R(5.8f, 7.5f), m.R(0f, 360f), m.R(0.35f, 0.6f));
                if (m.R() < 0.5f) m.Put("Crates", x + w * 0.5f + 1.5f, z + m.R(-4f, 4f), m.R(0f, 360f), 0.9f);
                if (m.R() < 0.4f) m.Put("Barrels", x - w * 0.5f - 1.5f, z + m.R(-4f, 4f), m.R(0f, 360f), 0.9f);
            });

            m.Solid("Basil", 24f, 20f, 200f, new Vector3(14f, 14f, 14f));
            m.Solid("Chimney", 84f, 18f, 0f, new Vector3(5f, 12f, 5f));
            m.Solid("Chimney", 90f, -16f, 180f, new Vector3(5f, 12f, 5f));

            // lamps down the avenue, street barricades and anti-tank hedgehogs
            for (float z = -66f; z <= 78f; z += 16f)
            {
                m.Put("StreetLamp", -5.2f, z, 90f);
                m.Put("StreetLamp", 5.2f, z + 8f, 90f);
            }
            foreach (var p in new[] { new Vector3(-5f, -20f, 8f), new Vector3(6f, 28f, -12f), new Vector3(-44f, -18f, 0f), new Vector3(44f, 24f, 0f), new Vector3(-24f, 2f, 90f), new Vector3(26f, -42f, 90f) })
                m.Solid("Barricade", p.x, p.y, p.z, new Vector3(5.6f, 1.2f, 1.4f), 0f, false);
            foreach (var z in new[] { -32f, 40f })
                for (int i = -2; i <= 2; i++)
                    m.Put("Hedgehog", i * 3.4f + m.R(-0.5f, 0.5f), z + m.R(-1f, 1f), m.R(0f, 360f), 1.1f);
            m.Solid("TramWreck", -44f, 30f, 8f, new Vector3(2.8f, 3.4f, 9.6f), 0f, false);
            m.Solid("TramWreck", 34f, 2f, 98f, new Vector3(2.8f, 3.4f, 9.6f), 0f, false);

            m.Wreck("GermanPanzerIV", -9f, -32f, 25f, true);
            m.Wreck("SovietT34", 8f, 38f, 190f, true);
            m.Wreck("GermanTruck", 38f, -38f, 100f, false);
            m.Wreck("SovietTruck", -38f, 40f, 280f, false);
            m.Wreck("GermanPanzerIV", -58f, -42f, 80f, false);
            m.Fire(15f, -14f, 0.4f);
            m.Fire(-16f, 31f, 0.4f);
            m.Fire(60f, 46f, 0.4f);

            // parks
            foreach (var p in new[] { new Vector2(-24f, -30f), new Vector2(24f, -66f), new Vector2(-24f, 68f), new Vector2(-96f, 24f), new Vector2(96f, 60f) })
                if (City.Fits(m, p.x, p.y, 6f, 6f)) m.Forest(p.x, p.y, 12f, 12f, Park, "BushSnow");

            m.BaseCamp(MapBuilder.PlayerHq, 1f);
            m.BaseCamp(MapBuilder.EnemyHq, -1f);

            foreach (var c in m.Def.craters) m.Put("Debris", c.x + m.R(-2f, 2f), c.y + m.R(-2f, 2f), m.R(0f, 360f), m.R(0.5f, 0.9f));
            City.Infill(m, new[] { City.B("MoscowHouseA", 7.5f, 7f), City.B("MoscowHouseB", 8.5f, 7f), City.B("MoscowShed", 12f, 6f),
                City.B("MoscowHouseC", 8f, 10f), City.B("MoscowHouseD", 7f, 7f), City.B("MoscowHouseE", 9f, 7f), City.B("MoscowShedB", 10f, 6f) }, 0.75f);
            City.Dress(m, true, true);
            City.Grime(m, true);
            m.Gardens(Park, Shrubs);
            m.Scatter(Shrubs, 90, 3, 2f, 0.5f, 0.9f);
            m.Scatter(new[] { "Boulder" }, 120, 4, 2f, 0.08f, 0.22f);
            m.Scatter(Pines, 40, 2, 4f, 0.6f, 0.9f);
            m.Border(new[] { "SnowPineA", "SnowPineB", "SnowPineC", "SnowPineA", "WinterB" }, 800);
        }
    }
}
