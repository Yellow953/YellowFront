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

        static readonly Color Ink = new(0.07f, 0.06f, 0.03f);
        static readonly Color Selected = new(0.86f, 0.70f, 0.27f);
        static readonly Color Idle = new(0.13f, 0.15f, 0.12f);

        GameObject BuildSkirmish(RectTransform root)
        {
            var screen = Fill(NewRect("Skirmish", root));
            AddBg(screen, new Color(0f, 0f, 0f, 0.62f), true);

            var panel = Box(screen, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1760, 960));
            AddBg(panel, new Color(0.06f, 0.065f, 0.058f, 0.97f), true);
            foreach (var corner in new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 0), new Vector2(1, 1) })
                AddBg(Box(panel, "Tick", corner, Vector2.zero, new Vector2(18, 18)), Gold, false);

            var head = Text(panel, "SKIRMISH", 54, Gold, new Vector2(0, 1), new Vector2(40, -26), new Vector2(600, 66));
            head.fontStyle = FontStyles.Bold; head.characterSpacing = 10f;
            var sub = Text(panel, "CHOOSE THE BATTLEFIELD AND THE TERMS OF THE FIGHT", 18, Dim, new Vector2(1, 1), new Vector2(-40, -48), new Vector2(900, 30));
            sub.alignment = TextAlignmentOptions.Right; sub.characterSpacing = 6f;
            AddBg(Box(panel, "Rule", new Vector2(0, 1), new Vector2(40, -104), new Vector2(1680, 2)), Gold * 0.5f, false);

            for (int i = 0; i < Maps.Length; i++) Card(panel, i);
            tagline = Text(panel, "", 22, Pale, new Vector2(0, 1), new Vector2(40, -502), new Vector2(1680, 32));

            var forces = Group(panel, "FORCES", 40);
            Row(forces, 0, "Your side", MatchSettings.Sides, () => MatchSettings.Side, v => MatchSettings.Side = v);
            Row(forces, 1, "Enemy AI", new[] { "Easy", "Normal", "Hard" }, () => (int)Difficulty.Current, v => Difficulty.Current = (AIDifficulty)v);
            Row(forces, 2, "Starting army", MatchSettings.Armies, () => MatchSettings.Army, v => MatchSettings.Army = v);
            var rules = Group(panel, "RULES", 900);
            Row(rules, 0, "Starting resources", MatchSettings.Resources, () => MatchSettings.Resource, v => MatchSettings.Resource = v);
            Row(rules, 1, "Income", MatchSettings.Incomes, () => MatchSettings.Income, v => MatchSettings.Income = v);
            Row(rules, 2, "Fog of war", new[] { "Off", "On" }, () => MatchSettings.Fog ? 1 : 0, v => MatchSettings.Fog = v == 1);
            Row(rules, 3, "Commander abilities", new[] { "Off", "On" }, () => MatchSettings.Abilities ? 1 : 0, v => MatchSettings.Abilities = v == 1);

            var back = Button(panel, "BACK", 26, new Vector2(0, 0), new Vector2(40, 34), new Vector2(220, 72));
            back.onClick.AddListener(() => Show(title));
            summary = Text(panel, "", 22, Pale, new Vector2(0.5f, 0), new Vector2(0, 56), new Vector2(900, 34));
            summary.alignment = TextAlignmentOptions.Center;
            var play = Button(panel, "START BATTLE", 34, new Vector2(1, 0), new Vector2(-40, 34), new Vector2(400, 72));
            Tint(play, Selected);
            var playLabel = play.GetComponentInChildren<TMP_Text>();
            playLabel.color = Ink; playLabel.fontStyle = FontStyles.Bold; playLabel.characterSpacing = 6f;
            play.onClick.AddListener(() => SceneManager.LoadScene("Skirmish_" + Maps[Chosen].id));

            refresh.Add(() =>
            {
                tagline.text = Maps[Chosen].tagline;
                summary.text = $"{MatchSettings.Sides[MatchSettings.Side]} against {MatchSettings.Sides[1 - MatchSettings.Side]}  -  {Difficulty.Current} AI  -  {Maps[Chosen].title}";
            });
            return screen.gameObject;
        }

        static int Chosen => Mathf.Clamp(PlayerPrefs.GetInt("map", 0), 0, Maps.Length - 1);

        /// <summary>A battlefield picture to click; the chosen one gets a thick gold frame and a gold name plate.</summary>
        void Card(RectTransform panel, int i)
        {
            var frame = Box(panel, Maps[i].id, new Vector2(0, 1), new Vector2(40 + i * 570, -128), new Vector2(540, 362));
            var border = frame.gameObject.AddComponent<UnityEngine.UI.Image>();
            var button = frame.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.transition = UnityEngine.UI.Selectable.Transition.None;
            button.onClick.AddListener(() => { Sfx.PlayUI(SfxKind.Click); PlayerPrefs.SetInt("map", i); Show(skirmish); });

            var picture = Box(frame, "Picture", new Vector2(0.5f, 1), new Vector2(0, -5), new Vector2(530, 296));
            var image = picture.gameObject.AddComponent<UnityEngine.UI.RawImage>();
            image.texture = Resources.Load<Texture2D>("Menu/" + Maps[i].id);
            image.raycastTarget = false;

            var name = Text(frame, Maps[i].title, 30, Color.white, new Vector2(0, 0), new Vector2(20, 12), new Vector2(300, 40));
            name.fontStyle = FontStyles.Bold; name.characterSpacing = 8f;
            var date = Text(frame, Maps[i].date.ToUpper(), 18, Pale, new Vector2(1, 0), new Vector2(-20, 18), new Vector2(240, 30));
            date.alignment = TextAlignmentOptions.Right; date.characterSpacing = 4f;

            refresh.Add(() =>
            {
                bool on = Chosen == i;
                border.color = on ? Selected : new Color(0.14f, 0.16f, 0.13f);
                image.color = on ? Color.white : new Color(0.5f, 0.5f, 0.5f);
                name.color = date.color = on ? Ink : Pale;
            });
        }

        /// <summary>A boxed group of settings with a small gold heading.</summary>
        static RectTransform Group(RectTransform panel, string title, float x)
        {
            var box = Box(panel, title, new Vector2(0, 1), new Vector2(x, -556), new Vector2(820, 282));
            AddBg(box, new Color(0.085f, 0.095f, 0.085f, 0.95f), true);
            var heading = Text(box, title, 20, Gold, new Vector2(0, 1), new Vector2(22, -12), new Vector2(400, 28));
            heading.fontStyle = FontStyles.Bold; heading.characterSpacing = 8f;
            AddBg(Box(box, "Rule", new Vector2(0, 1), new Vector2(22, -46), new Vector2(776, 1)), Gold * 0.35f, false);
            return box;
        }

        /// <summary>One setting: its name and a joined strip of choices, the current one in gold.</summary>
        void Row(RectTransform box, int line, string label, string[] options, Func<int> get, Action<int> set)
        {
            float y = -60 - line * 54;
            var name = Text(box, label, 23, Pale, new Vector2(0, 1), new Vector2(22, y - 2), new Vector2(300, 46));
            name.alignment = TextAlignmentOptions.MidlineLeft;
            float width = 470f, seg = width / options.Length;
            for (int i = 0; i < options.Length; i++)
            {
                int value = i;
                var button = Button(box, options[i], 21, new Vector2(0, 1), new Vector2(326 + i * seg, y), new Vector2(seg - 3f, 46));
                var text = button.GetComponentInChildren<TMP_Text>();
                button.onClick.AddListener(() => { set(value); Show(skirmish); });
                refresh.Add(() =>
                {
                    bool on = get() == value;
                    Tint(button, on ? Selected : Idle);
                    text.color = on ? Ink : Pale;
                    text.fontStyle = on ? FontStyles.Bold : FontStyles.Normal;
                });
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
