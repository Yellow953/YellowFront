using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;
using YellowFront.Core;
using YellowFront.Units;
using static YellowFront.UI.UIKit;

namespace YellowFront.UI
{
    public enum Skin { Steel, Glass }

    /// <summary>One theme object drives every HUD surface: faction steel (variant A) or smoked glass (variant B).</summary>
    public static class HudTheme
    {
        public static Skin Variant = Skin.Steel;
        public static Faction Faction = Faction.Germany;
        public static Color Top, Bottom, Trim;
        public static event Action Changed;

        public static void SetFaction(Faction f)
        {
            Faction = f;
            if (f == Faction.Germany)
            {
                Top = Hex(0x4A4E44); Bottom = Hex(0x2C2F28); Trim = Theme.Amber;      // feldgrau, amber trim
            }
            else
            {
                Top = Hex(0x3E4330); Bottom = Hex(0x262A1D); Trim = Hex(0xC8362B);    // dark olive, red trim
            }
            Changed?.Invoke();
        }

        public static void SetVariant(Skin s) { Variant = s; Changed?.Invoke(); }
        public static void Toggle() => SetVariant(Variant == Skin.Steel ? Skin.Glass : Skin.Steel);

        public static readonly Color Smoke = new(20 / 255f, 22 / 255f, 18 / 255f, 0.72f);
        public static Color Hex(int rgb) => new(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);

        /// <summary>Colour for small plates (objective card, clock, powers): the same material as the console.</summary>
        public static Color PlateTint => Variant == Skin.Steel ? Top : new Color(0.17f, 0.19f, 0.15f, 0.78f);
    }

    /// <summary>Re-tints a plate or well when the faction or skin changes.</summary>
    public class ThemedSurface : MonoBehaviour
    {
        public enum Role { Plate, Trim }
        public Role role;
        Image image;
        void OnEnable() { image = GetComponent<Image>(); HudTheme.Changed += Apply; Apply(); }
        void OnDisable() => HudTheme.Changed -= Apply;
        void Apply()
        {
            if (image == null) return;
            image.color = role == Role.Plate ? HudTheme.PlateTint : HudTheme.Trim;
        }
    }

    public static class HudMaterial
    {
        static Texture2D noise;
        /// <summary>Tiling brushed-metal: horizontal streaks plus fine grain, centred on 0.97 and never darker than 0.92.</summary>
        public static Texture2D Noise
        {
            get
            {
                if (noise != null) return noise;
                const int n = 128;
                noise = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
                var rng = new System.Random(7);
                var rows = new float[n];
                for (int y = 0; y < n; y++) rows[y] = (float)rng.NextDouble();
                var streak = new float[n, n];
                for (int y = 0; y < n; y++)
                {
                    float v = (float)rng.NextDouble();
                    for (int x = 0; x < n; x++)
                    {
                        v = Mathf.Lerp(v, (float)rng.NextDouble(), 0.18f);
                        streak[x, y] = v;
                    }
                }
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float grain = (float)rng.NextDouble();
                        float v = 0.5f * streak[x, y] + 0.3f * rows[y] + 0.2f * grain;      // 0..1
                        float l = Mathf.Lerp(0.915f, 1f, v);
                        noise.SetPixel(x, y, new Color(l, l, l, 1f));
                    }
                noise.Apply();
                return noise;
            }
        }

