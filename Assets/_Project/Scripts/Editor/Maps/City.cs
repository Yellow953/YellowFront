using System.Collections.Generic;
using UnityEngine;

namespace YellowFront.EditorTools
{
    /// <summary>Lays out city blocks on a street grid, leaving roads, squares and the base yards clear.</summary>
    static class City
    {
        public struct Block { public string model; public float width, depth, height; }

        public static Block B(string model, float width, float height) => new() { model = model, width = width, depth = 10f, height = height };

        public static void Fill(MapBuilder m, Block[] blocks, IEnumerable<float> columns, IEnumerable<float> rows, float chance,
                                System.Action<float, float, float> eachBlock)
        {
            foreach (var z in rows)
                foreach (var x in columns)
                {
                    if (m.R() > chance) continue;
                    var b = blocks[m.Rng.Next(blocks.Length)];
                    float yaw = m.R() < 0.5f ? 0f : 180f;
                    if (!Fits(m, x, z, b.width * 0.5f, b.depth * 0.5f)) continue;
                    m.Solid(b.model, x, z, yaw, new Vector3(b.width, b.height, b.depth));
                    eachBlock?.Invoke(x, z, b.width);
                }
        }

        /// <summary>Lines the pavements with parked cars, stalls, benches and columns, and puts squares' furniture in the yards.</summary>
        public static void Dress(MapBuilder m, bool market, bool cars)
        {
            float rw = m.Def.roadWidth;
            foreach (var road in m.Def.roads)
                for (int i = 0; i + 1 < road.Length; i++)
                {
                    Vector2 a = road[i], b = road[i + 1], dir = (b - a).normalized, side = new(dir.y, -dir.x);
                    float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                    for (float t = m.R(3f, 10f); t < (b - a).magnitude; t += m.R(9f, 17f))
                    {
                        float s = m.R() < 0.5f ? -1f : 1f;
                        var p = a + dir * t + side * (s * (rw + 1.5f));
                        if (Mathf.Abs(p.x) > 150f || Mathf.Abs(p.y) > 150f || !Clear(m, p, 2.2f)) continue;
                        float roll = m.R();
                        if (roll < 0.22f && cars) m.Solid(m.R() < 0.5f ? "CarBlue" : "CarRed", p.x, p.y, yaw + m.R(-6f, 6f), new Vector3(2f, 2f, 4.6f), 0f, false);
                        else if (roll < 0.42f && market) m.Solid(m.R() < 0.5f ? "StallRed" : "StallGreen", p.x + side.x * s, p.y + side.y * s, yaw + 90f * s, new Vector3(3f, 2f, 2f), 0f, false);
                        else if (roll < 0.6f) m.Put("Bench", p.x, p.y, yaw - 90f * s);
                        else if (roll < 0.72f) m.Put("AdColumn", p.x, p.y, m.R(0f, 360f));
                        else if (roll < 0.86f) m.Put("Cart", p.x, p.y, yaw + m.R(-30f, 30f));
                        else { m.Put("Crates", p.x, p.y, m.R(0f, 360f), 0.8f); m.Put("Barrels", p.x + dir.x * 1.8f, p.y + dir.y * 1.8f, m.R(0f, 360f), 0.8f); }
                    }
                }
            // garden walls bound the yards between buildings and pavement
            for (float z = -130f; z <= 130f; z += 7f)
                for (float x = -140f; x <= 140f; x += 7f)
                {
                    var p = new Vector2(x + m.R(-1f, 1f), z + m.R(-1f, 1f));
                    if (m.R() > 0.17f || !Clear(m, p, 3.4f) || m.DistToRoad(p.x, p.y) < rw + 4.5f) continue;
                    m.Put("GardenWall", p.x, p.y, m.R() < 0.5f ? 0f : 90f);
                }
            foreach (var s in m.Def.supplies)
                if (!s.home) m.Solid("Fountain", s.pos.x + 7f, s.pos.z - 6f, 0f, new Vector3(4.6f, 1f, 4.6f), 0f, false);
        }

        static bool Clear(MapBuilder m, Vector2 p, float radius)
        {
            var v = new Vector3(p.x, 0f, p.y);
            if (Vector3.Distance(v, MapBuilder.PlayerHq) < 30f || Vector3.Distance(v, MapBuilder.EnemyHq) < 30f) return false;
            if (m.DistToRoad(p.x, p.y) < m.Def.roadWidth + 1.2f) return false;
            if (m.NearSupply(p.x, p.y, 7f + radius)) return false;
            Physics.SyncTransforms();
            return !Physics.CheckSphere(m.Ground(v) + Vector3.up * (radius + 0.3f), radius, ~(1 << m.Terrain.gameObject.layer));
        }

