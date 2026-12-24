Shader "Qingming/Cloud Sea"
{
    Properties
    {
        _Color ("Cloud Color", Color) = (0.96, 0.95, 0.91, 1)
        _NoiseTex ("Local Noise", 2D) = "white" {}
        _Opacity ("Opacity", Range(0, 1)) = 0.15
        _DepthFade ("Depth Fade (m)", Float) = 6
        _Tiling ("World Tiling", Float) = 0.006
        _Seed ("Layer Seed", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Pass
        {
            Name "CloudUnlit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Back
            ZWrite Off
            ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_NoiseTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _NoiseTex_ST;
                half4 _Color;
                half _Opacity;
                float _DepthFade;
                float _Tiling;
                float _Seed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 screenPos : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half fogFactor : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.screenPos = ComputeScreenPos(output.positionCS);
                output.uv = input.uv;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            // 双层噪声异速滚动 + 边缘羽化 + 深度羽化，避免与地形相交出硬边
            half4 Frag(Varyings input) : SV_Target
            {
                float2 worldUv = input.positionWS.xz * _Tiling + _Seed;
                float noiseA = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex,
                    worldUv + _Time.y * float2(0.0022, 0.0012)).r;
                float noiseB = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex,
                    worldUv * 1.73 + float2(0.31, 0.67) + _Time.y * float2(-0.0011, 0.0018)).r;
                half density = smoothstep(0.28, 0.76, noiseA * 0.65 + noiseB * 0.35);
                float edgeDistance = min(min(input.uv.x, 1.0 - input.uv.x), min(input.uv.y, 1.0 - input.uv.y));
                half edgeFade = smoothstep(0.0, 0.16, edgeDistance);
                float2 screenUv = input.screenPos.xy / max(input.screenPos.w, 1e-5);
                float sceneDepth = LinearEyeDepth(SampleSceneDepth(screenUv), _ZBufferParams);
                half depthFade = saturate((sceneDepth - input.screenPos.w) / _DepthFade);
                half alpha = density * edgeFade * depthFade * _Opacity;
                half3 color = MixFog(_Color.rgb, input.fogFactor);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
