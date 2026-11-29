using System.Collections.Generic;
using ArcToon.Behavior;
using ArcToon.Utils;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace ArcToon.Rendering.Universal
{
    // Preserves the scene-only main light shadow map after URP's MainLightShadowCasterPass, then
    // appends registered PerObjectShadowCaster renderers back into mainShadowsTexture without
    // clearing depth so standard scene receivers still observe unified CSM character shadows.
    public sealed class MainLightShadowSplitPass : ScriptableRenderPass
    {
        private const int k_MaxCascades = 4;

        private static readonly ProfilingSampler s_CopySampler =
            new ProfilingSampler("Copy Scene-Only MainLight Shadow");
        private static readonly ProfilingSampler s_AppendSampler =
            new ProfilingSampler("Append Character Casters to MainLight Shadow");

        private readonly PerObjectShadowSettings m_Settings;
        private readonly List<PerObjectShadowCaster> m_AllCasters = new List<PerObjectShadowCaster>(32);
        private readonly CascadeSliceInfo[] m_PreparedSlices = new CascadeSliceInfo[k_MaxCascades];

        private struct CascadeSliceInfo
        {
            public Matrix4x4 ViewMatrix;
            public Matrix4x4 ProjectionMatrix;
            public Rect Viewport;
            public Vector4 ShadowBias;
        }

        private sealed class CopyPassData
        {
            internal TextureHandle Source;
            internal TextureHandle Destination;
        }

        private sealed class BindFallbackPassData
        {
            internal TextureHandle ShadowTexture;
        }

        private sealed class AppendPassData
        {
            internal int CascadeCount;
            internal readonly CascadeSliceInfo[] Slices = new CascadeSliceInfo[k_MaxCascades];
            internal Vector4 LightDirection;
            internal Vector4 LightPosition;
            internal Matrix4x4 CameraViewMatrix;
            internal Matrix4x4 CameraProjectionMatrix;
            internal readonly List<PerObjectShadowCaster> Casters = new List<PerObjectShadowCaster>(32);
        }

        public MainLightShadowSplitPass(PerObjectShadowSettings settings)
        {
            m_Settings = settings;
            renderPassEvent = RenderPassEvent.AfterRenderingShadows;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            UniversalResourceData resourceData = frameData.Get<UniversalResourceData>();
            TextureHandle mainShadowsTexture = resourceData.mainShadowsTexture;

            if (!mainShadowsTexture.IsValid())
            {
                RecordBindGlobalFallback(renderGraph, renderGraph.defaultResources.defaultShadowTexture);
                return;
            }

            if (m_Settings == null || !m_Settings.enabled || PerObjectShadowCasterManager.RegisteredCount == 0)
            {
                RecordBindGlobalFallback(renderGraph, mainShadowsTexture);
                return;
            }

            UniversalRenderingData renderingData = frameData.Get<UniversalRenderingData>();
            UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();
            UniversalLightData lightData = frameData.Get<UniversalLightData>();
            UniversalShadowData shadowData = frameData.Get<UniversalShadowData>();

            int mainLightIndex = lightData.mainLightIndex;
            if (!shadowData.supportsMainLightShadows || mainLightIndex < 0 || mainLightIndex >= lightData.visibleLights.Length)
            {
                RecordBindGlobalFallback(renderGraph, mainShadowsTexture);
                return;
            }

            VisibleLight mainVisibleLight = lightData.visibleLights[mainLightIndex];
            Light mainLight = mainVisibleLight.light;
            if (mainLight == null || mainLight.shadows == LightShadows.None || mainVisibleLight.lightType != LightType.Directional)
            {
                RecordBindGlobalFallback(renderGraph, mainShadowsTexture);
                return;
            }

            RenderTargetInfo rtInfo = renderGraph.GetRenderTargetInfo(mainShadowsTexture);
            if (rtInfo.width <= 1 || rtInfo.height <= 1)
            {
                RecordBindGlobalFallback(renderGraph, mainShadowsTexture);
                return;
            }

            uint characterLayerMask = m_Settings.ResolveCharacterLayerMask();
            bool mainLightExcludesCharacter = IsMainLightExcludingCharacterLayer(mainLight, characterLayerMask);
            if (!mainLightExcludesCharacter)
            {
                // Main light already rendered characters into mainShadowsTexture; avoid duplicating draws.
                RecordBindGlobalFallback(renderGraph, mainShadowsTexture);
                return;
            }

            PerObjectShadowCasterManager.CollectAllValidCasters(
                m_Settings.autoAssignCharacterLayer, characterLayerMask, m_AllCasters);

            if (m_AllCasters.Count == 0)
            {
                RecordBindGlobalFallback(renderGraph, mainShadowsTexture);
                return;
            }

            int cascadeCount = Mathf.Clamp(shadowData.mainLightShadowCascadesCount, 1, k_MaxCascades);
            int tileResolution = ShadowUtils.GetMaxTileResolutionInAtlas(rtInfo.width, rtInfo.height, cascadeCount);
            if (tileResolution <= 0)
            {
                RecordBindGlobalFallback(renderGraph, mainShadowsTexture);
                return;
            }

            // Step 1: Copy scene-only main light shadow map into a dedicated global texture.
            TextureDesc sceneOnlyDesc = renderGraph.GetTextureDesc(mainShadowsTexture);
            sceneOnlyDesc.name = "_SceneOnlyMainLightShadowmap";
            sceneOnlyDesc.clearBuffer = false;
            TextureHandle sceneOnlyShadowmap = renderGraph.CreateTexture(sceneOnlyDesc);

            using (var builder = renderGraph.AddUnsafePass<CopyPassData>(
                       "Copy Scene-Only MainLight Shadow", out CopyPassData passData, s_CopySampler))
            {
                passData.Source = mainShadowsTexture;
                passData.Destination = sceneOnlyShadowmap;

                builder.UseTexture(passData.Source, AccessFlags.Read);
                builder.UseTexture(passData.Destination, AccessFlags.Write);
                builder.SetGlobalTextureAfterPass(passData.Destination, InternalShader.PropertyID.SceneOnlyMainLightShadowmap);

                builder.SetRenderFunc(static (CopyPassData data, UnsafeGraphContext context) =>
                {
                    context.cmd.CopyTexture(data.Source, data.Destination);
                });
            }

            int preparedCascadeCount = 0;
            CullingResults cullResults = renderingData.cullResults;
            float shadowNearPlane = mainLight.shadowNearPlane;
            for (int cascadeIndex = 0; cascadeIndex < cascadeCount; cascadeIndex++)
            {
                if (!ShadowUtils.ExtractDirectionalLightMatrix(
                        ref cullResults, shadowData, mainLightIndex, cascadeIndex,
                        rtInfo.width, rtInfo.height, tileResolution, shadowNearPlane,
                        out _, out ShadowSliceData sliceData))
                {
                    continue;
                }

                Vector4 shadowBias = ShadowUtils.GetShadowBias(
                    ref mainVisibleLight, mainLightIndex, shadowData,
                    sliceData.projectionMatrix, sliceData.resolution);

                m_PreparedSlices[preparedCascadeCount++] = new CascadeSliceInfo
                {
                    ViewMatrix = sliceData.viewMatrix,
                    ProjectionMatrix = sliceData.projectionMatrix,
                    Viewport = new Rect(sliceData.offsetX, sliceData.offsetY, sliceData.resolution, sliceData.resolution),
                    ShadowBias = shadowBias,
                };
            }

            if (preparedCascadeCount == 0)
            {
                return;
            }

            // Step 2: Append character casters back into mainShadowsTexture without clearing depth.
            using (var builder = renderGraph.AddRasterRenderPass<AppendPassData>(
                       "Append Character Casters to MainLight Shadow", out AppendPassData passData, s_AppendSampler))
            {
                passData.CascadeCount = preparedCascadeCount;
                for (int i = 0; i < preparedCascadeCount; i++)
                {
                    passData.Slices[i] = m_PreparedSlices[i];
                }

                passData.Casters.Clear();
                for (int i = 0; i < m_AllCasters.Count; i++)
                {
                    passData.Casters.Add(m_AllCasters[i]);
                }

                Vector3 lightDir = -mainVisibleLight.localToWorldMatrix.GetColumn(2);
                Vector3 lightPos = mainVisibleLight.localToWorldMatrix.GetColumn(3);
                passData.LightDirection = new Vector4(lightDir.x, lightDir.y, lightDir.z, 0f);
                passData.LightPosition = new Vector4(lightPos.x, lightPos.y, lightPos.z, 1f);
                passData.CameraViewMatrix = cameraData.GetViewMatrix();
                passData.CameraProjectionMatrix = cameraData.GetProjectionMatrix();

                builder.SetRenderAttachmentDepth(mainShadowsTexture, AccessFlags.ReadWrite);
                builder.AllowGlobalStateModification(true);
                builder.SetGlobalTextureAfterPass(mainShadowsTexture, InternalShader.PropertyID.MainLightShadowmapTexture);

                builder.SetRenderFunc(static (AppendPassData data, RasterGraphContext context) =>
                {
                    RasterCommandBuffer cmd = context.cmd;
                    cmd.SetGlobalVector(InternalShader.PropertyID.LightDirection, data.LightDirection);
                    cmd.SetGlobalVector(InternalShader.PropertyID.LightPosition, data.LightPosition);
                    cmd.SetGlobalDepthBias(1.0f, 2.5f);

                    for (int sliceIdx = 0; sliceIdx < data.CascadeCount; sliceIdx++)
                    {
                        ref CascadeSliceInfo slice = ref data.Slices[sliceIdx];
                        cmd.SetGlobalVector(InternalShader.PropertyID.ShadowBias, slice.ShadowBias);
                        cmd.SetViewport(slice.Viewport);
                        cmd.SetViewProjectionMatrices(slice.ViewMatrix, slice.ProjectionMatrix);

                        for (int casterIdx = 0; casterIdx < data.Casters.Count; casterIdx++)
                        {
                            List<PerObjectShadowCaster.CasterRendererEntry> renderers = data.Casters[casterIdx].ShadowRenderers;
                            for (int r = 0; r < renderers.Count; r++)
                            {
                                PerObjectShadowCaster.CasterRendererEntry entry = renderers[r];
                                if (entry.Renderer == null)
                                {
                                    continue;
                                }

                                List<PerObjectShadowCaster.DrawCallEntry> drawCalls = entry.DrawCalls;
                                for (int d = 0; d < drawCalls.Count; d++)
                                {
                                    PerObjectShadowCaster.DrawCallEntry dc = drawCalls[d];
                                    cmd.DrawRenderer(entry.Renderer, dc.Material, dc.SubMeshIndex, dc.PassIndex);
                                }
                            }
                        }
                    }

                    cmd.DisableScissorRect();
                    cmd.SetGlobalDepthBias(0.0f, 0.0f);
                    cmd.SetViewProjectionMatrices(data.CameraViewMatrix, data.CameraProjectionMatrix);
                });
            }
        }

        private static bool IsMainLightExcludingCharacterLayer(Light mainLight, uint characterLayerMask)
        {
            if (characterLayerMask == 0u || !UniversalRenderPipeline.asset.useRenderingLayers)
            {
                return false;
            }

            if (!mainLight.TryGetComponent(out UniversalAdditionalLightData additionalLightData))
            {
                return false;
            }

            return additionalLightData.customShadowLayers &&
                   ((uint)additionalLightData.shadowRenderingLayers & characterLayerMask) == 0u;
        }

        private static void RecordBindGlobalFallback(RenderGraph renderGraph, TextureHandle shadowTexture)
        {
            using (var builder = renderGraph.AddUnsafePass<BindFallbackPassData>(
                       "Bind Scene-Only MainLight Shadow Fallback", out BindFallbackPassData passData, s_CopySampler))
            {
                passData.ShadowTexture = shadowTexture;
                builder.UseTexture(passData.ShadowTexture, AccessFlags.Read);
                builder.SetGlobalTextureAfterPass(passData.ShadowTexture, InternalShader.PropertyID.SceneOnlyMainLightShadowmap);
                builder.SetRenderFunc(static (BindFallbackPassData _, UnsafeGraphContext _) => { });
            }
        }
    }
}
