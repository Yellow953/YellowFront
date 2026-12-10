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

        public static bool Fits(MapBuilder m, float x, float z, float halfW, float halfD)
        {
            // sample the footprint against streets, then keep clear of squares and the two bases
            for (int i = -1; i <= 1; i++)
                for (int j = -1; j <= 1; j++)
                    if (m.DistToRoad(x + i * halfW, z + j * halfD) < m.Def.roadWidth + 2.5f) return false;
            float reach = Mathf.Max(halfW, halfD);
            foreach (var s in m.Def.sectors)
                if (Vector2.Distance(new Vector2(x, z), new Vector2(s.pos.x, s.pos.z)) < s.radius * 0.8f + reach) return false;
            var p = new Vector3(x, 0f, z);
            return Vector3.Distance(p, MapBuilder.PlayerHq) > 38f + reach && Vector3.Distance(p, MapBuilder.EnemyHq) > 38f + reach;
        }

        public static SectorDef[] Sectors(string south, string north, string west, string east, string centre) => new SectorDef[]
        {
            new() { name = south, pos = new Vector3(-45f, 0f, -72f), radius = 16f, mp = 0.4f, mat = 0.3f, owner = 0 },
            new() { name = north, pos = new Vector3(45f, 0f, 82f), radius = 16f, mp = 0.4f, mat = 0.3f, owner = 1 },
            new() { name = west, pos = new Vector3(-66f, 0f, 2f), radius = 17f, mp = 0.8f, mat = 0.1f, owner = -1 },
            new() { name = east, pos = new Vector3(66f, 0f, 2f), radius = 17f, mp = 0.1f, mat = 0.8f, owner = -1 },
            new() { name = centre, pos = new Vector3(0f, 0f, 5f), radius = 20f, mp = 0.4f, mat = 0.4f, owner = -1 },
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
