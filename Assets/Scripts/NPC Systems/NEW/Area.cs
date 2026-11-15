using UnityEngine;
using UnityEngine.AI;

namespace NPC_Systems
{
    public class Area : MonoBehaviour
    {
        public float Radius = 20f;

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawWireSphere(transform.position, Radius);
        }


        public Vector3 GetRandomPoint()
        {
            Vector3 randomDirection = Random.insideUnitSphere * Radius;
            randomDirection.y = 0f; // Keep the point on the same horizontal plane

            Vector3 randomPoint = transform.position + randomDirection;

            NavMeshHit hit;
            Vector3 finalPosition = transform.position; // Default to the center of the area

            if (NavMesh.SamplePosition(randomPoint, out hit, 2f, 1)) //maxDistance of 2 units and area mask of 1, LIMIT TO ONLY TWICE THE HEIGHT OF AGENT.
            {
                finalPosition = hit.position;
            }

            return finalPosition;
        }
    }
}
