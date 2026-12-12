using System;
using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Mensch, der etwas holt: läuft zu einem der Ziele (Clip Laufen), arbeitet dort (Sammeln, Knien, Jagen …),
    /// trägt den Ertrag zum Lager (Tragen), lädt ab (Stehen) und beginnt von vorn. Dasselbe Verhalten dient
    /// Beeren-, Pilz- und Nusssammlern, Holzsammlern, Wasserträgern, Fischern und Jägern; sie unterscheiden sich
    /// in Zielen, Ertrag, Arbeitsclip und dem getragenen Steckteil (Korb, Harpune, Speer), das in LateUpdate
    /// aufrecht gehalten wird. Braucht die Arbeit ein Werkzeug (Jäger: Speer), wartet der Mensch ohne es am Lager;
    /// Werkzeuge gehen mit einer Wahrscheinlichkeit je Gang kaputt. Nachts schläft er am Nachtplatz.
    /// </summary>
    public sealed class Sammler : MonoBehaviour
    {
        [Serializable] public struct Ertrag { public string Schluessel; public int Menge; [Range(0f, 1f)] public float Chance; }

        [Tooltip("Sträucher, Bäume, Uferpunkte, Herdenplätze …")] public Transform[] Ziele;
        /// <summary>Das Ziel des laufenden Gangs (für die Auswahl).</summary>
        public Transform ZielObjekt => zielObjekt;
        public Vector3 Lager;
        [Tooltip("Schlafplatz am Feuer")] public Vector3 Nachtplatz;
        [Tooltip("Einheiten je Sekunde")] public float Tempo = 0.5f;
        public float SammelDauer = 4f;
        public float Pause = 1.5f;
        public float Drehen = 300f;
        [Tooltip("Clip bei der Arbeit am Ziel")] public string Arbeiten = "Sammeln";
        [Tooltip("Clip auf dem Rückweg")] public string Zurueck = "Tragen";
        [Tooltip("Was ein Gang einbringt; jeder Posten mit eigener Wahrscheinlichkeit")] public Ertrag[] Ertraege = { new Ertrag { Schluessel = "Beeren", Menge = 2, Chance = 1f } };
        [Tooltip("Werkzeug, ohne das nicht gearbeitet wird (leer = keins)")] public string Braucht = "";
        [Tooltip("Wahrscheinlichkeit je Gang, dass das Werkzeug kaputtgeht")] public float Verschleiss = 0f;
        [Tooltip("Abstand vor dem Ziel, in dem gearbeitet wird")] public float Abstand = 0.5f;
        [Tooltip("Steckteil in der Hand, wird aufrecht gehalten")] public Transform Getragen;
        [Tooltip("Halbbreite für das Ausweichen")] public float Koerper = 0.2f;
        public int Seed;

        enum Zustand { Hin, Arbeiten, Zurueck, Abladen, Warten, ZumSchlafplatz, Schlafen }
        Zustand zustand;
        Vector3 ziel;
        Transform zielObjekt;
        float rest, bestAbstand, stockt;
        int seite;
        ClipSpieler clips;
        System.Random rng;

        /// <summary>Was gerade getan wird, für Anzeigen: Hin, Arbeiten, Zurueck, Abladen, Warten, Schlafen.</summary>
        public string Tut => zustand.ToString();

        void Start()
        {
            clips = GetComponent<ClipSpieler>();
            rng = new System.Random(Seed * 7919 + Mathf.Abs(name.GetHashCode()) % 100000);
            transform.position = Gelaende.AufBoden(transform.position);
            if (Nachtplatz == Vector3.zero) Nachtplatz = Lager;
            Los();
        }

        void Los()
        {
            if (Ziele == null || Ziele.Length == 0) { clips?.Spiele("Stehen"); enabled = false; return; }
            if (Wirtschaft.Nacht) { ZumSchlafplatz(); return; }
            if (!string.IsNullOrEmpty(Braucht) && (Stamm.Aktiv == null || Stamm.Aktiv.Wert(Braucht) < 1))
            {   // kein Werkzeug: am Lager warten und es alle paar Sekunden wieder versuchen
                zustand = Zustand.Warten; rest = 3f; clips?.Spiele("Stehen"); return;
            }
            zielObjekt = Ziele[rng.Next(Ziele.Length)];
            if (zielObjekt == null) { zustand = Zustand.Warten; rest = 3f; return; }
            var zumLager = Lager - zielObjekt.position; zumLager.y = 0f; zumLager.Normalize();
            var seit = Vector3.Cross(Vector3.up, zumLager);
            ziel = zielObjekt.position + zumLager * Abstand + seit * ((float)rng.NextDouble() - 0.5f) * 0.4f;
            ziel.y = transform.position.y;
            zustand = Zustand.Hin; Neu();
            clips?.Spiele("Laufen");
        }

        void ZumSchlafplatz()
        {
            double a = rng.NextDouble() * Mathf.PI * 2.0; float r = 0.2f + (float)rng.NextDouble() * 0.5f;
            ziel = Nachtplatz + new Vector3(Mathf.Cos((float)a) * r, 0f, Mathf.Sin((float)a) * r); ziel.y = transform.position.y;
            ziel = Hindernisse.Schiebe(ziel, Koerper + 0.3f);
            zustand = Zustand.ZumSchlafplatz; Neu(); clips?.Spiele("Laufen");
        }

        void Update()
        {
            switch (zustand)
            {
                case Zustand.Hin:
                    if (Geh(ziel))
                    {
                        zustand = Zustand.Arbeiten; rest = SammelDauer;
                        Schau(zielObjekt != null ? zielObjekt.position : ziel);
                        clips?.Spiele(Arbeiten);
                    }
                    break;
                case Zustand.Arbeiten:
                    rest -= Time.deltaTime;
                    if (rest <= 0f)
                    {
                        zustand = Zustand.Zurueck;
                        double a = rng.NextDouble() * Mathf.PI * 2.0; float r = 0.6f + (float)rng.NextDouble() * 0.6f;
                        ziel = Lager + new Vector3(Mathf.Cos((float)a) * r, 0f, Mathf.Sin((float)a) * r); ziel.y = transform.position.y;
                        ziel = Hindernisse.Schiebe(ziel, Koerper + 0.2f);                 // Ablageplatz nie im Feuer oder Zelt
                        Neu(); clips?.Spiele(Zurueck);
                    }
                    break;
                case Zustand.Zurueck:
                    if (Geh(ziel))
                    {
                        zustand = Zustand.Abladen; rest = Pause;
                        Abliefern();
                        Schau(Lager);
                        clips?.Spiele("Stehen");
                    }
                    break;
                case Zustand.Abladen:
                case Zustand.Warten:
                    rest -= Time.deltaTime;
                    if (rest <= 0f) Los();
                    break;
                case Zustand.ZumSchlafplatz:
                    if (Geh(ziel)) { zustand = Zustand.Schlafen; Schau(Lager); clips?.Spiele("Schlafen"); }
                    break;
                case Zustand.Schlafen:
                    if (!Wirtschaft.Nacht) { zustand = Zustand.Warten; rest = 1f + 2f * (float)rng.NextDouble(); clips?.Spiele("Stehen"); }
                    break;
            }
        }

        void Abliefern()
        {
            var s = Stamm.Aktiv; if (s == null) return;
            foreach (var e in Ertraege)
                if (e.Menge > 0 && rng.NextDouble() < e.Chance) s.Fuege(e.Schluessel, e.Menge);
            if (!string.IsNullOrEmpty(Braucht) && Verschleiss > 0f && rng.NextDouble() < Verschleiss) s.Nimm(Braucht, 1);   // Speer zerbrochen
        }

        void Schau(Vector3 p)
        {
            var d = p - transform.position; d.y = 0f;
            if (d.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
        }

        void Neu() { seite = 0; bestAbstand = float.MaxValue; stockt = 0f; }

        /// <summary>Dreht sich zum Ziel und geht hin, um Hindernisse herum; true, sobald es erreicht ist
        /// (oder der Weg seit Sekunden nicht kürzer wird, damit niemand ewig vor einem Felsen tritt).</summary>
        bool Geh(Vector3 z)
        {
            var p = transform.position;
            var d = z - p; d.y = 0f;
            float abstand = d.magnitude;
            if (abstand < 0.05f) return true;
            if (abstand < bestAbstand - 0.02f) { bestAbstand = abstand; stockt = 0f; }
            else if ((stockt += Time.deltaTime) > 5f) return true;
            var richtung = Hindernisse.Lenke(p, z, Koerper, ref seite, true);
            if (richtung.sqrMagnitude < 1e-6f) richtung = d.normalized;
            var soll = Quaternion.LookRotation(richtung, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, soll, Drehen * Time.deltaTime);
            if (Quaternion.Angle(transform.rotation, soll) < 50f)
                transform.position = Gelaende.AufBoden(Hindernisse.Schiebe(p + richtung * Mathf.Min(Tempo * Time.deltaTime, abstand), Koerper));
            return false;
        }

        void LateUpdate()
        {
            if (Getragen != null) Getragen.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        }
    }
}
