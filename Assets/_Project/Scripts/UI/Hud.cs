using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using YellowFront.Buildings;
using YellowFront.Core;
using YellowFront.Economy;
using YellowFront.Units;

namespace YellowFront.UI
{
    /// <summary>
    /// In-game HUD (uGUI, built in code): resource bar, build menu, and a selection panel with unit production.
    /// Structural UI is rebuilt only when the selection or queue changes so buttons are never destroyed mid-click.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        [SerializeField] BuildingData[] buildMenu;
        [SerializeField] SelectionManager selection;

        static readonly Color Panel = new(0.07f, 0.08f, 0.09f, 0.88f);
        static readonly Color Accent = new(0.85f, 0.7f, 0.3f);

        int team;
        TMP_Text manpowerText, materielText, sectorText, hintText, titleText, infoText;
        RectTransform selPanel, prodRow, queueRow;

        class BuildButton { public UnityEngine.UI.Button Btn; public TMP_Text Label; public BuildingData Data; }
        class ProdButton { public UnityEngine.UI.Button Btn; public TMP_Text Label; public UnitData Unit; }
        readonly List<BuildButton> buildButtons = new();
        readonly List<ProdButton> prodButtons = new();
        readonly List<TMP_Text> queueLabels = new();

        Building current;
        int selectionHash = int.MinValue;
        float nextTick;

        void Start()
        {
            team = GameContext.Instance.PlayerTeam;
            if (selection == null) selection = FindAnyObjectByType<SelectionManager>();
            EnsureEventSystem();
            BuildUI();
        }

        void Update()
        {
            if (Time.unscaledTime < nextTick) return;
            nextTick = Time.unscaledTime + 0.1f;
            Refresh();
        }

        // ---------- refresh ----------

        void Refresh()
        {
            var eco = EconomyManager.Instance;
            var inc = eco.IncomePerSecond(team);
            manpowerText.text = $"Manpower  <b>{eco.Manpower(team)}</b>  <size=70%><color=#9fd69f>+{inc.x:0.0}/s</color></size>";
            materielText.text = $"Materiel  <b>{eco.Materiel(team)}</b>  <size=70%><color=#9fd69f>+{inc.y:0.0}/s</color></size>";

            int owned = 0;
            foreach (var s in Sector.All) if (s.Owner == team) owned++;
            sectorText.text = $"Sectors  <b>{owned}/{Sector.All.Count}</b>";

            foreach (var b in buildButtons)
                b.Btn.interactable = eco.CanAfford(team, b.Data.cost);

            var placer = BuildPlacer.Instance;
            bool placing = placer != null && placer.IsPlacing;
            bool amove = selection.AttackMoveArmed;
            hintText.gameObject.SetActive(placing || amove);
            if (amove) hintText.text = "Attack-move: left-click destination   Right-click / Esc: cancel";
            else if (placing)
            {
                string r = placer.Reason;
                hintText.text = (r.Length > 0 ? $"<color=#ff8a80>{r}</color>   |   " : "") + "Left-click: place   Right-click / Esc: cancel";
            }

            RefreshSelection(eco);
        }

        void RefreshSelection(EconomyManager eco)
        {
            var sel = selection.Selected;
            int hash = sel.Count;
            foreach (var s in sel) hash = hash * 31 + s.GetHashCode();
            if (hash != selectionHash)
            {
                selectionHash = hash;
                RebuildSelectionPanel(sel);
            }

            selPanel.gameObject.SetActive(sel.Count > 0);
            if (sel.Count == 0) return;

            if (current != null)
            {
                titleText.text = $"<b>{current.Data.displayName}</b>   <size=70%>HP {current.Health.Current:0}/{current.Health.Max:0}</size>";
                infoText.text = "Right-click ground to set rally point";
                foreach (var p in prodButtons)
                    p.Btn.interactable = current.Queue.Count < Building.MaxQueue && eco.CanAfford(team, p.Unit.cost);
                if (queueLabels.Count != current.Queue.Count) RebuildQueueRow();
                for (int i = 0; i < queueLabels.Count && i < current.Queue.Count; i++)
                {
                    var q = current.Queue[i];
                    string pct = i == 0 ? $" {current.FrontProgress * 100f:0}%" : "";
                    queueLabels[i].text = $"{q.Unit.displayName}{pct}";
                }
            }
            else
            {
                var counts = new SortedDictionary<string, int>();
                Unit single = null;
                foreach (var s in sel)
                {
                    var u = s.GetComponent<Unit>();
                    if (u == null) continue;
                    single = u;
                    counts[u.Data.displayName] = counts.TryGetValue(u.Data.displayName, out int n) ? n + 1 : 1;
                }
                titleText.text = $"<b>{sel.Count} selected</b>";
                var sb = new StringBuilder();
                foreach (var kv in counts) sb.Append($"{kv.Key} x{kv.Value}   ");
                if (sel.Count == 1 && single != null) sb.Append($"HP {single.Health.Current:0}/{single.Health.Max:0}");
                infoText.text = sb.ToString();
            }
        }

