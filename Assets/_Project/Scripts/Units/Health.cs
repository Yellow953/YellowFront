using System;
using UnityEngine;
using YellowFront.Core;

namespace YellowFront.Units
{
    public class Health : MonoBehaviour
    {
        public float Max { get; private set; }
        public float Current { get; private set; }
        public bool IsDead => Current <= 0f;
        public float Fraction => Max > 0f ? Current / Max : 0f;

        /// <summary>Time of the last hit taken (repairs wait until the shooting stops).</summary>
        public float LastHurtTime { get; private set; } = -100f;

        /// <summary>Raised once on death, with the killer (may be null).</summary>
        public event Action<Health, Unit> Died;

        /// <summary>Raised when hurt but not killed, with the attacker (may be null).</summary>
        public event Action<Unit> Damaged;

        /// <summary>Raised for every hit that does not kill, anywhere (the HUD's "under attack" alert).</summary>
        public static event Action<Health> Hurt;

        public void Init(float max)
        {
            Max = max;
            Current = max;
        }

        public void SetCurrent(float value) => Current = Mathf.Clamp(value, 0.01f, Max);

        public void Heal(float amount)
        {
            if (IsDead) return;
            Current = Mathf.Min(Max, Current + amount);
        }

        public void TakeDamage(float amount, Unit attacker)
        {
            if (IsDead) return;
            if (TryGetComponent<Unit>(out var self)) amount *= self.Toughness;
            Current = Mathf.Max(0f, Current - amount);
            LastHurtTime = Time.time;
            if (Current > 0f) { Damaged?.Invoke(attacker); Hurt?.Invoke(this); return; }
            Sfx.Play(Max >= 300f ? SfxKind.ExplosionBig : SfxKind.ExplosionSmall, transform.position, 0.08f);
            if (attacker != null) attacker.AddKill();
            Died?.Invoke(this, attacker);
            Wreckage.Spawn(this);
            Destroy(gameObject);
        }
    }
}
