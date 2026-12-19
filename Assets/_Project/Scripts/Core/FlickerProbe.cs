#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace YellowFront.Core
{
    /// <summary>
    /// Dev tool: captures the game view for N frames while the camera holds still / pans / zooms and reports temporal
    /// instability (second difference of per-tile luminance), so a suspect system can be switched off and compared.
    /// Usage (Play mode): FlickerProbe.Run("noSSAO", "pan"); results land in Screenshots/ArtPass/flicker.txt.
    /// </summary>
    public sealed class FlickerProbe : MonoBehaviour
    {
        public static bool Busy;
        const int W = 64, H = 36;

        public static void Run(string variant, string motion, int frames = 120)
        {
            if (Busy) return;
            Busy = true;
            new GameObject("FlickerProbe").AddComponent<FlickerProbe>().StartCoroutine(Go(variant, motion, frames));
        }

        static IEnumerator Go(string variant, string motion, int frames)
        {
            var undo = Apply(variant);
            var cam = Camera.main;
            var rig = cam.transform.parent;
            var rts = rig.GetComponent<RTSCamera>();
            var th = typeof(RTSCamera).GetField("targetHeight", BindingFlags.NonPublic | BindingFlags.Instance);
            Vector3 start = rig.position;
            yield return null; yield return null;
            var series = new float[frames, W * H];
            for (int f = 0; f < frames; f++)
            {
                if (motion == "pan") rig.position = start + new Vector3(0.12f * f, 0f, 0.08f * f);
                else if (motion == "zoom") th.SetValue(rts, Mathf.Lerp(30f, 100f, 0.5f + 0.5f * Mathf.Sin(f * 0.05f)));
                yield return new WaitForEndOfFrame();
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                var px = tex.GetPixels32();
                int tw = tex.width, thh = tex.height;
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        int sx = x * tw / W, sy = y * thh / H;
                        var c = px[sy * tw + sx];
                        series[f, y * W + x] = (0.299f * c.r + 0.587f * c.g + 0.114f * c.b) / 255f;
                    }
                Destroy(tex);
            }
            // second difference per tile
            double total = 0; int n = 0; float worst = 0; int worstTile = 0;
            var tileScore = new float[W * H];
            for (int t = 0; t < W * H; t++)
            {
                float acc = 0;
                for (int f = 1; f < frames - 1; f++) acc += Mathf.Abs(series[f + 1, t] - 2f * series[f, t] + series[f - 1, t]);
                tileScore[t] = acc / (frames - 2);
                total += tileScore[t]; n++;
                if (tileScore[t] > worst) { worst = tileScore[t]; worstTile = t; }
            }
            double gm = 0, gv = 0;
            var means = new float[frames];
            for (int f = 0; f < frames; f++) { float m = 0; for (int t = 0; t < W * H; t++) m += series[f, t]; means[f] = m / (W * H); gm += means[f]; }
            gm /= frames; for (int f = 0; f < frames; f++) gv += (means[f] - gm) * (means[f] - gm);
            // global brightness second difference: whole-frame blinking shows here even when each tile is small
            float g2 = 0; for (int f = 1; f < frames - 1; f++) g2 += Mathf.Abs(means[f + 1] - 2f * means[f] + means[f - 1]); g2 /= frames - 2;
            var sb = new StringBuilder();
            sb.AppendLine($"{variant,-12} {motion,-5} tileFlicker={total / n:F5} globalFlicker={g2:F5} worstTile=({worstTile % W},{worstTile / W}) {worst:F4} meanLum={gm:F3} std={Mathf.Sqrt((float)(gv / frames)):F4}");
            System.IO.File.AppendAllText(System.IO.Path.GetFullPath("Screenshots/ArtPass/flicker.txt"), sb.ToString());
            undo?.Invoke();
            rig.position = start;
            Busy = false;
        }

        static System.Action Apply(string variant)
        {
            var undo = new System.Action(() => { });
            switch (variant)
            {
                case "noDecals":
                    foreach (var d in FindObjectsByType<DecalProjector>(FindObjectsSortMode.None)) d.enabled = false;
                    undo = () => { foreach (var d in FindObjectsByType<DecalProjector>(FindObjectsSortMode.None)) d.enabled = true; };
                    break;
                case "noCookie":
                {
                    var sun = RenderSettings.sun ?? FindAnyObjectByType<Light>();
                    var c = sun.cookie; sun.cookie = null; undo = () => sun.cookie = c; break;
                }
                case "noShadows":
                {
                    var sun = RenderSettings.sun ?? FindAnyObjectByType<Light>();
                    var s = sun.shadows; sun.shadows = LightShadows.None; undo = () => sun.shadows = s; break;
                }
                case "noAddLights":
                {
                    var off = new System.Collections.Generic.List<Light>();
                    foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type != LightType.Directional && l.enabled) { l.enabled = false; off.Add(l); }
                    undo = () => { foreach (var l in off) if (l != null) l.enabled = true; };
                    break;
                }
                case "noPost":
                {
                    var vols = FindObjectsByType<Volume>(FindObjectsSortMode.None);
                    foreach (var v in vols) v.enabled = false;
                    undo = () => { foreach (var v in vols) v.enabled = true; };
                    break;
                }
                case "noFogPlane":
                {
                    var p = GameObject.Find("FogPlane"); p?.SetActive(false); undo = () => p?.SetActive(true); break;
                }
                case "noSSAO":
                case "noMSAA":
                    undo = ToggleAsset(variant);
                    break;
            }
            return undo;
        }

        static System.Action ToggleAsset(string variant)
        {
#if UNITY_EDITOR
            var asset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (variant == "noMSAA") { int m = asset.msaaSampleCount; asset.msaaSampleCount = 1; return () => asset.msaaSampleCount = m; }
            var list = typeof(UniversalRenderPipelineAsset).GetField("m_RendererDataList", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(asset) as ScriptableRendererData[];
            var data = list[0];
            ScriptableRendererFeature ssao = null;
            foreach (var f in data.rendererFeatures) if (f != null && f.GetType().Name.Contains("ScreenSpaceAmbientOcclusion")) ssao = f;
            if (ssao == null) return () => { };
            ssao.SetActive(false);
            return () => ssao.SetActive(true);
#else
            return () => { };
#endif
        }
    }
}
#endif
