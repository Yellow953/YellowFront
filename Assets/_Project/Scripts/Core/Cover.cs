using System.Collections.Generic;
using UnityEngine;

namespace YellowFront.Core
{
    /// <summary>Sandbags, barricades and rubble banks: infantry right beside them take far less rifle fire.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public class Cover : MonoBehaviour
    {
        public const float Reach = 2.6f;
        public const float DamageFactor = 0.5f;

        static readonly List<BoxCollider> all = new();
        BoxCollider box;

        void OnEnable() { box = GetComponent<BoxCollider>(); all.Add(box); }
        void OnDisable() => all.Remove(box);

        public static bool Protects(Vector3 position)
        {
            foreach (var b in all)
            {
                var d = b.ClosestPoint(position) - position;
                d.y = 0f;
                if (d.sqrMagnitude < Reach * Reach) return true;
            }
            return false;
        }
    }
}
