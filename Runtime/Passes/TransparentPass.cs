using ArcToon.Utils;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace ArcToon.Rendering.Universal
{
    public sealed class TransparentPass : ScriptableRenderPass
    {
        private static readonly ProfilingSampler s_WeightedGeometrySampler = new ProfilingSampler("ArcToon Weighted Geometry");
        private static readonly ProfilingSampler s_WeightedCompositeSampler = new ProfilingSampler("ArcToon Weighted Composite");
        private static readonly ProfilingSampler s_PeelingLayerSampler = new ProfilingSampler("ArcToon Peeling Layer");
        private static readonly ProfilingSampler s_PeelingCompositeSampler = new ProfilingSampler("ArcToon Peeling Composite");
        private static readonly ProfilingSampler s_TransparentOutlineSampler = new ProfilingSampler("ArcToon Transparent Outline");
        private static readonly MaterialPropertyBlock s_CompositePropertyBlock = new MaterialPropertyBlock();

        private const int k_DepthPeelingLayers = 4;

        private Material m_BlitterMaterial;

        private sealed class GeometryPassData
        {
            internal RendererListHandle RendererList;
        }

        private sealed class WeightedCompositePassData
        {
            internal Material Material;
            internal TextureHandle Accumulate;
            internal TextureHandle Revealage;
        }

        private sealed class PeelingLayerPassData
        {
            internal RendererListHandle RendererList;
            internal TextureHandle OpaqueDepth;
            internal TextureHandle DualDepthRef;
            internal int LayerIndex;
        }

        private sealed class PeelingCompositePassData
        {
            internal Material Material;
            internal TextureHandle OpaqueColor;
            internal TextureHandle Clip0;
            internal TextureHandle Clip1;
            internal TextureHandle Clip2;
            internal TextureHandle Clip3;
            internal int LayerIndex;
        }

        private sealed class OutlinePassData
        {
            internal RendererListHandle RendererList;
        }

        public TransparentPass()
        {
            renderPassEvent = RenderPassEvent.BeforeRenderingTransparents;
            ConfigureInput(ScriptableRenderPassInput.Depth);
            m_BlitterMaterial = CoreUtils.CreateEngineMaterial("Hidden/ArcToon/Blitter");
        }

        public void Dispose()
        {
            CoreUtils.Destroy(m_BlitterMaterial);
            m_BlitterMaterial = null;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            if (m_BlitterMaterial == null)
                return;

            UniversalRenderingData renderingData = frameData.Get<UniversalRenderingData>();
            UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();
            UniversalLightData lightData = frameData.Get<UniversalLightData>();
            UniversalResourceData resourceData = frameData.Get<UniversalResourceData>();

            var colorInfo = renderGraph.GetRenderTargetInfo(resourceData.activeColorTexture);
            int width = colorInfo.width;
            int height = colorInfo.height;
            // The OIT buffers store coverage in the alpha channel, so they require a format with alpha.
            GraphicsFormat colorFormat = GraphicsFormat.R16G16B16A16_SFloat;

            TextureHandle accumulateRGBA = renderGraph.CreateTexture(new TextureDesc(width, height)
            {
                name = "_AccumulateRGBA",
                format = colorFormat,
                clearBuffer = true,
                filterMode = FilterMode.Point,
            });
            TextureHandle revealage = renderGraph.CreateTexture(new TextureDesc(width, height)
            {
                name = "_AccumulateComplexity",
                format = GraphicsFormat.R16_UNorm,
                clearBuffer = true,
                clearColor = Color.white,
                filterMode = FilterMode.Point,
            });
            TextureHandle opaqueColorBuffer = renderGraph.CreateTexture(new TextureDesc(width, height)
            {
                name = "_OpaqueColorBuffer",
                format = colorFormat,
                clearBuffer = true,
                filterMode = FilterMode.Point,
            });
            TextureHandle[] peelingClips = new TextureHandle[k_DepthPeelingLayers];
            for (int i = 0; i < k_DepthPeelingLayers; i++)
            {
                peelingClips[i] = renderGraph.CreateTexture(new TextureDesc(width, height)
                {
                    name = "_DepthPeelingClip" + i,
                    format = colorFormat,
                    clearBuffer = true,
                    filterMode = FilterMode.Point,
                });
            }
            TextureHandle dualDepthBuffer0 = renderGraph.CreateTexture(new TextureDesc(width, height)
            {
                name = "_DualDepthBuffer0",
                format = GraphicsFormat.D32_SFloat_S8_UInt,
                clearBuffer = true,
                filterMode = FilterMode.Point,
            });
            TextureHandle dualDepthBuffer1 = renderGraph.CreateTexture(new TextureDesc(width, height)
            {
                name = "_DualDepthBuffer1",
                format = GraphicsFormat.D32_SFloat_S8_UInt,
                clearBuffer = true,
                filterMode = FilterMode.Point,
            });

            RendererListHandle weightedAverageList = CreateRendererList(
                renderGraph, renderingData, cameraData, lightData,
                InternalShader.TagId.ForwardTransparentWeightedAverage, SortingCriteria.CommonOpaque);
            RendererListHandle[] depthPeelingLists = new RendererListHandle[k_DepthPeelingLayers];
            for (int i = 0; i < k_DepthPeelingLayers; i++)
            {
                depthPeelingLists[i] = CreateRendererList(
                    renderGraph, renderingData, cameraData, lightData,
                    InternalShader.TagId.ForwardTransparentDepthPeeling, SortingCriteria.CommonOpaque);
            }
            RendererListHandle outlineList = CreateRendererList(
                renderGraph, renderingData, cameraData, lightData,
                InternalShader.TagId.GeometryOutline, SortingCriteria.CommonOpaque);

            using (var builder = renderGraph.AddRasterRenderPass<GeometryPassData>(
                       "ArcToon Weighted Average", out GeometryPassData passData, s_WeightedGeometrySampler))
            {
                passData.RendererList = weightedAverageList;

                builder.UseRendererList(passData.RendererList);
                builder.UseGlobalTexture(InternalShader.PropertyID.FringeShadowDepthTexture, AccessFlags.Read);
                builder.UseGlobalTexture(InternalShader.PropertyID.SceneOnlyMainLightShadowmap, AccessFlags.Read);
                builder.UseGlobalTexture(InternalShader.PropertyID.PerObjectShadowAtlas, AccessFlags.Read);
                if (resourceData.mainShadowsTexture.IsValid())
                {
                    builder.UseTexture(resourceData.mainShadowsTexture, AccessFlags.Read);
                }
                builder.SetRenderAttachment(accumulateRGBA, 0, AccessFlags.Write);
                builder.SetRenderAttachment(revealage, 1, AccessFlags.Write);
                builder.SetRenderAttachmentDepth(resourceData.activeDepthTexture, AccessFlags.Read);
                builder.SetRenderFunc(static (GeometryPassData data, RasterGraphContext context) =>
                {
                    context.cmd.DrawRendererList(data.RendererList);
                });
            }

            using (var builder = renderGraph.AddRasterRenderPass<WeightedCompositePassData>(
                       "ArcToon Weighted Average Composite", out WeightedCompositePassData passData, s_WeightedCompositeSampler))
            {
                passData.Material = m_BlitterMaterial;
                passData.Accumulate = accumulateRGBA;
                passData.Revealage = revealage;

                builder.UseTexture(passData.Accumulate, AccessFlags.Read);
                builder.UseTexture(passData.Revealage, AccessFlags.Read);
                builder.SetRenderAttachment(resourceData.activeColorTexture, 0, AccessFlags.Write);
                builder.SetRenderFunc(static (WeightedCompositePassData data, RasterGraphContext context) =>
                {
                    MaterialPropertyBlock propertyBlock = s_CompositePropertyBlock;
                    propertyBlock.Clear();
                    propertyBlock.SetTexture(InternalShader.PropertyID.AccumulateRGBA, (Texture)data.Accumulate);
                    propertyBlock.SetTexture(InternalShader.PropertyID.AccumulateComplexity, (Texture)data.Revealage);
                    context.cmd.DrawProcedural(Matrix4x4.identity, data.Material, 0, MeshTopology.Triangles, 3, 1, propertyBlock);
                });
            }

            renderGraph.AddBlitPass(
                resourceData.activeColorTexture, opaqueColorBuffer, Vector2.one, Vector2.zero,
                passName: "ArcToon Depth Peeling Opaque Color");

            for (int i = 0; i < k_DepthPeelingLayers; i++)
            {
                int currentDepthIndex = i % 2;
                int referenceDepthIndex = (i + 1) % 2;
                TextureHandle currentDepth = currentDepthIndex == 0 ? dualDepthBuffer0 : dualDepthBuffer1;
                TextureHandle referenceDepth = referenceDepthIndex == 0 ? dualDepthBuffer0 : dualDepthBuffer1;

                using (var builder = renderGraph.AddRasterRenderPass<PeelingLayerPassData>(
                           "ArcToon Depth Peeling Layer", out PeelingLayerPassData passData, s_PeelingLayerSampler))
                {
                    passData.RendererList = depthPeelingLists[i];
                    passData.OpaqueDepth = resourceData.activeDepthTexture;
                    passData.DualDepthRef = referenceDepth;
                    passData.LayerIndex = i;

                    builder.UseRendererList(passData.RendererList);
                    builder.UseGlobalTexture(InternalShader.PropertyID.FringeShadowDepthTexture, AccessFlags.Read);
                    builder.UseGlobalTexture(InternalShader.PropertyID.SceneOnlyMainLightShadowmap, AccessFlags.Read);
                    builder.UseGlobalTexture(InternalShader.PropertyID.PerObjectShadowAtlas, AccessFlags.Read);
                    if (resourceData.mainShadowsTexture.IsValid())
                    {
                        builder.UseTexture(resourceData.mainShadowsTexture, AccessFlags.Read);
                    }
                    builder.UseTexture(passData.OpaqueDepth, AccessFlags.Read);
                    builder.UseTexture(passData.DualDepthRef, AccessFlags.Read);
                    builder.SetRenderAttachment(peelingClips[i], 0, AccessFlags.Write);
                    builder.SetRenderAttachmentDepth(currentDepth, AccessFlags.Write);
                    // The clears in the render function are required by the composite even when the list is empty.
                    builder.AllowPassCulling(false);
                    builder.AllowGlobalStateModification(true);
                    builder.SetRenderFunc(static (PeelingLayerPassData data, RasterGraphContext context) =>
                    {
                        context.cmd.ClearRenderTarget(true, true, Color.clear);
                        context.cmd.SetGlobalTexture(InternalShader.PropertyID.OpaqueDepthBuffer, data.OpaqueDepth);
                        context.cmd.SetGlobalTexture(InternalShader.PropertyID.DualDepthBufferRef, data.DualDepthRef);
                        context.cmd.SetGlobalInt(InternalShader.PropertyID.PeelingLayerIndex, data.LayerIndex);
                        context.cmd.DrawRendererList(data.RendererList);
                    });
                }
            }

            using (var builder = renderGraph.AddRasterRenderPass<PeelingCompositePassData>(
                       "ArcToon Depth Peeling Composite", out PeelingCompositePassData passData, s_PeelingCompositeSampler))
            {
                passData.Material = m_BlitterMaterial;
                passData.OpaqueColor = opaqueColorBuffer;
                passData.Clip0 = peelingClips[0];
                passData.Clip1 = peelingClips[1];
                passData.Clip2 = peelingClips[2];
                passData.Clip3 = peelingClips[3];
                passData.LayerIndex = k_DepthPeelingLayers - 1;

                builder.UseTexture(passData.OpaqueColor, AccessFlags.Read);
                builder.UseTexture(passData.Clip0, AccessFlags.Read);
                builder.UseTexture(passData.Clip1, AccessFlags.Read);
                builder.UseTexture(passData.Clip2, AccessFlags.Read);
                builder.UseTexture(passData.Clip3, AccessFlags.Read);
                builder.SetRenderAttachment(resourceData.activeColorTexture, 0, AccessFlags.Write);
                builder.SetRenderFunc(static (PeelingCompositePassData data, RasterGraphContext context) =>
                {
                    MaterialPropertyBlock propertyBlock = s_CompositePropertyBlock;
                    propertyBlock.Clear();
                    propertyBlock.SetTexture(InternalShader.PropertyID.OpaqueColorBuffer, (Texture)data.OpaqueColor);
                    propertyBlock.SetTexture(InternalShader.PropertyID.DepthPeelingClip0, (Texture)data.Clip0);
                    propertyBlock.SetTexture(InternalShader.PropertyID.DepthPeelingClip1, (Texture)data.Clip1);
                    propertyBlock.SetTexture(InternalShader.PropertyID.DepthPeelingClip2, (Texture)data.Clip2);
                    propertyBlock.SetTexture(InternalShader.PropertyID.DepthPeelingClip3, (Texture)data.Clip3);
                    propertyBlock.SetInt(InternalShader.PropertyID.PeelingLayerIndex, data.LayerIndex);
                    context.cmd.DrawProcedural(Matrix4x4.identity, data.Material, 1, MeshTopology.Triangles, 3, 1, propertyBlock);
                });
            }

            using (var builder = renderGraph.AddRasterRenderPass<OutlinePassData>(
                       "ArcToon Transparent Outline", out OutlinePassData passData, s_TransparentOutlineSampler))
            {
                passData.RendererList = outlineList;

                builder.UseRendererList(passData.RendererList);
                builder.UseGlobalTexture(InternalShader.PropertyID.CameraDepthTexture, AccessFlags.Read);
                builder.SetRenderAttachment(resourceData.activeColorTexture, 0, AccessFlags.Write);
                builder.SetRenderAttachmentDepth(resourceData.activeDepthTexture, AccessFlags.ReadWrite);
                builder.SetRenderFunc(static (OutlinePassData data, RasterGraphContext context) => ExecutePass(data.RendererList, context));
            }
        }

        private static RendererListHandle CreateRendererList(
            RenderGraph renderGraph, UniversalRenderingData renderingData, UniversalCameraData cameraData,
            UniversalLightData lightData, ShaderTagId shaderTagId, SortingCriteria sortingCriteria)
        {
            DrawingSettings drawingSettings = RenderingUtils.CreateDrawingSettings(
                shaderTagId, renderingData, cameraData, lightData, sortingCriteria);
            FilteringSettings filteringSettings = new FilteringSettings(RenderQueueRange.transparent);
            RendererListParams rendererListParams = new RendererListParams(
                renderingData.cullResults, drawingSettings, filteringSettings);
            return renderGraph.CreateRendererList(rendererListParams);
        }

        private static void ExecutePass(RendererListHandle rendererList, RasterGraphContext context)
        {
            context.cmd.DrawRendererList(rendererList);
        }
    }
}
