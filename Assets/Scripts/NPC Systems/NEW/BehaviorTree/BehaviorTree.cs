using UnityEngine;

namespace NPC_Systems.TaskSystem
{
    public class BehaviorTree : MonoBehaviour
    {
        [SerializeField] bool RestartWhenDone = true;
        [SerializeField] ExternalBehaviorTree externalBehaviorTree;

        public BehaviorTreeData Data = new();
        bool hasAwaken = false;
        public Task Root;
        internal int Restarts = 0;


        private void Awake()
        {
            hasAwaken = false;
        }

        private void OnDrawGizmos()
        {
            if (Root == null)
            {
                return;
            }
            Root.OnDrawGizmos();
        }

        private void OnDrawGizmosSelected()
        {
            if (Root == null)
            {
                return;
            }
            Root.OnDrawGizmosSelected();
        }

        private void Update()
        {
            if (!hasAwaken)
            {
                AwakenRootTask();

                hasAwaken = true;
            }

            if (Root == null)
            {
                return;
            }

            //we dont execute the tree if root task is inactive
            if (Root != null && Root.Status == TaskStatus.Inactive)
            {
                return;
            }

            TaskStatus status = Task.Update(Root);

            if (status == TaskStatus.Success || status == TaskStatus.Failure)
            {
                if (RestartWhenDone)
                {
                    Task.Restart(Root);
                    Restarts++;
                }
                else
                {
                    Task.Stop(Root);
                }
            }
        }

        /// <summary>
        /// Builds the root task from the external behavior tree and creates shared data.
        /// Does not awaken or start the tree.
        /// </summary>
        public void CreateBehaviorTreeInternal()
        {
            if (externalBehaviorTree == null)
            {
                return;
            }

            Root = externalBehaviorTree.CreateBehaviorTree();
            externalBehaviorTree.CreateData(Data);

            if (Root != null)
            {
                Root.SetOwner(gameObject);
            }
        }

        private void AwakenRootTask()
        {
            // if we have an external behavior tree we create it here
            CreateBehaviorTreeInternal();

            if (Root == null)
            {
                Debug.LogError($"Behavior Tree in Object '{gameObject.name}' has a null root task.");
                return;
            }

            //setting the owner for each task of the tree
            Root.SetOwner(gameObject);

            //calling OnAwake on each task on the tree
            Task.Awaken(Root);

            //starting the root
            Task.Start(Root);
        }
    }
}
