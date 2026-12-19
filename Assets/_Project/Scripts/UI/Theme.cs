using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace YellowFront.UI
{
    public enum Face { Body, BodyBold, Cond, CondBold, Display, DisplayBold }

    /// <summary>
    /// Single source of truth for the YellowFront look: yellow + black, military not mobile-app.
    /// Every colour, font, radius and timing used by the menus (and the shared UIKit) comes from here.
    /// </summary>
    public static class Theme
    {
        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        static Color A(Color c, float a) => new(c.r, c.g, c.b, a);

        // ---- brand ----
        public static readonly Color Amber = Hex("#F2B705");
        public static readonly Color AmberHover = Hex("#FFC926");
        public static readonly Color AmberPressed = Hex("#C99600");
        public static readonly Color OnAmber = Hex("#111111");

        // ---- text ----
        public static readonly Color TextPrimary = Hex("#ECE6D6");
        public static readonly Color TextSecondary = Hex("#A39E92");
        public static readonly Color TextMuted = Hex("#6E6A62");

        // ---- surfaces ----
        public static readonly Color Panel = new(14 / 255f, 13 / 255f, 11 / 255f, 0.82f);
        public static readonly Color PanelInset = new(0f, 0f, 0f, 0.28f);
        public static readonly Color PanelBorder = A(Amber, 0.15f);
        public static readonly Color ControlBg = Hex("#1C1B18");
        public static readonly Color ControlBorder = Hex("#2E2C27");
        public static readonly Color ControlHoverBorder = A(Amber, 0.4f);
        public static readonly Color SelectedFill = Hex("#0E0D0B");

        // ---- factions: small touches only; text + colour, no insignia ----
        public static readonly Color Germany = Hex("#8A8F7A");
        public static readonly Color Soviet = Hex("#B3261E");
        public static Color FactionColour(string side) => side != null && side.StartsWith("Soviet") ? Soviet : Germany;

        // ---- geometry / motion ----
        public const float Radius = 10f;      // buttons, key-caps, highlights, HUD panels
        public const float RadiusLarge = 16f; // map preview and faction tiles
        public const float Grid = 8f;
        public const float Fast = 0.15f;            // hover / selection transition, seconds (spec: 120-180 ms)
        public const string Hex_Amber = "#F2B705";
        public const string Hex_Primary = "#ECE6D6";

        /// <summary>Set to 1 in PlayerPrefs ("reduceMotion") to turn off zoom, snow, smoke and slide-ins.</summary>
        public static bool ReduceMotion => PlayerPrefs.GetInt("reduceMotion", 0) == 1;

        // ---- sound hooks ----
        // Click is wired to the existing placeholder Sfx system. There is no hover clip yet.
        public static void PlayHover() { /* TODO(audio): add SfxKind.Hover (short, quiet tick) and call Core.Sfx.PlayUI(SfxKind.Hover) here. */ }
        public static void PlayClick() => Core.Sfx.PlayUI(Core.SfxKind.Click);

        // ---- fonts: bundled TTFs in Resources/Fonts, turned into dynamic SDF font assets on first use ----
        static readonly Dictionary<Face, TMP_FontAsset> fonts = new();
        static readonly Dictionary<Face, string> files = new()
        {
            { Face.Body, "Roboto-Regular" }, { Face.BodyBold, "Roboto-Medium" },
            { Face.Cond, "RobotoCondensed-Regular" }, { Face.CondBold, "RobotoCondensed-Bold" },
            { Face.Display, "Anton-Regular" }, { Face.DisplayBold, "Anton-Regular" },   // Anton has a single weight
        };

        public static TMP_FontAsset Font(Face face)
        {
            if (fonts.TryGetValue(face, out var f) && f != null) return f;
            var source = Resources.Load<Font>("Fonts/" + files[face]);
            if (source == null) return null;   // falls back to the TMP default font
            f = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            f.name = files[face];
            fonts[face] = f;
            return f;
        }

        /// <summary>Applies a face, and optional size / colour / letter-spacing (em hundredths) to a label.</summary>
        public static TMP_Text Style(this TMP_Text t, Face face, float size = -1f, Color? colour = null, float spacing = 0f)
        {
            var font = Font(face);
            if (font != null) t.font = font;
            if (size > 0f) t.fontSize = size;
            if (colour.HasValue) t.color = colour.Value;
            // Anton is set tight; give display type a little extra air
            t.characterSpacing = spacing + (face == Face.Display || face == Face.DisplayBold ? 3f : 0f);
            return t;
        }

        // ---- shared sprites ----
        static Sprite soft;
        /// <summary>A feathered rectangle (9-sliced) used for glows.</summary>
        public static Sprite Soft
        {
            get
            {
                if (soft != null) return soft;
                const int n = 64; const float edge = 28f;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float d = Mathf.Min(Mathf.Min(x, n - 1 - x), Mathf.Min(y, n - 1 - y));
                        float a = Mathf.Clamp01(d / edge); a = a * a * (3f - 2f * a);
                        tex.SetPixel(x, y, new Color(1, 1, 1, a));
                    }
                tex.Apply();
                soft = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(edge, edge, edge, edge));
                return soft;
            }
        }

        static Texture2D dot;
        /// <summary>A round soft dot: snow flakes and smoke puffs.</summary>
        public static Texture2D Dot
        {
            get
            {
                if (dot != null) return dot;
                const int n = 64;
                dot = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                        float a = Mathf.Clamp01(1f - d); a *= a;
                        dot.SetPixel(x, y, new Color(1, 1, 1, a));
                    }
                dot.Apply();
                return dot;
            }
        }
    }
}
