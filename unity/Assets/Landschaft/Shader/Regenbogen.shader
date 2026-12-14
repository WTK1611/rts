// Durchsichtig, unbeleuchtet, ohne Nebel, ohne Tiefenschreiben: für die Bänder des Regenbogens.
// Farbe und Deckkraft über _BaseColor (per MaterialPropertyBlock je Band).
Shader "Landschaft/Regenbogen"
{
    Properties { _BaseColor ("Farbe", Color) = (1, 1, 1, 0.5) }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-50" }
        Pass
        {
            Name "Regenbogen"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(Attributes v) { Varyings o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.uv = v.uv; return o; }
            // uv.y: 0 am inneren, 1 am äußeren Rand des Bandes: weiche Kanten über den ganzen Bogen
            half4 frag(Varyings i) : SV_Target { half k = smoothstep(0.0, 0.35, i.uv.y) * smoothstep(1.0, 0.65, i.uv.y); return half4(_BaseColor.rgb, _BaseColor.a * k); }
            ENDHLSL
        }
    }
    Fallback "Universal Render Pipeline/Unlit"
}
