// Sizzle UI Blur - Dual Kawase Downsample / Upsample (Blitter 전용)
// Pass 0: Downsample, Pass 1: Upsample
// _SizzleKawaseParams: xy = 소스 텍셀 크기, z = 오프셋 배율 (패스마다 전역으로 설정됨)
Shader "Hidden/Sizzle/UI/BlurKawase"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Blend Off Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

        float4 _SizzleKawaseParams;

        half4 SampleSource(float2 uv)
        {
            return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);
        }

        half4 FragDownsample(Varyings input) : SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            float2 uv = input.texcoord;
            float2 o = _SizzleKawaseParams.xy * _SizzleKawaseParams.z;

            half4 sum = SampleSource(uv) * 4.0h;
            sum += SampleSource(uv - o);
            sum += SampleSource(uv + o);
            sum += SampleSource(uv + float2(o.x, -o.y));
            sum += SampleSource(uv - float2(o.x, -o.y));
            return sum * 0.125h;
        }

        half4 FragUpsample(Varyings input) : SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            float2 uv = input.texcoord;
            float2 o = _SizzleKawaseParams.xy * _SizzleKawaseParams.z;

            half4 sum = SampleSource(uv + float2(-o.x * 2.0, 0.0));
            sum += SampleSource(uv + float2(-o.x, o.y)) * 2.0h;
            sum += SampleSource(uv + float2(0.0, o.y * 2.0));
            sum += SampleSource(uv + float2(o.x, o.y)) * 2.0h;
            sum += SampleSource(uv + float2(o.x * 2.0, 0.0));
            sum += SampleSource(uv + float2(o.x, -o.y)) * 2.0h;
            sum += SampleSource(uv + float2(0.0, -o.y * 2.0));
            sum += SampleSource(uv + float2(-o.x, -o.y)) * 2.0h;
            return sum * (1.0h / 12.0h);
        }
        ENDHLSL

        Pass
        {
            Name "SizzleUIBlurDownsample"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragDownsample
            ENDHLSL
        }

        Pass
        {
            Name "SizzleUIBlurUpsample"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragUpsample
            ENDHLSL
        }
    }

    Fallback Off
}
