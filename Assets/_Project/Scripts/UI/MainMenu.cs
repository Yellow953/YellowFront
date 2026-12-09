using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using static YellowFront.UI.UIKit;

namespace YellowFront.UI
{
    /// <summary>Title screen with a skirmish button and a controls cheat sheet.</summary>
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] string skirmishScene = "Skirmish";

        void Start()
        {
            Time.timeScale = 1f;
            EnsureEventSystem();
            var root = (RectTransform)NewCanvas(transform, "MenuCanvas").transform;

            var bg = NewRect("Background", root);
            bg.anchorMin = Vector2.zero; bg.anchorMax = Vector2.one;
            bg.offsetMin = bg.offsetMax = Vector2.zero;
            AddBg(bg, new Color(0.09f, 0.1f, 0.08f, 1f), true);

            var col = NewRect("Column", root);
            col.anchorMin = col.anchorMax = col.pivot = new Vector2(0.5f, 0.5f);
            col.sizeDelta = new Vector2(620, 0);
            Vertical(col, 0, 16);
            Fit(col);

            var title = NewText(col, "Title", "YELLOWFRONT", 110, TextAlignmentOptions.Center, new Color(0.9f, 0.75f, 0.3f));
            AddLayout(title.rectTransform, 130f);
            var sub = NewText(col, "Subtitle", "Eastern Front  -  USSR vs Germany", 30, TextAlignmentOptions.Center, new Color(0.75f, 0.78f, 0.75f));
            AddLayout(sub.rectTransform, 50f);
            var gap = NewRect("Gap", col); AddLayout(gap, 30f);

            var diff = NewButton(col, "Difficulty", out var dl, 0f, 60f);
            dl.fontSize = 28;
            void RefreshDifficulty() => dl.text = $"Enemy AI: <b>{YellowFront.AI.Difficulty.Current}</b>  (click to change)";
            RefreshDifficulty();
            diff.onClick.AddListener(() =>
            {
                YellowFront.AI.Difficulty.Current = (YellowFront.AI.AIDifficulty)(((int)YellowFront.AI.Difficulty.Current + 1) % 3);
                RefreshDifficulty();
            });

            var play = NewButton(col, "Play", out var pl, 0f, 76f);
            pl.fontSize = 34; pl.text = "Skirmish vs AI";
            play.onClick.AddListener(() => SceneManager.LoadScene(skirmishScene));

            var quit = NewButton(col, "Quit", out var ql, 0f, 76f);
            ql.fontSize = 34; ql.text = "Quit";
            quit.onClick.AddListener(Quit);

            var help = NewText(root, "Controls",
                "<b>Controls</b>\n" +
                "WASD / screen edge: pan    Scroll: zoom    Q / E or middle-drag: rotate\n" +
                "Left-click / drag: select    Shift: add to selection\n" +
                "Right-click: move / attack / set rally point    A + left-click: attack-move\n" +
                "Esc or P: pause",
                20, TextAlignmentOptions.Center, new Color(0.65f, 0.68f, 0.65f));
            help.textWrappingMode = TextWrappingModes.Normal;
            help.rectTransform.anchorMin = new Vector2(0.5f, 0); help.rectTransform.anchorMax = new Vector2(0.5f, 0);
            help.rectTransform.pivot = new Vector2(0.5f, 0);
            help.rectTransform.anchoredPosition = new Vector2(0, 40);
            help.rectTransform.sizeDelta = new Vector2(1500, 130);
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
