using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YellowFront.Buildings;
using YellowFront.Core;
using YellowFront.Economy;
using YellowFront.Units;
using static YellowFront.UI.UIKit;
using Selectable = YellowFront.Units.Selectable;

namespace YellowFront.UI
{
    /// <summary>
    /// In-game HUD (uGUI, built in code). Layout: resources top-centre, clock top-right, objective top-left, event feed and
    /// minimap bottom-left, selection panel beside the minimap, a fixed 5x3 command grid bottom-right, support powers on the
    /// right edge. Structure is rebuilt only when the selection changes; numbers update in place.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        [SerializeField] BuildingData[] buildMenu;
        [SerializeField] SelectionManager selection;

        const float Margin = 8f;
        const int Cols = 7, Rows = 2;

        int team;
        RectTransform root;
        readonly List<Builder> crew = new();
        Building current;
        Garrison garrisoned;
        int stateKey = int.MinValue;
        float nextTick;

        // ---------- construction ----------

        void Start()
        {
            team = GameContext.Instance.PlayerTeam;
            if (selection == null) selection = FindAnyObjectByType<SelectionManager>();
            EnsureEventSystem();
            BuildUI();
            Building.UnitReady += OnUnitReady;
            Building.Completed += OnBuildingCompleted;
            Health.Hurt += OnHurt;
        }

        void OnDestroy()
        {
            Building.UnitReady -= OnUnitReady;
            Building.Completed -= OnBuildingCompleted;
            Health.Hurt -= OnHurt;
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            Keybindings.GridActive = false;
        }

        void BuildUI()
        {
            var canvasGo = new GameObject("HudCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            root = (RectTransform)canvasGo.transform;

            HudTheme.SetFaction(GameContext.Instance.FactionOf(team));
            BuildObjective();
            BuildClock();
            BuildConsole();
            BuildPowers();
            BuildHint();
            EventFeed.Create(root, ConsoleFrame.Left + 8f);
            Tooltip.Create(root);
        }

        static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos)
        {
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot; rt.anchoredPosition = pos;
        }

        static HorizontalLayoutGroup Row(RectTransform rt, float spacing, int l, int r, int t, int b, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(l, r, t, b); h.spacing = spacing; h.childAlignment = align;
            h.childControlWidth = h.childControlHeight = true; h.childForceExpandWidth = h.childForceExpandHeight = false;
            return h;
        }

        static VerticalLayoutGroup Column(RectTransform rt, float spacing, int l, int r, int t, int b, TextAnchor align = TextAnchor.UpperLeft)
        {
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(l, r, t, b); v.spacing = spacing; v.childAlignment = align;
            v.childControlWidth = v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            return v;
        }

        static void FitAll(RectTransform rt)
        {
            var f = rt.gameObject.AddComponent<ContentSizeFitter>();
            f.horizontalFit = f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        // ---------- top centre: resources ----------

        class ResItem
        {
            public TMP_Text Value, Rate;
            public int Shown = int.MinValue;
            public float Pulse;
            public Color PulseColour;

            public void Set(int v, float rate)
            {
                if (Shown != int.MinValue && Mathf.Abs(v - Shown) >= 40) { Pulse = 1f; PulseColour = v > Shown ? HudColors.Green : HudColors.Red; }
                Shown = v;
                Value.text = v.ToString();
                Rate.text = rate > 0.005f ? $"+{rate:0.0}/s" : rate < -0.005f ? $"{rate:0.0}/s" : "";
                Rate.color = rate < 0f ? HudColors.Red : HudColors.Green;
            }

            public void Animate(float dt)
            {
                if (Pulse <= 0f) { Value.transform.localScale = Vector3.one; Value.color = HudColors.Text; return; }
                Pulse = Mathf.Max(0f, Pulse - dt / 0.45f);
                float k = Mathf.Sin(Pulse * Mathf.PI);
                Value.transform.localScale = Vector3.one * (1f + 0.22f * k);
                Value.color = Color.Lerp(HudColors.Text, PulseColour, k);
            }
        }

        ResItem money = new();
        TMP_Text timeText;

        ResItem MakeResource(Transform parent, string name, Sprite icon, Func<TipData?> tip)
        {
            var cell = NewRect(name, parent);
            Row(cell, 7, 0, 0, 0, 0);
            var img = NewRect("Icon", cell).gameObject.AddComponent<Image>();
            img.sprite = icon; img.preserveAspect = true; img.color = HudColors.Amber; img.raycastTarget = false;
            var le = img.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = le.preferredHeight = 22;
            var item = new ResItem();
            item.Value = NewText(cell, "Value", "0", 25, TextAlignmentOptions.Left, HudColors.Text).Style(Face.CondBold, 25);
            var vl = item.Value.gameObject.AddComponent<LayoutElement>(); vl.minWidth = 52; vl.preferredHeight = 28;
            item.Rate = NewText(cell, "Rate", "", 14, TextAlignmentOptions.Left, HudColors.Green).Style(Face.Cond, 14);
            var rl = item.Rate.gameObject.AddComponent<LayoutElement>(); rl.minWidth = 46;
            var hover = cell.gameObject.AddComponent<HoverTip>();
            hover.Tip = tip;
            var hit = cell.gameObject.AddComponent<Image>(); hit.color = Color.clear;
            return item;
        }

        /// <summary>The raised centre tab of the console: the money readout, in an inset well.</summary>
        void BuildTab(RectTransform console)
        {
            var well = HudMaterial.MakeWell(console, "ResourceWell");
            Place(well, new Vector2(0, 0), new Vector2(ConsoleFrame.CenterX - 168f, ConsoleFrame.Base + 5f), new Vector2(336f, 33f));
            well.pivot = new Vector2(0, 0);
            var tab = NewRect("ResourceTab", well);
            Stretch(tab);
            Row(tab, 26, 0, 0, 0, 0, TextAnchor.MiddleCenter);
            money = MakeResource(tab, "Money", Icons.Dollar, () => new TipData
            {
                Title = "Money",
                Body = "Pays for everything. Supply trucks earn it by hauling from supply piles to a Supply Depot; Processing Plants raise the value of each load. Your Headquarters and Houses pay a steady income."
                       + $"\nSteady income: +${EconomyManager.Instance.PassiveIncome(team):0.0}/s",
            });
        }

        void BuildClock()
        {
            var p = HudMaterial.MakePlate(root, "Clock", false);
            Anchor(p, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-Margin, -Margin));
            Row(p, 0, 16, 16, 8, 8, TextAnchor.MiddleCenter);
            FitAll(p);
            timeText = NewText(p, "Time", "0:00", 22, TextAlignmentOptions.Center, HudColors.Text).Style(Face.CondBold, 22, null, 3f);
        }

        // ---------- top left: objective ----------

        RectTransform objectiveCard;
        CanvasGroup objectiveGroup;
        TMP_Text objectiveText;
        Image objectiveCheck;
        int objectiveShown;            // which objective the card displays (0 = none)
        int objectiveWanted;
        float objectiveTimer = -1f;    // >= 0 while the tick plays out
        static readonly string[] Objectives =
        {
            "",
            "Build a Supply Depot with a dozer",
            "Train a supply truck at the Supply Depot",
            "All supply piles are used up",
        };

