using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace YellowFront.Core
{
    /// <summary>
    /// Graphics presets (High / Medium / Low quality levels, each with its own URP asset) plus the things a URP asset cannot say per level:
    /// camera anti-aliasing (SMAA on High, FXAA below), terrain detail density and the render scale.
    /// Choose with F7 (Keybindings), PlayerPrefs "YF.Quality" / "YF.RenderScale", or the command line: -quality High|Medium|Low  -renderscale 0.8
    /// Render scale defaults to 0.85 of the preset's own value on high-DPI screens.
    /// </summary>
    public sealed class GraphicsApplier : MonoBehaviour
    {
        public static readonly string[] Levels = { "High", "Medium", "Low" };
        static readonly float[] DetailDensity = { 1f, 0.7f, 0.35f };
        static readonly float[] WheatDensity = { 1f, 0.65f, 0.4f };
        public static readonly string[] CropDensityNames = { "By preset", "Sparse", "Medium", "Dense", "Full" };
        static readonly float[] CropDensityValues = { -1f, 0.35f, 0.6f, 0.82f, 1f };
        /// <summary>0 follows the quality preset, 1-4 pick a fixed crop density (PlayerPrefs "YF.CropDensity").</summary>
        public static int CropDensityChoice
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("YF.CropDensity", 0), 0, CropDensityValues.Length - 1);
            set { PlayerPrefs.SetInt("YF.CropDensity", value); instance?.Apply(true); }
        }
        static GraphicsApplier instance;
        float assetScaleAtStart = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("GraphicsApplier") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            instance = go.AddComponent<GraphicsApplier>();
        }

        void Awake()
        {
            SceneManager.sceneLoaded += (_, __) => Apply();
            Apply();
        }

        void OnApplicationQuit()
        {
            // in the Editor the URP asset is a project file: put its render scale back so Play does not dirty it
            if (Application.isEditor && assetScaleAtStart > 0f && QualitySettings.renderPipeline is UniversalRenderPipelineAsset a) a.renderScale = assetScaleAtStart;
        }

        void Update()
        {
            if (Keybindings.Pressed(Cmd.CycleQuality))
            {
                SetLevel((CurrentLevel + 1) % Levels.Length);
                Debug.Log($"Graphics: {Levels[CurrentLevel]}, render scale {RenderScale:F2}");
            }
        }

        public static int CurrentLevel
        {
            get
            {
                int i = System.Array.IndexOf(Levels, QualitySettings.names[QualitySettings.GetQualityLevel()]);
                return i < 0 ? 0 : i;
            }
        }

        public static float RenderScale => QualitySettings.renderPipeline is UniversalRenderPipelineAsset a ? a.renderScale : 1f;

        public static void SetLevel(int i)
        {
            PlayerPrefs.SetString("YF.Quality", Levels[i]);
            PlayerPrefs.DeleteKey("YF.RenderScale");
            instance?.Apply(true);
        }

        static string Arg(string name)
        {
            var a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, name);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
        }

        void Apply(bool changed = false)
        {
            string wanted = Arg("-quality") ?? PlayerPrefs.GetString("YF.Quality", "High");
            int level = System.Array.FindIndex(QualitySettings.names, n => n == wanted);
            if (level >= 0 && level != QualitySettings.GetQualityLevel()) QualitySettings.SetQualityLevel(level, true);
            int idx = System.Array.IndexOf(Levels, QualitySettings.names[QualitySettings.GetQualityLevel()]);
            if (idx < 0) idx = 0;

            if (QualitySettings.renderPipeline is UniversalRenderPipelineAsset asset)
            {
                if (assetScaleAtStart < 0f) assetScaleAtStart = asset.renderScale;
                // the asset's value is the preset's own scale; high-DPI screens render a little under native so the same preset costs less
                float baseScale = presetScale(idx);
                float scale = baseScale * (Screen.dpi >= 144f ? 0.85f : 1f);
                if (float.TryParse(Arg("-renderscale"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var cli)) scale = cli;
                else if (PlayerPrefs.HasKey("YF.RenderScale")) scale = PlayerPrefs.GetFloat("YF.RenderScale");
                asset.renderScale = Mathf.Clamp(scale, 0.5f, 1.5f);
            }

            foreach (var cam in Camera.allCameras)
            {
                var data = cam.GetUniversalAdditionalCameraData();
                data.antialiasing = idx == 0 ? AntialiasingMode.SubpixelMorphologicalAntiAliasing : AntialiasingMode.FastApproximateAntialiasing;
                data.antialiasingQuality = AntialiasingQuality.High;
            }
            foreach (var t in Terrain.activeTerrains) t.detailObjectDensity = DetailDensity[idx];
            WheatField.Density = CropDensityChoice == 0 ? WheatDensity[idx] : CropDensityValues[CropDensityChoice];
        }

        // the preset's own render scale is baked into its asset at build time (QualityPresets); read it from the level name so that
        // switching presets at runtime does not compound the high-DPI factor
        static float presetScale(int idx) => idx == 0 ? 1f : idx == 1 ? 0.9f : 0.75f;
    }
}
