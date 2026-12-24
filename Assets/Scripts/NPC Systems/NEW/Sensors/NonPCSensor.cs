using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace NPC_Systems.TaskSystem
{

	public class NonPCSensor : NonPCComponent, INoiseListener
	{
		[SerializeField]
		float range = 10.0f;

		public float Range => range;

		[SerializeField, Range(-1f, 1f)]
		float fov = 0.5f;

		[Header("Vision")]
		[Tooltip("Optional child transform that defines the view direction. Drag a pivot child here to aim the FOV independently of the NPC. Leave empty to use this object's transform.")]
		[SerializeField]
		Transform gazeTransform;

		[Tooltip("How fast the gaze rotates toward heard noises (degrees per second).")]
		[SerializeField]
		float gazeTurnSpeed = 180f;

		Vector3 GazeForward => gazeTransform != null ? -gazeTransform.forward : -transform.forward;

		Vector3 GazePosition => gazeTransform != null ? gazeTransform.position : transform.position;

		[SerializeField]
		float EntryExpirationTime = 30f;

		[SerializeField, Tooltip("This mask should contain character and obstacle layers.")]
		LayerMask RaycastMask = Physics.DefaultRaycastLayers;

		/// <summary>
		/// Contains all detected NPCs, including hostile targets
		/// </summary>
		[SerializeField]
		public DetectionList DetectionList = new DetectionList();


		#region Convenient Properties

		public int VisibleHostilesCount => DetectionList.VisibleHostilesCount;

		public int OutOfSightHostileCount => DetectionList.OutOfSightHostilesCount;

		public int HostilesCount => DetectionList.HostilesCount;

		#endregion


		#region Hearing


		public bool NoiseHeard { get; private set; } = false;

		public bool IsCombatNoise => NoiseSystem.IsCombatNoise(NoiseType);
		
		public Vector3 NoisePosition { get; private set; }

		public NoiseType NoiseType { get; private set; } = NoiseType.Common;

		public float NoiseTime { get; private set; } = 0f;

		public float TimeSinceHeardNoise => Time.time - NoiseTime;

		[Header("Hearing")]

		[SerializeField, Multiline]
		string hearingDebug = "";

		[SerializeField]
		Color noiseGizmosColor = Color.magenta;


		public void OnNoiseHeard(NoiseInfo noise)
		{
			// ignoring our own noises
			if (noise.Owner == npc)
			{
				return;
			}

			// ignoring noises coming from visible NPCs
			if (noise.Owner != null && IsVisible(noise.Owner))
			{
				return;
			}

			// ignore common noises if a combat noise has been heard recently
			if (TimeSinceHeardNoise <= 5f && IsCombatNoise && !NoiseSystem.IsCombatNoise(noise.Type))
			{
				return;
			}


			NoiseHeard = true;
			NoiseTime = Time.time;
			NoiseType = noise.Type;

			if (NavMesh.SamplePosition(noise.Position, out NavMeshHit hit, 4f, NavMesh.AllAreas))
			{
				NoisePosition = hit.position;
			}
			else
			{
				NoisePosition = noise.Position;
			}
		}


		public void ForgetNoise()
		{
			NoiseHeard = false;
		}


		void UpdateHearing()
		{
			if (NoiseHeard == false)
			{
				hearingDebug = "NONE";
				return;
			}


			hearingDebug = $"Heard Noise {Mathf.RoundToInt(TimeSinceHeardNoise)} s ago.\n\r";
			hearingDebug += $"  Type = {NoiseType}";

			// Rotate gaze toward the noise position
			if (gazeTransform != null)
			{
				Vector3 toNoise = NoisePosition - gazeTransform.position;
				toNoise.y = 0f; // keep it flat on the ground plane
				if (toNoise != Vector3.zero)
				{
					Quaternion targetRotation = Quaternion.LookRotation(toNoise);
					gazeTransform.rotation = Quaternion.RotateTowards(gazeTransform.rotation, targetRotation, gazeTurnSpeed * Time.deltaTime);
				}
			}

			if (TimeSinceHeardNoise >= EntryExpirationTime)
			{
				ForgetNoise();
			}


		}


		void DrawNoiseGizmos()
		{
			if (NoiseHeard == false)
			{
				return;
			}

			Gizmos.color = noiseGizmosColor;
			Gizmos.DrawSphere(NoisePosition, 0.2f);
		}


		#endregion


		#region Unity Methods

		#region Gizmos

		[Header("Gizmos")]
		[SerializeField]
		bool DrawGizmos = false;

		[SerializeField]
		Color DefaultGizmoColor = Color.yellow;

		[SerializeField]
		Color DetectedGizmoColor = Color.red;

		private void OnDrawGizmos()
		{
			if (DrawGizmos == false)
			{
				return;
			}


			DrawFOVArc();
			DrawNoiseGizmos();

			// drawing a line to each detected npc
			foreach (var entry in DetectionList.List)
			{
				Gizmos.color = DefaultGizmoColor;

				if (entry.Visible)
				{
					Gizmos.color = DetectedGizmoColor;
				}

				Gizmos.DrawLine(npc.SensorPosition, entry.LastKnownPosition);
				Gizmos.DrawWireSphere(entry.NPC.SensorPosition, 0.25f);
				Gizmos.DrawSphere(entry.LastKnownPosition, 0.1f);

				Gizmos.DrawLine(entry.LastKnownPosition, entry.NPC.SensorPosition);
			}

		}

		private void DrawFOVArc()
		{
			Gizmos.color = DefaultGizmoColor;

			// Calculate the half-angle in degrees from the cosine `fov` value
			float halfFOVAngle = Mathf.Acos(fov) * Mathf.Rad2Deg;

			// Left and right boundary angles for the FOV arc
			float angleLeft = -halfFOVAngle;
			float angleRight = halfFOVAngle;

			//float fovNormalized = Mathf.InverseLerp(-1f, 1f, fov);

			//float angleLeft = Mathf.Lerp(-180f, 0f, fovNormalized);
			//float angleRight = Mathf.Lerp(180f, 0f, fovNormalized);

			Vector3 verticalOffset = Vector3.up * 0.5f;

			int segments = 24;
			float angleStep = (angleRight - angleLeft) / segments;
			Vector3 gazeForward = GazeForward;
			Vector3 gazePosition = GazePosition;

			Vector3 previousPoint = gazePosition + (Quaternion.Euler(0, angleLeft, 0) * gazeForward) * range + verticalOffset;

			Gizmos.DrawLine(gazePosition + verticalOffset, previousPoint);

			for (int i = 1; i <= segments; i++)
			{
				float currentAngle = angleLeft + angleStep * i;
				Vector3 currentPoint = gazePosition + (Quaternion.Euler(0, currentAngle, 0) * gazeForward) * range;

				currentPoint += verticalOffset;

				Gizmos.DrawLine(previousPoint, currentPoint);
				previousPoint = currentPoint;
			}

			Gizmos.DrawLine(gazePosition + verticalOffset, previousPoint);
		}


		#endregion


		public override void SetNonPC(NonPC npc)
		{
			base.SetNonPC(npc);

			if (npc != null)
			{
				npc.Sensor = this;
			}
		}


		private void OnDisable()
		{
			DetectionList.Clear();
		}

		void Start()
		{
			DetectionList.Clear();
		}


		public void SensorScan()
		{
			if (enabled == false)
			{
				return;
			}

			UpdateDetectedEntries();
			UpdateHearing();

			DetectionList.Sort();
		}


		public void SensorUpdate()
		{
			// Updating entry values that don't require a raycast or heavier operations every frame.
			foreach (var entry in DetectionList.List)
			{
				if (entry.Visible)
				{
					entry.Alive = entry.NPC.Alive;
					entry.Hostile = IsHostile(entry.NPC);

					entry.LastKnownPosition = entry.NPC.Position;
					entry.LastSeenTime = Time.time;
				}
			}
		}


		#endregion


		internal void UpdateNPCsInRange(HashSet<NonPC> list)
		{
			foreach (NonPC otherNPC in list)
			{
				bool valid = otherNPC != null && otherNPC != npc && otherNPC.Alive;

				if (valid && !DetectionList.Contains(otherNPC) && IsWithinFOV(otherNPC) && CanRaycast(otherNPC))
				{
					DetectionEntry entry = new DetectionEntry
					{
						NPC = otherNPC,
						Visible = true,
						LastKnownPosition = otherNPC.Position,
						LastSeenTime = Time.time,
						Distance = Vector3.Distance(npc.Position, otherNPC.Position),
						Alive = true,
						Hostile = IsHostile(otherNPC)
					};

					DetectionList.Add(entry);
				}

			}
		}


		//void Scan()
		//{
		//	//Collider[] colliders = Physics.OverlapSphere(npc.SensorPosition, range, ScanMask, QueryTriggerInteraction.Ignore);

		//	int size = Physics.OverlapSphereNonAlloc(npc.SensorPosition, range, collidersBuffer, ScanMask, QueryTriggerInteraction.Ignore);

		//	if (size >= collidersBufferSize)
		//	{
		//		Debug.Log($"Colliders buffer size = {size}  has been reached! on NPC: '{npc.name}'");
		//	}

		//	for (int i = 0; i < size; i++)
		//	{
		//		Collider collider = collidersBuffer[i];

		//		NonPC otherNPC = collider.GetComponentInParent<NonPC>();

		//		bool valid = otherNPC != null && otherNPC != npc && otherNPC.Alive;

		//		if (valid && !DetectionList.Contains(otherNPC) && IsWithinFOV(otherNPC) && CanRaycast(otherNPC))
		//		{
		//			DetectionEntry entry = new DetectionEntry
		//			{
		//				NPC = otherNPC,
		//				Visible = true,
		//				LastKnownPosition = otherNPC.Position,
		//				LastSeenTime = Time.time,
		//				Distance = Vector3.Distance(npc.Position, otherNPC.Position),
		//				Alive = true,
		//				Hostile = IsHostile(otherNPC)
		//			};

		//			DetectionList.Add(entry);
		//		}

		//	}
		//}


		public bool IsVisible(NonPC target)
		{
			return DetectionList.IsVisible(target);
		}


		bool IsHostile(NonPC otherNPC)
		{
			return npc.IsHostile(otherNPC);
		}


		bool IsWithinFOV(NonPC target)
		{
			Vector3 toTarget = target.Position - npc.Position;
			toTarget.Normalize();

			return Vector3.Dot(GazeForward, toTarget) > fov;
		}


		bool CanRaycast(NonPC target)
		{
			Ray ray = new Ray(npc.SensorPosition, target.SensorPosition - npc.SensorPosition);

			RaycastHit[] hits = Physics.RaycastAll(ray, range, RaycastMask, QueryTriggerInteraction.Ignore);

			System.Array.Sort(hits, (hit1, hit2) => hit1.distance.CompareTo(hit2.distance));


			foreach (RaycastHit hit in hits)
			{
				NonPC hitNPC = hit.collider.GetComponentInParent<NonPC>();


				// ignoring hits on self
				if (hitNPC == this.npc)
				{
					continue;
				}

				if (hitNPC == null || hitNPC != target)
				{
					// we hit a wall or another NPC
					return false;
				}

				if (hitNPC == target)
				{
					return true;
				}
			}


			return false;
		}


		void UpdateDetectedEntries()
		{
			DetectionList.RemoveOldEntries(EntryExpirationTime);


			for (int i = DetectionList.Count - 1; i >= 0; i--)
			{
				DetectionEntry entry = DetectionList.GetEntryAtIndex(i);

				float distance = Vector3.Distance(npc.Position, entry.LastKnownPosition);

				entry.Distance = distance;

				
				if (distance > range + 2f || !IsWithinFOV(entry.NPC))
				{
					entry.Visible = false;
				}
				else
				{
					entry.Visible = CanRaycast(entry.NPC);
				}


				if (entry.Visible)
				{
					// we only update hostility when entry is visible
					entry.Hostile = IsHostile(entry.NPC);

					entry.LastKnownPosition = entry.NPC.Position;
					entry.LastSeenTime = Time.time;
				}
			}

		}

		
	}
}
