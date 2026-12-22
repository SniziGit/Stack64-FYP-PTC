using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using TypewriterDialoguePackage.VisualEditor;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using TMPro.EditorUtilities;
using UnityEngine.AI;

public class MRTLineUpMiniGame : MiniGameBase
{
    [Header("Mini Game Specific UI References")]
    [SerializeField] private TMP_Text instructionsText;

    [Header("Mini Game Specific GameObject References/Settings")]
    [SerializeField] private GameObject[] door1;
    [SerializeField] private float doorMoveSpeed = 1.5f;
    [SerializeField] private float doorMoveDistance = 3f;
    [SerializeField] private float doorCloseDelay = 2f;
    [SerializeField] private GameObject[] NPCSetStandingWaypoints;
    [SerializeField] private GameObject[] NPCSpawnpoints;
    [SerializeField] private GameObject NPCCrowdingWaypoint;
    [SerializeField] private GameObject[] NPC;
    [SerializeField] private GameObject[] elderlyNPC;
    [SerializeField] private GameObject[] endPoints;
    [SerializeField] private GameObject[] standIndicator;

    [Header("NPC Crowd Settings")]
    [SerializeField] private int npcCount = 5;
    [SerializeField] private float npcCrowdRadius = 2f;
    [SerializeField] private float npcStandRadius = 1f;
    [SerializeField] private float npcReturnDelayMin = 2f;
    [SerializeField] private float npcReturnDelayMax = 5f;

    private class NPCData
    {
        public GameObject obj;
        public NavMeshAgent agent;
        public Rigidbody rb;
        public bool held;
        public bool atWaypoint;
        public Coroutine returnCoroutine;
    }

    private readonly List<NPCData> npcs = new();
    private readonly List<NPCData> elderlyNPCs = new();
    private readonly HashSet<GameObject> reservedSlots = new();
    private NPCData heldNPC;
    private Camera dragCam;
    private Plane dragPlane;
    private Vector3[] doorStartPositions;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    protected override void Start()
    {
        base.Start();
        OnTimeUp += HandleTimeUp;
        StartCoroutine(StartMinigameSequence());
    }

    // Update is called once per frame
    protected override void Update()
    {
        base.Update();
        FaceCamera();
    }

