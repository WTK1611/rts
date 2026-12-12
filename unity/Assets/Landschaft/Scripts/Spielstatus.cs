using System;
using UnityEngine;
using UnityEngine.UI;

namespace Landschaft
{
    /// <summary>
    /// Anzeige oben links: hält die Textfelder je Schlüssel und schreibt die Werte des Stammes hinein,
    /// sobald sich etwas ändert. Die Oberfläche selbst baut der Szenenbauer (SpielstatusBauer).
    /// </summary>
    public sealed class Spielstatus : MonoBehaviour
    {
        [Serializable] public struct Eintrag { public string Schluessel; public Text Text; }
        public Eintrag[] Eintraege = Array.Empty<Eintrag>();

        Stamm stamm;

        void Start()
        {
            stamm = Stamm.Aktiv ?? FindAnyObjectByType<Stamm>();
            if (stamm != null) stamm.Geaendert += Aktualisiere;
            Aktualisiere();
        }

        void OnDestroy() { if (stamm != null) stamm.Geaendert -= Aktualisiere; }

        public void Aktualisiere()
        {
            foreach (var e in Eintraege)
                if (e.Text != null) e.Text.text = stamm != null ? stamm.Wert(e.Schluessel).ToString() : "0";
        }
    }
}
