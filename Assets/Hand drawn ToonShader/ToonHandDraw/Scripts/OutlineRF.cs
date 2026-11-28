using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HandDrawnToon
{ 
    public enum BufferType
    {
        CameraColor,
        Custom
    }

public class OutlineRF : ScriptableRendererFeature
{
    [System.Serializable]
    public class Settings
    {
        public RenderPassEvent renderPassEvent = RenderPassEvent.AfterRenderingOpaques;

        public Material blitMaterial = null;
        public int blitMaterialPassIndex = -1;
        public int renderLoop = 1;
        public BufferType sourceType = BufferType.CameraColor;
        public BufferType destinationType = BufferType.CameraColor;
        public string sourceTextureId = "_SourceTexture";
        public string destinationTextureId = "_DestinationTexture";
    }

    public Settings settings = new Settings();
    OutlinePass blitPass;

    public override void Create()
    {
        blitPass = new OutlinePass(name);
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (!shouldExecute(renderingData))
            return;

        if (settings.blitMaterial == null)
        {
            Debug.LogWarningFormat("Missing Blit Material. {0} blit pass will not execute. Check for missing reference in the assigned renderer.", GetType().Name);
            return;
        }
        blitPass.renderPassEvent = settings.renderPassEvent;
        blitPass.settings = settings;

        renderer.EnqueuePass(blitPass);
    }
    bool shouldExecute(in RenderingData data)
    {
        if (data.cameraData.cameraType != CameraType.Game || !data.cameraData.postProcessEnabled)
            return false;
        return true;
    }
}


}