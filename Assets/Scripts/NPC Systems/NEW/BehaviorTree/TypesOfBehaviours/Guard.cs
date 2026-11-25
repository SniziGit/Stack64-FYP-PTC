using NPC_Systems.TaskSystem;
using UnityEngine;

namespace NPC_Systems.ExternalBehaviorTrees
{
	[CreateAssetMenu(menuName = "Game/AI/BehaviorTrees/Guard")]
	public class Guard : ExternalBehaviorTree
	{
		[SerializeField]
		WanderParameters wanderParameters;

		[SerializeField]
		bool wanderEnabled = true;


		public override Task CreateBehaviorTree()
		{
			UtilitySelector utilitySelector = new UtilitySelector();

			utilitySelector.AddTask(Wander());
			utilitySelector.AddTask(new FollowGroup());

			return utilitySelector;
		}


		Task Wander()
		{
			if (!wanderEnabled)
			{
				return new Idle { DefaultUtility = 0.5f };
			}

			Task wander = CreateWanderBranch();
			wander.DefaultUtility = 0.5f;

			return wander;
		}


		Task CreateWanderBranch()
		{
			Sequence sequence = new Sequence();

			SharedVector3 wanderDestination = new();

			ParallelSelector parallelSelector = new();

			Sequence moveSequence = new Sequence() { Name = "Move" };
			moveSequence.AddTask(new PickRandomDestination { Destination = wanderDestination });
			moveSequence.AddTask(new GoTo { Destination = wanderDestination });

			parallelSelector.AddTask(new Repeater(moveSequence));
			parallelSelector.AddTask(new Wait(wanderParameters.MaxWanderTime, wanderParameters.MaxWanderTimeRandom));

			sequence.AddTask(new Wait(wanderParameters.MaxWanderTime, wanderParameters.MaxWanderTimeRandom));
			sequence.AddTask(parallelSelector);

			return new Repeater(sequence);
		}
	}
}
