using System.IO;
using System.Linq;
using UnityEditor;

namespace Landschaft.EditorTools
{
    /// <summary>Die Szenen der Zoomkette (Erdball, Wanderkarte, Lager) in die Build-Liste eintragen, damit sie auch im fertigen Spiel ladbar sind.</summary>
    public static class ZoomketteEditor
    {
        [MenuItem("Landschaft/Zoomkette: Szenen in die Build-Liste")]
        public static void InBuildListe()
        {
            var liste = EditorBuildSettings.scenes.ToList();
            bool neu = false;
            foreach (var p in Zoomkette.Pfade)
            {
                if (!File.Exists(p) || liste.Any(s => s.path == p)) continue;
                liste.Add(new EditorBuildSettingsScene(p, true)); neu = true;
            }
            if (neu) EditorBuildSettings.scenes = liste.ToArray();
        }
    }
}
