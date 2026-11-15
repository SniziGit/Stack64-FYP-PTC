using NUnit.Framework;
using System.Text.RegularExpressions;
using Unity.VisualScripting;
using System.Collections.Generic;
using UnityEngine;

namespace NPC_Systems
{
    public class NonPCGroupManager : MonoBehaviour
    {
        [SerializeField] List<Group> Groups = new List<Group>();

        [ContextMenu("Create Group")]
        public Group CreateGroup()
        {
            GameObject obj = new GameObject($"Group {Groups.Count + 1}");

            obj.transform.parent = transform;

            Group group = obj.AddComponent<Group>();
            Groups.Add(group);

            return group;
        }

    }
}
