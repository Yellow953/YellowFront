using UnityEngine;

namespace YellowFront.Core
{
    /// <summary>A point light that fades out quickly (muzzle flashes, explosions), or flickers (fires).</summary>
    [RequireComponent(typeof(Light))]
    public class FlashLight : MonoBehaviour
    {
        [SerializeField] float duration = 0.12f;
        [SerializeField] bool flicker;

        Light lamp;
        float start, intensity;

        public void Configure(float seconds, bool flickering) { duration = seconds; flicker = flickering; }

        void Awake()
        {
            lamp = GetComponent<Light>();
            intensity = lamp.intensity;
            start = Time.time;
        }

        void Update()
        {
            if (flicker) lamp.intensity = intensity * (0.7f + 0.6f * Mathf.PerlinNoise(Time.time * 9f, start));
            else lamp.intensity = intensity * Mathf.Clamp01(1f - (Time.time - start) / duration);
        }
    }
}
