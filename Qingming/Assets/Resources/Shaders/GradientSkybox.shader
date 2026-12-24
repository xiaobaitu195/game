Shader "Qingming/Gradient Skybox"
{
    Properties
    {
        _ZenithColor ("Zenith", Color) = (0.47, 0.58, 0.62, 1)
        _HorizonColor ("Horizon", Color) = (0.94, 0.91, 0.86, 1)
        _GroundColor ("Ground", Color) = (0.96, 0.95, 0.91, 1)
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColor;
                half4 _HorizonColor;
                half4 _GroundColor;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = input.positionOS.xyz;
                return output;
            }

            // 三色渐变，比程序化天空便宜得多
            half4 Frag(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                half up = saturate(direction.y);
                half3 sky = lerp(_HorizonColor.rgb, _ZenithColor.rgb, pow(up, 0.55));
                half below = saturate(-direction.y * 3.0);
                return half4(lerp(sky, _GroundColor.rgb, below), 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
