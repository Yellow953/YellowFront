using UnityEngine;
using UnityEngine.AI;

namespace YellowFront.Units
{
    /// <summary>
    /// A unit's carried ammo and fuel. Ammo is spent per shot, fuel per metre travelled.
    /// No ammo = cannot fire. No fuel = cannot move. Refilled by SupplyManager near a supply point.
    /// A capacity of 0 in UnitData means that resource is unlimited.
    /// </summary>
    [RequireComponent(typeof(Unit))]
    public class UnitSupply : MonoBehaviour
    {
        Unit unit;
        NavMeshAgent agent;
        Vector3 last;

        UnitData D => unit.Data;

        public float Ammo { get; private set; }
        public float Fuel { get; private set; }
        public int Team => unit.Team;

        public bool UsesAmmo => D.ammoCapacity > 0f;
        public bool UsesFuel => D.fuelCapacity > 0f;
        public bool HasAmmo => !UsesAmmo || Ammo >= 1f;
        public bool HasFuel => !UsesFuel || Fuel > 0f;
        public float AmmoFraction => UsesAmmo ? Ammo / D.ammoCapacity : 1f;
        public float FuelFraction => UsesFuel ? Fuel / D.fuelCapacity : 1f;

        /// <summary>Supply points needed to refill this unit completely.</summary>
        public float NeedCost =>
            (UsesAmmo ? (1f - AmmoFraction) * D.ammoSupplyCost : 0f) +
            (UsesFuel ? (1f - FuelFraction) * D.fuelSupplyCost : 0f);

        void Awake()
        {
            unit = GetComponent<Unit>();
            agent = GetComponent<NavMeshAgent>();
            Ammo = D.ammoCapacity;
            Fuel = D.fuelCapacity;
        }

        void Start() => last = transform.position;

        void Update()
        {
            if (UsesFuel)
            {
                Vector3 d = transform.position - last;
                d.y = 0f;
                Fuel = Mathf.Max(0f, Fuel - d.magnitude);
                agent.speed = Fuel > 0f ? D.moveSpeed : 0f;
            }
            last = transform.position;
        }

        public bool TryUseAmmo()
        {
            if (!UsesAmmo) return true;
            if (Ammo < 1f) return false;
            Ammo -= 1f;
            return true;
        }

        /// <summary>Adds supply points to the unit: ammo is filled first, then fuel. Returns nothing; excess is ignored.</summary>
        public void Receive(float points)
        {
            if (UsesAmmo && D.ammoSupplyCost > 0f)
            {
                float cost = (1f - AmmoFraction) * D.ammoSupplyCost;
                float used = Mathf.Min(points, cost);
                Ammo = Mathf.Min(D.ammoCapacity, Ammo + used / D.ammoSupplyCost * D.ammoCapacity);
                points -= used;
            }
            if (UsesFuel && D.fuelSupplyCost > 0f && points > 0f)
            {
                float cost = (1f - FuelFraction) * D.fuelSupplyCost;
                float used = Mathf.Min(points, cost);
                Fuel = Mathf.Min(D.fuelCapacity, Fuel + used / D.fuelSupplyCost * D.fuelCapacity);
            }
        }
    }
}
