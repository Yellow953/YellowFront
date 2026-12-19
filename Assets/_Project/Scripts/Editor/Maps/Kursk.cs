using UnityEngine;

namespace YellowFront.EditorTools
{
    /// <summary>Kursk, 1943: wet steppe, churned roads, a shelled village and the fight for Hill 252.</summary>
    public static class Kursk
    {
        static readonly string[] Wood = { "LPTreeA", "LPTreeB", "LPTreeC", "LPTreeA", "LPTreeD" };
        static readonly string[] Leafy = { "LPTreeA", "LPTreeB", "LPTreeC", "LPTreeD" };
        static readonly string[] Shrubs = { "BushA", "BushB", "BushB" };

        public static MapDef Def => new()
        {
            id = "Kursk",
            title = "Kursk",
            tagline = "July 1943  -  the great tank battle on the steppe",
            roads = new[]
            {
                new[] { new Vector2(0, -78), new Vector2(-7, -45), new Vector2(3, -5), new Vector2(-4, 40), new Vector2(0, 88) },
                new[] { new Vector2(-190, -4), new Vector2(-70, 3), new Vector2(0, -1), new Vector2(60, -5), new Vector2(190, 0) },
                new[] { new Vector2(-45, -72), new Vector2(-60, -30), new Vector2(-70, -2) },
                new[] { new Vector2(45, 82), new Vector2(62, 40), new Vector2(70, -2) },
                new[] { new Vector2(0, -78), new Vector2(-45, -72) },
                new[] { new Vector2(0, 88), new Vector2(45, 82) },
            },
            supplies = new SupplyDef[]
            {
                new() { name = "German Rail Yard", pos = new Vector3(-36f, 0f, -65f), radius = 12f, amount = 9000f, home = true },
                new() { name = "Soviet Rail Yard", pos = new Vector3(36f, 0f, 73f), radius = 12f, amount = 9000f, home = true },
                new() { name = "Teploye Village", pos = new Vector3(-56f, 0f, -3f), radius = 14f, amount = 12000f },
                new() { name = "Ponyri Works", pos = new Vector3(70f, 0f, 1f), radius = 14f, amount = 12000f },
                new() { name = "Hill 252", pos = new Vector3(-11f, 0f, 9f), radius = 16f, amount = 12000f },
            },
            fields = new Vector4[]
            {
                new(-105, -62, 60, 50), new(112, 58, 60, 50), new(-112, 62, 50, 50), new(108, -58, 50, 46),
                new(-46, 30, 26, 24), new(48, -30, 26, 24),
            },
            craters = new Vector2[]
            {
                new(-18, -20), new(-9, -26), new(14, -18), new(22, -28), new(-30, -8), new(31, -12), new(-5, -6), new(9, 3), new(-14, 14),
                new(18, 18), new(-26, 28), new(8, 30), new(26, 38), new(-12, 44), new(-22, -36), new(36, -42), new(-40, 18), new(42, 12),
                new(0, -12), new(-3, 22), new(12, -48), new(-16, -56), new(6, 56), new(-32, 52),
            },
            lowPoly = true,
            layers = new[] { "LPGrass", "LPGrassDark", "LPMud", "Wheat", "Scorched", "LPPuddle" },
            tiles = new[] { 7f, 9f, 6f, 7f, 6f, 6f },
            sunAngles = new Vector3(46f, 40f, 0f),
            sunColor = new Color(0.96f, 0.93f, 0.87f),
            sunIntensity = 2.0f, shadowStrength = 0.82f,
            skyAmbient = new Color(0.52f, 0.57f, 0.66f), equatorAmbient = new Color(0.42f, 0.43f, 0.40f), groundAmbient = new Color(0.22f, 0.19f, 0.15f),
            fogColor = new Color(0.52f, 0.55f, 0.57f),
            fogStart = 110f, fogEnd = 380f,
            exposure = 0.4f, contrast = 16f, saturation = -4f, temperature = 0f,
            populate = Populate,
        };

