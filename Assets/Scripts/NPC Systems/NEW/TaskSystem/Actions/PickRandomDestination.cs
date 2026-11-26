using NPC_Systems.TaskSystem;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace NPC_Systems
{
	/// <summary>
	/// Chooses a random destination in a radius around the NPC and stores it in a shared variable.
	/// </summary>
	public class PickRandomDestination : NonPCAction
	{
		public SharedFloat Radius = 20.0f;
		public SharedVector3 Destination = new SharedVector3();


		public PickRandomDestination()
		{
		}

		public PickRandomDestination(SharedFloat radius, SharedVector3 destination)
		{
			Radius = radius;
			Destination = destination;
		}


		protected override TaskStatus OnUpdate()
		{
			for (int i = 0; i < 1000; i++)
			{
				Vector3 randomDirection = Random.insideUnitSphere * Radius.Value;
				randomDirection += npc.Position;

				if (NavMesh.SamplePosition(randomDirection, out NavMeshHit hit, 5f, NavMesh.AllAreas))
				{
					Destination.Value = hit.position;
					return TaskStatus.Success;
				}
			}

			return TaskStatus.Failure;
		}
	}
}