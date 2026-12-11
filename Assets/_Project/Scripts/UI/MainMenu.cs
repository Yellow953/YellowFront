using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using static YellowFront.UI.UIKit;

namespace YellowFront.UI
{
    /// <summary>Title screen: pick a battlefield and difficulty over a picture of the chosen front.</summary>
    public class MainMenu : MonoBehaviour
    {
        // scene names are Skirmish_<id>; the builder generates one per entry
        static readonly (string id, string title, string tagline)[] Maps =
        {
            ("Kursk", "Kursk  -  July 1943", "The great tank battle on the steppe. Wheat, woods and a shelled village around Hill 252."),
            ("Moscow", "Moscow  -  December 1941", "Snowbound streets at the gates of the capital. Tight lanes between the tenements."),
            ("Berlin", "Berlin  -  April 1945", "A shattered city under a smoke-filled sky, fought block by block to the Brandenburg Gate."),
        };

        static readonly Color Gold = new(0.92f, 0.76f, 0.32f);

        int map;
        UnityEngine.UI.RawImage picture;
        TMP_Text tagline;

        void Start()
        {
            Time.timeScale = 1f;
            EnsureEventSystem();
            var root = (RectTransform)NewCanvas(transform, "MenuCanvas").transform;

            var bg = Stretch(NewRect("Background", root));
            picture = bg.gameObject.AddComponent<UnityEngine.UI.RawImage>();
            var fit = bg.gameObject.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            fit.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 16f / 9f;

            // a dark column down the left so the text reads against any picture
            var shade = NewRect("Shade", root);
            shade.anchorMin = Vector2.zero; shade.anchorMax = new Vector2(0, 1); shade.pivot = new Vector2(0, 0.5f);
            shade.sizeDelta = new Vector2(760, 0);
            AddBg(shade, new Color(0.04f, 0.045f, 0.035f, 0.84f), true);
            var edge = NewRect("Edge", shade);
            edge.anchorMin = new Vector2(1, 0); edge.anchorMax = Vector2.one; edge.pivot = new Vector2(1, 0.5f);
            edge.sizeDelta = new Vector2(3, 0);
            AddBg(edge, Gold * 0.8f, false);

            var col = NewRect("Column", shade);
            col.anchorMin = col.anchorMax = col.pivot = new Vector2(0.5f, 0.5f);
            col.anchoredPosition = new Vector2(0, 60);
            col.sizeDelta = new Vector2(620, 0);
            Vertical(col, 0, 16);
            Fit(col);

            var title = NewText(col, "Title", "YELLOWFRONT", 74, TextAlignmentOptions.Left, Gold);
            title.fontStyle = FontStyles.Bold;
            AddLayout(title.rectTransform, 108f);
            var sub = NewText(col, "Subtitle", "Eastern Front  -  Germany against the Soviet Union", 26, TextAlignmentOptions.Left, new Color(0.8f, 0.82f, 0.76f));
            AddLayout(sub.rectTransform, 40f);
            AddLayout(NewRect("Gap", col), 24f);

            var mapButton = NewButton(col, "Map", out var ml, 0f, 66f);
            ml.fontSize = 28;
            map = Mathf.Clamp(PlayerPrefs.GetInt("map", 0), 0, Maps.Length - 1);
            tagline = NewText(col, "Tagline", "", 20, TextAlignmentOptions.TopLeft, new Color(0.72f, 0.74f, 0.7f));
            tagline.textWrappingMode = TextWrappingModes.Normal;
            AddLayout(tagline.rectTransform, 60f);
            mapButton.onClick.AddListener(() =>
            {
                map = (map + 1) % Maps.Length;
                PlayerPrefs.SetInt("map", map);
                ShowMap(ml);
            });
            ShowMap(ml);

            var diff = NewButton(col, "Difficulty", out var dl, 0f, 66f);
            dl.fontSize = 28;
            void RefreshDifficulty() => dl.text = $"Enemy AI: <b>{YellowFront.AI.Difficulty.Current}</b>";
            RefreshDifficulty();
            diff.onClick.AddListener(() =>
            {
                YellowFront.AI.Difficulty.Current = (YellowFront.AI.AIDifficulty)(((int)YellowFront.AI.Difficulty.Current + 1) % 3);
                RefreshDifficulty();
            });

            AddLayout(NewRect("Gap2", col), 12f);
            var play = NewButton(col, "Play", out var pl, 0f, 84f);
            pl.fontSize = 36; pl.text = "<b>TO BATTLE</b>";
            play.onClick.AddListener(() => SceneManager.LoadScene("Skirmish_" + Maps[map].id));

            var quit = NewButton(col, "Quit", out var ql, 0f, 60f);
            ql.fontSize = 28; ql.text = "Quit";
            quit.onClick.AddListener(Quit);

            var help = NewText(shade, "Controls",
                "WASD / arrows / screen edge: pan    Scroll: zoom    Q / E: rotate\n" +
                "Left-click / drag: select    Right-click: move, attack, rally\n" +
                "A + left-click: attack-move    Esc or P: pause\n" +
                "1 artillery    2 reconnaissance    3 reserves",
                18, TextAlignmentOptions.Center, new Color(0.62f, 0.65f, 0.6f));
            help.rectTransform.anchorMin = help.rectTransform.anchorMax = help.rectTransform.pivot = new Vector2(0.5f, 0);
            help.rectTransform.anchoredPosition = new Vector2(0, 28);
            help.rectTransform.sizeDelta = new Vector2(700, 120);
        }

        void ShowMap(TMP_Text label)
        {
            label.text = $"Battlefield: <b>{Maps[map].title}</b>";
            tagline.text = Maps[map].tagline;
            var tex = Resources.Load<Texture2D>("Menu/" + Maps[map].id);
            picture.texture = tex;
            picture.color = tex != null ? Color.white : new Color(0.09f, 0.1f, 0.08f);
        }

        static RectTransform Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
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
