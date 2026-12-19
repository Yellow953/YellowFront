using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace YellowFront.EditorTools
{
    /// <summary>
    /// Builds the three graphics presets: a URP asset and renderer per level, registered as the quality levels High / Medium / Low.
    ///   High   - SMAA, half-res SSAO, 2 cascades, soft shadows, 2048 shadow map     (target 45-50 fps on an M2 at 1080p)
    ///   Medium - FXAA, no SSAO, 2 cascades, 1024 shadow map, render scale 0.9       (target 60)
    ///   Low    - FXAA, no SSAO, 1 cascade, short shadows, render scale 0.75, little grass
    /// MSAA is off everywhere: edges are done by the camera's SMAA / FXAA (GraphicsApplier sets that per camera).
    /// </summary>
    public static class QualityPresets
    {
        const string Dir = "Assets/Settings";
        static readonly string[] Names = { "High", "Medium", "Low" };

        public static void Build()
        {
            var assets = new UniversalRenderPipelineAsset[3];
            for (int i = 0; i < 3; i++)
            {
                string rp = $"{Dir}/{Names[i]}_RPAsset.asset", rd = $"{Dir}/{Names[i]}_Renderer.asset";
                if (AssetDatabase.LoadAssetAtPath<Object>(rp) == null) AssetDatabase.CopyAsset($"{Dir}/PC_RPAsset.asset", rp);
                if (AssetDatabase.LoadAssetAtPath<Object>(rd) == null) AssetDatabase.CopyAsset($"{Dir}/PC_Renderer.asset", rd);
                AssetDatabase.ImportAsset(rp); AssetDatabase.ImportAsset(rd);
                var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(rp);
                var renderer = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(rd);
                var so = new SerializedObject(asset);
                var list = so.FindProperty("m_RendererDataList");
                list.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
                so.FindProperty("m_MSAA").intValue = 1;
                so.FindProperty("m_RenderScale").floatValue = i == 0 ? 1f : i == 1 ? 0.9f : 0.75f;
                so.FindProperty("m_MainLightShadowmapResolution").intValue = i == 0 ? 2048 : 1024;
                so.FindProperty("m_ShadowCascadeCount").intValue = i == 2 ? 1 : 2;
                so.FindProperty("m_ShadowDistance").floatValue = i == 0 ? 125f : i == 1 ? 95f : 60f;   // the default camera sees ~110 m of ground
                so.FindProperty("m_Cascade2Split").floatValue = 0.3f;
                so.FindProperty("m_SoftShadowsSupported").boolValue = i == 0;
                so.ApplyModifiedProperties();

                // SSAO: half resolution on High, off below
                var rso = new SerializedObject(renderer);
                var features = rso.FindProperty("m_RendererFeatures");
                for (int f = 0; f < features.arraySize; f++)
                {
                    var feat = features.GetArrayElementAtIndex(f).objectReferenceValue as ScriptableRendererFeature;
                    if (feat == null || !feat.GetType().Name.Contains("ScreenSpaceAmbientOcclusion")) continue;
                    var fso = new SerializedObject(feat);
                    var down = fso.FindProperty("m_Settings.Downsample");
                    if (down != null) down.boolValue = true;
                    fso.ApplyModifiedProperties();
                    feat.SetActive(i == 0);
                    EditorUtility.SetDirty(feat);
                }
                EditorUtility.SetDirty(renderer); EditorUtility.SetDirty(asset);
                assets[i] = asset;
            }
            AssetDatabase.SaveAssets();

            // quality levels: keep Mobile, turn PC into High and add Medium and Low
            var qs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            var levels = qs.FindProperty("m_QualitySettings");
            int pc = Enumerable.Range(0, levels.arraySize).First(k => levels.GetArrayElementAtIndex(k).FindPropertyRelative("name").stringValue is "PC" or "High");
            while (levels.arraySize > 1 && levels.GetArrayElementAtIndex(levels.arraySize - 1).FindPropertyRelative("name").stringValue is "Medium" or "Low") levels.DeleteArrayElementAtIndex(levels.arraySize - 1);
            levels.GetArrayElementAtIndex(pc).FindPropertyRelative("name").stringValue = "High";
            for (int i = 1; i < 3; i++)
            {
                levels.InsertArrayElementAtIndex(levels.arraySize - 1);
                levels.GetArrayElementAtIndex(levels.arraySize - 1).FindPropertyRelative("name").stringValue = Names[i];
            }
            int n = levels.arraySize;
            for (int k = 0; k < n; k++)
            {
                var lvl = levels.GetArrayElementAtIndex(k);
                int which = System.Array.IndexOf(Names, lvl.FindPropertyRelative("name").stringValue);
                if (which < 0) continue;
                lvl.FindPropertyRelative("customRenderPipeline").objectReferenceValue = assets[which];
                lvl.FindPropertyRelative("vSyncCount").intValue = 0;
                lvl.FindPropertyRelative("shadowDistance").floatValue = which == 0 ? 125f : which == 1 ? 95f : 60f;
            }
            qs.ApplyModifiedProperties();
            QualitySettings.SetQualityLevel(System.Array.IndexOf(QualitySettings.names, "High"), true);
            AssetDatabase.SaveAssets();
            Debug.Log("Quality levels: " + string.Join(", ", QualitySettings.names));
        }
    }
}
