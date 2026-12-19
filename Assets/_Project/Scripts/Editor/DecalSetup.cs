using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace YellowFront.EditorTools
{
    /// <summary>Turns on URP's decal renderer feature and builds the projector materials used by map decals and RuntimeDecals.</summary>
    public static class DecalSetup
    {
        static readonly string[] Runtime = { "Crater", "Blast", "Track" };

        public static Material Projector(string name, bool runtime = false)
        {
            string dir = runtime ? "Assets/_Project/Resources/Decals" : "Assets/_Project/Materials/Decals";
            System.IO.Directory.CreateDirectory(dir);
            string path = $"{dir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("Shader Graphs/Decal");
            if (shader == null) { Debug.LogError("Shader Graphs/Decal not found"); return null; }
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            string tex = $"Assets/_Project/Textures/Decals/{name}.png";
            var imp = (TextureImporter)AssetImporter.GetAtPath(tex);
            if (imp != null && (!imp.alphaIsTransparency || imp.wrapMode != TextureWrapMode.Clamp))
            { imp.alphaIsTransparency = true; imp.wrapMode = TextureWrapMode.Clamp; imp.SaveAndReimport(); }
            m.SetTexture("Base_Map", AssetDatabase.LoadAssetAtPath<Texture2D>(tex));
            EditorUtility.SetDirty(m);
            return m;
        }

        public static void Setup()
        {
            foreach (var n in Runtime) Projector(n, true);
            foreach (var guid in AssetDatabase.FindAssets("t:UniversalRendererData", new[] { "Assets/Settings" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.Contains("PC_Renderer")) continue;
                var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
                foreach (var f in data.rendererFeatures) if (f is DecalRendererFeature) return;
                var feature = ScriptableObject.CreateInstance<DecalRendererFeature>();
                feature.name = "Decals";
                AssetDatabase.AddObjectToAsset(feature, data);
                var so = new SerializedObject(data);
                var list = so.FindProperty("m_RendererFeatures");
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = feature;
                var map = so.FindProperty("m_RendererFeatureMap");
                map.arraySize++;
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long id);
                map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(data);
                AssetDatabase.SaveAssets();
                Debug.Log("DecalSetup: added DecalRendererFeature to PC_Renderer");
            }
        }
    }
}
