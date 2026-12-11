using UnityEngine;

namespace YellowFront.Units
{
    /// <summary>
    /// Switches an infantry model between its two upper bodies: weapon carried, or shouldered while firing (with a little kick).
    /// Some men are given the submachine-gun bodies (bodyB) so a squad does not look cloned.
    /// </summary>
    public class SoldierPose : MonoBehaviour
    {
        const float SubmachineGunShare = 0.25f;
        const float Kick = 0.07f;

        Transform carry, aim;
        UnitCombat combat;
        Vector3 aimRest, last;

        void Awake()
        {
            Transform body = null, bodyAim = null, bodyB = null, bodyBAim = null;
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "body") body = t;
                else if (t.name == "bodyAim") bodyAim = t;
                else if (t.name == "bodyB") bodyB = t;
                else if (t.name == "bodyBAim") bodyBAim = t;
            }
            combat = GetComponent<UnitCombat>();
            bool smg = bodyB != null && bodyBAim != null && Random.value < SubmachineGunShare;
            carry = smg ? bodyB : body;
            aim = smg ? bodyBAim : bodyAim;
            foreach (var t in new[] { body, bodyAim, bodyB, bodyBAim })
                if (t != null) t.gameObject.SetActive(t == carry);
            if (carry == null || aim == null || combat == null) { enabled = false; return; }
            aimRest = aim.localPosition;
            last = transform.position;
        }

        void Update()
        {
            if (Time.deltaTime <= 0f) return;
            float speed = (transform.position - last).magnitude / Time.deltaTime;
            last = transform.position;
            float since = Time.time - combat.LastShotTime;
            bool aiming = speed < 0.5f && since < combat.AimHold;
            if (aim.gameObject.activeSelf != aiming)
            {
                aim.gameObject.SetActive(aiming);
                carry.gameObject.SetActive(!aiming);
            }
            if (aiming) aim.localPosition = aimRest + Vector3.back * (Kick * Mathf.Clamp01(1f - since * 8f));
        }
    }
}
