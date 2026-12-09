using UnityEngine;
using UnityEngine.AI;

namespace YellowFront.Units
{
    /// <summary>Moves a unit with a NavMeshAgent. Requires a baked NavMesh.</summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class UnitMover : MonoBehaviour
    {
        NavMeshAgent agent;
        public NavMeshAgent Agent => agent != null ? agent : (agent = GetComponent<NavMeshAgent>());

        void Awake() => agent = GetComponent<NavMeshAgent>();

        public bool HasArrived => !agent.pathPending && (!agent.hasPath || agent.remainingDistance <= agent.stoppingDistance + 0.1f);

        /// <param name="sampleRadius">How far to search for walkable ground. Use a large value when the point may be inside a building.</param>
        public void MoveTo(Vector3 destination, float sampleRadius = 5f)
        {
            agent.stoppingDistance = 0.3f;
            if (NavMesh.SamplePosition(destination, out var hit, sampleRadius, NavMesh.AllAreas))
                agent.SetDestination(hit.position);
        }

        public void Stop() => agent.ResetPath();
    }
}
