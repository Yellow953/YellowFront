using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace YellowFront.EditorTools
{
    /// <summary>Tunes field colours against on-screen targets: measures, scales the terrain layer remaps and instanced crop colours, repeats. Prints the final numbers to copy into the builders.</summary>
    public static class ColorCalibrate
    {
        static Color Hex(string h) => new Color(int.Parse(h.Substring(1, 2), NumberStyles.HexNumber) / 255f, int.Parse(h.Substring(3, 2), NumberStyles.HexNumber) / 255f, int.Parse(h.Substring(5, 2), NumberStyles.HexNumber) / 255f);

        static Color Avg(string res, string prefix)
        {
            Color s = Color.black; int n = 0;
            foreach (var t in res.Split(' ')) if (t.StartsWith(prefix)) { }
            var parts = res.Split(' ');
            for (int i = 0; i + 1 < parts.Length; i += 2) if (parts[i].StartsWith(prefix)) { s += Hex(parts[i + 1]); n++; }
            return s / n;
        }

        static void ScaleLayer(string name, Color f)
        {
            var l = AssetDatabase.LoadAssetAtPath<TerrainLayer>($"Assets/_Project/Terrain/{name}.terrainlayer");
            var m = l.diffuseRemapMax; l.diffuseRemapMax = new Vector4(Mathf.Clamp(m.x * f.r, 0.02f, 3f), Mathf.Clamp(m.y * f.g, 0.02f, 3f), Mathf.Clamp(m.z * f.b, 0.02f, 3f), 1f);
            EditorUtility.SetDirty(l);
        }

        static void ScaleMat(string name, Color f, params string[] props)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Project/Models/Foliage/{name}Instanced.mat");
            foreach (var p in props) { var c = m.GetColor(p); m.SetColor(p, new Color(c.r * f.r, c.g * f.g, c.b * f.b, 1f)); }
            EditorUtility.SetDirty(m);
        }

        static Color Factor(Color target, Color got, float k) => new Color(Mathf.Pow(target.r / Mathf.Max(0.02f, got.r), k), Mathf.Pow(target.g / Mathf.Max(0.02f, got.g), k), Mathf.Pow(target.b / Mathf.Max(0.02f, got.b), k), 1f);

        public static void Boost(string mat, float k) { var m = AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Project/Models/Foliage/{mat}Instanced.mat"); foreach (var p in new[] { "_ColorRipe", "_ColorGreen", "_ColorPale", "_EarTint", "_RootColor" }) { var c = m.GetColor(p); m.SetColor(p, new Color(c.r * k, c.g * k, c.b * k, 1f)); } EditorUtility.SetDirty(m); AssetDatabase.SaveAssets(); }

        public static string Run(int iterations, string only = "wheat,steppe,meadow,road", bool lockMat = false)
        {
            const string P = "wheatA:40:-45;wheatB:108:72;wheatC:0:142;steppeD:-46:112;lawn:-84:28;fallow:150:-135;steppeB:42:45;steppeC:0:-142;meadowA:-98:30;meadowB:58:-108;road:30:-3";
            Color tw = Hex("#C8A85E"), ts = Hex("#5F7E3E"), tf = Hex("#85774A"), tl = Hex("#6A8546"), tm = Hex("#6E8A48"), tr = Hex("#6B5541");
            string res = "";
            for (int it = 0; it < iterations; it++)
            {
                EditorUtility.SetDirty(Object.FindFirstObjectByType<Terrain>());
                res = ArtShots.Measure(P);
                Color w = Avg(res, "wheat"), s = Avg(res, "steppe"), m = Avg(res, "meadow"), r = Avg(res, "road"), fa = Avg(res, "fallow"), la = Avg(res, "lawn");
                Debug.Log($"calibrate {it}: {res}");
                if (it == iterations - 1) break;
                var fw = Factor(tw, w, 1.8f); var fs = Factor(ts, s, 1.8f); var fm = Factor(tm, m, 1.8f); var fr = Factor(tr, r, 1.8f); var ff = Factor(tf, fa, 1.8f); var fl = Factor(tl, la, 1.8f);
                float Lum(Color c) => (c.r + c.g + c.b) / 3f;
                if (only.Contains("wheat")) { foreach (var n in new[] { "Wheat", "WheatLight", "WheatRich", "WheatGreen", "WheatLodged" }) ScaleLayer(n, fw); ScaleMat("Wheat", fw, "_ColorRipe", "_ColorGreen", "_ColorPale", "_EarTint", "_RootColor"); }
                if (only.Contains("steppe")) { ScaleLayer("Steppe", fs); var l = Lum(fs); if (!lockMat) ScaleMat("Steppe", new Color(l, l, l), "_ColorRipe", "_ColorGreen", "_ColorPale", "_EarTint", "_RootColor"); }
                if (only.Contains("meadow") && !only.Contains("meadowmat")) { ScaleLayer("LPGrass", fm); if (!lockMat) ScaleMat("Meadow", fm, "_ColorRipe", "_ColorGreen", "_ColorPale", "_RootColor"); }
                if (only.Contains("road")) ScaleLayer("RoadGravel", fr);
                if (only.Contains("lawn")) ScaleLayer("LPGrass", fl);
                if (only.Contains("meadowmat")) { var l2 = Lum(fm); ScaleMat("Meadow", new Color(l2, l2, l2), "_ColorRipe", "_ColorGreen", "_ColorPale", "_RootColor"); }
                if (only.Contains("fallow")) ScaleLayer("Stubble", ff);
                AssetDatabase.SaveAssets();
                var t = Object.FindFirstObjectByType<Terrain>(); if (t != null) { t.Flush(); }
            }
            string o = res + "\n";
            foreach (var n in new[] { "Wheat", "WheatLight", "WheatRich", "WheatGreen", "WheatLodged", "Steppe", "LPGrass", "RoadGravel", "Stubble" })
            { var v = AssetDatabase.LoadAssetAtPath<TerrainLayer>($"Assets/_Project/Terrain/{n}.terrainlayer").diffuseRemapMax; o += $"{n} ({v.x:F3},{v.y:F3},{v.z:F3}) "; }
            foreach (var n in new[] { "Wheat", "Steppe", "Meadow" })
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Project/Models/Foliage/{n}Instanced.mat"); o += $"\n{n}:";
                foreach (var p in new[] { "_ColorRipe", "_ColorGreen", "_ColorPale", "_EarTint", "_RootColor" }) { var c = m.GetColor(p); o += $" {p} ({c.r:F3},{c.g:F3},{c.b:F3})"; }
            }
            return o;
        }
    }
}
