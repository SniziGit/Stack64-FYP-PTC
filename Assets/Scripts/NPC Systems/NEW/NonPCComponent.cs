using UnityEngine;

namespace NPC_Systems
{
    public class NonPCComponent : MonoBehaviour
    {
        protected NonPC npc;

        protected virtual void Awake()
        {
            npc = GetComponentInParent<NonPC>();
        }

    }

}
