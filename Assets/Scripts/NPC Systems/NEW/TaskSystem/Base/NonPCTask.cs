using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;

namespace NPC_Systems.TaskSystem
{


    public abstract class NonPCTask : Task
    {
        protected NonPC npc;

        public NonPCTask(NonPC npc)
        {
            this.npc = npc;
        }
    }

}
