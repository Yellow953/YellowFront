using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using YellowFront.Core;

namespace YellowFront.EditorTools
{
    /// <summary>Builds the wheat clump mesh and material, bakes clump positions from the crop plan (Crop(), tracks, craters, clearings) and adds the WheatField to the scene.</summary>
    public static class WheatBake
    {
        const string Dir = "Assets/_Project/Models/Foliage";

        public static Mesh ClumpMesh()
        {
            string path = $"{Dir}/WheatClump.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;
            var r = new System.Random(77);
            float Next(float a, float b) => a + (float)r.NextDouble() * (b - a);
            var v = new List<Vector3>(); var col = new List<Color>(); var tri = new List<int>();
            void Ring(Vector3 centre, Vector3 side, float ao, float g, float ear) { v.Add(centre - side); v.Add(centre + side); col.Add(new Color(ao, g, ear)); col.Add(new Color(ao, g, ear)); }
            void Strip(int fromRing, int rings) { for (int k = 0; k + 1 < rings; k++) { int a = fromRing + k * 2; tri.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 }); } }
            for (int s = 0; s < 16; s++)
            {
                float a = Next(0f, 6.283f), rad = Next(0.02f, 0.32f), b = a + Next(-0.6f, 0.6f), lean = Next(0.06f, 0.24f), H = Next(0.85f, 1.05f);
                var root = new Vector3(Mathf.Cos(a) * rad, 0f, Mathf.Sin(a) * rad);
                var lean3 = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b));
                float face = Next(0f, 6.283f);
                var side = new Vector3(Mathf.Cos(face), 0f, Mathf.Sin(face));
                int start = v.Count;
                for (int k = 0; k <= 3; k++)
                {
                    float t = k / 3f;
                    var p = root + lean3 * (lean * t * t) + Vector3.up * (H * t);
                    Ring(p, side * Mathf.Lerp(0.032f, 0.01f, t), Mathf.Lerp(0.22f, 1f, t), t, 0f);
                }
                Strip(start, 4);
                // the ear: a droop of grain on the tip
                var top = root + lean3 * lean + Vector3.up * H;
                var d = (lean3 * 0.6f + Vector3.up * 0.9f).normalized;
                int es = v.Count;
                Ring(top, side * 0.012f, 1f, 1f, 1f);
                Ring(top + d * 0.05f, side * 0.036f, 1f, 1f, 1f);
                Ring(top + d * 0.1f, side * 0.004f, 1f, 1f, 1f);
                Strip(es, 3);
            }
            mesh = new Mesh { name = "WheatClump" };
            mesh.SetVertices(v); mesh.SetColors(col); mesh.SetTriangles(tri, 0);
            var n = new Vector3[v.Count]; for (int i = 0; i < n.Length; i++) n[i] = Vector3.up;
            mesh.normals = n;
            mesh.RecalculateBounds();
            Directory.CreateDirectory(Dir);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        public static Material WheatMaterial()
        {
            string path = $"{Dir}/WheatInstanced.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("YellowFront/WheatInstanced")); AssetDatabase.CreateAsset(m, path); }
            return m;
        }

        /// <summary>Bake the clumps of one map and add the WheatField object. Only the area in Def.wheatArea (or the whole map when its half-size is 0).</summary>
        public static void Create(MapBuilder m)
        {
            var def = m.Def;
            float cx = def.wheatArea.x, cz = def.wheatArea.y, half = def.wheatArea.z > 0f ? def.wheatArea.z : 170f;
            if (def.wheatArea.z <= 0f) { cx = 0f; cz = 0f; }
            const float cell = 16f, spacing = 0.55f;
            var cells = new List<(Vector2 centre, List<(Vector2 xz, byte tint, byte lodge)> pts)>();
            var rng = new System.Random(4242);
            int cx0 = Mathf.FloorToInt((cx - half) / cell), cx1 = Mathf.FloorToInt((cx + half) / cell), cz0 = Mathf.FloorToInt((cz - half) / cell), cz1 = Mathf.FloorToInt((cz + half) / cell);
            for (int gz = cz0; gz <= cz1; gz++)
                for (int gx = cx0; gx <= cx1; gx++)
                {
                    var pts = new List<(Vector2, byte, byte)>();
                    for (float z = gz * cell; z < (gz + 1) * cell; z += spacing)
                        for (float x = gx * cell; x < (gx + 1) * cell; x += spacing)
                        {
                            float px = x + (float)rng.NextDouble() * spacing, pz = z + (float)rng.NextDouble() * spacing;
                            if (Mathf.Abs(px - cx) > half || Mathf.Abs(pz - cz) > half) continue;
                            if (!Keep(m, def, px, pz, rng, out byte tint, out byte lodge)) continue;
                            pts.Add((new Vector2(px, pz), tint, lodge));
                        }
                    if (pts.Count == 0) continue;
                    for (int i = pts.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (pts[i], pts[j]) = (pts[j], pts[i]); }   // shuffled: the first N of a cell are an even thinning
                    cells.Add((new Vector2((gx + 0.5f) * cell, (gz + 0.5f) * cell), pts));
                }
            string file = $"Assets/_Project/Terrain/{def.id}Wheat.bytes";
            int total = 0;
            using (var w = new BinaryWriter(File.Create(file)))
            {
                w.Write(cells.Count);
                foreach (var c in cells)
                {
                    w.Write(c.centre.x); w.Write(c.centre.y); w.Write(c.pts.Count); total += c.pts.Count;
                    foreach (var p in c.pts) { w.Write(p.xz.x); w.Write(p.xz.y); w.Write(p.tint); w.Write(p.lodge); }
                }
            }
            AssetDatabase.ImportAsset(file);
            var go = new GameObject("Wheat");
            var wf = go.AddComponent<WheatField>();
            wf.data = AssetDatabase.LoadAssetAtPath<TextAsset>(file);
            wf.mesh = ClumpMesh(); wf.material = WheatMaterial(); wf.terrain = m.Terrain;
            Debug.Log($"[Wheat] baked {total} clumps in {cells.Count} cells for {def.id}");
        }

        static bool Keep(MapBuilder m, MapDef def, float x, float z, System.Random rng, out byte tint, out byte lodge)
        {
            tint = 0; lodge = 0;
            var cr = m.Crop(x, z);
            if (cr.cover < 0.7f || (cr.kind != 0 && cr.kind != 4)) return false;
            // tracks: two crushed lanes with no standing crop, crop standing between and beside them
            if (def.trails.Length > 0 && Mathf.Abs(m.DistToTrails(x, z) - 1.15f) < 0.5f) return false;
            foreach (var cl in def.clearings) if ((cl.x - x) * (cl.x - x) + (cl.y - z) * (cl.y - z) < cl.z * cl.z) return false;
            float keep = 1f, lodgeAmt = 0f;
            for (int ci = 0; ci < def.craters.Length; ci++)
            {
                var c = def.craters[ci];
                if ((c.x - x) * (c.x - x) + (c.y - z) * (c.y - z) > 100f) continue;
                float yw = (ci * 137 % 360) * Mathf.Deg2Rad, dx = x - c.x, dz = z - c.y, u = dx * Mathf.Sin(yw) + dz * Mathf.Cos(yw), v = dx * Mathf.Cos(yw) - dz * Mathf.Sin(yw);
                float d = Mathf.Sqrt((u > 0f ? u / 1.7f : u) * (u > 0f ? u / 1.7f : u) + (v * 1.15f) * (v * 1.15f)) + (Mathf.PerlinNoise(x * 0.55f + ci, z * 0.55f) - 0.5f) * 2.4f;
                if (d < 3.8f) return false;
                float ring = 1f - MapBuilder.Smooth(3.8f, 8f, d);
                keep = Mathf.Min(keep, 1f - 0.85f * ring); lodgeAmt = Mathf.Max(lodgeAmt, ring);
            }
            float thin = MapBuilder.Smooth(0.22f, 0.32f, Mathf.PerlinNoise(x * 0.045f + 20f, z * 0.045f + 70f));
            keep *= Mathf.Lerp(0.4f, 1f, thin);
            if ((float)rng.NextDouble() > keep) return false;
            float lp = MapBuilder.Smooth(0.72f, 0.82f, Mathf.PerlinNoise(x * 0.035f + 50f, z * 0.035f + 9f));
            lodgeAmt = Mathf.Max(lodgeAmt, lp * 0.85f);
            float g = MapBuilder.Smooth(0.35f, 0.78f, Mathf.PerlinNoise(x * 0.022f + 31f, z * 0.022f + 13f));
            float tn = Mathf.Clamp01(g * 0.85f + (cr.kind == 4 ? 0.45f : 0f) + ((float)rng.NextDouble() - 0.5f) * 0.12f);
            tint = (byte)(tn * 255f); lodge = (byte)(Mathf.Clamp01(lodgeAmt) * 255f);
            return true;
        }
    }
}
