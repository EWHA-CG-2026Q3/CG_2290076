Shader "CG/Final/Toon Lava Flow"
{
    Properties
    {
        [MainTexture] _BaseMap("Lava Texture", 2D) = "white" {}
        [MainColor] _BaseColor("Lava Tint", Color) = (1, 0.65, 0.32, 1)
        [IntRange] _ToonBands("Diffuse Bands", Range(2, 6)) = 3
        _Flow("Flow Direction and Speed", Vector) = (0.034, -0.019, 0, 0)
        _Warp("Flow Distortion", Range(0, 0.16)) = 0.058
        _GlowThreshold("Crack Glow Threshold", Range(0, 1)) = 0.43
        [HDR] _EmissionColor("Crack Glow", Color) = (3.8, 1.35, 0.23, 1)
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _ToonBands;
                float4 _Flow;
                float _Warp;
                half _GlowThreshold;
                half4 _EmissionColor;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half3 ToonDiffuse(Light light, half3 normal, half bands)
            {
                half nDotL = saturate(dot(normal, light.direction));
                half level = min(floor(nDotL * bands), bands - 1.0h) / (bands - 1.0h);
                return light.color * (light.distanceAttenuation * level);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float t = _Time.y;
                float2 drift = _Flow.xy * t;
                half2 warp = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv * 0.81 + drift.yx * 0.64).rg - 0.5h;
                float2 lavaUV = input.uv - drift + warp * _Warp;
                half3 lava = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, lavaUV).rgb;
                half3 normal = normalize(input.normalWS);
                half bands = max(2.0h, round(_ToonBands));
                half3 lighting = 0.36h + ToonDiffuse(GetMainLight(), normal, bands);

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                #if USE_CLUSTER_LIGHT_LOOP
                UNITY_LOOP for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
                {
                    lighting += ToonDiffuse(GetAdditionalLight(lightIndex, input.positionWS), normal, bands);
                }
                #endif
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    lighting += ToonDiffuse(GetAdditionalLight(lightIndex, input.positionWS), normal, bands);
                LIGHT_LOOP_END

                half heat = dot(lava, half3(0.40h, 0.50h, 0.10h));
                half cracks = smoothstep(_GlowThreshold, _GlowThreshold + 0.24h, heat);
                half pulse = 0.86h + 0.14h * sin(1.55 * t + 6.4 * warp.x);
                half3 color = lava * _BaseColor.rgb * lighting + _EmissionColor.rgb * cracks * pulse;
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
