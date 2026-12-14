using System.IO;
using UnityEditor;
using UnityEngine;

namespace Landschaft.EditorTools
{
    /// <summary>
    /// Modelle von Meshy (gebunden mit Tools/Blender/meshy_binden.py) haben ein Material „&lt;Name&gt;_Meshy“ und ihre Textur
    /// als „&lt;Name&gt;_textur.png“ neben der FBX. Beim Import bekommt das Material die Textur als Grundfarbe (weiß getönt,
    /// matt), damit die Figur aussieht wie in Blender. Wiki: Menschen (Meshy).
    /// </summary>
    class MeshyTexturen : AssetPostprocessor
    {
        const string Endung = "_Meshy";

        void OnPostprocessMaterial(Material m)
        {
            if (!assetPath.StartsWith("Assets/Landschaft/") || !m.name.EndsWith(Endung)) return;
            var pfad = Path.GetDirectoryName(assetPath).Replace('\\', '/') + "/" + m.name.Substring(0, m.name.Length - Endung.Length) + "_textur.png";
            context.DependsOnSourceAsset(pfad);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(pfad);
            if (tex == null) { Debug.LogWarning("[Meshy] Textur fehlt: " + pfad); return; }
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        }

        void OnPreprocessTexture()
        {   // die Textur einer Figur: 1024 px reichen (eine Figur ist im Spiel höchstens ein paar hundert Pixel hoch)
            if (!assetPath.StartsWith("Assets/Landschaft/") || !assetPath.EndsWith("_textur.png")) return;
            var ti = (TextureImporter)assetImporter; ti.maxTextureSize = 1024; ti.mipmapEnabled = true; ti.sRGBTexture = true;
        }
    }
}
