using UnityEngine;

namespace YellowFront.Core
{
    /// <summary>Faint ambient smoke (burnt ruins): full rate on High, half on Medium, off on Low. Costs nothing once disabled.</summary>
    [RequireComponent(typeof(ParticleSystem))]
    public class QualitySmoke : MonoBehaviour
    {
        ParticleSystem[] systems;
        float[] baseRate;
        int applied = -1;
        float next;

        void Awake()
        {
            systems = GetComponentsInChildren<ParticleSystem>();
            baseRate = new float[systems.Length];
            for (int i = 0; i < systems.Length; i++) baseRate[i] = systems[i].emission.rateOverTimeMultiplier;
        }

        void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 1f;
            int level = GraphicsApplier.CurrentLevel;
            if (level == applied) return;
            applied = level;
            float f = level == 0 ? 1f : level == 1 ? 0.5f : 0f;
            for (int i = 0; i < systems.Length; i++)
            {
                var em = systems[i].emission;
                em.rateOverTimeMultiplier = baseRate[i] * f;
                if (f <= 0f) systems[i].Clear(); 
            }
        }
    }
}
