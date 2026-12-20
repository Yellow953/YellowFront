using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace YellowFront.EditorTools
{
    /// <summary>
    /// Building kit (Tools/Blender/yf_kit.py): imports the trim sheets / tiling textures with the right settings, creates the shared
    /// YellowFront/Weathered materials, and swaps every kit FBX's placeholder materials (named YF_*, TeamColor) for them on import.
    /// Run YellowFront > Building Kit > Setup after regenerating textures or models.
    /// </summary>
    public class BuildingKitImport : AssetPostprocessor
    {
        public const string MatDir = "Assets/_Project/Materials/Buildings";
        const string TexDir = "Assets/_Project/Textures/Buildings";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(TexDir)) return;
            var t = (TextureImporter)assetImporter;
            string n = Path.GetFileNameWithoutExtension(assetPath);
            t.mipmapEnabled = true;
            t.anisoLevel = 4;
            t.wrapMode = n.StartsWith("Bld_Decals") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            t.maxTextureSize = 2048;
            if (n.EndsWith("_N")) t.textureType = TextureImporterType.NormalMap;
            else if (n.EndsWith("_M")) { t.textureType = TextureImporterType.Default; t.sRGBTexture = false; t.alphaSource = TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = false; }
            else { t.textureType = TextureImporterType.Default; t.sRGBTexture = true; t.alphaIsTransparency = n.StartsWith("Bld_Decals"); }
            t.textureCompression = TextureImporterCompression.CompressedHQ;
        }

        void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.StartsWith("Assets/_Project/Models/Buildings/")) return;
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            bool kit = false;
            foreach (var r in renderers) foreach (var m in r.sharedMaterials) if (m != null && m.name.StartsWith("YF_")) kit = true;
            if (!kit) return;
            // Berlin tenements: three LODs from the FBX (Name_LOD0/1/2); screen-height cut-offs tuned for the RTS camera
            var lg = root.GetComponent<LODGroup>();
            if (lg != null && lg.lodCount == 3 && (root.name.StartsWith("Berlin") || root.name.StartsWith("Moscow")))
            {
                var lods = lg.GetLODs();
                lods[0].screenRelativeTransitionHeight = 0.22f; lods[1].screenRelativeTransitionHeight = 0.09f; lods[2].screenRelativeTransitionHeight = 0.025f;
                lg.SetLODs(lods);
            }
            foreach (var r in renderers)
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string n = mats[i].name;
                    if (r.name == "Antenna" && n == "YF_MilTrim") n = "YF_MilTrim_Wind";
                    if (r.name == "Flag" && n == "TeamColor") n = "TeamColorFlag";
                    var mat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/{n}.mat");
                    if (mat != null) mats[i] = mat;
                }
                r.sharedMaterials = mats;
            }
        }
    }

    public static class BuildingKit
    {
        static readonly string TexDir = "Assets/_Project/Textures/Buildings";
        static Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/{n}.png");

        static Material Make(string name, string albedo, string normal = null, string mask = null, bool clip = false, System.Action<Material> tweak = null)
        {
            Directory.CreateDirectory(BuildingKitImport.MatDir);
            string path = $"{BuildingKitImport.MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("YellowFront/Weathered")); AssetDatabase.CreateAsset(m, path); }
            m.shader = Shader.Find("YellowFront/Weathered");
            if (albedo != null) m.SetTexture("_BaseMap", Tex(albedo));
            m.SetColor("_BaseColor", Color.white);
            if (normal != null) { m.SetTexture("_BumpMap", Tex(normal)); m.EnableKeyword("_NORMALMAP"); }
            if (mask != null) { m.SetTexture("_MaskMap", Tex(mask)); m.EnableKeyword("_MASKMAP"); }
            m.SetFloat("_VertexAO", 1f);
            m.SetFloat("_Smoothness", 0.12f);
            m.SetFloat("_MaskSmooth", 0.5f);
            m.SetFloat("_DetailStrength", 0.1f);      // the textures carry their own detail
            m.SetFloat("_GrimeStrength", 0.3f);
            m.SetFloat("_VarValue", 0.06f);
            m.SetFloat("_Desaturate", 0.06f);
            m.SetFloat("_SnowAffect", 1f);
            if (clip) { m.SetFloat("_AlphaClip", 1f); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cull", 0f); m.SetFloat("_Cutoff", 0.5f); m.SetFloat("_GrimeStrength", 0f); }
            tweak?.Invoke(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        [MenuItem("YellowFront/Building Kit/Setup")]
        public static void Setup()
        {
            AssetDatabase.Refresh();
            Make("YF_RuralTrim", "Rural_Trim_A", "Rural_Trim_N", "Rural_Trim_M");
            Make("YF_MilTrim", "Military_Trim_A", "Military_Trim_N", "Military_Trim_M");
            Make("YF_MilTrim_Wind", "Military_Trim_A", "Military_Trim_N", "Military_Trim_M", false, m =>
            { m.SetFloat("_WindStrength", 0.1f); m.SetFloat("_WindSpeed", 1.2f); m.SetFloat("_WindHeight", 9.5f); });
            foreach (var t in new[] { "Plaster", "Thatch", "Earth", "Canvas", "Planks", "Corrugated", "Shingle" })
                Make("YF_" + t, $"Tile_{t}_A", $"Tile_{t}_N", t == "Corrugated" ? null : null);
            Make("YF_Decals", "Bld_Decals", null, null, true);
            // Berlin (urban trim sheet + tiling stucco / brick / roofs / paving)
            Make("YF_UrbanTrim", "Urban_Trim_A", "Urban_Trim_N", "Urban_Trim_M");
            foreach (var t in new[] { ("StuccoGrey", "Stucco_grey"), ("StuccoBeige", "Stucco_beige"), ("StuccoOchre", "Stucco_ochre"), ("StuccoSoot", "Stucco_soot"), ("Brick", "Brick"),
                                      ("Slate", "Slate"), ("ClayRoof", "Clayroof"), ("Cobble", "Cobble"), ("Sidewalk", "Sidewalk"), ("Asphalt", "Asphalt") })
                Make("YF_" + t.Item1, $"Tile_{t.Item2}_A", $"Tile_{t.Item2}_N");
            var team = new Color(0.3f, 0.32f, 0.34f);
            Make("TeamColor", null, null, null, false, m => { m.SetColor("_BaseColor", team); m.SetFloat("_VertexAO", 1f); });
            Make("TeamColorFlag", null, null, null, false, m =>
            { m.SetColor("_BaseColor", team); m.SetFloat("_VertexWind", 1f); m.SetFloat("_WindStrength", 0.35f); m.SetFloat("_Flutter", 0.12f); m.SetFloat("_WindSpeed", 2.2f); m.SetFloat("_Cull", 2f); m.SetFloat("_VertexAO", 0f); m.SetFloat("_Smoothness", 0.25f); m.SetFloat("_Translucency", 0.9f); m.SetColor("_TranslucencyColor", new Color(0.55f, 0.6f, 0.66f)); });
            AssetDatabase.SaveAssets();
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/_Project/Models/Buildings" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                string n = Path.GetFileNameWithoutExtension(p);
                if (n.StartsWith("KurskHut") || n.EndsWith("Field") || n.StartsWith("Kit_") || n.StartsWith("Berlin") || System.Text.RegularExpressions.Regex.IsMatch(n, "^Moscow(Izba|Brick|Factory|Church|Banya|Well|Woodpile|LogFence|LogBunker|SnowTrench|BarbedWire|HedgehogM)")) AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);
            }
            Debug.Log("[BuildingKit] materials ready, kit models reimported");
        }
    }
}
