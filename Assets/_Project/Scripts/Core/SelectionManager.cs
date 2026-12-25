using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using YellowFront.Buildings;
using YellowFront.Economy;
using YellowFront.Units;

namespace YellowFront.Core
{
    /// <summary>Click / box select (Shift adds) and right-click move orders in a formation grid.</summary>
    public class SelectionManager : MonoBehaviour
    {
        [SerializeField] Camera cam;
        [SerializeField] LayerMask groundMask = ~0;
        [SerializeField] LayerMask selectableMask = ~0;
        [SerializeField] float dragThreshold = 8f;
        [SerializeField] float formationSpacing = 2.5f;
        [SerializeField] int playerTeam = 0;

        readonly List<Selectable> selected = new();

        /// <summary>Current selection with destroyed objects removed.</summary>
        public IReadOnlyList<Selectable> Selected
        {
            get { selected.RemoveAll(s => s == null || !s.isActiveAndEnabled); return selected; }
        }
        public bool AttackMoveArmed { get; private set; }
        public bool RallyArmed { get; private set; }
        public bool GuardArmed { get; private set; }
        Vector2 dragStart;
        bool dragging;
        Texture2D pixel;

        void Awake()
        {
            if (cam == null) cam = Camera.main;
            pixel = new Texture2D(1, 1);
            pixel.SetPixel(0, 0, Color.white);
            pixel.Apply();
        }

        void Update()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 pos = mouse.position.ReadValue();
            UpdateHover(pos);

            var placer = BuildPlacer.Instance;
            var abilities = Abilities.Instance;
            if ((placer != null && (placer.IsPlacing || placer.LastActionFrame == Time.frameCount)) ||
                (abilities != null && (abilities.Targeting != null || abilities.LastActionFrame == Time.frameCount)))
            {
                dragging = false;
                return;
            }

            var kb = Keyboard.current;
            HandleGroups();
            // A and E belong to the command grid while a dozer or production building is selected
            if (!Keybindings.GridActive)
            {
                if (Keybindings.Pressed(Cmd.Evacuate)) EvacuateSelected();
                if (Keybindings.Pressed(Cmd.AttackMove)) BeginAttackMove();
            }
            if (Keybindings.Pressed(Cmd.SelectArmy)) SelectArmy();
            if (Keybindings.Pressed(Cmd.IdleDozer)) NextIdleDozer();
            if (RallyArmed)
            {
                if (Keybindings.Pressed(Cmd.Deselect) || mouse.rightButton.wasPressedThisFrame)
                {
                    if (Keybindings.Pressed(Cmd.Deselect)) MatchManager.EscConsumedFrame = Time.frameCount;
                    RallyArmed = false;
                    return;
                }
                if (mouse.leftButton.wasPressedThisFrame && !OverUI())
                {
                    RallyArmed = false;
                    IssueRally(pos);
                }
                return;
            }
            if (GuardArmed)
            {
                if (Keybindings.Pressed(Cmd.Deselect) || mouse.rightButton.wasPressedThisFrame)
                {
                    if (Keybindings.Pressed(Cmd.Deselect)) MatchManager.EscConsumedFrame = Time.frameCount;
                    GuardArmed = false;
                    return;
                }
                if (mouse.leftButton.wasPressedThisFrame && !OverUI())
                {
                    GuardArmed = false;
                    IssueGuard(pos);
                }
                return;
            }
            if (!AttackMoveArmed && Keybindings.Pressed(Cmd.Deselect) && Selected.Count > 0)
            {
                ClearSelection();
                MatchManager.EscConsumedFrame = Time.frameCount;   // Esc deselects first; it only pauses with nothing selected
            }
            if (AttackMoveArmed)
            {
                if (Keybindings.Pressed(Cmd.Deselect) || mouse.rightButton.wasPressedThisFrame)
                {
                    if (Keybindings.Pressed(Cmd.Deselect)) MatchManager.EscConsumedFrame = Time.frameCount;
                    AttackMoveArmed = false;
                    return;
                }
                if (mouse.leftButton.wasPressedThisFrame && !OverUI())
                {
                    AttackMoveArmed = false;
                    IssueAttackMove(pos);
                    return;
                }
                return;
            }

