#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.IO;
using Unity.Profiling;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace YellowFront.Core
{
    /// <summary>
    /// Dev-build benchmark: run the player with `-perfprobe` and it warms up, then averages frame time and render counters over a
    /// few seconds while the camera pans slowly and zooms, writes perf.txt next to the build and quits.
    /// </summary>
    public sealed class PerfProbe : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            foreach (var a in System.Environment.GetCommandLineArgs())
                if (a == "-perfprobe") { new GameObject("PerfProbe").AddComponent<PerfProbe>(); return; }
        }

        ProfilerRecorder draw, batches, setpass, tris;
        float t0, sumDt, worst, sumCpu, sumGpu, sumRender; int frames, tframes;
        readonly FrameTiming[] ft = new FrameTiming[1];

        System.Collections.IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);
            draw = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            setpass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            foreach (var a in System.Environment.GetCommandLineArgs()) if (a.StartsWith("-pp:scene=")) UnityEngine.SceneManagement.SceneManager.LoadScene(a.Substring(10));
            t0 = Time.realtimeSinceStartup;
            yield return new WaitForSecondsRealtime(5f);   // let the map load before touching its objects
            var args = System.Environment.GetCommandLineArgs();
            var asset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (args.Contains("-pp:noshadow")) asset.shadowDistance = 0.1f;
            if (args.Contains("-pp:nomsaa")) asset.msaaSampleCount = 1;
            if (args.Contains("-pp:cascade2")) asset.shadowCascadeCount = 2;
            if (args.Contains("-pp:shadow2048")) asset.mainLightShadowmapResolution = 2048;
            if (args.Contains("-pp:nowheat")) foreach (var w in FindObjectsByType<WheatField>(FindObjectsInactive.Include)) w.enabled = false;
            if (args.Contains("-pp:nograss") && Terrain.activeTerrain != null) Terrain.activeTerrain.detailObjectDensity = 0f;
            if (args.Contains("-pp:nopost")) foreach (var v in FindObjectsByType<Volume>(FindObjectsInactive.Include)) v.enabled = false;
            if (args.Contains("-pp:nodecals")) foreach (var d in FindObjectsByType<DecalProjector>(FindObjectsInactive.Include)) d.enabled = false;
            if (args.Contains("-pp:noterrain") && Terrain.activeTerrain != null) Terrain.activeTerrain.drawHeightmap = false;
            if (args.Contains("-pp:basemap") && Terrain.activeTerrain != null) Terrain.activeTerrain.basemapDistance = 90f;
            if (args.Contains("-pp:nomeshes")) foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude)) r.enabled = false;
            if (args.Contains("-pp:nossao"))
            {
                var list = typeof(UniversalRenderPipelineAsset).GetField("m_RendererDataList", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(asset) as ScriptableRendererData[];
                foreach (var f in list[0].rendererFeatures) if (f != null && f.GetType().Name.Contains("ScreenSpaceAmbientOcclusion")) f.SetActive(false);
            }
        }

        void Update()
        {
            float t = Time.realtimeSinceStartup - t0;
            var rig = FindAnyObjectByType<RTSCamera>();
            if (rig != null && t > 8f)
            {
                float k = (t - 8f) / 20f;
                rig.transform.position += new Vector3(Mathf.Cos(k * 6f), 0f, Mathf.Sin(k * 6f)) * (8f * Time.unscaledDeltaTime);
            }
            if (t < 10f) return;                 // warm-up (loading, first-use shader compiles)
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, ft) > 0) { sumCpu += (float)ft[0].cpuFrameTime; sumGpu += (float)ft[0].gpuFrameTime; sumRender += (float)ft[0].cpuRenderThreadFrameTime; tframes++; }
            sumDt += Time.unscaledDeltaTime; frames++; worst = Mathf.Max(worst, Time.unscaledDeltaTime);
            if (t < 22f) return;
            var sb = $"[{string.Join(' ', System.Environment.GetCommandLineArgs().Where(a => a.StartsWith("-pp:")))}] res={Screen.width}x{Screen.height} quality={QualitySettings.names[QualitySettings.GetQualityLevel()]} frames={frames} avgFps={frames / sumDt:F1} avgMs={1000f * sumDt / frames:F2} worstMs={worst * 1000f:F1}" +
                     $" cpuMs={sumCpu / Mathf.Max(1, tframes):F2} gpuMs={sumGpu / Mathf.Max(1, tframes):F2} renderThreadMs={sumRender / Mathf.Max(1, tframes):F2} drawCalls={draw.LastValue} batches={batches.LastValue} setPass={setpass.LastValue} tris={tris.LastValue} gpu={SystemInfo.graphicsDeviceName}\n";
            File.AppendAllText(Path.Combine(Application.dataPath, "..", "..", "perf.txt"), sb);
            Application.Quit();
        }
    }
}
#endif
