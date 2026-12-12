// Einfarbig, unbeleuchtet, OHNE Nebel: für Himmelskuppel, Sonne, Mond und Sterne, damit der Dunst
// der Szene die Kuppel nicht einfärbt. Farbe über _BaseColor (auch per MaterialPropertyBlock).
Shader "Landschaft/Himmel"
{
    Properties { _BaseColor ("Farbe", Color) = (1, 1, 1, 1) }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry-10" }
        Pass
        {
            Name "Himmel"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };
            Varyings vert(Attributes v) { Varyings o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz); return o; }
            half4 frag(Varyings i) : SV_Target { return _BaseColor; }
            ENDHLSL
        }
    }
    Fallback "Universal Render Pipeline/Unlit"
}
