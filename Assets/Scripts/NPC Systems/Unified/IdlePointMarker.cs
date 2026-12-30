using System.Collections.Generic;
using UnityEngine;

namespace NPC_Systems
{
    /// <summary>
    /// A point NPCs walk to and stay at. NPCs can be assigned manually via
    /// <see cref="AssignedNPCs"/>, or spawned automatically from
    /// <see cref="Prefabs"/> — spawned NPCs appear near the point, walk to it,
    /// and idle there until the marker is disabled or they are destroyed.
    /// </summary>
    public class IdlePointMarker : MonoBehaviour
    {
        [Header("Assignment")]
        [Tooltip("NPCs assigned to this point. They walk here and stay.")]
        public List<NonPC> AssignedNPCs = new List<NonPC>();

        [Header("Spawning")]
        [Tooltip("Prefabs to spawn from. NPCs cycle through this list.")]
        public List<GameObject> Prefabs = new List<GameObject>();

        [Tooltip("Spawn NPCs as soon as the scene starts playing.")]
        public bool SpawnOnStart = true;

        [Tooltip("Base seconds between spawning new NPCs on this point.")]
        public float SpawnInterval = 4f;

        [Tooltip("Random variation added/subtracted from SpawnInterval.")]
        public float SpawnIntervalRandom = 1.5f;

        [Tooltip("Maximum NPCs at this point at once (spawned + assigned).")]
        public int MaxNPCS = 3;

        [Tooltip("How far from the point spawned NPCs appear.")]
        public float SpawnRadius = 2f;

        [Header("Debug")]
        [SerializeField] int activeNPCs;

        public Vector3 Position => transform.position;
        public int ActiveNPCCount => activeNPCs;
        public IReadOnlyList<NonPC> NPCs => spawnedNPCs;

        float spawnTimer;
        int prefabIndex;
        readonly List<NonPC> spawnedNPCs = new List<NonPC>();

        private void Start()
        {
            if (SpawnOnStart && Prefabs.Count > 0)
                SpawnNextNPC();

            spawnTimer = SpawnInterval + Random.Range(-SpawnIntervalRandom, SpawnIntervalRandom);
        }

        private void Update()
        {
            if (Prefabs.Count == 0)
                return;

            spawnTimer -= Time.deltaTime;
            if (spawnTimer <= 0f && activeNPCs < MaxNPCS)
            {
                spawnTimer = SpawnInterval + Random.Range(-SpawnIntervalRandom, SpawnIntervalRandom);
                SpawnNextNPC();
            }

            spawnedNPCs.RemoveAll(n => n == null);
            activeNPCs = spawnedNPCs.Count;
        }

        void SpawnNextNPC()
        {
            GameObject prefab = Prefabs[prefabIndex % Prefabs.Count];
            prefabIndex++;

            if (prefab == null)
                return;

            Vector3 offset = Random.insideUnitSphere * SpawnRadius;
            offset.y = 0f;
            Vector3 spawnPos = Position + offset;

            GameObject go = Instantiate(prefab, spawnPos, prefab.transform.rotation);
            NonPC npc = go.GetComponent<NonPC>();

            if (npc == null)
            {
                Debug.LogWarning($"IdlePointMarker '{name}': prefab '{prefab.name}' has no NonPC component — skipping.", this);
                Destroy(go);
                return;
            }

            NPCPathFollower follower = npc.GetComponent<NPCPathFollower>();
            if (follower == null)
                follower = npc.gameObject.AddComponent<NPCPathFollower>();

            follower.SetIdlePoint(this);
            spawnedNPCs.Add(npc);
            activeNPCs = spawnedNPCs.Count;
        }

        public void RemoveNPC(NonPC npc)
        {
            spawnedNPCs.Remove(npc);
            activeNPCs = spawnedNPCs.Count;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.4f, 1f, 0.6f, 0.9f);
            Gizmos.DrawWireSphere(transform.position, 0.4f);
            Gizmos.DrawLine(transform.position, transform.position + Vector3.up * 1.2f);

#if UNITY_EDITOR
            string label = $"{gameObject.name} ({AssignedNPCs.Count + spawnedNPCs.Count}/{MaxNPCS})";
            UnityEditor.Handles.Label(transform.position + Vector3.up * 1.4f, label);
#endif
        }
    }
}
