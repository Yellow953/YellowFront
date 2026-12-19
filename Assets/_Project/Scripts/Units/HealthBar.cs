using UnityEngine;

namespace YellowFront.Units
{
    /// <summary>
    /// World-space billboard health bar. Shown while the unit is selected, hovered, or was hurt in the last few seconds. Segmented
    /// (one notch per ~50 hp), green to amber to red, and kept at a steady on-screen size when the camera zooms.
    /// </summary>
    public class HealthBar : MonoBehaviour
    {
        [SerializeField] GameObject visual;
        [SerializeField] Transform fill;
        [SerializeField] float width = 2f;

        Health health;
        Selectable selectable;
        Renderer fillRenderer;
        MaterialPropertyBlock block;
        Transform camT;
        Camera cam;
        float lastHurt = -100f;
        const float HurtShowTime = 4f;

        void Start()
        {
            health = GetComponentInParent<Health>();
            selectable = GetComponentInParent<Selectable>();
            cam = Camera.main;
            camT = cam != null ? cam.transform : null;
            if (health != null) health.Damaged += OnDamaged;
            fillRenderer = fill.GetComponent<Renderer>();
            block = new MaterialPropertyBlock();
            BuildSegments();
        }

        void OnDestroy() { if (health != null) health.Damaged -= OnDamaged; }
        void OnDamaged(Unit by) => lastHurt = Time.time;

        void BuildSegments()
        {
            var back = visual.transform.Find("Back");
            if (back == null || health == null) return;
            int n = Mathf.Clamp(Mathf.RoundToInt(health.Max / 50f), 2, 10);
            var backRenderer = back.GetComponent<Renderer>();
            for (int i = 1; i < n; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = "Notch";
                Destroy(q.GetComponent<Collider>());
                q.transform.SetParent(visual.transform, false);
                float x = -width * 0.5f + width * i / n;
                q.transform.localPosition = new Vector3(x, 0f, -0.08f);
                q.transform.localScale = new Vector3(0.035f, back.localScale.y, 1f);
                var r = q.GetComponent<Renderer>();
                r.sharedMaterial = backRenderer.sharedMaterial;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        void LateUpdate()
        {
            if (health == null) return;
            bool show = !health.IsDead && (health.Fraction < 0.999f) &&
                        ((selectable != null && (selectable.IsSelected || selectable.IsHovered)) || Time.time - lastHurt < HurtShowTime);
            // a full-health selected or hovered unit still shows its bar
            if (!show && !health.IsDead && selectable != null && (selectable.IsSelected || selectable.IsHovered)) show = true;
            if (visual.activeSelf != show) visual.SetActive(show);
            if (!show) return;
            if (camT != null)
            {
                transform.rotation = camT.rotation;
                // steady size on screen: scale with distance, but never shrink below the authored size
                float dist = Vector3.Distance(camT.position, transform.position);
                float s = Mathf.Clamp(dist / 38f, 0.8f, 2.4f);
                transform.localScale = Vector3.one * s;
            }
            float f = health.Fraction;
            fill.localScale = new Vector3(width * f, fill.localScale.y, 1f);
            fill.localPosition = new Vector3(-(1f - f) * width * 0.5f, 0f, -0.05f);
            fillRenderer.GetPropertyBlock(block);
            var c = f > 0.6f ? new Color(0.43f, 0.74f, 0.5f) : f > 0.3f ? Color.Lerp(WorldGfx.Amber, new Color(0.43f, 0.74f, 0.5f), (f - 0.3f) / 0.3f) : Color.Lerp(WorldGfx.Red, WorldGfx.Amber, f / 0.3f);
            block.SetColor("_BaseColor", c); block.SetColor("_Color", c);
            fillRenderer.SetPropertyBlock(block);
        }
    }
}
