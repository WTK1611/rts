// Lufthülle des Erdballs: leuchtender Rand (Fresnel), nur auf der Tagseite, additiv über Erde und Weltraum.
Shader "Landschaft/Atmosphaere"
{
    Properties
    {
        _BaseColor ("Farbe", Color) = (0.35, 0.62, 1, 1)
        _Staerke ("Stärke", Range(0, 4)) = 1.4
        _Rand ("Randschärfe", Range(0.5, 8)) = 3
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+10" }
        Pass
        {
            Name "Atmosphaere"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Staerke, _Rand;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1; };
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 blick = normalize(_WorldSpaceCameraPos - i.positionWS);
                half rand = pow(1 - saturate(dot(n, blick)), _Rand);
                half tag = saturate(dot(n, GetMainLight().direction) * 1.6 + 0.25);
                tag = tag * tag;
                return half4(_BaseColor.rgb * rand * tag * _Staerke, 1);
            }
            ENDHLSL
        }
    }
}
