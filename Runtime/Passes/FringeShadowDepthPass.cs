using ArcToon.Utils;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace ArcToon.Rendering.Universal
{
    public sealed class FringeShadowDepthPass : ScriptableRenderPass
    {
        private static readonly ProfilingSampler s_ProfilingSampler = new ProfilingSampler("ArcToon Fringe Shadow Depth");

        private sealed class PassData
        {
            internal RendererListHandle RendererList;
        }

        public FringeShadowDepthPass()
        {
            renderPassEvent = RenderPassEvent.BeforeRenderingTransparents;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            UniversalRenderingData renderingData = frameData.Get<UniversalRenderingData>();
            UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();
            UniversalLightData lightData = frameData.Get<UniversalLightData>();

            DrawingSettings drawingSettings = RenderingUtils.CreateDrawingSettings(
                InternalShader.TagId.FringeShadowDepth, renderingData, cameraData, lightData, SortingCriteria.CommonOpaque);
            drawingSettings.perObjectData = PerObjectData.None;
            FilteringSettings filteringSettings = new FilteringSettings(RenderQueueRange.opaque);
            RendererListParams rendererListParams = new RendererListParams(
                renderingData.cullResults, drawingSettings, filteringSettings);
            RendererListHandle rendererList = renderGraph.CreateRendererList(rendererListParams);

            TextureDesc depthDesc = new TextureDesc(
                cameraData.cameraTargetDescriptor.width, cameraData.cameraTargetDescriptor.height, false, false)
            {
                name = "_FringeShadowDepthTexture",
                format = GraphicsFormat.D32_SFloat,
                clearBuffer = true,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            TextureHandle fringeShadowDepth = renderGraph.CreateTexture(depthDesc);

            using (var builder = renderGraph.AddRasterRenderPass<PassData>(
                       "ArcToon Fringe Shadow Depth", out PassData passData, s_ProfilingSampler))
            {
                passData.RendererList = rendererList;

                builder.UseRendererList(passData.RendererList);
                builder.SetRenderAttachmentDepth(fringeShadowDepth, AccessFlags.Write);
                builder.SetGlobalTextureAfterPass(fringeShadowDepth, InternalShader.PropertyID.FringeShadowDepthTexture);
                builder.AllowGlobalStateModification(true);
                builder.SetRenderFunc(static (PassData data, RasterGraphContext context) =>
                {
                    context.cmd.DrawRendererList(data.RendererList);
                });
            }
        }
    }
}
