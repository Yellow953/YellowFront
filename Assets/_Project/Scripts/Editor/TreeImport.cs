using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace YellowFront.EditorTools
{
    /// <summary>
    /// Turns the Blender tree FBXs (Tools/Blender/trees.py export) into game prefabs: bent normals kept, materials on the shared weathering shader
    /// (vertex-colour wind and AO, alpha-cut leaves, snow from the map's snow amount), an LODGroup with cross-fade and a billboard at distance.
    /// Prefabs land in Models/Foliage so MapBuilder.Model("Oak") finds them.
    /// </summary>
    public static class TreeImport
    {
        const string Dir = "Assets/_Project/Models/Trees";
        const string TexDir = Dir + "/Textures";
        const string MatDir = Dir + "/Materials";
        const string Out = "Assets/_Project/Models/Foliage";

        // screen-relative height of the tree at which each LOD ends. LOD1 is what the default camera mostly shows.
        static readonly float[] Lods = { 0.30f, 0.10f, 0.035f, 0.012f };

        static readonly Dictionary<string, string> LeafStyle = new()
        {
            ["Oak"] = "oak", ["Ash"] = "ash", ["Willow"] = "willow", ["Poplar"] = "poplar", ["Apple"] = "apple", ["Birch"] = "birch",
            ["Linden"] = "linden", ["Spruce"] = "spruce", ["Pine"] = "pine",
        };

        public static void Build()
        {
            Directory.CreateDirectory(Out); Directory.CreateDirectory(MatDir);
            AssetDatabase.Refresh();
            foreach (var tex in Directory.GetFiles(TexDir, "*.png")) PrepareTexture(tex.Replace('\\', '/'));
            AssetDatabase.Refresh();
            int made = 0;
            foreach (var fbx in Directory.GetFiles(Dir, "*.fbx").Select(f => f.Replace('\\', '/')))
            {
                string name = Path.GetFileNameWithoutExtension(fbx);
                var imp = (ModelImporter)AssetImporter.GetAtPath(fbx);
                imp.importNormals = ModelImporterNormals.Import;
                imp.importTangents = ModelImporterTangents.None;
                imp.materialImportMode = ModelImporterMaterialImportMode.None;
                imp.importCameras = false; imp.importLights = false; imp.importBlendShapes = false;
                imp.meshCompression = ModelImporterMeshCompression.Off;
                imp.isReadable = false;
                imp.SaveAndReimport();
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
                if (model == null) continue;
                if (Make(name, model)) made++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"TreeImport: {made} tree prefabs in {Out}");
        }

        static void PrepareTexture(string path)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            if (ti == null) return;
            bool leaf = Path.GetFileName(path).StartsWith("leaf_") || Path.GetFileName(path).StartsWith("bb_");
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = true;
            ti.alphaIsTransparency = leaf;
            ti.mipmapEnabled = true;
            ti.mipMapsPreserveCoverage = leaf;
            ti.alphaTestReferenceValue = 0.5f;
            ti.wrapMode = leaf ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            ti.filterMode = FilterMode.Trilinear;
            ti.anisoLevel = 4;
            ti.maxTextureSize = 1024;
            ti.SaveAndReimport();
        }

        static Texture2D Tex(string file) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/{file}");

        static Material Mat(string name, Texture2D tex, bool leaf, bool billboard, float height, string species)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("YellowFront/Weathered")); AssetDatabase.CreateAsset(m, path); }
            m.shader = Shader.Find("YellowFront/Weathered");
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", leaf || billboard ? new Color(0.84f, 0.87f, 0.80f) : Color.white);
            m.SetFloat("_Smoothness", 0.04f);
            m.SetFloat("_VertexWind", 1f);
            m.SetFloat("_WindHeight", height);
            bool conifer = species is "Spruce" or "Pine";
            m.SetFloat("_WindStrength", leaf || billboard ? (conifer ? 0.07f : 0.13f) : (conifer ? 0.07f : 0.12f));
            m.SetFloat("_WindSpeed", 1.2f);
            m.SetFloat("_Flutter", leaf && !conifer ? 0.045f : leaf ? 0.02f : 0f);
            m.SetFloat("_GrimeStrength", leaf || billboard ? 0f : 0.25f);
            m.SetFloat("_GrimeHeight", 1.2f);
            m.SetFloat("_DetailStrength", leaf ? 0.10f : 0.2f);
            m.SetFloat("_Desaturate", 0.04f);
            m.SetFloat("_VarHue", leaf ? 0.025f : 0.01f);
            m.SetFloat("_VarValue", leaf ? 0.16f : 0.1f);
            m.SetFloat("_Translucency", leaf || billboard ? 0.3f : 0f);
            m.SetColor("_TranslucencyColor", conifer ? new Color(0.25f, 0.4f, 0.3f) : new Color(0.55f, 0.65f, 0.2f));
            m.SetFloat("_SnowAffect", 1f);
            if (leaf || billboard)
            {
                m.SetFloat("_AlphaClip", 1f); m.EnableKeyword("_ALPHATEST_ON");
                m.SetFloat("_Cutoff", 0.5f); m.SetFloat("_Cull", 0f);
            }
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static bool Make(string name, GameObject model)
        {
            string species = name.Replace("Bare", "");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            instance.name = name;
            var renderers = instance.GetComponentsInChildren<MeshRenderer>(true).OrderBy(r => r.name).ToArray();
            var lodRenderers = new List<Renderer>[4];
            for (int i = 0; i < 4; i++) lodRenderers[i] = new List<Renderer>();
            // height of the tallest mesh, for the wind ramp
            float height = renderers.Length > 0 ? renderers.Max(r => r.bounds.size.y) : 8f;
            var bark = Mat($"Bark_{species}", Tex($"bark_{species}.png"), false, false, height, species);
            Material leaf = LeafStyle.TryGetValue(species, out var style) && !name.EndsWith("Bare") ? Mat($"Leaf_{species}", Tex($"leaf_{style}.png"), true, false, height, species) : null;
            var bbTex = Tex($"bb_{name.Replace("Bare", "")}{(name.EndsWith("Bare") ? "_bare" : "")}.png");
            var bb = bbTex != null ? Mat($"Billboard_{name}", bbTex, false, true, height, species) : null;
            foreach (var r in renderers)
            {
                int lod = r.name.EndsWith("_LOD0") ? 0 : r.name.EndsWith("_LOD1") ? 1 : r.name.EndsWith("_LOD2") ? 2 : r.name.EndsWith("_LOD3") ? 3 : -1;
                if (lod < 0) continue;
                if (lod == 3)
                {
                    r.sharedMaterials = new[] { bb };
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // distant trees do not cast
                    r.receiveShadows = false;
                }
                else
                {
                    var slots = r.sharedMaterials.Length;
                    var mats = new Material[slots];
                    mats[0] = bark;
                    if (slots > 1) mats[1] = leaf != null ? leaf : bark;
                    r.sharedMaterials = mats;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                }
                lodRenderers[lod].Add(r);
            }
            var group = instance.GetComponent<LODGroup>() ?? instance.AddComponent<LODGroup>();
            int count = lodRenderers[3].Count > 0 ? 4 : lodRenderers[1].Count > 0 ? 3 : 1;
            // thresholds are fractions of screen height for an 11 m tree; smaller trees switch later so their LOD1 still shows at the default zoom
            float extent = renderers.Where(r => r.name.EndsWith("_LOD0")).Select(r => Mathf.Max(r.bounds.size.x, r.bounds.size.y, r.bounds.size.z)).DefaultIfEmpty(11f).Max();
            float k = Mathf.Clamp(extent / 11f, 0.3f, 1.2f);
            var lods = new LOD[count];
            for (int i = 0; i < count; i++)
                lods[i] = new LOD(Lods[i] * k, lodRenderers[i].ToArray()) { fadeTransitionWidth = 0.35f };
            group.SetLODs(lods);
            group.fadeMode = LODFadeMode.CrossFade;
            group.animateCrossFading = true;
            group.RecalculateBounds();
            PrefabUtility.SaveAsPrefabAsset(instance, $"{Out}/{name}.prefab");
            Object.DestroyImmediate(instance);
            return true;
        }
    }
}
