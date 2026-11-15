using UnityEngine;
using UnityEngine.AI;

namespace NPC_Systems
{
    public abstract class Formation : ScriptableObject
    {

        protected Vector3 AdjustPosition(Vector3 position, Vector3 leaderPosition)
        {
            if (NavMesh.Raycast(leaderPosition, position, out NavMeshHit hit, NavMesh.AllAreas))
            {
                // If the raycast hits an obstacle, adjust the position to the hit point
                return hit.position;
            }
            else
            {
                // If no obstacle is hit, return the original position
                return position;
            }
        }

        public abstract Vector3 GetPosition(NonPC npc, Group group);
    }
}