        void RebuildSelectionPanel(IReadOnlyList<Selectable> sel)
        {
            current = null;
            if (sel.Count == 1) current = sel[0].GetComponent<Building>();

            ClearChildren(prodRow);
            ClearChildren(queueRow);
            prodButtons.Clear();
            queueLabels.Clear();
            prodRow.gameObject.SetActive(current != null);
            queueRow.gameObject.SetActive(current != null);
            if (current == null) return;

            current.QueueChanged -= RebuildQueueRow; // avoid double subscription
            current.QueueChanged += RebuildQueueRow;

            foreach (var unit in current.Data.produces)
            {
                var u = unit;
                var btn = NewButton(prodRow, u.displayName, out var label, 150f, 58f);
                label.fontSize = 18;
                label.text = $"<b>{u.displayName}</b>\n<size=75%>{u.cost}  {u.buildTime:0}s</size>";
                var b = current;
                btn.onClick.AddListener(() => { if (b != null) b.Enqueue(u); });
                prodButtons.Add(new ProdButton { Btn = btn, Label = label, Unit = u });
            }
            RebuildQueueRow();
        }

        void RebuildQueueRow()
        {
            if (current == null) return;
            ClearChildren(queueRow);
            queueLabels.Clear();
            for (int i = 0; i < current.Queue.Count; i++)
            {
                int index = i;
                var b = current;
                var btn = NewButton(queueRow, "Q" + i, out var label, 130f, 34f);
                label.fontSize = 15;
                btn.onClick.AddListener(() => { if (b != null) b.CancelAt(index); }); // click to cancel + refund
                queueLabels.Add(label);
            }
        }

        // ---------- construction ----------

