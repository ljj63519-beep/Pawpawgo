Shader "Hidden/FOVMaskDebug"
{
    Properties
    {
        _MainTex ("Base Texture", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "FOVMaskDebug"
            Tags { "LightMode" = "UniversalForward" }

            Cull Off
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM

            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            TEXTURE2D(_FOV_Map);
            SAMPLER(sampler_FOV_Map);

            float4x4 _FOV_WorldToUV;

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _BaseColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;

                VertexPositionInputs positionInputs =
                    GetVertexPositionInputs(input.positionOS.xyz);

                output.positionCS = positionInputs.positionCS;
                output.positionWS = positionInputs.positionWS;
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);

                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float4 fovCoord = mul(
                    _FOV_WorldToUV,
                    float4(input.positionWS, 1.0)
                );

                // 无法投影到有效区域时显示洋红色
                if (fovCoord.w <= 0.00001)
                {
                    return half4(1, 0, 1, 1);
                }

                float2 fovUV = fovCoord.xy / fovCoord.w;

                if (
                    fovUV.x < 0.0 || fovUV.x > 1.0 ||
                    fovUV.y < 0.0 || fovUV.y > 1.0
                )
                {
                    return half4(1, 0, 1, 1);
                }

                half maskValue = SAMPLE_TEXTURE2D(
                    _FOV_Map,
                    sampler_FOV_Map,
                    fovUV
                ).r;

                // 白色 = Mask 白区；黑色 = Mask 黑区
                return half4(maskValue, maskValue, maskValue, 1);
            }

            ENDHLSL
        }
    }

    FallBack Off
}