            if (mouse.leftButton.wasPressedThisFrame && !OverUI())
            {
                dragStart = pos;
                dragging = true;
            }
            if (dragging && mouse.leftButton.wasReleasedThisFrame)
            {
                dragging = false;
                bool additive = Keybindings.Shift;
                if ((pos - dragStart).magnitude < dragThreshold) ClickSelect(pos, additive);
                else BoxSelect(dragStart, pos, additive);
            }
            if (mouse.rightButton.wasPressedThisFrame && selected.Count > 0 && !OverUI())
                IssueOrder(pos);
        }

        static bool OverUI() => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        Selectable hovered;

        /// <summary>Whatever unit or building the mouse is over, for the hover ring and health bar.</summary>
        void UpdateHover(Vector2 pos)
        {
            Selectable now = null;
            var placer = BuildPlacer.Instance;
            var abilities = Abilities.Instance;
            bool busy = (placer != null && placer.IsPlacing) || (abilities != null && abilities.Targeting != null);
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (!busy && !overUi && cam != null && Physics.Raycast(cam.ScreenPointToRay(pos), out var hit, 1000f, selectableMask))
            {
                now = hit.collider.GetComponentInParent<Selectable>();
                if (now != null && now.TryGetComponent<Targetable>(out var t) && t.Hidden) now = null;
            }
            if (now == hovered) return;
            if (hovered != null) hovered.SetHovered(false);
            hovered = now;
            if (hovered != null) hovered.SetHovered(true);
        }

        void ClickSelect(Vector2 pos, bool additive)
        {
            if (!additive) ClearSelection();
            if (Physics.Raycast(cam.ScreenPointToRay(pos), out var hit, 1000f, selectableMask))
            {
                var s = hit.collider.GetComponentInParent<Selectable>();
                if (s != null && s.TeamId == playerTeam) Select(s);
            }
        }

        void BoxSelect(Vector2 a, Vector2 b, bool additive)
        {
            if (!additive) ClearSelection();
            var rect = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
            var boxed = new List<Selectable>();
            foreach (var s in Selectable.All)
            {
                if (s.TeamId != playerTeam || s.GetComponent<Building>() != null) continue;
                if (rect.Overlaps(ScreenRect(s))) boxed.Add(s);
            }
            // a box over the army leaves the dozers and trucks at their work
            bool Fighter(Selectable s) => s.TryGetComponent<Unit>(out var u) && u.Data.CanAttack;
            if (boxed.Exists(Fighter)) boxed.RemoveAll(s => !Fighter(s));
            foreach (var s in boxed) Select(s);
        }

