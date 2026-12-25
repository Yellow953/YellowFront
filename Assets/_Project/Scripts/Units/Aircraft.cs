using UnityEngine;
using YellowFront.Buildings;
using YellowFront.Core;

namespace YellowFront.Units
{
    /// <summary>
    /// A plane. It waits on its airfield; an order sends it up. It makes passes at its target until the ammunition is gone or
    /// there is nothing left to do, flies home, lands, and rearms. Fighters take off by themselves when an enemy plane
    /// comes near. It takes the same orders as ground troops (so selection, the HUD and the AI need no special cases).
    /// </summary>
    public class Aircraft : UnitCombat
    {
        enum State { Parked, Flying, Returning }
        enum Mission { None, Patrol, Attack }

        const float Altitude = 14f;
        const float LoiterTime = 18f;       // seconds over a patrol point before going home
        const float LoiterRadius = 14f;
        const float ScrambleRange = 75f;    // fighters defend this far around their field
        const float RearmPerShot = 1.2f;    // seconds on the ground per round of ammunition

        State state = State.Parked;
        Mission mission;
        Building home;
        int slot = -1;
        Targetable prey;
        Vector3 patrol;
        float speed, loiterLeft, breakAway, rearm, nextScan, nextFire, homeless;
        int ammo;
        Targetable self;
        Transform model, prop, gear;

        public override bool IsIdle => state == State.Parked && mission == Mission.None && ammo >= Data.ammo;
        public bool Airborne => state != State.Parked;
        public int Ammo => ammo;
        bool Fighter => Data.canHitAir;

