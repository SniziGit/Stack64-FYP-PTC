using UnityEngine;
using UnityEngine.AI;

public class NPCFollow : MonoBehaviour
{
    [Header("Follow Settings")]
    [SerializeField] private Transform target;
    [SerializeField] private float followDistance = 2f;
    [SerializeField] private float stopDistance = 1.5f;
    [SerializeField] private float moveSpeed = 3.5f;

    [Header("References")]
    [SerializeField] private NavMeshAgent agent;

    private bool isFollowing;

    public bool IsFollowing => isFollowing;
    public Transform Target => target;

    private void Awake()
    {
        if (agent == null)
            agent = GetComponent<NavMeshAgent>();
    }

    private void Start()
    {
        if (agent != null)
        {
            agent.speed = moveSpeed;
            agent.updateRotation = false;
        }
    }

    private void Update()
    {
        if (!isFollowing || target == null || agent == null)
            return;

        float distance = Vector3.Distance(transform.position, target.position);

        if (distance > followDistance)
        {
            agent.isStopped = false;
            agent.SetDestination(target.position);
        }
        else if (distance < stopDistance)
        {
            agent.isStopped = true;
        }
    }

    public void StartFollowing(Transform newTarget)
    {
        target = newTarget;
        isFollowing = true;
        
        if (agent != null)
        {
            agent.isStopped = false;
        }
    }

    public void StopFollowing()
    {
        isFollowing = false;
        
        if (agent != null)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }
    }

    public void SetFollowDistance(float distance)
    {
        followDistance = distance;
    }

    public void SetStopDistance(float distance)
    {
        stopDistance = distance;
        if (agent != null)
        {
            agent.stoppingDistance = distance;
        }
    }
}
