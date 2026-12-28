using System.Collections.Generic;
using UnityEngine;

namespace NPC_Systems
{
    [RequireComponent(typeof(NonPCGroupManager))]
    public class NonPCGroupCreator : MonoBehaviour
    {
        [SerializeField] Formation[] Formations;
        [SerializeField] NPCZone[] Areas;

        [Header("Prefabs")]
        [SerializeField] NonPC NonPCLeaderPrefab;
        [SerializeField] NonPC NonPCFollowerPrefab;

        [Header("Numbers")]
        [SerializeField] int MinGroupSize = 3;
        [SerializeField] int MaxGroupSize = 5;
        [SerializeField] int GroupCount = 6;

        List<NPCZone> RandomAreaList = new List<NPCZone>();

        NonPCGroupManager NonPCGroupManager;


        private void Start()
        {
            RandomAreaList = new List<NPCZone>(Areas);

            // shuffling the area list so groups spawn in a random order
            for (int i = 1; i < Areas.Length; i++)
            {
                int index = Random.Range(0, i);

                var v = RandomAreaList[index];
                RandomAreaList[index] = RandomAreaList[i];
                RandomAreaList[i] = v;
            }

            NonPCGroupManager = GetComponent<NonPCGroupManager>();

            for (int i = 0; i < GroupCount; i++)
            {
                CreateRandomGroup();
            }
        }

        NPCZone GetRandomArea()
        {
            // picking the first area in the shuffled list, then moving it to the end
            // so each area gets used once before repeating
            NPCZone area = RandomAreaList[0];

            RandomAreaList.RemoveAt(0);
            RandomAreaList.Add(area);

            return area;
        }

        Formation GetRandomFormation()
        {
            return Formations[Random.Range(0, Formations.Length)];
        }

        void CreateRandomGroup()
        {
            Group group = NonPCGroupManager.CreateGroup();

            NPCZone area = GetRandomArea();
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