        void BuildObjective()
        {
            objectiveCard = HudMaterial.MakePlate(root, "Objective", false);
            Anchor(objectiveCard, new Vector2(0, 1), new Vector2(0, 1), new Vector2(Margin, -Margin));
            objectiveCard.sizeDelta = new Vector2(340f, 0f);
            Column(objectiveCard, 6, 15, 15, 12, 12);
            objectiveCard.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            objectiveGroup = objectiveCard.gameObject.AddComponent<CanvasGroup>();
            objectiveGroup.blocksRaycasts = false;
            NewText(objectiveCard, "Label", "OBJECTIVE", 14, TextAlignmentOptions.Left, HudColors.Amber).Style(Face.CondBold, 14, null, 14f);
            var row = NewRect("Row", objectiveCard);
            Row(row, 9, 0, 0, 0, 0, TextAnchor.UpperLeft);
            var box = NewRect("Box", row);
            var boxImg = box.gameObject.AddComponent<Image>();
            boxImg.sprite = RoundedR(2); boxImg.type = Image.Type.Sliced; boxImg.color = new Color(1f, 1f, 1f, 0.12f); boxImg.raycastTarget = false;
            var bl = box.gameObject.AddComponent<LayoutElement>(); bl.preferredWidth = bl.preferredHeight = 20;
            var inner = NewRect("Inner", box);
            Stretch(inner, 1.5f);
            var innerImg = inner.gameObject.AddComponent<Image>();
            innerImg.sprite = RoundedR(2); innerImg.type = Image.Type.Sliced; innerImg.color = new Color(0.07f, 0.065f, 0.055f, 1f); innerImg.raycastTarget = false;
            var tick = NewRect("Tick", box);
            Stretch(tick, 2.5f);
            objectiveCheck = tick.gameObject.AddComponent<Image>();
            objectiveCheck.sprite = Icons.Check; objectiveCheck.color = HudColors.Amber; objectiveCheck.raycastTarget = false; objectiveCheck.enabled = false;
            objectiveText = NewText(row, "Text", "", 19, TextAlignmentOptions.TopLeft, HudColors.Text).Style(Face.Body, 19);
            objectiveText.textWrappingMode = TextWrappingModes.Normal;
            objectiveText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            objectiveGroup.alpha = 0f;
            objectiveCard.gameObject.SetActive(false);
        }

        void UpdateObjective(bool depot, bool truck)
        {
            int want = !depot ? 1 : !truck ? 2 : SupplyPile.All.Count == 0 ? 3 : 0;
            objectiveWanted = want;
        }

        void AnimateObjective(float dt)
        {
            if (objectiveCard == null) return;
            if (objectiveShown != objectiveWanted && objectiveTimer < 0f)
            {
                if (objectiveShown == 0) SwitchObjective(objectiveWanted);                       // first objective: just appear
                else if (objectiveShown == 3) SwitchObjective(objectiveWanted);                  // a warning, nothing to tick
                else { objectiveTimer = 0f; objectiveCheck.enabled = true; }                      // done: tick, hold, fade
            }
            if (objectiveTimer >= 0f)
            {
                objectiveTimer += dt;
                objectiveGroup.alpha = objectiveTimer < 0.7f ? 1f : Mathf.Clamp01(1f - (objectiveTimer - 0.7f) / 0.5f);
                if (objectiveTimer >= 1.2f) { objectiveTimer = -1f; SwitchObjective(objectiveWanted); }
            }
            else if (objectiveShown != 0) objectiveGroup.alpha = Mathf.MoveTowards(objectiveGroup.alpha, 1f, dt * 4f);
        }

        void SwitchObjective(int which)
        {
            objectiveShown = which;
            objectiveCheck.enabled = false;
            objectiveCard.gameObject.SetActive(which != 0);
            objectiveText.text = Objectives[which];
            objectiveGroup.alpha = 0f;
        }

        // ---------- the console ----------

        RectTransform infoRoot, gridRoot, queuePlate, queueRow, productionBlock;
        ConsoleFrame[] frames;
        TMP_Text emptyHint;
        TMP_Text hpText, statusText, infoText, prodText;
        Image hpFill, statusBg, prodFill;
        Selectable single;
        readonly List<QSlot> queueSlots = new();
        readonly List<UnitCell> cells = new();
        readonly List<TypeRow> typeRows = new();
        readonly List<Image> stars = new();

