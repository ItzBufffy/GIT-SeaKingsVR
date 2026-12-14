Shader "TidalGames/SeaKingsWater"
{
    Properties
    {
        [Header(Foam PNG Texture)]
        _WaterTex ("Foam Texture (PNG)", 2D) = "black" {}
        _LineCutoff ("Line Visibility Cutoff", Range(0.01, 0.99)) = 0.25

        [Header(Foam Distance Fade)]
        _FoamMaxDist ("Foam Visible Distance", Float) = 65.0
        _FoamFadeLength ("Foam Fade Smoothness", Float) = 25.0

        [Header(Video 2 Breathing Wave Cycle)]
        _FoamPulseSpeed ("Foam Tide Pulse Speed", Float) = 0.65
        _FoamPulseMin ("Min Foam Opacity on Swells", Range(0.0, 1.0)) = 0.25

        [Header(Layer 1 Foreground Foam)]
        _TopFoamColor ("Top Foam Color", Color) = (0.72, 0.96, 1.0, 0.95)
        _TopScale ("Top Layer Scale", Float) = 0.03
        _TopSwaySpeed ("Top Sway Speed", Float) = 0.75
        _TopSwayDistance ("Top Sway Distance", Range(0, 0.15)) = 0.02

        [Header(Layer 2 Desynced Under Layer)]
        _UnderFoamColor ("Under Layer Color", Color) = (0.04, 0.36, 0.75, 0.8)
        _UnderScale ("Under Layer Scale", Float) = 0.025
        _UnderSwaySpeed ("Under Sway Speed", Float) = 0.52
        _UnderSwayDistance ("Under Sway Distance", Range(0, 0.15)) = 0.025
        _PhaseOffset ("Desync Phase Offset", Float) = 2.1

        [Header(Ocean Water Base Colors)]
        _ShallowColor ("Shallow Turquoise Color", Color) = (0.08, 0.68, 0.90, 0.82)
        _DeepColor ("Deep Cobalt Color", Color) = (0.03, 0.38, 0.76, 0.98)
        _DepthFade ("Depth Fade Distance", Float) = 4.2

        [Header(Video 2 Smooth Beach and Pier Foam)]
        _ShoreFoamColor ("Shoreline Foam Color", Color) = (0.94, 0.99, 1.0, 0.96)
        _FoamDistance ("Shoreline Foam Width", Float) = 0.55
        _ShoreWashSpeed ("Beach Wash Speed", Float) = 1.2
        _ShoreWashAmount ("Beach Wash Distance", Range(0, 0.5)) = 0.15

        [Header(Player Impact Crater)]
        _CraterData ("Crater Data (X, Z, Depth, Radius)", Vector) = (0, 0, 0, 2.5)

        [Header(3D Wave Settings)]
        _WaveSpeed ("Wave Speed", Float) = 1.2
        _WaveHeight ("Wave Height", Float) = 0.65
        _WaveFrequency ("Wave Frequency", Float) = 0.18
        _SpecularPower ("Sun Glint Tightness", Float) = 64.0
        _SpecularStrength ("Sun Glint Strength", Range(0, 1)) = 0.08
    }

    SubShader
    {
        Tags 
        { 
            "RenderType" = "Transparent" 
            "Queue" = "Transparent" 
            "RenderPipeline" = "UniversalPipeline" 
        }

        Pass
        {
            Name "ForwardLit"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                float4 screenPos   : TEXCOORD1;
                float3 waveNormal  : TEXCOORD2;
                float craterRim    : TEXCOORD3;
                float waveY        : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_WaterTex);
            SAMPLER(sampler_WaterTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _WaterTex_ST;
                float _LineCutoff;
                float _FoamMaxDist;
                float _FoamFadeLength;
                float _FoamPulseSpeed;
                float _FoamPulseMin;
                float4 _TopFoamColor;
                float _TopScale;
                float _TopSwaySpeed;
                float _TopSwayDistance;
                float4 _UnderFoamColor;
                float _UnderScale;
                float _UnderSwaySpeed;
                float _UnderSwayDistance;
                float _PhaseOffset;
                float4 _ShallowColor;
                float4 _DeepColor;
                float _DepthFade;
                float4 _ShoreFoamColor;
                float _FoamDistance;
                float _ShoreWashSpeed;
                float _ShoreWashAmount;
                float4 _CraterData;
                float _WaveSpeed;
                float _WaveHeight;
                float _WaveFrequency;
                float _SpecularPower;
                float _SpecularStrength;
            CBUFFER_END

            float SampleFoamMask(float2 uv)
            {
                half4 tex = SAMPLE_TEXTURE2D(_WaterTex, sampler_WaterTex, uv);
                float brightness = max(tex.r, max(tex.g, tex.b)) * tex.a;
                return step(_LineCutoff, brightness);
            }

            float CalculateWaveHeight(float2 worldXZ, float time, out float3 outNormal)
            {
                float freq1 = _WaveFrequency;
                float freq2 = _WaveFrequency * 1.6;
                float speed1 = time * _WaveSpeed;
                float speed2 = time * _WaveSpeed * 1.3;

                float phase1 = (worldXZ.x * 0.8 + worldXZ.y * 0.6) * freq1 + speed1;
                float phase2 = (worldXZ.x * -0.5 + worldXZ.y * 0.86) * freq2 + speed2;

                float h1 = sin(phase1) * _WaveHeight;
                float h2 = sin(phase2) * (_WaveHeight * 0.5);

                float dHdX = cos(phase1) * 0.8 * freq1 * _WaveHeight 
                           + cos(phase2) * -0.5 * freq2 * (_WaveHeight * 0.5);
                float dHdZ = cos(phase1) * 0.6 * freq1 * _WaveHeight 
                           + cos(phase2) * 0.86 * freq2 * (_WaveHeight * 0.5);

                outNormal = normalize(float3(-dHdX, 1.0, -dHdZ));
                return h1 + h2;
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 worldPos = TransformObjectToWorld(input.positionOS.xyz);
                float3 waveNormal;
                float currentWaveY = CalculateWaveHeight(worldPos.xz, _Time.y, waveNormal);
                worldPos.y += currentWaveY;

                // 3D Bowl Crater + Raised Outer Lip when player drops in
                float craterRim = 0.0;
                float craterDepth = _CraterData.z;
                float craterRadius = max(0.1, _CraterData.w);

                if (craterDepth > 0.001)
                {
                    float dist = distance(worldPos.xz, _CraterData.xy);
                    float normDist = dist / craterRadius;

                    if (normDist < 1.5)
                    {
                        float bowl = cos(saturate(normDist / 0.85) * 1.570796) * craterDepth;
                        float lip = sin(saturate((normDist - 0.7) / 0.7) * 3.14159) * (craterDepth * 0.35);
                        worldPos.y += (-bowl + lip);
                        craterRim = saturate(lip * 3.0);
                    }
                }

                output.positionWS = worldPos;
                output.positionCS = TransformWorldToHClip(worldPos);
                output.screenPos = ComputeScreenPos(output.positionCS);
                output.waveNormal = waveNormal;
                output.craterRim = craterRim;
                output.waveY = currentWaveY;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                // 1. Scene Depth: Shallow Turquoise -> Deep Cobalt Gradient (with Sky Depth Guard!)
                float2 screenUV = input.screenPos.xy / input.screenPos.w;
                float rawDepth = SampleSceneDepth(screenUV);
                float sceneEyeDepth = LinearEyeDepth(rawDepth, _ZBufferParams);
                float waterEyeDepth = input.screenPos.w;

                #if UNITY_REVERSED_Z
                    bool isSky = rawDepth <= 0.0001;
                #else
                    bool isSky = rawDepth >= 0.9999;
                #endif

                float depthDiff = isSky ? 999.0 : max(0.0, sceneEyeDepth - waterEyeDepth);

                float depthFactor = saturate(depthDiff / _DepthFade);
                half4 waterColor = lerp(_ShallowColor, _DeepColor, depthFactor);

                // Highlight wave crests and darken troughs so 3D rolling swells stand out clearly
                float waveCrestFactor = saturate((input.waveY / max(0.01, _WaveHeight * 1.5)) * 0.5 + 0.5);
                waterColor.rgb = lerp(waterColor.rgb * 0.85, waterColor.rgb * 1.18, waveCrestFactor);

                // 2. Distance Fade + Video 2 Breathing Swell Cycle
                float distToCam = distance(input.positionWS.xz, _WorldSpaceCameraPos.xz);
                float distanceFade = 1.0 - smoothstep(_FoamMaxDist, _FoamMaxDist + max(0.1, _FoamFadeLength), distToCam);

                float wavePulse = 0.5 + 0.5 * sin((input.positionWS.x * 0.06 + input.positionWS.z * 0.05) - _Time.y * _FoamPulseSpeed);
                float foamPulseAlpha = lerp(_FoamPulseMin, 1.0, wavePulse);

                if (distanceFade > 0.001)
                {
                    float2 swayDir = float2(0.85, 0.52);

                    // Layer 2 (Darker Desynced Under-Layer)
                    float underWave = sin(_Time.y * _UnderSwaySpeed + _PhaseOffset) * _UnderSwayDistance;
float2 underUV = (input.positionWS.xz * _UnderScale) + float2(0.37, 0.61) + (swayDir * underWave);
float underMask = SampleFoamMask(underUV) * distanceFade * foamPulseAlpha;
waterColor.rgb = lerp(waterColor.rgb, _UnderFoamColor.rgb, underMask * _UnderFoamColor.a);
// Layer 1 (Bright Top Layer)
float topWave = sin(_Time.y * _TopSwaySpeed) * _TopSwayDistance;
float2 topUV = (input.positionWS.xz * _TopScale) + (swayDir * topWave);
float topMask = SampleFoamMask(topUV) * distanceFade * foamPulseAlpha;
waterColor.rgb = lerp(waterColor.rgb, _TopFoamColor.rgb, topMask * _TopFoamColor.a);
}
// 3. White Foam Lip Around the Player Impact Crater Rim
if (input.craterRim > 0.01)
{
float rimFoam = step(0.35, input.craterRim);
waterColor.rgb = lerp(waterColor.rgb, _ShoreFoamColor.rgb, rimFoam * 0.9);
}
// 4. Subtle Sun Glint
Light mainLight = GetMainLight();
float3 viewDir = normalize(GetWorldSpaceViewDir(input.positionWS));
float3 halfVec = normalize(mainLight.direction + viewDir);
float spec = pow(max(0.0, dot(normalize(input.waveNormal), halfVec)), _SpecularPower);
waterColor.rgb += mainLight.color * spec * _SpecularStrength;
// 5. Video 2 Thick, Smooth Beach & Pier Post Foam Band
float gentleWash = sin(_Time.y * _ShoreWashSpeed + (input.positionWS.x + input.positionWS.z) * 0.15) * _ShoreWashAmount;
float effectiveShoreWidth = max(0.05, _FoamDistance + gentleWash);
float shoreFoam = 1.0 - smoothstep(effectiveShoreWidth * 0.82, effectiveShoreWidth, depthDiff);
waterColor = lerp(waterColor, _ShoreFoamColor, shoreFoam * _ShoreFoamColor.a);
return waterColor;
}
ENDHLSL
}
}
}