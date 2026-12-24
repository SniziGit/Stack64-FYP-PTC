using UnityEngine;

namespace NPC_Systems
{
    public interface INoiseListener
    {
        void OnNoiseHeard(NoiseInfo noise);
    }
}
