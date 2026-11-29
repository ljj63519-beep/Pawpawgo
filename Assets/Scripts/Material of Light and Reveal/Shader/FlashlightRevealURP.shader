Shader "Custom/FlashlightRevealURP"
{
    Properties
    {
        [Header(Base Properties)]
        _MainTex ("Base Texture (RGB)", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)

        [Header(PBR Maps)]
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _Metallic ("Metallic", Range(0, 1)) = 0.0
        _Smoothness ("Smoothness", Range(0, 1)) = 0.5

        [Header(Emission)]
        [HDR] _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)
        _EmissionMap ("Emission Map", 2D) = "white" {}

        [Header(Cutout Settings)]
        [Toggle] _AlphaCutout ("Enable Cutout", Float) = 1
        [Toggle] _InvertMask ("Invert Mask", Float) = 0
        _Cutoff ("Cutoff Threshold", Range(0, 1)) = 0.1
    }

    SubShader
    {
        Tags
        {
            "RenderType"="TransparentCutout"
            "Queue"="AlphaTest"
            "RenderPipeline"="UniversalPipeline"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS   : POSITION;
                float3 normalOS     : NORMAL;
                float4 tangentOS    : TANGENT;
                float2 uv           : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS   : SV_POSITION;
                float3 positionWS   : TEXCOORD0;
                float2 uv           : TEXCOORD1;
                float4 positionNDC  : TEXCOORD2;   // [新增] 用来算屏幕 UV
            };

            TEXTURE2D(_MainTex);          SAMPLER(sampler_MainTex);
            TEXTURE2D(_EmissionMap);      SAMPLER(sampler_EmissionMap);
            TEXTURE2D(_FOV_Map);          SAMPLER(sampler_FOV_Map);

            float4x4 _FOV_WorldToUV;

            // [新增] 鼠标圆圈：由 ViewCast 每帧写入的全局变量，不能放进 CBUFFER
            float4 _CursorScreenUV;       // xy = 鼠标屏幕UV(0-1)，zw = 屏幕像素宽高
            float  _CursorScreenRadius;   // 圆半径（屏幕像素）
            float  _CursorEdgeSoftness;   // 边缘柔和（屏幕像素）
            float  _CursorRevealEnabled;  // 0 / 1

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _BaseColor;
                float4 _EmissionColor;
                float _Metallic;
                float _Smoothness;
                float _AlphaCutout;
                float _InvertMask;
                float _Cutoff;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = vertexInput.positionCS;
                output.positionWS = vertexInput.positionWS;
                output.positionNDC = vertexInput.positionNDC;   // [新增]
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // 1. 采样基础贴图与颜色
                half4 mainTexColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * _BaseColor;

                // 2. 手电筒遮罩：世界坐标 -> FOV Mask 的 UV
                float4 clipPos = mul(_FOV_WorldToUV, float4(input.positionWS, 1.0));
                float2 fovUV = clipPos.xy / clipPos.w;

                #if UNITY_UV_STARTS_AT_TOP
                fovUV.y = 1.0 - fovUV.y;
                #endif

                half maskVal = 0.0;
                if (fovUV.x >= 0.0 && fovUV.x <= 1.0 && fovUV.y >= 0.0 && fovUV.y <= 1.0)
                {
                    maskVal = SAMPLE_TEXTURE2D(_FOV_Map, sampler_FOV_Map, fovUV).r;
                }

                // 3. [新增] 鼠标圆圈：该像素离鼠标的屏幕距离小于半径就算"被照到"
                half cursorMask = 0.0;
                if (_CursorRevealEnabled > 0.5)
                {
                    float2 screenUV = input.positionNDC.xy / input.positionNDC.w;

                    // C# 没传屏幕尺寸时退回用当前渲染尺寸
                    float2 screenSize = (_CursorScreenUV.z > 1.0)
                        ? _CursorScreenUV.zw
                        : _ScreenParams.xy;

                    float distPx = length((screenUV - _CursorScreenUV.xy) * screenSize);
                    float inner = _CursorScreenRadius - max(_CursorEdgeSoftness, 0.001);
                    cursorMask = 1.0 - smoothstep(inner, _CursorScreenRadius, distPx);
                }

                // 手电筒和鼠标圆圈任意一个照到，都算被照到
                maskVal = max(maskVal, cursorMask);

                // 4. 裁切/隐藏逻辑
                if (_AlphaCutout > 0.5)
                {
                    // _InvertMask = 0: 照到显示，未照到隐藏
                    // _InvertMask = 1: 照到隐藏，未照到显示
                    half effectiveMask = (_InvertMask > 0.5) ? (1.0 - maskVal) : maskVal;
                    clip(effectiveMask - _Cutoff);
                }

                // 5. 光照计算
                half3 emission = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, input.uv).rgb * _EmissionColor.rgb;
                Light mainLight = GetMainLight();
                half NdotL = saturate(dot(float3(0, 1, 0), mainLight.direction));
                half3 finalColor = mainTexColor.rgb * (mainLight.color * NdotL + half3(0.2, 0.2, 0.2)) + emission;

                return half4(finalColor, mainTexColor.a);
            }
            ENDHLSL
        }
    }
}
