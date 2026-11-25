using UnityEngine;
using System.Collections;
using Unity.Cinemachine;
using UnityEngine.AI;
using TypewriterDialoguePackage.VisualEditor;

public class Level2Director : MonoBehaviour
{
    [Header("Level 2 Specific Settings")]
    [SerializeField] private int startingCameraIndex = 0;
    [SerializeField] private GameObject Player;
    [SerializeField] private GameObject childHolder;
    [SerializeField] private GameObject npcChild1;
    [SerializeField] private GameObject npcChild2;
    [SerializeField] private GameObject offerSeatToUncleTrigger;
    [SerializeField] private GameObject busSeat1;
    [SerializeField] private GameObject busSeat2;
    [SerializeField] private DialogueGraphRunner dialogueGraphRunner;
    [SerializeField] private GameObject npcSeat1;
    [SerializeField] private GameObject npcSeat2;

    [Header("Follow on Start")]
    [Tooltip("NPC follow the player from scene start")]
    [SerializeField] private NPC uncleNPC;

    void Start()
    {
        if (uncleNPC != null)
        {
            uncleNPC.StartFollowingPlayer();
        }
        else
        {
            Debug.LogWarning("Level2Director: uncle NPC not assigned");
        }
    }

    /// <summary>
    /// Activates both children and has them NavMesh-path to their assigned
    /// bus seats, snapping into place on arrival.
    /// </summary>
    public void StartChildSnatchSeat()
    {
        // Activate the holder first — children under an inactive parent
        // stay hidden even when their own SetActive(true) runs
        if (childHolder != null)
            childHolder.SetActive(true);
        else
            Debug.LogWarning("Level2Director: childHolder not assigned", this);

        if (npcChild1 != null)
            npcChild1.SetActive(true);
        else
            Debug.LogWarning("Level2Director: npcChild1 not assigned", this);

        if (npcChild2 != null)
            npcChild2.SetActive(true);
        else
            Debug.LogWarning("Level2Director: npcChild2 not assigned", this);

        StartCoroutine(SnatchSeatRoutine(npcChild1, busSeat1));
        StartCoroutine(SnatchSeatRoutine(npcChild2, busSeat2));

        if (offerSeatToUncleTrigger != null)
            offerSeatToUncleTrigger.SetActive(false);
    }

    private IEnumerator SnatchSeatRoutine(GameObject child, GameObject seat)
    {
        if (child == null || seat == null)
            yield break;

        Vector3 targetPosition = GetSeatSnapPosition(seat);
        NavMeshAgent agent = child.GetComponent<NavMeshAgent>();

        // Wait for a freshly-activated agent to register on the NavMesh
        float navmeshWait = 0f;
        while (agent != null && agent.enabled && !agent.isOnNavMesh && navmeshWait < 1f)
        {
            navmeshWait += Time.deltaTime;
            yield return null;
        }

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.SetDestination(targetPosition);

            while (agent.pathPending || agent.remainingDistance > 0.25f)
            {
                yield return null;
            }

            agent.ResetPath();
        }

        // Parent the child to the seat so it stays with it
        child.transform.SetParent(seat.transform, worldPositionStays: false);
        child.transform.localPosition = Vector3.zero;

        // Disable the agent since it's now a seated child
        if (agent != null)
            agent.enabled = false;

        // Disable Rigidbody gravity if present
        Rigidbody rb = child.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
        }

        // Disable CharacterController if present
        CharacterController cc = child.GetComponent<CharacterController>();
        if (cc != null)
        {
            cc.enabled = false;
        }
    }

    /// <summary>
    /// Seat snap position: the center of the BoxCollider in world space.
    /// </summary>
    private Vector3 GetSeatSnapPosition(GameObject seat)
    {
        Vector3 position = seat.transform.position;

        BoxCollider collider = seat.GetComponent<BoxCollider>();
        if (collider != null)
        {
            position = seat.transform.TransformPoint(collider.center);
        }

        return position;
    }
}