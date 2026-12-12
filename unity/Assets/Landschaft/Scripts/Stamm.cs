using System;
using System.Collections.Generic;
using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Spielstand des Stammes: Menschen (Männer, Frauen, Kinder), Lebensmittel, Rohstoffe und hergestellte
    /// Gegenstände als Zähler je Schlüssel. Die Menschen werden beim Start aus der Szene gezählt (nach Modellnamen),
    /// Sammler tragen Beeren ein; alles andere stammt aus den Anfangswerten des Szenenbauers.
    /// </summary>
    public sealed class Stamm : MonoBehaviour
    {
        public static Stamm Aktiv { get; private set; }

        [Serializable] public struct Posten { public string Schluessel; public int Menge; }
        [Tooltip("Anfangsbestand je Schlüssel")] public List<Posten> Anfang = new List<Posten>();
        [Tooltip("Elternobjekt der Menschen; die Kinder werden nach Namen gezählt")] public Transform Menschen;

        readonly Dictionary<string, int> werte = new Dictionary<string, int>();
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

        public void Fuege(string schluessel, int menge) { werte[schluessel] = Wert(schluessel) + menge; Geaendert?.Invoke(); }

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
    }
}
