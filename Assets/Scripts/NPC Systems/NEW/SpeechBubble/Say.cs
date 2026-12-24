using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using NPC_Systems.TaskSystem;

namespace NPC_Systems
{
	public class Say : NonPCAction
	{
		public SharedString Text = "";

		public Say()
		{
		}

		public Say(SharedString text)
		{
			Text = text;
		}

		protected override TaskStatus OnUpdate()
		{
			if (Text != null)
			{
				npc.Say?.Invoke(Text.Value);
			}
			
			return TaskStatus.Success;
		}
	}
}