        class QSlot { public HudButton Button; public TMP_Text Count, Seconds; public Image Bar; public int First; public List<int> Indices = new(); }
        class UnitCell { public Selectable Target; public Unit Unit; public Image Bar; }
        class TypeRow { public List<Health> Health = new(); public Image Bar; }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = anchor; rt.anchoredPosition = pos; rt.sizeDelta = size;
        }

        static string Humanize(string s) => System.Text.RegularExpressions.Regex.Replace(s ?? "", "(?<=[a-z0-9])(?=[A-Z])", " ");

        /// <summary>A recessed seam between two bays: a dark groove with a light lip.</summary>
        static void Seam(RectTransform console, float x)
        {
            var line = NewRect("Seam", console);
            Place(line, Vector2.zero, new Vector2(x - 2f, 10f), new Vector2(4f, ConsoleFrame.Base - 22f));
            var dark = NewRect("Dark", line); dark.anchorMin = Vector2.zero; dark.anchorMax = new Vector2(0.5f, 1f); dark.offsetMin = dark.offsetMax = Vector2.zero;
            AddBg(dark, new Color(0f, 0f, 0f, 0.62f), false);
            var mid = NewRect("Light", line); mid.anchorMin = new Vector2(0.5f, 0); mid.anchorMax = Vector2.one; mid.offsetMin = mid.offsetMax = Vector2.zero;
            AddBg(mid, new Color(1f, 1f, 1f, 0.12f), false);
        }

        void BuildConsole()
        {
            var console = NewRect("Console", root);
            console.anchorMin = new Vector2(0, 0); console.anchorMax = new Vector2(1, 0); console.pivot = new Vector2(0.5f, 0);
            console.anchoredPosition = Vector2.zero; console.sizeDelta = new Vector2(0, ConsoleFrame.Tab);
            frames = new ConsoleFrame[3];
            for (int i = 0; i < 3; i++)
            {
                var rt = NewRect("Frame" + (ConsoleFrame.Layer)i, console);
                Stretch(rt);
                if (rt.GetComponent<CanvasRenderer>() == null) rt.gameObject.AddComponent<CanvasRenderer>();
                var f = rt.gameObject.AddComponent<ConsoleFrame>();
                f.layer = (ConsoleFrame.Layer)i; f.color = Color.white; f.raycastTarget = i == (int)ConsoleFrame.Layer.Body;
                frames[i] = f;
            }
            Seam(console, ConsoleFrame.LeftBay);
            Seam(console, ConsoleFrame.LeftBay + ConsoleFrame.CenterW);

            BuildLeftBay(console);
            BuildCenterBay(console);
            BuildRightBay(console);
            BuildTab(console);
            BuildQueuePlate();
        }

        // left bay: minimap in a recessed well and its three shortcut buttons
        void BuildLeftBay(RectTransform console)
        {
            var bay = NewRect("LeftBay", console);
            Place(bay, Vector2.zero, Vector2.zero, new Vector2(ConsoleFrame.LeftBay, ConsoleFrame.Left));

            var trim = NewRect("RadarTrim", bay);
            Place(trim, Vector2.zero, new Vector2(8f, 8f), new Vector2(220f, 220f));
            var ti = trim.gameObject.AddComponent<Image>();
            ti.sprite = Icons.Chamfer; ti.type = Image.Type.Sliced; ti.color = new Color(HudTheme.Trim.r, HudTheme.Trim.g, HudTheme.Trim.b, 0.55f); ti.raycastTarget = true;
            trim.gameObject.AddComponent<ThemedSurface>().role = ThemedSurface.Role.Trim;
            ti.color = new Color(HudTheme.Trim.r, HudTheme.Trim.g, HudTheme.Trim.b, 0.55f);
            var well = HudMaterial.MakeWell(trim, "RadarWell", true);
            Stretch(well, 1f);
            var radar = NewRect("Radar", well);
            Stretch(radar, 3f);
            radar.gameObject.AddComponent<RawImage>();
            radar.gameObject.AddComponent<Minimap>().Init(selection);

            AddConsoleButton(bay, 0, Icons.Army, Keybindings.Label(Cmd.SelectArmy), "Select all army", null, "Selects every combat unit you own.", () => selection.SelectArmy());
            AddConsoleButton(bay, 1, Icons.IdleDozer, Keybindings.Label(Cmd.IdleDozer), "Next idle dozer", null, "Selects the next idle dozer and moves the camera to it.", () => selection.NextIdleDozer());
            AddConsoleButton(bay, 2, Icons.Pause, Keybindings.Label(Cmd.Menu), "Menu / pause", null, "Pauses the match and opens the menu.", () => MatchManager.Instance.SetPaused(true));
        }

        void AddConsoleButton(RectTransform bay, int index, Sprite icon, string key, string title, string caption, string body, Action click)
        {
            var b = HudButton.Create(bay, title, 84f, 66f, HudButton.Look.Tool);
            Place((RectTransform)b.transform, Vector2.zero, new Vector2(236f, 14f + (2 - index) * 71f), new Vector2(84f, 66f));
            b.Setup(icon, key, () => new TipData { Title = title, Key = key, Body = body }, () => { Sfx.PlayUI(SfxKind.Click); click(); }, caption);
        }

        // centre bay: a 7 x 2 command grid of 112 x 96 buttons, filling the bay with even margins
        void BuildCenterBay(RectTransform console)
        {
            var bay = NewRect("CenterBay", console);
            Place(bay, Vector2.zero, new Vector2(ConsoleFrame.LeftBay, 0f), new Vector2(ConsoleFrame.CenterW, ConsoleFrame.Base));

            const float cw = 112f, ch = 96f, gap = 4f;
            float gw = Cols * cw + (Cols - 1) * gap, gh = Rows * ch + (Rows - 1) * gap;
            gridRoot = NewRect("Grid", bay);
            Place(gridRoot, new Vector2(0.5f, 0), new Vector2(0, 10f), new Vector2(gw, gh));
            var g = gridRoot.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(cw, ch); g.spacing = new Vector2(gap, gap);
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount; g.constraintCount = Cols;
            for (int i = 0; i < slots.Length; i++) slots[i] = HudButton.Create(gridRoot, "Slot" + i, cw, ch);

            emptyHint = NewText(bay, "Hint", "Select a unit or building", 22, TextAlignmentOptions.Center, HudColors.Dim).Style(Face.Cond, 22, null, 2f);
            Place(emptyHint.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 10f + gh * 0.5f - 14f), new Vector2(gw, 28f));
        }

        // right bay: what is selected. It takes whatever width the grid leaves.
        void BuildRightBay(RectTransform console)
        {
            var bay = NewRect("RightBay", console);
            bay.anchorMin = new Vector2(0, 0); bay.anchorMax = new Vector2(1, 0); bay.pivot = new Vector2(0, 0);
            bay.offsetMin = new Vector2(ConsoleFrame.LeftBay + ConsoleFrame.CenterW, 0f); bay.offsetMax = new Vector2(0f, ConsoleFrame.Right);
            infoRoot = NewRect("Info", bay);
            infoRoot.anchorMin = Vector2.zero; infoRoot.anchorMax = Vector2.one;
            infoRoot.offsetMin = new Vector2(20f, 11f); infoRoot.offsetMax = new Vector2(-18f, -17f);
        }

        // the queue: a plate above the console's centre tab, only while something is queued
        void BuildQueuePlate()
        {
            queuePlate = HudMaterial.MakePlate(root, "Queue");
            Anchor(queuePlate, Vector2.zero, new Vector2(0.5f, 0f), new Vector2(ConsoleFrame.CenterX, ConsoleFrame.Tab + 8f));
            Row(queuePlate, 6, 10, 10, 9, 9, TextAnchor.MiddleLeft);
            FitAll(queuePlate);
            for (int i = 0; i < Building.MaxQueue; i++)
            {
                var b = HudButton.Create(queuePlate, "Q" + i, 52f, 52f, HudButton.Look.Small);
                var bar = NewRect("Progress", b.transform);
                bar.anchorMin = new Vector2(0, 0); bar.anchorMax = new Vector2(1, 0); bar.pivot = new Vector2(0, 0);
                bar.offsetMin = new Vector2(3, 3); bar.offsetMax = new Vector2(-3, 7);
                var bi = bar.gameObject.AddComponent<Image>();
                bi.sprite = Icons.White; bi.color = HudColors.Amber; bi.raycastTarget = false;
                var count = NewText(b.transform, "Count", "", 15, TextAlignmentOptions.BottomRight, HudColors.Text).Style(Face.CondBold, 15);
                Stretch(count.rectTransform, 4f); count.margin = new Vector4(0, 0, 2, 7);
                var secs = NewText(b.transform, "Seconds", "", 13, TextAlignmentOptions.Top, HudColors.Amber).Style(Face.CondBold, 13);
                Stretch(secs.rectTransform, 2f); secs.margin = new Vector4(0, 3, 0, 0);
                queueSlots.Add(new QSlot { Button = b, Bar = bi, Count = count, Seconds = secs });
            }
            queuePlate.gameObject.SetActive(false);
        }

        void RebuildQueue()
        {
            bool any = current != null && current.Queue.Count > 0;
            queuePlate.gameObject.SetActive(any);
            if (!any) return;
            // group equal units: one icon with a count badge, the front item first
            var order = new List<UnitData>();
            foreach (var s in queueSlots) s.Indices.Clear();
            int used = 0;
            for (int i = 0; i < current.Queue.Count; i++)
            {
                var u = current.Queue[i].Unit;
                int g = order.IndexOf(u);
                if (g < 0) { order.Add(u); g = order.Count - 1; }
                queueSlots[g].Indices.Add(i);
                used = Mathf.Max(used, g + 1);
            }
            var b = current;
            for (int g = 0; g < queueSlots.Count; g++)
            {
                var slot = queueSlots[g];
                if (g >= order.Count) { slot.Button.Clear(); slot.Button.gameObject.SetActive(false); slot.Bar.enabled = false; slot.Count.text = slot.Seconds.text = ""; continue; }
                slot.Button.gameObject.SetActive(true);
                var unit = order[g];
                var idx = slot.Indices;
                slot.Button.Setup(unit.icon, null, () => new TipData
                {
                    Title = unit.displayName + (idx.Count > 1 ? $"  x{idx.Count}" : ""),
                    Body = (idx.Contains(0) ? "In production." : "Waiting in the queue.") + "\nRight-click: cancel one and refund it.",
                }, null, unit.icon == null ? unit.displayName : null);
                slot.Button.SetRight(() => { if (b != null && idx.Count > 0 && idx[^1] < b.Queue.Count) b.CancelAt(idx[^1]); });
                slot.Button.SetState(false, false);
                slot.Count.text = idx.Count > 1 ? "x" + idx.Count : "";
                slot.Bar.enabled = idx.Contains(0);
            }
            RefreshQueueNumbers();
        }

        void RefreshQueueNumbers()
        {
            if (current == null || current.Queue.Count == 0) return;
            foreach (var s in queueSlots)
            {
                bool front = s.Indices.Contains(0);
                s.Bar.enabled = front && s.Indices.Count > 0;
                s.Seconds.text = front ? Mathf.CeilToInt(current.Queue[0].Remaining) + "s" : "";
                if (front) s.Bar.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(current.FrontProgress), 0f);
            }
        }

        void RebuildSelection(IReadOnlyList<Selectable> sel)
        {
            ClearChildren(infoRoot);
            cells.Clear(); typeRows.Clear(); stars.Clear();
            single = null; hpText = statusText = infoText = prodText = null; hpFill = prodFill = null; statusBg = null; productionBlock = null;
            if (current != null) current.QueueChanged -= RebuildQueue;
            current = null; garrisoned = null;
            if (sel.Count == 1) { current = sel[0].GetComponent<Building>(); garrisoned = sel[0].GetComponent<Garrison>(); }
            if (current != null) current.QueueChanged += RebuildQueue;
            RebuildQueue();

            if (sel.Count == 0) { BuildInfoNone(); return; }
            if (sel.Count == 1) { single = sel[0]; BuildInfoSingle(sel[0]); return; }
            BuildInfoMulti(sel);
        }

        void BuildInfoNone()
        {
            var t = NewText(infoRoot, "None", "No selection", 22, TextAlignmentOptions.Center, HudColors.Muted).Style(Face.Cond, 22, null, 2f);
            Stretch(t.rectTransform);
        }

        static string TypeName(Selectable s)
        {
            if (s.TryGetComponent<Unit>(out var u)) return u.Data.displayName;
            if (s.TryGetComponent<Building>(out var b)) return b.Data.displayName;
            return s.name.Replace("(Clone)", "").Trim();
        }

        static Sprite IconOf(Selectable s)
        {
            if (s.TryGetComponent<Unit>(out var u)) return u.Data.icon;
            if (s.TryGetComponent<Building>(out var b)) return b.Data.icon;
            return null;
        }

        void StatChip(RectTransform row, Sprite icon, string label, string value, string tip)
        {
            var chip = NewRect("Stat", row);
            Row(chip, 5, 0, 0, 0, 0, TextAnchor.MiddleLeft);
            var ic = NewRect("Icon", chip).gameObject.AddComponent<Image>();
            ic.sprite = icon; ic.preserveAspect = true; ic.color = HudColors.Dim; ic.raycastTarget = false;
            var il = ic.gameObject.AddComponent<LayoutElement>(); il.preferredWidth = il.preferredHeight = 20f;
            var t = NewText(chip, "Text", $"<size=70%><color=#8A867C>{label}</color></size>  {value}", 19, TextAlignmentOptions.Left, HudColors.Text).Style(Face.CondBold, 19);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            var h = chip.gameObject.AddComponent<HoverTip>();
            h.Tip = () => new TipData { Title = label[0] + label.Substring(1).ToLowerInvariant(), Body = tip };
            var hit = chip.gameObject.AddComponent<Image>(); hit.color = Color.clear;
        }

        void BuildInfoSingle(Selectable s)
        {
            var top = NewRect("Top", infoRoot);
            Stretch(top);
            Row(top, 18, 0, 0, 0, 0, TextAnchor.UpperLeft);
            var topRow = top.GetComponent<HorizontalLayoutGroup>();
            topRow.childForceExpandHeight = true;

            // portrait fills its well; veterancy stars sit on it, bottom-left
            var well = HudMaterial.MakeWell(top, "PortraitWell");
            var wl = well.gameObject.AddComponent<LayoutElement>(); wl.preferredWidth = 186f; wl.minWidth = 186f;
            var pic = NewRect("Pic", well);
            Stretch(pic, 3f);
            var pimg = pic.gameObject.AddComponent<Image>();
            pimg.sprite = IconOf(s); pimg.preserveAspect = false; pimg.raycastTarget = false; pimg.enabled = pimg.sprite != null;
            if (pimg.sprite != null)
            {
                // keep the art's proportions but make it cover the well
                var fit = pic.gameObject.AddComponent<AspectRatioFitter>();
                var sp = pimg.sprite;
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = sp.rect.width / sp.rect.height;
                var mask = well.gameObject.AddComponent<RectMask2D>();
            }
            else
            {
                var letter = NewText(well, "Letter", TypeName(s).Substring(0, 1), 72, TextAlignmentOptions.Center, HudColors.Muted).Style(Face.Display, 72);
                Stretch(letter.rectTransform);
            }
            if (s.TryGetComponent<Unit>(out _))
            {
                var row = NewRect("Veterancy", well);
                Place(row, Vector2.zero, new Vector2(8f, 8f), new Vector2(60f, 26f));
                Row(row, 3, 0, 0, 0, 0, TextAnchor.MiddleLeft);
                for (int i = 0; i < 2; i++)
                {
                    var st = NewRect("Star", row).gameObject.AddComponent<Image>();
                    st.sprite = Icons.Star; st.preserveAspect = true; st.raycastTarget = false;
                    var sl = st.gameObject.AddComponent<LayoutElement>(); sl.preferredWidth = sl.preferredHeight = 24f;
                    stars.Add(st);
                }
                var hover = row.gameObject.AddComponent<HoverTip>();
                hover.Tip = () => new TipData { Title = "Veterancy", Body = "Earned by kills. Veterans hit harder and take less damage." };
                var hit = row.gameObject.AddComponent<Image>(); hit.color = Color.clear;
            }

            // info column: name and status on top, health, then stats pinned to the bottom edge
            var col = NewRect("Col", top);
            Column(col, 7, 0, 0, 0, 0);
            col.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var head = NewRect("Head", col);
            Row(head, 10, 0, 0, 0, 0);
            AddLayout(head, 40f);
            var name = NewText(head, "Name", TypeName(s), 38, TextAlignmentOptions.Left, HudColors.Text).Style(Face.Display, 38);
            name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var chip = NewRect("Status", head);
            statusBg = chip.gameObject.AddComponent<Image>();
            statusBg.sprite = Icons.Chamfer; statusBg.type = Image.Type.Sliced; statusBg.color = new Color(1f, 1f, 1f, 0.06f); statusBg.raycastTarget = false;
            Row(chip, 0, 12, 12, 4, 4, TextAnchor.MiddleCenter);
            statusText = NewText(chip, "Text", "IDLE", 15, TextAlignmentOptions.Center, HudColors.Dim).Style(Face.CondBold, 15, null, 6f);

            var hp = NewRect("Health", col);
            AddLayout(hp, 26f);
            var track = hp.gameObject.AddComponent<Image>();
            track.sprite = Icons.Chamfer; track.type = Image.Type.Sliced; track.color = new Color(0f, 0f, 0f, 0.55f); track.raycastTarget = false;
            var fillRt = NewRect("Fill", hp);
            fillRt.anchorMin = Vector2.zero; fillRt.anchorMax = Vector2.one; fillRt.offsetMin = new Vector2(2, 2); fillRt.offsetMax = new Vector2(-2, -2);
            hpFill = fillRt.gameObject.AddComponent<Image>();
            hpFill.sprite = Icons.Chamfer; hpFill.type = Image.Type.Sliced; hpFill.raycastTarget = false;
            hpText = NewText(hp, "Numbers", "", 17, TextAlignmentOptions.Center, HudColors.Text).Style(Face.CondBold, 17);
            Stretch(hpText.rectTransform);

            infoText = NewText(col, "Info", "", 16, TextAlignmentOptions.TopLeft, HudColors.Dim).Style(Face.Body, 16);
            infoText.textWrappingMode = TextWrappingModes.Normal;
            infoText.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

            // production: only while something is in the queue
            productionBlock = NewRect("Production", col);
            Column(productionBlock, 4, 0, 0, 0, 0);
            AddLayout(productionBlock, 40f);
            prodText = NewText(productionBlock, "Label", "", 17, TextAlignmentOptions.Left, HudColors.Text).Style(Face.CondBold, 17, null, 1f);
            AddLayout(prodText.rectTransform, 22f);
            var bar = NewRect("Bar", productionBlock);
            AddLayout(bar, 10f);
            var bg = bar.gameObject.AddComponent<Image>();
            bg.sprite = Icons.Chamfer; bg.type = Image.Type.Sliced; bg.color = new Color(0f, 0f, 0f, 0.55f); bg.raycastTarget = false;
            var f = NewRect("Fill", bar);
            f.anchorMin = Vector2.zero; f.anchorMax = Vector2.one; f.offsetMin = new Vector2(1, 1); f.offsetMax = new Vector2(-1, -1);
            prodFill = f.gameObject.AddComponent<Image>();
            prodFill.sprite = Icons.White; prodFill.color = HudColors.Amber; prodFill.raycastTarget = false;
            productionBlock.gameObject.SetActive(false);

            var stats = NewRect("Stats", col);
            Row(stats, 20, 0, 0, 0, 0, TextAnchor.MiddleLeft);
            AddLayout(stats, 28f);
            if (s.TryGetComponent<Unit>(out var u))
            {
                StatChip(stats, Icons.Hold, "ARMOR", Humanize(u.Data.armor.ToString()), "How well it shrugs off damage.");
                if (u.Data.damage > 0f) StatChip(stats, Icons.Target, "DAMAGE", u.Data.damage.ToString("0"), "Damage per shot.");
                StatChip(stats, Icons.Chevrons, "SPEED", u.Data.moveSpeed.ToString("0.#"), "Metres per second.");
                if (u.Data.damage > 0f) StatChip(stats, Icons.AttackMove, "RANGE", u.Data.attackRange.ToString("0"), "How far it can shoot.");
            }
            else if (s.TryGetComponent<Building>(out var bld))
            {
                StatChip(stats, Icons.Hold, "ARMOR", "Structure", "Buildings take full damage from artillery and tanks.");
                if (bld.Data.dollarsPerSecond > 0f) StatChip(stats, Icons.Dollar, "INCOME", $"+${bld.Data.dollarsPerSecond:0.0}/s", "Steady income from this building.");
            }
        }

        enum Activity { Idle, Moving, Attacking, Working }
        static readonly string[] ActivityName = { "Idle", "Moving", "Attacking", "Working" };

        static (string, Activity) StatusOf(Selectable s)
        {
            if (s.TryGetComponent<Building>(out var b))
                return !b.IsConstructed ? ("Building", Activity.Working) : b.Queue.Count > 0 ? ("Producing", Activity.Working) : ("Idle", Activity.Idle);
            bool moving = s.TryGetComponent<UnitMover>(out var m) && m.Agent != null && m.Agent.isOnNavMesh && m.Agent.velocity.sqrMagnitude > 0.15f;
            if (s.TryGetComponent<Builder>(out var d))
                return d.IsWorking ? (d.Job != null && d.Job.IsConstructed ? "Repairing" : "Building", Activity.Working) : moving ? ("Moving", Activity.Moving) : ("Idle", Activity.Idle);
            if (s.TryGetComponent<SupplyHauler>(out var h))
                return !h.Active ? ("Idle", Activity.Idle) : moving ? ("Hauling", Activity.Moving) : ("Waiting", Activity.Idle);
            if (s.TryGetComponent<UnitCombat>(out var c))
            {
                if (Time.time - c.LastShotTime < 1.2f) return ("Attacking", Activity.Attacking);
                if (c.Holding) return ("Holding", Activity.Working);
                if (c.Guarding && !moving) return ("Guarding", Activity.Working);
                return moving || !c.IsIdle ? ("Moving", Activity.Moving) : ("Idle", Activity.Idle);
            }
            return ("Idle", Activity.Idle);
        }

        static Color ActivityColour(Activity a) => a switch
        {
            Activity.Moving => HudColors.Text,
            Activity.Attacking => HudColors.Red,
            Activity.Working => HudColors.Amber,
            _ => HudColors.Dim,
        };

        void BuildInfoMulti(IReadOnlyList<Selectable> sel)
        {
            var groups = new SortedDictionary<string, List<Selectable>>();
            foreach (var s in sel)
            {
                string n = TypeName(s);
                if (!groups.TryGetValue(n, out var list)) groups[n] = list = new List<Selectable>();
                list.Add(s);
            }
            var top = NewRect("Top", infoRoot);
            Stretch(top);
            var col = Column(top, 7, 0, 0, 0, 0);
            col.childForceExpandHeight = false;

            var header = NewText(top, "Header", $"{sel.Count} SELECTED", 15, TextAlignmentOptions.Left, HudColors.Muted).Style(Face.CondBold, 15, null, 10f);
            AddLayout(header.rectTransform, 18f);

            // type rows (two per line): click selects only that type, Ctrl+click drops it
            var typeGrid = NewRect("Types", top);
            var tg = typeGrid.gameObject.AddComponent<GridLayoutGroup>();
            float colW = (infoRoot.rect.width > 100f ? infoRoot.rect.width : 730f) / 2f - 4f;
            tg.cellSize = new Vector2(colW, 42f); tg.spacing = new Vector2(8f, 4f);
            tg.constraint = GridLayoutGroup.Constraint.FixedColumnCount; tg.constraintCount = 2;
            int shownTypes = Mathf.Min(groups.Count, 6);
            int typeLines = (shownTypes + 1) / 2;
            AddLayout(typeGrid, typeLines * 42f + (typeLines - 1) * 4f);
            int ti = 0;
            foreach (var kv in groups)
            {
                if (ti++ >= shownTypes) break;
                var members = kv.Value;
                var row = NewRect("Type", typeGrid);
                var hl = row.gameObject.AddComponent<Image>();
                hl.sprite = Icons.Chamfer; hl.type = Image.Type.Sliced; hl.color = new Color(0f, 0f, 0f, 0.22f);
                var area = row.gameObject.AddComponent<HudRow>();
                area.Highlight = hl;
                string typeName = kv.Key;
                area.Tip = () => new TipData { Title = typeName, Body = "Click: select only these.\nCtrl-click: remove them from the selection." };
                area.OnClick = e =>
                {
                    if (e.button != UnityEngine.EventSystems.PointerEventData.InputButton.Left) return;
                    if (Keybindings.Ctrl) { foreach (var m in members) selection.Remove(m); }
                    else selection.SetSelection(members);
                };
                Row(row, 9, 6, 10, 4, 4, TextAnchor.MiddleLeft);
                var icon = NewRect("Icon", row).gameObject.AddComponent<Image>();
                icon.sprite = IconOf(members[0]); icon.preserveAspect = true; icon.raycastTarget = false; icon.enabled = icon.sprite != null;
                var il = icon.gameObject.AddComponent<LayoutElement>(); il.preferredWidth = il.preferredHeight = 34f;
                var inner = NewRect("Col", row);
                Column(inner, 3, 0, 0, 0, 0, TextAnchor.MiddleLeft);
                inner.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                var label = NewText(inner, "Name", $"{kv.Key}  <color={HudColors.AmberHex}>x{members.Count}</color>", 19, TextAlignmentOptions.Left, HudColors.Text).Style(Face.CondBold, 19);
                AddLayout(label.rectTransform, 22f);
                var bar = NewRect("HP", inner);
                AddLayout(bar, 7f);
                var bg = bar.gameObject.AddComponent<Image>();
                bg.sprite = Icons.Chamfer; bg.type = Image.Type.Sliced; bg.color = new Color(0f, 0f, 0f, 0.55f); bg.raycastTarget = false;
                var f = NewRect("Fill", bar);
                f.anchorMin = Vector2.zero; f.anchorMax = Vector2.one; f.offsetMin = new Vector2(1, 1); f.offsetMax = new Vector2(-1, -1);
                var fill = f.gameObject.AddComponent<Image>();
                fill.sprite = Icons.White; fill.raycastTarget = false;
                var tr = new TypeRow { Bar = fill };
                foreach (var m in members) if (m.TryGetComponent<Health>(out var h)) tr.Health.Add(h);
                typeRows.Add(tr);
            }

            // every unit below that: a wrapping grid of 40 px icons with their own health bars, two lines at most
            var gridRect = NewRect("Units", top);
            const float cell = 40f, gap = 3f;
            float width = infoRoot.rect.width > 100f ? infoRoot.rect.width : 730f;
            int perRow = Mathf.Max(8, Mathf.FloorToInt((width + gap) / (cell + gap)));
            int maxLines = typeLines <= 2 ? 2 : 1;
            var g = gridRect.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(cell, cell); g.spacing = new Vector2(gap, gap);
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount; g.constraintCount = perRow;
            g.startCorner = GridLayoutGroup.Corner.UpperLeft; g.childAlignment = TextAnchor.UpperLeft;
            int capacity = perRow * maxLines;
            bool truncated = sel.Count > capacity;
            int shown = truncated ? capacity - 1 : sel.Count;
            int lines = Mathf.CeilToInt((truncated ? capacity : sel.Count) / (float)perRow);
            AddLayout(gridRect, lines * cell + (lines - 1) * gap);
            foreach (var kv in groups)
                foreach (var s in kv.Value)
                {
                    if (cells.Count >= shown) break;
                    MakeCell(gridRect, s, cell);
                }
            if (truncated)
            {
                var more = NewText(gridRect, "More", "+" + (sel.Count - shown), 17, TextAlignmentOptions.Center, HudColors.Dim).Style(Face.CondBold, 17);
                AddLayout(more.rectTransform, cell, cell);
            }
        }

        void MakeCell(Transform parent, Selectable s, float size)
        {
            var b = HudButton.Create(parent, "Unit", size, size, HudButton.Look.Small);
            var u = s.GetComponent<Unit>();
            string name = TypeName(s);
            b.Setup(IconOf(s), null, () => new TipData
            {
                Title = name,
                Body = u != null ? $"HP {u.Health.Current:0} / {u.Health.Max:0}\nClick: select only this unit.\nShift-click: remove from selection." : "Click: select only this.",
            }, () =>
            {
                if (s == null) return;
                if (Keybindings.Shift) selection.Remove(s); else selection.SetSelection(new[] { s });
            }, IconOf(s) == null ? name : null);
            var bar = NewRect("HP", b.transform);
            bar.anchorMin = new Vector2(0, 0); bar.anchorMax = new Vector2(1, 0); bar.pivot = new Vector2(0, 0);
            bar.offsetMin = new Vector2(3, 3); bar.offsetMax = new Vector2(-3, 7);
            var bg = NewRect("Back", b.transform);
            bg.anchorMin = new Vector2(0, 0); bg.anchorMax = new Vector2(1, 0); bg.pivot = new Vector2(0, 0);
            bg.offsetMin = new Vector2(2, 2); bg.offsetMax = new Vector2(-2, 8);
            var bgi = bg.gameObject.AddComponent<Image>(); bgi.color = new Color(0f, 0f, 0f, 0.6f); bgi.raycastTarget = false;
            bar.SetAsLastSibling();
            var bi = bar.gameObject.AddComponent<Image>();
            bi.sprite = Icons.White; bi.raycastTarget = false;
            cells.Add(new UnitCell { Target = s, Unit = u, Bar = bi });
        }

        void RefreshSelectionNumbers()
        {
            emptyHint.gameObject.SetActive(gridMode == GridMode.None);
            if (single != null && hpFill != null)
            {
                var h = single.GetComponent<Health>();
                if (h != null)
                {
                    float f = h.Fraction;
                    hpFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(f), 1f);
                    hpFill.color = HudColors.Health(f);
                    hpText.text = $"{h.Current:0} / {h.Max:0}";
                }
                var (status, act) = StatusOf(single);
                var colour = ActivityColour(act);
                statusText.text = status.ToUpperInvariant();
                statusText.color = colour;
                statusBg.color = new Color(colour.r, colour.g, colour.b, act == Activity.Idle ? 0.07f : 0.18f);

                var sb = new StringBuilder();
                if (current != null)
                {
                    if (!current.IsConstructed) sb.Append($"Construction {current.ConstructionProgress * 100f:0}%. Select a dozer and right-click the site.");
                    else if (garrisoned != null) sb.Append($"Garrison {garrisoned.Count}/{garrisoned.Capacity}.  Right-click with infantry to move in.");
                }
                else if (garrisoned != null) sb.Append($"Garrison {garrisoned.Count}/{garrisoned.Capacity}.  Right-click with infantry to move in.");
                else if (single.TryGetComponent<SupplyHauler>(out var hauler))
                    sb.Append(hauler.Active ? $"Cargo {hauler.Load:0}" : "Stopped. Right-click a supply pile or depot.");
                infoText.text = sb.ToString();

                if (single.TryGetComponent<Unit>(out var unit))
                    for (int i = 0; i < stars.Count; i++)
                        stars[i].color = unit.Rank > i ? HudColors.Amber : new Color(1f, 1f, 1f, 0.22f);

                bool producing = current != null && current.IsConstructed && current.Queue.Count > 0;
                if (productionBlock != null) productionBlock.gameObject.SetActive(producing);
                if (producing)
                {
                    var front = current.Queue[0];
                    prodText.text = $"TRAINING: {front.Unit.displayName}  ·  {Mathf.CeilToInt(front.Remaining)}s" + (current.Queue.Count > 1 ? $"  <color=#8A867C>+{current.Queue.Count - 1} queued</color>" : "");
                    prodFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(current.FrontProgress), 1f);
                }
            }
            foreach (var c in cells)
            {
                if (c.Target == null || c.Unit == null) continue;
                float f = c.Unit.Health.Fraction;
                c.Bar.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(f), 0f);
                c.Bar.color = HudColors.Health(f);
            }
            foreach (var t in typeRows)
            {
                float cur = 0f, max = 0f;
                foreach (var h in t.Health) if (h != null) { cur += h.Current; max += h.Max; }
                float f = max > 0f ? cur / max : 0f;
                t.Bar.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(f), 1f);
                t.Bar.color = HudColors.Health(f);
            }
            RefreshQueueNumbers();
        }

        // ---------- the command grid ----------

        enum GridMode { None, Active }
        GridMode gridMode;
        readonly HudButton[] slots = new HudButton[Cols * Rows];
        readonly Action[] slotAction = new Action[Cols * Rows];

        class SlotInfo { public Cost? Cost; public BuildingData Building; public UnitData Unit; public bool IsBuild; public Func<bool> Armed; }
        readonly SlotInfo[] infos = new SlotInfo[Cols * Rows];

        static bool IsGarrisonBuilding(BuildingData d) => d.prefab != null && d.prefab.GetComponent<Garrison>() != null;
        static bool IsDefence(BuildingData d) => d.weapon != null || IsGarrisonBuilding(d);
        static bool IsCombat(Selectable s) => s != null && s.TryGetComponent<Unit>(out var u) && u.Data.CanAttack && s.GetComponent<UnitCombat>() != null;

        TipData CommandTip(string title, string body, int slot) => new TipData { Title = title, Key = Keybindings.GridLabel(slot), Body = body };

        void RebuildGrid()
        {
            for (int i = 0; i < slots.Length; i++) { slots[i].Clear(); infos[i] = null; slotAction[i] = null; }
            bool any = false;
            var sel = selection.Selected;
            bool combat = false;
            foreach (var s in sel) combat |= IsCombat(s);

            if (current != null && !current.IsConstructed)
            {
                var b = current;
                Place(0, Icons.Stop, () => CommandTip("Cancel construction", "Scraps the site and refunds the full price.", 0), () => { if (b != null) b.CancelConstruction(); }, null, "Cancel");
                any = true;
            }
            else if (current != null && current.Data.produces.Count > 0)
            {
                int i = 0;
                foreach (var unit in current.Data.produces)
                {
                    var u = unit; int slot = i < Cols ? i : i + 1;   // the first slot of the second row is the rally point
                    if (slot >= Cols * Rows) break;
                    Place(slot, u.icon, () => UnitTip(u, slot), () => Train(u), new SlotInfo { Cost = u.cost, Unit = u }, u.displayName);
                    i++;
                }
                var home = current;
                if (home.Data.aircraftSlots == 0)
                    Place(Cols, Icons.Rally, () => CommandTip("Set rally point", "Then left-click the ground: new units gather at the flag. Right-clicking the ground does the same.", Cols),
                        () => selection.BeginRally(), new SlotInfo { Armed = () => selection.RallyArmed }, "Rally point");
                any = true;
            }
            else if (current == null && crew.Count > 0)
            {
                var faction = GameContext.Instance.FactionOf(team);
                int econ = 0, defence = Cols;
                foreach (var d in buildMenu)
                {
                    if (d == null || d.isHQ || d.faction != faction) continue;
                    int slot = IsDefence(d) ? defence++ : econ++;   // economy and production on the top row, defences below
                    if (slot >= (IsDefence(d) ? Cols * Rows : Cols)) continue;
                    var data = d;
                    Place(slot, d.icon, () => BuildTip(data, slot), () => OnBuild(data), new SlotInfo { Cost = d.cost, Building = d, IsBuild = true }, d.displayName);
                }
                any = true;
            }
            else if (garrisoned != null)
            {
                var g = garrisoned;
                Place(2, Icons.Scatter, () => CommandTip("Evacuate", "Everyone inside comes out.", 2), () => { if (g != null) g.Evacuate(); }, null, "Evacuate");
                any = true;
            }

            if (combat)
            {
                Place(7, Icons.AttackMove, () => CommandTip("Attack move", "Walk to a point and engage anything met on the way. Then left-click the destination.", 7),
                    () => selection.BeginAttackMove(), new SlotInfo { Armed = () => selection.AttackMoveArmed }, "Attack move");
                Place(8, Icons.Stop, () => CommandTip("Stop", "Drop the current order and stand still.", 8), () => selection.StopSelected(), null, "Stop");
                Place(9, Icons.Hold, () => CommandTip("Hold position", "Fire at what comes into range but never chase it. Any move order ends it.", 9), () => selection.HoldSelected(), null, "Hold position");
                Place(10, Icons.Scatter, () => CommandTip("Scatter", "Everyone moves a few metres in a random direction to spread out.", 10), () => selection.ScatterSelected(), null, "Scatter");
                Place(11, Icons.Army, () => CommandTip("Guard", "Then left-click a spot or one of your own: they stay there, go after anything that comes near, and return.", 11),
                    () => selection.BeginGuard(), new SlotInfo { Armed = () => selection.GuardArmed }, "Guard");
                any = true;
            }
            gridMode = any ? GridMode.Active : GridMode.None;
        }

        void Place(int slot, Sprite icon, Func<TipData?> tip, Action click, SlotInfo info, string caption, string key = null)
        {
            slots[slot].Setup(icon, key ?? Keybindings.GridLabel(slot), tip, click, caption);
            infos[slot] = info;
            slotAction[slot] = click;
        }

        TipData BuildTip(BuildingData d, int slot)
        {
            var eco = EconomyManager.Instance;
            var tip = new TipData
            {
                Title = d.displayName, Key = Keybindings.GridLabel(slot), Cost = d.cost, Seconds = d.buildTime, Body = Describe(d),
                CanAfford = eco.CanAfford(team, d.cost),
            };
            if (d.maxCount > 0 && Building.Count(team, d) >= d.maxCount) tip.Warn = $"Locked: limit of {d.maxCount} reached";
            else if (!tip.CanAfford) tip.Warn = "Not enough money";
            return tip;
        }

        TipData UnitTip(UnitData u, int slot)
        {
            var eco = EconomyManager.Instance;
            var sb = new StringBuilder();
            sb.Append($"HP {u.maxHealth:0}   Armor {u.armor}");
            if (u.damage > 0f) sb.Append($"   Damage {u.damage:0}   Range {u.attackRange:0}");
            sb.Append($"   Speed {u.moveSpeed:0.#}");
            if (u.IsSupplyTruck) sb.Append($"\nEarns ${u.cargo:0} per trip.");
            if (u.isBuilder) sb.Append("\nBuilds and repairs structures.");
            if (!string.IsNullOrEmpty(u.description)) sb.Append("\n" + u.description);
            var tip = new TipData
            {
                Title = u.displayName, Key = Keybindings.GridLabel(slot), Cost = u.cost, Seconds = u.buildTime, Body = sb.ToString(),
                CanAfford = eco.CanAfford(team, u.cost),
            };
            if (current != null && current.Queue.Count >= Building.MaxQueue) tip.Warn = "Production queue is full";
            else if (u.isAircraft && current != null && current.FreeAircraftSlots <= 0) tip.Warn = "No free parking spot";
            else if (!tip.CanAfford) tip.Warn = "Not enough money";
            return tip;
        }

        static string Describe(BuildingData d)
        {
            var parts = new List<string>();
            if (d.produces.Count > 0)
            {
                var names = new List<string>();
                foreach (var u in d.produces) names.Add(u.displayName);
                parts.Add("Trains " + string.Join(", ", names) + ".");
            }
            if (d.dollarsPerSecond > 0f) parts.Add($"Earns ${d.dollarsPerSecond:0.0} per second.");
            if (d.isDropOff) parts.Add("Supply trucks unload here.");
            if (d.aircraftSlots > 0) parts.Add($"Parks, repairs and rearms up to {d.aircraftSlots} planes.");
            if (d.deliveryBonus > 0f) parts.Add($"Truck loads are worth +{d.deliveryBonus * 100f:0}%.");
            if (IsGarrisonBuilding(d)) parts.Add("Holds infantry under cover.");
            if (d.weapon != null) parts.Add(d.weapon.description + $" Range {d.weapon.attackRange:0}" + (d.weapon.airRange > 0f ? $", {d.weapon.airRange:0} against planes." : "."));
            if (d.healsInfantry) parts.Add("Heals infantry standing nearby.");
            if (d.repairsVehicles) parts.Add("Repairs vehicles parked nearby.");
            parts.Add($"HP {d.maxHealth:0}.");
            return string.Join(" ", parts);
        }

        void OnBuild(BuildingData d)
        {
            if (d.maxCount > 0 && Building.Count(team, d) >= d.maxCount) { EventFeed.Post($"Only {d.maxCount} {d.displayName} allowed", EventFeed.Kind.Warn); return; }
            if (!Afford(d.cost)) return;
            Sfx.PlayUI(SfxKind.Click);
            BuildPlacer.Instance.Begin(d, crew);
        }

        void Train(UnitData u)
        {
            if (current == null) return;
            if (current.Queue.Count >= Building.MaxQueue) { EventFeed.Post("Production queue is full", EventFeed.Kind.Warn); return; }
            if (u.isAircraft && current.FreeAircraftSlots <= 0) { EventFeed.Post("No free parking spot on this airfield", EventFeed.Kind.Warn); return; }
            if (!Afford(u.cost)) return;
            if (current.Enqueue(u)) Sfx.PlayUI(SfxKind.Click);
        }

        /// <summary>True if affordable; otherwise says what is missing in the event feed.</summary>
        bool Afford(Cost c)
        {
            var eco = EconomyManager.Instance;
            if (!eco.CanAfford(team, c)) { EventFeed.Post("Not enough money", EventFeed.Kind.Warn); return false; }
            return true;
        }

        void UpdateGridStates()
        {
            var eco = EconomyManager.Instance;
            for (int i = 0; i < slots.Length; i++)
            {
                var info = infos[i];
                if (info == null) continue;
                if (info.Armed != null) slots[i].SetArmed(info.Armed());
                if (!info.Cost.HasValue) continue;
                var c = info.Cost.Value;
                bool ok = eco.CanAfford(team, c);
                bool locked = info.IsBuild && info.Building.maxCount > 0 && Building.Count(team, info.Building) >= info.Building.maxCount;
                bool full = !info.IsBuild && current != null && (current.Queue.Count >= Building.MaxQueue || info.Unit != null && info.Unit.isAircraft && current.FreeAircraftSlots <= 0);
                slots[i].SetCost(c, ok);
                slots[i].SetState(!ok || full, locked);
            }
        }

        // ---------- right edge: support powers ----------

        readonly HudButton[] powerButtons = new HudButton[3];
        RectTransform powerStrip;
        static readonly string[] PowerBlurb = { "Barrage on an explored spot.", "Reveals an area for 15 seconds.", "Five infantry arrive at your HQ." };

        void BuildPowers()
        {
            powerStrip = HudMaterial.MakePlate(root, "SupportPowers");
            Anchor(powerStrip, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-Margin, 0f));
            Column(powerStrip, 6, 7, 7, 9, 7);
            FitAll(powerStrip);
            var icons = new[] { Icons.Target, Icons.Radar, Icons.Chevrons };
            for (int i = 0; i < 3; i++)
            {
                var kind = (AbilityKind)i;
                int idx = i;
                var b = HudButton.Create(powerStrip, Abilities.All[i].name, 80f, 80f, HudButton.Look.Small);
                b.EnlargeBadges(1.3f);
                b.Setup(icons[i], Keybindings.Label(Keybindings.Power(i)), () => PowerTip(kind, idx), () => Abilities.Instance.Begin(kind));
                powerButtons[i] = b;
            }
            powerStrip.gameObject.SetActive(MatchSettings.Abilities);
        }

        TipData PowerTip(AbilityKind kind, int idx)
        {
            var info = Abilities.All[idx];
            var eco = EconomyManager.Instance;
            float wait = Abilities.Instance != null ? Abilities.Instance.Remaining(team, kind) : 0f;
            var tip = new TipData
            {
                Title = info.name, Key = Keybindings.Label(Keybindings.Power(idx)), Cost = info.cost, Seconds = info.cooldown,
                Body = PowerBlurb[idx] + $" Cooldown {info.cooldown:0}s.",
                CanAfford = eco.CanAfford(team, info.cost),
            };
            if (wait > 0f) tip.Warn = $"Ready in {Mathf.CeilToInt(wait)}s";
            else if (!tip.CanAfford) tip.Warn = "Not enough money";
            return tip;
        }

        void UpdatePowers()
        {
            var abilities = Abilities.Instance;
            if (abilities == null) return;
            var eco = EconomyManager.Instance;
            for (int i = 0; i < 3; i++)
            {
                var kind = (AbilityKind)i;
                var info = Abilities.All[i];
                bool ok = eco.CanAfford(team, info.cost);
                powerButtons[i].SetCost(info.cost, ok);
                powerButtons[i].SetCooldown(abilities.Remaining(team, kind), info.cooldown);
                powerButtons[i].SetState(!ok, false);
                powerButtons[i].SetArmed(abilities.Targeting == kind);
            }
        }

        // ---------- hint chip ----------

        TMP_Text hintText;
        RectTransform hintChip;

        void BuildHint()
        {
            hintChip = HudMaterial.MakePlate(root, "Hint", false);
            Anchor(hintChip, new Vector2(0, 0), new Vector2(0.5f, 0), new Vector2(1500f, ConsoleFrame.Right + 12f));
            Row(hintChip, 0, 16, 16, 7, 7, TextAnchor.MiddleCenter);
            FitAll(hintChip);
            hintText = NewText(hintChip, "Text", "", 18, TextAlignmentOptions.Center, HudColors.Text).Style(Face.Cond, 18);
            hintChip.gameObject.SetActive(false);
        }

        // ---------- events ----------

        float nextAlert = -100f;

        void OnUnitReady(Building b, UnitData u)
        {
            if (b != null && b.Team == team) EventFeed.Post($"{u.displayName} ready", EventFeed.Kind.Info, b.transform.position);
        }

        void OnBuildingCompleted(Building b)
        {
            if (b != null && b.Team == team) EventFeed.Post($"{b.Data.displayName} complete", EventFeed.Kind.Info, b.transform.position);
        }

        void OnHurt(Health h)
        {
            if (h == null || Time.time < nextAlert) return;
            if (!h.TryGetComponent<Selectable>(out var s) || s.TeamId != team) return;
            nextAlert = Time.time + 8f;
            EventFeed.Post("Under attack!", EventFeed.Kind.Alert, h.transform.position);
            Minimap.Ping(h.transform.position);
        }

        // ---------- per-frame ----------

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            money.Animate(dt);
            AnimateObjective(dt);
            if (Keybindings.GridActive)
                for (int i = 0; i < slots.Length; i++)
                    if (slotAction[i] != null && Keybindings.GridPressed(i)) slotAction[i]();
            if (Time.unscaledTime < nextTick) return;
            nextTick = Time.unscaledTime + 0.1f;
            Refresh();
        }

        void Refresh()
        {
            var eco = EconomyManager.Instance;
            var inc = eco.PassiveIncome(team);
            money.Set(eco.Dollars(team), inc);
            if (MatchManager.Instance != null)
            {
                int sec = Mathf.FloorToInt(MatchManager.Instance.Elapsed);
                timeText.text = $"{sec / 60}:{sec % 60:00}";
            }

            bool depot = false, truck = false;
            foreach (var b in Building.All) depot |= b.Team == team && b.Data.isDropOff;
            foreach (var u in Unit.All) truck |= u.Team == team && u.Data.IsSupplyTruck;
            UpdateObjective(depot, truck);

            var sel = selection.Selected;
            crew.Clear();
            foreach (var s in sel)
                if (s.TryGetComponent<Builder>(out var builder)) crew.Add(builder);

            // rebuild structure when the selection (or a building's state) changes
            int key = sel.Count;
            foreach (var s in sel) key = key * 31 + s.GetHashCode();
            if (sel.Count == 1 && sel[0].TryGetComponent<Building>(out var one)) key = key * 31 + (one.IsConstructed ? 1 : 2);
            if (key != stateKey)
            {
                stateKey = key;
                RebuildSelection(sel);
                RebuildGrid();
            }
            Keybindings.GridActive = gridMode == GridMode.Active;
            float screenH = root.rect.height;
            if (frames != null && !Mathf.Approximately(frames[0].ScreenHeight, screenH))
                foreach (var fr in frames) { fr.ScreenHeight = screenH; fr.SetVerticesDirty(); }
            hintChip.anchoredPosition = new Vector2(ConsoleFrame.LeftBay + ConsoleFrame.CenterW + ConsoleFrame.RightBayWidth(root.rect.width) * 0.5f, hintChip.anchoredPosition.y);
            UpdateGridStates();
            UpdatePowers();
            RefreshSelectionNumbers();

            var placer = BuildPlacer.Instance;
            var abilities = Abilities.Instance;
            bool placing = placer != null && placer.IsPlacing;
            bool amove = selection.AttackMoveArmed;
            bool guard = selection.GuardArmed;
            var targeting = abilities != null ? abilities.Targeting : null;
            hintChip.gameObject.SetActive(placing || amove || guard || targeting != null);
            string esc = Keybindings.Label(Cmd.Deselect);
            if (targeting != null) hintText.text = $"{Abilities.All[(int)targeting.Value].name}: left-click the target      Right-click / {esc}: cancel";
            else if (amove) hintText.text = $"Attack-move: left-click a destination      Right-click / {esc}: cancel";
            else if (guard) hintText.text = $"Guard: left-click a spot or a friend      Right-click / {esc}: cancel";
            else if (placing)
            {
                string r = placer.Reason;
                hintText.text = (r.Length > 0 ? $"<color={HudColors.RedHex}>{r}</color>      " : "") + $"Left-click: place      Right-click / {esc}: cancel";
            }
            Cursor.SetCursor(targeting != null ? Icons.CrosshairCursor : null, new Vector2(16f, 16f), CursorMode.Auto);
        }
    }
}
