Shader "Custom/HumanSkin"
{
    Properties
    {
        _BaseColor("Base Color", Color) = (0.46,0.32,0.26,1)
        _AlbedoMap("Albedo Map", 2D) = "white" {}
        _NormalMap("Normal Map", 2D) = "bump" {}
        _TriplanarScale("Triplanar Scale", Float) = 1.0
        _TriplanarSharpness("Triplanar Sharpness", Float) = 4.0
        _NormalScale("Normal Scale", Float) = 0.7
        _Smoothness("Smoothness", Float) = 0.4
        _SpecularStrength("Specular Strength", Float) = 1.0
        _Oiliness("Oiliness", Float) = 0.6
        _IOR("IOR", Float) = 1.4

        _SSSColor("Shallow SSS Color", Color) = (1.0,0.42,0.3,1)
        _DeepSSSColor("Deep SSS Color", Color) = (0.75,0.06,0.04,1)
        _SSSStrength("SSS Strength", Float) = 0.8
        _DeepSSSStrength("Deep SSS Strength", Float) = 0.35
        _SSSPower("SSS Power", Float) = 3.0
        _SSSScale("SSS Scale", Float) = 2.0
        _Thickness("Thickness", Float) = 0.02

        _PoreScale("Pore Scale", Float) = 120.0
        _PoreStrength("Pore Strength", Float) = 0.35
        _WrinkleScale("Wrinkle Scale", Float) = 22.0
        _WrinkleStrength("Wrinkle Strength", Float) = 0.12
        _FreckleScale("Freckle Scale", Float) = 34.0
        _FreckleStrength("Freckle Strength", Float) = 0.18
        _CavityStrength("Cavity Strength", Float) = 0.25
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline"="UniversalPipeline"
            "RenderType"="Opaque"
            "Queue"="Geometry"
        }

        Pass
        {
            Name "SkinForward"
            Tags { "LightMode"="UniversalForward" }

            Blend One Zero
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                float3 normalOS : TEXCOORD3;
                float4 screenPos : TEXCOORD4;
            };

            TEXTURE2D(_AlbedoMap);
            SAMPLER(sampler_AlbedoMap);
            TEXTURE2D(_NormalMap);
            SAMPLER(sampler_NormalMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _TriplanarScale;
                float _TriplanarSharpness;
                float _NormalScale;
                float _Smoothness;
                float _SpecularStrength;
                float _Oiliness;
                float _IOR;
                float4 _SSSColor;
                float4 _DeepSSSColor;
                float _SSSStrength;
                float _DeepSSSStrength;
                float _SSSPower;
                float _SSSScale;
                float _Thickness;
                float _PoreScale;
                float _PoreStrength;
                float _WrinkleScale;
                float _WrinkleStrength;
                float _FreckleScale;
                float _FreckleStrength;
                float _CavityStrength;
            CBUFFER_END

            float SkinHash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 19.19);
                return frac(p.x * p.y);
            }

            float SkinNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = SkinHash21(i);
                float b = SkinHash21(i + float2(1.0, 0.0));
                float c = SkinHash21(i + float2(0.0, 1.0));
                float d = SkinHash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float SkinFbm(float2 p)
            {
                float v = 0.0;
                float a = 0.5;
                for (int i = 0; i < 3; i++)
                {
                    v += a * SkinNoise(p);
                    p = p * 2.07 + float2(9.2, 4.7);
                    a *= 0.5;
                }
                return v;
            }

            float3 SkinTriWeights(float3 n, float sharpness)
            {
                float3 w = pow(abs(n), max(sharpness, 1.0));
                return w / max(w.x + w.y + w.z, 0.0001);
            }

            float3 SkinTriAlbedo(float3 p, float3 w, float scale)
            {
                float3 q = p * scale;
                float3 x = SAMPLE_TEXTURE2D(_AlbedoMap, sampler_AlbedoMap, q.yz).rgb;
                float3 y = SAMPLE_TEXTURE2D(_AlbedoMap, sampler_AlbedoMap, q.xz).rgb;
                float3 z = SAMPLE_TEXTURE2D(_AlbedoMap, sampler_AlbedoMap, q.xy).rgb;
                return x * w.x + y * w.y + z * w.z;
            }

            float3 SkinTriNormalOS(float3 p, float3 n, float3 w, float scale)
            {
                float3 q = p * scale;
                float3 s = step(0.0, n) * 2.0 - 1.0;

                float3 nx = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, q.yz), _NormalScale);
                float3 ny = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, q.xz), _NormalScale);
                float3 nz = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, q.xy), _NormalScale);

                float3 ox = normalize(float3(0.0, s.x, 0.0) * nx.x + float3(0.0, 0.0, 1.0) * nx.y + float3(s.x, 0.0, 0.0) * nx.z);
                float3 oy = normalize(float3(1.0, 0.0, 0.0) * ny.x + float3(0.0, 0.0, -s.y) * ny.y + float3(0.0, s.y, 0.0) * ny.z);
                float3 oz = normalize(float3(s.z, 0.0, 0.0) * nz.x + float3(0.0, 1.0, 0.0) * nz.y + float3(0.0, 0.0, s.z) * nz.z);

                return normalize(ox * w.x + oy * w.y + oz * w.z);
            }

            float SkinTriFbm(float3 p, float3 w, float scale, float2 offset)
            {
                float3 q = p * scale;
                return SkinFbm(q.yz + offset) * w.x + SkinFbm(q.xz + offset) * w.y + SkinFbm(q.xy + offset) * w.z;
            }

            float3 SkinMicroNormalOS(float3 p, float3 n, float3 w, float scale, float strength, float base)
            {
                float e = 0.01;
                float dx = SkinTriFbm(p + float3(e, 0.0, 0.0), w, scale, float2(0.0, 0.0)) - base;
                float dy = SkinTriFbm(p + float3(0.0, e, 0.0), w, scale, float2(0.0, 0.0)) - base;
                float dz = SkinTriFbm(p + float3(0.0, 0.0, e), w, scale, float2(0.0, 0.0)) - base;
                float3 grad = float3(dx, dy, dz) / e;
                float3 tangentGrad = grad - n * dot(grad, n);
                return normalize(n - tangentGrad * saturate(strength) * 0.01);
            }

            float SkinDGGX(float NdotH, float roughness)
            {
                float a = roughness * roughness;
                float a2 = a * a;
                float d = NdotH * NdotH * (a2 - 1.0) + 1.0;
                return a2 / max(PI * d * d, 0.0001);
            }

            float SkinGSchlick(float NdotX, float roughness)
            {
                float r = roughness + 1.0;
                float k = (r * r) * 0.125;
                return NdotX / max(NdotX * (1.0 - k) + k, 0.0001);
            }

            float SkinGSmith(float NdotV, float NdotL, float roughness)
            {
                return SkinGSchlick(NdotV, roughness) * SkinGSchlick(NdotL, roughness);
            }

            float3 SkinFresnel(float cosTheta, float3 F0)
            {
                return F0 + (1.0 - F0) * pow(saturate(1.0 - cosTheta), 5.0);
            }

            float3 SkinSpecular(float3 N, float3 V, Light light, float roughness, float3 F0)
            {
                float3 L = normalize(light.direction);
                float3 H = normalize(V + L);
                float NdotL = saturate(dot(N, L));
                float NdotV = saturate(dot(N, V));
                float NdotH = saturate(dot(N, H));
                float VdotH = saturate(dot(V, H));

                float a = max(roughness, 0.04);
                float D = SkinDGGX(NdotH, a);
                float G = SkinGSmith(NdotV, NdotL, a);
                float3 F = SkinFresnel(VdotH, F0);
                float3 spec = (D * G * F) / max(4.0 * NdotV * NdotL, 0.0001);

                float coatRoughness = max(roughness * 0.28, 0.03);
                float D2 = SkinDGGX(NdotH, coatRoughness);
                float G2 = SkinGSmith(NdotV, NdotL, coatRoughness);
                float3 coat = (D2 * G2 * F) / max(4.0 * NdotV * NdotL, 0.0001) * saturate(_Oiliness) * 0.4;

                return (spec + coat) * light.color * light.distanceAttenuation * light.shadowAttenuation * NdotL * _SpecularStrength;
            }

            float3 SkinSubsurface(float3 N, float3 V, Light light, float atten, float thickness)
            {
                float3 L = normalize(light.direction);
                float wrap = saturate((dot(N, L) + 0.7) / 1.7);
                float3 H = normalize(L + N * 0.5);
                float back = pow(saturate(dot(V, -H)), _SSSPower);
                float trans = exp(-thickness * _SSSScale);

                float3 shallow = _SSSColor.rgb * wrap * 0.55 * _SSSStrength;
                float3 deep = _DeepSSSColor.rgb * back * 1.2 * _DeepSSSStrength;
                return (shallow + deep) * trans * light.color * atten;
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs pos = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionHCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionOS = v.positionOS.xyz;
                o.normalOS = normalize(v.normalOS);
                o.screenPos = ComputeScreenPos(o.positionHCS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 nOS = normalize(i.normalOS);
                float3 weights = SkinTriWeights(nOS, _TriplanarSharpness);

                float pore = SkinTriFbm(i.positionOS, weights, _PoreScale, float2(0.0, 0.0));
                float wrinkle = SkinTriFbm(i.positionOS, weights, _WrinkleScale, float2(3.1, 7.7));
                float freckleNoise = SkinTriFbm(i.positionOS, weights, _FreckleScale, float2(11.3, 2.9));

                float3 triNormalOS = SkinTriNormalOS(i.positionOS, nOS, weights, _TriplanarScale);
                float3 objectNormal = SkinMicroNormalOS(i.positionOS, triNormalOS, weights, _PoreScale, _PoreStrength, pore);
                float3 N = normalize(TransformObjectToWorldNormal(objectNormal));
                float3 V = normalize(GetCameraPositionWS() - i.positionWS);
                float NdotV = saturate(dot(N, V));

                float freckles = smoothstep(0.66, 0.86, freckleNoise) * _FreckleStrength;
                float cavity = lerp(1.0, saturate(0.65 + pore * 0.7 + wrinkle * 0.25), _CavityStrength);

                float3 texAlbedo = SkinTriAlbedo(i.positionOS, weights, _TriplanarScale);
                float3 albedo = _BaseColor.rgb * texAlbedo;
                albedo = lerp(albedo, albedo * float3(0.55, 0.36, 0.3), freckles);
                albedo *= cavity;

                float roughness = saturate(1.0 - _Smoothness);
                roughness = lerp(roughness, roughness * 0.7, saturate(_Oiliness));
                roughness = lerp(roughness, roughness * 1.12, saturate(_PoreStrength) * pore);
                roughness = clamp(roughness, 0.08, 1.0);

                float ior = max(_IOR, 1.01);
                float f0 = (ior - 1.0) / (ior + 1.0);
                f0 = f0 * f0;
                float3 F0 = float3(f0, f0, f0) * lerp(0.8, 1.2, saturate(_Oiliness));
                float3 R = reflect(-V, N);
                float thickness = _Thickness * (0.8 + 0.4 * pore);

                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalWS = N;
                inputData.viewDirectionWS = V;
                inputData.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                inputData.fogCoord = 0;
                inputData.vertexLighting = float3(0, 0, 0);
                inputData.bakedGI = SampleSH(N);
                inputData.normalizedScreenSpaceUV = i.screenPos.xy / max(i.screenPos.w, 0.0001);
                inputData.shadowMask = half4(1, 1, 1, 1);

                Light mainLight = GetMainLight(inputData.shadowCoord);
                float mainAtten = mainLight.distanceAttenuation * mainLight.shadowAttenuation;
                float3 L = normalize(mainLight.direction);
                float NdotL = saturate(dot(N, L));
                float wrapped = saturate((dot(N, L) + 0.3) / 1.3);

                float3 color = albedo * (inputData.bakedGI + mainLight.color * mainAtten * (NdotL * 0.85 + wrapped * 0.15));
                color += SkinSpecular(N, V, mainLight, roughness, F0);
                color += SkinSubsurface(N, V, mainLight, mainAtten, thickness);

                #if defined(_ADDITIONAL_LIGHTS)
                uint lightCount = GetAdditionalLightsCount();
                half4 lightShadowMask = half4(1, 1, 1, 1);
                LIGHT_LOOP_BEGIN(lightCount)
                    Light light = GetAdditionalLight(lightIndex, i.positionWS, lightShadowMask);
                    float atten = light.distanceAttenuation * light.shadowAttenuation;
                    float3 L2 = normalize(light.direction);
                    float ndl2 = saturate(dot(N, L2));
                    float wrap2 = saturate((dot(N, L2) + 0.3) / 1.3);
                    color += albedo * light.color * atten * (ndl2 * 0.85 + wrap2 * 0.15);
                    color += SkinSpecular(N, V, light, roughness, F0);
                    color += SkinSubsurface(N, V, light, atten, thickness);
                LIGHT_LOOP_END
                #endif

                float3 ambientSSS = SampleSH(-N) * _SSSColor.rgb * _SSSStrength * 0.3;
                float3 env = GlossyEnvironmentReflection(R, i.positionWS, roughness, 1.0, inputData.normalizedScreenSpaceUV);
                color += ambientSSS;
                color += env * F0 * _SpecularStrength * (0.5 + 0.5 * saturate(_Oiliness));

                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
