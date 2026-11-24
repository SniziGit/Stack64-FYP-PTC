using UnityEditor;
using UnityEngine;

namespace NPC_Systems.TaskSystem
{
    public class Wait : Task
    {
        public float Duration = 1f;
        public float DurationRandom = 0f;

        private float timer = 0f;

        public Wait(float duration = 1f, float durationRandom = 0f)
        {
            this.Duration = duration;
            this.DurationRandom = durationRandom;
        }

        protected override void OnEntry()
        {
            timer = Duration + Random.Range(0f, DurationRandom);
        }

        protected override TaskStatus OnUpdate()
        {
            timer -= Time.deltaTime;

            if (timer <= 0f)
            {
                timer = 0f;

                return TaskStatus.Success;
            }

            return TaskStatus.Running;
        }
    }
}
