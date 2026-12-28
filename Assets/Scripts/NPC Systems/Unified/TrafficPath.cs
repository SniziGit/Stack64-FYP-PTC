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

        public void RemoveNPC(NonPC npc)
        {
            pathNPCs.Remove(npc);
            activeNPCs = pathNPCs.Count;
        }

        private void OnDrawGizmos()
        {
            if (StartPoint != null && EndPoint != null)
            {
                Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.9f);
                Gizmos.DrawLine(StartPoint.position, EndPoint.position);
                Gizmos.DrawWireSphere(StartPoint.position, 0.5f);
                Gizmos.DrawWireSphere(EndPoint.position, 0.5f);

#if UNITY_EDITOR
                UnityEditor.Handles.Label(StartPoint.position + Vector3.up, "Start");
                UnityEditor.Handles.Label(EndPoint.position + Vector3.up, "End");
#endif
            }
        }
    }
}
