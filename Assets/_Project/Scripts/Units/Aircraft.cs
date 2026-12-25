using System.Collections.Generic;
using UnityEngine;
using YellowFront.Buildings;
using YellowFront.Core;

namespace YellowFront.Units
{
    /// <summary>
    /// A plane. It waits on its airfield; an order makes it taxi to the runway and take off. It makes passes at its target
    /// until the ammunition is gone or there is nothing left to do, comes round to the runway, lands, taxis back and rearms.
    /// Fighters take off by themselves when an enemy plane comes near. It takes the same orders as ground troops (so
    /// selection, the HUD and the AI need no special cases).
    /// </summary>
    public class Aircraft : UnitCombat
    {
        enum State { Parked, TaxiOut, Takeoff, Flying, Returning, Landing, TaxiIn }
        enum Mission { None, Patrol, Attack }

        const float Altitude = 14f;
        const float LoiterTime = 18f;       // seconds over a patrol point before going home
        const float LoiterRadius = 14f;
        const float ScrambleRange = 90f;    // fighters defend this far around their field
        const float RearmPerShot = 1.2f;    // seconds on the ground per round of ammunition
        const float TaxiSpeed = 12f;
        const float HoldShort = 10f;        // waits this far (along the taxi route) from the line-up point for the runway
        const float QueueGap = 6.5f;        // between planes lined up on the taxiway
        const float ClearedAt = -11f;       // a plane rolling past here leaves room for the next to line up
        const float CornerRadius = 3f;      // taxi turns are rounded off by this much
        const float LiftSpeed = 16f;        // wheels leave the strip at this speed...
        const float LiftAt = 5f;            // ...about here along the runway
        const float FinalFrom = -62f;       // the straight run in starts here, beyond the runway's end
        const float ApproachHeight = 9f;
        const float TurnRadius = 18f;       // of the curve that brings a plane round onto that run
        const float TouchSpeed = 14f;

        State state = State.Parked;
        Mission mission;
        Building home;
        int slot = -1;
        Targetable prey, ward;
        Vector3 patrol;
        float speed, loiterLeft, breakAway, rearm, nextScan, nextFire, homeless;
        bool guarding, orderedOnGround;
        int ammo;
        Targetable self;
        Transform model, prop, gear;

        // a fixed path round the field, in the airfield's own space: x along the runway, y above its deck, z across
        readonly List<Vector3> route = new();
        float travelled, run, liftRun, approachSpeed;
        float joinAt;   // route left where this plane's lane meets the taxiway

        public override bool IsIdle => state == State.Parked && mission == Mission.None && ammo >= Data.ammo;
        /// <summary>Off the parking spot: taxiing, flying or landing.</summary>
        public bool Airborne => state != State.Parked;
        public int Ammo => ammo;
        public string StateName => state.ToString();
        bool Fighter => Data.canHitAir;
        public bool Arriving => state is State.Landing or State.TaxiIn;
        /// <summary>On the move towards a takeoff and not yet clear of the field's ground.</summary>
        bool Departing => state == State.TaxiOut && route.Count > 0 || state == State.Takeoff && run < ClearedAt;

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
            route.Clear();
            field.ReleaseRunway(this);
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

        /// <summary>Stays over the point (or the friend), going home only to rearm.</summary>
        public override void OrderGuard(Vector3 point, Targetable friend = null)
        {
            Send(Mission.Patrol, point, null);
            guarding = true;
            ward = friend;
        }

        public override void Stop()
        {
            mission = Mission.None;
            prey = null;
            Holding = false;
            guarding = false;
            if (state == State.Flying) GoHome();
            else if (state == State.TaxiOut)
            {
                if (route.Count == 0 || home == null) { if (home != null) Park(home, slot); return; }   // never left its spot
                BackToSpot();
            }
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
            guarding = false;
            ward = null;
            mission = what;
            prey = enemy;
            patrol = point;
            loiterLeft = LoiterTime;
            breakAway = 0f;
            orderedOnGround = state is State.Landing or State.TaxiIn;
            if (ammo <= 0) return;   // goes once rearmed
            if (state == State.Parked) { state = State.TaxiOut; route.Clear(); speed = 0f; }
            else if (state == State.Returning) state = State.Flying;
        }

