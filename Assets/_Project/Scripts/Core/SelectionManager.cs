using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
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

            if (mouse.leftButton.wasPressedThisFrame && !OverUI())
            {
                dragStart = pos;
                dragging = true;
            }
            if (dragging && mouse.leftButton.wasReleasedThisFrame)
            {
                dragging = false;
                bool additive = Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
                if ((pos - dragStart).magnitude < dragThreshold) ClickSelect(pos, additive);
                else BoxSelect(dragStart, pos, additive);
            }
            if (mouse.rightButton.wasPressedThisFrame && selected.Count > 0 && !OverUI())
                IssueOrder(pos);
        }

        static bool OverUI() => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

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
            foreach (var s in Selectable.All)
            {
                if (s.TeamId != playerTeam) continue;
                Vector3 sp = cam.WorldToScreenPoint(s.transform.position);
                if (sp.z > 0 && rect.Contains(sp)) Select(s);
            }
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

        void IssueOrder(Vector2 screenPos)
        {
            var ray = cam.ScreenPointToRay(screenPos);
            selected.RemoveAll(s => s == null);

            // Right-click on an enemy unit = attack
            if (Physics.Raycast(ray, out var unitHit, 1000f, selectableMask))
            {
                var enemy = unitHit.collider.GetComponentInParent<Unit>();
                if (enemy != null && enemy.Team != playerTeam)
                {
                    foreach (var s in selected) s.GetComponent<UnitCombat>()?.OrderAttack(enemy);
                    return;
                }
            }

            // Otherwise move to the ground point, spread in a grid
            if (!Physics.Raycast(ray, out var hit, 1000f, groundMask)) return;
            int count = selected.Count;
            int cols = Mathf.CeilToInt(Mathf.Sqrt(count));
            for (int i = 0; i < count; i++)
            {
                Vector3 offset = new((i % cols - (cols - 1) / 2f) * formationSpacing, 0f, (i / cols - (cols - 1) / 2f) * formationSpacing);
                var combat = selected[i].GetComponent<UnitCombat>();
                if (combat != null) combat.OrderMove(hit.point + offset);
                else selected[i].GetComponent<UnitMover>()?.MoveTo(hit.point + offset);
            }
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
