using UnityEngine;
using UnityEngine.AI;

namespace YellowFront.Units
{
    /// <summary>Moves a unit with a NavMeshAgent. Requires a baked NavMesh.</summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class UnitMover : MonoBehaviour
    {
        NavMeshAgent agent;
        void Awake() => agent = GetComponent<NavMeshAgent>();

        public void MoveTo(Vector3 destination)
        {
            if (NavMesh.SamplePosition(destination, out var hit, 5f, NavMesh.AllAreas))
                agent.SetDestination(hit.position);
        }

        public void Stop() => agent.ResetPath();
    }
}
