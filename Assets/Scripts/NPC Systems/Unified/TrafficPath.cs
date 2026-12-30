using System.Collections.Generic;
using UnityEngine;

namespace NPC_Systems
{
    /// <summary>
    /// A traffic path NPCs walk along. Place a start and end point, assign NPCs,
    /// and they walk start→end, despawn at the end, then respawn at the start.
    /// </summary>
    public class TrafficPath : MonoBehaviour
    {
        [Header("Path Points")]
        [Tooltip("Where NPCs spawn/enter the path.")]
        public Transform StartPoint;

        [Tooltip("Where NPCs exit/despawn.")]
        public Transform EndPoint;

        [Tooltip("Optional intermediate points NPCs walk through between start and end.")]
        public List<Transform> CurvePoints = new List<Transform>();

        [Header("Behavior")]
        [Tooltip("Base seconds between spawning new NPCs on this path.")]
        public float SpawnInterval = 3f;

        [Tooltip("Random variation added/subtracted from SpawnInterval (e.g. 1 = spawn every 2-4s).")]
        public float SpawnIntervalRandom = 1.5f;

        [Tooltip("Maximum NPCs on this path at once.")]
        public int MaxNPCs = 5;

        [Tooltip("Prefabs to spawn from. NPCs cycle through this list.")]
        public List<GameObject> Prefabs = new List<GameObject>();

        [Tooltip("Despawn NPCs at the end point (true) or loop them back to start (false).")]
        public bool DespawnAtEnd = true;

        [Header("Debug")]
        [SerializeField] int activeNPCs;

        float spawnTimer;
        int prefabIndex;
        readonly List<NonPC> pathNPCs = new List<NonPC>();

        public int ActiveNPCCount => activeNPCs;
        public IReadOnlyList<NonPC> NPCs => pathNPCs;

        private void Update()
        {
            if (Prefabs.Count == 0 || StartPoint == null || EndPoint == null)
                return;

            spawnTimer -= Time.deltaTime;
            if (spawnTimer <= 0f && activeNPCs < MaxNPCs)
            {
                spawnTimer = SpawnInterval + Random.Range(-SpawnIntervalRandom, SpawnIntervalRandom);
                SpawnNextNPC();
            }

            // clean up destroyed NPCs
            pathNPCs.RemoveAll(n => n == null);
            activeNPCs = pathNPCs.Count;
        }

        void SpawnNextNPC()
        {
            GameObject prefab = Prefabs[prefabIndex % Prefabs.Count];
            prefabIndex++;

            if (prefab == null)
                return;

            Vector3 spawnPos = StartPoint.position;
            // No forced rotation — SpriteAnimator handles facing during movement.
            GameObject go = Instantiate(prefab, spawnPos, prefab.transform.rotation);
            NonPC npc = go.GetComponent<NonPC>();

            if (npc == null)
            {
                Debug.LogWarning($"TrafficPath '{name}': prefab '{prefab.name}' has no NonPC component — skipping.", this);
                Destroy(go);
                return;
            }

            NPCPathFollower follower = npc.GetComponent<NPCPathFollower>();
            if (follower == null)
                follower = npc.gameObject.AddComponent<NPCPathFollower>();

            follower.SetPath(this);
            pathNPCs.Add(npc);
            activeNPCs = pathNPCs.Count;
        }

        public Vector3 StartPosition => StartPoint != null ? StartPoint.position : transform.position;
        public Vector3 EndPosition => EndPoint != null ? EndPoint.position : transform.position;

        /// <summary>Ordered route from start to end, including any curve points.</summary>
        public List<Vector3> GetRoute()
        {
            var route = new List<Vector3>(CurvePoints.Count + 2);
            if (StartPoint != null) route.Add(StartPoint.position);
            foreach (Transform point in CurvePoints)
                if (point != null) route.Add(point.position);
            if (EndPoint != null) route.Add(EndPoint.position);
            return route;
        }

        public void RemoveNPC(NonPC npc)
        {
            pathNPCs.Remove(npc);
            activeNPCs = pathNPCs.Count;
        }

        private void OnDrawGizmos()
        {
            List<Vector3> route = GetRoute();
            if (route.Count >= 2)
            {
                Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.9f);
                for (int i = 0; i < route.Count - 1; i++)
                    Gizmos.DrawLine(route[i], route[i + 1]);

                Gizmos.DrawWireSphere(route[0], 0.5f);
                Gizmos.DrawWireSphere(route[route.Count - 1], 0.5f);
                for (int i = 1; i < route.Count - 1; i++)
                    Gizmos.DrawWireSphere(route[i], 0.35f);

#if UNITY_EDITOR
                UnityEditor.Handles.Label(route[0] + Vector3.up, "Start");
                UnityEditor.Handles.Label(route[route.Count - 1] + Vector3.up, "End");
                for (int i = 1; i < route.Count - 1; i++)
                    UnityEditor.Handles.Label(route[i] + Vector3.up, $"CP{i}");
#endif
            }
        }
    }
}
