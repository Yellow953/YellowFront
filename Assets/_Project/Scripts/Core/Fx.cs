using UnityEngine;

namespace YellowFront.Core
{
    /// <summary>One-shot visual effects, loaded from Resources/Fx (built by Editor/FxBuilder).</summary>
    public static class Fx
    {
        static readonly System.Collections.Generic.Dictionary<string, GameObject> cache = new();

        /// <summary>Spawns an effect. With respectFog, nothing is shown where the player cannot currently see.</summary>
        public static GameObject Play(string name, Vector3 pos, Quaternion rot, bool respectFog = true)
        {
            var fog = FogOfWar.Instance;
            if (respectFog && fog != null && fog.FogEnabled && !fog.IsVisible(pos)) return null;
            if (!cache.TryGetValue(name, out var prefab) || prefab == null)
                cache[name] = prefab = Resources.Load<GameObject>($"Fx/{name}");
            if (prefab == null) return null;
            if (name == "Explosion") RuntimeDecals.Explosion(pos);
            return Object.Instantiate(prefab, pos, rot);
        }
    }
}
