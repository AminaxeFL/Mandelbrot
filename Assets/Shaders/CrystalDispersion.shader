Shader "Custom/CrystalDispersion"
{
    Properties
    {
        _BaseColor("Base Color", Color) = (1,1,1,1)
        _AbsorptionColor("Absorption Color", Color) = (0.85,0.95,1.0,1)
        _Absorption("Absorption", Range(0, 8)) = 1.2
        _IOR("IOR", Range(1.0, 2.8)) = 1.52
        _Dispersion("Dispersion", Range(0, 0.15)) = 0.025
        _Smoothness("Smoothness", Range(0, 1)) = 0.96
        _SpecularStrength("Specular Strength", Range(0, 4)) = 1.0
        _Thickness("Thickness", Range(0.001, 0.2)) = 0.04
        _RefractionStrength("Refraction Strength", Range(0, 1)) = 1.0
        _ReflectionStrength("Reflection Strength", Range(0, 2)) = 1.0
        _NormalMap("Normal Map", 2D) = "bump" {}
        _NormalScale("Normal Scale", Range(0, 2)) = 1.0
        _SSSColor("SSS Color", Color) = (0.9,1.0,0.95,1)
        _SSSStrength("SSS Strength", Range(0, 5)) = 0.8
        _SSSDistortion("SSS Distortion", Range(0, 1)) = 0.25
        _SSSPower("SSS Power", Range(0.1, 32)) = 4.0
        _SSSScale("SSS Scale", Range(0, 10)) = 1.5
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
            Name "CrystalForward"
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 tangentWS : TEXCOORD2;
                float2 uv : TEXCOORD3;
                float4 screenPos : TEXCOORD4;
            };

            TEXTURE2D(_NormalMap);
            SAMPLER(sampler_NormalMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _AbsorptionColor;
                float _Absorption;
                float _IOR;
                float _Dispersion;
                float _Smoothness;
                float _SpecularStrength;
                float _Thickness;
                float _RefractionStrength;
                float _ReflectionStrength;
                float4 _NormalMap_ST;
                float _NormalScale;
                float4 _SSSColor;
                float _SSSStrength;
                float _SSSDistortion;
                float _SSSPower;
                float _SSSScale;
            CBUFFER_END

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs pos = GetVertexPositionInputs(v.positionOS.xyz);
                VertexNormalInputs nrm = GetVertexNormalInputs(v.normalOS, v.tangentOS);
                o.positionHCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                o.normalWS = nrm.normalWS;
                o.tangentWS = float4(nrm.tangentWS, v.tangentOS.w);
                o.uv = TRANSFORM_TEX(v.uv, _NormalMap);
                o.screenPos = ComputeScreenPos(o.positionHCS);
                return o;
            }

            float3 GetNormalWS(Varyings i)
            {
                float3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, i.uv), _NormalScale);
                float3 bitangent = cross(i.normalWS, i.tangentWS.xyz) * i.tangentWS.w;
                float3x3 tbn = float3x3(i.tangentWS.xyz, bitangent, i.normalWS);
                return normalize(mul(normalTS, tbn));
            }

            float CrystalDGGX(float NdotH, float roughness)
            {
                float a = roughness * roughness;
                float a2 = a * a;
                float d = NdotH * NdotH * (a2 - 1.0) + 1.0;
                return a2 / max(PI * d * d, 0.0001);
            }

            float CrystalGSchlick(float NdotX, float roughness)
            {
                float r = roughness + 1.0;
                float k = (r * r) * 0.125;
                return NdotX / max(NdotX * (1.0 - k) + k, 0.0001);
            }

            float CrystalGSmith(float NdotV, float NdotL, float roughness)
            {
                return CrystalGSchlick(NdotV, roughness) * CrystalGSchlick(NdotL, roughness);
            }

            float3 CrystalFresnel(float cosTheta, float3 F0)
            {
                return F0 + (1.0 - F0) * pow(saturate(1.0 - cosTheta), 5.0);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 N = GetNormalWS(i);
                float3 V = normalize(GetCameraPositionWS() - i.positionWS);
                float NdotV = saturate(dot(N, V));

                float3 viewDirWS = -V;
                float iorR = max(_IOR - _Dispersion, 1.0);
                float iorG = _IOR;
                float iorB = _IOR + _Dispersion;

                float etaR = 1.0 / iorR;
                float etaG = 1.0 / iorG;
                float etaB = 1.0 / iorB;

                float3 refrR = refract(viewDirWS, N, etaR);
                float3 refrG = refract(viewDirWS, N, etaG);
                float3 refrB = refract(viewDirWS, N, etaB);

                float3 reflFallback = reflect(viewDirWS, N);
                if (dot(refrR, refrR) < 0.0001) refrR = reflFallback;
                if (dot(refrG, refrG) < 0.0001) refrG = reflFallback;
                if (dot(refrB, refrB) < 0.0001) refrB = reflFallback;

                float2 screenUV = i.screenPos.xy / max(i.screenPos.w, 0.0001);
                float2 offsetR = refrR.xy * _Thickness * _RefractionStrength;
                float2 offsetG = refrG.xy * _Thickness * _RefractionStrength;
                float2 offsetB = refrB.xy * _Thickness * _RefractionStrength;

                float2 uvR = clamp(screenUV + offsetR, 0.001, 0.999);
                float2 uvG = clamp(screenUV + offsetG, 0.001, 0.999);
                float2 uvB = clamp(screenUV + offsetB, 0.001, 0.999);

                float3 sceneR = SampleSceneColor(uvR);
                float3 sceneG = SampleSceneColor(uvG);
                float3 sceneB = SampleSceneColor(uvB);

                float3 dispersed = float3(sceneR.r, sceneG.g, sceneB.b);

                float pathLength = _Thickness / max(NdotV, 0.2);
                float3 absorption = exp(-_AbsorptionColor.rgb * _Absorption * pathLength);
                float3 transmitted = dispersed * absorption * _BaseColor.rgb;

                float f0 = (iorG - 1.0) / (iorG + 1.0);
                f0 = f0 * f0;
                float3 F0 = float3(f0, f0, f0);
                float3 fresnel = CrystalFresnel(NdotV, F0);

                float roughness = saturate(1.0 - _Smoothness);
                float3 R = reflect(viewDirWS, N);
                float3 reflected = GlossyEnvironmentReflection(R, i.positionWS, roughness, 1.0, screenUV) * _ReflectionStrength;

                float3 body = lerp(transmitted, reflected, fresnel);

                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalWS = N;
                inputData.viewDirectionWS = V;
                inputData.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                inputData.fogCoord = 0;
                inputData.vertexLighting = float3(0, 0, 0);
                inputData.bakedGI = SampleSH(N);
                inputData.normalizedScreenSpaceUV = screenUV;
                inputData.shadowMask = half4(1, 1, 1, 1);

                Light mainLight = GetMainLight(inputData.shadowCoord);
                float3 specColor = float3(0, 0, 0);
                float3 sssColor = float3(0, 0, 0);

                float3 L = normalize(mainLight.direction);
                float3 H = normalize(V + L);
                float NdotL = saturate(dot(N, L));
                float NdotH = saturate(dot(N, H));
                float VdotH = saturate(dot(V, H));

                float D = CrystalDGGX(NdotH, max(roughness, 0.04));
                float G = CrystalGSmith(NdotV, NdotL, max(roughness, 0.04));
                float3 F = CrystalFresnel(VdotH, F0);
                float3 spec = (D * G * F) / max(4.0 * NdotV * NdotL, 0.0001);
                specColor += spec * mainLight.color * mainLight.shadowAttenuation * NdotL * _SpecularStrength;

                float3 sssL = normalize(L + N * _SSSDistortion);
                float sssDot = pow(saturate(dot(V, -sssL)), _SSSPower);
                float sssThickness = exp(-pathLength * _SSSScale);
                sssColor += _SSSColor.rgb * sssDot * sssThickness * mainLight.color * mainLight.shadowAttenuation * _SSSStrength;

                #if defined(_ADDITIONAL_LIGHTS)
                uint lightCount = GetAdditionalLightsCount();
                half4 lightShadowMask = half4(1, 1, 1, 1);
                LIGHT_LOOP_BEGIN(lightCount)
                    Light light = GetAdditionalLight(lightIndex, i.positionWS, lightShadowMask);
                    float3 L2 = normalize(light.direction);
                    float3 H2 = normalize(V + L2);
                    float NdotL2 = saturate(dot(N, L2));
                    float NdotH2 = saturate(dot(N, H2));
                    float VdotH2 = saturate(dot(V, H2));

                    float D2 = CrystalDGGX(NdotH2, max(roughness, 0.04));
                    float G2 = CrystalGSmith(NdotV, NdotL2, max(roughness, 0.04));
                    float3 F2 = CrystalFresnel(VdotH2, F0);
                    float3 spec2 = (D2 * G2 * F2) / max(4.0 * NdotV * NdotL2, 0.0001);
                    float atten = light.distanceAttenuation * light.shadowAttenuation;
                    specColor += spec2 * light.color * atten * NdotL2 * _SpecularStrength;

                    float3 sssL2 = normalize(L2 + N * _SSSDistortion);
                    float sssDot2 = pow(saturate(dot(V, -sssL2)), _SSSPower);
                    sssColor += _SSSColor.rgb * sssDot2 * sssThickness * light.color * atten * _SSSStrength;
                LIGHT_LOOP_END
                #endif

                float3 ambientSpec = GlossyEnvironmentReflection(R, i.positionWS, roughness, 1.0, screenUV) * fresnel;
                float3 finalColor = body + specColor + ambientSpec * _ReflectionStrength + sssColor;

                return half4(finalColor, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
