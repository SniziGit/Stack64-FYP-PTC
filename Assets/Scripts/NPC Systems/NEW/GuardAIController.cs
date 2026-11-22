using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;

namespace NPC_Systems.TaskSystem
{
    public class GuardAIController : AIController
    {
        [SerializeField] WanderParameters wanderParameters;

        Wander wander;

        FollowGroup followGroup;

        protected override void CreateTasks()
        {
            wander = new Wander(npc, wanderParameters);

            followGroup = new FollowGroup(npc);

            UtilitySelector.CreateTasks(wander, followGroup);
        }

    }
}
