using System.Collections.Generic;
using UnityEngine;

namespace Landschaft
{
    /// <summary>Ein Rezept des Handwerkers: Zutaten (Schlüssel, Menge) werden zu einem Ergebnis.</summary>
    public sealed class Rezept
    {
        public string Name, Ergebnis; public int Menge; public (string schluessel, int menge)[] Zutaten; public float Dauer; public int Soll;
        public Rezept(string name, string ergebnis, int menge, (string, int)[] zutaten, float dauer, int soll)
        { Name = name; Ergebnis = ergebnis; Menge = menge; Zutaten = zutaten; Dauer = dauer; Soll = soll; }

        public bool Machbar(Stamm s) { foreach (var z in Zutaten) if (s.Wert(z.schluessel) < z.menge) return false; return true; }
    }

    /// <summary>Alle Rezepte; dieselbe Liste nutzt der Handwerker und die Erklärung in der Statusanzeige.</summary>
    public static class Rezepte
    {
        public static readonly Rezept[] Alle =
        {
            new Rezept("Klinge",    "Klingen",    2, new[] { ("Feuerstein", 1) },                 24f, 6),
            new Rezept("Faustkeil", "Faustkeile", 1, new[] { ("Feuerstein", 1) },                 30f, 4),
            new Rezept("Speer",     "Speere",     1, new[] { ("Holz", 1), ("Klingen", 1) },       36f, 6),
            new Rezept("Korb",      "Koerbe",     1, new[] { ("Holz", 2) },                       40f, 8),
            new Rezept("Zelt",      "Zelte",      1, new[] { ("Holz", 4), ("Fell", 3) },          80f, 5),
        };

        public static Rezept Fuer(string ergebnis) { foreach (var r in Alle) if (r.Ergebnis == ergebnis) return r; return null; }
    }

    /// <summary>
    /// Zuwachs und Verbrauch: Jeder Mensch hat einen eigenen Körper (<see cref="Koerper"/>), der laufend kcal und Wasser
    /// verbraucht. Gegessen wird bei drei Mahlzeiten (Sonnenaufgang + 1 h, 12:30, 19:00) und einem Imbiss, sobald die
    /// Energie unter 15 % fällt: jeder isst aus dem Lager, bis die Energie voll ist (Untergewichtige bauen die Reserve um
    /// bis zu 0,5 Tagesbedarf am Tag wieder auf). Reihenfolge der Esser: wer am Ende ist, Kinder, stillende Mütter, Alte,
    /// Erwachsene. Gegessen wird Verderbliches zuerst (Beeren, Pilze, Fisch, Fleisch, Nüsse, Honig); angebrochene Einheiten
    /// bleiben als Rest in kcal liegen (<see cref="Stamm.Reste"/>). Getrunken wird bei denselben Gelegenheiten.
    /// Das Lagerfeuer frisst Holz, nachts auch die Fackeln; ohne Holz sinkt es zu Glut zusammen.
    /// </summary>
    public sealed class Wirtschaft : MonoBehaviour
    {
        public Stamm Stamm;
        public Feuer Lagerfeuer;
        public Feuer[] Fackeln = System.Array.Empty<Feuer>();
        [Tooltip("Uhrzeiten der Mahlzeiten (Stunden); die erste ist Sonnenaufgang + 1 h, wenn negativ")] public float[] Mahlzeiten = { -1f, 12.5f, 19f };
        [Tooltip("Imbiss, sobald die Energie eines Menschen unter diesen Anteil fällt")] public float Imbiss = 0.15f;
        [Tooltip("Holz, das das Lagerfeuer je Spieltag verbrennt")] public float FeuerHolzJeTag = 8f;
        [Tooltip("Holz je Fackel und Nacht")] public float FackelHolzJeNacht = 1f;
        [Tooltip("Tageslänge, falls kein Tagesverlauf in der Szene ist")] public float TagDauer = 480f;

        float holz;          // Bruchteil, der noch nicht abgebucht ist
        float letzteStunde = -1f, imbissPruefung;
        /// <summary>Zähler: Mahlzeiten seit dem Start (Tests).</summary>
        public int MahlzeitenGehalten;
        /// <summary>kcal, die beim Fest heute als Opfergabe und Reste aus dem Lager gingen (dazu das Gegessene).</summary>
        public float OpferHeute;
        /// <summary>kcal und ml, die heute aus dem Lager gegessen und getrunken wurden (Statusleiste, Messfahrt).</summary>
        public float GegessenHeute, GetrunkenHeute;

        public static bool Nacht => Tagesverlauf.Aktiv != null && Tagesverlauf.Aktiv.Tageslicht < 0.12f;
        public static Wirtschaft Aktiv;
        void OnEnable() { Aktiv = this; }
        void OnDisable() { if (Aktiv == this) Aktiv = null; }

        /// <summary>Holz, das Lagerfeuer und Fackeln bis zum nächsten Sonnenaufgang brauchen (Feuer rund um die Uhr, Fackeln in Dämmerung und Nacht).</summary>
        public float HolzBisMorgen()
        {
            var tv = Tagesverlauf.Aktiv; if (tv == null) return FeuerHolzJeTag * 0.5f;
            float aufgang = (12f - tv.Tageslaenge * 0.5f) / 24f;                       // Tagesanteil des Sonnenaufgangs
            float bis = aufgang - tv.Zeit; if (bis <= 0.001f) bis += 1f;                 // bis zum nächsten Aufgang
            float nachtAnteil = Mathf.Clamp01((24f - tv.Tageslaenge) / 24f + 0.08f);    // Dämmerung und Nacht
            float fackelZeit = Mathf.Min(bis, nachtAnteil);
            return bis * FeuerHolzJeTag + fackelZeit * Fackeln.Length * FackelHolzJeNacht * 2f;
        }

