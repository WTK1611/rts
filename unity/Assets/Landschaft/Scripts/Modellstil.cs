using System.Collections.Generic;
using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Umschaltbarer Modellstil eines Weltobjekts (Wiki: Oberfläche, Einstellungen; Objekte): unter dem Objekt liegen zwei
    /// Gruppen, <see cref="LowPoly"/> (Modelle aus unseren Blender-Skripten) und <see cref="Meshy"/> (aus Meshy-Modellen,
    /// z. B. <c>Baeume_Meshy/</c>, die Meshy-Zelte), jede mit ihren vier Jahreszeiten. Sichtbar ist die Gruppe des geltenden
    /// Stils <see cref="MeshyAn"/>; das Einstellungsfenster schaltet ihn für alle Objekte zugleich um, gespeichert in
    /// PlayerPrefs „Staemme.Modelle“. Vorgabe ist Meshy.
    /// </summary>
    public sealed class Modellstil : MonoBehaviour
    {
        public const string Prefs = "Staemme.Modelle";
        public GameObject LowPoly, Meshy;

        static readonly List<Modellstil> alle = new List<Modellstil>();
        static bool? meshyAn;

        /// <summary>Alle umschaltbaren Objekte, die gerade leben.</summary>
        public static IReadOnlyList<Modellstil> Alle => alle;

        /// <summary>Geltender Stil: true = Meshy, false = Low-Poly.</summary>
        public static bool MeshyAn
        {
            get { if (meshyAn == null) meshyAn = PlayerPrefs.GetString(Prefs, "Meshy") != "LowPoly"; return meshyAn.Value; }
        }

        /// <summary>Stil für alle umschaltbaren Objekte setzen; merken nur, wenn <see cref="Einstellungsfenster.Merken"/> gilt.</summary>
        public static void Setze(bool meshy)
        {
            meshyAn = meshy;
            if (Einstellungsfenster.Merken) PlayerPrefs.SetString(Prefs, meshy ? "Meshy" : "LowPoly");
            foreach (var m in alle) if (m != null) m.Wende();
        }

        /// <summary>Name des Stils für Anzeige und Meldungen.</summary>
        public static string Name(bool meshy) => meshy ? "Meshy" : "Low-Poly";

        void Awake() { if (!alle.Contains(this)) alle.Add(this); Wende(); }
        void OnDestroy() { alle.Remove(this); }

        /// <summary>Die Gruppe des geltenden Stils zeigen. Fehlt eine Gruppe, bleibt die andere sichtbar.</summary>
        public void Wende()
        {
            bool m = MeshyAn && Meshy != null || LowPoly == null;
            if (Meshy != null && Meshy.activeSelf != m) Meshy.SetActive(m);
            if (LowPoly != null && LowPoly.activeSelf == m) LowPoly.SetActive(!m);
        }
    }
}
