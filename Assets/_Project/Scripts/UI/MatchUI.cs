using TMPro;
using UnityEngine;
using YellowFront.Core;
using static YellowFront.UI.UIKit;

namespace YellowFront.UI
{
    /// <summary>Full-screen overlay for victory, defeat and pause.</summary>
    public class MatchUI : MonoBehaviour
    {
        GameObject overlay;
        TMP_Text title, subtitle;
        GameObject resumeButton;
        string shown = "";

        void Start()
        {
            EnsureEventSystem();
            var canvas = NewCanvas(transform, "MatchCanvas", 100);
            var root = (RectTransform)canvas.transform;

            var dim = NewRect("Overlay", root);
            dim.anchorMin = Vector2.zero; dim.anchorMax = Vector2.one;
            dim.offsetMin = dim.offsetMax = Vector2.zero;
            AddBg(dim, new Color(0f, 0f, 0f, 0.65f), true);
            overlay = dim.gameObject;

            var panel = NewRect("Panel", dim);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(560, 0);
            AddBg(panel, new Color(0.07f, 0.08f, 0.09f, 0.95f), true);
            Vertical(panel, 28, 14);
            Fit(panel);

            title = NewText(panel, "Title", "", 64, TextAlignmentOptions.Center, Color.white);
            AddLayout(title.rectTransform, 84f);
            subtitle = NewText(panel, "Subtitle", "", 26, TextAlignmentOptions.Center, new Color(0.8f, 0.82f, 0.85f));
            AddLayout(subtitle.rectTransform, 40f);

            var resume = NewButton(panel, "Resume", out var rl, 0f, 60f);
            rl.fontSize = 26; rl.text = "Resume";
            resume.onClick.AddListener(() => MatchManager.Instance.SetPaused(false));
            resumeButton = resume.gameObject;

            var restart = NewButton(panel, "Restart", out var rsl, 0f, 60f);
            rsl.fontSize = 26; rsl.text = "Restart match";
            restart.onClick.AddListener(() => MatchManager.Instance.Restart());

            var menu = NewButton(panel, "Menu", out var ml, 0f, 60f);
            ml.fontSize = 26; ml.text = "Main menu";
            menu.onClick.AddListener(() => MatchManager.Instance.ToMenu());

            overlay.SetActive(false);
        }

        void Update()
        {
            var m = MatchManager.Instance;
            if (m == null || overlay == null) return;
            bool show = m.Current != MatchManager.State.Playing || m.Paused;
            if (overlay.activeSelf != show) overlay.SetActive(show);
            if (!show) return;

            int sec = Mathf.FloorToInt(m.Elapsed);
            string time = $"{sec / 60}:{sec % 60:00}";
            string key = $"{m.Current}{m.Paused}{time}";
            if (key == shown) return;
            shown = key;

            switch (m.Current)
            {
                case MatchManager.State.Won:
                    title.text = "VICTORY"; title.color = new Color(0.45f, 0.9f, 0.45f);
                    subtitle.text = $"Enemy headquarters destroyed  -  {time}";
                    break;
                case MatchManager.State.Lost:
                    title.text = "DEFEAT"; title.color = new Color(0.95f, 0.35f, 0.3f);
                    subtitle.text = $"Your headquarters was destroyed  -  {time}";
                    break;
                default:
                    title.text = "PAUSED"; title.color = Color.white;
                    subtitle.text = $"Match time {time}";
                    break;
            }
            resumeButton.SetActive(m.Current == MatchManager.State.Playing && m.Paused);
        }
    }
}