        /// <summary>Cracks, stains, drain covers and litter that break up the paving.</summary>
        public static void Grime(MapBuilder m, bool snow)
        {
            foreach (var road in m.Def.roads)
                for (int i = 0; i + 1 < road.Length; i++)
                    for (float t = m.R(6f, 18f); t < (road[i + 1] - road[i]).magnitude; t += m.R(20f, 34f))
                    {
                        var p = road[i] + (road[i + 1] - road[i]).normalized * t;
                        if (Mathf.Abs(p.x) < 150f && Mathf.Abs(p.y) < 150f) m.Decal("Manhole", p.x + m.R(-1f, 1f), p.y + m.R(-1f, 1f), 1.6f, m.R(0f, 360f));
                    }
            m.Decals("CrackA", 140, 3f, 7f);
            m.Decals("CrackB", 140, 3f, 7f);
            m.Decals("Stain", 130, 3f, 9f);
            m.Decals("Paper", 150, 2f, 4.5f);
            m.Decals("Pebbles", 160, 2f, 5f);
            m.Decals("Scorch", 30, 4f, 8f);
            if (snow) m.Decals("SnowPatch", 130, 2f, 7f);
            else { m.Decals("Sand", 90, 4f, 11f); m.Decals("Leaves", 180, 2f, 4.5f); }
        }

        /// <summary>Packs small houses and sheds into the gaps between the big blocks, keeping lanes wide enough for tanks.</summary>
        public static void Infill(MapBuilder m, Block[] small, float chance)
        {
            const float lane = 3.2f;
            for (float z = -138f; z <= 138f; z += 8.5f)
                for (float x = -145f; x <= 145f; x += 8.5f)
                {
                    float px = x + m.R(-2f, 2f), pz = z + m.R(-2f, 2f);
                    var b = small[m.Rng.Next(small.Length)];
                    bool turned = m.R() < 0.4f;
                    float yaw = (turned ? 90f : 0f) + (m.R() < 0.5f ? 0f : 180f);
                    float halfW = (turned ? 7f : b.width) * 0.5f, halfD = (turned ? b.width : 7f) * 0.5f;
                    if (m.R() > chance || !Fits(m, px, pz, halfW + 1f, halfD + 1f)) continue;
                    Physics.SyncTransforms();
                    var centre = m.Ground(new Vector3(px, 0f, pz)) + Vector3.up * 3f;
                    if (Physics.CheckBox(centre, new Vector3(halfW + lane, 2f, halfD + lane), Quaternion.identity, ~(1 << m.Terrain.gameObject.layer))) continue;
                    m.Solid(b.model, px, pz, yaw, new Vector3(b.width, b.height, 7f));
                }
        }

        /// <summary>A rectangle (x, z, w, h) the generic fill keeps out of, e.g. a hand-dressed patch.</summary>
        public static Rect Exclude = new(0f, 0f, 0f, 0f);

        public static bool Fits(MapBuilder m, float x, float z, float halfW, float halfD)
        {
            if (Exclude.width > 0f && x + halfW > Exclude.xMin && x - halfW < Exclude.xMax && z + halfD > Exclude.yMin && z - halfD < Exclude.yMax) return false;
            // sample the footprint against streets, then keep clear of squares and the two bases
            for (int i = -1; i <= 1; i++)
                for (int j = -1; j <= 1; j++)
                    if (m.DistToRoad(x + i * halfW, z + j * halfD) < m.Def.roadWidth + 2.5f) return false;
            float reach = Mathf.Max(halfW, halfD);
            foreach (var s in m.Def.supplies)
                if (Vector2.Distance(new Vector2(x, z), new Vector2(s.pos.x, s.pos.z)) < s.radius * 0.8f + reach) return false;
            var p = new Vector3(x, 0f, z);
            return Vector3.Distance(p, MapBuilder.PlayerHq) > 38f + reach && Vector3.Distance(p, MapBuilder.EnemyHq) > 38f + reach;
        }

        public static SupplyDef[] Supplies(string south, string north, string west, string east, string centre) => new SupplyDef[]
        {
            new() { name = south, pos = new Vector3(-34f, 0f, -58f), radius = 12f, amount = 9000f, home = true },
            new() { name = north, pos = new Vector3(34f, 0f, 68f), radius = 12f, amount = 9000f, home = true },
            new() { name = west, pos = new Vector3(-66f, 0f, 13f), radius = 14f, amount = 12000f },
            new() { name = east, pos = new Vector3(66f, 0f, -9f), radius = 14f, amount = 12000f },
            new() { name = centre, pos = new Vector3(-12f, 0f, 5f), radius = 16f, amount = 12000f },
        };

        /// <summary>A grid of streets: two avenues, three cross streets and the approaches to both bases.</summary>
        public static Vector2[][] Streets() => new[]
        {
            new[] { new Vector2(0, -190), new Vector2(0, 190) },
            new[] { new Vector2(-44, -72), new Vector2(-44, 2), new Vector2(-44, 60) },
            new[] { new Vector2(44, -60), new Vector2(44, 2), new Vector2(44, 82) },
            new[] { new Vector2(-190, 2), new Vector2(190, 2) },
            new[] { new Vector2(-190, -42), new Vector2(190, -42) },
            new[] { new Vector2(-190, 46), new Vector2(190, 46) },
            new[] { new Vector2(-45, -72), new Vector2(0, -72) },
            new[] { new Vector2(0, 82), new Vector2(45, 82) },
        };

        public static float[] Columns() => new[] { -140f, -122f, -104f, -86f, -66f, -29f, -15f, 15f, 29f, 66f, 86f, 104f, 122f, 140f };
        public static float[] Rows() => new[] { -134f, -112f, -94f, -57f, -27f, -13f, 17f, 31f, 61f, 76f, 104f, 126f };
    }
}
