Shader "CG/Final/Cold Water Blinn Rim Flow"
{
    Properties
    {
        [MainTexture] _BaseMap("Water Texture", 2D) = "white" {}
        [MainColor] _BaseColor("Water Tint", Color) = (0.46, 0.71, 0.85, 1)
        _FlowA("First Flow", Vector) = (0.03, 0.08, 0, 0)
        _FlowB("Second Flow", Vector) = (-0.06, 0.025, 0, 0)
        _Shininess("Shininess", Range(8, 128)) = 48
        _RimColor("Rim Tint", Color) = (0.12, 0.32, 0.50, 1)
        [HideInInspector] _RippleOrigin("Ripple Origin", Vector) = (0, 0, 0, 0)
        [HideInInspector] _RippleParameters("Ripple Parameters", Vector) = (18, 5, 1.1, 0)
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off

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
                float4 _FlowA;
                float4 _FlowB;
                half _Shininess;
                half4 _RimColor;
                float4 _RippleOrigin;
                float4 _RippleParameters;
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

            half3 ShadeLight(Light light, half3 normal, half3 view, half3 albedo)
            {
                half diffuse = saturate(dot(normal, light.direction));
                half3 halfway = SafeNormalize(light.direction + view);
                half specular = pow(saturate(dot(normal, halfway)), _Shininess) * step(0.001h, diffuse);
                return light.color * light.distanceAttenuation * (albedo * diffuse + specular * 0.45h);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float t = _Time.y;
                half3 layerA = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv - t * _FlowA.xy).rgb;
                half3 layerB = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv * 1.27 - t * _FlowB.xy).rgb;
                half3 albedo = lerp(layerA, layerB, 0.4h) * _BaseColor.rgb;

                float2 outward = input.positionWS.xz - _RippleOrigin.xz;
                float distanceToImpact = length(outward);
                float phase = _RippleParameters.x * distanceToImpact - _RippleParameters.y * t;
                half strength = (1.0 - smoothstep(0.0, _RippleParameters.z, distanceToImpact)) * _RippleParameters.w;
                half crest = smoothstep(0.42h, 0.97h, sin(phase)) * strength;
                half3 normal = normalize(input.normalWS);
                normal.xz -= outward / max(distanceToImpact, 0.001) * (0.11h * cos(phase) * strength);
                normal = normalize(normal);
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);

                half3 color = albedo * 0.48h + ShadeLight(GetMainLight(), normal, view, albedo);
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                #if USE_CLUSTER_LIGHT_LOOP
                UNITY_LOOP for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
                {
                    color += ShadeLight(GetAdditionalLight(lightIndex, input.positionWS), normal, view, albedo);
                }
                #endif
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    color += ShadeLight(GetAdditionalLight(lightIndex, input.positionWS), normal, view, albedo);
                LIGHT_LOOP_END

                half rim = pow(1.0h - saturate(dot(normal, view)), 3.0h);
                color += _RimColor.rgb * (0.42h * rim + 0.32h * crest);
                return half4(color, _BaseColor.a);
            }
            ENDHLSL
        }
    }
}
