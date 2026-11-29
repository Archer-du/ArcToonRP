using System;
using ArcToon.Utils;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace ArcToon.Rendering.Universal
{
    // Publishes the directional lights consumed by the Toon shaders. The URP main light is
    // placed first so it keeps the main-light shadow and main-light-only face features.
    public sealed class DirectionalLightPass : ScriptableRenderPass
    {
        private const int k_MaxDirectionalLights = 4;

        private static readonly ProfilingSampler s_ProfilingSampler =
            new ProfilingSampler("ArcToon Directional Lights");

        private static readonly Vector4[] s_Directions = new Vector4[k_MaxDirectionalLights];
        private static readonly Vector4[] s_Colors = new Vector4[k_MaxDirectionalLights];

        private sealed class PassData
        {
            internal int Count;
            internal Vector4[] Directions;
            internal Vector4[] Colors;
        }

        public DirectionalLightPass()
        {
            renderPassEvent = RenderPassEvent.BeforeRenderingPrePasses;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            UniversalLightData lightData = frameData.Get<UniversalLightData>();
            int count = CollectDirectionalLights(lightData);

            using (var builder = renderGraph.AddUnsafePass<PassData>(
                       "ArcToon Directional Lights", out PassData passData, s_ProfilingSampler))
            {
                passData.Count = count;
                passData.Directions = s_Directions;
                passData.Colors = s_Colors;

                builder.AllowGlobalStateModification(true);

                builder.SetRenderFunc(static (PassData data, UnsafeGraphContext context) =>
                {
                    context.cmd.SetGlobalInt(InternalShader.PropertyID.DirectionalLightCount, data.Count);
                    context.cmd.SetGlobalVectorArray(InternalShader.PropertyID.DirectionalLightDirections, data.Directions);
                    context.cmd.SetGlobalVectorArray(InternalShader.PropertyID.DirectionalLightColors, data.Colors);
                });
            }
        }

        private static int CollectDirectionalLights(UniversalLightData lightData)
        {
            NativeArray<VisibleLight> visibleLights = lightData.visibleLights;
            int count = 0;
            int mainLightIndex = lightData.mainLightIndex;

            if (mainLightIndex >= 0 && mainLightIndex < visibleLights.Length)
            {
                count = TryAddDirectionalLight(visibleLights[mainLightIndex], count);
            }

            for (int i = 0; i < visibleLights.Length && count < k_MaxDirectionalLights; i++)
            {
                if (i == mainLightIndex)
                {
                    continue;
                }

                count = TryAddDirectionalLight(visibleLights[i], count);
            }

            return count;
        }

        private static int TryAddDirectionalLight(VisibleLight visibleLight, int count)
        {
            Light light = visibleLight.light;
            if (visibleLight.lightType != LightType.Directional || light == null)
            {
                return count;
            }

            Vector4 forward = visibleLight.localToWorldMatrix.GetColumn(2);
            uint layerMask = 0;
            if (light.TryGetComponent(out UniversalAdditionalLightData additionalLightData))
            {
                layerMask = (uint)additionalLightData.renderingLayers &
                    RenderingLayerMask.GetDefinedRenderingLayersCombinedMaskValue();
            }

            s_Directions[count] = new Vector4(
                -forward.x,
                -forward.y,
                -forward.z,
                BitConverter.Int32BitsToSingle(unchecked((int)layerMask)));

            Color color = visibleLight.finalColor;
            s_Colors[count] = new Vector4(color.r, color.g, color.b, 0.0f);

            return count + 1;
        }
    }
}
