Shader "Custom/PulsingMeat"
{
    Properties
    {
        _BaseColor("Base Color", Color) = (0.38,0.035,0.028,1)
        _FatColor("Fat Color", Color) = (0.88,0.78,0.6,1)
        _BloodColor("Blood Color", Color) = (0.7,0.04,0.03,1)
        _AlbedoMap("Albedo Map", 2D) = "white" {}
        _NormalMap("Normal Map", 2D) = "bump" {}
        _TriplanarScale("Triplanar Scale", Float) = 1.0
        _TriplanarSharpness("Triplanar Sharpness", Float) = 4.0
        _NormalScale("Normal Scale", Float) = 1.0
        _Smoothness("Smoothness", Float) = 0.52
        _SpecularStrength("Specular Strength", Float) = 1.0
        _Wetness("Wetness", Float) = 0.8
        _IOR("IOR", Float) = 1.4

        _SSSColor("SSS Color", Color) = (1.0,0.16,0.1,1)
        _SSSStrength("SSS Strength", Float) = 0.9
        _SSSPower("SSSPower", Float) = 3.0
        _SSSScale("SSS Scale", Float) = 2.0
        _Thickness("Thickness", Float) = 0.03
        _ScatterTint("Scatter Tint", Float) = 0.35

        _PulseSpeed("Pulse Speed", Float) = 1.2
        _PulseStrength("Pulse Strength", Float) = 0.65
        _VertexPulseAmount("Vertex Pulse Amount", Float) = 0.05
        _VertexPulseSpeed("Vertex Pulse Speed", Float) = 1.8
        _VertexWaveScale("Vertex Wave Scale", Float) = 2.0
        _VeinScale("Vein Scale", Float) = 18.0
        _VeinWidth("Vein Width", Float) = 0.2
        _VeinStrength("Vein Strength", Float) = 0.7
        _FatScale("Fat Scale", Float) = 9.0
        _FatStrength("Fat Strength", Float) = 0.45
        _DetailScale("Detail Scale", Float) = 65.0
        _DetailStrength("Detail Strength", Float) = 0.35
        _PoreStrength("Pore Strength", Float) = 0.5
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
            Name "MeatForward"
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
                float waveTravel : TEXCOORD5;
            };

            TEXTURE2D(_AlbedoMap);
            SAMPLER(sampler_AlbedoMap);
            TEXTURE2D(_NormalMap);
            SAMPLER(sampler_NormalMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _FatColor;
                float4 _BloodColor;
                float _TriplanarScale;
                float _TriplanarSharpness;
                float _NormalScale;
                float _Smoothness;
                float _SpecularStrength;
                float _Wetness;
                float _IOR;
                float4 _SSSColor;
                float _SSSStrength;
                float _SSSPower;
                float _SSSScale;
                float _Thickness;
                float _ScatterTint;
                float _PulseSpeed;
                float _PulseStrength;
                float _VertexPulseAmount;
                float _VertexPulseSpeed;
                float _VertexWaveScale;
                float _VeinScale;
                float _VeinWidth;
                float _VeinStrength;
                float _FatScale;
                float _FatStrength;
                float _DetailScale;
                float _DetailStrength;
                float _PoreStrength;
            CBUFFER_END

            float MeatHash21(float2 p)
            {
                p = frac(p * float2(123.34, 345.45));
                p += dot(p, p + 34.345);
                return frac(p.x * p.y);
            }

            float MeatNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = MeatHash21(i);
                float b = MeatHash21(i + float2(1.0, 0.0));
                float c = MeatHash21(i + float2(0.0, 1.0));
                float d = MeatHash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float MeatFbm(float2 p)
            {
                float v = 0.0;
                float a = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    v += a * MeatNoise(p);
                    p = p * 2.03 + float2(11.7, 5.3);
                    a *= 0.5;
                }
                return v;
            }

            float3 MeatTriWeights(float3 n, float sharpness)
            {
                float3 w = pow(abs(n), max(sharpness, 1.0));
                return w / max(w.x + w.y + w.z, 0.0001);
            }

            float3 MeatTriAlbedo(float3 p, float3 w, float scale)
            {
                float3 q = p * scale;
                float3 x = SAMPLE_TEXTURE2D(_AlbedoMap, sampler_AlbedoMap, q.yz).rgb;
                float3 y = SAMPLE_TEXTURE2D(_AlbedoMap, sampler_AlbedoMap, q.xz).rgb;
                float3 z = SAMPLE_TEXTURE2D(_AlbedoMap, sampler_AlbedoMap, q.xy).rgb;
                return x * w.x + y * w.y + z * w.z;
            }

            float3 MeatTriNormalOS(float3 p, float3 n, float3 w, float scale)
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

            float MeatTriFbm(float3 p, float3 w, float scale, float2 offset)
            {
                float3 q = p * scale;
                return MeatFbm(q.yz + offset) * w.x + MeatFbm(q.xz + offset) * w.y + MeatFbm(q.xy + offset) * w.z;
            }

            float3 MeatMicroNormalOS(float3 p, float3 n, float3 w, float scale, float strength, float base)
            {
                float e = 0.01;
                float dx = MeatTriFbm(p + float3(e, 0.0, 0.0), w, scale, float2(0.0, 0.0)) - base;
                float dy = MeatTriFbm(p + float3(0.0, e, 0.0), w, scale, float2(0.0, 0.0)) - base;
                float dz = MeatTriFbm(p + float3(0.0, 0.0, e), w, scale, float2(0.0, 0.0)) - base;
                float3 grad = float3(dx, dy, dz) / e;
                float3 tangentGrad = grad - n * dot(grad, n);
                return normalize(n - tangentGrad * saturate(_PoreStrength) * 0.012);
            }

            float MeatHeartbeat(float t)
            {
                float phase = frac(t);
                float d1 = (phase - 0.12) / 0.055;
                float d2 = (phase - 0.34) / 0.075;
                return saturate(exp(-d1 * d1) + exp(-d2 * d2) * 0.55);
            }

            float MeatDGGX(float NdotH, float roughness)
            {
                float a = roughness * roughness;
                float a2 = a * a;
                float d = NdotH * NdotH * (a2 - 1.0) + 1.0;
                return a2 / max(PI * d * d, 0.0001);
            }

            float MeatGSchlick(float NdotX, float roughness)
            {
                float r = roughness + 1.0;
                float k = (r * r) * 0.125;
                return NdotX / max(NdotX * (1.0 - k) + k, 0.0001);
            }

            float MeatGSmith(float NdotV, float NdotL, float roughness)
            {
                return MeatGSchlick(NdotV, roughness) * MeatGSchlick(NdotL, roughness);
            }

            float3 MeatFresnel(float cosTheta, float3 F0)
            {
                return F0 + (1.0 - F0) * pow(saturate(1.0 - cosTheta), 5.0);
            }

            float3 MeatSpecular(float3 N, float3 V, Light light, float roughness, float3 F0)
            {
                float3 L = normalize(light.direction);
                float3 H = normalize(V + L);
                float NdotL = saturate(dot(N, L));
                float NdotV = saturate(dot(N, V));
                float NdotH = saturate(dot(N, H));
                float VdotH = saturate(dot(V, H));

                float a = max(roughness, 0.04);
                float D = MeatDGGX(NdotH, a);
                float G = MeatGSmith(NdotV, NdotL, a);
                float3 F = MeatFresnel(VdotH, F0);

                float coatRoughness = max(roughness * 0.4, 0.04);
                float D2 = MeatDGGX(NdotH, coatRoughness);
                float G2 = MeatGSmith(NdotV, NdotL, coatRoughness);
                float3 coat = (D2 * G2 * F) / max(4.0 * NdotV * NdotL, 0.0001) * saturate(_Wetness) * 0.35;

                float3 spec = (D * G * F) / max(4.0 * NdotV * NdotL, 0.0001);
                return (spec + coat) * light.color * light.distanceAttenuation * light.shadowAttenuation * NdotL * _SpecularStrength;
            }

            float3 MeatSubsurface(float3 N, float3 V, Light light, float atten, float thickness, float fatMask, float veinMask, float pulse)
            {
                float3 L = normalize(light.direction);
                float wrap = saturate((dot(N, L) + 0.6) / 1.6);
                float3 H = normalize(L + N * 0.4);
                float back = pow(saturate(dot(V, -H)), _SSSPower);
                float scatter = wrap * 0.4 + back * 0.9;

                float3 scatterColor = lerp(_SSSColor.rgb, _FatColor.rgb * 0.7, saturate(_ScatterTint) * fatMask);
                float boost = 1.0 + pulse * _PulseStrength * (0.2 + veinMask * 0.8);
                return scatterColor * scatter * exp(-thickness * _SSSScale) * light.color * atten * _SSSStrength * boost;
            }

            Varyings vert(Attributes v)
            {
                Varyings o;

                float3 posOS = v.positionOS.xyz;
                float3 worldPos = TransformObjectToWorld(posOS);
                float3 waveDir = normalize(float3(0.3, 1.0, 0.2));

                float phase = dot(worldPos, waveDir) * _VertexWaveScale;
                float travel = phase - _Time.y * _VertexPulseSpeed;
                float ripple = sin(travel) + sin(travel * 2.3 + 1.7) * 0.4;
                float beat = MeatHeartbeat(_Time.y * _PulseSpeed - phase * 0.05);
                float disp = ripple * 0.5 * _VertexPulseAmount + beat * _VertexPulseAmount * 0.6;

                worldPos += waveDir * disp;
                posOS = TransformWorldToObject(worldPos);

                VertexPositionInputs pos = GetVertexPositionInputs(posOS);
                o.positionHCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionOS = posOS;
                o.normalOS = normalize(v.normalOS);
                o.screenPos = ComputeScreenPos(o.positionHCS);
                o.waveTravel = travel;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 nOS = normalize(i.normalOS);
                float3 weights = MeatTriWeights(nOS, _TriplanarSharpness);

                float detail = MeatTriFbm(i.positionOS, weights, _DetailScale, float2(0.0, 0.0));
                float3 triNormalOS = MeatTriNormalOS(i.positionOS, nOS, weights, _TriplanarScale);
                float3 objectNormal = MeatMicroNormalOS(i.positionOS, triNormalOS, weights, _DetailScale, _PoreStrength, detail);
                float3 N = normalize(TransformObjectToWorldNormal(objectNormal));

                float3 waveDir = normalize(float3(0.3, 1.0, 0.2));
                float waveDeriv = 0.5 * _VertexPulseAmount * (cos(i.waveTravel) + 0.92 * cos(i.waveTravel * 2.3 + 1.7));
                float waveSlope = waveDeriv * _VertexWaveScale;
                waveSlope = waveSlope / max(1.0 + waveSlope, 0.001);
                N = normalize(N - waveDir * waveSlope * dot(waveDir, N));

                float3 V = normalize(GetCameraPositionWS() - i.positionWS);
                float NdotV = saturate(dot(N, V));

                float veinNoise = MeatTriFbm(i.positionOS, weights, _VeinScale, float2(0.0, 0.0));
                float veinNoise2 = MeatTriFbm(i.positionOS, weights, _VeinScale * 2.17, float2(7.3, 2.1));
                float ridge = 1.0 - abs(veinNoise * 2.0 - 1.0);
                ridge *= 1.0 - abs(veinNoise2 * 2.0 - 1.0) * 0.45;
                float veinMask = smoothstep(1.0 - _VeinWidth, 1.0, ridge) * _VeinStrength;

                float fatNoise = MeatTriFbm(i.positionOS, weights, _FatScale, float2(13.7, 5.2));
                float fatMask = smoothstep(0.62, 0.86, fatNoise) * _FatStrength;

                float pulseDelay = veinNoise * 0.3 + i.positionOS.y * 0.08;
                float pulse = MeatHeartbeat(_Time.y * _PulseSpeed - pulseDelay);

                float cavity = lerp(1.0, saturate(0.55 + detail * 0.9), _DetailStrength);
                float3 texAlbedo = MeatTriAlbedo(i.positionOS, weights, _TriplanarScale);
                float3 albedo = _BaseColor.rgb * texAlbedo;
                albedo = lerp(albedo, _FatColor.rgb * texAlbedo, fatMask);
                albedo = lerp(albedo, _BloodColor.rgb * texAlbedo, veinMask * (0.45 + pulse * _PulseStrength));
                albedo *= cavity;

                float roughness = saturate(1.0 - _Smoothness);
                roughness = lerp(roughness, roughness * 1.15, veinMask);
                roughness = lerp(roughness, roughness * 0.75, fatMask * saturate(_Wetness));
                roughness = saturate(roughness + (detail - 0.5) * 0.3);
                roughness = lerp(roughness, roughness * (0.72 + pulse * 0.28), veinMask);
                roughness = clamp(roughness, 0.06, 1.0);

                float ior = max(_IOR, 1.01);
                float f0 = (ior - 1.0) / (ior + 1.0);
                f0 = f0 * f0;
                float3 F0 = float3(f0, f0, f0) * lerp(0.75, 1.15, saturate(_Wetness));
                float3 R = reflect(-V, N);

                float thickness = _Thickness * (0.7 + 0.6 * fatMask + 0.4 * veinMask);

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
                float3 mainDiffuse = mainLight.color * mainAtten * (NdotL * 0.8 + wrapped * 0.2);

                float3 color = albedo * (inputData.bakedGI + mainDiffuse);
                color += MeatSpecular(N, V, mainLight, roughness, F0);
                color += MeatSubsurface(N, V, mainLight, mainAtten, thickness, fatMask, veinMask, pulse);

                float3 incidentLight = mainDiffuse;

                #if defined(_ADDITIONAL_LIGHTS)
                uint lightCount = GetAdditionalLightsCount();
                half4 lightShadowMask = half4(1, 1, 1, 1);
                LIGHT_LOOP_BEGIN(lightCount)
                    Light light = GetAdditionalLight(lightIndex, i.positionWS, lightShadowMask);
                    float atten = light.distanceAttenuation * light.shadowAttenuation;
                    float3 L2 = normalize(light.direction);
                    float ndl2 = saturate(dot(N, L2));
                    float wrap2 = saturate((dot(N, L2) + 0.3) / 1.3);
                    float3 diffuse2 = light.color * atten * (ndl2 * 0.8 + wrap2 * 0.2);
                    incidentLight += diffuse2;
                    color += albedo * diffuse2;
                    color += MeatSpecular(N, V, light, roughness, F0);
                    color += MeatSubsurface(N, V, light, atten, thickness, fatMask, veinMask, pulse);
                LIGHT_LOOP_END
                #endif

                float3 ambientSSS = SampleSH(-N) * _SSSColor.rgb * _SSSStrength * 0.25;
                float3 env = GlossyEnvironmentReflection(R, i.positionWS, roughness, 1.0, inputData.normalizedScreenSpaceUV);
                color += ambientSSS;
                color += env * F0 * _SpecularStrength * (0.5 + 0.5 * saturate(_Wetness));

                float heartbeat = veinMask * pulse * _PulseStrength;
                color += _BloodColor.rgb * heartbeat * 0.06 * incidentLight;

                float rim = pow(1.0 - NdotV, 3.5);
                float3 rimGlow = _SSSColor.rgb * rim * _SSSStrength * 0.45 * (0.5 + 0.5 * pulse);
                color += rimGlow * incidentLight;

                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
