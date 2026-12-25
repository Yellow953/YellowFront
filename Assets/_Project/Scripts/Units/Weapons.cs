using UnityEngine;
using YellowFront.Core;

namespace YellowFront.Units
{
    /// <summary>One shot, shared by units and static defences: shells and rockets fly, everything else hits at once.</summary>
    public static class Weapons
    {
        /// <summary>How far this weapon reaches a target (anti-air guns reach further up than along the ground).</summary>
        public static float Range(UnitData w, Targetable t) => t.Airborne && w.airRange > 0f ? w.airRange : w.attackRange;

        /// <param name="shooter">Null for a static defence.</param>
        /// <param name="cannon">Heavy muzzle blast and boom instead of a rifle's.</param>
        public static void Fire(UnitData w, Unit shooter, int team, Vector3 from, Targetable target, bool cannon, LineRenderer tracer, float bonus)
        {
            if (w.splashRadius > 0f)   // projectiles that fly and burst
            {
                Shellfire.Salvo(shooter, team, from, target.transform.position, w.salvo, w.damage * bonus, w.splashRadius, w.damageType, Shellfire.RoundFor(w));
                return;
            }

            Vector3 to = target.transform.position + Vector3.up * (target.Airborne ? 0f : 1f) + Random.insideUnitSphere * (target.IsBuilding ? 2f : 0.5f);
            float dmg = w.damage * DamageTable.Multiplier(w.damageType, target.Armor) * bonus;
            if (w.damageType == DamageType.SmallArms && target.Armor == ArmorType.Infantry && Cover.Protects(target.transform.position))
                dmg *= Cover.DamageFactor;
            var aim = to - from;
            if (aim.sqrMagnitude > 0.01f)
            {
                Fx.Play(cannon ? "MuzzleCannon" : "MuzzleRifle", from, Quaternion.LookRotation(aim));
                if (w.damageType == DamageType.Flak && target.Airborne) Fx.Play("FlakBurst", to + Random.insideUnitSphere * 2.5f, Quaternion.identity);
                else Fx.Play(cannon ? "HitCannon" : "HitRifle", to, Quaternion.Euler(-90f, 0f, 0f));
            }
            bool flak = w.damageType == DamageType.Flak;
            tracer.widthMultiplier = cannon ? 0.2f : flak ? 0.14f : w.isAircraft ? 0.12f : 0.05f;
            // a short streak somewhere along the flight path, not a beam joining shooter and target
            float head = Random.Range(0.35f, 0.9f), length = Mathf.Min(0.5f, (cannon ? 7f : flak ? 6f : 3.5f) / Mathf.Max(1f, Vector3.Distance(from, to)));
            tracer.SetPosition(0, Vector3.Lerp(from, to, Mathf.Max(0f, head - length)));
            tracer.SetPosition(1, Vector3.Lerp(from, to, head));
            tracer.enabled = true;
            var sound = flak ? SfxKind.Flak : w.damageType == DamageType.AntiTank ? SfxKind.Cannon : w.attackInterval < 0.6f ? SfxKind.MachineGun : SfxKind.Rifle;
            Sfx.Play(sound, from, sound == SfxKind.MachineGun ? 0.09f : 0.04f);
            target.Health.TakeDamage(dmg, shooter);
        }

        public static LineRenderer MakeTracer(GameObject host, Material material)
        {
            var tracer = host.AddComponent<LineRenderer>();
            tracer.positionCount = 2;
            tracer.widthMultiplier = 0.08f;
            tracer.useWorldSpace = true;
            tracer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tracer.sharedMaterial = material;
            tracer.enabled = false;
            return tracer;
        }
    }
}
