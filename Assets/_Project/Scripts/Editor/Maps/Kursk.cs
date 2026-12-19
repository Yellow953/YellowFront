using UnityEngine;

namespace YellowFront.EditorTools
{
    /// <summary>Kursk, 1943: wet steppe, churned roads, a shelled village and the fight for Hill 252.</summary>
    public static class Kursk
    {
        // 1943 forest-steppe: trees belong to balkas, streams and villages; the open ground between is crops and grass
        static readonly string[] Wood = { "Oak", "Ash", "Linden", "Oak", "Poplar" };
        static readonly string[] Leafy = { "Oak", "Ash", "Linden" };
        static readonly string[] RoadTrees = { "Poplar", "Poplar", "Willow" };
        static readonly string[] BalkaTrees = { "Willow", "Oak", "Ash", "Willow" };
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
                new(-100, -64, 86, 52), new(104, 60, 86, 52), new(-116, 62, 64, 52), new(112, -60, 70, 50),
                new(-46, 30, 26, 24), new(48, -30, 26, 24),
            },
            trails = new[]
            {
                new[] { new Vector2(-136f, -90f), new Vector2(-108f, -66f), new Vector2(-80f, -46f), new Vector2(-62f, -22f) },
                new[] { new Vector2(-142f, -50f), new Vector2(-120f, -58f), new Vector2(-106f, -65f) },
                new[] { new Vector2(136f, 92f), new Vector2(110f, 66f), new Vector2(82f, 44f), new Vector2(66f, 20f) },
                new[] { new Vector2(142f, 52f), new Vector2(120f, 60f), new Vector2(106f, 64f) },
                new[] { new Vector2(-150f, 40f), new Vector2(-122f, 52f), new Vector2(-96f, 70f) },
                new[] { new Vector2(150f, -42f), new Vector2(122f, -52f), new Vector2(96f, -70f) },
            },
            craters = new Vector2[]
            {
                new(-18, -20), new(-9, -26), new(14, -18), new(22, -28), new(-30, -8), new(31, -12), new(-5, -6), new(9, 3), new(-14, 14),
                new(18, 18), new(-26, 28), new(8, 30), new(26, 38), new(-12, 44), new(-22, -36), new(36, -42), new(-40, 18), new(42, 12),
                new(0, -12), new(-3, 22), new(12, -48), new(-16, -56), new(6, 56), new(-32, 52),
                new(-93, -58), new(-118, -72), new(96, 66), new(122, 50), new(-122, 72), new(116, -64),
            },
            lowPoly = true,
            layers = new[] { "LPGrass", "LPGrassDark", "LPMud", "Wheat", "Scorched", "LPPuddle", "RoadGravel", "Ploughed", "Stubble", "Rye", "WheatLight", "Sunflower" },
            tiles = new[] { 7f, 9f, 6f, 7f, 6f, 6f, 4f, 5f, 4f, 7f, 7f, 6f },
            cropSeeds = KurskLayout.Seeds, noCrop = KurskLayout.NoCrop,
            fieldKinds = new[] { 0, 0, 4, 3, 2, 0 },      // wheat (most) / rye / sunflowers / fallow with steppe grass
            fieldYaw = new[] { 7f, -9f, 13f, -6f, 22f, -15f },
            fieldRoll = 0.7f,
            berms = new[]
            {
                new Vector4(-40f, -35f, 14f, 7f), new Vector4(40f, -35f, 14f, 7f), new Vector4(-40f, 45f, 14f, 7f), new Vector4(40f, 45f, 14f, 7f),
                // replace the four lane groves beside the hill: cover from a fold of earth, not a wood
                new Vector4(-22f, -38f, 10f, 5f), new Vector4(22f, -38f, 10f, 5f), new Vector4(-22f, 48f, 10f, 5f), new Vector4(22f, 48f, 10f, 5f),
            },
            hills = KurskLayout.Hills, ravineWidth = 7f,
            ravines = new[]
            {
                new[] { new Vector2(150f, -135f), new Vector2(140f, -85f), new Vector2(151f, -32f), new Vector2(146f, 32f), new Vector2(153f, 85f), new Vector2(144f, 135f) },
                new[] { new Vector2(-150f, 130f), new Vector2(-142f, 80f), new Vector2(-152f, 30f), new Vector2(-145f, -30f), new Vector2(-152f, -85f), new Vector2(-143f, -135f) },
            },
            sunAngles = new Vector3(40f, 225f, 0f),   // 40 deg up, shadows fall toward camera-left
            sunColor = new Color(1f, 0.92f, 0.78f),   // ~5200K, #FFE3B8
            sunIntensity = 3.2f, shadowStrength = 0.85f,
            skyAmbient = new Color(0.58f, 0.68f, 0.88f), equatorAmbient = new Color(0.62f, 0.62f, 0.60f), groundAmbient = new Color(0.40f, 0.34f, 0.26f),
            fogColor = new Color(0.80f, 0.75f, 0.64f),   // dust haze
            fogStart = 100f, fogEnd = 450f,
            exposure = 1.1f, contrast = 3f, vignette = 0.08f, saturation = -17f, temperature = 8f,   // Kursk summer
            shadowTint = new Color(0.92f, 0.96f, 1.04f), highlightTint = new Color(1.06f, 1.02f, 0.94f), greenShift = -6f,
            clouds = 0.12f,
            populate = Populate,
        };

        static void Populate(MapBuilder m)
        {
            // earth ridges splitting the map into a centre lane and two flanks: the shape is in the heightmap, brush grows on the crest
            foreach (var bm in m.Def.berms)
            {
                m.BermBlocker(bm.x, bm.y, new Vector3(5f, 2.4f, bm.z * 2f));
                for (int i = 0; i < 8; i++)
                    m.Put(Shrubs[m.Rng.Next(3)], bm.x + m.R(-bm.w * 0.6f, bm.w * 0.6f), bm.y + m.R(-bm.z * 0.9f, bm.z * 0.9f), m.R(0f, 360f), m.R(0.5f, 1f));
                for (int i = 0; i < 3; i++)
                    m.Put("Boulder", bm.x + m.R(-bm.w * 0.5f, bm.w * 0.5f), bm.y + m.R(-bm.z * 0.8f, bm.z * 0.8f), m.R(0f, 360f), m.R(0.12f, 0.35f));
            }

            // the ruined hamlet around Hill 252 and the flank villages
            var taken = new System.Collections.Generic.List<Vector2>();
            foreach (var sup in m.Def.supplies) taken.Add(new Vector2(sup.pos.x, sup.pos.z));
            foreach (var sx in new[] { -1f, 1f })
            {
                // yaw is a facing plus a wobble, so no two ruins line up; some are mirrored
                Ruin(m, "RuinHouseA", sx * 24f, -6f, (sx < 0 ? 0f : 180f) + m.R(-14f, 14f));
                Ruin(m, "RuinHouseC", sx * 25f, 16f, (sx < 0 ? 180f : 0f) + m.R(-18f, 18f));
                Ruin(m, "RuinHouseB", sx * 11f, -15f, m.R(-25f, 25f));
                Ruin(m, "RuinHouseE", sx * 13f, 24f, 180f + m.R(-30f, 30f));
                Ruin(m, "RuinHouseA", sx * 82f, 6f, m.R(-20f, 20f));
                Ruin(m, "RuinHouseD", sx * 60f, -12f, m.R(-12f, 12f));
                Ruin(m, "RuinHouseB", sx * 78f, -14f, 90f + m.R(-20f, 20f));
                Ruin(m, "RuinHouseC", sx * 62f, 10f, 180f + m.R(-16f, 16f));
                foreach (var q in new[] { new Vector2(24f, -6f), new Vector2(25f, 16f), new Vector2(11f, -15f), new Vector2(13f, 24f), new Vector2(82f, 6f), new Vector2(60f, -12f), new Vector2(78f, -14f), new Vector2(62f, 10f) })
                    taken.Add(new Vector2(sx * q.x, q.y));
            }

            // the west village and a second one on the east side: log cottages, every one different
            var cottages = new[] { ("Izba", 7.4f, 5.6f), ("IzbaB", 6.2f, 5.2f), ("IzbaC", 7.8f, 5.8f), ("IzbaD", 6.8f, 5.4f), ("IzbaE", 8.0f, 6.0f), ("IzbaF", 6.0f, 5.0f) };
            // the villages string out along the east-west road, set back on alternating sides, turned to face it
            var village = m.Def.roads[1];
            float RoadZ(float x)
            {
                for (int i = 0; i + 1 < village.Length; i++)
                    if (x >= village[i].x && x <= village[i + 1].x) return Mathf.Lerp(village[i].y, village[i + 1].y, Mathf.InverseLerp(village[i].x, village[i + 1].x, x));
                return 0f;
            }
            int home = 0;
            foreach (var x0 in new[] { -100f, -92f, -83f, -74f, -66f, -53f, -45f, 56f, 64f, 73f, 84f, 94f, 102f })
            {
                float x = x0 + m.R(-2.5f, 2.5f);
                for (int tries = 0; tries < 8; tries++)
                {
                    float side = ((home + tries) % 2 == 0) ? 1f : -1f;
                    float zz = RoadZ(x) + side * m.R(9.5f, 14f);
                    bool clear = true;
                    foreach (var q in taken) if ((q - new Vector2(x, zz)).magnitude < 12.5f) { clear = false; break; }
                    if (!clear) { x += m.R(-3f, 3f); continue; }
                    var (model, w, d) = cottages[m.Rng.Next(cottages.Length)];
                    m.Solid(model, x, zz, (side > 0 ? 180f : 0f) + m.R(-10f, 10f) + (m.R() < 0.2f ? 90f : 0f), new Vector3(w, 3.6f, d));
                    taken.Add(new Vector2(x, zz));
                    // cherry/apple behind the house, a poplar or willow at the corner: the villages are where the trees are
                    if (m.R() < 0.8f) m.Put("Apple", x + m.R(-4f, 4f), zz + side * m.R(6f, 9f), m.R(0f, 360f), m.R(0.9f, 1.2f));
                    if (m.R() < 0.3f) m.Put(m.R() < 0.6f ? "Poplar" : "Willow", x + m.R(6f, 9f) * (m.R() < 0.5f ? 1f : -1f), zz + side * m.R(2f, 7f), m.R(0f, 360f), m.R(0.85f, 1.15f));
                    // kitchen garden: fence stretch, woodpile or cart by the gate
                    if (m.R() < 0.7f) m.Put("PlankFence", x + m.R(-3f, 3f), zz + side * m.R(4.5f, 6f), m.R(-8f, 8f));
                    if (m.R() < 0.3f) m.Put("LogPile", x + m.R(4f, 6f), zz + m.R(-2f, 2f), m.R(0f, 360f));   // woodpile by the house
                    if (m.R() < 0.2f) m.Put("Cart", x + m.R(-6f, 6f), zz - side * m.R(4f, 6f), m.R(0f, 360f));
                    if (m.R() < 0.3f) m.Put("Haystack", x + m.R(-7f, 7f), zz + side * m.R(7f, 10f), m.R(0f, 360f), m.R(0.9f, 1.2f));
                    home++;
                    break;
                }
            }
            m.Solid("Church", 88f, -36f, 0f, new Vector3(8f, 6f, 16f), 0.8f);
            m.Solid("Windmill", -48f, 44f, 0f, new Vector3(4f, 6f, 4f));

            // the blockers stay (they shape the lanes); what grows on them is a small grove, not a wood
            m.Forest(-100f, -30f, 20f, 20f, Wood, "BushA", 0.3f);
            m.Forest(100f, -30f, 20f, 20f, Wood, "BushA", 0.5f);
            m.Forest(-100f, 40f, 20f, 20f, Wood, "BushA", 0.5f);
            m.Forest(100f, 40f, 20f, 20f, Wood, "BushA", 0.3f);
            m.Forest(-22f, -38f, 12f, 14f, Wood, "BushA", 0.3f);
            m.Forest(22f, -38f, 12f, 14f, Wood, "BushA", 0.3f);
            m.Forest(-22f, 48f, 12f, 14f, Wood, "BushA", 0.3f);
            m.Forest(22f, 48f, 12f, 14f, Wood, "BushA", 0.3f);

            // lone trees and orchard rows
            foreach (var p in new[]
            {
                new Vector2(-33, -58), new Vector2(34, -60), new Vector2(-30, 66), new Vector2(57, 52), new Vector2(-14, -96), new Vector2(54, -74),
            })
            {
                m.Put(Leafy[m.Rng.Next(Leafy.Length)], p.x, p.y, m.R(0f, 360f), m.R(0.9f, 1.15f));
                for (int i = 0; i < 2; i++)
                    m.Put(Shrubs[m.Rng.Next(3)], p.x + m.R(-3.5f, 3.5f), p.y + m.R(-3.5f, 3.5f), m.R(0f, 360f), m.R(0.6f, 1f));
            }

            // tall firs standing alone beside the tracks, broken fences and felled timber
            foreach (var road in m.Def.roads)
                for (int i = 0; i + 1 < road.Length; i++)
                {
                    Vector2 a = road[i], b = road[i + 1], side = new Vector2((b - a).y, -(b - a).x).normalized;
                    for (float t = m.R(8f, 20f); t < (b - a).magnitude; t += m.R(18f, 36f))
                    {
                        var p = a + (b - a).normalized * t + side * ((m.R() < 0.5f ? -1f : 1f) * m.R(7f, 13f));
                        if (!m.Open(p.x, p.y, 6f) || Mathf.Abs(p.x) < 6f) continue;
                        float roll = m.R();
                        if (roll < 0.14f) m.Put(RoadTrees[m.Rng.Next(RoadTrees.Length)], p.x, p.y, m.R(0f, 360f), m.R(0.85f, 1.15f));
                        else if (roll < 0.3f) m.Put("PlankFence", p.x, p.y, Mathf.Atan2((b - a).x, (b - a).y) * Mathf.Rad2Deg + 90f + m.R(-9f, 9f));   // a broken stretch, nothing else
                    }
                }

            m.Decals("Scorch", 14, 3f, 6f);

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

            // ---- art pass: fields, hedgerows, tree lines, orchard, balka, story props ----
            for (int fi = 0; fi < m.Def.fields.Length; fi++)
            {
                var f = m.Def.fields[fi];
            }
            m.TreeLine(new Vector2(-6f, 108f), new Vector2(-70f, 100f), RoadTrees, 11f, 1.5f, 0.9f, 1.15f);
            foreach (var orchard in new[] { new Vector2(62f, -62f), new Vector2(-72f, 78f), new Vector2(-80f, -26f), new Vector2(80f, 26f) })
            {
                int cols = orchard.y * orchard.y > 1500f ? 6 : 4, rows = orchard.y * orchard.y > 1500f ? 4 : 3;
                for (int i = 0; i < cols; i++)
                    for (int j = 0; j < rows; j++)
                    {
                        // rows with a little irregularity, a gap where a tree died
                        float ox = orchard.x + (i - (cols - 1) / 2f) * 6.2f + m.R(-0.4f, 0.4f), oz = orchard.y + (j - (rows - 1) / 2f) * 6.2f + m.R(-0.4f, 0.4f);
                        if (m.R() < 0.92f && m.Open(ox, oz, 3f)) m.Put("Apple", ox, oz, m.R(0f, 360f), m.R(0.9f, 1.12f));
                    }
            }
            // balka: scrub and the odd tree on the banks, rank bushes in the bed
            foreach (var line in m.Def.ravines)
                for (int i = 0; i + 1 < line.Length; i++)
                {
                    Vector2 a = line[i], b = line[i + 1], dir = (b - a).normalized, n = new Vector2(-dir.y, dir.x);
                    for (float t = 0f; t < (b - a).magnitude; t += m.R(3f, 6f))
                    {
                        var c = a + dir * t;
                        float off = m.R(-1f, 1f) * m.Def.ravineWidth * 1.1f;
                        var q = c + n * off;
                        if (m.DistToRoad(q.x, q.y) < 8f) continue;
                        if (Mathf.Abs(off) > m.Def.ravineWidth * 0.55f && m.R() < 0.34f) m.Put(BalkaTrees[m.Rng.Next(BalkaTrees.Length)], q.x, q.y, m.R(0f, 360f), m.R(0.85f, 1.15f));
                        else m.Put(Shrubs[m.Rng.Next(3)], q.x, q.y, m.R(0f, 360f), m.R(0.6f, 1.1f));
                    }
                }
            // shell holes: craters with scorch, flung soil, and shattered trees nearby
            for (int ci = 0; ci < m.Def.craters.Length; ci++)
            {
                var c = m.Def.craters[ci];
                m.Decal("Crater", c.x, c.y, m.R(3.4f, 5f), m.R(0f, 360f), m.R(0.8f, 1.3f));
                m.Decal("Blast", c.x, c.y, m.R(4.2f, 6.2f), m.R(0f, 360f), m.R(0.7f, 1.4f));
                for (int k = 0; k < 3; k++)   // flung clods on the rim
                {
                    float a = m.R(0f, 6.28f), rr = m.R(3.2f, 6f);
                    m.Put("Boulder", c.x + Mathf.Cos(a) * rr, c.y + Mathf.Sin(a) * rr, m.R(0f, 360f), m.R(0.05f, 0.11f));
                }
                if (ci % 3 == 0) m.Decal("MudSplash", c.x + m.R(-1f, 1f), c.y + m.R(-1f, 1f), m.R(6f, 9f), m.R(0f, 360f));
                if (ci % 3 == 1 && m.Open(c.x + 5f, c.y + 3f, 6f)) m.Put("BurntTreeA", c.x + m.R(3.5f, 6f), c.y + m.R(-4f, 4f), m.R(0f, 360f), m.R(0.8f, 1.1f));
            }
            m.TrackRoads();
            m.TrackTrails();
            m.Decals("MudSplash", 30, 4f, 8f, 110f);
            // strongpoints dug in on both lanes, facing the likely approach
            foreach (var sx in new[] { -1f, 1f })
            {
                m.Solid("Sandbags", sx * 13f, -33f, 0f, new Vector3(5.6f, 1f, 1.4f), 0f, false);
                m.Solid("Sandbags", sx * 18.5f, -31.5f, sx * -38f, new Vector3(5.6f, 1f, 1.4f), 0f, false);
                m.Put("Crates", sx * 15f, -37f, m.R(0f, 360f), 0.85f);
                m.Solid("Sandbags", sx * 13f, 41f, 180f, new Vector3(5.6f, 1f, 1.4f), 0f, false);
                m.Solid("Sandbags", sx * 18.5f, 39.5f, 180f + sx * 38f, new Vector3(5.6f, 1f, 1.4f), 0f, false);
            }
            // each rail yard keeps one tight stores cluster on its quiet side; the other points are villages and the works, which dress themselves
            foreach (var sup in m.Def.supplies)
                if (sup.home)
                {
                    float sgn = sup.pos.x < 0f ? 1f : -1f;
                    float px = sup.pos.x + sgn * (sup.radius + 1f), pz = sup.pos.z;
                    if (m.DistToRoad(px, pz) > m.Def.roadWidth + 2f)
                    {
                        m.Put("Crates", px, pz, m.R(0f, 360f), 0.95f);
                        m.Put("Barrels", px + 2.6f, pz + 1.4f, m.R(0f, 360f), 0.9f);
                        m.Put("Cart", px - 0.5f, pz - 3.8f, m.R(0f, 360f));
                    }
                }

            // village-edge positions facing the approach from the centre: sandbag arcs, set off the road, with one stores crate
            foreach (var sx in new[] { -1f, 1f })
                foreach (var dz in new[] { -9f, 10f })
                {
                    float px = sx * 47f, pz = dz;
                    if (m.DistToRoad(px, pz) < m.Def.roadWidth + 3f) continue;
                    m.Solid("Sandbags", px, pz, sx * -90f + m.R(-8f, 8f), new Vector3(5.6f, 1f, 1.4f), 0f, false);
                    if (dz < 0f) m.Put("Crates", px + sx * 3f, pz - 1.5f, m.R(0f, 360f), 0.8f);
                }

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
            for (float x = -150f; x <= 150f; x += 32f) m.Put("Pole", x, RoadZ(x) + 6.5f, 90f);

            // rubble where the fighting has been, then bushes and stones everywhere
            foreach (var c in m.Def.craters)
                if (m.R() < 0.25f && m.DistToRoad(c.x, c.y) > 3f)
                    m.Put("Debris", c.x + m.R(-2f, 2f), c.y + m.R(-2f, 2f), m.R(0f, 360f), m.R(0.4f, 0.8f));
            m.Scatter(Shrubs, 10, 3, 2.2f, 0.4f, 0.8f);
            m.Scatter(new[] { "Boulder" }, 8, 2, 2.5f, 0.1f, 0.25f);
            m.Scatter(new[] { "Boulder" }, 4, 2, 3f, 0.6f, 1f);
            m.Scatter(Leafy, 6, 3, 5f, 0.9f, 1.15f);   // a few small groves out in the fields

            m.Border(Wood, 200);
        }

        static void Ruin(MapBuilder m, string prop, float x, float z, float yaw)
        {
            var size = prop switch
            {
                "RuinHouseA" => new Vector3(10f, 4.4f, 7f), "RuinHouseC" => new Vector3(9f, 4.0f, 6.6f), "RuinHouseD" => new Vector3(10.8f, 4.6f, 6.4f),
                "RuinHouseE" => new Vector3(7f, 3.6f, 7f), _ => new Vector3(7.4f, 3.8f, 6f),
            };
            var root = m.Solid(prop, x, z, yaw, size);
            // mirror and vary the footprint a little so the same five ruins never read as copies
            // (positive scale only: negative scale breaks BoxColliders and NavMesh carving; variety comes from yaw + footprint)
            float sc = m.R(0.94f, 1.1f);
            root.transform.localScale = new Vector3(sc * m.R(0.92f, 1.08f), sc, sc * m.R(0.92f, 1.08f));
            for (int i = 0; i < 3; i++)    // rubble spilt inside and outside the walls
                m.Put("Debris", x + m.R(-size.x * 0.6f, size.x * 0.6f), z + m.R(-size.z * 0.6f, size.z * 0.6f), m.R(0f, 360f), m.R(0.4f, 0.95f));
            if (m.R() < 0.25f) m.Put("LogPile", x + m.R(-3f, 3f), z + m.R(-2f, 2f), m.R(0f, 360f), 0.35f);    // fallen, charred beams
            for (int i = 0; i < 1; i++)
                m.Put("BushB", x + m.R(-6.5f, 6.5f), z + (m.R() > 0.5f ? 1f : -1f) * (size.z * 0.5f + m.R(0.5f, 2f)), m.R(0f, 360f), m.R(0.6f, 1f));
        }
    }
}
