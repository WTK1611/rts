using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Landschaft.EditorTools
{
    /// <summary>
    /// Hängt den Vollbild-Pass „NebelSchleier“ (Shader Landschaft/NebelSchleier) als Full Screen Pass Renderer Feature
    /// an den PC-Renderer des Projekts, einmalig; braucht die Tiefentextur (im URP-Asset eingeschaltet).
    /// </summary>
    public static class NebelSchleierBauer
    {
        const string RendererPfad = "Assets/Settings/PC_Renderer.asset", MatPfad = "Assets/Landschaft/Materialien/NebelSchleier.mat";

        public static Material Einrichten()
        {
            var shader = Shader.Find("Landschaft/NebelSchleier");
            if (shader == null) { Debug.LogWarning("[Landschaft] Shader Landschaft/NebelSchleier fehlt, kein Nebelschleier."); return null; }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPfad);
            if (mat == null) { System.IO.Directory.CreateDirectory("Assets/Landschaft/Materialien"); mat = new Material(shader) { name = "NebelSchleier" }; AssetDatabase.CreateAsset(mat, MatPfad); }
            else if (mat.shader != shader) { mat.shader = shader; EditorUtility.SetDirty(mat); }

            var daten = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(RendererPfad);
            if (daten == null) { Debug.LogWarning("[Landschaft] " + RendererPfad + " nicht gefunden, kein Nebelschleier."); return mat; }
            var feature = daten.rendererFeatures.OfType<FullScreenPassRendererFeature>().FirstOrDefault(f => f != null && f.name == "NebelSchleier");
            if (feature == null)
            {
                feature = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>(); feature.name = "NebelSchleier";
                AssetDatabase.AddObjectToAsset(feature, daten);
                var so = new SerializedObject(daten);
                var liste = so.FindProperty("m_RendererFeatures"); liste.arraySize++;
                liste.GetArrayElementAtIndex(liste.arraySize - 1).objectReferenceValue = feature;
                var karte = so.FindProperty("m_RendererFeatureMap");
                if (karte != null)
                {
                    AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long id);
                    karte.arraySize++; karte.GetArrayElementAtIndex(karte.arraySize - 1).longValue = id;
                }
                so.ApplyModifiedProperties();
            }
            feature.passMaterial = mat; feature.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingPostProcessing;
            feature.requirements = UnityEngine.Rendering.Universal.ScriptableRenderPassInput.Depth; feature.fetchColorBuffer = true; feature.SetActive(true);
            EditorUtility.SetDirty(feature); EditorUtility.SetDirty(daten); AssetDatabase.SaveAssets();
            return mat;
        }
    }
}
