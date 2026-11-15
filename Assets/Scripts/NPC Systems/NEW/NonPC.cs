using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.AI;

namespace NPC_Systems
{
    [SelectionBase]
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(SpriteAnimator))]

    public class NonPC : MonoBehaviour
    {
        [HideInInspector] public NavMeshAgent Agent;
        [HideInInspector] public SpriteAnimator SpriteAnimator;

        public bool InScene = true;
        public bool Wander = false;
        public Group Group = null;

        public Vector3 Direction { get; private set; } = Vector3.forward;

        public Vector3 Position => transform.position;

        public float CurrentSpeed
        {
            get { return Agent.velocity.magnitude; }
        }

        private void Awake()
        {
            Agent = GetComponent<NavMeshAgent>();
            SpriteAnimator = GetComponent<SpriteAnimator>();
        }

        private void Update()
        {
            if (CurrentSpeed > 0.1f)
            {
                Direction = Agent.velocity.normalized;
            }
        }
    }
}
