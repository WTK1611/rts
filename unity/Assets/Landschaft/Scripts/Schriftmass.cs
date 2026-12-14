using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Landschaft
{
    /// <summary>
    /// Eine Schriftgröße überall: jeder Text auf dieser Leinwand erscheint auf dem Bildschirm genau so groß wie die Schrift
    /// der Kopfleiste, also <see cref="Gestaltung.Schrift"/> · scaleFactor · <see cref="Spielstatus.Skala"/> Pixel.
    /// Dafür bekommt jeder Text fontSize = Pixelgröße / Maßstab seines Elternobjekts. Weil nur das Elternmaß zählt,
    /// bleiben Effekte am Text selbst (Bilanz-Puls) erhalten. Ausnahme: Texte mit <see cref="Schriftfest"/>.
    /// Läuft in LateUpdate nach Spielstatus.Einpassen und StrategieLeiste.Einpassen.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class Schriftmass : MonoBehaviour
    {
        public Spielstatus Status;
        /// <summary>Für Tests: die Zielgröße in Bildschirmpixeln.</summary>
        public float Pixel { get; private set; }
        readonly List<Text> texte = new List<Text>();
        float suchen;

        void LateUpdate()
        {
            if (Status == null) Status = GetComponent<Spielstatus>();
            var leinwand = Status != null ? Status.Leinwand : GetComponent<Canvas>();
            if (leinwand == null) return;
            Pixel = Gestaltung.Schrift * leinwand.scaleFactor * (Status != null ? Status.Skala : 1f);
            if ((suchen -= Time.unscaledDeltaTime) <= 0f) { suchen = 0.25f; texte.Clear(); GetComponentsInChildren(true, texte); }   // Meldungen und Kacheln entstehen laufend
            Anwenden();
        }

        /// <summary>Alle Texte jetzt auf die Zielgröße setzen (auch für Tests und den Editor).</summary>
        public void Anwenden()
        {
            for (int i = 0; i < texte.Count; i++)
            {
                var t = texte[i]; if (t == null || t.GetComponent<Schriftfest>() != null) continue;
                int n = Groesse(t, Pixel);
                if (t.fontSize != n) t.fontSize = n;
            }
        }

        /// <summary>fontSize, mit der Text t auf dem Bildschirm px Pixel groß erscheint.</summary>
        public static int Groesse(Text t, float px)
        {
            var eltern = t.transform.parent; float s = eltern != null ? Mathf.Abs(eltern.lossyScale.y) : 1f;
            return Mathf.Clamp(Mathf.RoundToInt(px / Mathf.Max(0.001f, s)), 1, 300);
        }

        /// <summary>Für Tests: wie groß Text t auf dem Bildschirm erscheint (ohne Effekte am Text selbst).</summary>
        public static float Bildschirm(Text t)
        {
            var eltern = t.transform.parent; return t.fontSize * (eltern != null ? Mathf.Abs(eltern.lossyScale.y) : 1f);
        }
    }
}