        /// <summary>Holzverbrauch je Tag: Feuer plus alle Fackeln (je 1 je Nacht).</summary>
        public float HolzJeTag => FeuerHolzJeTag + Fackeln.Length * FackelHolzJeNacht;

        /// <summary>Tagesbedarf des ganzen Stammes in kcal (Summe der Körper).</summary>
        public static float BedarfStamm() { float s = 0f; foreach (var k in Koerper.Alle) if (k != null && !k.Tot) s += k.Tagesbedarf; return s; }

        void Update()
        {
            var s = Stamm != null ? Stamm : Stamm.Aktiv; if (s == null) return;
            var tv = Tagesverlauf.Aktiv;
            float tag = tv != null && tv.TagDauer > 0f ? tv.TagDauer : TagDauer;
            float dt = Time.deltaTime / tag;                                   // vergangener Anteil eines Tages

            // Mahlzeiten zu festen Uhrzeiten (die Stunde wird überschritten), sonst Imbiss für Ausgehungerte
            if (tv != null)
            {
                float stunde = tv.Zeit * 24f;
                if (letzteStunde >= 0f)
                    foreach (var m in Mahlzeiten)
                    {
                        float h = m < 0f ? 12f - tv.Tageslaenge * 0.5f + 1f : m;
                        bool ueber = letzteStunde <= stunde ? letzteStunde < h && stunde >= h : letzteStunde < h || stunde >= h;   // auch über Mitternacht
                        if (ueber) { Mahlzeit(s, false); break; }
                    }
                if (letzteStunde > stunde) { GegessenHeute = GetrunkenHeute = OpferHeute = 0f; }
                letzteStunde = stunde;
            }
            if ((imbissPruefung -= Time.deltaTime) <= 0f) { imbissPruefung = 1f; Mahlzeit(s, true); }

            bool hunger = false, durst = false;
            foreach (var k in Koerper.Alle) if (k != null && !k.Tot) { hunger |= k.Hungert; durst |= k.Wasser <= 0f; }
            s.Hunger = hunger; s.Durst = durst;

            // Feuer: brennt nur, solange Holz da ist; Fackeln nur nachts (die Nacht ist knapp die Hälfte des Tages)
            bool brennt = s.Wert("Holz") > 0;
            bool daemmerung = Nacht || (tv != null && tv.Tageslicht < 0.5f);                  // Fackeln brennen von der Abend- bis zur Morgendämmerung
            int brennende = 0; foreach (var f in Fackeln) if (f != null && f.isActiveAndEnabled) brennende++;   // eingepackte Fackeln brennen nicht
            float fackeln = daemmerung ? brennende * FackelHolzJeNacht * 2f : 0f;
            bool gepackt = Lagerumzug.Gepackt;                                                   // Umzug: kein Feuer, kein Holzverbrauch
            holz += dt * ((gepackt ? 0f : FeuerHolzJeTag) + fackeln);
            while (holz >= 1f) { holz -= 1f; brennt = s.Nimm("Holz", 1); }
            if (Lagerfeuer != null) Lagerfeuer.Brennstoff = brennt && !gepackt ? 1f : 0f;
            foreach (var f in Fackeln) if (f != null) f.Brennstoff = brennt && daemmerung ? 1f : 0f;
        }

        /// <summary>Rang beim Essen: 0 am Ende, 1 Kinder, 2 stillende Mütter, 3 Alte, 4 Erwachsene.</summary>
        public static int Rang(Koerper k)
        {
            var p = k.GetComponent<Person>(); if (k.AmEnde) return 0;
            if (p == null) return 4;
            if (p.Alter < 12) return 1; if (k.Stillend) return 2; if (p.Alter >= 55) return 3; return 4;
        }

        static readonly List<Koerper> esser = new List<Koerper>();
        /// <summary>Eine Mahlzeit (oder ein Imbiss nur für die, deren Energie unter <see cref="Imbiss"/> liegt): in der Rangfolge
        /// isst jeder, bis seine Energie voll ist, und trinkt, bis sein Wasser voll ist.</summary>
        public void Mahlzeit(Stamm s, bool nurImbiss)
        {
            esser.Clear();
            foreach (var k in Koerper.Alle) if (k != null && !k.Tot && (!nurImbiss || k.EnergieAnteil < (k.Feiert ? Ernaehrung.FestImbiss : Imbiss) || k.Wasser <= 0.05f || k.Austrocknung > 0f)) esser.Add(k);
            if (esser.Count == 0) return;
            esser.Sort((a, b) => { int r = Rang(a).CompareTo(Rang(b)); return r != 0 ? r : a.EnergieAnteil.CompareTo(b.EnergieAnteil); });
            foreach (var k in esser)
            {
                float will = k.Hunger;
                if (will > 1f)
                {   // Festmahl: zu dem, was gegessen wird, kommt die Opfergabe aus dem Lager
                    float auf = k.Feiert ? 1f + Ernaehrung.Opfergabe : 1f;
                    float kcal = s.NimmKcal(will * auf), gegessen = kcal / auf;
                    k.Iss(gegessen); GegessenHeute += gegessen; OpferHeute += kcal - gegessen;
                }
                float ml = k.Durst; if (ml > 1f) { float w = s.NimmMl(ml); k.Trink(w); GetrunkenHeute += w; }
            }
            if (!nurImbiss) MahlzeitenGehalten++;
        }
    }
}
