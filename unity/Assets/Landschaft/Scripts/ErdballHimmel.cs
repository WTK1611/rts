using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Sonne, Tag und Nacht, Mond und Sterne um den Erdball (Wiki: Erdball). Die Erde dreht sich in <see cref="TagDauer"/>
    /// Sekunden einmal von West nach Ost. Die Sonne steht fest im Raum, ihre Höhe über dem Äquator folgt der Jahreszeit
    /// (Achsneigung 23,44°: Sonnenwende über dem Wendekreis, Tagundnachtgleiche über dem Äquator). Der Mond umläuft die
    /// Erde in 29,5 Tagen mit 5° Bahnneigung; seine Phasen entstehen von selbst durch das Sonnenlicht. Die Sterne sind
    /// eine ferne Schale (Himmel-Shader wie in der Sammel-Testszene).
    /// </summary>
    [ExecuteAlways]
    public sealed class ErdballHimmel : MonoBehaviour
    {
        public const float Achsneigung = 23.44f;
        public Erdball Erde;
        public Jahresverlauf Jahr;
        public Light Sonne;
        public Transform SonnenScheibe, Mond, Sterne;
        [Tooltip("Sekunden für einen Tag")] public float TagDauer = 24f;
        [Tooltip("Tage für einen Mondumlauf")] public float Monat = 29.53f;
        public float SonnenAbstand = 1400f, MondAbstand = 260f;
        public bool Laufen = true;
        [Range(0f, 1f), Tooltip("Tageszeit in Greenwich (0 Mitternacht, 0,5 Mittag)")] public float Tageszeit = 0.5f;
        public float Tag;   // gezählte Tage
        [Tooltip("Richtung, aus der die Sonne scheint (Weltraum, ohne Jahreszeit)")] public float SonnenAzimut = 0f;

        /// <summary>Jahr von 0 (Frühlingsanfang der Nordhalbkugel) bis 1.</summary>
        public float Jahresanteil => Jahr != null ? (Jahr.Jahreszeit + Jahr.Fortschritt) / 4f : 0.25f;
        /// <summary>Breite, über der die Sonne mittags senkrecht steht.</summary>
        public float Deklination => Achsneigung * Mathf.Sin(Jahresanteil * Mathf.PI * 2f);
        public Vector3 SonnenRichtung
        {
            get
            {
                float d = Deklination * Mathf.Deg2Rad, a = SonnenAzimut * Mathf.Deg2Rad;
                return new Vector3(Mathf.Cos(d) * Mathf.Cos(a), Mathf.Sin(d), Mathf.Cos(d) * Mathf.Sin(a));
            }
        }

        void Update()
        {
            if (Application.isPlaying && Laufen && TagDauer > 0f)
            {
                Tageszeit += Time.deltaTime / TagDauer;
                while (Tageszeit >= 1f) { Tageszeit -= 1f; Tag += 1f; }
            }
            Stelle();
        }

        public void Stelle()
        {
            var sonne = SonnenRichtung;
            if (Erde != null)
            {
                // Mittag in Greenwich (Länge 0 = lokale +x-Achse): +x zeigt zur Sonne; Drehung um die Nordachse (y), Osten voran
                float winkel = SonnenAzimut + (Tageszeit - 0.5f) * 360f;
                Erde.transform.rotation = Quaternion.Euler(0f, -winkel, 0f);
                // Die Lichtquelle zeigt von der Sonne zur Erde
            }
            var mitte = Erde != null ? Erde.transform.position : Vector3.zero;
            if (Sonne != null) Sonne.transform.rotation = Quaternion.LookRotation(-sonne, Vector3.up);
            if (SonnenScheibe != null)
            {
                SonnenScheibe.position = mitte + sonne * SonnenAbstand;
                SonnenScheibe.rotation = Quaternion.LookRotation(sonne);   // Vorderseite (−z) zur Erde
            }
            if (Mond != null)
            {
                float umlauf = (Tag + Tageszeit) / Mathf.Max(1f, Monat);
                var bahn = Quaternion.AngleAxis(5.14f, Vector3.right) * Quaternion.AngleAxis(-umlauf * 360f, Vector3.up);
                Mond.position = mitte + bahn * (Vector3.right * MondAbstand);
                Mond.rotation = Quaternion.LookRotation(mitte - Mond.position);   // gebundene Rotation: immer dieselbe Seite zur Erde
            }
            if (Sterne != null) Sterne.position = mitte;
        }

        /// <summary>Mondphase 0 Neumond … 0,5 Vollmond … 1.</summary>
        public float Mondphase
        {
            get
            {
                if (Mond == null) return 0f;
                var m = (Mond.position - (Erde != null ? Erde.transform.position : Vector3.zero)); m.y = 0f; var s = SonnenRichtung; s.y = 0f;
                float w = Vector3.SignedAngle(s, m, Vector3.down) / 360f;
                return Mathf.Repeat(w, 1f);
            }
        }
    }
}
