using UnityEngine.Rendering.Universal;
using UnityEngine;
using UnityEngine.Rendering;

namespace HandDrawnToon
{
    /// <summary>
    /// Draws full screen mesh using given material and pass and reading from source target.
    /// </summary>
    public class OutlinePass : UnityEngine.Rendering.Universal.ScriptableRenderPass
    {
        public FilterMode filterMode { get; set; }
        public OutlineRF.Settings settings;

        RTHandle source;
        RTHandle destination;
        RTHandle temporaryRT;

        bool isSourceAndDestinationSameTarget;
        bool loopRender = false;

        string m_ProfilerTag;

        VolumeStack stack;
        OutlineVolume outlineVolume;

        public OutlinePass(string tag)
        {
            m_ProfilerTag = tag;
        }

        public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData renderingData)
        {
            RenderTextureDescriptor blitTargetDescriptor = renderingData.cameraData.cameraTargetDescriptor;
            blitTargetDescriptor.depthBufferBits = 0;

            isSourceAndDestinationSameTarget = (settings.sourceType == settings.destinationType &&
                (settings.sourceType == BufferType.CameraColor || settings.sourceTextureId == settings.destinationTextureId)) && settings.renderLoop<=1;
            loopRender = !isSourceAndDestinationSameTarget && settings.renderLoop > 1;

            var renderer = renderingData.cameraData.renderer;

            if (settings.sourceType == BufferType.CameraColor)
            {
                source = renderer.cameraColorTargetHandle;
            }
            else
            {
                RTHandle sourceHandle = RTHandles.Alloc(blitTargetDescriptor, filterMode);
                source = sourceHandle;
            }

            if (isSourceAndDestinationSameTarget)
            {
                temporaryRT = RTHandles.Alloc(blitTargetDescriptor, filterMode);
                destination = temporaryRT;
            }
            else if (settings.destinationType == BufferType.CameraColor)
            {
                destination = renderer.cameraColorTargetHandle;
            }
            else
            {
                RTHandle destHandle = RTHandles.Alloc(blitTargetDescriptor, filterMode);
                destination = destHandle;
            }
        }

        private void SetMaterial(ref Material mat)
        {
            mat.SetFloat("_Delta", outlineVolume.LineThickness.value);
            mat.SetFloat("_NormalThreshold", outlineVolume.NormalThreshold.value);
            mat.SetFloat("_DepthThreshold", outlineVolume.DepthThreshold.value);
        }

        /// <inheritdoc/>
        public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
        {
            CommandBuffer cmd = CommandBufferPool.Get(m_ProfilerTag);

            stack = VolumeManager.instance.stack;
            outlineVolume = stack.GetComponent<OutlineVolume>();
            SetMaterial(ref settings.blitMaterial);
            // Can't read and write to same color target, create a temp render target to blit.

            if (settings.renderLoop>1)
            {
                for (int i = 0; i < settings.renderLoop; i++)
                {
                    Blitter.BlitCameraTexture(cmd, source, destination, settings.blitMaterial, settings.blitMaterialPassIndex + i);
                    Blitter.BlitCameraTexture(cmd, destination, source);
                }
            }
            else if (isSourceAndDestinationSameTarget)
            {
                Blitter.BlitCameraTexture(cmd, source, destination, settings.blitMaterial, settings.blitMaterialPassIndex);
                Blitter.BlitCameraTexture(cmd, destination, source);
            }
            else if(!loopRender)
            {
                Blitter.BlitCameraTexture(cmd, source, destination, settings.blitMaterial, settings.blitMaterialPassIndex);
            }
            else
            {
                for(int i = 0; i < settings.renderLoop;i++)
                {
                    Blitter.BlitCameraTexture(cmd, source, destination, settings.blitMaterial, settings.blitMaterialPassIndex+i);
                    Blitter.BlitCameraTexture(cmd, destination, source);
                }
                //Blitter.BlitCameraTexture(cmd, source, destination, settings.blitMaterial, settings.blitMaterialPassIndex);
                //Blitter.BlitCameraTexture(cmd, destination, source);
            }

            context.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
        }

        /// <inheritdoc/>
        public override void OnCameraCleanup(CommandBuffer cmd)
        {
            if (temporaryRT != null)
            {
                temporaryRT.Release();
                temporaryRT = null;
            }

            if (settings.sourceType != BufferType.CameraColor && source != null)
            {
                source.Release();
                source = null;
            }

            if (settings.destinationType != BufferType.CameraColor && destination != null && destination != temporaryRT)
            {
                destination.Release();
                destination = null;
            }
        }
    }
}
