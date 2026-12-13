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

        static readonly System.Collections.Generic.Dictionary<string, Sprite> sprites = new();

        /// <summary>A nine-sliced frame from Resources/UI (made by Tools/Terrain/gen_ui.py).</summary>
        static Sprite Frame(string name, int border)
        {
            if (sprites.TryGetValue(name, out var s) && s != null) return s;
            var tex = Resources.Load<Texture2D>("UI/" + name);
            if (tex == null) return null;
            tex.wrapMode = TextureWrapMode.Clamp;
            return sprites[name] = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0,
                                                 SpriteMeshType.FullRect, Vector4.one * border);
        }

        static void Skin(UnityEngine.UI.Image img, Sprite frame)
        {
            img.sprite = frame;
            img.type = UnityEngine.UI.Image.Type.Tiled;
        }

        public static void AddBg(RectTransform rt, Color c, bool raycast)
        {
            var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.color = c;
            // the dark, solid backgrounds are the command bar and its panels: give those the metal frame
            var frame = c.a > 0.8f && c.maxColorComponent < 0.15f ? Frame("Panel", 24) : null;
            if (frame != null) { Skin(img, frame); img.color = new Color(1f, 1f, 1f, c.a > 0.9f ? 1f : 0.97f); }
            img.raycastTarget = raycast;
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
            var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.color = Color.white;
            var face = Frame("Button", 8);
            if (face != null) Skin(img, face);
            var btn = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => YellowFront.Core.Sfx.PlayUI(YellowFront.Core.SfxKind.Click));
            var cb = btn.colors;
            cb.normalColor = new Color(0.34f, 0.39f, 0.3f);
            cb.highlightedColor = new Color(0.48f, 0.55f, 0.4f);
            cb.pressedColor = new Color(0.24f, 0.28f, 0.22f);
            cb.selectedColor = cb.normalColor;   // a clicked button must not stay lit
            cb.disabledColor = new Color(0.24f, 0.24f, 0.23f, 0.95f);
            btn.colors = cb;
            AddLayout(rt, height, width);

            label = NewText(rt, "Label", name, 18, TextAlignmentOptions.Center, Color.white);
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
