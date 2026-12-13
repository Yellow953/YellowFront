using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using YellowFront.AI;
using YellowFront.Core;
using static YellowFront.UI.UIKit;

namespace YellowFront.UI
{
    /// <summary>Title screen over a wartime photograph, and the skirmish screen where a match is set up.</summary>
    public class MainMenu : MonoBehaviour
    {
        // scene names are Skirmish_<id>; the builder generates one per entry
        static readonly (string id, string title, string date, string tagline)[] Maps =
        {
            ("Kursk", "KURSK", "July 1943", "The great tank battle on the steppe: woods, wheat and a shelled village around Hill 252."),
            ("Moscow", "MOSCOW", "December 1941", "Snowbound streets at the gates of the capital. Tight lanes between the tenements."),
            ("Berlin", "BERLIN", "April 1945", "A shattered city under a smoke-filled sky, fought block by block to the Brandenburg Gate."),
        };

        static readonly Color Gold = new(0.92f, 0.76f, 0.32f);
        static readonly Color Pale = new(0.80f, 0.82f, 0.76f);
        static readonly Color Dim = new(0.60f, 0.63f, 0.58f);

        GameObject title, skirmish, controls;
        TMP_Text tagline, summary;
        readonly List<Action> refresh = new();

        void Start()
        {
            Time.timeScale = 1f;
            EnsureEventSystem();
            var root = (RectTransform)NewCanvas(transform, "MenuCanvas").transform;
            Backdrop(root);
            title = BuildTitle(root);
            skirmish = BuildSkirmish(root);
            controls = BuildControls(root);
            Show(title);
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) Show(title);
        }

        void Show(GameObject screen)
        {
            foreach (var s in new[] { title, skirmish, controls }) s.SetActive(s == screen);
            foreach (var r in refresh) r();
        }

        // ---------- title ----------

        /// <summary>The photograph behind every menu screen, cropped to fill any window shape.</summary>
        static void Backdrop(RectTransform root)
        {
            var tex = Resources.Load<Texture2D>("Menu/Title");
            if (tex == null) return;
            var rt = Fill(NewRect("Backdrop", root));
            var image = rt.gameObject.AddComponent<UnityEngine.UI.RawImage>();
            image.texture = tex;
            image.raycastTarget = false;
            var fit = rt.gameObject.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            fit.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = (float)tex.width / tex.height;
        }

        GameObject BuildTitle(RectTransform root)
        {
            var screen = Fill(NewRect("Title", root));

            var fade = Fill(NewRect("Fade", screen));
            fade.anchorMax = new Vector2(0.62f, 1f);
            var shade = fade.gameObject.AddComponent<UnityEngine.UI.RawImage>();
            shade.texture = Gradient();
            shade.color = new Color(0.02f, 0.025f, 0.02f, 0.94f);
            shade.raycastTarget = false;

            var name = Text(screen, "YELLOWFRONT", 118, Gold, new Vector2(0, 1), new Vector2(128, -150), new Vector2(1100, 140));
            name.fontStyle = FontStyles.Bold; name.characterSpacing = 4f;
            var rule = Box(screen, "Rule", new Vector2(0, 1), new Vector2(134, -300), new Vector2(560, 3));
            AddBg(rule, Gold * 0.85f, false);
            var sub = Text(screen, "THE EASTERN FRONT  1941 - 1945", 26, Pale, new Vector2(0, 1), new Vector2(134, -318), new Vector2(900, 40));
            sub.characterSpacing = 12f;

            var list = Box(screen, "Buttons", new Vector2(0, 0), new Vector2(128, 190), new Vector2(520, 0));
            Vertical(list, 0, 10);
            Fit(list);
            Entry(list, "SKIRMISH", () => Show(skirmish));
            Entry(list, "CONTROLS", () => Show(controls));
            Entry(list, "QUIT", Quit);
            return screen.gameObject;
        }

        /// <summary>A large plain menu line that lights up gold under the pointer.</summary>
        void Entry(Transform parent, string text, Action click)
        {
            var rt = NewRect(text, parent);
            var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            var button = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = img;
            var colours = button.colors;
            colours.normalColor = colours.selectedColor = new Color(Gold.r, Gold.g, Gold.b, 0f);
            colours.highlightedColor = new Color(Gold.r, Gold.g, Gold.b, 0.26f);
            colours.pressedColor = new Color(Gold.r, Gold.g, Gold.b, 0.4f);
            button.colors = colours;
            button.onClick.AddListener(() => { Sfx.PlayUI(SfxKind.Click); click(); });
            AddLayout(rt, 84f);
            var label = NewText(rt, "Label", text, 46, TextAlignmentOptions.Left, Color.white);
            Fill(label.rectTransform).offsetMin = new Vector2(24, 0);
            label.characterSpacing = 8f;
            var mark = Box(rt, "Mark", new Vector2(0, 0.5f), Vector2.zero, new Vector2(6, 54));
            AddBg(mark, Gold * 0.85f, false);
        }

