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

        // crop types: 0 wheat (and rye), 1 tall steppe grass with feather-grass plumes, 2 short meadow with wildflowers
        public static readonly string[] TypeNames = { "Wheat", "Steppe", "Meadow", "Sunflower" };
        static readonly float[] Spacing = { 0.44f, 0.38f, 0.45f, 1.1f };
        static readonly float[] SpacingZ = { 0.44f, 0.38f, 0.45f, 1.5f };   // sunflowers stand in rows

        static void Add(List<Vector3> v, List<Color> col, List<int> tri, Vector3 root, Vector3 lean3, float lean, float H, Vector3 side, float w0, float w1, float ao0, int segs, float head)
        {
            int start = v.Count;
            for (int k = 0; k <= segs; k++)
            {
                float t = k / (float)segs;
                var p = root + lean3 * (lean * t * t) + Vector3.up * (H * t);
                var sd = side * Mathf.Lerp(w0, w1, t); var c = new Color(Mathf.Lerp(ao0, 1f, t), t, 0f);
                v.Add(p - sd); v.Add(p + sd); col.Add(c); col.Add(c);
            }
            for (int k = 0; k < segs; k++) { int a = start + k * 2; tri.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 }); }
        }

        // a flat round head facing along its normal; flag goes in the blue channel (1 petals, 0.55 seed disc)
        static void Disc(List<Vector3> v, List<Color> col, List<int> tri, Vector3 centre, Vector3 sx, Vector3 sy, float r, int n, float flag)
        {
            int c0 = v.Count; var c = new Color(1f, 1f, flag);
            v.Add(centre); col.Add(c);
            for (int k = 0; k < n; k++)
            {
                float a = k * Mathf.PI * 2f / n;
                v.Add(centre + (sx * Mathf.Cos(a) + sy * Mathf.Sin(a)) * r); col.Add(c);
            }
            for (int k = 0; k < n; k++) tri.AddRange(new[] { c0, c0 + 1 + k, c0 + 1 + (k + 1) % n });
        }

        static void Head(List<Vector3> v, List<Color> col, List<int> tri, Vector3 top, Vector3 dir, Vector3 side, float len, float width)
        {
            int es = v.Count;
            var c = new Color(1f, 1f, 1f);
            v.Add(top - side * width * 0.4f); v.Add(top + side * width * 0.4f);
            v.Add(top + dir * len * 0.5f - side * width); v.Add(top + dir * len * 0.5f + side * width);
            v.Add(top + dir * len - side * width * 0.1f); v.Add(top + dir * len + side * width * 0.1f);
            for (int i = 0; i < 6; i++) col.Add(c);
            for (int k = 0; k < 2; k++) { int a = es + k * 2; tri.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 }); }
        }

        // a feathery plume (Stipa): a tapering ribbon that arches over, four rows
        static void Plume(List<Vector3> v, List<Color> col, List<int> tri, Vector3 top, Vector3 dir, Vector3 side, float len, float width, float droop = 0.35f)
        {
            int es = v.Count; var c = new Color(1f, 1f, 1f);
            for (int k = 0; k <= 4; k++)
            {
                float t = k / 4f, w = width * Mathf.Sin(Mathf.Min(1f, t * 1.5f + 0.15f) * Mathf.PI * 0.5f) * (1f - t * 0.85f);
                var p = top + dir * (len * t) + Vector3.down * (len * droop * t * t);
                v.Add(p - side * w); v.Add(p + side * w); col.Add(c); col.Add(c);
            }
            for (int k = 0; k < 4; k++) { int a = es + k * 2; tri.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 }); }
        }

        public static Mesh ClumpMesh(int type, bool far = false)
        {
            string path = $"{Dir}/{TypeNames[type]}Clump{(far ? "Far" : "")}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;
            var r = new System.Random(77 + type);
            float Next(float a, float b) => a + (float)r.NextDouble() * (b - a);
            var v = new List<Vector3>(); var col = new List<Color>(); var tri = new List<int>();
            Vector3 Ring(float a) => new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            int stalks = type == 3 ? (far ? 1 : 2) : (type == 0 ? 18 : type == 1 ? 22 : 26) / (far ? 2 : 1);
            for (int s = 0; s < stalks; s++)
            {
                float a = Next(0f, 6.283f), rad = Next(0.02f, type == 2 ? 0.22f : 0.32f), b = a + Next(-0.6f, 0.6f), face = Next(0f, 6.283f);
                var root = Ring(a) * rad; var lean3 = Ring(b); var side = Ring(face);
                if (type == 0)
                {
                    float lean = Next(0.06f, 0.24f), H = Next(0.85f, 1.05f);
                    Add(v, col, tri, root, lean3, lean, H, side, 0.032f, 0.01f, 0.22f, 3, 0f);
                    var top = root + lean3 * lean + Vector3.up * H;
                    Head(v, col, tri, top, (lean3 * 0.6f + Vector3.up * 0.9f).normalized, side, 0.1f, 0.036f);
                }
                else if (type == 3)
                {
                    // a sunflower: straight stem, four broad leaves, a big head facing the morning sun (east, a little north) and nodding down
                    root = Ring(a) * Next(0.02f, 0.25f);
                    float H = Next(1.4f, 1.8f), lean = Next(0.02f, 0.08f);
                    Add(v, col, tri, root, lean3, lean, H, side, 0.03f, 0.022f, 0.35f, 4, 0f);
                    for (int lf = 0; lf < 4; lf++)
                    {
                        float hh = Next(0.25f, 0.8f) * H; float ya = Next(0f, 6.283f);
                        var ld = Ring(ya);
                        Add(v, col, tri, root + lean3 * (lean * (hh / H) * (hh / H)) + Vector3.up * hh, ld, Next(0.28f, 0.42f), Next(0.0f, 0.12f), Vector3.Cross(Vector3.up, ld).normalized, 0.02f, 0.11f, 0.5f, 2, 0f);
                    }
                    var topP = root + lean3 * lean + Vector3.up * H;
                    var fdir = new Vector3(0.2f, 0.3f, -0.93f).normalized;
                    var sd2 = Vector3.Cross(Vector3.up, fdir).normalized; var up2 = Vector3.Cross(fdir, sd2).normalized;
                    Disc(v, col, tri, topP + fdir * 0.02f, sd2, up2, 0.27f, 12, 1f);      // petals
                    Disc(v, col, tri, topP + fdir * 0.035f, sd2, up2, 0.135f, 10, 0.55f);  // brown disc
                }
                else if (type == 1)
                {
                    // tall summer grass: dense leaf blades with a third of the culms running up to a soft, slender seed head
                    bool seed = s % 3 == 0;
                    root = Ring(a) * Next(0.01f, 0.12f);
                    float lean = Next(0.08f, 0.3f), H = seed ? Next(0.62f, 0.8f) : Next(0.38f, 0.72f);
                    Add(v, col, tri, root, lean3, lean, H, side, seed ? 0.012f : 0.03f, 0.004f, 0.22f, 3, 0f);
                    if (seed) Head(v, col, tri, root + lean3 * lean + Vector3.up * H, (lean3 * 0.6f + Vector3.up * 0.9f).normalized, side, 0.1f, 0.03f);
                }
                else
                {
                    bool flower = s % 7 == 0;
                    float lean = Next(0.03f, 0.1f), H = flower ? Next(0.26f, 0.38f) : Next(0.14f, 0.26f);
                    Add(v, col, tri, root, lean3, lean, H, side, flower ? 0.006f : 0.026f, flower ? 0.004f : 0.004f, 0.3f, 2, 0f);
                    if (flower)
                    {
                        var top = root + lean3 * lean + Vector3.up * H;
                        Head(v, col, tri, top, Vector3.up, side, 0.06f, 0.045f);
                        Head(v, col, tri, top, Vector3.up, Vector3.Cross(Vector3.up, side), 0.06f, 0.045f);
                    }
                }
            }
            mesh = new Mesh { name = TypeNames[type] + "Clump" + (far ? "Far" : "") };
            mesh.SetVertices(v); mesh.SetColors(col); mesh.SetTriangles(tri, 0);
            var n = new Vector3[v.Count]; for (int i = 0; i < n.Length; i++) n[i] = Vector3.up;
            mesh.normals = n;
            mesh.RecalculateBounds();
            Directory.CreateDirectory(Dir);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        public static Material Mat(int type)
        {
            string path = $"{Dir}/{TypeNames[type]}Instanced.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("YellowFront/WheatInstanced")); AssetDatabase.CreateAsset(m, path); }
            Color C(double r, double g, double b) => new Color((float)r, (float)g, (float)b, 1f);
            switch (type)
            {
                case 0:
                    m.SetColor("_ColorRipe", C(0.494, 0.378, 0.141)); m.SetColor("_ColorGreen", C(0.361, 0.303, 0.141)); m.SetColor("_ColorPale", C(0.521, 0.454, 0.376)); m.SetColor("_EarTint", C(0.588, 0.469, 0.188)); m.SetColor("_RootColor", C(0.227, 0.242, 0.172));
                    m.SetVector("_Wind", new Vector4(0.86f, 0.5f, 1.0f, 0.5f)); m.SetVector("_Fade", new Vector4(98f, 138f, 0f, 0f)); m.SetFloat("_HeadMode", 0f); break;
                case 1:
                    m.SetColor("_ColorRipe", C(0.142, 0.283, 0.070)); m.SetColor("_ColorGreen", C(0.155, 0.310, 0.078)); m.SetColor("_ColorPale", C(0.189, 0.351, 0.094)); m.SetColor("_EarTint", C(0.243, 0.351, 0.115)); m.SetColor("_RootColor", C(0.108, 0.216, 0.054)); m.SetFloat("_Sheen", 0f);
                    m.SetVector("_Wind", new Vector4(0.86f, 0.5f, 0.95f, 0.62f)); m.SetVector("_Fade", new Vector4(88f, 124f, 0f, 0f)); m.SetFloat("_HeadMode", 0f); break;
                case 3:
                    m.SetColor("_RootColor", C(0.08, 0.17, 0.03)); m.SetColor("_ColorRipe", C(0.13, 0.27, 0.05)); m.SetColor("_ColorGreen", C(0.15, 0.30, 0.06)); m.SetColor("_ColorPale", C(0.20, 0.32, 0.07)); m.SetColor("_EarTint", C(0.95, 0.55, 0.03));
                    m.SetVector("_Wind", new Vector4(0.86f, 0.5f, 0.9f, 0.10f)); m.SetVector("_Fade", new Vector4(70f, 98f, 0f, 0f)); m.SetFloat("_HeadMode", 2f); m.SetFloat("_Sheen", 0f); break;
                default:
                    m.SetColor("_RootColor", C(0.135, 0.256, 0.061)); m.SetColor("_ColorRipe", C(0.189, 0.317, 0.081)); m.SetColor("_ColorGreen", C(0.216, 0.351, 0.094)); m.SetColor("_ColorPale", C(0.256, 0.384, 0.108)); m.SetColor("_EarTint", C(0.8, 0.8, 0.6));
                    m.SetVector("_Wind", new Vector4(0.86f, 0.5f, 1.2f, 0.07f)); m.SetVector("_Fade", new Vector4(52f, 74f, 0f, 0f)); m.SetFloat("_HeadMode", 1f); break;
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        public static readonly float[] DrawDistance = { 140f, 126f, 76f, 100f };

        /// <summary>Bake the clumps of one map, one object per crop type. Only the area in Def.wheatArea (or the whole map when its half-size is 0).</summary>
        public static void Create(MapBuilder m)
        {
            var def = m.Def;
            float cx = def.wheatArea.x, cz = def.wheatArea.y, half = def.wheatArea.z > 0f ? def.wheatArea.z : 170f;
            if (def.wheatArea.z <= 0f) { cx = 0f; cz = 0f; }
            const float cell = 16f;
            for (int type = 0; type < TypeNames.Length; type++)
            {
                float spacing = Spacing[type];
                var cells = new List<(Vector2 centre, List<(Vector2 xz, byte tint, byte lodge)> pts)>();
                var rng = new System.Random(4242 + type);
                int cx0 = Mathf.FloorToInt((cx - half) / cell), cx1 = Mathf.FloorToInt((cx + half) / cell), cz0 = Mathf.FloorToInt((cz - half) / cell), cz1 = Mathf.FloorToInt((cz + half) / cell);
                for (int gz = cz0; gz <= cz1; gz++)
                    for (int gx = cx0; gx <= cx1; gx++)
                    {
                        var pts = new List<(Vector2, byte, byte)>();
                        for (float z = gz * cell; z < (gz + 1) * cell; z += SpacingZ[type])
                            for (float x = gx * cell; x < (gx + 1) * cell; x += spacing)
                            {
                                float jx = type == 3 ? 0.35f : spacing, jz = type == 3 ? 0.12f : spacing;
                                float px = x + (float)rng.NextDouble() * jx, pz = z + (float)rng.NextDouble() * jz;
                                if (Mathf.Abs(px - cx) > half || Mathf.Abs(pz - cz) > half) continue;
                                if (!Keep(m, def, px, pz, rng, type, out byte tint, out byte lodge)) continue;
                                pts.Add((new Vector2(px, pz), tint, lodge));
                            }
                        if (pts.Count == 0) continue;
                        for (int i = pts.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (pts[i], pts[j]) = (pts[j], pts[i]); }   // shuffled: the first N of a cell are an even thinning
                        cells.Add((new Vector2((gx + 0.5f) * cell, (gz + 0.5f) * cell), pts));
                    }
                string file = $"Assets/_Project/Terrain/{def.id}{TypeNames[type]}.bytes";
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
                var go = new GameObject(TypeNames[type]);
                var wf = go.AddComponent<WheatField>();
                wf.data = AssetDatabase.LoadAssetAtPath<TextAsset>(file);
                wf.mesh = ClumpMesh(type); wf.meshFar = ClumpMesh(type, true); wf.material = Mat(type); wf.terrain = m.Terrain;
                wf.drawDistance = DrawDistance[type]; wf.thinStart = type == 2 ? 12f : type == 3 ? 14f : 16f; wf.shadowDistance = type == 2 ? 0f : type == 3 ? 10f : 14f;
                Debug.Log($"[Wheat] baked {total} {TypeNames[type]} clumps in {cells.Count} cells for {def.id}");
            }
        }

        static bool Keep(MapBuilder m, MapDef def, float x, float z, System.Random rng, int type, out byte tint, out byte lodge)
        {
            tint = 0; lodge = 0;
            var cr = m.Crop(x, z);
            int want = cr.kind == 5 ? 1 : cr.kind == 6 ? 2 : cr.kind == 3 ? 3 : (cr.kind == 0 || cr.kind == 4) ? 0 : -1;
            // wildflowers also grow in the rank weed strips between fields (not on the road)
            bool weed = type == 2 && cr.cover < 0.5f && cr.strip > 0.4f && m.DistToRoad(x, z) > def.roadWidth + 1.4f;
            if (!weed && (cr.cover < 0.7f || want != type)) return false;
            if (weed && rng.NextDouble() > 0.75 * MapBuilder.Smooth(0.4f, 0.85f, cr.strip)) return false;
            // tracks: two crushed lanes with no standing crop, crop standing between and beside them
            if (def.trails.Length > 0 && Mathf.Abs(m.DistToTrails(x, z) - 1.15f) < (type == 2 ? 0.45f : 0.55f)) return false;
            foreach (var cl in def.clearings) if ((cl.x - x) * (cl.x - x) + (cl.y - z) * (cl.y - z) < cl.z * cl.z) return false;
            float keep = 1f, lodgeAmt = 0f;
            // grass fields are not ploughed: their edges are ragged, thinning out over a few metres; wheat keeps a clean wall
            if (type != 0 && type != 3 && !weed) keep *= MapBuilder.Smooth(0f, 2.6f, cr.edgeDist + (Mathf.PerlinNoise(x * 0.35f + 7f, z * 0.35f) - 0.5f) * 5.5f);
            for (int ci = 0; ci < def.craters.Length; ci++)
            {
                var c = def.craters[ci];
                if ((c.x - x) * (c.x - x) + (c.y - z) * (c.y - z) > 260f) continue;
                float d = MapBuilder.CraterD(ci, c, x, z);
                if (d < (MapBuilder.CraterOld(ci) ? 2.8f : 3.8f)) return false;
                float ring = 1f - MapBuilder.Smooth(3.8f, 8f, d);
                keep = Mathf.Min(keep, 1f - 0.85f * ring); lodgeAmt = Mathf.Max(lodgeAmt, ring);
            }
            float thin = MapBuilder.Smooth(0.22f, 0.32f, Mathf.PerlinNoise(x * 0.045f + 20f, z * 0.045f + 70f));
            keep *= Mathf.Lerp(0.85f, 1f, thin);
            if ((float)rng.NextDouble() > keep) return false;
            float lp = MapBuilder.Smooth(0.72f, 0.82f, Mathf.PerlinNoise(x * 0.035f + 50f, z * 0.035f + 9f));
            lodgeAmt = Mathf.Max(lodgeAmt, lp * 0.3f);
            float g = MapBuilder.Smooth(0.35f, 0.78f, Mathf.PerlinNoise(x * 0.022f + 31f, z * 0.022f + 13f));
            float tn = type == 2 ? (float)rng.NextDouble() : Mathf.Clamp01(g * 0.3f + (cr.kind == 4 ? 0.45f : 0f) + ((float)rng.NextDouble() - 0.5f) * 0.06f);
            if (type == 2) lodgeAmt = 0f;
            tint = (byte)(tn * 255f); lodge = (byte)(Mathf.Clamp01(lodgeAmt) * 255f);
            return true;
        }
    }
}
