using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using YellowFront.Core;
using YellowFront.Economy;
using YellowFront.Units;
using Selectable = YellowFront.Units.Selectable;
using static YellowFront.UI.UIKit;

namespace YellowFront.UI
{
    /// <summary>HUD palette. Amber is for selection and primary actions only.</summary>
    public static class HudColors
    {
        public static readonly Color Panel = new(12 / 255f, 11 / 255f, 9 / 255f, 0.78f);
        public static readonly Color Hairline = new(1f, 1f, 1f, 0.02f);
        public static readonly Color Red = new(0xE5 / 255f, 0x48 / 255f, 0x4D / 255f);
        public const string RedHex = "#E5484D";
        public const string AmberHex = "#F2B705";
        public static readonly Color Green = new(0.43f, 0.74f, 0.50f);
        public const string GreenHex = "#6EBD80";
        public static readonly Color Amber = Theme.Amber;
        public static readonly Color Text = Theme.TextPrimary;
        public static readonly Color Dim = Theme.TextSecondary;
        public static readonly Color Muted = Theme.TextMuted;
        public static readonly Color Button = new(0.105f, 0.11f, 0.095f, 0.94f);
        public static readonly Color ButtonHover = new(0.17f, 0.175f, 0.145f, 0.97f);
        public static readonly Color ButtonDown = new(0.055f, 0.058f, 0.048f, 0.98f);
        public static readonly Color ButtonOff = new(0.07f, 0.075f, 0.065f, 0.82f);

        /// <summary>Green, then amber, then red as health runs out.</summary>
        public static Color Health(float f) => f > 0.6f ? Green : f > 0.3f ? Color.Lerp(Amber, Green, (f - 0.3f) / 0.3f) : Color.Lerp(Red, Amber, f / 0.3f);
    }

    /// <summary>Flat single-colour icons, drawn once into sprites so no art files are needed.</summary>
    public static class Icons
    {
        static readonly Dictionary<string, Sprite> cache = new();
        delegate float Shape(float x, float y);   // signed distance in pixels: negative inside