        // ---------- skirmish setup ----------

        GameObject BuildSkirmish(RectTransform root)
        {
            var screen = Fill(NewRect("Skirmish", root));
            AddBg(screen, new Color(0f, 0f, 0f, 0.55f), true);

            var panel = Box(screen, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1680, 980));
            AddBg(panel, new Color(0.07f, 0.08f, 0.07f, 0.97f), true);

            var head = Text(panel, "SKIRMISH", 52, Gold, new Vector2(0, 1), new Vector2(60, -34), new Vector2(600, 64));
            head.fontStyle = FontStyles.Bold; head.characterSpacing = 8f;
            Text(panel, "Choose the battlefield and the terms of the fight", 22, Dim, new Vector2(0, 1), new Vector2(62, -96), new Vector2(900, 30));

            for (int i = 0; i < Maps.Length; i++) Card(panel, i);
            tagline = Text(panel, "", 22, Pale, new Vector2(0, 1), new Vector2(60, -498), new Vector2(1560, 32));
            var rule = Box(panel, "Rule", new Vector2(0, 1), new Vector2(60, -546), new Vector2(1560, 2));
            AddBg(rule, Gold * 0.45f, false);

            Row(panel, 0, 0, "Your side", MatchSettings.Sides, () => MatchSettings.Side, v => MatchSettings.Side = v);
            Row(panel, 0, 1, "Enemy AI", new[] { "Easy", "Normal", "Hard" }, () => (int)Difficulty.Current, v => Difficulty.Current = (AIDifficulty)v);
            Row(panel, 0, 2, "Starting army", MatchSettings.Armies, () => MatchSettings.Army, v => MatchSettings.Army = v);
            Row(panel, 1, 0, "Starting resources", MatchSettings.Resources, () => MatchSettings.Resource, v => MatchSettings.Resource = v);
            Row(panel, 1, 1, "Income", MatchSettings.Incomes, () => MatchSettings.Income, v => MatchSettings.Income = v);
            Row(panel, 1, 2, "Fog of war", new[] { "Off", "On" }, () => MatchSettings.Fog ? 1 : 0, v => MatchSettings.Fog = v == 1);
            Row(panel, 1, 3, "Commander abilities", new[] { "Off", "On" }, () => MatchSettings.Abilities ? 1 : 0, v => MatchSettings.Abilities = v == 1);

            var back = Button(panel, "BACK", 28, new Vector2(0, 0), new Vector2(60, 40), new Vector2(240, 76));
            back.onClick.AddListener(() => Show(title));
            summary = Text(panel, "", 22, Pale, new Vector2(0.5f, 0), new Vector2(0, 62), new Vector2(900, 34));
            summary.alignment = TextAlignmentOptions.Center;
            var play = Button(panel, "<b>START BATTLE</b>", 34, new Vector2(1, 0), new Vector2(-60, 40), new Vector2(360, 76));
            Tint(play, new Color(0.62f, 0.48f, 0.16f));
            play.onClick.AddListener(() => SceneManager.LoadScene("Skirmish_" + Maps[Chosen].id));

