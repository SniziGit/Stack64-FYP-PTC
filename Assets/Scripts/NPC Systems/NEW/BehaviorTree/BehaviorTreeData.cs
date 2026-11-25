using NPC_Systems.TaskSystem;
using UnityEngine;

namespace NPC_Systems
{
    public class BehaviorTreeData
    {
        public SharedVariableList<NonPC> NPCList = new();

        public SharedVariableList<float> FloatList = new();
        public SharedVariableList<bool> BoolList = new();
        public SharedVariableList<int> IntList = new();
        public SharedVariableList<string> StringList = new();

        public SharedVariableList<Vector3> Vector3List = new();
        public SharedVariableList<Vector2> Vector2List = new();

        public SharedVariableList<Transform> TransformList = new();
        public SharedVariableList<GameObject> GameObjectList = new();
    }
}
