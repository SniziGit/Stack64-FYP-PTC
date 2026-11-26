using NPC_Systems.TaskSystem;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NPC_Systems
{
	public class GoTo : NonPCAction
    {
		public SharedVector3 Destination;

		public GoTo()
		{
		}

		public GoTo(SharedVector3 destination)
		{
			Destination = destination;
		}

		protected override void OnEntry()
		{
			npc.CanMove = true;
		}

		protected override void OnExit()
		{
			npc.CanMove = false;
		}

		protected override TaskStatus OnUpdate()
		{
			npc.SetDestination?.Invoke(Destination.Value);

			if (npc.HasPathToDestination() == false)
			{
				return TaskStatus.Failure;
			}

			if (HasArrived())
			{
				return TaskStatus.Success;
			}

			return TaskStatus.Running;
		}

		bool HasArrived()
		{
			return Vector3.Distance(npc.Position, Destination.Value) <= 1f;
		}

	}
}