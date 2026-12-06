using ArcToon.Utils;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace ArcToon.Rendering.Universal
{
    // Renders DebugView-tagged geometry after post-processing into activeColorTexture using an
    // isolated transient depth buffer so debug outputs are never tinted by tonemapping or grading
    // and never pollute URP's activeDepthTexture.
    public sealed class DebugViewPass : ScriptableRenderPass
    {
        private static readonly ProfilingSampler s_SurfaceDebugSampler = new ProfilingSampler("ArcToon Debug View");
        private static readonly ProfilingSampler s_OverlayDebugSampler = new ProfilingSampler("ArcToon Debug Overlay");

        private static readonly Color s_ClearColor = new Color(0.05f, 0.05f, 0.06f, 1.0f);

        private Material m_OverlayMaterial;

        private sealed class SurfacePassData
        {
            internal RendererListHandle RendererList;
            internal DebugViewMode Mode;
        }

        private sealed class OverlayPassData
        {
            internal Material Material;
        }

        public DebugViewPass()
        {
            renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing;
            m_OverlayMaterial = CoreUtils.CreateEngineMaterial("Hidden/ArcToon/DebugOverlay");
        }

        public void Dispose()
        {
            CoreUtils.Destroy(m_OverlayMaterial);
            m_OverlayMaterial = null;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            DebugViewMode mode = DebugViewManager.Mode;
            if (mode == DebugViewMode.None)
            {
                return;
            }

            UniversalRenderingData renderingData = frameData.Get<UniversalRenderingData>();
            UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();
            UniversalLightData lightData = frameData.Get<UniversalLightData>();
            UniversalResourceData resourceData = frameData.Get<UniversalResourceData>();

            RenderTargetInfo colorInfo = renderGraph.GetRenderTargetInfo(resourceData.activeColorTexture);
            TextureHandle debugDepth = renderGraph.CreateTexture(new TextureDesc(colorInfo.width, colorInfo.height)
            {
                name = "_DebugViewDepth",
                depthBufferBits = DepthBits.Depth24,
                clearBuffer = true,
            });

            using (var builder = renderGraph.AddRasterRenderPass<SurfacePassData>(
                       "ArcToon Debug View", out SurfacePassData passData, s_SurfaceDebugSampler))
            {
                DrawingSettings drawingSettings = RenderingUtils.CreateDrawingSettings(
                    InternalShader.TagId.DebugView,
                    renderingData,
                    cameraData,
                    lightData,
                    SortingCriteria.CommonOpaque);

                FilteringSettings filteringSettings = new FilteringSettings(RenderQueueRange.all);
                RendererListParams rendererListParams = new RendererListParams(
                    renderingData.cullResults, drawingSettings, filteringSettings);

                passData.RendererList = renderGraph.CreateRendererList(rendererListParams);
                passData.Mode = mode;

                builder.UseRendererList(passData.RendererList);
                if (mode == DebugViewMode.AdditionalLightDiffuse && resourceData.additionalShadowsTexture.IsValid())
                {
                    builder.UseTexture(resourceData.additionalShadowsTexture, AccessFlags.Read);
                }
                builder.SetRenderAttachment(resourceData.activeColorTexture, 0, AccessFlags.Write);
                builder.SetRenderAttachmentDepth(debugDepth, AccessFlags.ReadWrite);
                builder.AllowGlobalStateModification(true);

                builder.SetRenderFunc(static (SurfacePassData data, RasterGraphContext context) =>
                {
                    context.cmd.SetGlobalInteger(InternalShader.PropertyID.DebugViewMode, (int)data.Mode);
                    context.cmd.ClearRenderTarget(false, true, s_ClearColor);
                    context.cmd.DrawRendererList(data.RendererList);
                });
            }

            if (mode == DebugViewMode.RegionID && m_OverlayMaterial != null)
            {
                using (var builder = renderGraph.AddRasterRenderPass<OverlayPassData>(
                           "ArcToon Region ID Legend", out OverlayPassData passData, s_OverlayDebugSampler))
                {
                    passData.Material = m_OverlayMaterial;
                    builder.SetRenderAttachment(resourceData.activeColorTexture, 0, AccessFlags.Write);
                    builder.SetRenderFunc(static (OverlayPassData data, RasterGraphContext context) =>
                    {
                        context.cmd.DrawProcedural(Matrix4x4.identity, data.Material, 0, MeshTopology.Triangles, 3, 1);
                    });
                }
            }
        }
    }
}
