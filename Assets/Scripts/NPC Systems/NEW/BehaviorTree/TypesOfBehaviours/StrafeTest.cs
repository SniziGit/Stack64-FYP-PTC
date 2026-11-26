using NPC_Systems.TaskSystem;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NPC_Systems.ExternalBehaviorTrees
{
	[CreateAssetMenu(menuName = "Game/AI/BehaviorTrees/Test/Strafe Test")]
	public class StrafeTest : ExternalBehaviorTree
	{
		public override Task CreateBehaviorTree(BehaviorTree behaviorTree)
		{
			Parallel parallel = new Parallel();

			// parallel.AddTask(new Repeater(new LookAtDirection { Direction = Vector3.forward }));

			SharedVector3 destination = new SharedVector3();

			Sequence sequence = new Sequence();
			sequence.AddTask(new PickRandomDestination { Destination = destination });
			sequence.AddTask(new GoTo { Destination = destination });

			parallel.AddTask(new Repeater(sequence));

			return new Repeater(parallel);
		}
	}
}
