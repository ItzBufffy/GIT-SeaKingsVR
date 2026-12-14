Shader "TidalGames/StylizedClouds"
{
    Properties
    {
        [Header(Daytime Clouds)]
        _CloudColor ("Cloud Lit Color", Color) = (1.0, 0.99, 0.96, 1.0)
        _ShadowColor ("Cloud Underside Color", Color) = (0.68, 0.80, 0.95, 1.0)
        _CloudScale ("Cloud Size", Float) = 3.5
        _CloudSpeed ("Wind Speed", Float) = 0.015
        _Coverage ("Cloud Coverage", Range(0.0, 1.0)) = 0.48
        _Softness ("Edge Softness", Range(0.01, 0.5)) = 0.12

        [Header(Night Sky and Stars)]
        _StarVisibility ("Night Sky & Star Visibility", Range(0.0, 1.0)) = 1.0
        _NightSkyTop ("Night Sky Top Color", Color) = (0.03, 0.07, 0.18, 1.0)
        _NightSkyHorizon ("Night Sky Horizon Color", Color) = (0.08, 0.16, 0.34, 1.0)
        _StarDensity ("Star Density", Float) = 85.0
        _StarBrightness ("Star Brightness", Float) = 1.6
        _TwinkleSpeed ("Twinkle Speed", Float) = 2.5
    }

    SubShader
    {
        Tags { "Queue" = "Transparent-100" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Front

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dirWS      : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _CloudColor;
                float4 _ShadowColor;
                float _CloudScale;
                float _CloudSpeed;
                float _Coverage;
                float _Softness;
                float _StarVisibility;
                float4 _NightSkyTop;
                float4 _NightSkyHorizon;
                float _StarDensity;
                float _StarBrightness;
                float _TwinkleSpeed;
            CBUFFER_END

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            float3 Hash33(float3 p)
            {
                p = frac(p * float3(443.897, 441.423, 437.195));
                p += dot(p, p.yxz + 19.19);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash(i);
                float b = Hash(i + float2(1.0, 0.0));
                float c = Hash(i + float2(0.0, 1.0));
                float d = Hash(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float FBM(float2 p)
            {
                float v = 0.0;
                float amp = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    v += amp * Noise(p);
                    p *= 2.05;
                    amp *= 0.5;
                }
                return v;
            }

            float ComputeStars(float3 dir)
            {
                float3 p = dir * _StarDensity;
                float3 cell = floor(p);
                float3 local = frac(p) - 0.5;
                float3 rnd = Hash33(cell);

                if (rnd.x < 0.88) return 0.0;

                float dist = length(local - (rnd - 0.5) * 0.5);
                float starCore = smoothstep(0.14, 0.02, dist);
                float twinkle = 0.65 + 0.35 * sin(_Time.y * _TwinkleSpeed + rnd.y * 62.83);

                return starCore * twinkle * _StarBrightness;
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.dirWS = normalize(input.positionOS.xyz);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 dir = normalize(input.dirWS);
                if (dir.y < -0.05) return half4(0, 0, 0, 0);

                // 1. Rich Midnight Navy Sky Gradient (Replaces pitch-black Procedural Skybox at night)
                float heightGrad = saturate(dir.y * 1.6);
                half3 nightSkyRgb = lerp(_NightSkyHorizon.rgb, _NightSkyTop.rgb, heightGrad);
                float nightAlpha = _StarVisibility;

                // 2. Twinkling Stars on top of the Night Sky
                float horizonFade = smoothstep(0.02, 0.25, dir.y);
                float stars = saturate(ComputeStars(dir)) * _StarVisibility * horizonFade;
                nightSkyRgb = lerp(nightSkyRgb, half3(0.95, 0.98, 1.0), stars);

                // 3. Daytime Clouds
                float cloudAlpha = 0.0;
                half3 cloudRgb = _CloudColor.rgb;
                if (_Coverage > 0.001)
                {
                    float2 cloudUV = (dir.xz / (dir.y + 0.18)) * _CloudScale;
                    cloudUV += float2(_Time.y * _CloudSpeed, _Time.y * _CloudSpeed * 0.4);
                    float n = FBM(cloudUV);
                    float cloudMask = smoothstep(1.0 - _Coverage, (1.0 - _Coverage) + _Softness, n);

                    Light mainLight = GetMainLight();
                    float sunDot = saturate(dot(dir, mainLight.direction) * 0.5 + 0.5);
                    cloudRgb = lerp(_ShadowColor.rgb, _CloudColor.rgb, saturate(cloudMask * 0.7 + sunDot * 0.4));
                    cloudAlpha = cloudMask * horizonFade;
                }

                // 4. Blend Night Sky+Stars and Daytime Clouds seamlessly
                half3 finalRgb = lerp(nightSkyRgb, cloudRgb, cloudAlpha);
                float finalAlpha = max(nightAlpha, cloudAlpha);

                return half4(finalRgb, finalAlpha);
            }
            ENDHLSL
        }
    }
}
