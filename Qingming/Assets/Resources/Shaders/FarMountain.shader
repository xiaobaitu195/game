Shader "Qingming/Far Mountain"
{
    Properties
    {
        _SilhouetteTex ("Silhouette Alpha", 2D) = "white" {}
        _BaseColor ("Layer Color", Color) = (0.42, 0.49, 0.53, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Pass
        {
            Name "SilhouetteUnlit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_SilhouetteTex);
            SAMPLER(sampler_SilhouetteTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _SilhouetteTex_ST;
                half4 _BaseColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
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
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _SilhouetteTex);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half alpha = SAMPLE_TEXTURE2D(_SilhouetteTex, sampler_SilhouetteTex, input.uv).a * _BaseColor.a;
                clip(alpha - 0.002);
                return half4(_BaseColor.rgb, alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
