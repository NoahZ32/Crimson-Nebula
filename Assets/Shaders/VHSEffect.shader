Shader "Custom/VHSEffect"
{
    // Full-screen VHS filter for URP 17 (Unity 6).
    // Applied via VHSRendererFeature — do NOT assign as a materialTemplate.

    Properties
    {
        _VHS_ChromaStrength   ("Chroma Strength",   Range(0,1)) = 0.85
        _VHS_ScanlineStrength ("Scanline Strength", Range(0,1)) = 0.85
        _VHS_NoiseStrength    ("Noise Strength",    Range(0,1)) = 0.75
        _VHS_WarpStrength     ("Warp Strength",     Range(0,1)) = 0.80
        _VHS_RedHue           ("Red Hue",           Range(0,1)) = 0.75
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "VHSEffect"
            ZWrite Off
            ZTest  Always
            Blend  Off
            Cull   Off

            HLSLPROGRAM
            #pragma vertex   Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            // Blit.hlsl provides: Attributes, Varyings, Vert, _BlitTexture, sampler_LinearClamp

            float _VHS_ChromaStrength;
            float _VHS_ScanlineStrength;
            float _VHS_NoiseStrength;
            float _VHS_WarpStrength;
            float _VHS_RedHue;

            float Hash(float2 p)
            {
                p  = frac(p * float2(443.897, 441.423));
                p += dot(p, p.yx + 19.19);
                return frac((p.x + p.y) * p.x);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.texcoord;
                float  t  = _Time.y;

                // Tape wobble — stronger multipliers so WarpStrength is perceptible
                float warp  = sin(uv.y * 118.0 + t * 8.4) * 0.0018
                            + sin(uv.y *  27.0 + t * 2.6) * 0.0045;
                warp *= _VHS_WarpStrength;
                float2 wuv = float2(uv.x + warp, uv.y);

                // Chromatic aberration — R right, B left
                float ca = _VHS_ChromaStrength * 0.012;
                half r = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, float2(wuv.x + ca, wuv.y)).r;
                half g = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, wuv).g;
                half b = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, float2(wuv.x - ca, wuv.y)).b;
                half4 col = half4(r, g, b, 1.0);

                // Scanlines — visible dark bands every other pixel row
                float scan = saturate(sin(uv.y * _ScreenParams.y * 3.14159265) * 1.8);
                col.rgb *= lerp(1.0, scan * 0.4 + 0.3, _VHS_ScanlineStrength * 0.70);

                // Luma noise
                float noise = Hash(uv + frac(t * 0.083)) * _VHS_NoiseStrength * 0.18;
                col.rgb += noise;

                // Red hue bleed
                col.r  = saturate(col.r  + _VHS_RedHue * 0.18);
                col.gb = saturate(col.gb - _VHS_RedHue * 0.06);

                return col;
            }
            ENDHLSL
        }
    }
}
