using UnityEngine;
namespace NPC_Systems.TaskSystem
{
    public class Condition : Task
    {

        /// <summary>
        /// If true the return value of OnUpdate will be inverted.
        /// </summary>
        public bool Invert = false;


        /// <summary>
        /// Conditions should not override the OnEntry/OnExit methods, so we seal them.
        /// </summary>
        protected override sealed void OnEntry() { }

        /// <summary>
        /// Conditions should not override the OnEntry/OnExit methods, so we seal them.
        /// </summary>
        protected override sealed void OnExit() { }

    }
}  
