Shader "ArcToon/ToonFace"
{
    Properties
    {
        // ------------------------ general
        [Group(General)]
        [Section(Base)]
        [TextureWithColor]
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Color", Color) = (0.5, 0.5, 0.5, 1.0)

        [Section(Normal)]
        [TextureWithScale]
        [TextureKeyword(_NORMAL_MAP)]
        [NoScaleOffset] _NormalMap ("Normal Map", 2D) = "bump" {}
        _NormalScale ("Normal Scale", Range(0, 1)) = 1

        [Section(SpecularMask)]
        [TextureWithUV(2)]
        [TextureKeyword(_SPEC_MASK)]
        [NoScaleOffset] _SpecularMask ("Specular Mask", 2D) = "white" {}
        _SpecularMaskUV ("Parallax Specular Map UV", Integer) = 1
        [Indent]
        [Label(Channel)]
        [TextureChannel(true)]
        [EditCondition(_SpecularMask)]
        [EditConditionHides]
        _SpecularMaskChannel ("Specular Mask Channel", Integer) = 0
        [ToggleGroup(Parallax, _SPEC_PARALLAX)]
        [Label(Sensitivity)]
        [EditCondition(_SpecularMask)]
        [EditConditionHides]
        _ParallaxSensitivity ("Parallax Sensitivity", Range(0, 1)) = 0.1
        [Label(Offset)]
        [EditCondition(_SpecularMask)]
        [EditConditionHides]
        _ParallaxOffset ("Parallax Offset", Range(0, 1)) = 0

        [Section(AlphaClipping)]
        [ToggleGroup(Alpha Clipping, _CLIPPING)]
        [Label(Cutoff)]
        _Cutoff ("Alpha Cutoff", Range(0.0, 1.0)) = 0.5

        [Group(Shadow)]
        [Section(Shadows)]
        [ShadowControl]
        _Shadows ("Shadow Caster Option", Float) = 0
        [EnumKeyword(_, _RECEIVE_SHADOWS, _RECEIVE_SHADOWS, _RECEIVE_SHADOWS)]
        [Enum(Off, 0, All, 1, Scene Only, 2, Self Only, 3)] _ReceiveShadows ("Receive Shadows", Float) = 1
        [Toggle(_RECEIVE_FRINGE_SHADOWS)] _ReceiveFringeShadows ("Receive Fringe Shadows", Float) = 0

        // ------------------------ PBR
        [Group(PBR)]
        [Section(PBR)]
        [TextureSingleLine]
        [TextureKeyword(_METALLIC_MAP)]
        [NoScaleOffset] _MetallicMap ("Metallic Map", 2D) = "white" {}
        [Indent]
        [Label(Channel)]
        [TextureChannel(false)]
        [EditCondition(_MetallicMap)]
        [EditConditionHides]
        _MetallicMapChannel ("Metallic Channel", Integer) = 1
        [Indent]
        _Metallic ("Metallic", Range(0, 1)) = 0.8
        [TextureSingleLine]
        [TextureKeyword(_ROUGHNESS_MAP)]
        [NoScaleOffset] _RoughnessMap ("Roughness Map", 2D) = "white" {}
        [Indent]
        [Label(Channel)]
        [TextureChannel(false)]
        [EditCondition(_RoughnessMap)]
        [EditConditionHides]
        _RoughnessMapChannel ("Roughness Channel", Integer) = 0
        [Indent]
        [Label(Source)]
        [Enum(Roughness, 0, Smoothness, 1)] _RoughnessSource ("Roughness Source", Integer) = 0
        [Indent]
        [RoughnessValue(_RoughnessSource)]
        _Roughness ("Roughness", Range(0, 1)) = 1
        [TextureSingleLine]
        [TextureKeyword(_OCCLUSION_MAP)]
        [NoScaleOffset] _OcclusionMap ("Occlusion Map", 2D) = "white" {}
        [Indent]
        [Label(Channel)]
        [TextureChannel(false)]
        [EditCondition(_OcclusionMap)]
        [EditConditionHides]
        _OcclusionMapChannel ("Occlusion Channel", Integer) = 2
        [Indent]
        _Occlusion ("Occlusion", Range(0, 1)) = 1
        _Fresnel ("Fresnel", Range(0, 1)) = 1

        [Section(Emission)]
        [TextureWithHDRColor]
        [NoScaleOffset] _EmissionMap ("Emission Map", 2D) = "white" {}
        [HDR] _EmissionColor ("Emission Color", Color) = (0.0, 0.0, 0.0, 0.0)

        // ------------------------ Toon
        [Group(Toon)]
        [Section(DiffuseAttenuation)]
        [EnumKeyword(_, _ATTEN_LINEAR_PARTITION)]
        [Enum(RampSigmoid, 0, LinearPartition, 1)] _AttenuationModel ("Attenuation Model", Integer) = 0
        [Indent]
        [TextureSingleLine]
        [TextureKeyword(_RAMP_SET)]
        [EditCondition(_AttenuationModel EQ 0)]
        [EditConditionHides]
        [NoScaleOffset] _RampSet ("Ramp Set", 2D) = "white" {}
        [Indent]
        [Label(Sigmoid Attenuation Offset)]
        [EditCondition(_AttenuationModel EQ 0)]
        [EditConditionHides]
        _DirectLightAttenOffset ("Direct Attenuation Offset", Range(0, 1)) = 0.5
        [Indent]
        [Label(Sigmoid Attenuation Smooth)]
        [EditCondition(_AttenuationModel EQ 0)]
        [EditConditionHides]
        _DirectLightAttenSmoothNew ("Direct Attenuation Smooth New", Range(0, 1)) = 0.5
        [Indent]
        [Label(Sigmoid Specular Offset)]
        [EditCondition(_AttenuationModel EQ 0)]
        [EditConditionHides]
        _DirectLightSpecOffset ("Direct Specular Offset", Range(0, 1)) = 0.5
        [Indent]
        [Label(Sigmoid Specular Smooth)]
        [EditCondition(_AttenuationModel EQ 0)]
        [EditConditionHides]
        _DirectLightSpecSmooth ("Direct Specular Smooth", Range(0, 1)) = 0.5
        [Indent]
        [EditCondition(_AttenuationModel EQ 1)]
        [EditConditionHides]
        _DiffuseOffset ("Diffuse Offset", Range(-1, 1)) = 0
        [Indent]
        [EditCondition(_AttenuationModel EQ 1)]
        [EditConditionHides]
        _AlbedoSmoothness ("Albedo Smoothness", Range(0, 1)) = 0.5
        [Indent]
        [EditCondition(_AttenuationModel EQ 1)]
        [EditConditionHides]
        _ShadowFadeTint ("Shadow Fade Tint", Color) = (1, 1, 1, 1)
        [Indent]
        [EditCondition(_AttenuationModel EQ 1)]
        [EditConditionHides]
        _ShadowTint ("Shadow Tint", Color) = (1, 1, 1, 1)
        [Indent]
        [EditCondition(_AttenuationModel EQ 1)]
        [EditConditionHides]
        _ShallowFadeTint ("Shallow Fade Tint", Color) = (1, 1, 1, 1)
        [Indent]
        [EditCondition(_AttenuationModel EQ 1)]
        [EditConditionHides]
        _ShallowTint ("Shallow Tint", Color) = (1, 1, 1, 1)
        [Indent]
        [EditCondition(_AttenuationModel EQ 1)]
        [EditConditionHides]
        _SSSTint ("SSS Tint", Color) = (1, 1, 1, 1)
        [Indent]
        [EditCondition(_AttenuationModel EQ 1)]
        [EditConditionHides]
        _FrontTint ("Front Tint", Color) = (1, 1, 1, 1)
        [Indent]
        [Label(Shadow Color)]
        [RegionProperty(true)]
        [EditCondition(_AttenuationModel EQ 1)]
        [EditConditionHides]
        _ShadowColor0 ("Shadow Color 0", Color) = (0.5, 0.5, 0.55, 1)
        _ShadowColor1 ("Shadow Color 1", Color) = (0.5, 0.5, 0.55, 1)
        _ShadowColor2 ("Shadow Color 2", Color) = (0.5, 0.5, 0.55, 1)
        _ShadowColor3 ("Shadow Color 3", Color) = (0.5, 0.5, 0.55, 1)
        _ShadowColor4 ("Shadow Color 4", Color) = (0.5, 0.5, 0.55, 1)
        _ShadowColor5 ("Shadow Color 5", Color) = (0.5, 0.5, 0.55, 1)
        _ShadowColor6 ("Shadow Color 6", Color) = (0.5, 0.5, 0.55, 1)
        _ShadowColor7 ("Shadow Color 7", Color) = (0.5, 0.5, 0.55, 1)
        [Indent]
        [Label(Shallow Color)]
        [RegionProperty(true)]
        [EditCondition(_AttenuationModel EQ 1)]
        [EditConditionHides]
        _ShallowColor0 ("Shallow Color 0", Color) = (0.9, 0.9, 0.9, 1)
        _ShallowColor1 ("Shallow Color 1", Color) = (0.9, 0.9, 0.9, 1)
        _ShallowColor2 ("Shallow Color 2", Color) = (0.9, 0.9, 0.9, 1)
        _ShallowColor3 ("Shallow Color 3", Color) = (0.9, 0.9, 0.9, 1)
        _ShallowColor4 ("Shallow Color 4", Color) = (0.9, 0.9, 0.9, 1)
        _ShallowColor5 ("Shallow Color 5", Color) = (0.9, 0.9, 0.9, 1)
        _ShallowColor6 ("Shallow Color 6", Color) = (0.9, 0.9, 0.9, 1)
        _ShallowColor7 ("Shallow Color 7", Color) = (0.9, 0.9, 0.9, 1)

        [Section(GeometryOutline)]
        [ToggleGroupPass(Geometry Outline, GeometryOutline)]
        [Label(Color)]
        [RegionProperty]
        _OutlineColor0 ("Outline Color 0", Color) = (0.1, 0.1, 0.1, 1.0)
        _OutlineColor1 ("Outline Color 1", Color) = (0.1, 0.1, 0.1, 1.0)
        _OutlineColor2 ("Outline Color 2", Color) = (0.1, 0.1, 0.1, 1.0)
        _OutlineColor3 ("Outline Color 3", Color) = (0.1, 0.1, 0.1, 1.0)
        _OutlineColor4 ("Outline Color 4", Color) = (0.1, 0.1, 0.1, 1.0)
        _OutlineColor5 ("Outline Color 5", Color) = (0.1, 0.1, 0.1, 1.0)
        _OutlineColor6 ("Outline Color 6", Color) = (0.1, 0.1, 0.1, 1.0)
        _OutlineColor7 ("Outline Color 7", Color) = (0.1, 0.1, 0.1, 1.0)
        [Label(Scale)]
        _OutlineScale ("Outline Scale", Range(0, 1)) = 0.1
        [EnumKeyword(_, _SN_SRC_COLOR, _SN_SRC_UV1)]
        [Enum(None, 0, VertexColor, 1, UV1, 2)] _SmoothNormalSource ("Smooth Normal Source", Integer) = 1
        [EnumKeyword(_SN_DECODE_RGAG, _SN_DECODE_OCT)]
        [EditCondition(_SmoothNormalSource NEQ 0)]
        [EditConditionHides]
        [Enum(RGAG, 0, OCT, 1)] _SmoothNormalDecoder ("Smooth Normal Decoder", Integer) = 1
        [EnumKeyword(_, _WIDTH_VERTEX_COLOR)]
        [Enum(None, 0, VertexColor, 1)] _WidthControlMode ("Width Control Mode", Integer) = 1
        [Label(Width Control Channel)]
        [TextureChannel(false)]
        [EditCondition(_WidthControlMode EQ 1)]
        [EditConditionHides]
        _WidthMaskChannel ("Width Mask Channel", Integer) = 3

        [Section(Highlight)]
        [ToggleGroup(Override Highlights, _OVERRIDE_HIGHLIGHT)]
        [Label(Type)]
        [EnumKeyword(_, _TANGENT_SHIFT_MAP)]
        [Enum(BlinnPhong, 0, KajiyaKay, 1)] _HighlightType ("Override Highlight Type", Integer) = 0
        [Label(Glossiness)]
        _SpecGloss ("Spec Gloss", Range(0, 1)) = 0.2
        [Label(Strength)]
        _SpecScale ("Spec Scale", Range(0, 1)) = 0.6
        [TextureWithUV(2)]
        [EditCondition(_HighlightType EQ 1)]
        [EditConditionHides]
        [NoScaleOffset] _TangentShiftMap ("Tangent Shift Map", 2D) = "white" {}
        _TangentShiftMapUV ("Tangent Shift Map UV", Integer) = 1
        [Label(Shift Offset)]
        [EditCondition(_HighlightType EQ 1)]
        [EditConditionHides]
        _TangentShiftOffset ("Tangent Shift Offset", Range(-1, 1)) = 0

        [Section(RimLight)]
        [HeaderLabel(Rim Light)]
        [Indent]
        [Label(Scale)]
        _RimScale ("Screen Space Rim Light Scale", Range(0, 1)) = 0.5
        [Indent]
        [Label(Width)]
        _RimWidth ("Screen Space Rim Light Width", Range(0, 1)) = 0.5
        [Indent]
        [Label(Depth Bias)]
        _RimDepthBias ("Screen Space Rim Light Depth Bias", Float) = 3

        [Section(LightMapSDF)]
        [TextureWithUV(2)]
        [TextureKeyword(_SDF_LIGHT_MAP)]
        [NoScaleOffset] _LightMapSDF ("SDF Light Map", 2D) = "white" {}
        _LightMapSDFUV ("SDF Light Map UV", Integer) = 1
        [Indent]
        [Label(Shadow Offset)]
        [EditCondition(_LightMapSDF)]
        _ShadowOffsetSDF ("SDF Light Map Attenuation Offset", Range(-1, 1)) = 0

        [HideInInspector] [Toggle(_SDF_LIGHT_MAP_SPEC)] _LightMapSpecularSDFToggle ("Use SDF Light Map Specular", Float) = 0
        [HideInInspector] _NoseSpecularStrengthSDF ("SDF Light Map Nose Specular Strength", Range(0, 1)) = 0.5
        [HideInInspector] _NoseSpecularSmoothSDF ("SDF Light Map Nose Specular Smooth", Range(0, 1)) = 0.1

        [Indent]
        [Label(Accept SDF Light Map)]
        [RegionProperty(true)]
        [EditCondition(_LightMapSDF NotNull AND _RegionCount GT 1)]
        [EditConditionHides]
        [Toggle] _SDFLightMapRegionEnabled0 ("SDF Light Map Region 0", Float) = 1
        [Toggle] _SDFLightMapRegionEnabled1 ("SDF Light Map Region 1", Float) = 1
        [Toggle] _SDFLightMapRegionEnabled2 ("SDF Light Map Region 2", Float) = 1
        [Toggle] _SDFLightMapRegionEnabled3 ("SDF Light Map Region 3", Float) = 1
        [Toggle] _SDFLightMapRegionEnabled4 ("SDF Light Map Region 4", Float) = 1
        [Toggle] _SDFLightMapRegionEnabled5 ("SDF Light Map Region 5", Float) = 1
        [Toggle] _SDFLightMapRegionEnabled6 ("SDF Light Map Region 6", Float) = 1
        [Toggle] _SDFLightMapRegionEnabled7 ("SDF Light Map Region 7", Float) = 1

        [Section(FaceProxyNormal)]
        [ToggleGroup(Ellipsoid Proxy Normal, _FACE_PROXY_ELLIPSOID)]
        [TextureWithUV(2)]
        [TextureKeyword(_FACE_PROXY_MASK)]
        [NoScaleOffset] _FaceProxyMask ("Weight Mask", 2D) = "white" {}
        _FaceProxyMaskUV ("Face Proxy Mask UV", Integer) = 1
        [Indent]
        [Label(Channel)]
        [TextureChannel(false)]
        [EditCondition(_FaceProxyMask)]
        [EditConditionHides]
        _FaceProxyMaskChannel ("Face Proxy Mask Channel", Integer) = 3
        [Label(Weight Strength)]
        _FaceProxyStrength ("Face Proxy Strength", Range(0, 1)) = 1
        [Indent]
        [Label(Accept Face Proxy)]
        [RegionProperty(true)]
        [EditCondition(_RegionCount GT 1)]
        [EditConditionHides]
        [Toggle] _FaceProxyRegionEnabled0 ("Face Proxy Region 0", Float) = 1
        [Toggle] _FaceProxyRegionEnabled1 ("Face Proxy Region 1", Float) = 1
        [Toggle] _FaceProxyRegionEnabled2 ("Face Proxy Region 2", Float) = 1
        [Toggle] _FaceProxyRegionEnabled3 ("Face Proxy Region 3", Float) = 1
        [Toggle] _FaceProxyRegionEnabled4 ("Face Proxy Region 4", Float) = 1
        [Toggle] _FaceProxyRegionEnabled5 ("Face Proxy Region 5", Float) = 1
        [Toggle] _FaceProxyRegionEnabled6 ("Face Proxy Region 6", Float) = 1
        [Toggle] _FaceProxyRegionEnabled7 ("Face Proxy Region 7", Float) = 1

        // ------------------------ Engine
        [Group(Engine)]
        [Section(Cull)]
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull Mode", Float) = 1
        [Section(BlendFactor)]
        [HeaderLabel(Blend Factor)]
        [Indent]
        [Label(Source)]
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Source Blend Factor", Float) = 1
        [Indent]
        [Label(Destination)]
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Destination Blend Factor", Float) = 0
        [Section(ZWrite)]
        [Enum(Off, 0, On, 1)] _ZWrite ("Z Write Mode", Float) = 1

        [Section(Stencil)]
        [HeaderLabel(Stencil)]
        [Indent]
        [Label(Ref Value)]
        [BitMask8]
        _Stencil ("Stencil Ref ID", Float) = 0
        [Indent]
        [Label(Read Mask)]
        [BitMask8]
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        [Indent]
        [Label(Write Mask)]
        [BitMask8]
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [Indent]
        [Label(Comp)]
        [Enum(UnityEngine.Rendering.CompareFunction)] _StencilComp ("Stencil Comparison", Float) = 8
        [Indent]
        [Label(Pass)]
        [Enum(UnityEngine.Rendering.StencilOp)] _StencilPass ("Stencil Pass Op", Float) = 0
        [Indent]
        [Label(Fail)]
        [Enum(UnityEngine.Rendering.StencilOp)] _StencilFail ("Stencil Fail Op", Float) = 0
        [Indent]
        [Label(ZFail)]
        [Enum(UnityEngine.Rendering.StencilOp)] _StencilZFail ("Stencil ZFail Op", Float) = 0

        [HideInInspector] _PerObjectShadowCasterID("Per Object Shadow Caster ID", Float) = -1
        [HideInInspector] _HeadCenterWS ("Head Center WS", Vector) = (0, 0, 0, 0)
        [HideInInspector] _HeadRightWS ("Head Right WS", Vector) = (0, 0, 0, 0)
        [HideInInspector] _HeadUpWS ("Head Up WS", Vector) = (0, 0, 0, 0)
        [HideInInspector] _HeadForwardWS ("Head Forward WS", Vector) = (0, 0, 0, 0)

        // ------------------------ Region ID
        _RegionCount ("Region Count", Integer) = 1
        [Enum(R, 0, G, 1, B, 2, A, 3)]
        _RegionIDChannel ("Region ID Channel", Integer) = 0
        [NoScaleOffset] _RegionIDMap ("Region ID Map", 2D) = "black" {}

        // for hard-coded unity capacity
        [HideInInspector] _MainTex("Texture for Lightmap", 2D) = "white" {}
        [HideInInspector] _Color("Color for Lightmap", Color) = (0.5, 0.5, 0.5, 1.0)
    }
    SubShader
    {
        Tags
        {
            "Queue" = "Geometry+10"
        }

        HLSLINCLUDE
        // --- pre-CBUFFER Library (dependency-free) ---
        #include "Packages/com.arctoon.rendering.universal/ShaderLibrary/Input/SurfaceSampling.hlsl"
        #include "Packages/com.arctoon.rendering.universal/ShaderLibrary/RegionID.hlsl"
        #include "Packages/com.arctoon.rendering.universal/ShaderLibrary/Light/ToonLighting.hlsl"

        // --- per-material CBUFFER (this shader's own subset) ---
        UNITY_INSTANCING_BUFFER_START(UnityPerMaterial)
            UNITY_DEFINE_INSTANCED_PROP(float4, _BaseMap_ST)
            UNITY_DEFINE_INSTANCED_PROP(float4, _BaseColor)
            UNITY_DEFINE_INSTANCED_PROP(float, _NormalScale)
            UNITY_DEFINE_INSTANCED_PROP(float, _Cutoff)

            UNITY_DEFINE_INSTANCED_PROP(float, _Metallic)
            UNITY_DEFINE_INSTANCED_PROP(float, _Roughness)
            UNITY_DEFINE_INSTANCED_PROP(float, _Occlusion)
            UNITY_DEFINE_INSTANCED_PROP(float, _Fresnel)
            UNITY_DEFINE_INSTANCED_PROP(int, _MetallicMapChannel)
            UNITY_DEFINE_INSTANCED_PROP(int, _RoughnessMapChannel)
            UNITY_DEFINE_INSTANCED_PROP(int, _RoughnessSource)
            UNITY_DEFINE_INSTANCED_PROP(int, _OcclusionMapChannel)
            UNITY_DEFINE_INSTANCED_PROP(float4, _EmissionColor)

            UNITY_DEFINE_INSTANCED_PROP(float, _DirectLightAttenOffset)
            UNITY_DEFINE_INSTANCED_PROP(float, _DirectLightAttenSmoothNew)

            UNITY_DEFINE_INSTANCED_PROP(float, _DiffuseOffset)
            UNITY_DEFINE_INSTANCED_PROP(float, _AlbedoSmoothness)
            UNITY_DEFINE_INSTANCED_PROP(float4, _ShadowFadeTint)
            UNITY_DEFINE_INSTANCED_PROP(float4, _ShadowTint)
            UNITY_DEFINE_INSTANCED_PROP(float4, _ShallowFadeTint)
            UNITY_DEFINE_INSTANCED_PROP(float4, _ShallowTint)
            UNITY_DEFINE_INSTANCED_PROP(float4, _SSSTint)
            UNITY_DEFINE_INSTANCED_PROP(float4, _FrontTint)
            REGION_PROP_DECLARE(float4, _ShadowColor)
            REGION_PROP_DECLARE(float4, _ShallowColor)

            UNITY_DEFINE_INSTANCED_PROP(float, _RimScale)
            UNITY_DEFINE_INSTANCED_PROP(float, _RimWidth)
            UNITY_DEFINE_INSTANCED_PROP(float, _RimDepthBias)

            UNITY_DEFINE_INSTANCED_PROP(float, _SpecGloss)
            UNITY_DEFINE_INSTANCED_PROP(float, _SpecScale)
            UNITY_DEFINE_INSTANCED_PROP(int, _SpecularMaskUV)
            UNITY_DEFINE_INSTANCED_PROP(int, _SpecularMaskChannel)
            UNITY_DEFINE_INSTANCED_PROP(float, _ParallaxSensitivity)
            UNITY_DEFINE_INSTANCED_PROP(float, _ParallaxOffset)
            UNITY_DEFINE_INSTANCED_PROP(int, _TangentShiftMapUV)
            UNITY_DEFINE_INSTANCED_PROP(float, _TangentShiftOffset)

            UNITY_DEFINE_INSTANCED_PROP(int, _LightMapSDFUV)
            UNITY_DEFINE_INSTANCED_PROP(float, _ShadowOffsetSDF)
            UNITY_DEFINE_INSTANCED_PROP(float, _NoseSpecularStrengthSDF)
            UNITY_DEFINE_INSTANCED_PROP(float, _NoseSpecularSmoothSDF)
            REGION_PROP_DECLARE(float, _SDFLightMapRegionEnabled)

            UNITY_DEFINE_INSTANCED_PROP(int, _FaceProxyMaskUV)
            UNITY_DEFINE_INSTANCED_PROP(int, _FaceProxyMaskChannel)
            UNITY_DEFINE_INSTANCED_PROP(float, _FaceProxyStrength)
            REGION_PROP_DECLARE(float, _FaceProxyRegionEnabled)

            UNITY_DEFINE_INSTANCED_PROP(float, _PerObjectShadowCasterID)
            UNITY_DEFINE_INSTANCED_PROP(float4, _HeadCenterWS)
            UNITY_DEFINE_INSTANCED_PROP(float4, _HeadRightWS)
            UNITY_DEFINE_INSTANCED_PROP(float4, _HeadUpWS)
            UNITY_DEFINE_INSTANCED_PROP(float4, _HeadForwardWS)
            UNITY_DEFINE_INSTANCED_PROP(float, _ReceiveShadows)

            UNITY_DEFINE_INSTANCED_PROP(int, _RegionCount)
            UNITY_DEFINE_INSTANCED_PROP(int, _RegionIDChannel)
        UNITY_INSTANCING_BUFFER_END(UnityPerMaterial)

        // --- post-CBUFFER Interface (dependency-bearing) ---
        #include "Packages/com.arctoon.rendering.universal/Shaders/Interface/SurfaceInterface.hlsl"
        #include "Packages/com.arctoon.rendering.universal/Shaders/Interface/HeadSpaceInterface.hlsl"
        #include "Packages/com.arctoon.rendering.universal/Shaders/Interface/FaceProxyInterface.hlsl"
        #include "Packages/com.arctoon.rendering.universal/Shaders/Interface/SpecularInterface.hlsl"
        #include "Packages/com.arctoon.rendering.universal/Shaders/Interface/RimLightInterface.hlsl"
        #include "Packages/com.arctoon.rendering.universal/Shaders/Interface/SDFFaceInterface.hlsl"
        #include "Packages/com.arctoon.rendering.universal/Shaders/Assembly/ToonLightingAssembly.hlsl"
        ENDHLSL

        UsePass "ArcToon/ToonBase/TOON OUTLINE"

        Pass
        {
            Name "Toon Face"
            Tags
            {
                "LightMode" = "ForwardCore"
            }
            Blend [_SrcBlend] [_DstBlend], One OneMinusSrcAlpha
            ZWrite [_ZWrite]
            ZTest LEqual
            Cull [_Cull]
            Stencil
            {
                Ref [_Stencil]
                ReadMask [_StencilReadMask]
                WriteMask [_StencilWriteMask]
                Comp [_StencilComp]
                Pass [_StencilPass]
                Fail [_StencilFail]
                ZFail [_StencilZFail]
            }

            HLSLPROGRAM
            #pragma target 4.5

            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ _SHADOW_MASK_ALWAYS _SHADOW_MASK_DISTANCE

            #pragma shader_feature _NORMAL_MAP

            #pragma shader_feature_local _SPEC_MASK
            #pragma shader_feature_local _SPEC_PARALLAX

            #pragma shader_feature _CLIPPING
            #pragma shader_feature _RECEIVE_SHADOWS
            #pragma shader_feature _RECEIVE_FRINGE_SHADOWS

            #pragma shader_feature _METALLIC_MAP
            #pragma shader_feature _ROUGHNESS_MAP
            #pragma shader_feature _OCCLUSION_MAP

            #pragma shader_feature _RAMP_SET
            #pragma shader_feature_local _ATTEN_LINEAR_PARTITION

            #pragma shader_feature_local _OVERRIDE_HIGHLIGHT
            #pragma shader_feature_local _TANGENT_SHIFT_MAP

            #pragma shader_feature_local _SDF_LIGHT_MAP

            #pragma shader_feature_local _SDF_LIGHT_MAP_SPEC

            #pragma shader_feature_local _FACE_PROXY_ELLIPSOID
            #pragma shader_feature_local _FACE_PROXY_MASK

            #pragma shader_feature_local _ _REGION_ID_TEXTURE _REGION_ID_VERTEX_COLOR

            #include "Packages/com.arctoon.rendering.universal/Shaders/ForwardCorePass.hlsl"

            #pragma vertex ForwardCoreVertex
            #pragma fragment ForwardCoreFragment
            ENDHLSL
        }

        UsePass "ArcToon/ToonBase/TOON DEPTH ONLY"

        UsePass "ArcToon/ToonBase/TOON SHADOW CASTER"

        UsePass "ArcToon/ToonBase/TOON META"

        Pass
        {
            Name "Toon Face Debug View"
            Tags
            {
                "LightMode" = "DebugView"
            }
            Blend One Zero
            ZWrite On
            ZTest LEqual
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 4.5

            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _LIGHT_LAYERS

            #pragma shader_feature _NORMAL_MAP
            #pragma shader_feature _CLIPPING
            #pragma shader_feature_local _FACE_PROXY_ELLIPSOID
            #pragma shader_feature_local _FACE_PROXY_MASK
            #pragma shader_feature_local _ _REGION_ID_TEXTURE _REGION_ID_VERTEX_COLOR

            #include "Packages/com.arctoon.rendering.universal/Shaders/Debug/DebugViewPass.hlsl"

            #pragma vertex ForwardCoreVertex
            #pragma fragment DebugViewFragment
            ENDHLSL
        }
    }

    CustomEditor "ArcToon.Rendering.Universal.Editor.ShaderGUI.ArcToonBaseShaderGUI"
}
