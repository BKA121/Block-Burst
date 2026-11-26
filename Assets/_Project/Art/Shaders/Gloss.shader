// Bề mặt nhựa bóng, mịn cho block và mũi tên.
// Màu mặt trước và màu thành bên tách riêng; điểm sáng dùng hai đèn giả nên luôn đều.
Shader "BlockBurst/Gloss"
{
    Properties
    {
        [MainColor] _BaseColor ("Face Color", Color) = (1,0.6,0.1,1)
        _SideColor ("Side Color", Color) = (0.8,0.3,0,1)
        _SpecStrength ("Gloss Strength", Range(0,1)) = 0.75
        _SpecPower ("Gloss Sharpness", Range(4,200)) = 70
        _RimStrength ("Rim Light", Range(0,1)) = 0.35
        _Flash ("Flash", Range(0,1)) = 0

        [Header(Energy driven by code)]
        _EnergyColor ("Energy Color", Color) = (1,1,1,1)
        _EnergyOrigin ("Energy Origin (world)", Vector) = (0,0,0,0)
        _EnergyRadius ("Energy Radius", Float) = 0
        _EnergyAmount ("Energy Amount", Range(0,2)) = 0
        _Glow ("Glow", Range(0,2)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _SideColor;
                half _SpecStrength;
                half _SpecPower;
                half _RimStrength;
                half _Flash;
                half4 _EnergyColor;
                float4 _EnergyOrigin;
                float _EnergyRadius;
                half _EnergyAmount;
                half _Glow;
            CBUFFER_END

            #include "BlockEnergy.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half3 n = normalize(input.normalWS);
                half3 v = normalize(GetWorldSpaceViewDir(input.positionWS));

                // Mặt trước (hướng -Z) giữ màu chính, càng quay sang bên càng đậm.
                half facing = saturate(-n.z);
                half3 color = lerp(_SideColor.rgb, _BaseColor.rgb, smoothstep(0.1, 0.92, facing));
                color *= lerp(0.9, 1.06, saturate(n.y * 0.5 + 0.5));

                half3 key = normalize(half3(-0.55, 0.72, -0.42));
                half3 fill = normalize(half3(0.75, 0.55, -0.36));
                half spec = pow(saturate(dot(n, normalize(key + v))), _SpecPower)
                          + pow(saturate(dot(n, normalize(fill + v))), _SpecPower * 2.2) * 0.8;
                color += saturate(spec) * _SpecStrength;

                half rim = pow(1.0 - saturate(dot(n, v)), 3.0);
                color += _BaseColor.rgb * rim * _RimStrength;

                if (_EnergyAmount > 0.001) color = Energy(color, input.positionWS.xy);
                color += _EnergyColor.rgb * _Glow;
                color = lerp(color, half3(1,1,1), _Flash);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