        void GoHome()
        {
            state = State.Returning;
            route.Clear();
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

            switch (state)
            {
                case State.TaxiOut: TaxiOut(dt); break;
                case State.Takeoff: Takeoff(dt); break;
                case State.Flying: Sortie(dt); break;
                case State.Returning: Return(dt); break;
                case State.Landing: Land(dt); break;
                case State.TaxiIn: TaxiIn(dt); break;
            }
        }

        void Ground(float dt)
        {
            if (home == null) { Die(); return; }   // the field was destroyed under it
            unit.Health.Heal(unit.Health.Max * 0.06f * dt);
            if (ammo < Data.ammo)
            {
                rearm += dt;
                if (rearm >= RearmPerShot) { rearm = 0f; ammo++; }
                return;
            }
            if (mission != Mission.None)
            {
                bool keep = guarding;
                var friend = ward;
                Send(mission, patrol, prey);
                guarding = keep; ward = friend;
                return;
            }
            if (!Fighter || Holding || Time.time < nextScan) return;
            nextScan = Time.time + 0.5f;
            var intruder = Nearest(home.transform.position, ScrambleRange, true);
            if (intruder != null) Send(Mission.Attack, intruder.transform.position, intruder);
        }

        // ---------- paths ----------

        Vector3 Local(Vector3 world)
        {
            var l = home.transform.InverseTransformPoint(world);
            l.y -= Airfield.Deck;
            return l;
        }

        Vector3 World(Vector3 local) => Airfield.Point(home, local.x, local.z, local.y);

        void StartRoute()
        {
            travelled = 0f;
        }

        /// <summary>The point this far along the route.</summary>
        Vector3 Along(float distance)
        {
            for (int i = 1; i < route.Count; i++)
            {
                float length = Vector3.Distance(route[i - 1], route[i]);
                if (distance <= length && length > 0f) return Vector3.Lerp(route[i - 1], route[i], distance / length);
                distance -= length;
            }
            return route[^1];
        }

        /// <summary>Moves along the route at the current speed, nose first. True at its end.</summary>
        bool Follow(float dt)
        {
            travelled += speed * dt;
            bool there = RouteLeft() <= 0f;
            var here = Along(travelled);
            var at = World(here);
            if (here.y > 1f) at.y = Mathf.Max(at.y, Building.GroundHeight(at) + 4f);   // clear the hills
            // face a little way ahead, so the nose swings evenly instead of stepping from one stretch to the next
            var dir = Flat(World(Along(travelled + 1.5f)) - World(here));
            if (!there && dir.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), (here.y > 1f ? 150f : 420f) * dt);
            transform.position = at;
            return there;
        }

        float RouteLeft()
        {
            float total = 0f;
            for (int i = 1; i < route.Count; i++) total += Vector3.Distance(route[i - 1], route[i]);
            return total - travelled;
        }

        /// <summary>A taxi route through these corners, each rounded off so the plane rolls through the turn.</summary>
        void TaxiRoute(params Vector3[] corners)
        {
            route.Clear();
            route.Add(corners[0]);
            for (int i = 1; i < corners.Length - 1; i++)
            {
                Vector3 a = corners[i - 1], b = corners[i], c = corners[i + 1];
                float cut = Mathf.Min(CornerRadius, Vector3.Distance(a, b) * 0.5f, Vector3.Distance(b, c) * 0.5f);
                Vector3 from = b + (a - b).normalized * cut, to = b + (c - b).normalized * cut;
                for (int k = 0; k <= 6; k++)
                {
                    float t = k / 6f;
                    route.Add(Vector3.Lerp(Vector3.Lerp(from, b, t), Vector3.Lerp(b, to, t), t));
                }
            }
            route.Add(corners[^1]);
            StartRoute();
        }

        static Vector3 At(float x, float z) => new(x, 0f, z);

        // ---------- on the ground ----------

