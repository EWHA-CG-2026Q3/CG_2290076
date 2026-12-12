Shader "CG/Final/Hourglass Glass"
{
    Properties
    {
        _BaseMap("Glass Detail", 2D) = "white" {}
        [Normal] _BumpMap("Glass Normal", 2D) = "bump" {}
        _OcclusionMap("Occlusion", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+5" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_OcclusionMap); SAMPLER(sampler_OcclusionMap);

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 tangentWS : TEXCOORD2;
                float2 uv : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.tangentWS = half4(TransformObjectToWorldDir(input.tangentOS.xyz),
                    input.tangentOS.w * GetOddNegativeScale());
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normalWS);
                half3 tangent = normalize(input.tangentWS.xyz);
                half3 bitangent = cross(normal, tangent) * input.tangentWS.w;
                half3 detail = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv), 0.12h);
                normal = normalize(tangent * detail.x + bitangent * detail.y + normal * detail.z);
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half rim = pow(1.0h - saturate(dot(normal, view)), 2.35h);
                // Two broad highlights suggest light reflected by the curved glass.
                half3 reflected = reflect(-view, normal);
                half strip = pow(saturate(dot(reflected, normalize(half3(-0.65h, 0.22h, -0.73h)))), 19.0h);
                half opposing = pow(saturate(dot(reflected, normalize(half3(0.70h, 0.12h, -0.69h)))), 27.0h);
                half glint = saturate(strip + 0.65h * opposing);
                half3 tint = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                half ao = SAMPLE_TEXTURE2D(_OcclusionMap, sampler_OcclusionMap, input.uv).g;
                half3 color = lerp(half3(0.80h, 0.91h, 1), tint, 0.10h) * (0.85h + 0.15h * ao + glint * 0.72h);
                return half4(color, saturate(0.038h + 0.46h * rim + 0.55h * glint));
            }
            ENDHLSL
        }
    }
}
