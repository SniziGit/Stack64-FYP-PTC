using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering;
namespace HandDrawnToon
{
    [VolumeComponentMenu("Custom/Outline Volume")]
    public class OutlineVolume : VolumeComponent, IPostProcessComponent
    {
        public FloatParameter LineThickness = new(0.00073f);
        public FloatParameter NormalThreshold = new(1f);
        public FloatParameter DepthThreshold = new(0.001f);

        public bool IsActive()
        {
            return true;
        }

        public bool IsTileCompatible()
        {
            return false;
        }
    }
}