// Nebel des Krieges als Vollbild-Pass (URP Full Screen Pass Renderer Feature, vor der Nachbearbeitung):
// Unbekanntes wird weich verwischt, Farben und Helligkeit bleiben. Die Nebeltextur (_Nebel, Alpha 1 = unbekannt,
// Dämmerung = entdeckt ohne Sicht, 0 = sichtbar) setzt Sichtfeld.cs als globale Textur; _NebelParam = (Mitte x,
// Radius, Mitte z, Verwischungsradius in Texeln). Die Weltlage je Pixel kommt aus der Tiefe.
Shader "Landschaft/NebelSchleier"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        ZWrite Off Cull Off ZTest Always
        Pass
        {
            Name "NebelSchleier"
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #pragma vertex Vert
            #pragma fragment Frag

            TEXTURE2D(_Nebel); SAMPLER(sampler_Nebel);
            float4 _NebelParam;

            float4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv = i.texcoord;
                float4 scharf = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);
                float tiefe = SampleSceneDepth(uv);
                #if UNITY_REVERSED_Z
                bool himmel = tiefe <= 0.00001;
                #else
                bool himmel = tiefe >= 0.99999;
                tiefe = lerp(UNITY_NEAR_CLIP_VALUE, 1, tiefe);
                #endif
                if (himmel) return scharf;
                float3 welt = ComputeWorldSpacePosition(uv, tiefe, UNITY_MATRIX_I_VP);
                float2 kuv = (welt.xz - _NebelParam.xz) / (2.0 * _NebelParam.y) + 0.5;
                float nebel = SAMPLE_TEXTURE2D(_Nebel, sampler_Nebel, saturate(kuv)).a;
                if (nebel < 0.02) return scharf;
                float2 ts = _BlitTexture_TexelSize.xy * (nebel * _NebelParam.w);
                float4 summe = 0;
                [unroll] for (int y = -2; y <= 2; y++)
                    [unroll] for (int x = -2; x <= 2; x++)
                        summe += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + float2(x, y) * ts);
                float4 weich = summe / 25.0;
                return lerp(scharf, weich, saturate(nebel * 1.4));
            }
            ENDHLSL
        }
    }
}
