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
            trails = KurskLayout.Trails,
            craters = KurskLayout.AwayFromFolds(new Vector2[]
            {
                new(-18, -20), new(-9, -26), new(14, -18), new(22, -28), new(-30, -8), new(31, -12), new(-5, -6), new(9, 3), new(-14, 14),
                new(18, 18), new(-26, 28), new(8, 30), new(26, 38), new(-12, 44), new(-22, -36), new(36, -42), new(-40, 18), new(42, 12),
                new(0, -12), new(-3, 22), new(12, -48), new(-16, -56), new(6, 56), new(-32, 52),
                new(-93, -58), new(-118, -72), new(96, 66), new(122, 50), new(-112, 90), new(116, -64), new(-68, -74),
            }),
            lowPoly = true,
            layers = new[] { "LPGrass", "LPGrassDark", "LPMud", "Wheat", "Scorched", "LPPuddle", "RoadGravel", "Ploughed", "Stubble", "Rye", "WheatLight", "Sunflower", "WheatRich", "WheatGreen", "WheatLodged", "Steppe" },
            tiles = new[] { 7f, 9f, 6f, 7f, 6f, 6f, 4f, 5f, 4f, 7f, 7f, 6f, 7f, 7f, 7f, 7f },
            wheat3D = true, wheatArea = new Vector3(0f, 0f, 0f),
            clearings = new[] { new Vector3(-96f, -60f, 4.6f), new Vector3(-88f, -66f, 4.6f), new Vector3(102f, 60f, 4.6f) },
            cropSeeds = KurskLayout.Seeds, noCrop = KurskLayout.NoCrop,
            fieldRoll = 0.7f,
            folds = KurskLayout.Folds, burns = KurskLayout.Burns,
            hills = KurskLayout.Hills, ravineWidth = 7f,
            ravines = KurskLayout.Ravines,
            sunAngles = new Vector3(40f, 225f, 0f),   // 40 deg up, shadows fall toward camera-left
            sunColor = new Color(1f, 0.95f, 0.86f),   // ~5800K, warm but not orange
            sunIntensity = 3.2f, shadowStrength = 0.85f,
            skyAmbient = new Color(0.58f, 0.68f, 0.88f), equatorAmbient = new Color(0.62f, 0.62f, 0.60f), groundAmbient = new Color(0.40f, 0.34f, 0.26f),
            fogColor = new Color(0.80f, 0.75f, 0.64f),   // dust haze
            fogStart = 100f, fogEnd = 450f,
            exposure = 0.95f, contrast = 8f, vignette = 0.06f, saturation = -5f, temperature = 0f,   // Kursk summer: neutral white balance, warm sun only
            shadowTint = new Color(0.97f, 0.98f, 1.02f), highlightTint = new Color(1.02f, 1.0f, 0.98f), greenShift = 0f,
            clouds = 0.15f,
            populate = Populate,
        };

        static void Populate(MapBuilder m)
        {
            // budgets (see KurskLayout): 5 village houses + church + windmill, ~50 trees, 5 prop clusters, 3 wrecks. Everything else stays empty field.
            // curved earth folds shape the lanes: the form is in the heightmap, the blockers and cover follow each segment
            foreach (var fold in m.Def.folds)
            {
                m.FoldBlockers(fold);
                for (int i = 0; i + 1 < fold.pts.Length; i++)
                    m.Put(Shrubs[m.Rng.Next(3)], Mathf.Lerp(fold.pts[i].x, fold.pts[i + 1].x, 0.5f) + m.R(-1.5f, 1.5f), Mathf.Lerp(fold.pts[i].y, fold.pts[i + 1].y, 0.5f) + m.R(-1.5f, 1.5f), m.R(0f, 360f), m.R(0.5f, 0.9f));
            }

            // the village: five houses strung along the east-west road, each with a kitchen garden behind it
            int ho = 0;
            foreach (var h in KurskLayout.Village)
            {
                float away = h.z > 0f ? 1f : -1f;   // the garden lies on the side away from the road
                switch (h.state)
                {
                    case KurskLayout.State.Intact:
                        m.Solid("HouseMazanka" + (ho % 2 == 0 ? "A" : "B"), h.x, h.z, h.yaw + m.R(-4f, 4f), new Vector3(7.4f, 3.8f, 5.6f));
                        break;
                    case KurskLayout.State.Damaged:
                        Ruin(m, h.model, "RuinMazanka" + (ho % 2 == 0 ? "A" : "B"), h.x, h.z, h.yaw + m.R(-9f, 9f));
                        break;
                    default:   // burnt out: the stove and chimney stand, the rest is ash and a few charred beams
                        // stove and brick chimney stand in a field of ash and fallen beams (kit model with baked rigid-body rubble, same collision as the old chimney)
                        bool varB = false;   // burnt A here; B is available for other sites
                        float byaw = h.yaw + m.R(-9f, 9f);
                        m.Solid("BurntMazanka" + (varB ? "B" : "A"), h.x, h.z, byaw, new Vector3(5f, 12f, 5f));
                        m.Decal("Scorch", h.x, h.z, 10.5f, m.R(0f, 360f), 1f);
                        m.RuinSmoke(h.x, h.z, byaw, varB ? new Vector3(-0.85f, 4.5f, -0.5f) : new Vector3(-0.75f, 4.95f, -0.5f));
                        break;
                }
                // two fruit trees and a stretch of fence in the garden
                // on the camera's side of the road (south, away < 0) the trees stand beside the house, never between it and the lens
                bool camSide = away < 0f;
                float sx1 = camSide ? -m.R(7f, 9f) : m.R(-4f, -1.5f), sx2 = camSide ? m.R(10.5f, 12.5f) : m.R(2f, 6f);
                m.Put("Apple", h.x + sx1, h.z + away * (camSide ? m.R(2f, 5f) : m.R(8f, 10f)), m.R(0f, 360f), m.R(0.9f, 1.15f));
                m.Put(ho % 2 == 0 ? "Apple" : "Willow", h.x + sx2, h.z + away * (camSide ? m.R(2f, 6f) : m.R(7f, 11f)), m.R(0f, 360f), m.R(0.9f, 1.15f));
                m.Put("PlankFence", h.x + m.R(-3f, 3f), h.z + away * 5.6f, m.R(-6f, 6f));
                m.Put("PlankFence", h.x + m.R(-9f, -6f), h.z + away * 5.9f, m.R(-6f, 6f));
                ho++;
            }
            // farm clutter, inside the village only
            m.Put("Cart", -122f, 10f, 70f);
            m.Put("Haystack", -52f, 28f, 20f, 1.05f);
            m.Put("LogPile", -98f, -20f, 100f);

            // the church stands alone by the road on the east side, with a few trees; the windmill has its own small rise by the village
            m.Solid("Church", KurskLayout.Church.x, KurskLayout.Church.y, 0f, new Vector3(8f, 6f, 16f), 0.8f);
            foreach (var t in KurskLayout.ChurchTrees) m.Put(t.x == 92f ? "Willow" : "Poplar", t.x, t.y, m.R(0f, 360f), m.R(0.9f, 1.15f));
            m.Solid("Windmill", KurskLayout.Windmill.x, KurskLayout.Windmill.y, 25f, new Vector3(4f, 6f, 4f));

            // four small clumps keep the old lane blockers (smaller), a handful of lone trees stand in the fields
            foreach (var c in KurskLayout.Clumps) m.Forest(c.x, c.y, 10f, 10f, Wood, null, c.z / 5.88f);
            m.Put("Oak", -66f, -64f, 40f, 1.05f);   // test patch: one tree beside the weed strip
            foreach (var p in KurskLayout.LoneTrees) m.Put(Leafy[m.Rng.Next(Leafy.Length)], p.x, p.y, m.R(0f, 360f), m.R(0.95f, 1.15f));

            // balkas: about 25 trees on the banks in all, scrub in between
            float totalLen = 0f;
            foreach (var line in m.Def.ravines) for (int i = 0; i + 1 < line.Length; i++) totalLen += (line[i + 1] - line[i]).magnitude;
            float treeEvery = totalLen / 25f, acc = treeEvery * 0.5f;
            foreach (var line in m.Def.ravines)
                for (int i = 0; i + 1 < line.Length; i++)
                {
                    Vector2 a = line[i], b = line[i + 1], dir = (b - a).normalized, n = new Vector2(-dir.y, dir.x);
                    for (float t = m.R(0f, 3f); t < (b - a).magnitude; t += m.R(5f, 8f))
                    {
                        acc += 6.5f;
                        var q = a + dir * t + n * (m.R(0.45f, 1f) * (m.R() < 0.5f ? -1f : 1f) * m.Def.ravineWidth);
                        if (m.DistToRoad(q.x, q.y) < 8f) continue;
                        if (acc >= treeEvery) { acc -= treeEvery; m.Put(BalkaTrees[m.Rng.Next(BalkaTrees.Length)], q.x, q.y, m.R(0f, 360f), m.R(0.85f, 1.15f)); }
                        else if (m.R() < 0.55f) m.Put(Shrubs[m.Rng.Next(3)], q.x, q.y, m.R(0f, 360f), m.R(0.6f, 1.05f));
                    }
                }

            // shell holes in the fields: bowls in the heightmap, scorched and splashed; no props
            foreach (var c in m.Def.craters)
            {
                if (m.NewLook(c.x, c.y)) continue;   // the new look paints its own irregular shell holes into the ground
                m.Decal("Crater", c.x, c.y, m.R(3.4f, 5f), m.R(0f, 360f), m.R(0.8f, 1.3f));
                m.Decal("Blast", c.x, c.y, m.R(4.2f, 6.2f), m.R(0f, 360f), m.R(0.7f, 1.4f));
            }
            m.Decals("Scorch", 3, 2.4f, 4.2f);
            m.TrackRoads();
            m.TrackTrails();

            // prop clusters (five): a supply dump at each base, the defence line on Hill 252, two wreck sites
            foreach (var d in KurskLayout.Dumps)
            {
                m.Put("Crates", d.x, d.y, m.R(0f, 360f), 1f);
                m.Put("Crates", d.x + 2.7f, d.y + 1.3f, m.R(0f, 360f), 0.85f);
                m.Put("Barrels", d.x - 2.4f, d.y + 1.5f, m.R(0f, 360f), 0.9f);
                m.Put("Barrels", d.x + 0.6f, d.y - 2.5f, m.R(0f, 360f), 0.9f);
            }
            foreach (var d in KurskLayout.Defences)
            {
                m.Solid("Sandbags", d.x - 6.5f, d.y - 1.2f, 20f, new Vector3(5.6f, 1f, 1.4f), 0f, false);
                m.Solid("Sandbags", d.x, d.y, 0f, new Vector3(5.6f, 1f, 1.4f), 0f, false);
                m.Solid("Sandbags", d.x + 6.5f, d.y - 1.2f, -20f, new Vector3(5.6f, 1f, 1.4f), 0f, false);
                m.Put("Crates", d.x + 0.5f, d.y - 3.2f, m.R(0f, 360f), 0.85f);
            }
            foreach (var w in KurskLayout.Wrecks) m.Wreck(w.model, w.x, w.z, w.yaw, w.burning);
            m.Decals("MudSplash", 6, 3f, 5.5f, 110f);

            int trees = 0, shrubs = 0;
            foreach (var kv in m.Placed)
                if (System.Array.IndexOf(new[] { "Oak", "Ash", "Linden", "Poplar", "Willow", "Apple" }, kv.Key) >= 0) trees += kv.Value;
                else if (kv.Key.StartsWith("Bush")) shrubs += kv.Value;
            Debug.Log($"[KurskCount] trees={trees} shrubs={shrubs} houses={KurskLayout.Village.Length} church=1 windmill=1 folds={m.Def.folds.Length} placed: " + string.Join(", ", System.Linq.Enumerable.Select(m.Placed, kv => $"{kv.Key}={kv.Value}")));
        }

        static void Ruin(MapBuilder m, string layoutModel, string prop, float x, float z, float yaw)
        {
            var size = layoutModel switch
            {
                "RuinHouseA" => new Vector3(10f, 4.4f, 7f), "RuinHouseC" => new Vector3(9f, 4.0f, 6.6f), "RuinHouseD" => new Vector3(10.8f, 4.6f, 6.4f),
                "RuinHouseE" => new Vector3(7f, 3.6f, 7f), _ => new Vector3(7.4f, 3.8f, 6f),
            };
            var root = m.Solid(prop, x, z, yaw, size);
            // mirror and vary the footprint a little so the same five ruins never read as copies
            // (positive scale only: negative scale breaks BoxColliders and NavMesh carving; variety comes from yaw + footprint)
            float sc = m.R(0.94f, 1.1f);
            root.transform.localScale = new Vector3(sc * m.R(0.92f, 1.08f), sc, sc * m.R(0.92f, 1.08f));
            for (int i = 0; i < 1; i++)
                m.Put("BushB", x + m.R(-6.5f, 6.5f), z + (m.R() > 0.5f ? 1f : -1f) * (size.z * 0.5f + m.R(0.5f, 2f)), m.R(0f, 360f), m.R(0.6f, 1f));
        }
    }
}
