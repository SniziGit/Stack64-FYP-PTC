using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace HandDrawnToon
{
    [ExecuteAlways]
    public class LoadPipeline : MonoBehaviour
    {
        public UniversalRenderPipelineAsset pipelineAsset;
        private void OnEnable()
        {
            UpdatePipeline();
        }

        void UpdatePipeline()
        {
            if (pipelineAsset)
            {
                GraphicsSettings.defaultRenderPipeline = pipelineAsset;
            }
        }


    }

}
