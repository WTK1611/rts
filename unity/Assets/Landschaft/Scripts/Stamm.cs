using System;
using System.Collections.Generic;
using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Spielstand des Stammes: Menschen (Männer, Frauen, Kinder), Lebensmittel, Rohstoffe und hergestellte
    /// Gegenstände als Zähler je Schlüssel. Die Menschen werden beim Start aus der Szene gezählt (nach Modellnamen).
    /// Jede Änderung wird mit Zeitstempel gemerkt, damit die Anzeige die Bilanz der letzten Minute zeigen kann
    /// (Zuwachs durch Sammler, Jäger, Fischer, Handwerker; Verbrauch durch Essen, Trinken, Feuer, Verschleiß).
    /// </summary>
    public sealed class Stamm : MonoBehaviour
    {
        public static Stamm Aktiv { get; private set; }

        [Serializable] public struct Posten { public string Schluessel; public int Menge; }
        [Tooltip("Anfangsbestand je Schlüssel")] public List<Posten> Anfang = new List<Posten>();
        [Serializable] public struct Grenze { public string Schluessel; public int JePerson, Fest; }
        [Tooltip("Obergrenze je Schlüssel: JePerson × Stammesgröße, oder Fest")] public List<Grenze> Grenzen = new List<Grenze>();
        [Tooltip("Name des Stammes für das Banner")] public string Name = "Stamm am Fluss";
        /// <summary>Obergrenze des Vorrats (0 = keine): wie im Webspiel je Person, bei Hergestelltem fest.</summary>
        public int Obergrenze(string schluessel)
        {
            foreach (var g in Grenzen) if (g.Schluessel == schluessel) return g.Fest > 0 ? g.Fest : g.JePerson * Mathf.Max(1, Erwachsene + Kinder);
            return 0;
        }
        [Tooltip("Elternobjekt der Menschen; die Kinder werden nach Namen gezählt")] public Transform Menschen;
        [Tooltip("Lagerfeuer und Zelte: zählen beim Zentrum wie Stammesmitglieder")] public List<Transform> Lagerplaetze = new List<Transform>();
        [Tooltip("Wie weit sich Selbstständige tags vom Zentrum entfernen (m)")] public float Tagesradius = 22f;
        [Tooltip("Wie weit abends und nachts (m); der Szenenbauer setzt die Sichtweite")] public float Nachtradius = 12f;
        /// <summary>Zentrum des Stammes: Schwerpunkt aller Mitglieder und der Lagerplätze, jede Sekunde neu.</summary>
        public Vector3 Zentrum { get; private set; }
        /// <summary>Erlaubte Entfernung vom Zentrum: tags Tagesradius, ab der Abenddämmerung (Tageslicht < 0,5) Nachtradius.</summary>
        public float Radius { get { var t = Tagesverlauf.Aktiv; return t != null && t.Tageslicht < 0.5f ? Nachtradius : Tagesradius; } }
        float zentrumZeit = -1f;
        public void RechneZentrum()
        {
            var sum = Vector3.zero; int n = 0;
            foreach (var p in Person.Alle) if (p != null) { sum += p.transform.position; n++; }
            foreach (var l in Lagerplaetze) if (l != null) { sum += l.position; n++; }
            Zentrum = n > 0 ? sum / n : Vector3.zero;
        }
        void Update() { if (Time.time - zentrumZeit >= 1f) { zentrumZeit = Time.time; RechneZentrum(); } }
        [Tooltip("Zeitfenster der Bilanz in Sekunden")] public float Fenster = 60f;

        /// <summary>Von der Wirtschaft gesetzt: es gibt nichts mehr zu essen bzw. zu trinken.</summary>
        public bool Hunger, Durst;

        readonly Dictionary<string, int> werte = new Dictionary<string, int>();
        readonly List<(float zeit, string schluessel, int menge)> ereignisse = new List<(float, string, int)>();
        /// <summary>Wird nach jeder Änderung aufgerufen (für die Anzeige).</summary>
        public event Action Geaendert;

        void Awake()
        {
            Aktiv = this;
            werte.Clear();
            foreach (var p in Anfang) werte[p.Schluessel] = p.Menge;
        }

        void Start() { ZaehleMenschen(); }

        public int Wert(string schluessel) => werte.TryGetValue(schluessel, out var v) ? v : 0;

        public void Setze(string schluessel, int menge) { werte[schluessel] = menge; Geaendert?.Invoke(); }

        /// <summary>Erhöht (oder bei negativer Menge senkt) einen Bestand und merkt sich die Änderung für die Bilanz.</summary>
        /// <summary>Die letzten Meldungen (Angriffe, verlorene Vorräte); neueste zuletzt, höchstens 20.</summary>
        public readonly List<string> Meldungen = new List<string>();
        public void Melde(string text)
        {
            Meldungen.Add(text); if (Meldungen.Count > 20) Meldungen.RemoveAt(0);
            Debug.Log("[Stamm] " + text);
        }

        public void Fuege(string schluessel, int menge)
        {
            if (menge == 0) return;
            int alt = Wert(schluessel), neu = Mathf.Max(0, alt + menge);
            int grenze = Obergrenze(schluessel); if (grenze > 0 && neu > grenze) neu = grenze;   // voller Vorrat: Überschuss verfällt
            if (neu == alt) return;
            werte[schluessel] = neu;
            ereignisse.Add((Time.time, schluessel, neu - alt));
            Geaendert?.Invoke();
        }

        /// <summary>Entnimmt die Menge, wenn sie vorhanden ist; sonst false und nichts passiert.</summary>
        public bool Nimm(string schluessel, int menge)
        {
            if (Wert(schluessel) < menge) return false;
            Fuege(schluessel, -menge);
            return true;
        }

        /// <summary>Summe aller Änderungen eines Schlüssels im Zeitfenster (positiv = Zuwachs).</summary>
        public int Bilanz(string schluessel)
        {
            float ab = Time.time - Fenster;
            while (ereignisse.Count > 0 && ereignisse[0].zeit < ab) ereignisse.RemoveAt(0);
            int summe = 0;
            foreach (var e in ereignisse) if (e.schluessel == schluessel) summe += e.menge;
            return summe;
        }

        /// <summary>Zählt Männer, Frauen und Kinder nach den Modellnamen (Mann_, Frau_, Alt_M, Teen_W, Kind_, Kleinkind_, Baby).</summary>
        public void ZaehleMenschen()
        {
            if (Menschen == null) return;
            int m = 0, f = 0, k = 0;
            foreach (Transform t in Menschen)
            {
                string n = t.name;
                if (n.StartsWith("Kind") || n.StartsWith("Kleinkind") || n.StartsWith("Baby")) k++;
                else if (n.StartsWith("Mann") || n.StartsWith("Alt_M") || n.StartsWith("Teen_M")) m++;
                else if (n.StartsWith("Frau") || n.StartsWith("Alt_W") || n.StartsWith("Teen_W")) f++;
            }
            werte["Maenner"] = m; werte["Frauen"] = f; werte["Kinder"] = k;
            Geaendert?.Invoke();
        }

        public int Erwachsene => Wert("Maenner") + Wert("Frauen");
        public int Kinder => Wert("Kinder");
    }
}
