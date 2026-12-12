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
    /// Zuwachs und Verbrauch: Erwachsene und Kinder essen und trinken je Spieltag feste Mengen (Fleisch und Fisch
    /// zuerst, dann Pilze, Beeren, Nüsse, zuletzt Honig), das Lagerfeuer frisst Holz, nachts auch die Fackeln.
    /// Geht das Holz aus, sinkt das Feuer zu Glut zusammen, bis die Holzsammler nachlegen. Ist nichts mehr zu
    /// essen oder zu trinken da, meldet der Stamm Hunger bzw. Durst (Anzeige rot). Die Erzeugung übernehmen die
    /// Sammler-, Jäger-, Fischer- und Handwerker-Komponenten der einzelnen Menschen.
    /// </summary>
    public sealed class Wirtschaft : MonoBehaviour
    {
        public Stamm Stamm;
        public Feuer Lagerfeuer;
        public Feuer[] Fackeln = System.Array.Empty<Feuer>();
        [Tooltip("Mahlzeiten je Erwachsenem und Spieltag")] public float NahrungErwachsene = 3f, NahrungKinder = 1.5f;
        [Tooltip("Wasser je Erwachsenem und Spieltag")] public float WasserErwachsene = 3f, WasserKinder = 1.5f;
        [Tooltip("Holz, das das Lagerfeuer je Spieltag verbrennt")] public float FeuerHolzJeTag = 8f;
        [Tooltip("Holz je Fackel und Nacht")] public float FackelHolzJeNacht = 1f;
        [Tooltip("Reihenfolge, in der Lebensmittel gegessen werden")] public string[] Speisefolge = { "Fleisch", "Fisch", "Pilze", "Beeren", "Nuesse", "Honig" };
        [Tooltip("Tageslänge, falls kein Tagesverlauf in der Szene ist")] public float TagDauer = 480f;

        float nahrung, wasser, holz;   // Bruchteile, die noch nicht abgebucht sind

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

        void Update()
        {
            var s = Stamm != null ? Stamm : Stamm.Aktiv; if (s == null) return;
            var tv = Tagesverlauf.Aktiv;
            float tag = tv != null && tv.TagDauer > 0f ? tv.TagDauer : TagDauer;
            float dt = Time.deltaTime / tag;                                   // vergangener Anteil eines Tages
            int erw = s.Erwachsene, kinder = s.Kinder;

            nahrung += dt * (erw * NahrungErwachsene + kinder * NahrungKinder);
            while (nahrung >= 1f) { nahrung -= 1f; s.Hunger = !Esse(s); }
            wasser += dt * (erw * WasserErwachsene + kinder * WasserKinder);
            while (wasser >= 1f) { wasser -= 1f; s.Durst = !s.Nimm("Wasser", 1); }

            // Feuer: brennt nur, solange Holz da ist; Fackeln nur nachts (die Nacht ist knapp die Hälfte des Tages)
            bool brennt = s.Wert("Holz") > 0;
            bool daemmerung = Nacht || (tv != null && tv.Tageslicht < 0.5f);                  // Fackeln brennen von der Abend- bis zur Morgendämmerung
            float fackeln = daemmerung ? Fackeln.Length * FackelHolzJeNacht * 2f : 0f;
            holz += dt * (FeuerHolzJeTag + fackeln);
            while (holz >= 1f) { holz -= 1f; brennt = s.Nimm("Holz", 1); }
            if (Lagerfeuer != null) Lagerfeuer.Brennstoff = brennt ? 1f : 0f;
            foreach (var f in Fackeln) if (f != null) f.Brennstoff = brennt && daemmerung ? 1f : 0f;
        }

        bool Esse(Stamm s)
        {
            foreach (var k in Speisefolge) if (s.Nimm(k, 1)) return true;
            return false;
        }
    }
}
