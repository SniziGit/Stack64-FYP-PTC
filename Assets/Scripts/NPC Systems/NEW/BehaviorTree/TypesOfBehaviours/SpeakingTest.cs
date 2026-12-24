using NPC_Systems.TaskSystem;
using NPC_Systems;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NPC_Systems.ExternalBehaviorTrees
{
	[CreateAssetMenu(menuName = "Game/AI/BehaviorTrees/Test/Speaking Test")]
	public class SpeakingTest : ExternalBehaviorTree
	{
		public override Task CreateBehaviorTree(BehaviorTree behaviorTree)
		{
			Sequence sequence = new Sequence();
			sequence.AddTask(new Wait(3f));

			SayRandom say = new SayRandom("Wahh.. girl ahh", "Fuiyoooo...", "Wear so short one ah..", "Lai come sit with korkor");

			sequence.AddTask(new RandomChance(say, 2f));

			return new Repeater(sequence);
		}
	}
}
