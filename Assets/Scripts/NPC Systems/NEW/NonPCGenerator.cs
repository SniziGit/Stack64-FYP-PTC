using UnityEngine;

namespace NPC_Systems
{
    public class NonPCGenerator : MonoBehaviour
    {
        [SerializeField] NonPC NPCPrefab;
        [SerializeField] NPCZone Area;
        [SerializeField] int Count = 15;

        private void Start()
        {
           for (int i = 0; i < Count; i++)
            {
                Vector3 position = Area.GetRandomPoint();
                Quaternion rotation = Quaternion.identity;

                NonPC npc = Instantiate(NPCPrefab, position, rotation);
                npc.GetComponent<NonPCWander>().Area = Area;
            }
        }

    }
}
