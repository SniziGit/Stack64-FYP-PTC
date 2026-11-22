using UnityEngine;

namespace NPC_Systems
{
    public class NonPCComponent : MonoBehaviour
    {
        protected NonPC npc;

        protected virtual void Awake()
        {
            SetNonPC(GetComponentInParent<NonPC>());
        }

        public virtual void SetNonPC(NonPC npc)
        {
            this.npc = npc;
        }
    }

}
