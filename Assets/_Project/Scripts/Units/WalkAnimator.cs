using UnityEngine;

namespace YellowFront.Units
{
    /// <summary>
    /// Swings the separate legL / legR parts of an infantry model while the unit moves (pivots sit at the hips).
    /// Does nothing for models without those parts (vehicles, placeholders).
    /// </summary>
    public class WalkAnimator : MonoBehaviour
    {
        const float StrideDegrees = 32f;
        const float CyclesPerMetre = 0.42f;

        Transform legL, legR;
        Vector3 last;
        float phase, blend;

        void Awake()
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "legL") legL = t;
                else if (t.name == "legR") legR = t;
            }
            if (legL == null || legR == null) enabled = false;
            last = transform.position;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            float speed = Vector3.ProjectOnPlane(transform.position - last, Vector3.up).magnitude / dt;
            last = transform.position;

            blend = Mathf.MoveTowards(blend, speed > 0.3f ? 1f : 0f, dt * 6f);
            phase += speed * CyclesPerMetre * dt * Mathf.PI * 2f;
            float swing = Mathf.Sin(phase) * StrideDegrees * blend;
            legL.localRotation = Quaternion.Euler(swing, 0f, 0f);
            legR.localRotation = Quaternion.Euler(-swing, 0f, 0f);
        }
    }
}
