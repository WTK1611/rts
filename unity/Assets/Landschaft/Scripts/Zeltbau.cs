using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Auf- und Abbau eines Zelts in Stufen (Wiki: Lager, Strategien). Die Baustufen sind eigene Modelle
    /// (<c>Bau_&lt;Zelt&gt;_1..3</c> aus <c>Tools/Blender/meshy_zelte.py</c>): 1 nur das Gerüst (Stangen, Ruten oder Knochen),
    /// 2 Gerüst und Hülle bis 40 % der Höhe, 3 bis 75 %; bei <see cref="Fortschritt"/> 1 steht das fertige Zelt
    /// (mit Jahreszeiten). <see cref="Lagerumzug"/> setzt den Fortschritt, während ein Mensch am Zelt arbeitet.
    /// </summary>
    public sealed class Zeltbau : MonoBehaviour
    {
        [Tooltip("Baustufen als Kinder, von unten nach oben (Gerüst, halbe Hülle, fast fertig)")] public GameObject[] Stufen = new GameObject[0];
        [Tooltip("Sekunden, die ein Mensch an diesem Zelt arbeitet (Abbau wie Aufbau)")] public float Bauzeit = 8f;

        float fortschritt = 1f; Renderer[] voll; int gezeigt = -2; float hupf;

        /// <summary>0 = nichts steht, 1 = fertiges Zelt; dazwischen die Baustufen.</summary>
        public float Fortschritt { get => fortschritt; set { fortschritt = Mathf.Clamp01(value); Zeige(); } }

        /// <summary>Welche Stufe gerade zu sehen ist: −1 nichts, 0 … Stufen.Length − 1 eine Baustufe, Stufen.Length das fertige Zelt.</summary>
        public int Stufe => Stufe_(fortschritt, Stufen.Length);

        /// <summary>Stufe zum Fortschritt: unter 3 % nichts, dann gleich lange Abschnitte je Baustufe, ab 100 % fertig.</summary>
        public static int Stufe_(float f, int stufen)
        {
            if (f >= 0.999f) return stufen;
            if (f < 0.03f || stufen == 0) return -1;
            return Mathf.Clamp(Mathf.FloorToInt((f - 0.03f) / 0.97f * stufen), 0, stufen - 1);
        }

        void Awake() { Sammle(); Zeige(); }

        void Sammle()
        {
            var alle = GetComponentsInChildren<Renderer>(true); var liste = new System.Collections.Generic.List<Renderer>();
            foreach (var r in alle)
            {
                bool stufe = false;
                foreach (var s in Stufen) if (s != null && r.transform.IsChildOf(s.transform)) { stufe = true; break; }
                if (!stufe) liste.Add(r);
            }
            voll = liste.ToArray();
        }

        void Zeige()
        {
            if (voll == null) Sammle();
            int s = Stufe; if (s == gezeigt) return;
            if (gezeigt != -2 && s != gezeigt) hupf = 0.25f;   // neue Stufe: kurz aufsetzen
            gezeigt = s;
            for (int i = 0; i < Stufen.Length; i++) if (Stufen[i] != null) Stufen[i].SetActive(i == s);
            // fertiges Zelt: die Renderer des Halters (die Jahreszeiten schaltet der Jahresverlauf über die Kinder)
            foreach (var r in voll) if (r != null) r.enabled = s == Stufen.Length;
        }

        void Update()
        {
            if (hupf <= 0f) return;
            hupf -= Time.deltaTime; float k = 1f - 0.04f * Mathf.Sin(Mathf.Clamp01(hupf / 0.25f) * Mathf.PI);
            if (gezeigt >= 0 && gezeigt < Stufen.Length && Stufen[gezeigt] != null) Stufen[gezeigt].transform.localScale = new Vector3(1f, k, 1f);
        }
    }
}
