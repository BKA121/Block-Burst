// Shader toon gọn cho URP, thay shader gốc (không dùng được).
// Dùng lại đúng các màu đã lưu trong material: _BaseColor, _HColor, _SColor.
Shader "BlockBurst/Toon"
{
    Properties
    {
        [MainTexture] _BaseMap ("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor ("Color", Color) = (1,1,1,1)
        _HColor ("Highlight Color", Color) = (1,1,1,1)
        _SColor ("Shadow Color", Color) = (0.5,0.5,0.5,1)
        _RampThreshold ("Ramp Threshold", Range(0,1)) = 0.7
        _RampSmoothing ("Ramp Smoothing", Range(0.001,1)) = 1
        _Ambient ("Ambient", Range(0,1)) = 0.22
        [HideInInspector] _SrcBlend ("Src", Float) = 1
        [HideInInspector] _DstBlend ("Dst", Float) = 0
        [HideInInspector] _ZWrite ("ZWrite", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _HColor;
                half4 _SColor;
                half _RampThreshold;
                half _RampSmoothing;
                half _Ambient;
            CBUFFER_END

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                half3 normal = normalize(input.normalWS);
                Light light = GetMainLight();
                half wrapped = dot(normal, light.direction) * 0.5 + 0.5;
                half ramp = smoothstep(_RampThreshold - _RampSmoothing * 0.5,
                                       _RampThreshold + _RampSmoothing * 0.5, wrapped);
                half3 shade = lerp(_SColor.rgb, _HColor.rgb, ramp);
                half3 color = albedo.rgb * (shade * (1.0 - _Ambient * 0.5) + SampleSH(normal) * _Ambient);
                return half4(color, albedo.a);
            }
            ENDHLSL
        }
    }
}
