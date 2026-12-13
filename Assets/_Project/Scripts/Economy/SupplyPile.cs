using System.Collections.Generic;
using UnityEngine;

namespace YellowFront.Economy
{
    /// <summary>A finite stock of crates on the map. Supply trucks carry it home; it shrinks as it is used up.</summary>
    public class SupplyPile : MonoBehaviour
    {
        public static readonly List<SupplyPile> All = new();
        public const float Radius = 3.5f;

        public float capacity = 6000f;
        [SerializeField] Transform visual;

        public float Remaining { get; private set; }

        void Awake() => Remaining = capacity;
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public float Take(float amount)
        {
            float got = Mathf.Min(amount, Remaining);
            Remaining -= got;
            if (Remaining <= 0f) Destroy(gameObject);
            else if (visual != null) visual.localScale = new Vector3(1f, Mathf.Lerp(0.3f, 1f, Remaining / capacity), 1f);
            return got;
        }
    }
}