        /// <summary>
        /// Rolls along the taxi route, gathering speed and easing off at the end, and no further than leaves
        /// <paramref name="keep"/> metres of it to go. True on arrival at the end.
        /// </summary>
        bool Taxi(float dt, float keep = 0f)
        {
            float room = RouteLeft() - keep;
            speed = Mathf.MoveTowards(speed, Mathf.Min(TaxiSpeed, 2.5f + RouteLeft() * 1.2f), 9f * dt);
            speed = Mathf.Min(speed, Mathf.Max(0f, room) * 2.5f + (keep > 0f ? 0.5f : TaxiSpeed));
            if (keep > 0f) speed = Mathf.Min(speed, Mathf.Max(0f, room) / dt);
            return Follow(dt);
        }

        void TaxiOut(float dt)
        {
            if (home == null) { Die(); return; }
            float slotX = Airfield.SlotX[slot];
            if (route.Count == 0)
            {
                // waits on its spot while a landed plane is still on the ground
                if (home.ArrivalOnField) return;
                TaxiRoute(At(slotX, Airfield.SlotZ), At(slotX, Airfield.TaxiZ), At(Airfield.RunwayStart, Airfield.TaxiZ),
                    At(Airfield.RunwayStart, Airfield.RunwayZ), At(Airfield.RunwayStart + 6f, Airfield.RunwayZ));
                joinAt = RouteLeft() - (Airfield.TaxiZ - Airfield.SlotZ) + 1f;
            }
            if (!Taxi(dt, QueueLimit())) return;
            var want = Quaternion.LookRotation(home.transform.right);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, want, 120f * dt);
            if (Quaternion.Angle(transform.rotation, want) > 0.5f) return;
            state = State.Takeoff;
            speed = 0f;
            run = Local(transform.position).x;
            liftRun = 0f;
        }

        /// <summary>How much of its route a plane on the way out must leave untravelled for now.</summary>
        float QueueLimit()
        {
            float left = RouteLeft();
            float limit = HoldShort;
            bool inLane = left > joinAt + 0.5f;
            foreach (var other in home.Planes)
            {
                if (other == null || other == this || other.state != State.TaxiOut || other.route.Count == 0) continue;
                float theirs = other.RouteLeft();
                if (theirs > other.joinAt + 0.5f) continue;   // still in its own lane
                // give way before pulling out; on the taxiway, keep behind the one ahead
                if (inLane) { if (Mathf.Abs(theirs - joinAt) < QueueGap) limit = Mathf.Max(limit, joinAt + 3f); }
                else if (theirs < left) limit = Mathf.Max(limit, theirs + QueueGap);
            }
            // the head of the queue takes a free runway early enough not to brake for the hold point
            if (limit <= HoldShort && left <= HoldShort + 8f && home.ClaimRunway(this)) return 0f;
            return limit;
        }

        /// <summary>A long roll down the strip, then a climb straight ahead that steepens gently.</summary>
        void Takeoff(float dt)
        {
            if (home == null) { GoHome(); return; }
            float accel = liftRun > 0f ? 8f : LiftSpeed * LiftSpeed / (2f * (LiftAt - (Airfield.RunwayStart + 6f)));
            speed = Mathf.MoveTowards(speed, Mathf.Max(LiftSpeed, Data.moveSpeed), accel * dt);
            float step = speed * dt;
            run += step;
            if (run > LiftAt) liftRun += step;
            float slope = Mathf.Min(0.36f, liftRun * 0.03f);
            float height = liftRun < 12f ? 0.015f * liftRun * liftRun : 2.16f + 0.36f * (liftRun - 12f);
            transform.SetPositionAndRotation(Airfield.Point(home, run, Airfield.RunwayZ, height), Quaternion.LookRotation(home.transform.right));
            Pitch(-Mathf.Atan(slope) * Mathf.Rad2Deg, dt);
            if (run >= ClearedAt) home.ReleaseRunway(this);
            if (height < Altitude - 2f) return;
            home.ReleaseRunway(this);
            if (mission == Mission.None) GoHome(); else state = State.Flying;
        }

        /// <summary>Turns back from wherever it is on the way out to its spot.</summary>
        void BackToSpot()
        {
            var here = Local(transform.position);
            here.y = 0f;
            float slotX = Airfield.SlotX[slot];
            state = State.TaxiIn;
            if (here.z > Airfield.TaxiZ + 0.5f)
                TaxiRoute(here, At(here.x, Airfield.TaxiZ), At(slotX, Airfield.TaxiZ), At(slotX, Airfield.SlotZ));
            else
                TaxiRoute(here, At(slotX, Airfield.TaxiZ), At(slotX, Airfield.SlotZ));
        }

        void TaxiIn(float dt)
        {
            if (home == null) { Die(); return; }
            Pitch(0f, dt);
            if (!Taxi(dt)) return;
            // swing round to face out again
            var want = home.transform.rotation;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, want, 160f * dt);
            if (Quaternion.Angle(transform.rotation, want) > 1f) return;

            var keepMission = mission;
            bool keep = guarding || orderedOnGround || keepMission == Mission.Attack && prey != null;
            Park(home, slot);
            orderedOnGround = false;
            if (keep) mission = keepMission;   // finish the job after rearming
        }

        void Pitch(float degrees, float dt)
        {
            if (model != null) model.localRotation = Quaternion.Slerp(model.localRotation, Quaternion.Euler(degrees, 0f, 0f), 4f * dt);
        }

        // ---------- landing ----------

        /// <summary>
        /// The shortest way from here, on this heading, to the start of the final run pointing down the runway: a turn, a
        /// straight and another turn, all of one radius (a Dubins path). The height changes evenly along it.
        /// </summary>
        void PlanApproach()
        {
            var here = Local(transform.position);
            var facing = home.transform.InverseTransformDirection(transform.forward);
            float th0 = Mathf.Atan2(facing.z, facing.x), r = TurnRadius;
            var p0 = new Vector2(here.x, here.z);
            var p1 = new Vector2(FinalFrom, Airfield.RunwayZ);
            static Vector2 Left(float h) => new(-Mathf.Sin(h), Mathf.Cos(h));
            static float Wrap(float a) { a = Mathf.Repeat(a, Mathf.PI * 2f); return a > Mathf.PI * 2f - 0.02f ? 0f : a; }

            float best = float.MaxValue, turnA = 0f, turnB = 0f, heading = 0f, straight = 0f;
            int sideA = 1, sideB = 1;
            foreach (int s0 in new[] { 1, -1 })
                foreach (int s1 in new[] { 1, -1 })
                {
                    Vector2 d = p1 + Left(0f) * (s1 * r) - (p0 + Left(th0) * (s0 * r));
                    float length = d.magnitude, phi = Mathf.Atan2(d.y, d.x);
                    if (s0 != s1)
                    {
                        if (length < 2f * r) continue;
                        phi += s0 * Mathf.Asin(2f * r / length);
                        length = Mathf.Sqrt(length * length - 4f * r * r);
                    }
                    float a = Wrap(s0 * (phi - th0)), b = Wrap(s1 * -phi), total = r * (a + b) + length;
                    if (total >= best) continue;
                    best = total; turnA = a; turnB = b; heading = phi; straight = length; sideA = s0; sideB = s1;
                }

            route.Clear();
            var points = new List<Vector2> { p0 };
            void Arc(int side, float from, float sweep)
            {
                var centre = points[^1] + Left(from) * (side * r);
                int n = Mathf.CeilToInt(sweep * r / 1.5f);
                for (int i = 1; i <= n; i++) points.Add(centre - Left(from + side * sweep * i / n) * (side * r));
            }
            Arc(sideA, th0, turnA);
            points.Add(points[^1] + new Vector2(Mathf.Cos(heading), Mathf.Sin(heading)) * straight);
            Arc(sideB, heading, turnB);
            points[^1] = p1;

            float along = 0f, whole = Mathf.Max(1f, best);
            for (int i = 0; i < points.Count; i++)
            {
                if (i > 0) along += Vector2.Distance(points[i - 1], points[i]);
                float height = Mathf.Lerp(here.y, ApproachHeight, Mathf.SmoothStep(0f, 1f, along / whole));
                route.Add(new Vector3(points[i].x, height, points[i].y));
            }
            StartRoute();
        }

        /// <summary>One full circle at the start of the final run, while something else has the field.</summary>
        void PlanHold()
        {
            route.Clear();
            for (int i = 0; i <= 48; i++)
            {
                float a = i / 48f * Mathf.PI * 2f;
                route.Add(new Vector3(FinalFrom + Mathf.Sin(a) * TurnRadius, ApproachHeight, Airfield.RunwayZ + (1f - Mathf.Cos(a)) * TurnRadius));
            }
            StartRoute();
        }

        // ---------- in the air ----------

        void Sortie(float dt)
        {
            if (ammo <= 0) { GoHome(); return; }
            if (prey != null && (!TargetValid(prey) || prey.Hidden && unit.Team == GameContext.Instance.PlayerTeam)) prey = null;
            if (guarding && ward != null) patrol = ward.transform.position;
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
                if (!guarding) patrol = prey.transform.position;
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
            if (guarding) return;
            loiterLeft -= dt;
            if (loiterLeft <= 0f) { mission = Mission.None; GoHome(); }
        }

        /// <summary>Comes round onto the final run, and waits there if the field is busy.</summary>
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
            if (route.Count == 0) PlanApproach();
            speed = Mathf.MoveTowards(speed, Mathf.Max(TouchSpeed, Data.moveSpeed * 0.7f), 7f * dt);
            var was = transform.eulerAngles.y;
            bool there = Follow(dt);
            Bank(Mathf.DeltaAngle(was, transform.eulerAngles.y) / dt, dt);
            if (!there) return;
            // planes on their way out go first
            foreach (var other in home.Planes)
                if (other != null && other != this && other.Departing) { PlanHold(); return; }
            if (!home.ClaimRunway(this)) { PlanHold(); return; }
            state = State.Landing;
            run = FinalFrom;
            approachSpeed = speed;
        }

        /// <summary>Down a straight glide, flaring into the touchdown, then braking along the strip.</summary>
        void Land(float dt)
        {
            if (home == null) { GoHome(); return; }
            float rolled = Mathf.InverseLerp(Airfield.Touchdown, Airfield.RollOut, run);
            float t = Mathf.InverseLerp(FinalFrom, Airfield.Touchdown, run);
            speed = t < 1f ? Mathf.Lerp(approachSpeed, TouchSpeed, t) : Mathf.Sqrt(Mathf.Lerp(TouchSpeed * TouchSpeed, TaxiSpeed * TaxiSpeed * 0.36f, rolled));
            run = Mathf.Min(Airfield.RollOut, run + speed * dt);
            t = Mathf.InverseLerp(FinalFrom, Airfield.Touchdown, run);   // height must match where it is now
            float height = ApproachHeight * (1f - Mathf.SmoothStep(0f, 1f, t));
            transform.SetPositionAndRotation(Airfield.Point(home, run, Airfield.RunwayZ, height), Quaternion.LookRotation(home.transform.right));
            Pitch(t >= 1f ? 0f : t > 0.7f ? -5f : 7f, dt);
            if (run < Airfield.RollOut) return;
            state = State.TaxiIn;
            float slotX = Airfield.SlotX[slot];
            TaxiRoute(At(Airfield.RollOut, Airfield.RunwayZ), At(Airfield.RollOut + 4f, Airfield.RunwayZ), At(Airfield.RollOut + 4f, Airfield.TaxiZ),
                At(slotX, Airfield.TaxiZ), At(slotX, Airfield.SlotZ));
        }

        void Bank(float yawPerSecond, float dt)
        {
            if (model != null)
                model.localRotation = Quaternion.Slerp(model.localRotation, Quaternion.Euler(0f, 0f, -Mathf.Clamp(yawPerSecond / Data.turnSpeed, -1f, 1f) * 35f), 4f * dt);
        }

        void Steer(Vector3 goal, float dt, float altitude = Altitude, float throttle = 1f)
        {
            speed = Mathf.MoveTowards(speed, Data.moveSpeed * throttle, 12f * dt);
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
            float level = Building.GroundHeight(p) + altitude * Mathf.InverseLerp(6f, Data.moveSpeed * 0.45f, speed);
            p.y = Mathf.MoveTowards(transform.position.y, level, 9f * dt);
            transform.position = p;
            Bank(turned, dt);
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
                route.Clear();
                return true;
            }
            return false;
        }

        void Die() => unit.Health.TakeDamage(unit.Health.Max * 10f, null);
    }
}
