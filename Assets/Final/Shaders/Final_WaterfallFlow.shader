Shader "CG/Final/Waterfall Flow"
{
    Properties
    {
        _WaterColor("Water", Color) = (0.25, 0.57, 0.72, 0.55)
        _StreakColor("Streaks", Color) = (0.76, 0.91, 1, 0.82)
        _FlowSpeed("Flow Speed", Float) = 0.65
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _WaterColor;
                half4 _StreakColor;
                float _FlowSpeed;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float u = input.uv.x;
                float v = input.uv.y - _Time.y * _FlowSpeed;
                float threads = sin(107 * u + sin(7 * v)) * sin(61 * u - 4 * v);
                float drops = sin(21 * v + 19 * u + sin(37 * u));
                half streak = smoothstep(0.20, 0.88, threads * 0.72 + drops * 0.28);
                half4 color = lerp(_WaterColor, _StreakColor, streak);
                color.a *= smoothstep(0, 0.06, min(u, 1 - u));
                return color;
            }
            ENDHLSL
        }
    }
}
