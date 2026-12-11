using System.Collections.Generic;
using UnityEngine;

namespace YellowFront.Units
{
    /// <summary>
    /// Walk cycle for the separate parts of an infantry model: thighs (legL / legR) swing from the hips, shins (kneeL / kneeR)
    /// bend as the leg comes forward and the upper body bobs. Does nothing for models without legs (vehicles, placeholders).
    /// </summary>
    public class WalkAnimator : MonoBehaviour
    {
        const float StrideDegrees = 30f;
        const float KneeDegrees = 50f;
        const float Bob = 0.05f;
        const float CyclesPerMetre = 0.42f;

        Transform legL, legR, kneeL, kneeR;
        readonly List<(Transform part, Vector3 rest)> bodies = new();
        Vector3 last;
        float phase, blend;

        void Awake()
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "legL") legL = t;
                else if (t.name == "legR") legR = t;
                else if (t.name == "kneeL") kneeL = t;
                else if (t.name == "kneeR") kneeR = t;
                else if (t.name.StartsWith("body")) bodies.Add((t, t.localPosition));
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
            // a negative thigh angle is forward: a knee folds while its thigh is travelling that way
            float travel = Mathf.Cos(phase);
            if (kneeL != null) kneeL.localRotation = Quaternion.Euler(Mathf.Max(0f, -travel) * KneeDegrees * blend, 0f, 0f);
            if (kneeR != null) kneeR.localRotation = Quaternion.Euler(Mathf.Max(0f, travel) * KneeDegrees * blend, 0f, 0f);
            // the aiming body is positioned by SoldierPose; it only shows when standing still
            float lift = Mathf.Abs(travel) * Bob * blend;
            foreach (var (part, rest) in bodies)
                if (!part.name.EndsWith("Aim")) part.localPosition = rest + Vector3.up * lift;
        }
    }
}
