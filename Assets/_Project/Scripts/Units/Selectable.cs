using System.Collections.Generic;
using UnityEngine;

namespace YellowFront.Units
{
    /// <summary>Anything the player can select. Registers itself so the SelectionManager can box-select.</summary>
    public class Selectable : MonoBehaviour
    {
        public static readonly List<Selectable> All = new();

        [SerializeField] GameObject selectionIndicator;
        public int TeamId = 0;
        public bool IsSelected { get; private set; }
        public bool IsHovered { get; private set; }
        SelectionRing ring;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);
        void Start()
        {
            // the baked green ring is replaced by a thin amber one that is drawn at runtime
            if (selectionIndicator != null) selectionIndicator.SetActive(false);
            ring = gameObject.AddComponent<SelectionRing>();
            ring.Refresh();   // it may already have been selected in the frame it appeared
        }

        public void SetSelected(bool selected)
        {
            IsSelected = selected;
            if (ring != null) ring.Refresh();
        }

        public void SetHovered(bool hovered)
        {
            if (IsHovered == hovered) return;
            IsHovered = hovered;
            if (ring != null) ring.Refresh();
        }
    }
}
