using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace YellowFront.UI
{
    /// <summary>Small uGUI construction helpers shared by the HUD, menus and overlays.</summary>
    public static class UIKit
    {
        public static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            var module = go.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        public static Canvas NewCanvas(Transform parent, string name, int sortingOrder = 0)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            return canvas;
        }

        public static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        // ---- theme: solid slate panels, soft corners, one ember accent ----
        public static readonly Color Slate = new(0.075f, 0.078f, 0.09f);       // panel body
        public static readonly Color SlateDeep = new(0.045f, 0.047f, 0.056f);   // wells, inset areas
        public static readonly Color Raised = new(0.125f, 0.13f, 0.15f);        // buttons
        public static readonly Color RaisedHover = new(0.19f, 0.2f, 0.23f);
        public static readonly Color Ember = new(0.30f, 0.55f, 1f);            // accent
        public static readonly Color TextMain = new(0.96f, 0.97f, 0.98f);
        public static readonly Color TextDim = new(0.56f, 0.58f, 0.64f);
        public const string EmberHex = "#4d8cff";
        public const string GoodHex = "#7ddc9a";

        static Sprite rounded;
        /// <summary>A white rounded-rectangle sprite for 9-slicing, built once.</summary>
        public static Sprite Rounded
        {
            get
            {
                if (rounded != null) return rounded;
                const int n = 48; const float r = 16f;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float cx = Mathf.Clamp(x + 0.5f, r, n - r), cy = Mathf.Clamp(y + 0.5f, r, n - r);
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                        tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(r - d + 0.5f)));
                    }
                tex.Apply();
                rounded = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
                return rounded;
            }
        }

        /// <summary>Flat rectangle: overlays, rules, dividers.</summary>
        public static void AddBg(RectTransform rt, Color c, bool raycast)
        {
            var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.color = c;
            img.raycastTarget = raycast;
        }

        /// <summary>Solid rounded panel.</summary>
        public static UnityEngine.UI.Image AddPanel(RectTransform rt, Color c, bool raycast = true)
        {
            var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.sprite = Rounded; img.type = UnityEngine.UI.Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1.1f;
            img.color = c; img.raycastTarget = raycast;
            return img;
        }

        public static TMP_Text NewText(Transform parent, string name, string text, float size, TextAlignmentOptions align, Color color)
        {
            var rt = NewRect(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text; t.fontSize = size; t.alignment = align; t.color = color;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.richText = true;
            return t;
        }

        public static TMP_Text TopText(Transform parent, string name, float width)
        {
            var t = NewText(parent, name, "", 26, TextAlignmentOptions.Left, Color.white);
            var le = t.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            le.preferredWidth = width; le.preferredHeight = 54;
            return t;
        }

        public static void AddLayout(RectTransform rt, float height, float width = -1f)
        {
            var le = rt.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            le.preferredHeight = height;
            if (width > 0f) le.preferredWidth = width;
        }

        public static void Vertical(RectTransform rt, int pad, float spacing)
        {
            var v = rt.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            v.padding = new RectOffset(pad, pad, pad, pad);
            v.spacing = spacing;
            v.childControlWidth = true; v.childControlHeight = true;
            v.childForceExpandWidth = true; v.childForceExpandHeight = false;
        }

        public static void Fit(RectTransform rt)
        {
            var f = rt.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
            f.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
        }

        public static RectTransform NewRow(Transform parent, string name, float height)
        {
            var rt = NewRect(name, parent);
            var h = rt.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            h.spacing = 8;
            h.childControlWidth = true; h.childControlHeight = true;
            h.childForceExpandWidth = false; h.childForceExpandHeight = true;
            AddLayout(rt, height);
            return rt;
        }

        public static UnityEngine.UI.Button NewButton(Transform parent, string name, out TMP_Text label, float width, float height)
        {
            var rt = NewRect(name, parent);
            var img = AddPanel(rt, Color.white);
            var btn = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => YellowFront.Core.Sfx.PlayUI(YellowFront.Core.SfxKind.Click));
            var cb = btn.colors;
            cb.normalColor = Raised;
            cb.highlightedColor = RaisedHover;
            cb.pressedColor = SlateDeep;
            cb.selectedColor = cb.normalColor;   // a clicked button must not stay lit
            cb.disabledColor = new Color(0.09f, 0.095f, 0.105f);
            btn.colors = cb;
            AddLayout(rt, height, width);

            label = NewText(rt, "Label", name, 18, TextAlignmentOptions.Center, TextMain);
            label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            return btn;
        }

        public static void ClearChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) Object.Destroy(t.GetChild(i).gameObject);
        }
    }
}
