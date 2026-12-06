using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace ArcToon.Utils
{
    // Central registry for shader property IDs and pass tags. Names are derived from the field name.
    public static class InternalShader
    {
        private static ShaderTagId ShaderTagId([CallerMemberName] string name = null)
        {
            return new ShaderTagId(name);
        }

        private static int ShaderPropertyID([CallerMemberName] string name = null)
        {
            return Shader.PropertyToID("_" + name);
        }

        public static class PropertyID
        {
            public static readonly int CameraDepthTexture = ShaderPropertyID();
            public static readonly int FringeShadowDepthTexture = ShaderPropertyID();
            public static readonly int DirectionalLightCount = ShaderPropertyID();
            public static readonly int DirectionalLightDirections = ShaderPropertyID();
            public static readonly int DirectionalLightColors = ShaderPropertyID();
            public static readonly int MainLightShadowmapTexture = ShaderPropertyID();
            public static readonly int SceneOnlyMainLightShadowmap = ShaderPropertyID();
            public static readonly int PerObjectShadowAtlas = ShaderPropertyID();
            public static readonly int PerObjectAtlasSize = ShaderPropertyID();
            public static readonly int PerObjectShadowCasterCount = ShaderPropertyID();
            public static readonly int PerObjectShadowMatrices = ShaderPropertyID();
            public static readonly int PerObjectShadowTileBounds = ShaderPropertyID();
            public static readonly int PerObjectShadowCasterID = ShaderPropertyID();
            public static readonly int ShadowBias = ShaderPropertyID();
            public static readonly int LightDirection = ShaderPropertyID();
            public static readonly int LightPosition = ShaderPropertyID();
            public static readonly int AccumulateRGBA = ShaderPropertyID();
            public static readonly int AccumulateComplexity = ShaderPropertyID();
            public static readonly int BackGroundColor = ShaderPropertyID();
            public static readonly int OpaqueColorBuffer = ShaderPropertyID();
            public static readonly int DepthPeelingClip0 = ShaderPropertyID();
            public static readonly int DepthPeelingClip1 = ShaderPropertyID();
            public static readonly int DepthPeelingClip2 = ShaderPropertyID();
            public static readonly int DepthPeelingClip3 = ShaderPropertyID();
            public static readonly int PeelingLayerIndex = ShaderPropertyID();
            public static readonly int OpaqueDepthBuffer = ShaderPropertyID();
            public static readonly int DualDepthBufferRef = ShaderPropertyID();
            public static readonly int HeadCenterWS = ShaderPropertyID();
            public static readonly int HeadRightWS = ShaderPropertyID();
            public static readonly int HeadUpWS = ShaderPropertyID();
            public static readonly int HeadForwardWS = ShaderPropertyID();
            public static readonly int DebugViewMode = ShaderPropertyID();
        }

        public static class TagId
        {
            public static readonly ShaderTagId LightMode = ShaderTagId();
            public static readonly ShaderTagId ForwardCore = ShaderTagId();
            public static readonly ShaderTagId ForwardUnlit = ShaderTagId();

            public const int ForwardAdditivePassCount = 8;
            public static readonly ShaderTagId[] ForwardAdditivePasses = CreateForwardAdditivePasses();

            public static readonly ShaderTagId ShadowCaster = ShaderTagId();
            public static readonly ShaderTagId GeometryOutline = ShaderTagId();
            public static readonly ShaderTagId DepthOnly = ShaderTagId();
            public static readonly ShaderTagId FringeShadowDepth = ShaderTagId();
            public static readonly ShaderTagId ForwardTransparentBackFace = ShaderTagId();
            public static readonly ShaderTagId ForwardTransparentFrontFace = ShaderTagId();
            public static readonly ShaderTagId ForwardTransparentWeightedAverage = ShaderTagId();
            public static readonly ShaderTagId ForwardTransparentDepthPeeling = ShaderTagId();
            public static readonly ShaderTagId DebugView = ShaderTagId();

            private static ShaderTagId[] CreateForwardAdditivePasses()
            {
                var tags = new ShaderTagId[ForwardAdditivePassCount];
                for (int i = 0; i < ForwardAdditivePassCount; i++)
                {
                    tags[i] = new ShaderTagId("ForwardCoreAdditive" + (i + 1));
                }
                return tags;
            }
        }
    }
}
