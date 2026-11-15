using System.Collections.Generic;
using UnityEngine;

namespace NPC_Systems
{
    [RequireComponent(typeof(NonPCGroupManager))]
    public class NonPCGroupCreator : MonoBehaviour
    {
        [SerializeField] Formation[] Formations;
        [SerializeField] Area[] Areas;

        [Header("Prefabs")]
        [SerializeField] NonPC NonPCLeaderPrefab;
        [SerializeField] NonPC NonPCFollowerPrefab;

        [Header("Numbers")]
        [SerializeField] int MinGroupSize = 3;
        [SerializeField] int MaxGroupSize = 5;
        [SerializeField] int GroupCount = 6;

        NonPCGroupManager NonPCGroupManager;


        private void Start()
        {
            NonPCGroupManager = GetComponent<NonPCGroupManager>();

            for (int i = 0; i < GroupCount; i++)
            {
                CreateRandomGroup();
            }
        }

        Area GetRandomArea()
        {
            return Areas[Random.Range(0, Areas.Length)];
        }

        Formation GetRandomFormation()
        {
            return Formations[Random.Range(0, Formations.Length)];
        }

        void CreateRandomGroup()
        {
            Group group = NonPCGroupManager.CreateGroup();

            Area area = GetRandomArea();
            Formation formation = GetRandomFormation();

            Vector3 leaderPosition = area.GetRandomPoint();
            Quaternion leaderRotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0f); //might need to change so that it doesnt rotate the leader in the y axis

            NonPC leader = Instantiate(NonPCLeaderPrefab, leaderPosition, leaderRotation);

            leader.GetComponent<NonPCWander>().Area = area;

            group.AddMember(leader);
            group.Formation = formation;

            int followerCount = Random.Range(MinGroupSize, MaxGroupSize + 1);

            for (int i = 0; i < followerCount; i++)
            {
                NonPC follower = Instantiate(NonPCFollowerPrefab, leaderPosition, leaderRotation);
                group.AddMember(follower);

                Vector3 memberPosition = group.GetPositionInGroup(follower);

                follower.transform.position = memberPosition;
            }
        }
    }
}
