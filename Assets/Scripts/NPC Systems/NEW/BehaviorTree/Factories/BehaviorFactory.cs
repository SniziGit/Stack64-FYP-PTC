using UnityEngine;

namespace NPC_Systems.TaskSystem
{
    /// <summary>
    /// Static factory methods that build reusable behavior tree branches.
    /// </summary>
    public class BehaviorFactory
    {

        public static Task LookAround()
        {
            Repeater repeater = new Repeater
            {
                RepeatForever = false,
                Iterations = 3,
                IterationsRandom = 2
            };

            repeater.SetFoldoutVisible(false);
            repeater.Name = "Look Around";


            Sequence sequence = new Sequence(new LookAtRandomAngle(), new Wait(1f, 2f));

            repeater.Child = sequence;

            return repeater;
        }

        public static Task SearchArea(SharedVector3 AreaCenter, SharedFloat AreaRadius)
        {
            Repeater repeater = new Repeater
            {
                RepeatForever = false,
                Iterations = 3,
                IterationsRandom = 2,

                Name = "Search Area",
                FoldoutVisible = false
            };


            SharedVector3 destination = new SharedVector3();

            Sequence sequence = new Sequence();

            sequence.AddTask(new PickRandomDesinationInArea(AreaCenter, AreaRadius, destination));
            sequence.AddTask(new ParallelSelector(new GoTo(destination), new Wait(10f, 5f)));
            sequence.AddTask(LookAround());

            repeater.Child = sequence;


            return repeater;
        }


        public static Task Wander(WanderParameters p)
        {
            Sequence sequence = new Sequence();

            SharedVector3 wanderDestination = new();

            Sequence moveSequence = new Sequence() { Name = "Move" };
            moveSequence.AddTask(new PickRandomDestination(p.SearchRadius, wanderDestination));
            moveSequence.AddTask(new GoTo(wanderDestination));

            sequence.AddTask(new Wait(p.MaxWaitTime, p.MaxWaitTimeRandom));
            sequence.AddTask(new ParallelSelector(
                new Repeater(moveSequence), 
                new Wait(p.MaxWanderTime, p.MaxWanderTimeRandom))
                );

            Repeater root = new Repeater(sequence)
            { 
                Name = "Wander",
                FoldoutVisible = false
            };

            return root;
        }


        public static Task Wander()
        {
            return Wander(new WanderParameters
            {
                SearchRadius = 20,

                MaxWanderTime = 5,
                MaxWanderTimeRandom = 25,

                MaxWaitTime = 1,
                MaxWaitTimeRandom = 5
            });
        }

    }
}
