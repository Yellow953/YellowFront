using UnityEngine;

namespace YellowFront.EditorTools
{
    /// <summary>Kursk, July 1943: summer steppe, wheat, a shelled village and the fight for Hill 252.</summary>
    public static class Kursk
    {
        static readonly string[] Wood = { "PineA", "PineB", "OakA", "BirchA", "BirchB", "OakA", "PineC", "BirchA" };
        static readonly string[] Leafy = { "OakA", "BirchA", "BirchB", "OakA" };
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
            sectors = new SectorDef[]
            {
                new() { name = "German Rail Yard", pos = new Vector3(-45f, 0f, -72f), radius = 16f, mp = 0.4f, mat = 0.3f, owner = 0 },
                new() { name = "Soviet Rail Yard", pos = new Vector3(45f, 0f, 82f), radius = 16f, mp = 0.4f, mat = 0.3f, owner = 1 },
                new() { name = "Teploye Village", pos = new Vector3(-70f, 0f, -2f), radius = 18f, mp = 0.8f, mat = 0.1f, owner = -1 },
                new() { name = "Ponyri Works", pos = new Vector3(70f, 0f, -2f), radius = 18f, mp = 0.1f, mat = 0.8f, owner = -1 },
                new() { name = "Hill 252", pos = new Vector3(0f, 0f, 5f), radius = 20f, mp = 0.4f, mat = 0.4f, owner = -1 },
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
                Ruin(m, "RuinHouseA", sx * 24f, 16f, sx < 0 ? 180f : 0f);
                Ruin(m, "RuinHouseB", sx * 12f, -14f, 0f);
                Ruin(m, "RuinHouseB", sx * 12f, 24f, 180f);
                Ruin(m, "RuinHouseA", sx * 82f, 6f, 0f);
                Ruin(m, "RuinHouseA", sx * 60f, -12f, 0f);
                Ruin(m, "RuinHouseB", sx * 78f, -14f, 0f);
                Ruin(m, "RuinHouseB", sx * 62f, 10f, 0f);
            }

            foreach (var p in new[] { new Vector2(-70f, -9f), new Vector2(-86f, -10f), new Vector2(-74f, 11f) })
                m.Solid("Izba", p.x, p.y, p.x < -80f ? 90f : 0f, new Vector3(7.4f, 3.6f, 5.6f));
            m.Solid("IzbaB", -52f, 9f, 90f, new Vector3(6.2f, 3.6f, 5.2f));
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

            // knocked-out armour from the first days of the offensive
            m.Wreck("SovietT34", -15f, -29f, 150f, true);
            m.Wreck("GermanPanzerIV", 17f, 33f, 20f, true);
            m.Wreck("SovietT34", 31f, 6f, 250f, false);
            m.Wreck("GermanTruck", -34f, -22f, 70f, false);
            m.Wreck("SovietTruck", 12f, 62f, 200f, true);
            m.Wreck("GermanPanzerIV", -56f, -4f, 100f, false);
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
            m.Scatter(Shrubs, 420, 5, 2.6f, 0.45f, 1.05f);
            m.Scatter(new[] { "Boulder" }, 260, 5, 2.5f, 0.1f, 0.32f);
            m.Scatter(new[] { "Boulder", "BoulderBig" }, 30, 2, 3f, 0.6f, 1.1f);
            m.Scatter(Leafy, 40, 2, 4f, 0.65f, 0.95f);

            m.Border(Wood, 900);
        }

        static void Ruin(MapBuilder m, string prop, float x, float z, float yaw)
        {
            var size = prop == "RuinHouseA" ? new Vector3(10f, 4.4f, 7f) : new Vector3(7.4f, 3.8f, 6f);
            m.Solid(prop, x, z, yaw, size);
            for (int i = 0; i < 3; i++)
                m.Put("Debris", x + m.R(-7f, 7f), z + m.R(-6f, 6f), m.R(0f, 360f), m.R(0.5f, 0.9f));
            for (int i = 0; i < 3; i++)
                m.Put("BushB", x + m.R(-6.5f, 6.5f), z + (m.R() > 0.5f ? 1f : -1f) * (size.z * 0.5f + m.R(0.5f, 2f)), m.R(0f, 360f), m.R(0.6f, 1f));
        }
    }
}
