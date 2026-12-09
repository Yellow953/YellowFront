using UnityEngine;

namespace YellowFront.Units
{
    /// <summary>World-space billboard health bar. Hidden at full health.</summary>
    public class HealthBar : MonoBehaviour
    {
        [SerializeField] GameObject visual;
        [SerializeField] Transform fill;
        [SerializeField] float width = 2f;

        Health health;
        Transform camT;

        void Start()
        {
            health = GetComponentInParent<Health>();
            camT = Camera.main != null ? Camera.main.transform : null;
        }

        void LateUpdate()
        {
            if (health == null) return;
            float f = health.Fraction;
            bool show = f < 0.999f;
            if (visual.activeSelf != show) visual.SetActive(show);
            if (!show) return;
            if (camT != null) transform.rotation = camT.rotation;
            fill.localScale = new Vector3(width * f, fill.localScale.y, 1f);
            fill.localPosition = new Vector3(-(1f - f) * width * 0.5f, 0f, -0.001f);
        }
    }
}