    private void FaceCamera()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        foreach (var d in npcs.Concat(elderlyNPCs))
        {
            if (d.obj == null) continue;
            Vector3 dir = cam.transform.position - d.obj.transform.position;
            dir.y = 0f;
            if (dir != Vector3.zero)
                d.obj.transform.rotation = Quaternion.LookRotation(dir);
        }
    }

    private void SetStandIndicators(bool active)
    {
        if (standIndicator == null) return;
        for (int i = 0; i < standIndicator.Length; i++)
        {
            if (standIndicator[i] == null) continue;
            if (active && i < NPCSetStandingWaypoints.Length
                && NPCSetStandingWaypoints[i] != null
                && reservedSlots.Contains(NPCSetStandingWaypoints[i]))
                continue;
            standIndicator[i].SetActive(active);
        }
    }

    private IEnumerator StartMinigameSequence()
    {
        yield return new WaitForSeconds(4f);

        if (instructionsText != null)
            instructionsText.gameObject.SetActive(false);

        SpawnNPCs();
        SpawnElderlyNPCs();
        StartMinigame();
    }

    private NPCData CreateNPCData(GameObject go)
    {
        var data = new NPCData
        {
            obj = go,
            agent = go.GetComponent<NavMeshAgent>(),
            rb = go.GetComponent<Rigidbody>()
        };
        if (data.rb != null) data.rb.isKinematic = true;
        if (data.agent != null) data.agent.updateRotation = false;
        return data;
    }

    private void SpawnNPCs()
    {
        if (NPC == null || NPC.Length == 0 || NPCSpawnpoints == null || NPCSpawnpoints.Length == 0)
            return;

        for (int i = 0; i < npcCount; i++)
        {
            GameObject prefab = NPC[i % NPC.Length];
            Transform spawn = NPCSpawnpoints[i % NPCSpawnpoints.Length].transform;
            if (prefab == null || spawn == null) continue;

            GameObject go = Instantiate(prefab, spawn.position, spawn.rotation);
            NPCData data = CreateNPCData(go);
            npcs.Add(data);
            SendToCrowd(data);
        }
    }

    private void SpawnElderlyNPCs()
    {
        if (elderlyNPC == null || elderlyNPC.Length == 0 || NPCSpawnpoints == null || NPCSpawnpoints.Length == 0)
            return;

        var slots = NPCSetStandingWaypoints?.Where(w => w != null).OrderBy(_ => Random.value).ToArray();
        if (slots == null || slots.Length == 0) return;

        for (int i = 0; i < elderlyNPC.Length; i++)
        {
            GameObject prefab = elderlyNPC[i];
            Transform spawn = NPCSpawnpoints[i % NPCSpawnpoints.Length].transform;
            if (prefab == null || spawn == null) continue;

            Vector3 spawnPos = spawn.position;
            if (NavMesh.SamplePosition(spawnPos, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                spawnPos = hit.position;

            GameObject go = Instantiate(prefab, spawnPos, spawn.rotation);
            NPCData data = CreateNPCData(go);
            elderlyNPCs.Add(data);

            GameObject slot = slots[i % slots.Length];
            reservedSlots.Add(slot);
            int wpIndex = System.Array.IndexOf(NPCSetStandingWaypoints, slot);
            if (wpIndex >= 0 && standIndicator != null && wpIndex < standIndicator.Length && standIndicator[wpIndex] != null)
                standIndicator[wpIndex].SetActive(false);

            if (data.agent != null)
                data.agent.SetDestination(slot.transform.position);
        }
    }

    private void HandleTimeUp()
    {
        StartCoroutine(OpenDoorsThenReleaseNPCs());
    }

    private IEnumerator OpenDoorsThenReleaseNPCs()
    {
        foreach (var d in npcs.Concat(elderlyNPCs))
        {
            if (d.agent == null) continue;
            if (d.returnCoroutine != null)
            {
                StopCoroutine(d.returnCoroutine);
                d.returnCoroutine = null;
            }
            d.held = false;
            heldNPC = null;
            EnsureAgent(d);
            d.agent.isStopped = true;
        }

        yield return MoveDoorsApart();

        foreach (var d in npcs.Concat(elderlyNPCs))
        {
            if (d.agent == null) continue;
            d.agent.isStopped = false;
            d.agent.SetDestination(RandomEndPoint());
        }

        yield return new WaitForSeconds(doorCloseDelay);
        yield return MoveDoorsTogether();
    }

    private IEnumerator MoveDoorsTogether()
    {
        var doors = door1?.Where(d => d != null).ToArray();
        if (doors == null || doorStartPositions == null || doors.Length != doorStartPositions.Length)
            yield break;

        bool moving = true;
        while (moving)
        {
            moving = false;
            for (int i = 0; i < doors.Length; i++)
            {
                Vector3 pos = doors[i].transform.position;
                Vector3 newPos = Vector3.MoveTowards(pos, doorStartPositions[i], doorMoveSpeed * Time.deltaTime);
                doors[i].transform.position = newPos;
                moving |= newPos != pos;
            }
            yield return null;
        }
    }

    private Vector3 RandomCrowdPoint()
    {
        Vector3 center = NPCCrowdingWaypoint != null
            ? NPCCrowdingWaypoint.transform.position
            : transform.position;
        Vector2 r = Random.insideUnitCircle * npcCrowdRadius;
        Vector3 point = center + new Vector3(r.x, 0f, r.y);
        return NavMesh.SamplePosition(point, out NavMeshHit hit, npcCrowdRadius, NavMesh.AllAreas)
            ? hit.position
            : center;
    }

    private Vector3 RandomEndPoint()
    {
        var valid = endPoints?.Where(e => e != null).ToArray();
        if (valid == null || valid.Length == 0 || NPCCrowdingWaypoint == null)
            return RandomCrowdPoint();
        return valid[Random.Range(0, valid.Length)].transform.position;
    }

    private void EnsureAgent(NPCData d)
    {
        if (d.agent == null) return;
        if (!d.agent.enabled) d.agent.enabled = true;
        d.agent.Warp(d.obj.transform.position);
    }

    private void SendToCrowd(NPCData d)
    {
        if (d.returnCoroutine != null)
        {
            StopCoroutine(d.returnCoroutine);
            d.returnCoroutine = null;
        }
        d.atWaypoint = false;
        EnsureAgent(d);
        if (d.agent == null) return;
        d.agent.isStopped = false;
        d.agent.SetDestination(RandomCrowdPoint());
    }

    private IEnumerator MoveDoorsApart()
    {
        var doors = door1?.Where(d => d != null).ToArray();
        if (doors == null || doors.Length < 2) yield break;

        doorStartPositions = doors.Select(d => d.transform.position).ToArray();

        Vector3 sum = Vector3.zero, min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
        foreach (var door in doors)
        {
            Vector3 pos = door.transform.position;
            sum += pos;
            min = Vector3.Min(min, pos);
            max = Vector3.Max(max, pos);
        }

        Vector3 axis = (max - min).normalized;
        if (axis == Vector3.zero) yield break;

        Vector3 centroid = sum / doors.Length;
        float halfDistance = doorMoveDistance * 0.5f;
        var targets = doors.Select((d, i) =>
        {
            float side = Vector3.Dot(d.transform.position - centroid, axis);
            if (Mathf.Approximately(side, 0f)) side = i % 2 == 0 ? 1f : -1f;
            return d.transform.position + axis * Mathf.Sign(side) * halfDistance;
        }).ToArray();

        bool moving = true;
        while (moving)
        {
            moving = false;
            for (int i = 0; i < doors.Length; i++)
            {
                Vector3 pos = doors[i].transform.position;
                Vector3 newPos = Vector3.MoveTowards(pos, targets[i], doorMoveSpeed * Time.deltaTime);
                doors[i].transform.position = newPos;
                moving |= newPos != pos;
            }
            yield return null;
        }
    }


    protected override void OnMinigameStart()
    {
        SetStandIndicators(false);
    }

    protected override void OnMinigameUpdate()
    {
        if (Input.GetMouseButtonDown(0))
            TryGrabNPC();

        if (heldNPC != null)
        {
            if (Input.GetMouseButton(0))
                DragHeldNPC();
            else if (Input.GetMouseButtonUp(0))
                ReleaseHeldNPC();
        }
    }

    private void TryGrabNPC()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        if (!Physics.Raycast(ray, out RaycastHit hit)) return;

        foreach (var d in npcs)
        {
            if (d.held || d.atWaypoint || d.obj == null) continue;
            if (hit.collider.gameObject == d.obj || hit.collider.transform.IsChildOf(d.obj.transform))
            {
                d.held = true;
                heldNPC = d;
                if (d.agent != null) d.agent.enabled = false;
                dragCam = cam;
                dragPlane = new Plane(Vector3.up, new Vector3(0f, d.obj.transform.position.y, 0f));
                SetStandIndicators(true);
                break;
            }
        }
    }

    private void DragHeldNPC()
    {
        Ray ray = dragCam.ScreenPointToRay(Input.mousePosition);
        if (dragPlane.Raycast(ray, out float enter))
            heldNPC.obj.transform.position = ray.GetPoint(enter);
    }

    private void ReleaseHeldNPC()
    {
        var d = heldNPC;
        heldNPC = null;
        d.held = false;
        SetStandIndicators(false);

        GameObject slot = FindStandingSlot(d.obj.transform.position);
        if (slot != null)
        {
            d.obj.transform.position = slot.transform.position;
            d.atWaypoint = true;
            d.returnCoroutine = StartCoroutine(ReturnToCrowdAfterDelay(d));
        }
        else
        {
            SendToCrowd(d);
        }
    }

    private GameObject FindStandingSlot(Vector3 pos)
    {
        if (NPCSetStandingWaypoints == null) return null;

        GameObject best = null;
        float bestDist = npcStandRadius;
        Vector2 posXZ = new Vector2(pos.x, pos.z);
        foreach (var wp in NPCSetStandingWaypoints)
        {
            if (wp == null || reservedSlots.Contains(wp)) continue;
            Vector3 w = wp.transform.position;
            float dist = Vector2.Distance(posXZ, new Vector2(w.x, w.z));
            if (dist < bestDist)
            {
                bestDist = dist;
                best = wp;
            }
        }
        return best;
    }

    private IEnumerator ReturnToCrowdAfterDelay(NPCData d)
    {
        yield return new WaitForSeconds(Random.Range(npcReturnDelayMin, npcReturnDelayMax));
        d.returnCoroutine = null;
        if (!gameActive || d.held || d.obj == null) yield break;
        SendToCrowd(d);
    }

    private void OnDrawGizmos()
    {
        if (NPCCrowdingWaypoint == null) return;
        Vector3 center = NPCCrowdingWaypoint.transform.position;
        Gizmos.color = new Color(0f, 1f, 0f, 0.25f);
        Gizmos.DrawSphere(center, npcCrowdRadius);
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(center, npcCrowdRadius);
    }

    protected override void OnMinigameEnd()
    {
        SetStandIndicators(false);
    }

}