        /// <summary>The part of the screen a unit's body covers, so dragging over any of a tank picks it up.</summary>
        Rect ScreenRect(Selectable s)
        {
            Vector3 centre = s.transform.position, half = Vector3.zero;
            var body = s.GetComponentInChildren<Collider>();
            if (body != null) { centre = body.bounds.center; half = body.bounds.extents * 0.7f; } // bounds are loose around a turned hull

            Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
            for (int i = 0; i < 8; i++)
            {
                var corner = centre + Vector3.Scale(half, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                Vector3 sp = cam.WorldToScreenPoint(corner);
                if (sp.z <= 0f) return default; // behind the camera
                min = Vector2.Min(min, sp);
                max = Vector2.Max(max, sp);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        // ---------- commands for the HUD console ----------

        public void BeginAttackMove()
        {
            if (selected.Count > 0 && selected.Exists(s => s != null && s.GetComponent<UnitCombat>() != null)) { AttackMoveArmed = true; GuardArmed = false; RallyArmed = false; }
        }

        public void BeginRally()
        {
            if (selected.Exists(s => s != null && s.GetComponent<Building>() != null)) { RallyArmed = true; AttackMoveArmed = false; GuardArmed = false; }
        }

        public void BeginGuard()
        {
            if (selected.Exists(s => s != null && s.GetComponent<UnitCombat>() != null)) { GuardArmed = true; AttackMoveArmed = false; RallyArmed = false; }
        }

        /// <summary>Left-click after G: on a friend to guard it, on the ground to guard the spot.</summary>
        void IssueGuard(Vector2 screenPos)
        {
            var ray = cam.ScreenPointToRay(screenPos);
            Targetable friend = null;
            if (Physics.Raycast(ray, out var thing, 1000f, selectableMask))
            {
                friend = thing.collider.GetComponentInParent<Targetable>();
                if (friend != null && friend.Team != playerTeam) friend = null;
            }
            Vector3 point;
            if (friend != null) point = friend.transform.position;
            else if (Physics.Raycast(ray, out var hit, 1000f, groundMask)) point = hit.point;
            else return;
            GuardAt(point, friend);
        }

        public void GuardAt(Vector3 point, Targetable friend = null)
        {
            selected.RemoveAll(s => s == null);
            var guards = selected.FindAll(s => s.TryGetComponent<UnitCombat>(out _) && s.TryGetComponent<Unit>(out var u) && u.Data.CanAttack);
            if (guards.Count == 0) return;
            int cols = Mathf.CeilToInt(Mathf.Sqrt(guards.Count));
            float spacing = Spacing(guards);
            for (int i = 0; i < guards.Count; i++)
            {
                Vector3 offset = new((i % cols - (cols - 1) / 2f) * spacing, 0f, (i / cols - (cols - 1) / 2f) * spacing);
                // round a friend they form a ring; on open ground, the usual grid
                if (friend != null)
                    offset = Quaternion.Euler(0f, i * 360f / guards.Count, 0f) * Vector3.forward * (friend.Radius + spacing);
                guards[i].GetComponent<UnitCombat>().OrderGuard(point + offset, friend);
            }
            OrderMarker.Spawn(point, OrderMarker.Kind.AttackMove);
        }

        GuardPreview guardPreview;

        // the area the units will watch, drawn under the cursor while a guard order is being aimed
        void LateUpdate()
        {
            var mouse = Mouse.current;
            float radius = 0f;
            var centre = Vector3.zero;
            if (GuardArmed && mouse != null)
            {
                var ray = cam.ScreenPointToRay(mouse.position.ReadValue());
                foreach (var s in selected)
                    if (s != null && s.TryGetComponent<UnitCombat>(out var c) && s.TryGetComponent<Unit>(out var u) && u.Data.CanAttack)
                        radius = Mathf.Max(radius, c.GuardRadius);
                Targetable friend = null;
                if (Physics.Raycast(ray, out var thing, 1000f, selectableMask)) friend = thing.collider.GetComponentInParent<Targetable>();
                if (friend != null && friend.Team == playerTeam) centre = friend.transform.position;
                else if (Physics.Raycast(ray, out var hit, 1000f, groundMask)) centre = hit.point;
                else radius = 0f;
            }
            if (radius > 0f && guardPreview == null) guardPreview = GuardPreview.Create();
            if (guardPreview != null) guardPreview.Show(centre, radius);
        }

        void IssueRally(Vector2 screenPos)
        {
            if (!Physics.Raycast(cam.ScreenPointToRay(screenPos), out var hit, 1000f, groundMask)) return;
            foreach (var s in selected) if (s != null && s.TryGetComponent<Building>(out var b)) b.RallyPoint = hit.point;
        }

        public void EvacuateSelected()
        {
            foreach (var s in Selected) if (s.TryGetComponent<Garrison>(out var g)) g.Evacuate();
        }

        public void StopSelected()
        {
            foreach (var s in Selected) if (s.TryGetComponent<UnitCombat>(out var c)) { s.GetComponent<IWorker>()?.Release(); c.Stop(); }
        }

        public void HoldSelected()
        {
            foreach (var s in Selected) if (s.TryGetComponent<UnitCombat>(out var c)) { s.GetComponent<IWorker>()?.Release(); c.HoldPosition(); }
        }

        /// <summary>Everyone walks to a random spot close by, so a bunched-up group spreads out.</summary>
        public void ScatterSelected()
        {
            foreach (var s in Selected)
                if (s.TryGetComponent<UnitCombat>(out var c))
                {
                    var o = Random.insideUnitCircle.normalized * Random.Range(3f, 7f);
                    c.OrderMove(s.transform.position + new Vector3(o.x, 0f, o.y));
                }
        }

        /// <summary>Every combat unit the player owns.</summary>
        public void SelectArmy()
        {
            var army = new List<Selectable>();
            foreach (var u in Unit.All)
                if (u.Team == playerTeam && u.Data.CanAttack && u.TryGetComponent<Selectable>(out var s)) army.Add(s);
            if (army.Count > 0) SetSelection(army);
        }

        int idleCursor;
        /// <summary>Cycles through the player's idle dozers: selects the next one and moves the camera to it.</summary>
        public void NextIdleDozer()
        {
            var idle = new List<Builder>();
            foreach (var u in Unit.All)
                if (u.Team == playerTeam && u.TryGetComponent<Builder>(out var b) && b.IsIdle) idle.Add(b);
            if (idle.Count == 0) { UI.EventFeed.Post("No idle dozers", UI.EventFeed.Kind.Info); return; }
            var pick = idle[idleCursor++ % idle.Count];
            SetSelection(new[] { pick.GetComponent<Selectable>() });
            FindAnyObjectByType<RTSCamera>()?.Focus(pick.transform.position);
        }

        // ---------- selection API for the HUD, and control groups ----------

        public void SetSelection(IEnumerable<Selectable> items)
        {
            var list = new List<Selectable>(items);
            ClearSelection();
            foreach (var s in list) if (s != null) Select(s);
        }

        public void Deselect() => ClearSelection();

        public void Remove(Selectable s)
        {
            if (selected.Remove(s) && s != null) s.SetSelected(false);
        }

        readonly List<Selectable>[] groups = new List<Selectable>[9];
        int lastGroup = -1;
        float lastGroupTime;

        void HandleGroups()
        {
            for (int i = 0; i < 9; i++)
            {
                if (!Keybindings.Pressed(Keybindings.Group(i))) continue;
                if (Keybindings.Ctrl)
                {
                    selected.RemoveAll(s => s == null);
                    groups[i] = new List<Selectable>(selected);
                        continue;
                }
                var g = groups[i];
                if (g == null) continue;
                g.RemoveAll(s => s == null || !s.isActiveAndEnabled);
                if (g.Count == 0) continue;
                bool second = lastGroup == i && Time.unscaledTime - lastGroupTime < 0.4f;
                lastGroup = i; lastGroupTime = Time.unscaledTime;
                if (Keybindings.Shift) foreach (var s in g) Select(s); else SetSelection(g);
                if (second)
                {
                    var c = Vector3.zero;
                    foreach (var s in g) c += s.transform.position;
                    FindAnyObjectByType<RTSCamera>()?.Focus(c / g.Count);
                }
            }
        }

        /// <summary>The number a selectable is filed under (1-9), or 0.</summary>
        public int GroupOf(Selectable s)
        {
            for (int i = 0; i < 9; i++) if (groups[i] != null && groups[i].Contains(s)) return i + 1;
            return 0;
        }

        void Select(Selectable s)
        {
            if (selected.Contains(s)) return;
            selected.Add(s);
            s.SetSelected(true);
        }

        void ClearSelection()
        {
            foreach (var s in selected) if (s != null) s.SetSelected(false);
            selected.Clear();
        }

        void IssueAttackMove(Vector2 screenPos)
        {
            if (!Physics.Raycast(cam.ScreenPointToRay(screenPos), out var hit, 1000f, groundMask)) return;
            selected.RemoveAll(s => s == null);
            var movers = selected.FindAll(s => s.GetComponent<UnitCombat>() != null);
            int count = movers.Count;
            int cols = Mathf.CeilToInt(Mathf.Sqrt(count));
            float spacing = Spacing(movers);
            for (int i = 0; i < count; i++)
            {
                Vector3 offset = new((i % cols - (cols - 1) / 2f) * spacing, 0f, (i / cols - (cols - 1) / 2f) * spacing);
                movers[i].GetComponent<IWorker>()?.Release();
                movers[i].GetComponent<UnitCombat>().OrderAttackMove(hit.point + offset);
            }
            if (count > 0) OrderMarker.Spawn(hit.point, OrderMarker.Kind.AttackMove);
        }

        void IssueOrder(Vector2 screenPos)
        {
            var ray = cam.ScreenPointToRay(screenPos);
            selected.RemoveAll(s => s == null);

            // Right-click on a house, ruin or bunker that is free or ours = infantry move in
            if (Physics.Raycast(ray, out var homeHit, 1000f, selectableMask))
            {
                var home = homeHit.collider.GetComponentInParent<Garrison>();
                if (home != null && (home.Team == -1 || home.Team == playerTeam) && OrderGarrison(home)) return;
            }

            // Right-click on an enemy unit = attack
            if (Physics.Raycast(ray, out var unitHit, 1000f, selectableMask))
            {
                var enemy = unitHit.collider.GetComponentInParent<Targetable>();
                if (enemy != null && enemy.isActiveAndEnabled && enemy.Team != playerTeam && !enemy.Hidden
                    && selected.Exists(s => s.GetComponent<UnitCombat>() != null))
                {
                    foreach (var s in selected) s.GetComponent<UnitCombat>()?.OrderAttack(enemy);
                    OrderMarker.Spawn(enemy.transform.position, OrderMarker.Kind.Attack);
                    return;
                }
            }

            if (!Physics.Raycast(ray, out var hit, 1000f, groundMask)) return;
            if (Physics.Raycast(ray, out var thingHit, 1000f, selectableMask) && OrderWork(thingHit.collider)) return;
            OrderTo(hit.point);
            if (selected.Exists(x => x != null && x.GetComponent<Building>() == null)) OrderMarker.Spawn(hit.point, OrderMarker.Kind.Move);
        }

        bool OrderGarrison(Garrison home)
        {
            bool any = false;
            foreach (var s in selected)
                if (s.TryGetComponent<Unit>(out var u) && home.Order(u)) any = true;
            return any;
        }

        /// <summary>Dozers sent to a site or a damaged building, trucks to a pile or a depot, the wounded to whoever mends them.</summary>
        bool OrderWork(Collider clicked)
        {
            var building = clicked.GetComponentInParent<Building>();
            var pile = clicked.GetComponentInParent<SupplyPile>();
            if (building != null && building.Team != playerTeam) building = null;
            if (building == null && pile == null) return false;
            bool any = false;
            bool site = building != null && building.NeedsWork;
            foreach (var s in selected)
            {
                if (building != null && building.NeedsWork && s.TryGetComponent<Builder>(out var builder)) { builder.Assign(building); any = true; }
                else if (building != null && s.TryGetComponent<Unit>(out var hurt) && building.Repairs(hurt) && hurt.Health.Fraction < 0.999f
                         && s.TryGetComponent<UnitCombat>(out var patient)) { s.GetComponent<IWorker>()?.Release(); patient.OrderMove(building.Approach(s.transform.position)); any = true; }
                else if (building != null && building.Data.aircraftSlots > 0 && s.TryGetComponent<Aircraft>(out var plane)) { plane.Stop(); any = true; }
                else if (s.TryGetComponent<SupplyHauler>(out var hauler) && (pile != null || building.Data.isDropOff)) { hauler.Resume(pile); any = true; }
            }
            if (any && site) OrderMarker.Spawn(building.transform.position, OrderMarker.Kind.Move);
            return any;
        }

        /// <summary>Units move to the point (grid spread); buildings set their rally point there.</summary>
        public void OrderTo(Vector3 point)
        {
            selected.RemoveAll(s => s == null);
            var movers = new List<Selectable>();
            foreach (var s in selected)
            {
                var b = s.GetComponent<Building>();
                if (b != null) b.RallyPoint = point;
                else movers.Add(s);
            }
            int count = movers.Count;
            int cols = Mathf.CeilToInt(Mathf.Sqrt(count));
            float spacing = Spacing(movers);
            for (int i = 0; i < count; i++)
            {
                Vector3 offset = new((i % cols - (cols - 1) / 2f) * spacing, 0f, (i / cols - (cols - 1) / 2f) * spacing);
                movers[i].GetComponent<IWorker>()?.Release();
                var combat = movers[i].GetComponent<UnitCombat>();
                if (combat != null) combat.OrderMove(point + offset);
                else movers[i].GetComponent<UnitMover>()?.MoveTo(point + offset);
            }
        }

        /// <summary>Grid spacing wide enough for the largest unit in the group.</summary>
        float Spacing(List<Selectable> movers)
        {
            float spacing = formationSpacing;
            foreach (var s in movers)
                if (s.TryGetComponent<Unit>(out var u)) spacing = Mathf.Max(spacing, u.Radius * 2f + 0.8f);
            return spacing;
        }

        void OnGUI()
        {
            if (!dragging || Mouse.current == null) return;
            Vector2 cur = Mouse.current.position.ReadValue();
            if ((cur - dragStart).magnitude < dragThreshold) return;
            var r = Rect.MinMaxRect(Mathf.Min(dragStart.x, cur.x), Screen.height - Mathf.Max(dragStart.y, cur.y),
                                    Mathf.Max(dragStart.x, cur.x), Screen.height - Mathf.Min(dragStart.y, cur.y));
            GUI.color = new Color(0.3f, 1f, 0.3f, 0.2f);
            GUI.DrawTexture(r, pixel);
            GUI.color = new Color(0.3f, 1f, 0.3f, 0.9f);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 1), pixel);
            GUI.DrawTexture(new Rect(r.x, r.yMax - 1, r.width, 1), pixel);
            GUI.DrawTexture(new Rect(r.x, r.y, 1, r.height), pixel);
            GUI.DrawTexture(new Rect(r.xMax - 1, r.y, 1, r.height), pixel);
            GUI.color = Color.white;
        }
    }
}
