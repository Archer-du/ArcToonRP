using ArcToon.Utils;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace ArcToon.Rendering.Universal
{
    public sealed class GeometryOutlinePass : ScriptableRenderPass
    {
        private static readonly ProfilingSampler s_ProfilingSampler = new ProfilingSampler("ArcToon Outline");

        private sealed class PassData
        {
            internal RendererListHandle RendererList;
        }

        public GeometryOutlinePass()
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

            using (var builder = renderGraph.AddRasterRenderPass<PassData>("ArcToon Outline", out PassData passData, s_ProfilingSampler))
            {
                // Fixed front-to-back sorting keeps opaque draw order deterministic.
                DrawingSettings drawingSettings = RenderingUtils.CreateDrawingSettings(
                    InternalShader.TagId.GeometryOutline, renderingData, cameraData, lightData, SortingCriteria.CommonOpaque);
                FilteringSettings filteringSettings = new FilteringSettings(RenderQueueRange.opaque);
                RendererListParams rendererListParams = new RendererListParams(
                    renderingData.cullResults, drawingSettings, filteringSettings);

                passData.RendererList = renderGraph.CreateRendererList(rendererListParams);

                builder.UseRendererList(passData.RendererList);

                builder.UseGlobalTexture(InternalShader.PropertyID.CameraDepthTexture, AccessFlags.Read);
                builder.SetRenderAttachment(resourceData.activeColorTexture, 0, AccessFlags.Write);

                if (resourceData.activeDepthTexture.IsValid())
                {
                    builder.SetRenderAttachmentDepth(resourceData.activeDepthTexture, AccessFlags.Write);
                }

                builder.SetRenderFunc(static (PassData data, RasterGraphContext context) => ExecutePass(data, context));
            }
        }

        private static void ExecutePass(PassData data, RasterGraphContext context)
        {
            context.cmd.DrawRendererList(data.RendererList);
        }
    }
}
