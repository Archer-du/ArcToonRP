using System.Collections.Generic;
using ArcToon.Behavior;
using ArcToon.Utils;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace ArcToon.Rendering.Universal
{
    // Renders tight per-character orthographic shadow tiles into a dedicated Depth32 shadow atlas
    // for the URP main directional light and publishes the atlas and tile arrays globally.
    public sealed class PerObjectShadowPass : ScriptableRenderPass
    {
        private const int k_MaxCasters = PerObjectShadowSettings.MaxSupportedCasters;

        private static readonly ProfilingSampler s_ProfilingSampler =
            new ProfilingSampler("Per-Object Shadow Atlas");

        private readonly PerObjectShadowSettings m_Settings;
        private readonly List<PerObjectShadowCaster> m_VisibleCasters = new List<PerObjectShadowCaster>(k_MaxCasters);
        private readonly TileRenderInfo[] m_PreparedTiles = new TileRenderInfo[k_MaxCasters];

        private struct TileRenderInfo
        {
            public PerObjectShadowCaster Caster;
            public Matrix4x4 ViewMatrix;
            public Matrix4x4 ProjectionMatrix;
            public Rect Viewport;
            public Vector4 ShadowBias;
        }

        private sealed class RenderAtlasPassData
        {
            internal int TileCount;
            internal readonly TileRenderInfo[] Tiles = new TileRenderInfo[k_MaxCasters];
            internal readonly Matrix4x4[] ShadowMatrices = new Matrix4x4[k_MaxCasters];
            internal readonly Vector4[] TileBoundsAndIds = new Vector4[k_MaxCasters];
            internal Vector4 AtlasSize;
            internal Vector4 LightDirection;
            internal Vector4 LightPosition;
            internal Matrix4x4 CameraViewMatrix;
            internal Matrix4x4 CameraProjectionMatrix;
        }

        private sealed class EmptyPassData
        {
            internal TextureHandle DefaultShadowTexture;
        }

        public PerObjectShadowPass(PerObjectShadowSettings settings)
        {
            m_Settings = settings;
            renderPassEvent = RenderPassEvent.AfterRenderingShadows;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            if (m_Settings == null || !m_Settings.enabled || PerObjectShadowCasterManager.RegisteredCount == 0)
            {
                RecordEmptyPass(renderGraph);
                return;
            }

            UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();
            UniversalLightData lightData = frameData.Get<UniversalLightData>();
            UniversalShadowData shadowData = frameData.Get<UniversalShadowData>();

            int mainLightIndex = lightData.mainLightIndex;
            if (!shadowData.supportsMainLightShadows || mainLightIndex < 0 || mainLightIndex >= lightData.visibleLights.Length)
            {
                RecordEmptyPass(renderGraph);
                return;
            }

            VisibleLight mainVisibleLight = lightData.visibleLights[mainLightIndex];
            Light mainLight = mainVisibleLight.light;
            if (mainLight == null || mainLight.shadows == LightShadows.None || mainVisibleLight.lightType != LightType.Directional)
            {
                RecordEmptyPass(renderGraph);
                return;
            }

            int maxCasters = Mathf.Clamp(m_Settings.maxCasters, 1, k_MaxCasters);
            uint characterLayerMask = m_Settings.ResolveCharacterLayerMask();
            PerObjectShadowCasterManager.CollectVisibleCastersForCamera(
                cameraData.camera, m_Settings.maxDistance, maxCasters,
                m_Settings.autoAssignCharacterLayer, characterLayerMask, m_VisibleCasters);

            if (m_VisibleCasters.Count == 0)
            {
                RecordEmptyPass(renderGraph);
                return;
            }

            int atlasSize = (int)m_Settings.atlasResolution;
            float invAtlasSize = 1f / atlasSize;
            float halfTexel = 0.5f * invAtlasSize;

            PerObjectShadowBounds.CacheCameraFrustumCorners(cameraData.camera);
            Matrix4x4 lightLocalToWorld = mainVisibleLight.localToWorldMatrix;

            int preparedTileCount = 0;
            for (int i = 0; i < m_VisibleCasters.Count && preparedTileCount < k_MaxCasters; i++)
            {
                PerObjectShadowCaster caster = m_VisibleCasters[i];
                Bounds bounds = caster.WorldBounds;
                if (!PerObjectShadowBounds.Compute(
                        in bounds, in lightLocalToWorld,
                        out Matrix4x4 viewMatrix, out Matrix4x4 projMatrix, out _))
                {
                    continue;
                }

                m_PreparedTiles[preparedTileCount++] = new TileRenderInfo
                {
                    Caster = caster,
                    ViewMatrix = viewMatrix,
                    ProjectionMatrix = projMatrix,
                };
            }

            if (preparedTileCount == 0)
            {
                RecordEmptyPass(renderGraph);
                return;
            }

            TextureDesc atlasDesc = new TextureDesc(atlasSize, atlasSize)
            {
                name = "_PerObjectShadowAtlas",
                format = GraphicsFormatUtility.GetDepthStencilFormat(32, 0),
                isShadowMap = true,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                clearBuffer = true,
            };
            TextureHandle atlasHandle = renderGraph.CreateTexture(atlasDesc);

            using (var builder = renderGraph.AddRasterRenderPass<RenderAtlasPassData>(
                       "Per-Object Shadow Atlas", out RenderAtlasPassData passData, s_ProfilingSampler))
            {
                passData.TileCount = preparedTileCount;

                int splitCount = preparedTileCount <= 1 ? 1 : (preparedTileCount <= 4 ? 2 : 4);
                int tileSize = atlasSize / splitCount;
                float tileScale = 1f / splitCount;

                for (int tileIndex = 0; tileIndex < preparedTileCount; tileIndex++)
                {
                    TileRenderInfo tile = m_PreparedTiles[tileIndex];
                    int offsetX = tileIndex % splitCount;
                    int offsetY = tileIndex / splitCount;
                    Vector2 tileOffset = new Vector2(offsetX, offsetY);

                    tile.Viewport = new Rect(offsetX * tileSize, offsetY * tileSize, tileSize, tileSize);

                    Vector4 bias = ShadowUtils.GetShadowBias(
                        ref mainVisibleLight, mainLightIndex, shadowData,
                        tile.ProjectionMatrix, tileSize);
                    bias.x *= m_Settings.depthBiasScale;
                    bias.y *= m_Settings.normalBiasScale;
                    tile.ShadowBias = bias;

                    passData.Tiles[tileIndex] = tile;

                    passData.ShadowMatrices[tileIndex] = PerObjectShadowBounds.ConvertToAtlasMatrix(
                        tile.ProjectionMatrix, tile.ViewMatrix, tileOffset, tileScale);

                    // xyz: clamped tile bounds (minU, minV, span); w: caster ID.
                    passData.TileBoundsAndIds[tileIndex] = new Vector4(
                        offsetX * tileScale + halfTexel,
                        offsetY * tileScale + halfTexel,
                        tileScale - invAtlasSize,
                        tile.Caster.CasterID);
                }

                passData.AtlasSize = new Vector4(invAtlasSize, invAtlasSize, atlasSize, atlasSize);
                Vector3 lightDir = -lightLocalToWorld.GetColumn(2);
                Vector3 lightPos = lightLocalToWorld.GetColumn(3);
                passData.LightDirection = new Vector4(lightDir.x, lightDir.y, lightDir.z, 0f);
                passData.LightPosition = new Vector4(lightPos.x, lightPos.y, lightPos.z, 1f);
                passData.CameraViewMatrix = cameraData.GetViewMatrix();
                passData.CameraProjectionMatrix = cameraData.GetProjectionMatrix();

                builder.SetRenderAttachmentDepth(atlasHandle, AccessFlags.Write);
                builder.AllowGlobalStateModification(true);
                builder.SetGlobalTextureAfterPass(atlasHandle, InternalShader.PropertyID.PerObjectShadowAtlas);

                builder.SetRenderFunc(static (RenderAtlasPassData data, RasterGraphContext context) =>
                {
                    RasterCommandBuffer cmd = context.cmd;
                    cmd.SetGlobalVector(InternalShader.PropertyID.LightDirection, data.LightDirection);
                    cmd.SetGlobalVector(InternalShader.PropertyID.LightPosition, data.LightPosition);
                    cmd.SetGlobalDepthBias(1.0f, 2.5f);

                    for (int tileIndex = 0; tileIndex < data.TileCount; tileIndex++)
                    {
                        ref TileRenderInfo tile = ref data.Tiles[tileIndex];
                        cmd.SetGlobalVector(InternalShader.PropertyID.ShadowBias, tile.ShadowBias);
                        cmd.SetViewport(tile.Viewport);
                        cmd.SetViewProjectionMatrices(tile.ViewMatrix, tile.ProjectionMatrix);

                        List<PerObjectShadowCaster.CasterRendererEntry> renderers = tile.Caster.ShadowRenderers;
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

                    cmd.DisableScissorRect();
                    cmd.SetGlobalDepthBias(0.0f, 0.0f);
                    cmd.SetViewProjectionMatrices(data.CameraViewMatrix, data.CameraProjectionMatrix);

                    cmd.SetGlobalInt(InternalShader.PropertyID.PerObjectShadowCasterCount, data.TileCount);
                    cmd.SetGlobalVector(InternalShader.PropertyID.PerObjectAtlasSize, data.AtlasSize);
                    cmd.SetGlobalMatrixArray(InternalShader.PropertyID.PerObjectShadowMatrices, data.ShadowMatrices);
                    cmd.SetGlobalVectorArray(InternalShader.PropertyID.PerObjectShadowTileBounds, data.TileBoundsAndIds);
                });
            }
        }

        private static void RecordEmptyPass(RenderGraph renderGraph)
        {
            TextureHandle defaultShadow = renderGraph.defaultResources.defaultShadowTexture;
            using (var builder = renderGraph.AddUnsafePass<EmptyPassData>(
                       "Per-Object Shadow Empty", out EmptyPassData passData, s_ProfilingSampler))
            {
                passData.DefaultShadowTexture = defaultShadow;
                builder.UseTexture(passData.DefaultShadowTexture, AccessFlags.Read);
                builder.AllowGlobalStateModification(true);
                builder.SetGlobalTextureAfterPass(passData.DefaultShadowTexture, InternalShader.PropertyID.PerObjectShadowAtlas);
                builder.SetRenderFunc(static (EmptyPassData _, UnsafeGraphContext context) =>
                {
                    context.cmd.SetGlobalInt(InternalShader.PropertyID.PerObjectShadowCasterCount, 0);
                });
            }
        }
    }
}
