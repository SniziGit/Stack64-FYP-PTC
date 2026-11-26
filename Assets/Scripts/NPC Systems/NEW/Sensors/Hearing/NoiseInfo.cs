using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NPC_Systems
{
    public enum NoiseType
    {
        Common,
        GunFire,
        BulletImpact
    }

    public struct NoiseInfo
    {
        public NonPC Owner;
        public NoiseType Type;
        public Vector3 Position;
        public float Radius;
    }
}
