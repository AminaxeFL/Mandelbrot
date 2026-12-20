Shader "Custom/MuzzleFlash"
{
    Properties
    {
        _Color("Color", Color) = (1.0,0.75,0.35,1)
        _Intensity("Intensity", Float) = 3.0
        _Seed("Seed", Float) = 0
        _Shape("Shape", Float) = 0.55
        _Spikes("Spikes", Float) = 7
        _Speed("Speed", Float) = 0
        _Softness("Softness", Float) = 0.12
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline"="UniversalPipeline"
            "RenderType"="Transparent"
            "Queue"="Transparent"
        }

        Pass
        {
            Name "MuzzleFlash"
            Tags { "LightMode"="UniversalForward" }

            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Intensity;
                float _Seed;
                float _Shape;
                float _Spikes;
                float _Speed;
                float _Softness;
            CBUFFER_END

            float FlashHash(float n)
            {
                return frac(sin(n) * 43758.5453);
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionHCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv * 2.0 - 1.0;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.uv;
                p.y *= 0.72;
                float r = length(p) + 0.0001;
                float a = atan2(p.y, p.x);

                float t = _Time.y * _Speed + _Seed;
                float spikeA = floor(_Spikes * (0.5 + 0.5 * sin(a * 6.0 + t * 0.7)));
                float spikeB = floor(_Spikes * (0.5 + 0.5 * cos(a * 3.0 - t * 0.9)));
                float spikes = max(spikeA, spikeB);
                float n1 = FlashHash(spikes + floor(_Seed * 13.0) + 1.0);
                float n2 = FlashHash(spikes * 2.7 + floor(_Seed * 17.0) + 9.0);
                float n3 = FlashHash(floor(a * 8.0 + _Seed * 11.0));

                float rays = 0.24 + 0.32 * n1 + 0.08 * sin(a * (4.0 + floor(n2 * 5.0)) + _Seed * 6.2831);
                float side = 0.18 + 0.22 * n2;
                float shape = max(rays * (0.65 + 0.35 * abs(cos(a))), side / (abs(sin(a)) + 0.35));
                shape *= lerp(0.8, 1.2, n3);

                float core = 1.0 - smoothstep(0.03, 0.16 + _Softness, r);
                float flash = 1.0 - smoothstep(shape * _Shape, shape * (_Shape + _Softness), r);
                float petals = pow(saturate(0.5 + 0.5 * cos(a * (5.0 + floor(n1 * 6.0)) + _Seed * 3.7)), 3.0);
                float alpha = saturate((flash * (0.7 + petals * 0.6) + core) * (1.0 - smoothstep(0.85, 1.0, r)));

                float heat = saturate(core + flash * 0.6);
                float3 col = lerp(_Color.rgb, float3(1.0, 0.95, 0.8), heat * 0.7) * _Intensity;
                return half4(col * alpha, alpha);
            }
            ENDHLSL
        }
    }
}
