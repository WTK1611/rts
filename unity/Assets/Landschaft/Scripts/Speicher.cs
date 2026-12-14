using System;
using System.Collections.Generic;
using UnityEngine;

namespace Landschaft
{
    // Eigene Datei: Unity speichert MonoBehaviours nur, wenn Datei- und Klassenname übereinstimmen.
    /// <summary>
    /// Ein Speicher im Lager (Beerenkorb, Trockengestell, Vorratsgrube, Holzstapel …): hier legen die Sammler ab, was
    /// sie bringen, und hier sieht man den Vorrat. Der Bestand selbst steht im <see cref="Stamm"/>; der Speicher zeigt
    /// ihn: je Schlüssel eine Reihe von Stücken (die ersten ⌈Anteil · Plätze⌉ sind sichtbar), eine Füllung, die im Korb
    /// steigt, oder das ganze Modell wächst (Holz). Anteil = Bestand / Obergrenze des Stammes.
    /// </summary>
    public sealed class Speicher : MonoBehaviour
    {
        public static readonly List<Speicher> Alle = new List<Speicher>();

        [Serializable] public class Reihe { public string Schluessel; public GameObject[] Stuecke = new GameObject[0]; }

        [Tooltip("Anzeigename, z. B. „Trockengestell“")] public string Titel;
        [Tooltip("Was hier liegt (Schlüssel der Statusleiste)")] public string[] Schluessel = new string[0];
        [Tooltip("Hier stellen die Sammler ihre Last ab")] public Transform Ablage;
        [Tooltip("Sichtbare Stücke je Schlüssel")] public Reihe[] Reihen = new Reihe[0];
        [Tooltip("Haufen, der mit dem Füllstand steigt (Korb), mit Höhe leer/voll in lokalen Metern")] public Transform Fuellung;
        public float FuellungUnten, FuellungOben;
        [Tooltip("Das Modell selbst wächst mit dem Vorrat (Holzstapel): Maßstab leer … voll")] public bool Wachsen;
        public float WachsenVon = 0.6f, WachsenBis = 1.25f;

        Vector3 basis; float takt; Renderer[] eigene;

        void OnEnable() { if (!Alle.Contains(this)) Alle.Add(this); }
        void OnDisable() { Alle.Remove(this); }
        void Start() { basis = transform.localScale; eigene = GetComponentsInChildren<Renderer>(true); Passe(); }
        void Update() { if ((takt += Time.deltaTime) > 0.5f) { takt = 0f; Passe(); } }

        /// <summary>Speicher für diesen Schlüssel; bei mehreren der nächste zu <paramref name="nahe"/> (jedes Lager hat seine eigenen).</summary>
        public static Speicher Fuer(string schluessel, Vector3? nahe = null)
        {
            Speicher best = null; float bd = float.MaxValue;
            foreach (var s in Alle)
            {
                if (s == null || Array.IndexOf(s.Schluessel, schluessel) < 0) continue;
                float d = nahe.HasValue ? (s.transform.position - nahe.Value).sqrMagnitude : 0f;
                if (best == null || d < bd) { best = s; bd = d; }
            }
            return best;
        }

        /// <summary>Füllstand 0 … 1 eines Schlüssels: Bestand / Obergrenze des Stammes.</summary>
        public static float Anteil(string schluessel)
        {
            var st = Stamm.Aktiv; if (st == null) return 0f;
            return Mathf.Clamp01((float)st.Wert(schluessel) / Mathf.Max(1, st.Obergrenze(schluessel)));
        }

        /// <summary>Wie viele von <paramref name="plaetze"/> Stücken zu sehen sind: keins bei 0, sonst mindestens eins, voll alle.</summary>
        public static int Sichtbar(int bestand, int grenze, int plaetze)
        {
            if (bestand <= 0 || plaetze <= 0) return 0;
            return Mathf.Clamp(Mathf.CeilToInt((float)bestand / Mathf.Max(1, grenze) * plaetze), 1, plaetze);
        }

        /// <summary>Ablageplatz für einen Sammler: vor dem Speicher, etwas gestreut.</summary>
        public Vector3 Ablageplatz(System.Random rng)
        {
            var p = Ablage != null ? Ablage.position : transform.position;
            if (rng != null) { double a = rng.NextDouble() * Math.PI * 2.0; float r = 0.15f + (float)rng.NextDouble() * 0.3f; p += new Vector3(Mathf.Cos((float)a) * r, 0f, Mathf.Sin((float)a) * r); }
            return p;
        }

        /// <summary>Bestand, Obergrenze und Anteil je Schlüssel, für das Auswahlfenster.</summary>
        public IEnumerable<(string schluessel, int bestand, int grenze)> Bestaende()
        {
            var st = Stamm.Aktiv;
            foreach (var k in Schluessel) yield return (k, st != null ? st.Wert(k) : 0, st != null ? Mathf.Max(1, st.Obergrenze(k)) : 1);
        }

        public void Passe()
        {
            var st = Stamm.Aktiv; if (st == null) return;
            foreach (var r in Reihen)
            {
                if (r == null || r.Stuecke == null) continue;
                int n = Sichtbar(st.Wert(r.Schluessel), st.Obergrenze(r.Schluessel), r.Stuecke.Length);
                for (int i = 0; i < r.Stuecke.Length; i++) if (r.Stuecke[i] != null && r.Stuecke[i].activeSelf != (i < n)) r.Stuecke[i].SetActive(i < n);
            }
            if (Fuellung != null && Schluessel.Length > 0)
            {
                int bestand = st.Wert(Schluessel[0]); float f = Anteil(Schluessel[0]);
                bool an = bestand > 0; if (Fuellung.gameObject.activeSelf != an) Fuellung.gameObject.SetActive(an);
                var lp = Fuellung.localPosition; lp.y = Mathf.Lerp(FuellungUnten, FuellungOben, Mathf.Max(f, 0.08f)); Fuellung.localPosition = lp;
                float b = Mathf.Lerp(0.72f, 1f, f); Fuellung.localScale = new Vector3(b, 1f, b);   // der Korb wird nach unten schmaler
            }
            if (Wachsen && Schluessel.Length > 0)
            {
                int bestand = st.Wert(Schluessel[0]); float f = Anteil(Schluessel[0]);
                transform.localScale = basis * Mathf.Lerp(WachsenVon, WachsenBis, f);
                if (eigene != null) foreach (var r in eigene) if (r != null) r.enabled = bestand > 0;   // leer: kein Stapel mehr
            }
        }
    }
}