        static Sprite plate;
        /// <summary>A chamfered, 9-sliceable plate with a vertical gradient from white (top) to 59% (bottom): tint it with the faction top colour.</summary>
        public static Sprite Plate
        {
            get
            {
                if (plate != null) return plate;
                const int c = 3, w = 2 * (c + 1) + 2, h = 64;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float dx = Mathf.Min(x + 0.5f, w - x - 0.5f), dy = Mathf.Min(y + 0.5f, h - y - 0.5f);
                        float a = Mathf.Clamp01((dx + dy - c) * 0.7071f + 0.5f);
                        float l = Mathf.Lerp(0.59f, 1f, y / (h - 1f));
                        tex.SetPixel(x, y, new Color(l, l, l, a));
                    }
                tex.Apply();
                return plate = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(c + 1, c + 1, c + 1, c + 1));
            }
        }

        static Sprite radial;
        /// <summary>Soft round light: opaque white in the centre fading to clear. The backdrop behind button icons.</summary>
        public static Sprite Radial
        {
            get
            {
                if (radial != null) return radial;
                const int n = 64;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                        tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1f - d), 1.6f)));
                    }
                tex.Apply();
                return radial = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            }
        }

        static Sprite sheenDown;
        /// <summary>Black fading from opaque at the top to clear at the bottom: the inner shadow of a recessed well.</summary>
        public static Sprite ShadowDown
        {
            get
            {
                if (sheenDown != null) return sheenDown;
                var tex = new Texture2D(2, 16, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                for (int y = 0; y < 16; y++)
                    for (int x = 0; x < 2; x++) tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Pow(y / 15f, 1.7f)));
                tex.Apply();
                return sheenDown = Sprite.Create(tex, new Rect(0, 0, 2, 16), new Vector2(0.5f, 0.5f), 100f);
            }
        }

        /// <summary>A small plate in the console material (objective card, clock, power strip, hint chip).</summary>
        public static RectTransform MakePlate(Transform parent, string name, bool blocksClicks = true, bool trimTop = true)
        {
            var rt = NewRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Plate; img.type = Image.Type.Sliced; img.raycastTarget = blocksClicks; img.color = HudTheme.PlateTint;
            rt.gameObject.AddComponent<ThemedSurface>().role = ThemedSurface.Role.Plate;
            var rim = NewRect("Rim", rt);
            rim.anchorMin = Vector2.zero; rim.anchorMax = Vector2.one; rim.offsetMin = rim.offsetMax = Vector2.zero;
            rim.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var ri = rim.gameObject.AddComponent<Image>();
            ri.sprite = Icons.Chamfer; ri.type = Image.Type.Sliced; ri.color = new Color(0f, 0f, 0f, 0.0f); ri.raycastTarget = false;
            var hi = NewRect("Highlight", rt);
            hi.anchorMin = new Vector2(0, 1); hi.anchorMax = new Vector2(1, 1); hi.pivot = new Vector2(0.5f, 1);
            hi.offsetMin = new Vector2(3, -2); hi.offsetMax = new Vector2(-3, -1);
            hi.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var hii = hi.gameObject.AddComponent<Image>(); hii.color = new Color(1f, 1f, 1f, 0.16f); hii.raycastTarget = false;
            if (trimTop)
            {
                var trim = NewRect("Trim", rt);
                trim.anchorMin = new Vector2(0, 1); trim.anchorMax = new Vector2(1, 1); trim.pivot = new Vector2(0.5f, 1);
                trim.offsetMin = new Vector2(4, -2); trim.offsetMax = new Vector2(-4, 0);
                trim.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                var ti = trim.gameObject.AddComponent<Image>(); ti.color = HudTheme.Trim; ti.raycastTarget = false;
                trim.gameObject.AddComponent<ThemedSurface>().role = ThemedSurface.Role.Trim;
            }
            var shade = NewRect("Bevel", rt);
            shade.anchorMin = Vector2.zero; shade.anchorMax = new Vector2(1, 0); shade.pivot = new Vector2(0.5f, 0);
            shade.offsetMin = new Vector2(3, 0); shade.offsetMax = new Vector2(-3, 1);
            shade.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var si = shade.gameObject.AddComponent<Image>(); si.color = new Color(0f, 0f, 0f, 0.35f); si.raycastTarget = false;
            return rt;
        }

        /// <summary>A recessed well: darker than the plate (about -35% luminance) with an inner shadow and a light bottom lip.</summary>
        public static RectTransform MakeWell(Transform parent, string name, bool blocksClicks = false)
        {
            var rt = NewRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Icons.Chamfer; img.type = Image.Type.Sliced; img.color = new Color(0f, 0f, 0f, 0.38f); img.raycastTarget = blocksClicks;
            var shadow = NewRect("Shadow", rt);
            shadow.anchorMin = new Vector2(0, 1); shadow.anchorMax = Vector2.one; shadow.pivot = new Vector2(0.5f, 1);
            shadow.offsetMin = new Vector2(1, -16); shadow.offsetMax = new Vector2(-1, -1);
            shadow.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var s = shadow.gameObject.AddComponent<Image>(); s.sprite = ShadowDown; s.color = new Color(0f, 0f, 0f, 0.55f); s.raycastTarget = false;
            // the sprite is clear at the bottom, so flip it: opaque at the top edge
            shadow.localScale = new Vector3(1f, -1f, 1f);
            var lip = NewRect("Lip", rt);
            lip.anchorMin = Vector2.zero; lip.anchorMax = new Vector2(1, 0); lip.pivot = new Vector2(0.5f, 0);
            lip.offsetMin = new Vector2(3, 0); lip.offsetMax = new Vector2(-3, 1);
            lip.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var l = lip.gameObject.AddComponent<Image>(); l.color = new Color(1f, 1f, 1f, 0.08f); l.raycastTarget = false;
            return rt;
        }
    }

    /// <summary>
    /// Variant B's backdrop: a second camera renders the world into a small texture, which is blurred by a chain of 2x down- and
    /// up-samples. Only renders while the smoked-glass skin is on.
    /// </summary>
    public class ConsoleBlur : MonoBehaviour
    {
        public static ConsoleBlur Instance;
        public RenderTexture Result { get; private set; }
        Camera cam;
        RenderTexture source;
        bool wanted;

        public static void Ensure()
        {
            if (Instance != null) return;
            var go = new GameObject("ConsoleBlur");
            Instance = go.AddComponent<ConsoleBlur>();
        }

        void OnEnable() { RenderPipelineManager.endCameraRendering += OnEnd; HudTheme.Changed += Refresh; Refresh(); }
        void OnDisable() { RenderPipelineManager.endCameraRendering -= OnEnd; HudTheme.Changed -= Refresh; }

        void Refresh()
        {
            wanted = HudTheme.Variant == Skin.Glass;
            if (wanted && cam == null) Build();
            if (cam != null) cam.enabled = wanted;
        }

        void Build()
        {
            var main = Camera.main;
            if (main == null) return;
            source = new RenderTexture(480, 270, 16, RenderTextureFormat.ARGB32) { name = "BlurSource", filterMode = FilterMode.Bilinear };
            Result = new RenderTexture(240, 135, 0, RenderTextureFormat.ARGB32) { name = "BlurResult", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var go = new GameObject("BlurCamera");
            go.transform.SetParent(main.transform, false);
            cam = go.AddComponent<Camera>();
            cam.CopyFrom(main);
            cam.targetTexture = source;
            cam.depth = main.depth - 5;
            cam.allowMSAA = false;
        }

        void LateUpdate()
        {
            if (cam == null || Camera.main == null) return;
            var main = Camera.main;
            if (cam.fieldOfView != main.fieldOfView) cam.fieldOfView = main.fieldOfView;
        }

        void OnEnd(ScriptableRenderContext ctx, Camera c)
        {
            if (!wanted || c != cam || source == null) return;
            var a = RenderTexture.GetTemporary(240, 135, 0);
            var b = RenderTexture.GetTemporary(120, 68, 0);
            var d = RenderTexture.GetTemporary(60, 34, 0);
            a.filterMode = b.filterMode = d.filterMode = FilterMode.Bilinear;
            Graphics.Blit(source, a);
            Graphics.Blit(a, b);
            Graphics.Blit(b, d);
            Graphics.Blit(d, b);
            Graphics.Blit(b, Result);
            RenderTexture.ReleaseTemporary(a); RenderTexture.ReleaseTemporary(b); RenderTexture.ReleaseTemporary(d);
        }

        void OnDestroy()
        {
            if (source != null) source.Release();
            if (Result != null) Result.Release();
            if (Instance == this) Instance = null;
        }
    }

    /// <summary>
    /// The bottom console, three layers sharing one outline: a blurred backdrop (glass only), the body (steel gradient with brushed
    /// grain, or smoked tint), and the detail (trim, bevel, seams, rivets). A raised centre tab and slightly raised side sections,
    /// built from chamfered segments. Clicks only land below the outline.
    /// </summary>
    public class ConsoleFrame : MaskableGraphic, ICanvasRaycastFilter
    {
        public enum Layer { Blur, Body, Detail }
        public Layer layer;
        public float ScreenHeight = 1080f;

        public const float Base = 216f, Left = 236f, Right = 228f, Tab = 256f;
        public const float LeftBay = 332f, CenterW = 840f, TabHalf = 190f, Cut = 12f;
        public static float CenterX => LeftBay + CenterW * 0.5f;
        public static float RightBayWidth(float screenW) => screenW - LeftBay - CenterW;

        public override Texture mainTexture => layer switch
        {
            Layer.Blur => ConsoleBlur.Instance != null && ConsoleBlur.Instance.Result != null ? ConsoleBlur.Instance.Result : Texture2D.blackTexture,
            Layer.Body => HudMaterial.Noise,
            _ => Texture2D.whiteTexture,
        };

        protected override void OnEnable() { base.OnEnable(); HudTheme.Changed += Dirty; Dirty(); }
        protected override void OnDisable() { HudTheme.Changed -= Dirty; base.OnDisable(); }
        void Dirty()
        {
            // the blur layer is simply transparent while the steel skin is on, so its Update keeps running
            if (layer == Layer.Blur) color = HudTheme.Variant == Skin.Glass ? Color.white : Color.clear;
            SetAllDirty();
        }

        static List<Vector2> Profile(float w)
        {
            float cx = CenterX, rx = LeftBay + CenterW;
            return new List<Vector2>
            {
                new(0, Left - Cut), new(Cut, Left), new(LeftBay, Left), new(LeftBay + (Left - Base), Base),
                new(cx - TabHalf - (Tab - Base), Base), new(cx - TabHalf, Tab), new(cx + TabHalf, Tab), new(cx + TabHalf + (Tab - Base), Base),
                new(rx, Base), new(rx + (Right - Base), Right), new(w - Cut, Right), new(w, Right - Cut),
            };
        }

        void Update()
        {
            if (layer == Layer.Blur)
            {
                if (HudTheme.Variant == Skin.Glass) { ConsoleBlur.Ensure(); SetMaterialDirty(); }
            }
            else if (layer == Layer.Detail && Keybindings.Pressed(Cmd.ToggleSkin) && (Application.isEditor || Debug.isDebugBuild)) HudTheme.Toggle();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = GetPixelAdjustedRect();
            float W = r.width;
            var p = Profile(W);
            int n = 0;
            void Vert(Vector2 v, Color32 c)
            {
                Vector2 uv = layer switch
                {
                    Layer.Blur => new Vector2(v.x / W, v.y / ScreenHeight),
                    Layer.Body => new Vector2(v.x / 128f, v.y / 128f),
                    _ => Vector2.zero,
                };
                vh.AddVert(new Vector3(r.xMin + v.x, r.yMin + v.y), c, uv);
            }
            void Tri() { vh.AddTriangle(n, n + 2, n + 1); vh.AddTriangle(n, n + 3, n + 2); n += 4; }
            void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 ca, Color32 cb, Color32 cc, Color32 cd)
            { Vert(a, ca); Vert(b, cb); Vert(c, cc); Vert(d, cd); Tri(); }
            void Box(float cx, float cy, float hx, float hy, Color32 c) => Quad(new(cx - hx, cy - hy), new(cx + hx, cy - hy), new(cx + hx, cy + hy), new(cx - hx, cy + hy), c, c, c, c);

            if (layer == Layer.Blur)
            {
                Color32 white = Color.white;
                for (int i = 0; i + 1 < p.Count; i++)
                    Quad(new(p[i].x, 0), new(p[i + 1].x, 0), p[i + 1], p[i], white, white, white, white);
                return;
            }

            if (layer == Layer.Body)
            {
                for (int i = 0; i + 1 < p.Count; i++)
                {
                    Color32 Shade(float y) => HudTheme.Variant == Skin.Steel
                        ? (Color32)Color.Lerp(HudTheme.Bottom, HudTheme.Top, Mathf.Clamp01(y / Tab))
                        : (Color32)HudTheme.Smoke;
                    Quad(new(p[i].x, 0), new(p[i + 1].x, 0), p[i + 1], p[i], Shade(0), Shade(0), Shade(p[i + 1].y), Shade(p[i].y));
                }
                return;
            }

            // detail: trim, highlight and inner-shadow strips running inward along the outline
            void Strip(float from, float to, Color32 c0, Color32 c1)
            {
                for (int i = 0; i + 1 < p.Count; i++)
                {
                    Vector2 a = p[i], b = p[i + 1], d = (b - a).normalized, nrm = new Vector2(d.y, -d.x);
                    Quad(a + nrm * from, b + nrm * from, b + nrm * to, a + nrm * to, c0, c0, c1, c1);
                }
            }
            Strip(0f, 2.5f, HudTheme.Trim, HudTheme.Trim);
            Strip(2.5f, 4f, new Color32(255, 255, 255, 46), new Color32(255, 255, 255, 14));   // top-edge highlight
            Strip(4f, 14f, new Color32(0, 0, 0, 78), new Color32(0, 0, 0, 0));                  // inner shadow
            // lower bevel: a lit line along the floor edge
            Quad(new(Cut, 0), new(W - Cut, 0), new(W - Cut, 1.5f), new(Cut, 1.5f), new Color32(0, 0, 0, 70), new Color32(0, 0, 0, 70), new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 0));

            // rivets: along the flat top segments, and at the corners of each bay
            void Rivet(float cx, float cy)
            {
                Box(cx + 0.8f, cy - 0.8f, 2.6f, 2.6f, new Color32(0, 0, 0, 120));
                Box(cx, cy, 2.3f, 2.3f, new Color32(150, 152, 140, 150));
                Box(cx - 0.7f, cy + 0.7f, 1.0f, 1.0f, new Color32(255, 255, 255, 140));
            }
            for (int i = 0; i + 1 < p.Count; i++)
            {
                if (Mathf.Abs(p[i + 1].y - p[i].y) > 0.5f) continue;
                float x0 = p[i].x + 18f, x1 = p[i + 1].x - 18f, y = p[i].y - 12f;
                if (x1 - x0 < 20f) continue;
                int count = Mathf.Max(2, Mathf.RoundToInt((x1 - x0) / 130f) + 1);
                for (int k = 0; k < count; k++) Rivet(Mathf.Lerp(x0, x1, k / (count - 1f)), y);
            }
            float d1 = LeftBay, d2 = LeftBay + CenterW;
            foreach (float dx in new[] { d1, d2 })
                foreach (float off in new[] { -10f, 10f })
                {
                    Rivet(dx + off, 12f);
                    Rivet(dx + off, Base - 14f);
                }
            Rivet(12f, 12f); Rivet(W - 12f, 12f);
        }

        public bool IsRaycastLocationValid(Vector2 sp, Camera cam)
        {
            if (layer != Layer.Body) return false;
            var rt = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, sp, cam, out var local)) return false;
            float x = local.x - rt.rect.xMin, y = local.y - rt.rect.yMin;
            var p = Profile(rt.rect.width);
            for (int i = 0; i + 1 < p.Count; i++)
                if (x >= p[i].x && x <= p[i + 1].x)
                {
                    float t = Mathf.Approximately(p[i + 1].x, p[i].x) ? 1f : (x - p[i].x) / (p[i + 1].x - p[i].x);
                    return y <= Mathf.Lerp(p[i].y, p[i + 1].y, t);
                }
            return false;
        }
    }
}
