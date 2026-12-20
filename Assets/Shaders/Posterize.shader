Shader "Custom/Posterize"
{
    Properties
    {
        _Strength("Strength", Range(0,1)) = 1
        _Levels("Levels", Float) = 128
        _NoiseScale("Noise Scale", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        ZWrite Off
        Cull Off
        ZTest Always

        Pass
        {
            Name "Posterize"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _Strength;
            float _Levels;
            float _NoiseScale;

            float PosterizeHash(float2 p)
            {
                return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                half4 col = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);

                float levels = max(_Levels, 2.0);
                float2 pixel = floor(uv * _ScreenParams.xy / max(_NoiseScale, 0.001));
                float noise = PosterizeHash(pixel) - 0.5;

                float3 scaled = saturate(col.rgb) * (levels - 1.0);
                float3 baseStep = floor(scaled);
                float3 fracStep = frac(scaled);
                float3 blend = smoothstep(0.35, 0.65, fracStep + noise * 0.35);
                float3 poster = (baseStep + blend) / (levels - 1.0);

                col.rgb = lerp(col.rgb, poster, saturate(_Strength));
                return col;
            }
            ENDHLSL
        }
    }
}
