using System.Collections.Generic;
using UnityEngine;

namespace YellowFront.Core
{
    /// <summary>
    /// Marks terrain (rock ridge, ruin, forest) that blocks line of sight. Needs a Collider: its XZ bounds are rasterised
    /// into the MapGrid. Movement blocking is handled separately by the baked NavMesh.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class VisionBlocker : MonoBehaviour
    {
        public static readonly List<VisionBlocker> All = new();

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public Bounds Bounds => GetComponent<Collider>().bounds;
    }
}
