using ArcToon.Utils;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace ArcToon.Rendering.Universal
{
    public sealed class TransparentDepthPass : ScriptableRenderPass
    {
        private static readonly ProfilingSampler s_ProfilingSampler = new ProfilingSampler("ArcToon Transparent Depth");

        private sealed class PassData
        {
            internal RendererListHandle RendererList;
        }

        public TransparentDepthPass()
        {
            renderPassEvent = RenderPassEvent.BeforeRenderingTransparents;
            ConfigureInput(ScriptableRenderPassInput.Depth);
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            UniversalRenderingData renderingData = frameData.Get<UniversalRenderingData>();
            UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();
            UniversalLightData lightData = frameData.Get<UniversalLightData>();
            UniversalResourceData resourceData = frameData.Get<UniversalResourceData>();

            if (!resourceData.cameraDepthTexture.IsValid())
                return;

            DrawingSettings drawingSettings = RenderingUtils.CreateDrawingSettings(
                InternalShader.TagId.DepthOnly, renderingData, cameraData, lightData, SortingCriteria.CommonTransparent);
            drawingSettings.perObjectData = PerObjectData.None;
            FilteringSettings filteringSettings = new FilteringSettings(RenderQueueRange.transparent);
            RendererListParams rendererListParams = new RendererListParams(
                renderingData.cullResults, drawingSettings, filteringSettings);
            RendererListHandle rendererList = renderGraph.CreateRendererList(rendererListParams);

            using (var builder = renderGraph.AddRasterRenderPass<PassData>(
                       "ArcToon Transparent Depth", out PassData passData, s_ProfilingSampler))
            {
                passData.RendererList = rendererList;

                builder.UseRendererList(passData.RendererList);
                builder.SetRenderAttachmentDepth(resourceData.cameraDepthTexture, AccessFlags.ReadWrite);
                builder.SetGlobalTextureAfterPass(resourceData.cameraDepthTexture, InternalShader.PropertyID.CameraDepthTexture);
                builder.SetRenderFunc(static (PassData data, RasterGraphContext context) =>
                {
                    context.cmd.DrawRendererList(data.RendererList);
                });
            }
        }
    }
}
