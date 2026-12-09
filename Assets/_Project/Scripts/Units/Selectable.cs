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

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);
        void Start() => SetSelected(false);

        public void SetSelected(bool selected)
        {
            IsSelected = selected;
            if (selectionIndicator != null) selectionIndicator.SetActive(selected);
        }
    }
}
