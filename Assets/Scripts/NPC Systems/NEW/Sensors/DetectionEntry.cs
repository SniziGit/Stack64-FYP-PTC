using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NPC_Systems
{
	[System.Serializable]
	public class DetectionEntry : System.ICloneable
	{
		// reference to our NPC
		// there is never a reason why NPC would be null here.
		public NonPC NPC;

		public bool Visible; // Do we currently see the NPC?

		public float Distance = 0f; // Distance to last known position

		public Vector3 LastKnownPosition; // Last position of NPC since last seen

		public float LastSeenTime = 0f; // last time NPC was seen

		public bool Hostile = false;

		public bool Alive = true;


		public object Clone()
		{
			DetectionEntry clone = new DetectionEntry
			{
				NPC = this.NPC,
				Visible = this.Visible,
				Distance = this.Distance,
				LastKnownPosition = this.LastKnownPosition,
				LastSeenTime = this.LastSeenTime,
				Hostile = this.Hostile,
				Alive = this.Alive
			};

			return clone;
		}
	}

}