            refresh.Add(() =>
            {
                tagline.text = Maps[Chosen].tagline;
                summary.text = $"{MatchSettings.Sides[MatchSettings.Side]} against {MatchSettings.Sides[1 - MatchSettings.Side]}  -  {Difficulty.Current} AI";
            });
            return screen.gameObject;
        }

        static int Chosen => Mathf.Clamp(PlayerPrefs.GetInt("map", 0), 0, Maps.Length - 1);

        /// <summary>A battlefield picture to click; the chosen one gets a gold frame.</summary>
        void Card(RectTransform panel, int i)
        {
            var frame = Box(panel, Maps[i].id, new Vector2(0, 1), new Vector2(60 + i * 530, -140), new Vector2(500, 344));
            var border = frame.gameObject.AddComponent<UnityEngine.UI.Image>();
            var button = frame.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.transition = UnityEngine.UI.Selectable.Transition.None;
            button.onClick.AddListener(() => { Sfx.PlayUI(SfxKind.Click); PlayerPrefs.SetInt("map", i); Show(skirmish); });

            var picture = Box(frame, "Picture", new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(488, 274));
            var image = picture.gameObject.AddComponent<UnityEngine.UI.RawImage>();
            image.texture = Resources.Load<Texture2D>("Menu/" + Maps[i].id);
            image.raycastTarget = false;

            var name = Text(frame, Maps[i].title, 30, Color.white, new Vector2(0, 0), new Vector2(20, 14), new Vector2(300, 40));
            name.fontStyle = FontStyles.Bold; name.characterSpacing = 6f;
            var date = Text(frame, Maps[i].date, 20, Pale, new Vector2(1, 0), new Vector2(-20, 18), new Vector2(220, 30));
            date.alignment = TextAlignmentOptions.Right;

            refresh.Add(() =>
            {
                bool on = Chosen == i;
                border.color = on ? Gold : new Color(0.17f, 0.19f, 0.16f);
                image.color = on ? Color.white : new Color(0.55f, 0.55f, 0.55f);
                name.color = date.color = on ? new Color(0.08f, 0.07f, 0.04f) : Pale;
            });
        }

        /// <summary>One setting: its name and a strip of choices, the current one in gold.</summary>
        void Row(RectTransform panel, int column, int line, string label, string[] options, Func<int> get, Action<int> set)
        {
            float x = 60 + column * 800, y = -578 - line * 70;
            Text(panel, label, 24, Pale, new Vector2(0, 1), new Vector2(x, y - 12), new Vector2(280, 34));
            float width = (470f - (options.Length - 1) * 8f) / options.Length;
            for (int i = 0; i < options.Length; i++)
            {
                int value = i;
                var button = Button(panel, options[i], 21, new Vector2(0, 1), new Vector2(x + 290 + i * (width + 8f), y), new Vector2(width, 58));
                button.onClick.AddListener(() => { set(value); Show(skirmish); });
                refresh.Add(() => Tint(button, get() == value ? new Color(0.62f, 0.48f, 0.16f) : new Color(0.27f, 0.31f, 0.25f)));
            }
        }

        // ---------- controls ----------

        GameObject BuildControls(RectTransform root)
        {
            var screen = Fill(NewRect("Controls", root));
            AddBg(screen, new Color(0f, 0f, 0f, 0.55f), true);
            var panel = Box(screen, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980, 700));
            AddBg(panel, new Color(0.07f, 0.08f, 0.07f, 0.97f), true);
            var head = Text(panel, "CONTROLS", 46, Gold, new Vector2(0, 1), new Vector2(60, -34), new Vector2(600, 60));
            head.fontStyle = FontStyles.Bold; head.characterSpacing = 8f;

            var lines = new[]
            {
                ("Pan the view", "WASD, arrows or screen edge"), ("Zoom", "Scroll wheel"), ("Rotate", "Q and E, or middle-drag"),
                ("Select", "Left-click or drag a box"), ("Move, attack, set rally", "Right-click"), ("Attack-move", "A, then left-click"),
                ("Artillery / Recon / Reserves", "1 / 2 / 3"), ("Pause", "Esc or P"), ("Show or hide fog", "F3"),
            };
            for (int i = 0; i < lines.Length; i++)
            {
                Text(panel, lines[i].Item1, 24, Pale, new Vector2(0, 1), new Vector2(60, -130 - i * 50), new Vector2(400, 34));
                Text(panel, lines[i].Item2, 24, Color.white, new Vector2(0, 1), new Vector2(480, -130 - i * 50), new Vector2(460, 34));
            }
            var back = Button(panel, "BACK", 28, new Vector2(0.5f, 0), new Vector2(0, 34), new Vector2(240, 70));
            back.onClick.AddListener(() => Show(title));
            return screen.gameObject;
        }

        // ---------- helpers ----------

        static RectTransform Fill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        /// <summary>A rect pinned to one corner or edge of its parent, offset from it.</summary>
        static RectTransform Box(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rt = NewRect(name, parent);
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        static TMP_Text Text(Transform parent, string text, float size, Color colour, Vector2 anchor, Vector2 position, Vector2 box)
        {
            var label = NewText(parent, "Text", text, size, TextAlignmentOptions.Left, colour);
            var rt = label.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = box;
            return label;
        }

        static UnityEngine.UI.Button Button(Transform parent, string text, float size, Vector2 anchor, Vector2 position, Vector2 box)
        {
            var button = NewButton(parent, text, out var label, box.x, box.y);
            label.fontSize = size;
            var rt = (RectTransform)button.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = box;
            return button;
        }

        static void Tint(UnityEngine.UI.Button button, Color colour)
        {
            var colours = button.colors;
            colours.normalColor = colours.selectedColor = colour;
            colours.highlightedColor = colour * 1.3f;
            colours.pressedColor = colour * 0.8f;
            button.colors = colours;
        }

        /// <summary>Opaque at the left edge, clear at the right.</summary>
        static Texture2D Gradient()
        {
            var tex = new Texture2D(128, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < 128; i++)
            {
                float a = 1f - Mathf.SmoothStep(0f, 1f, i / 127f);
                tex.SetPixel(i, 0, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            return tex;
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
