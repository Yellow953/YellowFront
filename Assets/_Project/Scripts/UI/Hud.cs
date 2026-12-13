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
using static YellowFront.UI.UIKit;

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
        TMP_Text manpowerText, materielText, supplyText, sectorText, timeText, warningText, hintText, titleText, infoText;
        RectTransform selPanel, prodRow, queueRow;

        class BuildButton { public UnityEngine.UI.Button Btn; public TMP_Text Label; public BuildingData Data; }
        class ProdButton { public UnityEngine.UI.Button Btn; public TMP_Text Label; public UnitData Unit; }
        readonly List<BuildButton> buildButtons = new();
        class AbilityButton { public UnityEngine.UI.Button Btn; public TMP_Text Label; public AbilityKind Kind; }
        readonly List<AbilityButton> abilityButtons = new();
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
            string supplyColor = eco.Supply(team) < 20 ? "#ff8a80" : "#ffffff";
            supplyText.text = $"Supply  <b><color={supplyColor}>{eco.Supply(team)}</color></b>  <size=70%><color=#9fd69f>+{inc.z:0.0}/s</color></size>";

            // Warn when the army is running dry
            int noAmmo = 0, noFuel = 0;
            foreach (var u in Unit.All)
            {
                if (u.Team != team) continue;
                var s = u.GetComponent<UnitSupply>();
                if (s == null) continue;
                if (!s.HasAmmo) noAmmo++;
                if (!s.HasFuel) noFuel++;
            }
            warningText.gameObject.SetActive(noAmmo + noFuel > 0);
            if (noAmmo + noFuel > 0)
            {
                string w = (noAmmo > 0 ? $"{noAmmo} out of ammo" : "") + (noAmmo > 0 && noFuel > 0 ? ", " : "") + (noFuel > 0 ? $"{noFuel} out of fuel" : "");
                warningText.text = $"Supply warning: {w}. Move them near the HQ, a Supply Depot or a Supply Truck.";
            }

            int owned = 0;
            foreach (var s in Sector.All) if (s.Owner == team) owned++;
            sectorText.text = $"Sectors  <b>{owned}/{Sector.All.Count}</b>";

            if (MatchManager.Instance != null)
            {
                int sec = Mathf.FloorToInt(MatchManager.Instance.Elapsed);
                timeText.text = $"Time  <b>{sec / 60}:{sec % 60:00}</b>";
            }

            foreach (var b in buildButtons)
                b.Btn.interactable = eco.CanAfford(team, b.Data.cost);

            var abilities = Abilities.Instance;
            if (abilities != null)
                foreach (var a in abilityButtons)
                {
                    var info = Abilities.All[(int)a.Kind];
                    float wait = abilities.Remaining(team, a.Kind);
                    a.Btn.interactable = abilities.Ready(team, a.Kind);
                    string state = wait > 0f ? $"ready in {wait:0}s" : info.cost.ToString();
                    a.Label.text = $"<b>{(int)a.Kind + 1}  {info.name}</b>\n<size=85%>{state}</size>";
                }

            var placer = BuildPlacer.Instance;
            bool placing = placer != null && placer.IsPlacing;
            bool amove = selection.AttackMoveArmed;
            var targeting = abilities != null ? abilities.Targeting : null;
            hintText.gameObject.SetActive(placing || amove || targeting != null);
            if (targeting != null) hintText.text = $"{Abilities.All[(int)targeting.Value].name}: left-click the target   Right-click / Esc: cancel";
            else if (amove) hintText.text = "Attack-move: left-click destination   Right-click / Esc: cancel";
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
                infoText.text = current.IsConstructed
                    ? "Right-click ground to set rally point"
                    : $"<color=#ffb74d>Under construction  {current.ConstructionProgress * 100f:0}%</color>";
                foreach (var p in prodButtons)
                    p.Btn.interactable = current.IsConstructed && current.Queue.Count < Building.MaxQueue && eco.CanAfford(team, p.Unit.cost);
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
                int lowAmmo = 0, lowFuel = 0;
                foreach (var s in sel)
                {
                    var u = s.GetComponent<Unit>();
                    if (u == null) continue;
                    single = u;
                    var us = u.GetComponent<UnitSupply>();
                    if (us != null) { if (!us.HasAmmo) lowAmmo++; if (!us.HasFuel) lowFuel++; }
                    counts[u.Data.displayName] = counts.TryGetValue(u.Data.displayName, out int n) ? n + 1 : 1;
                }
                titleText.text = $"<b>{sel.Count} selected</b>";
                var sb = new StringBuilder();
                foreach (var kv in counts) sb.Append($"{kv.Key} x{kv.Value}   ");
                if (sel.Count == 1 && single != null)
                {
                    sb.Append($"HP {single.Health.Current:0}/{single.Health.Max:0}");
                    var us = single.GetComponent<UnitSupply>();
                    if (us != null && us.UsesAmmo) sb.Append($"   Ammo {us.Ammo:0}/{single.Data.ammoCapacity:0}");
                    if (us != null && us.UsesFuel) sb.Append($"   Fuel {us.Fuel:0}/{single.Data.fuelCapacity:0}");
                }
                else if (lowAmmo + lowFuel > 0) sb.Append($"<color=#ffb74d>{lowAmmo} no ammo, {lowFuel} no fuel</color>");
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
                var btn = IconButton(prodRow, u.displayName, u.icon, $"<b>{u.displayName}</b>\n<size=80%>{u.cost}</size>", 128f, 124f, out var label);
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
                var btn = NewButton(queueRow, "Q" + i, out var label, 130f, 28f);
                label.fontSize = 15;
                btn.onClick.AddListener(() => { if (b != null) b.CancelAt(index); }); // click to cancel + refund
                queueLabels.Add(label);
            }
        }

        // ---------- construction ----------

        const float BarHeight = 256f;
        static readonly Color Steel = new(0.11f, 0.12f, 0.11f, 0.97f);

        static RectTransform Block(Transform parent, string name, Vector2 corner, Vector2 offset, Vector2 size, Color colour)
        {
            var rt = NewRect(name, parent);
            rt.anchorMin = rt.anchorMax = rt.pivot = corner;
            rt.anchoredPosition = offset;
            rt.sizeDelta = size;
            AddBg(rt, colour, true);
            return rt;
        }

        /// <summary>A picture button: portrait on top, name and cost below.</summary>
        static UnityEngine.UI.Button IconButton(Transform parent, string name, Sprite icon, string text, float width, float height, out TMP_Text label)
        {
            var btn = NewButton(parent, name, out label, width, height);
            label.text = text;
            label.fontSize = 14;
            label.alignment = TextAlignmentOptions.Bottom;
            label.margin = new Vector4(2, 0, 2, 5);
            if (icon != null)
            {
                var pic = NewRect("Icon", btn.transform);
                pic.anchorMin = Vector2.zero; pic.anchorMax = Vector2.one;
                pic.offsetMin = new Vector2(5, 40); pic.offsetMax = new Vector2(-5, -5);
                var img = pic.gameObject.AddComponent<UnityEngine.UI.Image>();
                img.sprite = icon; img.preserveAspect = true; img.raycastTarget = false;
            }
            return btn;
        }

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
            supplyText = TopText(top, "Supply", 330);
            sectorText = TopText(top, "Sectors", 200);
            timeText = TopText(top, "Time", 160);

            // Command bar across the bottom: radar | selection and production | construction
            var bar = NewRect("CommandBar", root);
            bar.anchorMin = Vector2.zero; bar.anchorMax = new Vector2(1, 0); bar.pivot = new Vector2(0.5f, 0);
            bar.sizeDelta = new Vector2(0, BarHeight);
            AddBg(bar, Steel, true);
            var trim = NewRect("Trim", bar);
            trim.anchorMin = new Vector2(0, 1); trim.anchorMax = Vector2.one; trim.pivot = new Vector2(0.5f, 1);
            trim.sizeDelta = new Vector2(0, 3);
            AddBg(trim, Accent * 0.8f, false);

            var radarFrame = Block(bar, "RadarFrame", new Vector2(0, 0), new Vector2(12, 10), new Vector2(236, 236), Accent * 0.65f);
            var radar = NewRect("Radar", radarFrame);
            radar.anchorMin = Vector2.zero; radar.anchorMax = Vector2.one;
            radar.offsetMin = new Vector2(3, 3); radar.offsetMax = new Vector2(-3, -3);
            radar.gameObject.AddComponent<UnityEngine.UI.RawImage>();
            radar.gameObject.AddComponent<Minimap>().Init(selection);

            // Construction buttons (right)
            var bm = Block(bar, "BuildMenu", new Vector2(1, 0), new Vector2(-12, 10), new Vector2(430, 236), Panel);
            var header = NewText(bm, "Header", "CONSTRUCTION", 19, TextAlignmentOptions.Left, Accent);
            header.rectTransform.anchorMin = new Vector2(0, 1); header.rectTransform.anchorMax = Vector2.one;
            header.rectTransform.pivot = new Vector2(0.5f, 1);
            header.rectTransform.offsetMin = new Vector2(14, -34); header.rectTransform.offsetMax = new Vector2(0, -6);
            var grid = NewRect("Grid", bm);
            grid.anchorMin = Vector2.zero; grid.anchorMax = Vector2.one;
            grid.offsetMin = new Vector2(10, 10); grid.offsetMax = new Vector2(-10, -40);
            var cells = grid.gameObject.AddComponent<UnityEngine.UI.GridLayoutGroup>();
            cells.cellSize = new Vector2(132, 186);
            cells.spacing = new Vector2(7, 7);
            var faction = GameContext.Instance.FactionOf(team);
            foreach (var d in buildMenu)
            {
                if (d == null || d.isHQ || d.faction != faction) continue;
                var data = d;
                var btn = IconButton(grid, d.displayName, d.icon, $"<b>{d.displayName}</b>\n<size=85%>{d.cost}</size>", 132f, 186f, out var label);
                btn.onClick.AddListener(() => BuildPlacer.Instance.Begin(data));
                buildButtons.Add(new BuildButton { Btn = btn, Label = label, Data = d });
            }

            // Commander abilities, stacked just above the construction panel
            var ab = Block(root, "Abilities", new Vector2(1, 0), new Vector2(-12, BarHeight + 8), new Vector2(430, 74), Panel);
            ab.gameObject.SetActive(MatchSettings.Abilities);
            var row = NewRect("Row", ab);
            row.anchorMin = Vector2.zero; row.anchorMax = Vector2.one;
            row.offsetMin = new Vector2(8, 8); row.offsetMax = new Vector2(-8, -8);
            var rowLayout = row.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            rowLayout.spacing = 7;
            rowLayout.childControlWidth = true; rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = true; rowLayout.childForceExpandHeight = true;
            for (int i = 0; i < Abilities.All.Length; i++)
            {
                var kind = (AbilityKind)i;
                var btn = NewButton(row, Abilities.All[i].name, out var label, 134f, 58f);
                label.fontSize = 14;
                btn.onClick.AddListener(() => Abilities.Instance.Begin(kind));
                abilityButtons.Add(new AbilityButton { Btn = btn, Label = label, Kind = kind });
            }

            // Selection and production (middle)
            selPanel = NewRect("SelectionPanel", bar);
            selPanel.anchorMin = Vector2.zero; selPanel.anchorMax = new Vector2(1, 0); selPanel.pivot = new Vector2(0.5f, 0);
            selPanel.offsetMin = new Vector2(262, 10); selPanel.offsetMax = new Vector2(-456, 246);
            AddBg(selPanel, Panel, true);
            Vertical(selPanel, 10, 5);
            titleText = NewText(selPanel, "Title", "", 22, TextAlignmentOptions.Left, Color.white);
            AddLayout(titleText.rectTransform, 28f);
            infoText = NewText(selPanel, "Info", "", 17, TextAlignmentOptions.Left, new Color(0.75f, 0.78f, 0.8f));
            AddLayout(infoText.rectTransform, 22f);
            prodRow = NewRow(selPanel, "ProductionRow", 124f);
            queueRow = NewRow(selPanel, "QueueRow", 28f);
            selPanel.gameObject.SetActive(false);

            // Supply warning (under the top bar)
            warningText = NewText(root, "SupplyWarning", "", 22, TextAlignmentOptions.Center, new Color(1f, 0.75f, 0.3f));
            warningText.rectTransform.anchorMin = warningText.rectTransform.anchorMax = new Vector2(0.5f, 1);
            warningText.rectTransform.pivot = new Vector2(0.5f, 1);
            warningText.rectTransform.anchoredPosition = new Vector2(0, -64);
            warningText.rectTransform.sizeDelta = new Vector2(1400, 34);
            warningText.gameObject.SetActive(false);

            // Placement hint
            hintText = NewText(root, "PlacementHint", "", 22, TextAlignmentOptions.Center, Color.white);
            hintText.rectTransform.anchorMin = hintText.rectTransform.anchorMax = new Vector2(0.5f, 0);
            hintText.rectTransform.pivot = new Vector2(0.5f, 0);
            hintText.rectTransform.anchoredPosition = new Vector2(0, BarHeight + 96);
            hintText.rectTransform.sizeDelta = new Vector2(900, 36);
            hintText.gameObject.SetActive(false);
        }
    }
}
