using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NPC_Systems.TaskSystem
{

	public class NonPCSensor : NonPCComponent
	{
		[SerializeField]
		float range = 10.0f;

		[SerializeField, Range(-1f, 1f)]
		float fov = 0.5f;

		[SerializeField]
		float scanRate = 0.25f;

		[SerializeField]
		LayerMask ScanMask = Physics.DefaultRaycastLayers;

		/// <summary>
		/// Contains all detected NPCs, including hostile targets
		/// </summary>
		[SerializeField]
		public DetectionList DetectionList = new DetectionList();


		#region Convenient Properties

		public int VisibleHostilesCount => DetectionList.VisibleHostilesCount;

		public int OutOfSightHostileCount => DetectionList.OutOfSightHostilesCount;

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
			Vector3 previousPoint = transform.position + (Quaternion.Euler(0, angleLeft, 0) * transform.forward) * range + verticalOffset;

			Gizmos.DrawLine(transform.position + verticalOffset, previousPoint);

			for (int i = 1; i <= segments; i++)
			{
				float currentAngle = angleLeft + angleStep * i;
				Vector3 currentPoint = transform.position + (Quaternion.Euler(0, currentAngle, 0) * transform.forward) * range;

				currentPoint += verticalOffset;

				Gizmos.DrawLine(previousPoint, currentPoint);
				previousPoint = currentPoint;
			}

			Gizmos.DrawLine(transform.position + verticalOffset, previousPoint);
		}


		#endregion


		private void OnDisable()
		{
			DetectionList.Clear();
		}


		IEnumerator Start()
		{
			DetectionList.Clear();

			yield return new WaitForSeconds(Random.Range(0f, scanRate));

			WaitForSeconds scanTime = new WaitForSeconds(scanRate);


			while (true)
			{
				if (enabled == false)
				{
					yield return scanTime;
				}

				Scan();
				UpdateDetectedEntries();

				DetectionList.Sort();

				yield return scanTime;
			}
		}


		private void Update()
		{
			// Updating entry values that don't require a raycast or heavier operations every frame.
			foreach (var entry in DetectionList.List)
			{
				if (entry.Visible)
				{
					entry.Hostile = IsHostile(entry.NPC);

					entry.LastKnownPosition = entry.NPC.Position;
					entry.LastSeenTime = Time.time;
				}
			}
		}


		#endregion


		void Scan()
		{
			Collider[] colliders = Physics.OverlapSphere(npc.SensorPosition, range, ScanMask, QueryTriggerInteraction.Ignore);

			foreach (Collider collider in colliders)
			{
				NonPC otherNPC = collider.GetComponentInParent<NonPC>();

				bool valid = otherNPC != null && otherNPC != npc;

				if (valid && !DetectionList.Contains(otherNPC) && IsWithinFOV(otherNPC) && CanRaycast(otherNPC))
				{
					DetectionEntry entry = new DetectionEntry
					{
						NPC = otherNPC,
						Visible = true,
						LastKnownPosition = otherNPC.Position,
						LastSeenTime = Time.time,
						Distance = Vector3.Distance(npc.Position, otherNPC.Position),
						Hostile = IsHostile(otherNPC)
					};

					DetectionList.Add(entry);
				}

			}
		}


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

			return Vector3.Dot(npc.transform.forward, toTarget) > fov;
		}


		bool CanRaycast(NonPC target)
		{
			Ray ray = new Ray(npc.SensorPosition, target.SensorPosition - npc.SensorPosition);

			RaycastHit[] hits = Physics.RaycastAll(ray, range, ScanMask, QueryTriggerInteraction.Ignore);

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
			DetectionList.RemoveOldEntries(120.0f);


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
