using UnityEngine;

namespace NPC_Systems.TaskSystem
{
    public class Log : Task
    {
        public string Text;
        
        public Log(string text)
        {
            Text = text;
        }

        protected override TaskStatus OnUpdate()
        {
            Debug.Log(Text);

            return TaskStatus.Success;
        }

    }
}
