// Low-Poly-Erdball: Farbe aus den Vertexfarben (Bodenplatten-Farben je Zelle), beleuchtet von der Sonne (Hauptlicht)
// und dem Umgebungslicht; die Nachtseite bleibt dunkel. Flache Normalen je Viereck ergeben die Facetten.
Shader "Landschaft/Vertexfarbe"
{
    Properties
    {
        _BaseColor ("Tönung", Color) = (1, 1, 1, 1)
        _Nacht ("Helligkeit der Nachtseite", Range(0, 0.5)) = 0.06
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "Vertexfarbe"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Nacht;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; half4 color : COLOR; };
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color * _BaseColor;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                Light l = GetMainLight();
                float3 n = normalize(i.normalWS);
                half licht = saturate(dot(n, l.direction));
                half3 umgebung = _Nacht.xxx;   // fest: die Nachtseite bleibt dunkel, nur Lagerfeuer leuchten
                half3 farbe = i.color.rgb * (umgebung + l.color * licht);
                return half4(farbe, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS : POSITION; };
            float4 vert(Attributes v) : SV_POSITION { return TransformObjectToHClip(v.positionOS.xyz); }
            half frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
    Fallback "Universal Render Pipeline/Unlit"
}
