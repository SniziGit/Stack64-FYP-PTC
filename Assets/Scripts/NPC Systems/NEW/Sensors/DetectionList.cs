using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NPC_Systems
{

	[System.Serializable]
	public class DetectionList
	{
		[SerializeField]
		List<DetectionEntry> list = new List<DetectionEntry>();


		public IReadOnlyList<DetectionEntry> List => list.AsReadOnly();


		public int Count => list.Count;


		#region Useful Counts

		/// <summary>
		/// Returns the number of visible and hostile NPCs
		/// </summary>
		public int VisibleHostilesCount
		{
			get
			{
				int count = 0;

				foreach (var entry in list)
				{
					if (entry.Hostile && entry.Visible)
					{
						count++;
					}
				}

				return count;
			}
		}


		public int OutOfSightHostilesCount
		{
			get
			{
				int count = 0;

				foreach (var entry in list)
				{
					if (entry.Hostile && !entry.Visible)
					{
						count++;
					}
				}

				return count;
			}
		}


		/// <summary>
		/// Returns the number of all NPCs that are considered hostile.
		/// </summary>
		public int HostilesCount
		{
			get
			{
				int count = 0;

				foreach (var entry in list)
				{
					if (entry.Hostile)
					{
						count++;
					}
				}

				return count;
			}
		}


		/// <summary>
		/// Returns the number of all visible NPCs including hostiles and non-hostiles.
		/// </summary>
		public int VisibleNonPCsCount
		{
			get
			{
				int count = 0;

				foreach (var entry in list)
				{
					if (entry.Visible)
					{
						count++;
					}
				}

				return count;
			}
		}


		#endregion


		public bool IsVisible(NonPC npc)
		{
			if (Contains(npc, out DetectionEntry entry) == false)
			{
				return false;
			}

			return entry.Visible;
		}


		public DetectionEntry GetEntryAtIndex(int index)
		{
			return list[index];
		}


		public DetectionEntry GetEntry(NonPC npc)
		{
			foreach (var entry in list)
			{
				if (npc == entry.NPC) return entry;
			}

			return null;
		}


		/// <summary>
		/// Sorts by distance ascending.
		/// </summary>
		public void Sort()
		{
			list.Sort((a, b) => a.Distance.CompareTo(b.Distance));
		}


		public void Clear()
		{
			list.Clear();
		}


		public void Add(DetectionEntry entry)
		{
			list.Add(entry);
		}


		public void Remove(DetectionEntry entry)
		{
			if (entry == null)
			{
				Debug.LogError("Trying to remove a null entry.");
				return;
			}

			list.Remove(entry);
		}

		public void Remove(NonPC npc)
		{
			DetectionEntry entry = GetEntry(npc);

			Remove(entry);
		}


		public bool Contains(NonPC npc)
		{
			return Contains(npc, out _);
			// _ is a discard introduced in c# 7
			// it tells the compiler to ignore the value
		}


		public bool Contains(NonPC npc, out DetectionEntry outputEntry)
		{
			foreach (DetectionEntry entry in list)
			{
				if (npc == entry.NPC)
				{
					outputEntry = entry;
					return true;
				}
			}

			outputEntry = null;
			return false;
		}


		public void RemoveOldEntries(float maxTime = 120f)
		{
			for (int i = list.Count - 1; i >= 0; i--)
			{
				DetectionEntry entry = list[i];

				float timeSinceVisible = Time.time - entry.LastSeenTime;

				if (timeSinceVisible >= maxTime)
				{
					list.RemoveAt(i);
				}
			}
		}


	}
}