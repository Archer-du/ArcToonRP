Shader "ArcToon/ToonUnlit"
{
    Properties
    {
        // ------------------------ General
        [Group(General)]
        [Section(Base)]
        [TextureWithHDRColor]
        _BaseMap ("Base Map", 2D) = "white" {}
        [HDR] _BaseColor ("Color", Color) = (1.0, 1.0, 1.0, 1.0)

        [Section(AlphaClipping)]
        [ToggleGroup(Alpha Clipping, _CLIPPING)]
        [Label(Cutoff)]
        _Cutoff ("Alpha Cutoff", Range(0.0, 1.0)) = 0.5
        [HideInInspector] [Toggle(_CLIPPING)] _Clipping ("Alpha Clipping", Float) = 0

        // ------------------------ Shadow
        [Group(Shadow)]
        [Section(Shadows)]
        [ShadowControl]
        _Shadows ("Shadow Caster Option", Float) = 0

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

        // ------------------------ Region ID
        _RegionCount ("Region Count", Integer) = 1
        [Enum(R, 0, G, 1, B, 2, A, 3)]
        _RegionIDChannel ("Region ID Channel", Integer) = 0
        [NoScaleOffset] _RegionIDMap ("Region ID Map", 2D) = "black" {}

        // for hard-coded unity capacity
        [HideInInspector] _MainTex("Texture for Lightmap", 2D) = "white" {}
        [HideInInspector] _Color("Color for Lightmap", Color) = (1.0, 1.0, 1.0, 1.0)
    }
    SubShader
    {
        HLSLINCLUDE
        // --- pre-CBUFFER Library (dependency-free) ---
        #include "Packages/com.arctoon.rendering.universal/ShaderLibrary/Input/SurfaceSampling.hlsl"
        #include "Packages/com.arctoon.rendering.universal/ShaderLibrary/RegionID.hlsl"

        // --- per-material CBUFFER (this shader's own subset) ---
        UNITY_INSTANCING_BUFFER_START(UnityPerMaterial)
            UNITY_DEFINE_INSTANCED_PROP(float4, _BaseMap_ST)
            UNITY_DEFINE_INSTANCED_PROP(float4, _BaseColor)
            UNITY_DEFINE_INSTANCED_PROP(float, _Cutoff)
            UNITY_DEFINE_INSTANCED_PROP(float, _ZWrite)

            UNITY_DEFINE_INSTANCED_PROP(int, _RegionCount)
            UNITY_DEFINE_INSTANCED_PROP(int, _RegionIDChannel)
        UNITY_INSTANCING_BUFFER_END(UnityPerMaterial)

        // --- post-CBUFFER Interface (dependency-bearing) ---
        #include "Packages/com.arctoon.rendering.universal/Shaders/Interface/UnlitInterface.hlsl"
        ENDHLSL

        Pass
        {
            Name "Toon Unlit"
            Tags
            {
                "LightMode" = "ForwardUnlit"
            }
            Blend [_SrcBlend] [_DstBlend], One OneMinusSrcAlpha
            ZWrite [_ZWrite]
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
            #pragma target 3.5

            #pragma multi_compile_instancing

            #pragma shader_feature _CLIPPING

            #pragma shader_feature_local _ _REGION_ID_TEXTURE _REGION_ID_VERTEX_COLOR

            #include "Packages/com.arctoon.rendering.universal/Shaders/ForwardUnlitPass.hlsl"

            #pragma vertex ForwardUnlitPassVertex
            #pragma fragment ForwardUnlitPassFragment
            ENDHLSL
        }

        Pass
        {
            Name "Toon Depth Only"
            Tags
            {
                "LightMode" = "DepthOnly"
            }
            Blend One Zero
            ZTest LEqual
            ZWrite On
            Cull [_Cull]
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.5

            #pragma multi_compile_instancing

            #include "Packages/com.arctoon.rendering.universal/Shaders/DepthStencilPass.hlsl"

            #pragma vertex DefaultDepthStencilPassVertex
            #pragma fragment DefaultDepthStencilPassFragment
            ENDHLSL
        }

        UsePass "ArcToon/ToonBase/TOON SHADOW CASTER"

        UsePass "ArcToon/ToonBase/TOON DEBUG VIEW"
    }

    CustomEditor "ArcToon.Rendering.Universal.Editor.ShaderGUI.ArcToonBaseShaderGUI"
}