        protected override void Awake()
        {
            base.Awake();
            self = GetComponent<Targetable>();
            ammo = Data.ammo;
            model = transform.Find("Model");
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "prop") prop = t;
                else if (t.name == "gear") gear = t;
            }
        }

        /// <summary>Puts a newly built (or landed) plane on its spot.</summary>
        public void Park(Building field, int parkingSlot)
        {
            home = field;
            slot = parkingSlot;
            state = State.Parked;
            mission = Mission.None;
            speed = 0f;
            self.Airborne = false;
            transform.SetPositionAndRotation(field.SlotPosition(slot), field.transform.rotation);
            if (model != null) model.localRotation = Quaternion.identity;
            if (gear != null) gear.gameObject.SetActive(true);
        }

        // ---------- orders ----------

        public override void OrderMove(Vector3 point, float sampleRadius = 5f) => Send(Mission.Patrol, point, null);
        public override void OrderAttackMove(Vector3 point) => Send(Mission.Patrol, point, null);

        public override void OrderAttack(Targetable enemy)
        {
            if (CanHit(enemy)) Send(Mission.Attack, enemy.transform.position, enemy);
        }

        public override void Stop()
        {
            mission = Mission.None;
            prey = null;
            Holding = false;
            if (state == State.Flying) state = State.Returning;
        }

        /// <summary>Stay down: fighters do not scramble.</summary>
        public override void HoldPosition()
        {
            Stop();
            Holding = true;
        }

        void Send(Mission what, Vector3 point, Targetable enemy)
        {
            Holding = false;
            mission = what;
            prey = enemy;
            patrol = point;
            loiterLeft = LoiterTime;
            breakAway = 0f;
            if (ammo <= 0) return;   // goes once rearmed
            if (state == State.Parked) speed = 4f;
            state = State.Flying;
        }

        // ---------- flight ----------

        protected override void Update()
        {
            FadeTracer();
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (prop != null && Airborne) prop.Rotate(0f, 0f, 1500f * dt, Space.Self);

            if (state == State.Parked) { Ground(dt); return; }

            // off the ground: only anti-air can reach it, and the wheels come up
            bool high = transform.position.y - Building.GroundHeight(transform.position) > 3f;
            self.Airborne = high;
            if (gear != null && gear.gameObject.activeSelf == high) gear.gameObject.SetActive(!high);

            if (state == State.Flying) Sortie(dt);
            else Return(dt);
        }

        void Ground(float dt)
        {
            if (home == null) { Die(); return; }   // the field was destroyed under it
            unit.Health.Heal(unit.Health.Max * 0.03f * dt);
            if (ammo < Data.ammo)
            {
                rearm += dt;
                if (rearm >= RearmPerShot) { rearm = 0f; ammo++; }
                return;
            }
            if (mission != Mission.None) { Send(mission, patrol, prey); return; }
            if (!Fighter || Holding || Time.time < nextScan) return;
            nextScan = Time.time + 0.5f;
            var intruder = Nearest(home.transform.position, ScrambleRange, true);
            if (intruder != null) Send(Mission.Attack, intruder.transform.position, intruder);
        }

        void Sortie(float dt)
        {
            if (ammo <= 0) { state = State.Returning; return; }
            if (prey != null && (!TargetValid(prey) || prey.Hidden && unit.Team == GameContext.Instance.PlayerTeam)) prey = null;
            if (prey == null && Time.time >= nextScan)
            {
                nextScan = Time.time + 0.4f;
                // look round the patrol point; a fighter goes for planes first
                prey = Fighter ? Nearest(transform.position, Data.sightRange, true) : null;
                if (prey == null) prey = Nearest(transform.position, Data.sightRange, false);
            }

            Vector3 here = transform.position;
            if (prey != null)
            {
                patrol = prey.transform.position;
                Vector3 to = Flat(prey.transform.position - here);
                float dist = to.magnitude;
                if (breakAway > 0f) { breakAway -= dt; Steer(here + transform.forward * 20f, dt); return; }   // fly on past, then come round
                Steer(prey.transform.position, dt);
                float off = Vector3.Angle(Flat(transform.forward), to);
                if (dist <= Data.attackRange && dist >= Data.minRange && off < 18f && Time.time >= nextFire)
                {
                    nextFire = Time.time + Data.attackInterval;
                    ammo--;
                    Fire(prey);
                    if (Data.splashRadius > 0f) breakAway = 1.6f;
                }
                if (dist < 6f && !prey.Airborne) breakAway = 1.4f;
                return;
            }

            // nothing to shoot: go to the point and circle it
            Vector3 flat = Flat(patrol - here);
            if (flat.magnitude > LoiterRadius * 1.5f) { Steer(patrol, dt); return; }
            var radial = flat.sqrMagnitude > 0.1f ? -flat.normalized : transform.right;
            Steer(patrol + Quaternion.Euler(0f, 50f, 0f) * radial * LoiterRadius, dt);
            loiterLeft -= dt;
            if (loiterLeft <= 0f) { mission = Mission.None; state = State.Returning; }
        }

        void Return(float dt)
        {
            if (home == null && !FindField())
            {
                // nowhere to land: circle until the fuel runs out
                homeless += dt;
                Steer(transform.position + Quaternion.Euler(0f, 40f, 0f) * transform.forward * 10f, dt);
                if (homeless > 25f) Die();
                return;
            }
            Vector3 spot = home.SlotPosition(slot);
            Vector3 flat = Flat(spot - transform.position);
            float d = flat.magnitude;
            if (d > 16f) { Steer(spot, dt); return; }

            // final approach: straight in, slowing and sinking
            speed = Mathf.MoveTowards(speed, Mathf.Max(5f, d), 20f * dt);
            var p = transform.position;
            var next = Vector3.MoveTowards(new Vector3(p.x, 0f, p.z), new Vector3(spot.x, 0f, spot.z), speed * dt);
            next.y = Mathf.MoveTowards(p.y, spot.y + Mathf.Max(0f, d - 3f) * 0.8f, 12f * dt);
            if (d > 0.5f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(flat), 300f * dt);
            transform.position = next;
            if (model != null) model.localRotation = Quaternion.identity;
            if (d <= 0.5f && next.y - spot.y < 0.3f)
            {
                var keep = mission;
                Park(home, slot);
                mission = ammo < Data.ammo && keep == Mission.Attack && prey != null ? keep : Mission.None;   // finish the job after rearming
            }
        }

        void Steer(Vector3 goal, float dt)
        {
            speed = Mathf.MoveTowards(speed, Data.moveSpeed, 12f * dt);
            Vector3 dir = Flat(goal - transform.position);
            float yaw = transform.eulerAngles.y, turned = 0f;
            if (dir.sqrMagnitude > 0.5f)
            {
                float want = Quaternion.LookRotation(dir).eulerAngles.y;
                float next = Mathf.MoveTowardsAngle(yaw, want, Data.turnSpeed * dt);
                turned = Mathf.DeltaAngle(yaw, next) / dt;
                yaw = next;
            }
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var p = transform.position + transform.forward * speed * dt;
            // climb as it gathers speed
            float level = Building.GroundHeight(p) + Altitude * Mathf.InverseLerp(6f, Data.moveSpeed * 0.8f, speed);
            p.y = Mathf.MoveTowards(transform.position.y, level, 9f * dt);
            transform.position = p;
            if (model != null)
                model.localRotation = Quaternion.Slerp(model.localRotation, Quaternion.Euler(0f, 0f, -turned / Data.turnSpeed * 35f), 4f * dt);
        }

        Targetable Nearest(Vector3 from, float range, bool planes)
        {
            Targetable best = null;
            float bd = range * range;
            foreach (var t in Targetable.All)
            {
                if (t.Team == unit.Team || t.Team < 0 || t.Airborne != planes || !CanHit(t) || t.Health.IsDead) continue;
                if (t.Hidden && unit.Team == GameContext.Instance.PlayerTeam) continue;
                if (!planes && t.IsBuilding) continue;   // buildings only on a direct order
                float d = Flat(t.transform.position - from).sqrMagnitude;
                if (d < bd) { bd = d; best = t; }
            }
            return best;
        }

        bool FindField()
        {
            foreach (var b in Building.All)
            {
                if (b.Team != unit.Team || b.Data.aircraftSlots <= 0 || !b.IsConstructed || b.FreeAircraftSlots <= 0) continue;
                int s = b.ClaimSlot(this);
                if (s < 0) continue;
                home = b;
                slot = s;
                homeless = 0f;
                return true;
            }
            return false;
        }

        void Die() => unit.Health.TakeDamage(unit.Health.Max * 10f, null);
    }
}
