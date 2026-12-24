using UnityEngine;

namespace NPC_Systems.TaskSystem
{
    public class TaskSystemTest1 : MonoBehaviour
    {
        Task root;

        void Start()
        {
            Sequence sequence = new Sequence();

            Log log = new Log("Hello World!");
            Wait wait = new Wait(1f);

            sequence.CreateTasks(log, wait);

            Repeater repeater = new Repeater(sequence);

            root = repeater;

            Task.Awaken(root);
            Task.Start(root);
        }

        private void Update()
        {
            Task.Update(root);
        }
    }
}