        void BuildUI()
        {
            var canvasGo = new GameObject("HudCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            var root = (RectTransform)canvasGo.transform;

            // Top resource bar
            var top = NewRect("TopBar", root);
            top.anchorMin = new Vector2(0, 1); top.anchorMax = new Vector2(1, 1); top.pivot = new Vector2(0.5f, 1);
            top.sizeDelta = new Vector2(0, 54);
            AddBg(top, Panel, true);
            var hlg = top.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(24, 24, 0, 0);
            hlg.spacing = 48;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true; hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false; hlg.childForceExpandHeight = false;
            manpowerText = TopText(top, "Manpower", 330);
            materielText = TopText(top, "Materiel", 330);
            sectorText = TopText(top, "Sectors", 200);

            // Build menu (bottom-left)
            var bm = NewRect("BuildMenu", root);
            bm.anchorMin = bm.anchorMax = bm.pivot = Vector2.zero;
            bm.anchoredPosition = new Vector2(20, 20);
            bm.sizeDelta = new Vector2(280, 0);
            AddBg(bm, Panel, true);
            Vertical(bm, 8, 6);
            Fit(bm);
            var header = NewText(bm, "Header", "BUILD", 20, TextAlignmentOptions.Left, Accent);
            AddLayout(header.rectTransform, 28f);
            var faction = GameContext.Instance.FactionOf(team);
            foreach (var d in buildMenu)
            {
                if (d == null || d.isHQ || d.faction != faction) continue;
                var data = d;
                var btn = NewButton(bm, d.displayName, out var label, 0f, 54f);
                label.fontSize = 18;
                label.text = $"<b>{d.displayName}</b>\n<size=75%>{d.cost}</size>";
                btn.onClick.AddListener(() => BuildPlacer.Instance.Begin(data));
                buildButtons.Add(new BuildButton { Btn = btn, Label = label, Data = d });
            }

            // Selection panel (bottom-center)
            selPanel = NewRect("SelectionPanel", root);
            selPanel.anchorMin = selPanel.anchorMax = new Vector2(0.5f, 0); selPanel.pivot = new Vector2(0.5f, 0);
            selPanel.anchoredPosition = new Vector2(0, 20);
            selPanel.sizeDelta = new Vector2(700, 0);
            AddBg(selPanel, Panel, true);
            Vertical(selPanel, 10, 6);
            Fit(selPanel);
            titleText = NewText(selPanel, "Title", "", 22, TextAlignmentOptions.Left, Color.white);
            AddLayout(titleText.rectTransform, 30f);
            infoText = NewText(selPanel, "Info", "", 17, TextAlignmentOptions.Left, new Color(0.75f, 0.78f, 0.8f));
            AddLayout(infoText.rectTransform, 24f);
            prodRow = NewRow(selPanel, "ProductionRow", 58f);
            queueRow = NewRow(selPanel, "QueueRow", 34f);
            selPanel.gameObject.SetActive(false);

            // Placement hint
            hintText = NewText(root, "PlacementHint", "", 22, TextAlignmentOptions.Center, Color.white);
            hintText.rectTransform.anchorMin = hintText.rectTransform.anchorMax = new Vector2(0.5f, 0);
            hintText.rectTransform.pivot = new Vector2(0.5f, 0);
            hintText.rectTransform.anchoredPosition = new Vector2(0, 230);
            hintText.rectTransform.sizeDelta = new Vector2(900, 36);
            hintText.gameObject.SetActive(false);
        }

        static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            var module = go.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        // ---------- small uGUI helpers ----------

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void AddBg(RectTransform rt, Color c, bool raycast)
        {
            var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.color = c;
            img.raycastTarget = raycast;
        }

        static TMP_Text NewText(Transform parent, string name, string text, float size, TextAlignmentOptions align, Color color)
        {
            var rt = NewRect(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text; t.fontSize = size; t.alignment = align; t.color = color;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.richText = true;
            return t;
        }

        static TMP_Text TopText(Transform parent, string name, float width)
        {
            var t = NewText(parent, name, "", 26, TextAlignmentOptions.Left, Color.white);
            var le = t.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            le.preferredWidth = width; le.preferredHeight = 54;
            return t;
        }

        static void AddLayout(RectTransform rt, float height, float width = -1f)
        {
            var le = rt.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            le.preferredHeight = height;
            if (width > 0f) le.preferredWidth = width;
        }

        static void Vertical(RectTransform rt, int pad, float spacing)
        {
            var v = rt.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            v.padding = new RectOffset(pad, pad, pad, pad);
            v.spacing = spacing;
            v.childControlWidth = true; v.childControlHeight = true;
            v.childForceExpandWidth = true; v.childForceExpandHeight = false;
        }

        static void Fit(RectTransform rt)
        {
            var f = rt.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
            f.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
        }

        static RectTransform NewRow(Transform parent, string name, float height)
        {
            var rt = NewRect(name, parent);
            var h = rt.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            h.spacing = 8;
            h.childControlWidth = true; h.childControlHeight = true;
            h.childForceExpandWidth = false; h.childForceExpandHeight = true;
            AddLayout(rt, height);
            return rt;
        }

        static UnityEngine.UI.Button NewButton(Transform parent, string name, out TMP_Text label, float width, float height)
        {
            var rt = NewRect(name, parent);
            var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.color = Color.white;
            var btn = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.normalColor = new Color(0.22f, 0.27f, 0.22f);
            cb.highlightedColor = new Color(0.32f, 0.4f, 0.3f);
            cb.pressedColor = new Color(0.16f, 0.2f, 0.16f);
            cb.disabledColor = new Color(0.14f, 0.14f, 0.14f, 0.9f);
            btn.colors = cb;
            AddLayout(rt, height, width);

            label = NewText(rt, "Label", name, 18, TextAlignmentOptions.Center, Color.white);
            label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            return btn;
        }

        static void ClearChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) Destroy(t.GetChild(i).gameObject);
        }
    }
}
