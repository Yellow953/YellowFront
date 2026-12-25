using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YellowFront.Core;
using static YellowFront.UI.UIKit;

namespace YellowFront.UI
{
    /// <summary>Full-screen overlay for victory, defeat and pause, with the volume sliders.</summary>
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
            AddBg(dim, new Color(0.02f, 0.022f, 0.03f, 0.78f), true);
            overlay = dim.gameObject;

            var panel = NewRect("Panel", dim);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(560, 0);
            AddPanel(panel, Slate);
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

            VolumeSlider(panel, "Effects", Sfx.Volume, v => Sfx.Volume = v);

            overlay.SetActive(false);
        }

        /// <summary>One row of the pause menu: a name, a slider and the level in percent.</summary>
        static void VolumeSlider(RectTransform parent, string name, float value, System.Action<float> set)
        {
            var row = NewRect(name + " volume", parent);
            AddLayout(row, 40f);

            var label = NewText(row, "Label", name, 24, TextAlignmentOptions.MidlineLeft, TextDim);
            Span(label.rectTransform, 0f, 0.26f);
            var percent = NewText(row, "Percent", "", 24, TextAlignmentOptions.MidlineRight, TextMain);
            Span(percent.rectTransform, 0.84f, 1f);

            var area = NewRect("Slider", row);
            Span(area, 0.28f, 0.81f);
            AddBg(area, Color.clear, true);                 // the whole row height can be clicked, not just the track

            var track = NewRect("Track", area);
            Bar(track, 8f);
            AddPanel(track, SlateDeep, false);
            var fillArea = NewRect("Fill Area", area);
            Bar(fillArea, 8f);
            var fill = Stretch(NewRect("Fill", fillArea));
            AddPanel(fill, Ember, false);
            var handleArea = NewRect("Handle Area", area);
            Stretch(handleArea);
            var handle = NewRect("Handle", handleArea);
            handle.sizeDelta = new Vector2(16f, -14f);
            var knob = AddPanel(handle, Color.white, false);

            var slider = area.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = knob;
            slider.minValue = 0f; slider.maxValue = 1f;
            slider.SetValueWithoutNotify(value);
            percent.text = $"{Mathf.RoundToInt(value * 100f)}%";
            slider.onValueChanged.AddListener(v =>
            {
                percent.text = $"{Mathf.RoundToInt(v * 100f)}%";
                set(v);
            });
        }

        /// <summary>A horizontal slice of the parent, full height.</summary>
        static void Span(RectTransform rt, float from, float to)
        {
            rt.anchorMin = new Vector2(from, 0f); rt.anchorMax = new Vector2(to, 1f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        /// <summary>A thin strip across the middle of the parent.</summary>
        static void Bar(RectTransform rt, float height)
        {
            rt.anchorMin = new Vector2(0f, 0.5f); rt.anchorMax = new Vector2(1f, 0.5f);
            rt.sizeDelta = new Vector2(0f, height);
            rt.anchoredPosition = Vector2.zero;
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
