using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace YellowFront.EditorTools
{
    /// <summary>Team-coloured ghosts for units behind cover: two layers (TeamP1/TeamP2) and one RenderObjects feature per team on every quality renderer.</summary>
    public static class SilhouetteSetup
    {
        public const int LayerP1 = 10, LayerP2 = 11;

        [MenuItem("YellowFront/Art/Setup Team Silhouettes")]
        public static void Run()
        {
            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tm.FindProperty("layers");
            layers.GetArrayElementAtIndex(LayerP1).stringValue = "TeamP1";
            layers.GetArrayElementAtIndex(LayerP2).stringValue = "TeamP2";
            tm.ApplyModifiedProperties();

            var sh = Shader.Find("YellowFront/TeamSilhouette");
            var mats = new Material[2];
            var cols = new[] { new Color(0.28f, 0.58f, 1f, 0.55f), new Color(1f, 0.28f, 0.22f, 0.55f) };
            for (int i = 0; i < 2; i++)
            {
                string path = $"Assets/_Project/Materials/Fx/Silhouette_P{i + 1}.mat";
                System.IO.Directory.CreateDirectory("Assets/_Project/Materials/Fx");
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
                m.shader = sh; m.SetColor("_Color", cols[i]); EditorUtility.SetDirty(m); mats[i] = m;
            }

            foreach (var rp in new[] { "High", "Medium", "Low" })
            {
                string rpath = $"Assets/Settings/{rp}_Renderer.asset";
                var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rpath);
                if (data == null) { Debug.LogWarning("no " + rpath); continue; }
                for (int i = 0; i < 2; i++)
                {
                    string nm = $"TeamSilhouetteP{i + 1}";
                    var old = data.rendererFeatures.FirstOrDefault(f => f != null && f.name == nm);
                    if (old != null) { Object.DestroyImmediate(old, true); }
                }
                data.rendererFeatures.RemoveAll(f => f == null);
                for (int i = 0; i < 2; i++)
                {
                    var f = ScriptableObject.CreateInstance<RenderObjects>();
                    f.name = $"TeamSilhouetteP{i + 1}";
                    var s = f.settings;
                    s.passTag = f.name;
                    s.Event = UnityEngine.Rendering.Universal.RenderPassEvent.BeforeRenderingTransparents;
                    s.filterSettings.RenderQueueType = RenderQueueType.Opaque;
                    s.filterSettings.LayerMask = 1 << (i == 0 ? LayerP1 : LayerP2);
                    s.overrideMaterial = mats[i];
                    s.overrideMaterialPassIndex = 0;
                    AssetDatabase.AddObjectToAsset(f, data);
                    data.rendererFeatures.Add(f);
                }
                var so = new SerializedObject(data);
                var map = so.FindProperty("m_RendererFeatureMap");
                EditorUtility.SetDirty(data);
                data.SetDirty();
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Team silhouettes set up");
        }
    }
}
