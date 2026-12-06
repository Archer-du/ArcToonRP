Shader "Hidden/ArcToon/DebugOverlay"
{
    SubShader
    {
        Cull Off
        ZTest Always
        ZWrite Off

        Pass
        {
            Name "Region ID Legend"
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.5

            #include "Packages/com.arctoon.rendering.universal/ShaderLibrary/Common.hlsl"
            #include "Packages/com.arctoon.rendering.universal/ShaderLibrary/RegionID.hlsl"

            #pragma vertex DefaultPassVertex
            #pragma fragment RegionIDLegendFragment

            // 3x5 bitmap glyphs for digits 0..7 packed top-to-bottom, left-to-right (15 bits).
            static const uint k_DigitGlyphs[REGION_MAX_COUNT] =
            {
                0x7B6Fu, // 0
                0x2C97u, // 1
                0x73E7u, // 2
                0x73CFu, // 3
                0x5BC9u, // 4
                0x79CFu, // 5
                0x79EFu, // 6
                0x7252u, // 7
            };

            float SampleDigitMask(int digit, float2 localPx, float2 glyphOriginPx, float pixelScale)
            {
                float2 rel = floor((localPx - glyphOriginPx) / pixelScale);
                int col = (int)rel.x;
                // Screen Y grows upward; row 0 is the top of the glyph.
                int row = 4 - (int)rel.y;
                if (col < 0 || col >= 3 || row < 0 || row >= 5)
                {
                    return 0.0;
                }

                uint bitIndex = (uint)((4 - row) * 3 + (2 - col));
                return ((k_DigitGlyphs[clamp(digit, 0, REGION_MAX_COUNT - 1)] >> bitIndex) & 1u) != 0u ? 1.0 : 0.0;
            }

            float4 RegionIDLegendFragment(Varyings_Default input) : SV_TARGET
            {
                float2 pixelPos = input.screenUV * _ScaledScreenParams.xy;

                const float margin = 16.0;
                const float pad = 8.0;
                const float cellSize = 36.0;
                const float gap = 6.0;
                const float stepX = cellSize + gap;
                const float panelWidth = pad * 2.0 + REGION_MAX_COUNT * cellSize + (REGION_MAX_COUNT - 1) * gap;
                const float panelHeight = pad * 2.0 + cellSize;

                float2 local = pixelPos - float2(margin, margin);
                if (local.x < 0.0 || local.y < 0.0 || local.x >= panelWidth || local.y >= panelHeight)
                {
                    discard;
                }

                // Panel backdrop with a 1px border.
                float4 color = float4(0.06, 0.06, 0.08, 0.85);
                if (local.x < 1.0 || local.y < 1.0 || local.x >= panelWidth - 1.0 || local.y >= panelHeight - 1.0)
                {
                    color = float4(0.35, 0.35, 0.4, 0.9);
                }

                float2 inner = local - float2(pad, pad);
                if (inner.x >= 0.0 && inner.y >= 0.0 && inner.y < cellSize)
                {
                    int index = (int)floor(inner.x / stepX);
                    float cellX = inner.x - index * stepX;
                    if (index >= 0 && index < REGION_MAX_COUNT && cellX < cellSize)
                    {
                        float3 swatch = GetRegionDebugColor(index);
                        float3 borderColor = float3(0.08, 0.08, 0.08);
                        bool isBorder = cellX < 1.0 || inner.y < 1.0 || cellX >= cellSize - 1.0 || inner.y >= cellSize - 1.0;

                        // Center a 3x5 digit at 3px per glyph texel (9x15 px) inside the 36x36 swatch.
                        const float glyphScale = 3.0;
                        float2 glyphOrigin = float2((cellSize - 3.0 * glyphScale) * 0.5, (cellSize - 5.0 * glyphScale) * 0.5);
                        float digitMask = SampleDigitMask(index, float2(cellX, inner.y), glyphOrigin, glyphScale);

                        // Choose high-contrast ink based on swatch luminance.
                        float luma = dot(swatch, float3(0.299, 0.587, 0.114));
                        float3 inkColor = luma > 0.5 ? float3(0.02, 0.02, 0.02) : float3(0.98, 0.98, 0.98);

                        float3 finalRGB = isBorder ? borderColor : lerp(swatch, inkColor, digitMask);
                        return float4(finalRGB, 1.0);
                    }
                }

                return color;
            }
            ENDHLSL
        }
    }
}
