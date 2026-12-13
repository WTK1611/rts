using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Landschaft.Tests
{
    /// <summary>
    /// Messfahrt des Ernährungsmodells (nur auf Aufruf, nicht im normalen Lauf): 3 Spieltage im Sommer mit laufender Uhr und
    /// „Jeder seine Arbeit“. Je Tag: erzeugte kcal je Lebensmittel, gegessene kcal, Verbrauch je Person, Deckung,
    /// schlechteste Verfassung, Tote. Ergebnis in Captures/Tests/messfahrt.txt und im Log.
    /// </summary>
    [Category("Messfahrt"), Explicit("dauert einige Minuten")]
    public sealed class Messfahrt
    {
        [UnityTest, Timeout(900000)]
        public IEnumerator Ernaehrung_DreiSpieltage()
        {
            if (!Application.isPlaying) { TestHilfen.OeffneSzene(); yield return new EnterPlayMode(); }
            TestHilfen.FesteZeit(0.1f);
            yield return TestHilfen.Laufe(0.5f);
            var tag = Tagesverlauf.Aktiv; var jahr = Jahresverlauf.Aktiv; var w = Wetter.Aktiv; var st = Stamm.Aktiv;
            jahr.Laufen = false; if (jahr.Jahreszeit != 1) jahr.Setze(1);
            w.Automatisch = false; w.Zustand = Wetter.Art.Klar; w.Uebergang = 1f;
            Strategie.Setze(Strategie.Art.Selbst); Koerper.AlleAuffrischen();
            tag.Zeit = 0.25f; tag.Laufen = true;
            var bericht = new StringBuilder("Messfahrt Ernährung: 3 Spieltage (je " + tag.TagDauer + " s), Sommer, klar, „Jeder seine Arbeit“\n");
            bericht.Append("Start: " + string.Join(", ", Ernaehrung.Speisefolge.Select(k => k + " " + st.Wert(k))) + ", Wasser " + st.Wert("Wasser") + "\n");
            var koerper = Koerper.Alle.Where(k => k != null).ToList();
            var schluessel = Ernaehrung.Speisefolge.Concat(new[] { "Wasser" }).ToArray();
            for (int t = 1; t <= 3; t++)
            {
                var vorher = schluessel.ToDictionary(k => k, k => st.Wert(k)); var erzeugt = schluessel.ToDictionary(k => k, k => 0);
                var verbrauch0 = koerper.ToDictionary(k => k, k => k.VerbrauchHeute + k.VerbrauchGestern * 0f);
                var summe0 = koerper.ToDictionary(k => k, k => 0f); var letzt = koerper.ToDictionary(k => k, k => k.VerbrauchHeute);
                float gegessen = 0f, getrunken = 0f, letztG = Wirtschaft.Aktiv.GegessenHeute, letztW = Wirtschaft.Aktiv.GetrunkenHeute, schlechteste = 1f; int hungerBilder = 0, bilder = 0;
                string schlechtesterName = "";
                float ende = Time.time + tag.TagDauer;
                while (Time.time < ende)
                {
                    yield return TestHilfen.EinBild(); bilder++;
                    foreach (var k in schluessel) { int v = st.Wert(k); if (v > vorher[k]) erzeugt[k] += v - vorher[k]; vorher[k] = v; }
                    foreach (var k in koerper)
                    {
                        if (k == null || k.Tot) continue;
                        float d = k.VerbrauchHeute - letzt[k]; if (d < 0f) d = k.VerbrauchHeute; summe0[k] += d; letzt[k] = k.VerbrauchHeute;   // Tageswechsel des Körpers
                        if (k.Verfassung < schlechteste) { schlechteste = k.Verfassung; schlechtesterName = Person.NameVon(k) + " (" + k.Stufe + ", Energie " + Mathf.RoundToInt(k.EnergieAnteil * 100f) + " %, Müdigkeit " + k.Muedigkeit.ToString("0.00") + ")"; }
                    }
                    var wi = Wirtschaft.Aktiv;
                    gegessen += wi.GegessenHeute >= letztG ? wi.GegessenHeute - letztG : wi.GegessenHeute; letztG = wi.GegessenHeute;
                    getrunken += wi.GetrunkenHeute >= letztW ? wi.GetrunkenHeute - letztW : wi.GetrunkenHeute; letztW = wi.GetrunkenHeute;
                    if (st.Hunger) hungerBilder++;
                }
                float erzeugtKcal = Ernaehrung.Speisefolge.Sum(k => erzeugt[k] * Ernaehrung.Kcal(k));
                float verbrauchKcal = summe0.Values.Sum();
                bericht.Append($"\nTag {t}: erzeugt {Auswahl.Zahl(erzeugtKcal)} kcal (" + string.Join(", ", Ernaehrung.Speisefolge.Where(k => erzeugt[k] > 0).Select(k => $"{k} {erzeugt[k]} = {Auswahl.Zahl(erzeugt[k] * Ernaehrung.Kcal(k))}")) + $"), Wasser {erzeugt["Wasser"]} l\n");
                bericht.Append($"  verbraucht {Auswahl.Zahl(verbrauchKcal)} kcal, gegessen {Auswahl.Zahl(gegessen)} kcal, getrunken {getrunken / 1000f:0.0} l, Deckung {(verbrauchKcal > 0 ? erzeugtKcal / verbrauchKcal * 100f : 0f):0} %\n");
                bericht.Append($"  Vorrat am Abend: {Auswahl.Zahl(st.VorratKcal())} kcal (" + string.Join(", ", Ernaehrung.Speisefolge.Select(k => k + " " + st.Wert(k))) + $"), Wasser {st.Wert("Wasser")}; Hunger in {hungerBilder * 100f / Mathf.Max(1, bilder):0} % der Zeit\n");
                bericht.Append($"  schlechteste Verfassung {schlechteste:0.00}: {schlechtesterName}; Tote bisher {Koerper.Tote.Count}\n");
                foreach (var k in koerper.Where(k => k != null).OrderByDescending(k => summe0[k]))
                {
                    var p = k.GetComponent<Person>();
                    bericht.Append($"    {p.Name,-10} {p.Alter,2} {(p.Maennlich ? "m" : "w")}  {Auswahl.Zahl(summe0[k]),6} kcal  (Grundumsatz {Auswahl.Zahl(k.Grundumsatz)}, PAL {summe0[k] / Mathf.Max(1f, k.Grundumsatz):0.00})  Reserve {k.ReserveAnteil * 100f:0} %  {(k.Tot ? "tot: " + k.Todesgrund : k.Stufe)}\n");
                }
            }
            var text = bericht.ToString(); Debug.Log("[Messfahrt]\n" + text);
            Directory.CreateDirectory(TestHilfen.Bilderordner); File.WriteAllText(Path.Combine(TestHilfen.Bilderordner, "messfahrt.txt"), text);
            tag.Laufen = false; TestHilfen.FreieZeit();
            yield return new ExitPlayMode();
        }
    }
}