        static void Populate(MapBuilder m)
        {
            // earth banks splitting the map into a centre lane and two flanks
            foreach (var sx in new[] { -1f, 1f })
            {
                foreach (var z in new[] { -35f, 45f })
                {
                    var bank = m.Solid("Embankment", sx * 40f, z, 0f, new Vector3(6f, 4f, 28f));
                    m.Clothe(bank, Shrubs, 70, 0.4f, 0.85f);
                    m.Clothe(bank, new[] { "Boulder" }, 14, 0.12f, 0.35f);
                }
                foreach (var z in new[] { -35f, 45f })
                    for (int i = 0; i < 16; i++)
                        m.Put(Shrubs[m.Rng.Next(3)], sx * 40f + m.R(-5f, 5f), z + m.R(-15f, 15f), m.R(0f, 360f), m.R(0.6f, 1.1f));
            }

            // the ruined hamlet around Hill 252 and the flank villages
            foreach (var sx in new[] { -1f, 1f })
            {
                Ruin(m, "RuinHouseA", sx * 24f, -6f, sx < 0 ? 0f : 180f);
                Ruin(m, "RuinHouseC", sx * 24f, 16f, sx < 0 ? 180f : 0f);
                Ruin(m, "RuinHouseB", sx * 12f, -14f, 0f);
                Ruin(m, "RuinHouseE", sx * 12f, 24f, 180f);
                Ruin(m, "RuinHouseA", sx * 82f, 6f, 0f);
                Ruin(m, "RuinHouseD", sx * 60f, -12f, 0f);
                Ruin(m, "RuinHouseB", sx * 78f, -14f, 0f);
                Ruin(m, "RuinHouseC", sx * 62f, 10f, 0f);
            }

            // the west village and a second one on the east side: log cottages, every one different
            var cottages = new[] { ("Izba", 7.4f, 5.6f), ("IzbaB", 6.2f, 5.2f), ("IzbaC", 7.8f, 5.8f), ("IzbaD", 6.8f, 5.4f), ("IzbaE", 8.0f, 6.0f), ("IzbaF", 6.0f, 5.0f) };
            var homes = new[] { new Vector3(-70f, -9f, 0f), new Vector3(-86f, -10f, 90f), new Vector3(-74f, 11f, 0f), new Vector3(-52f, 9f, 90f),
                                new Vector3(-94f, 12f, 90f), new Vector3(-60f, -22f, 0f), new Vector3(72f, -22f, 180f), new Vector3(86f, 14f, 90f),
                                new Vector3(58f, 20f, 180f), new Vector3(96f, -8f, 90f) };
            for (int i = 0; i < homes.Length; i++)
            {
                var (model, w, d) = cottages[(i * 5 + 2) % cottages.Length];
                m.Solid(model, homes[i].x, homes[i].y, homes[i].z, new Vector3(w, 3.6f, d));
            }
            m.Solid("Church", 88f, -36f, 0f, new Vector3(8f, 6f, 16f), 0.8f);
            m.Solid("Windmill", -48f, 44f, 0f, new Vector3(4f, 6f, 4f));
            foreach (var p in new[] { new Vector2(-78f, -17f), new Vector2(-62f, -14f), new Vector2(-92f, 4f), new Vector2(-64f, 16f) })
                m.Put("PlankFence", p.x, p.y, m.R(-8f, 8f));
            m.Put("LogPile", -80f, 0f, 70f);
            m.Put("Crates", 66f, 6f, 20f);
            m.Put("Barrels", 74f, -10f, 0f);
            m.Put("Barrels", 70f, 11f, 80f);

            m.Forest(-100f, -30f, 20f, 20f, Wood);
            m.Forest(100f, -30f, 20f, 20f, Wood);
            m.Forest(-100f, 40f, 20f, 20f, Wood);
            m.Forest(100f, 40f, 20f, 20f, Wood);
            m.Forest(-22f, -38f, 12f, 14f, Wood);
            m.Forest(22f, -38f, 12f, 14f, Wood);
            m.Forest(-22f, 48f, 12f, 14f, Wood);
            m.Forest(22f, 48f, 12f, 14f, Wood);

            // lone trees and orchard rows
            foreach (var p in new[]
            {
                new Vector2(-33, -58), new Vector2(34, -60), new Vector2(31, -52), new Vector2(-30, 66), new Vector2(33, 62),
                new Vector2(-56, -50), new Vector2(57, 52), new Vector2(-14, -92), new Vector2(18, -94), new Vector2(-34, -88),
                new Vector2(33, -82), new Vector2(-8, -100), new Vector2(54, -68), new Vector2(-62, 62),
            })
            {
                m.Put(Leafy[m.Rng.Next(Leafy.Length)], p.x, p.y, m.R(0f, 360f), m.R(0.8f, 1.1f));
                for (int i = 0; i < 4; i++)
                    m.Put(Shrubs[m.Rng.Next(3)], p.x + m.R(-3.5f, 3.5f), p.y + m.R(-3.5f, 3.5f), m.R(0f, 360f), m.R(0.6f, 1f));
            }

            // tall firs standing alone beside the tracks, broken fences and felled timber
            foreach (var road in m.Def.roads)
                for (int i = 0; i + 1 < road.Length; i++)
                {
                    Vector2 a = road[i], b = road[i + 1], side = new Vector2((b - a).y, -(b - a).x).normalized;
                    for (float t = m.R(5f, 14f); t < (b - a).magnitude; t += m.R(11f, 24f))
                    {
                        var p = a + (b - a).normalized * t + side * ((m.R() < 0.5f ? -1f : 1f) * m.R(7f, 13f));
                        if (!m.Open(p.x, p.y, 6f) || Mathf.Abs(p.x) < 6f) continue;
                        float roll = m.R();
                        if (roll < 0.55f) m.Put(Leafy[m.Rng.Next(Leafy.Length)], p.x, p.y, m.R(0f, 360f), m.R(0.7f, 1f));
                        else if (roll < 0.8f) m.Put("PlankFence", p.x, p.y, Mathf.Atan2((b - a).x, (b - a).y) * Mathf.Rad2Deg + 90f + m.R(-9f, 9f));
                        else m.Put("LogPile", p.x, p.y, m.R(0f, 360f), m.R(0.6f, 0.9f));
                    }
                }

            foreach (var p in new[] { new Vector2(-65f, -6f), new Vector2(-82f, 6f), new Vector2(-18f, 10f), new Vector2(17f, -10f), new Vector2(66f, -5f), new Vector2(-58f, 6f) })
                m.Put("Cart", p.x, p.y, m.R(0f, 360f));
            m.Decals("Scorch", 30, 3f, 6f);

            // knocked-out armour from the first days of the offensive
            m.Wreck("SovietT34", -15f, -29f, 150f, true);
            m.Wreck("GermanPanzerIV", 17f, 33f, 20f, true);
            m.Wreck("SovietT34", 31f, 6f, 250f, false);
            m.Wreck("GermanTruck", -34f, -22f, 70f, false);
            m.Wreck("SovietTruck", 12f, 62f, 200f, true);
            m.Wreck("GermanPanzerIV", -46f, -15f, 100f, false);
            m.Wreck("SovietT34", 52f, -40f, 310f, true);
            m.Fire(-24f, 16f, 0.6f);
            m.Fire(24f, -6f, 0.6f);

            m.BaseCamp(MapBuilder.PlayerHq, 1f);
            m.BaseCamp(MapBuilder.EnemyHq, -1f);

            // tank traps and wire across both approaches to Hill 252
            foreach (var z in new[] { -22f, 30f })
                for (int i = -3; i <= 3; i++)
                    m.Put("Hedgehog", i * 4.4f + m.R(0f, 0.6f), z + m.R(0f, 1.5f), m.R(0f, 360f));
            foreach (var z in new[] { -27f, 35f })
                for (int i = 0; i < 4; i++)
                    m.Put("WireFence", -24f + i * 6.2f, z, 0f);

            for (float z = -66f; z <= 80f; z += 22f) m.Put("Pole", 7.5f - Mathf.Sin(z * 0.05f) * 3f, z, 0f);

            foreach (var f in m.Def.fields)
                for (int i = 0; i < 3; i++)
                    m.Put("Haystack", f.x + m.R(-0.5f, 0.5f) * (f.z + 6f), f.y + (m.R() > 0.5f ? 1f : -1f) * (f.w / 2f + 4f), m.R(0f, 360f), m.R(0.9f, 1.3f));

            // rubble where the fighting has been, then bushes and stones everywhere
            foreach (var c in m.Def.craters)
                if (m.R() < 0.6f && m.DistToRoad(c.x, c.y) > 3f)
                    m.Put("Debris", c.x + m.R(-2f, 2f), c.y + m.R(-2f, 2f), m.R(0f, 360f), m.R(0.4f, 0.8f));
            m.Scatter(Shrubs, 55, 3, 2.2f, 0.4f, 0.8f);
            m.Scatter(new[] { "Boulder" }, 30, 3, 2.5f, 0.1f, 0.25f);
            m.Scatter(new[] { "Boulder" }, 10, 2, 3f, 0.6f, 1f);
            m.Scatter(Leafy, 40, 2, 4f, 0.65f, 0.95f);

            m.Border(Wood, 600);
        }

        static void Ruin(MapBuilder m, string prop, float x, float z, float yaw)
        {
            var size = prop switch
            {
                "RuinHouseA" => new Vector3(10f, 4.4f, 7f), "RuinHouseC" => new Vector3(9f, 4.0f, 6.6f), "RuinHouseD" => new Vector3(10.8f, 4.6f, 6.4f),
                "RuinHouseE" => new Vector3(7f, 3.6f, 7f), _ => new Vector3(7.4f, 3.8f, 6f),
            };
            m.Solid(prop, x, z, yaw, size);
            for (int i = 0; i < 3; i++)
                m.Put("Debris", x + m.R(-7f, 7f), z + m.R(-6f, 6f), m.R(0f, 360f), m.R(0.5f, 0.9f));
            for (int i = 0; i < 3; i++)
                m.Put("BushB", x + m.R(-6.5f, 6.5f), z + (m.R() > 0.5f ? 1f : -1f) * (size.z * 0.5f + m.R(0.5f, 2f)), m.R(0f, 360f), m.R(0.6f, 1f));
        }
    }
}
