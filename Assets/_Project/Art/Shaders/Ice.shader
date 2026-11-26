// Lớp bọc trong suốt ngoài block: băng, hoặc chỉ vết nứt (đặt độ đục của hai màu bằng 0).
// Nhận cùng các tham số năng lượng với thân block, cộng thêm độ nứt _Crack.
Shader "BlockBurst/Ice"
{
    Properties
    {
        [MainColor] _BaseColor ("Face Color (alpha = độ đục mặt trước)", Color) = (0.75,0.92,1,0.38)
        _SideColor ("Edge Color (alpha = độ đục mép)", Color) = (0.45,0.72,1,0.9)
        _CrackColor ("Crack Color", Color) = (1,1,1,1)
        _CrackDensity ("Crack Density", Range(0.5,4)) = 1.6
        _CrackWidth ("Crack Width", Range(0.01,0.2)) = 0.07
        _Frost ("Frost", Range(0,1)) = 0.35
        _Shine ("Shine", Range(0,1)) = 0.6
        _Crack ("Crack driven by code", Range(0,1)) = 0
        _Flash ("Flash", Range(0,1)) = 0

        [Header(Energy driven by code)]
        _EnergyColor ("Energy Color", Color) = (1,1,1,1)
        _EnergyOrigin ("Energy Origin (world)", Vector) = (0,0,0,0)
        _EnergyRadius ("Energy Radius", Float) = 0
        _EnergyAmount ("Energy Amount", Range(0,2)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _SideColor;
                half4 _CrackColor;
                half _CrackDensity;
                half _CrackWidth;
                half _Frost;
                half _Shine;
                half _Crack;
                half _Flash;
                half4 _EnergyColor;
                float4 _EnergyOrigin;
                float _EnergyRadius;
                half _EnergyAmount;
            CBUFFER_END

            #include "BlockEnergy.hlsl"

            // Đường nứt là ranh giới giữa các mảng Voronoi.
            half CrackLines(float2 p)
            {
                float2 cell = floor(p);
                float2 inside = frac(p);
                float nearest = 8.0;
                float second = 8.0;
                for (int y = -1; y <= 1; y++)
                for (int x = -1; x <= 1; x++)
                {
                    float2 offset = float2(x, y);
                    float2 seed = float2(Hash(cell + offset), Hash(cell + offset + 17.3));
                    float d = length(offset + seed - inside);
                    if (d < nearest)
                    {
                        second = nearest;
                        nearest = d;
                    }
                    else second = min(second, d);
                }
                return 1.0 - smoothstep(0.0, _CrackWidth, second - nearest);
            }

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
                // Tọa độ gắn với block: vết nứt và sương không trôi khi block nén giãn.
                float2 surface : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                float2 scale = float2(length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20)),
                                      length(float3(UNITY_MATRIX_M._m01, UNITY_MATRIX_M._m11, UNITY_MATRIX_M._m21)));
                output.surface = input.positionOS.xy * scale;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half3 n = normalize(input.normalWS);
                half3 v = normalize(GetWorldSpaceViewDir(input.positionWS));

                // Mặt trước trong, càng ra mép càng đục.
                half facing = smoothstep(0.35, 0.98, saturate(-n.z));
                half4 color = lerp(_SideColor, _BaseColor, facing);

                half frost = Noise(input.surface * 3.1) * 0.65 + Noise(input.surface * 8.0) * 0.35;
                half frosting = smoothstep(0.55, 0.95, frost) * _Frost * step(0.001, _BaseColor.a);
                color.rgb = lerp(color.rgb, half3(1,1,1), frosting);
                color.a = saturate(color.a + frosting * 0.6);

                // Hai vệt sáng chéo trên mặt băng.
                float diagonal = input.surface.x + input.surface.y * 0.9;
                half band = (1.0 - smoothstep(0.0, 0.14, abs(diagonal - 0.35)))
                          + (1.0 - smoothstep(0.0, 0.06, abs(diagonal - 0.08)));
                half3 key = normalize(half3(-0.55, 0.72, -0.42));
                half spec = pow(saturate(dot(n, normalize(key + v))), 60.0);
                half shine = saturate(band * 0.55 + spec) * _Shine * step(0.001, _BaseColor.a);
                color.rgb += shine;
                color.a = saturate(color.a + shine * 0.7);

                if (_Crack > 0.001)
                {
                    half crack = CrackLines(input.surface * _CrackDensity + 3.7) * saturate(_Crack) * saturate(-n.z * 2.0);
                    color.rgb = lerp(color.rgb, _CrackColor.rgb, crack);
                    color.a = max(color.a, crack * _CrackColor.a);
                }

                if (_EnergyAmount > 0.001)
                {
                    half3 lit = Energy(color.rgb, input.positionWS.xy);
                    color.a = saturate(color.a + dot(abs(lit - color.rgb), half3(0.6, 0.6, 0.6)));
                    color.rgb = lit;
                }

                half flash = _Flash * step(0.001, _BaseColor.a);
                color.rgb = lerp(color.rgb, half3(1,1,1), flash);
                color.a = saturate(color.a + flash * 0.4);
                return color;
            }
            ENDHLSL
        }
    }
}