        static float Box(float x, float y, float cx, float cy, float hx, float hy)
        {
            float dx = Mathf.Abs(x - cx) - hx, dy = Mathf.Abs(y - cy) - hy;
            return Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f)) + Mathf.Min(Mathf.Max(dx, dy), 0f);
        }
        static float Disc(float x, float y, float cx, float cy, float r) => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r;
        static float Ring(float x, float y, float cx, float cy, float r, float t) => Mathf.Abs(Disc(x, y, cx, cy, r)) - t * 0.5f;
        static float Line(float x, float y, float ax, float ay, float bx, float by, float t)
        {
            float px = x - ax, py = y - ay, bxa = bx - ax, bya = by - ay;
            float h = Mathf.Clamp01((px * bxa + py * bya) / (bxa * bxa + bya * bya));
            return Mathf.Sqrt((px - bxa * h) * (px - bxa * h) + (py - bya * h) * (py - bya * h)) - t * 0.5f;
        }
        static float Union(float a, float b) => Mathf.Min(a, b);
        static float Cut(float a, float b) => Mathf.Max(a, -b);
        static float Both(float a, float b) => Mathf.Max(a, b);

        static Sprite Get(string key, int n, Shape shape)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            float k = n / 64f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = shape((x + 0.5f) / k, (y + 0.5f) / k) * k;
                    tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(0.5f - d)));
                }
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            cache[key] = s;
            return s;
        }

        public static Sprite White => Get("white", 4, (x, y) => -10f);

        public static Sprite Crate => Get("crate", 64, (x, y) =>
        {
            float frame = Cut(Box(x, y, 32, 32, 24, 24), Box(x, y, 32, 32, 18, 18));
            float cross = Both(Union(Line(x, y, 12, 12, 52, 52, 5f), Union(Box(x, y, 32, 32, 24, 2.5f), Box(x, y, 32, 32, 2.5f, 24))), Box(x, y, 32, 32, 22, 22));
            return Union(frame, cross);
        });

        public static Sprite Helmet => Get("helmet", 64, (x, y) =>
        {
            float dome = Both(Disc(x, y, 32, 24, 23), 24f - y);
            float brim = Box(x, y, 32, 22, 29, 4f);
            float band = Box(x, y, 32, 33, 30, 1.6f);
            return Cut(Union(dome, brim), band);
        });

        public static Sprite Lock => Get("lock", 64, (x, y) =>
        {
            float body = Cut(Box(x, y, 32, 24, 17, 13), Disc(x, y, 32, 24, 3.2f));
            float arch = Both(Ring(x, y, 32, 38, 11, 6), 36f - y);
            float legs = Union(Box(x, y, 21, 35, 3, 4), Box(x, y, 43, 35, 3, 4));
            return Union(body, Union(arch, legs));
        });

        static float Poly(float x, float y, params float[] p)
        {
            float d = float.MaxValue; bool inside = false; int n = p.Length / 2;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                float xi = p[2 * i], yi = p[2 * i + 1], xj = p[2 * j], yj = p[2 * j + 1];
                float ex = xj - xi, ey = yj - yi;
                float t = Mathf.Clamp01(((x - xi) * ex + (y - yi) * ey) / (ex * ex + ey * ey));
                float dx = x - (xi + ex * t), dy = y - (yi + ey * t);
                d = Mathf.Min(d, dx * dx + dy * dy);
                if ((yi > y) != (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi) inside = !inside;
            }
            d = Mathf.Sqrt(d);
            return inside ? -d : d;
        }

        public static Sprite Star => Get("star", 64, (x, y) =>
        {
            var pts = new float[20];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI / 2f + i * Mathf.PI / 5f, r = i % 2 == 0 ? 29f : 12f;
                pts[2 * i] = 32f + Mathf.Cos(a) * r; pts[2 * i + 1] = 33f + Mathf.Sin(a) * r;
            }
            return Poly(x, y, pts);
        });

        public static Sprite Stop => Get("stop", 64, (x, y) => Box(x, y, 32, 32, 19, 19) - 2f);
        public static Sprite AttackMove => Get("attackmove", 64, (x, y) =>
            Union(Union(Line(x, y, 8, 32, 34, 32, 6f), Union(Line(x, y, 34, 32, 22, 44, 6f), Line(x, y, 34, 32, 22, 20, 6f))), Ring(x, y, 47, 32, 9, 4f)));
        public static Sprite Hold => Get("hold", 64, (x, y) =>
            Cut(Poly(x, y, 32, 57, 51, 49, 51, 28, 32, 7, 13, 28, 13, 49), Union(Box(x, y, 32, 31, 3f, 14), Box(x, y, 32, 33, 11f, 3f))));
        public static Sprite Scatter => Get("scatter", 64, (x, y) =>
        {
            float rays = Union(Union(Line(x, y, 32, 32, 12, 52, 5f), Line(x, y, 32, 32, 52, 52, 5f)), Union(Line(x, y, 32, 32, 12, 12, 5f), Line(x, y, 32, 32, 52, 12, 5f)));
            float ends = Union(Union(Disc(x, y, 12, 52, 7f), Disc(x, y, 52, 52, 7f)), Union(Disc(x, y, 12, 12, 7f), Disc(x, y, 52, 12, 7f)));
            return Union(Union(rays, ends), Disc(x, y, 32, 32, 6f));
        });
        public static Sprite Rally => Get("rally", 64, (x, y) => Union(Line(x, y, 17, 8, 17, 57, 5f), Poly(x, y, 17, 57, 53, 47, 17, 36)));
        public static Sprite Army => Get("army", 64, (x, y) =>
            Union(Union(Disc(x, y, 18, 45, 7f), Union(Disc(x, y, 32, 49, 8f), Disc(x, y, 46, 45, 7f))),
                  Union(Both(Disc(x, y, 18, 14, 11f), 14f - y), Union(Both(Disc(x, y, 46, 14, 11f), 14f - y), Both(Disc(x, y, 32, 14, 14f), 14f - y)))));
        public static Sprite IdleDozer => Get("idledozer", 64, (x, y) =>
            Union(Union(Box(x, y, 33, 24, 19, 8), Box(x, y, 28, 37, 9, 6)), Union(Line(x, y, 9, 14, 9, 40, 6f), Union(Line(x, y, 9, 28, 17, 28, 4f), Box(x, y, 33, 14, 21, 4)))));
        public static Sprite Pause => Get("pause", 64, (x, y) => Union(Box(x, y, 22, 32, 7, 19), Box(x, y, 42, 32, 7, 19)));

        static Sprite chamfer;
        /// <summary>A 3 px 45-degree cut on every corner, 9-sliceable: panels, buttons and sockets.</summary>
        public static Sprite Chamfer
        {
            get
            {
                if (chamfer != null) return chamfer;
                const int c = 3, n = 2 * (c + 1) + 2;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = Mathf.Min(x + 0.5f, n - x - 0.5f), dy = Mathf.Min(y + 0.5f, n - y - 0.5f);
                        tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((dx + dy - c) * 0.7071f + 0.5f)));
                    }
                tex.Apply();
                return chamfer = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(c + 1, c + 1, c + 1, c + 1));
            }
        }

        public static Sprite Check => Get("check", 64, (x, y) => Union(Line(x, y, 13, 33, 26, 20, 7f), Line(x, y, 26, 20, 51, 47, 7f)));

        public static Sprite Target => Get("target", 64, (x, y) =>
        {
            float ring = Ring(x, y, 32, 32, 21, 4f);
            float bars = Cut(Union(Box(x, y, 32, 32, 3f, 29), Box(x, y, 32, 32, 29, 3f)), Disc(x, y, 32, 32, 11));
            return Union(Union(ring, bars), Disc(x, y, 32, 32, 4.5f));
        });

        public static Sprite Radar => Get("radar", 64, (x, y) =>
            Union(Union(Ring(x, y, 32, 32, 25, 4f), Ring(x, y, 32, 32, 12, 3.5f)), Union(Line(x, y, 32, 32, 52, 52, 4f), Disc(x, y, 44, 22, 3.5f))));

        public static Sprite Chevrons => Get("chevrons", 64, (x, y) =>
            Union(Union(Line(x, y, 13, 18, 32, 34, 7f), Line(x, y, 32, 34, 51, 18, 7f)), Union(Line(x, y, 13, 38, 32, 54, 7f), Line(x, y, 32, 54, 51, 38, 7f))));

        static Sprite gradient;
        /// <summary>White fading from opaque at the top to clear at the bottom: the soft top edge on panels.</summary>
        public static Sprite TopSheen
        {
            get
            {
                if (gradient != null) return gradient;
                var tex = new Texture2D(2, 16, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                for (int y = 0; y < 16; y++)
                    for (int x = 0; x < 2; x++) tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Pow(y / 15f, 2f)));
                tex.Apply();
                return gradient = Sprite.Create(tex, new Rect(0, 0, 2, 16), new Vector2(0.5f, 0.5f), 100f);
            }
        }

        static Texture2D cursor;
        /// <summary>A crosshair for targeting a support power.</summary>
        public static Texture2D CrosshairCursor
        {
            get
            {
                if (cursor != null) return cursor;
                const int n = 32;
                cursor = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float px = x + 0.5f, py = y + 0.5f;
                        float d = Union(Cut(Union(Box(px, py, 16, 16, 1.2f, 14), Box(px, py, 16, 16, 14, 1.2f)), Disc(px, py, 16, 16, 4)), Ring(px, py, 16, 16, 9, 1.6f));
                        float shadow = Union(Cut(Union(Box(px - 1, py + 1, 16, 16, 2.2f, 15), Box(px - 1, py + 1, 16, 16, 15, 2.2f)), Disc(px, py, 16, 16, 3)), Ring(px - 1, py + 1, 16, 16, 9, 3.2f));
                        var c = new Color(0.93f, 0.9f, 0.84f, Mathf.Clamp01(0.5f - d));
                        if (c.a < 0.01f) c = new Color(0f, 0f, 0f, Mathf.Clamp01(0.5f - shadow) * 0.55f);
                        cursor.SetPixel(x, y, c);
                    }
                cursor.Apply();
                return cursor;
            }
        }
    }

    /// <summary>Everything a tooltip can say.</summary>
    public struct TipData
    {
        public string Title, Key, Body, Warn;
        public Cost? Cost;
        public float Seconds;
        public bool CanAffordSupplies, CanAffordManpower;
    }

    /// <summary>A small key-cap label, used on buttons and in tooltips.</summary>
    public class KeyCap
    {
        public RectTransform Rect;
        TMP_Text text;

        public static KeyCap Create(Transform parent, string name = "Key")
        {
            var k = new KeyCap { Rect = NewRect(name, parent) };
            var bg = AddPanel(k.Rect, new Color(0f, 0f, 0f, 0.62f), false);
            bg.sprite = Icons.Chamfer;
            k.text = NewText(k.Rect, "Label", "", 12, TextAlignmentOptions.Center, HudColors.Text).Style(Face.CondBold, 12);
            Stretch(k.text.rectTransform);
            return k;
        }

        public void Set(string label)
        {
            Rect.gameObject.SetActive(!string.IsNullOrEmpty(label));
            text.text = label ?? "";
            Rect.sizeDelta = new Vector2(Mathf.Max(16f, 7f * (label ?? "").Length + 8f), 16f);
        }
    }

    /// <summary>Supply crate / helmet icon plus amount, for whichever resources a cost has.</summary>
    public class CostRow
    {
        public RectTransform Rect;
        class Part { public GameObject Root; public TMP_Text Label; }
        Part sup, man;

        public static CostRow Create(Transform parent, float icon, float font, TextAnchor align = TextAnchor.MiddleCenter, bool backdrop = false)
        {
            var c = new CostRow { Rect = NewRect("Cost", parent) };
            var h = c.Rect.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = font * 0.55f; h.childAlignment = align;
            if (backdrop)
            {
                var bg = c.Rect.gameObject.AddComponent<Image>();
                bg.sprite = Icons.Chamfer; bg.type = Image.Type.Sliced; bg.color = new Color(0f, 0f, 0f, 0.62f); bg.raycastTarget = false;
                h.padding = new RectOffset(5, 5, 1, 1);
            }
            h.childControlWidth = h.childControlHeight = true; h.childForceExpandWidth = h.childForceExpandHeight = false;
            c.sup = MakePart(c.Rect, Icons.Crate, icon, font);
            c.man = MakePart(c.Rect, Icons.Helmet, icon, font);
            return c;
        }

        static Part MakePart(Transform parent, Sprite sprite, float icon, float font)
        {
            var root = NewRect("Part", parent);
            var h = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 2f; h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = h.childControlHeight = true; h.childForceExpandWidth = h.childForceExpandHeight = false;
            var img = NewRect("Icon", root).gameObject.AddComponent<Image>();
            img.sprite = sprite; img.raycastTarget = false; img.preserveAspect = true;
            var le = img.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = le.preferredHeight = icon;
            var t = NewText(root, "Value", "", font, TextAlignmentOptions.Left, HudColors.Text).Style(Face.CondBold, font);
            return new Part { Root = root.gameObject, Label = t };
        }

        public void Set(Cost cost, bool canSupplies, bool canManpower)
        {
            Fill(sup, cost.supplies, canSupplies);
            Fill(man, cost.manpower, canManpower);
        }

        static void Fill(Part p, int amount, bool ok)
        {
            p.Root.SetActive(amount > 0);
            p.Label.text = amount.ToString();
            p.Label.color = ok ? HudColors.Text : HudColors.Red;
        }

        public void SetIconTint(Color c)
        {
            foreach (var img in Rect.GetComponentsInChildren<Image>(true)) if (img.gameObject != Rect.gameObject) img.color = c;
        }
    }

    /// <summary>The standard HUD panel: translucent body, soft top edge, a one-pixel hairline.</summary>
    public static class Surfaces
    {
        public static RectTransform Panel(Transform parent, string name, bool blocksClicks = true, float fillAlpha = -1f)
        {
            var rt = NewRect(name, parent);
            var border = rt.gameObject.AddComponent<Image>();
            border.sprite = Icons.Chamfer; border.type = Image.Type.Sliced; border.color = HudColors.Hairline; border.raycastTarget = blocksClicks;
            var fill = NewRect("Fill", rt);
            Stretch(fill, 1f);
            var fi = fill.gameObject.AddComponent<Image>();
            fi.sprite = Icons.Chamfer; fi.type = Image.Type.Sliced; fi.color = fillAlpha >= 0f ? new Color(HudColors.Panel.r, HudColors.Panel.g, HudColors.Panel.b, fillAlpha) : HudColors.Panel; fi.raycastTarget = false;
            fill.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var sheen = NewRect("Sheen", rt);
            sheen.anchorMin = new Vector2(0, 1); sheen.anchorMax = new Vector2(1, 1); sheen.pivot = new Vector2(0.5f, 1);
            sheen.offsetMin = new Vector2(1, -15); sheen.offsetMax = new Vector2(-1, -1);
            var si = sheen.gameObject.AddComponent<Image>();
            si.sprite = Icons.TopSheen; si.color = new Color(1f, 1f, 1f, 0.022f); si.raycastTarget = false;
            sheen.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            return rt;
        }
    }

    /// <summary>One actionable square: icon on a soft light, name caption, key-cap, cost, and normal / hover / pressed / disabled / locked / cooldown looks.</summary>
    public class HudButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        public enum Look { Grid, Small, Tool }

        public Action OnClick, OnRightClick;
        public Func<TipData?> Tip;

        Image border, fill, icon, glow, sweep, lockIcon, badge;
        TMP_Text sweepText, caption;
        KeyCap key;
        CostRow cost;
        Look look;
        bool hover, down, empty = true, disabled, locked, armed;
        float cooldown, nextTip, flash;

        public bool IsEmpty => empty;
        public void EnlargeBadges(float s) { key.Rect.localScale = new Vector3(s, s, 1f); cost.Rect.localScale = new Vector3(s, s, 1f); }
        public Image BadgeImage => badge;

        public static HudButton Create(Transform parent, string name, float width, float height = -1f, Look? lookOverride = null)
        {
            if (height < 0f) height = width;
            float size = Mathf.Min(width, height);
            var rt = NewRect(name, parent);
            var b = rt.gameObject.AddComponent<HudButton>();
            b.look = lookOverride ?? (width >= 100f ? Look.Grid : Look.Small);
            AddLayout(rt, height, width);
            rt.sizeDelta = new Vector2(width, height);
            b.border = rt.gameObject.AddComponent<Image>();
            b.border.sprite = Icons.Chamfer; b.border.type = Image.Type.Sliced;
            var f = NewRect("Fill", rt);
            Stretch(f, 1f);
            b.fill = f.gameObject.AddComponent<Image>();
            b.fill.sprite = Icons.Chamfer; b.fill.type = Image.Type.Sliced; b.fill.raycastTarget = false;

            var gl = NewRect("Glow", rt);
            gl.anchorMin = Vector2.zero; gl.anchorMax = Vector2.one;
            gl.offsetMin = new Vector2(-width * 0.05f, height * 0.12f); gl.offsetMax = new Vector2(width * 0.05f, -height * 0.02f);
            b.glow = gl.gameObject.AddComponent<Image>();
            b.glow.sprite = HudMaterial.Radial; b.glow.raycastTarget = false; b.glow.color = new Color(1f, 0.95f, 0.8f, 0f);

            var ic = NewRect("Icon", rt);
            ic.anchorMin = Vector2.zero; ic.anchorMax = Vector2.one;
            ic.offsetMin = new Vector2(4, 4); ic.offsetMax = new Vector2(-4, -4);
            b.icon = ic.gameObject.AddComponent<Image>();
            b.icon.preserveAspect = true; b.icon.raycastTarget = false;

            float capSize = b.look == Look.Grid ? 13f : 11f;
            b.caption = NewText(rt, "Caption", "", capSize, TextAlignmentOptions.Bottom, HudColors.Text).Style(Face.CondBold, capSize, null, 1f);
            Stretch(b.caption.rectTransform, 2f);
            b.caption.margin = new Vector4(0, 0, 0, 3);
            b.caption.overflowMode = TextOverflowModes.Ellipsis;
            b.caption.textWrappingMode = TextWrappingModes.NoWrap;

            bool top = b.look == Look.Grid;
            b.cost = CostRow.Create(rt, 12f, size < 50f ? 12f : 14f, TextAnchor.MiddleRight, true);
            var anchor = top ? new Vector2(1, 1) : new Vector2(1, 0);
            b.cost.Rect.anchorMin = b.cost.Rect.anchorMax = anchor;
            b.cost.Rect.pivot = anchor;
            b.cost.Rect.anchoredPosition = new Vector2(-3, top ? -3 : 3);
            var cf = b.cost.Rect.gameObject.AddComponent<ContentSizeFitter>();
            cf.horizontalFit = cf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var sw = NewRect("Cooldown", rt);
            Stretch(sw, 1f);
            b.sweep = sw.gameObject.AddComponent<Image>();
            b.sweep.sprite = Icons.White; b.sweep.type = Image.Type.Filled;
            b.sweep.fillMethod = Image.FillMethod.Radial360; b.sweep.fillOrigin = (int)Image.Origin360.Top; b.sweep.fillClockwise = false;
            b.sweep.color = new Color(0f, 0f, 0f, 0.62f); b.sweep.raycastTarget = false;
            b.sweepText = NewText(rt, "Seconds", "", size * 0.3f, TextAlignmentOptions.Center, HudColors.Text).Style(Face.CondBold, size * 0.3f);
            Stretch(b.sweepText.rectTransform);

            var lk = NewRect("Lock", rt);
            lk.anchorMin = lk.anchorMax = new Vector2(1, 1); lk.pivot = new Vector2(1, 1);
            lk.anchoredPosition = new Vector2(-3, -3); lk.sizeDelta = new Vector2(13, 13);
            b.lockIcon = lk.gameObject.AddComponent<Image>();
            b.lockIcon.sprite = Icons.Lock; b.lockIcon.color = HudColors.Dim; b.lockIcon.raycastTarget = false;

            b.key = KeyCap.Create(rt);
            b.badge = b.key.Rect.GetComponent<Image>();
            if (b.look == Look.Tool)
            {
                b.key.Rect.anchorMin = b.key.Rect.anchorMax = b.key.Rect.pivot = new Vector2(0.5f, 0);
                b.key.Rect.anchoredPosition = new Vector2(0, 4);
            }
            else
            {
                b.key.Rect.anchorMin = b.key.Rect.anchorMax = b.key.Rect.pivot = new Vector2(0, 1);
                b.key.Rect.anchoredPosition = new Vector2(3, -3);
            }
            b.Clear();
            return b;
        }

        /// <summary>An unused slot: a barely visible recessed outline that does nothing.</summary>
        public void Clear()
        {
            empty = true; OnClick = OnRightClick = null; Tip = null;
            icon.enabled = false; glow.enabled = false; key.Set(null); cost.Rect.gameObject.SetActive(false); caption.text = "";
            sweep.enabled = false; sweepText.text = ""; lockIcon.enabled = false;
            disabled = locked = armed = false; cooldown = 0f; flash = 0f;
            if (hover) { hover = false; Tooltip.Hide(this); }
            Apply();
        }

        public void Setup(Sprite sprite, string keyLabel, Func<TipData?> tip, Action click, string label = null)
        {
            empty = false; Tip = tip; OnClick = click;
            icon.enabled = sprite != null; icon.sprite = sprite; glow.enabled = sprite != null;
            key.Set(keyLabel);
            bool captioned = !string.IsNullOrEmpty(label) && sprite != null;
            caption.text = label == null ? "" : (look == Look.Grid ? label.ToUpperInvariant() : label);
            var ir = icon.rectTransform;
            switch (look)
            {
                case Look.Grid:
                    ir.offsetMin = new Vector2(10, captioned ? 22 : 8); ir.offsetMax = new Vector2(-10, -8);
                    break;
                case Look.Tool:
                    ir.offsetMin = new Vector2(6, 22); ir.offsetMax = new Vector2(-6, -5);
                    break;
                default:
                    bool small = ((RectTransform)transform).rect.width < 70f && !string.IsNullOrEmpty(keyLabel);
                    ir.offsetMin = new Vector2(4, captioned ? 20 : 4); ir.offsetMax = new Vector2(-4, small ? -15 : -4);
                    break;
            }
            caption.alignment = captioned ? TextAlignmentOptions.Bottom : TextAlignmentOptions.Center;
            Apply();
        }

        public void SetRight(Action a) => OnRightClick = a;

        public void SetCost(Cost? c, bool canSupplies, bool canManpower)
        {
            // on small buttons the cost gets a strip of its own instead of lying over the icon
            if (look == Look.Small && ((RectTransform)transform).rect.height < 90f && ((RectTransform)transform).rect.height > 60f && icon != null)
                icon.rectTransform.offsetMin = new Vector2(4, c.HasValue ? 19 : 4);
            cost.Rect.gameObject.SetActive(c.HasValue);
            if (c.HasValue) cost.Set(c.Value, canSupplies, canManpower);
        }

        /// <summary>Dimmed (can't afford), locked (greyed with a lock), or normal.</summary>
        public void SetState(bool isDisabled, bool isLocked)
        {
            disabled = isDisabled || isLocked; locked = isLocked;
            lockIcon.enabled = isLocked;
            Apply();
        }

        public void SetArmed(bool on) { armed = on; Apply(); }

        public void SetCooldown(float remaining, float total)
        {
            cooldown = remaining;
            sweep.enabled = remaining > 0f;
            sweep.fillAmount = total > 0f ? Mathf.Clamp01(remaining / total) : 0f;
            sweepText.text = remaining > 0f ? Mathf.CeilToInt(remaining).ToString() : "";
            Apply();
        }

        void Apply()
        {
            if (fill == null) return;
            if (empty)
            {
                fill.color = new Color(0f, 0f, 0f, 0.05f);
                border.color = new Color(1f, 1f, 1f, 0.018f);
                return;
            }
            bool dim = disabled || cooldown > 0f;
            var baseFill = dim ? HudColors.ButtonOff : down ? HudColors.ButtonDown : hover ? HudColors.ButtonHover : HudColors.Button;
            fill.color = baseFill;
            var edge = armed ? HudColors.Amber : hover && !dim ? new Color(1f, 1f, 1f, 0.16f) : new Color(1f, 1f, 1f, 0.05f);
            if (flash > 0f) edge = Color.Lerp(edge, HudColors.Amber, flash);
            border.color = edge;
            glow.color = new Color(1f, 0.95f, 0.8f, dim ? 0.05f : hover ? 0.30f : 0.17f);
            float bright = dim ? 0.38f : hover ? 1f : 0.93f;
            icon.color = dim ? new Color(1f, 1f, 1f, locked ? 0.28f : 0.38f) : new Color(bright, bright, bright, 1f);
            badge.color = new Color(0f, 0f, 0f, dim ? 0.4f : 0.62f);
            cost.SetIconTint(dim ? new Color(1f, 1f, 1f, 0.55f) : Color.white);
            caption.color = dim ? HudColors.Muted : hover ? Color.white : HudColors.Text;
            // hover lifts the icon a touch; pressed sinks everything by a pixel
            var ir = icon.rectTransform; var gr = glow.rectTransform;
            float lift = down && !dim ? -1f : hover && !dim ? 1.5f : 0f;
            float sc = down && !dim ? 0.97f : hover && !dim ? 1.05f : 1f;
            ir.localScale = gr.localScale = new Vector3(sc, sc, 1f);
            ir.anchoredPosition = gr.anchoredPosition = new Vector2(0f, lift);
        }

        void Update()
        {
            if (flash > 0f) { flash = Mathf.Max(0f, flash - Time.unscaledDeltaTime * 6f); Apply(); }
            if (hover && !empty && Time.unscaledTime >= nextTip)
            {
                nextTip = Time.unscaledTime + 0.2f;
                var t = Tip?.Invoke();
                if (t.HasValue) Tooltip.Show(this, t.Value); else Tooltip.Hide(this);
            }
        }

        void OnDisable() { hover = down = false; Tooltip.Hide(this); }
        void OnDestroy() => Tooltip.Hide(this);

        public void OnPointerEnter(PointerEventData e) { hover = true; nextTip = 0f; Apply(); }
        public void OnPointerExit(PointerEventData e) { hover = down = false; Tooltip.Hide(this); Apply(); }
        public void OnPointerDown(PointerEventData e) { down = true; Apply(); }
        public void OnPointerUp(PointerEventData e) { down = false; Apply(); }

        public void OnPointerClick(PointerEventData e)
        {
            if (empty) return;
            flash = 1f; Apply();
            if (e.button == PointerEventData.InputButton.Left) OnClick?.Invoke();
            else if (e.button == PointerEventData.InputButton.Right) OnRightClick?.Invoke();
        }

        /// <summary>Test hook: run the pressed flash and press look without a pointer.</summary>
        public void DebugPress() { down = true; flash = 1f; Apply(); }
    }

    /// <summary>A clickable row (multi-selection types): hover highlight and a click callback that sees the modifier keys.</summary>
    public class HudRow : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public Action<PointerEventData> OnClick;
        public Func<TipData?> Tip;
        public Image Highlight;
        bool hover;
        float next;

        public void OnPointerEnter(PointerEventData e) { hover = true; next = 0f; if (Highlight != null) Highlight.color = new Color(1f, 1f, 1f, 0.03f); }
        public void OnPointerExit(PointerEventData e) { hover = false; Tooltip.Hide(this); if (Highlight != null) Highlight.color = new Color(1f, 1f, 1f, 0.03f); }
        public void OnPointerClick(PointerEventData e) => OnClick?.Invoke(e);
        void OnDisable() { hover = false; Tooltip.Hide(this); }
        void Update()
        {
            if (!hover || Tip == null || Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.25f;
            var t = Tip();
            if (t.HasValue) Tooltip.Show(this, t.Value);
        }
    }

    /// <summary>Hover help for anything that isn't a button.</summary>
    public class HoverTip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Func<TipData?> Tip;
        bool hover;
        float next;
        public void OnPointerEnter(PointerEventData e) { hover = true; next = 0f; }
        public void OnPointerExit(PointerEventData e) { hover = false; Tooltip.Hide(this); }
        void OnDisable() { hover = false; Tooltip.Hide(this); }
        void Update()
        {
            if (!hover || Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.25f;
            var t = Tip?.Invoke();
            if (t.HasValue) Tooltip.Show(this, t.Value); else Tooltip.Hide(this);
        }
    }

    /// <summary>One shared tooltip that follows the pointer: name, key, cost, build time, description, why it is locked.</summary>
    public class Tooltip : MonoBehaviour
    {
        static Tooltip instance;
        object owner;
        RectTransform root;
        TMP_Text title, time, body, warn;
        KeyCap key;
        CostRow cost;

        public static Tooltip Create(Transform canvasRoot)
        {
            var go = new GameObject("Tooltip", typeof(RectTransform));
            go.transform.SetParent(canvasRoot, false);
            var t = go.AddComponent<Tooltip>();
            t.root = Surfaces.Panel(go.transform, "Panel", false, 0.985f);
            var rt = t.root;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 0); rt.pivot = new Vector2(0, 0);
            rt.sizeDelta = new Vector2(280, 0);
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(12, 12, 10, 10); v.spacing = 5;
            v.childControlWidth = v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            rt.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var head = NewRect("Head", rt);
            var hh = head.gameObject.AddComponent<HorizontalLayoutGroup>();
            hh.spacing = 8; hh.childAlignment = TextAnchor.MiddleLeft;
            hh.childControlWidth = hh.childControlHeight = true; hh.childForceExpandWidth = false; hh.childForceExpandHeight = false;
            t.title = NewText(head, "Title", "", 22, TextAlignmentOptions.Left, HudColors.Text).Style(Face.Display, 22);
            t.title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            t.key = KeyCap.Create(head);
            var kl = t.key.Rect.gameObject.AddComponent<LayoutElement>(); kl.preferredWidth = 20; kl.preferredHeight = 16;

            var row = NewRect("Row", rt);
            var rh = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            rh.spacing = 12; rh.childAlignment = TextAnchor.MiddleLeft;
            rh.childControlWidth = rh.childControlHeight = true; rh.childForceExpandWidth = false; rh.childForceExpandHeight = false;
            t.cost = CostRow.Create(row, 14f, 15f, TextAnchor.MiddleLeft);
            t.time = NewText(row, "Time", "", 14, TextAlignmentOptions.Left, HudColors.Dim).Style(Face.CondBold, 14);

            t.body = Wrapped(rt, "Body", 14, HudColors.Dim);
            t.warn = Wrapped(rt, "Warn", 14, HudColors.Red);
            go.SetActive(false);
            instance = t;
            return t;
        }

        static TMP_Text Wrapped(Transform parent, string name, float size, Color c)
        {
            var t = NewText(parent, name, "", size, TextAlignmentOptions.TopLeft, c).Style(Face.Body, size);
            t.textWrappingMode = TextWrappingModes.Normal;
            return t;
        }

        public static void Show(object owner, TipData d)
        {
            if (instance == null) return;
            var t = instance;
            t.owner = owner;
            t.title.text = d.Title;
            t.key.Set(d.Key);
            bool hasCost = d.Cost.HasValue && (d.Cost.Value.supplies > 0 || d.Cost.Value.manpower > 0);
            t.cost.Rect.gameObject.SetActive(hasCost);
            if (hasCost) t.cost.Set(d.Cost.Value, d.CanAffordSupplies, d.CanAffordManpower);
            t.time.gameObject.SetActive(d.Seconds > 0f);
            t.time.text = d.Seconds > 0f ? $"{d.Seconds:0}s" : "";
            t.cost.Rect.parent.gameObject.SetActive(hasCost || d.Seconds > 0f);
            t.body.gameObject.SetActive(!string.IsNullOrEmpty(d.Body));
            t.body.text = d.Body;
            t.warn.gameObject.SetActive(!string.IsNullOrEmpty(d.Warn));
            t.warn.text = d.Warn;
            t.gameObject.SetActive(true);
            t.Follow();
        }

        public static void Hide(object from)
        {
            if (instance == null || instance.owner != from) return;
            instance.owner = null;
            instance.gameObject.SetActive(false);
        }

        void LateUpdate() => Follow();

        void Follow()
        {
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse == null) return;
            Vector2 p = mouse.position.ReadValue();
            bool right = p.x > Screen.width * 0.5f, low = p.y < Screen.height * 0.5f;
            root.pivot = new Vector2(right ? 1f : 0f, low ? 0f : 1f);
            float scale = root.lossyScale.x > 0f ? root.lossyScale.x : 1f;
            root.position = new Vector3(p.x + (right ? -14f : 14f) * scale, p.y + (low ? 14f : -14f) * scale, 0f);
        }
    }

    /// <summary>Short messages above the minimap: fade in, stack of four, gone after about four seconds.</summary>
    public class EventFeed : MonoBehaviour
    {
        public enum Kind { Info, Warn, Alert }
        const float Life = 4f, Fade = 0.5f;
        const int Max = 4;

        static EventFeed instance;
        static Vector3 lastPos;
        static bool hasPos;

        class Item { public GameObject Go; public CanvasGroup Group; public float Born; public string Text; }
        readonly List<Item> items = new();
        RectTransform stack;

        public static EventFeed Create(Transform root, float y = 238f)
        {
            var go = new GameObject("EventFeed", typeof(RectTransform));
            go.transform.SetParent(root, false);
            var f = go.AddComponent<EventFeed>();
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 0);
            rt.anchoredPosition = new Vector2(8f, y);
            rt.sizeDelta = new Vector2(260f, 0f);
            var v = go.AddComponent<VerticalLayoutGroup>();
            v.spacing = 4; v.childAlignment = TextAnchor.LowerLeft;
            v.childControlWidth = v.childControlHeight = true; v.childForceExpandWidth = false; v.childForceExpandHeight = false;
            go.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            f.stack = rt;
            instance = f;
            return f;
        }

        void OnDestroy() { if (instance == this) { instance = null; hasPos = false; } }

        public static void Post(string text, Kind kind = Kind.Info, Vector3? at = null)
        {
            if (at.HasValue) { lastPos = at.Value; hasPos = true; }
            if (instance != null) instance.Add(text, kind);
        }

        /// <summary>Where Space should take the camera: the last event, otherwise the selection.</summary>
        public static bool JumpTarget(out Vector3 p)
        {
            p = lastPos;
            if (hasPos) return true;
            int n = 0; var c = Vector3.zero;
            foreach (var s in Selectable.All) if (s.IsSelected) { c += s.transform.position; n++; }
            if (n == 0) return false;
            p = c / n;
            return true;
        }

        void Add(string text, Kind kind)
        {
            foreach (var it in items)
                if (it.Text == text && Time.unscaledTime - it.Born < 1.5f) { it.Born = Time.unscaledTime; return; }
            while (items.Count >= Max) Drop(items[0]);

            var rt = Surfaces.Panel(stack, "Event", false);
            var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(9, 11, 5, 5); h.spacing = 7; h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = h.childControlHeight = true; h.childForceExpandWidth = h.childForceExpandHeight = false;
            var dot = NewRect("Dot", rt).gameObject.AddComponent<Image>();
            dot.sprite = RoundedR(3); dot.type = Image.Type.Sliced; dot.raycastTarget = false;
            dot.color = kind == Kind.Alert ? HudColors.Red : kind == Kind.Warn ? HudColors.Amber : HudColors.Dim;
            var le = dot.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = le.preferredHeight = 6;
            NewText(rt, "Text", text, 15, TextAlignmentOptions.Left, kind == Kind.Alert ? HudColors.Red : HudColors.Text).Style(Face.Cond, 15);
            var group = rt.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f; group.blocksRaycasts = false;
            items.Add(new Item { Go = rt.gameObject, Group = group, Born = Time.unscaledTime, Text = text });
        }

        void Drop(Item it)
        {
            items.Remove(it);
            Destroy(it.Go);
        }

        void Update()
        {
            for (int i = items.Count - 1; i >= 0; i--)
            {
                var it = items[i];
                float age = Time.unscaledTime - it.Born;
                if (age >= Life) { Drop(it); continue; }
                it.Group.alpha = Mathf.Min(age / 0.2f, 1f) * (age > Life - Fade ? (Life - age) / Fade : 1f);
            }
        }
    }
}
