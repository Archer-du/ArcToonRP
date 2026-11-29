using System.Collections.Generic;
using ArcToon.Utils;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace ArcToon.Rendering.Universal
{
    public sealed class ForwardCorePass : ScriptableRenderPass
    {
        private static readonly ProfilingSampler s_ProfilingSampler = new ProfilingSampler("ArcToon Forward");

        private static readonly List<ShaderTagId> s_ShaderTagIds = new List<ShaderTagId>
        {
            InternalShader.TagId.ForwardCore,
            InternalShader.TagId.ForwardUnlit,
        };

        private sealed class PassData
        {
            internal RendererListHandle RendererList;
            internal RendererListHandle[] AdditiveRendererLists;
        }

        public ForwardCorePass()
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

            using (var builder = renderGraph.AddRasterRenderPass<PassData>("ArcToon Forward", out PassData passData, s_ProfilingSampler))
            {
                builder.UseAllGlobalTextures(true);

                // ForwardCore and ForwardUnlit share the opaque list; fixed front-to-back
                // sorting keeps opaque draw order deterministic.
                DrawingSettings drawingSettings = RenderingUtils.CreateDrawingSettings(
                    s_ShaderTagIds, renderingData, cameraData, lightData, SortingCriteria.CommonOpaque);

                FilteringSettings filteringSettings = new FilteringSettings(RenderQueueRange.opaque);
                RendererListParams rendererListParams = new RendererListParams(
                    renderingData.cullResults, drawingSettings, filteringSettings);

                passData.RendererList = renderGraph.CreateRendererList(rendererListParams);
                builder.UseRendererList(passData.RendererList);

                ShaderTagId[] additiveTags = InternalShader.TagId.ForwardAdditivePasses;
                passData.AdditiveRendererLists = new RendererListHandle[additiveTags.Length];
                for (int i = 0; i < additiveTags.Length; i++)
                {
                    DrawingSettings additiveDrawingSettings = RenderingUtils.CreateDrawingSettings(
                        additiveTags[i], renderingData, cameraData, lightData, SortingCriteria.CommonOpaque);
                    RendererListParams additiveParams = new RendererListParams(
                        renderingData.cullResults, additiveDrawingSettings, filteringSettings);
                    passData.AdditiveRendererLists[i] = renderGraph.CreateRendererList(additiveParams);
                    builder.UseRendererList(passData.AdditiveRendererLists[i]);
                }

                builder.UseGlobalTexture(InternalShader.PropertyID.CameraDepthTexture, AccessFlags.Read);
                builder.UseGlobalTexture(InternalShader.PropertyID.FringeShadowDepthTexture, AccessFlags.Read);
                builder.UseGlobalTexture(InternalShader.PropertyID.SceneOnlyMainLightShadowmap, AccessFlags.Read);
                builder.UseGlobalTexture(InternalShader.PropertyID.PerObjectShadowAtlas, AccessFlags.Read);
                builder.SetRenderAttachment(resourceData.activeColorTexture, 0, AccessFlags.Write);

                if (resourceData.activeDepthTexture.IsValid())
                {
                    builder.SetRenderAttachmentDepth(resourceData.activeDepthTexture, AccessFlags.ReadWrite);
                }

                TextureHandle mainShadowsTexture = resourceData.mainShadowsTexture;
                TextureHandle additionalShadowsTexture = resourceData.additionalShadowsTexture;

                if (mainShadowsTexture.IsValid())
                {
                    builder.UseTexture(mainShadowsTexture, AccessFlags.Read);
                }

                if (additionalShadowsTexture.IsValid())
                {
                    builder.UseTexture(additionalShadowsTexture, AccessFlags.Read);
                }

                builder.SetRenderFunc(static (PassData data, RasterGraphContext context) => ExecutePass(data, context));
            }
        }

        private static void ExecutePass(PassData data, RasterGraphContext context)
        {
            context.cmd.DrawRendererList(data.RendererList);
            for (int i = 0; i < data.AdditiveRendererLists.Length; i++)
            {
                context.cmd.DrawRendererList(data.AdditiveRendererLists[i]);
            }
        }
    }
}
