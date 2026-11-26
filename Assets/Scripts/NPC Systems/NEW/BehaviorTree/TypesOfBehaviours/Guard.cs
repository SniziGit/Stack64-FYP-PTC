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


		public override Task CreateBehaviorTree(BehaviorTree behaviorTree)
		{
			UtilitySelector mainFSM = new UtilitySelector
			{
				Name = "Main FSM"
			};

			mainFSM.AddTask(CreateInvestigateCombatNoiseBranch());
			mainFSM.AddTask(CreateInvestigateNoiseBranch());
			mainFSM.AddTask(CreateIdleBranch());

			return mainFSM;
		}


		Task CreateInvestigateNoiseBranch()
		{
			Sequence sequence = new Sequence
			{
				Name = "Investigate Noise",
				InterruptSelf = true,

				UtilityOverride = (task) =>
				{
					NonPC npc = task.Owner.GetComponentInParent<NonPC>();

					if (npc != null && npc.Sensor != null && npc.Sensor.NoiseHeard)
					{
						return 5f;
					}

					return 0f;
				}
			};

			sequence.SetInterruptConditions(new HeardNewNoise());


			SharedVector3 NoisePosition = new SharedVector3();

			sequence.AddTask(new Say("?"));
			sequence.AddTask(new GetNoisePosition(NoisePosition));
			sequence.AddTask(new GoTo { Destination = NoisePosition });
			sequence.AddTask(BehaviorFactory.LookAround());
			sequence.AddTask(new ForgetNoise());

			return sequence;
		}


		Task CreateInvestigateCombatNoiseBranch()
		{
			Sequence sequence = new Sequence
			{
				Name = "Investigate Combat Noise",
				InterruptSelf = true,

				UtilityOverride = (task) =>
				{
					NonPC npc = task.Owner.GetComponentInParent<NonPC>();

					if (npc != null && npc.Sensor != null && npc.Sensor.NoiseHeard && npc.Sensor.IsCombatNoise)
					{
						return 7f;
					}

					return 0f;
				}
			};

			sequence.SetInterruptConditions(new HeardNewNoise { OnlyCombatNoise = true });


			SharedVector3 NoisePosition = new SharedVector3();

			sequence.AddTask(new Say("?"));
			sequence.AddTask(new GetNoisePosition(NoisePosition));
			sequence.AddTask(new GoTo { Destination = NoisePosition });
			sequence.AddTask(BehaviorFactory.LookAround());
			sequence.AddTask(new ForgetNoise());

			return sequence;
		}


		Task CreateIdleBranch()
		{
			Selector selector = new Selector
			{
				Name = "Idle Branch",
				DefaultUtility = 1f
			};

			selector.AddTask(new FollowGroup());
			selector.AddTask(Branch_LeaderWander());
			selector.AddTask(Wander());
			selector.AddTask(new Idle());

			return selector;
		}


		Task Branch_LeaderWander()
		{
			UtilitySelector us = new UtilitySelector
			{
				Name = "Leader Wander"
			};

			us.AddCondition(new HasGroup());

			us.SetFoldoutVisible(false);

			Task wander = BehaviorFactory.Wander(wanderParameters);
			wander.DefaultUtility = 1f;
			us.AddTask(wander);

			Sequence waitForStragglers = new Sequence
			{
				UtilityOverride = (task) =>
				{
					NonPC npc = task.Owner.GetComponentInParent<NonPC>();

					if (npc != null && npc.HasGroup() && npc.IsGroupLeader() && npc.GroupHasStragglers())
					{
						return 5f;
					}

					return 0f;
				}
			};

			waitForStragglers.AddTask(new Idle());

			us.AddTask(waitForStragglers);

			return us;
		}


		Task Wander()
		{
			if (!wanderEnabled)
			{
				return new Idle { DefaultUtility = 0.5f };
			}

			return BehaviorFactory.Wander(wanderParameters);
		}
	}
}
