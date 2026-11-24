using System.Threading.Tasks;
using UnityEngine;
namespace NPC_Systems.TaskSystem
{
    public class Idle : Action
    {
        protected override TaskStatus OnUpdate()
        {
            return TaskStatus.Running;
        }
    }
}
