using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Landschaft.EditorTools
{
    /// <summary>
    /// Erzeugt den Katalog Assets/Landschaft/Resources/LandschaftModelle.asset aus allen FBX unter
    /// Assets/Landschaft, damit WorldStreamer und CampfireView die FBX-Modelle statt der Voxel setzen
    /// können (Umschalter, Plan Schritt 8). Läuft mit der Schauszene mit und über das Menü.
    /// </summary>
    public static class LandschaftModelleBauer
    {
        const string Root = "Assets/Landschaft";
        const string ResDir = Root + "/Resources";
        public const string AssetPath = ResDir + "/" + LandschaftModelle.ResourceName + ".asset";
        static readonly string[] Seasons = { "Fruehling", "Sommer", "Herbst", "Winter" };

        [MenuItem("Landschaft/Modellkatalog für das Spiel erzeugen", priority = 10)]
        public static void BuildMenu() { Build(); Debug.Log("[Landschaft] Modellkatalog: " + AssetPath); }

        public static LandschaftModelle Build()
        {
            if (!AssetDatabase.IsValidFolder(ResDir)) AssetDatabase.CreateFolder(Root, "Resources");
            var asset = AssetDatabase.LoadAssetAtPath<LandschaftModelle>(AssetPath);
            if (asset == null) { asset = ScriptableObject.CreateInstance<LandschaftModelle>(); AssetDatabase.CreateAsset(asset, AssetPath); }
            var byKey = new Dictionary<string, LandschaftModelle.Eintrag>();
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Root }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) continue;
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null) continue;
                var file = Path.GetFileNameWithoutExtension(path);
                var group = Path.GetFileName(Path.GetDirectoryName(path));
                int season = -1; var name = file;
                for (int s = 0; s < Seasons.Length; s++)
                    if (file.EndsWith("_" + Seasons[s])) { season = s; name = file.Substring(0, file.Length - Seasons[s].Length - 1); }
                if (!byKey.TryGetValue(name, out var e)) byKey[name] = e = new LandschaftModelle.Eintrag { Gruppe = group, Name = name };
                if (season >= 0) e.Jahreszeiten[season] = go; else e.Einzeln = go;
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                    if (mf.sharedMesh != null) e.Hoehe = Mathf.Max(e.Hoehe, mf.sharedMesh.bounds.size.y);
            }
            asset.Eintraege = byKey.Values.OrderBy(e => e.Gruppe).ThenBy(e => e.Name).ToList();
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            int fehlend = LandschaftModelle.Zuordnung.Count(kv => !kv.Value.Any(n => byKey.ContainsKey(n)));
            if (fehlend > 0) Debug.LogWarning($"[Landschaft] Modellkatalog: {fehlend} Prop-Arten ohne FBX-Modell (bleiben Voxel).");
            return asset;
        }
    }
}
