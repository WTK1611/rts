using UnityEditor;

namespace Landschaft.EditorTools
{
    /// <summary>
    /// Modelle, deren Netz zur Laufzeit verändert wird, brauchen Read/Write im Import: Beerensträucher (Vorkommen blendet
    /// Beeren-Dreiecke je nach Vorrat aus). Ohne das liest Unity die Dreiecke im Build nicht.
    /// </summary>
    class LesbareModelle : AssetPostprocessor
    {
        static readonly string[] Muster = { "/Beerenstrauch_" };

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/Landschaft/")) return;
            foreach (var m in Muster)
                if (assetPath.Contains(m) && assetImporter is ModelImporter mi && !mi.isReadable) { mi.isReadable = true; return; }
        }
    }
}
