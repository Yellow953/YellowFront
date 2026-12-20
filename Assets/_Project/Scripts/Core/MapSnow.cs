using UnityEngine;

namespace YellowFront.Core
{
    /// <summary>Per-map snow cover: sets the global the Weathered shader reads (0 = bare, 1 = every upward face is white).</summary>
    [ExecuteAlways]
    public class MapSnow : MonoBehaviour
    {
        [Range(0f, 1f)] public float amount;
        static readonly int Id = Shader.PropertyToID("_YF_SnowAmount");
        void OnEnable() => Shader.SetGlobalFloat(Id, amount);
        void Update() { if (!Application.isPlaying) Shader.SetGlobalFloat(Id, amount); }
        void OnValidate() => Shader.SetGlobalFloat(Id, amount);
    }
}
