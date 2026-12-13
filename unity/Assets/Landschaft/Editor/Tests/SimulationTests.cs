using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Landschaft.Tests
{
    /// <summary>
    /// Verhalten im laufenden Spiel: die Sammel-Testszene läuft im Play-Modus mit fester Schrittweite (0,1 s je Bild),
    /// jeder Test stellt Tageszeit, Jahreszeit und Wetter selbst ein und prüft eine Regel, einen Effekt oder eine Darstellung.
    /// Maus und Tastatur sind simuliert (<see cref="Eingabe"/>). Fehler und Ausnahmen im Log lassen den Test scheitern.
    /// </summary>
    [TestFixture, Category("Simulation")]
    public class SimulationTests
    {
        static Stamm St => Stamm.Aktiv;
        static Tagesverlauf Tag => Tagesverlauf.Aktiv;
        static Jahresverlauf Jahr => Jahresverlauf.Aktiv;
        static Wetter W => Wetter.Aktiv;
        static Vector3 Mitte => Wirtschaft.Aktiv != null && Wirtschaft.Aktiv.Lagerfeuer != null ? Wirtschaft.Aktiv.Lagerfeuer.transform.position : Vector3.zero;
        static Spielkamera Spiel => Camera.main.GetComponent<Spielkamera>();
        static Hund DerHund => Object.FindFirstObjectByType<Hund>(FindObjectsInactive.Include);

        [UnitySetUp]
        public IEnumerator Vorbereiten()
        {
            if (!Application.isPlaying)
            {
                TestHilfen.OeffneSzene();
                yield return new EnterPlayMode();
            }
            TestHilfen.FesteZeit(0.1f);
            yield return TestHilfen.Laufe(0.3f);
            Grundzustand();
            yield return TestHilfen.Laufe(0.3f);
        }

        [UnityTearDown]
        public IEnumerator Aufraeumen()
        {
            if (Application.isPlaying) Grundzustand();
            TestHilfen.FreieZeit();
            yield return null;
        }

        /// <summary>Mittag im Sommer, klares Wetter, genug Holz, Hund aktiv, Kamera über dem Lager.</summary>
        static void Grundzustand()
        {
            Tag.Laufen = false; Tag.Zeit = 0.45f; Tag.Anwenden();
            Jahr.Laufen = false; if (Jahr.Jahreszeit != 1) Jahr.Setze(1);
            W.Automatisch = false; W.Zustand = Wetter.Art.Klar; W.Uebergang = 1f;
            if (St.Wert("Holz") < 30) St.Setze("Holz", 40);
            var wi = Object.FindFirstObjectByType<Wirtschaft>(FindObjectsInactive.Include); if (wi != null) wi.enabled = true;   // abgeschaltet ist Wirtschaft.Aktiv null
            var h = DerHund; if (h != null) h.enabled = true;
            foreach (var s in Object.FindObjectsByType<Sammler>(FindObjectsSortMode.None)) if (!s.enabled && s.GetComponent<Begleiter>() == null) s.enabled = true;
        }

        // ---------------------------------------------------------------- Hilfen
        static Befehle.Aufgabe Aufgabe(string name) => Befehle.Aufgaben.First(a => a.aufgabe.Name == name).aufgabe;

        static List<Sammler> Erwachsene(bool? maennlich = null) => Object.FindObjectsByType<Sammler>(FindObjectsSortMode.None)
            .Where(s => s.enabled && s.GetComponent<Person>() is Person p && p.Alter >= 18 && p.Alter < 55 && !p.ImZelt && (maennlich == null || p.Maennlich == maennlich) && !s.Waechter)
            .OrderBy(s => TestHilfen.FlachAbstand(s.transform.position, Mitte)).ToList();

        static List<Person> Kinder => Person.Alle.Where(p => p != null && p.Alter < 12).ToList();

        /// <summary>Freie Landstelle im Abstand r vom Lager: kein Wasser, kein Hindernis, kein Feuer in der Nähe.</summary>
        static Vector3 FreierPlatz(float r)
        {
            var g = Gelaende.Aktiv;
            for (int k = 0; k < 48; k++)
            {
                float a = k * 7.5f * Mathf.Deg2Rad; var p = Mitte + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                bool frei = true;
                for (int i = 0; i < 12 && frei; i++) { var q = p + new Vector3(Mathf.Cos(i * 0.52f), 0f, Mathf.Sin(i * 0.52f)) * 4f; if (g.Hoehe(q.x, q.z) < g.Wasser + 0.3f) frei = false; }
                if (!frei || g.Hoehe(p.x, p.z) < g.Wasser + 0.3f || Hindernisse.Drin(p, 1.5f)) continue;
                if (Feuer.Alle.Any(f => f != null && TestHilfen.FlachAbstand(f.transform.position, p) < 10f)) continue;
                return Gelaende.AufBoden(p);
            }
            Assert.Fail("keine freie Stelle im Abstand " + r + " m gefunden"); return Vector3.zero;
        }

        static void Stelle(Component c, Vector3 p) { c.transform.position = Gelaende.AufBoden(p); }

        static void StelleKamera(Vector3 ziel, float abstand, float drehung)
        {
            var k = Spiel; k.Ziel = ziel; k.Abstand = abstand; TestHilfen.Schreibe(k, "sollAbstand", abstand);
            k.Drehung = drehung; TestHilfen.Schreibe(k, "sollDrehung", drehung);
        }

        static Vector2 Schirm(Vector3 welt) { var p = Camera.main.WorldToScreenPoint(welt); return new Vector2(p.x, p.y); }
        // Kamerapixel, nicht Screen.width: im Editor ohne Fokus meldet Screen die Größe in Punkten (Retina: halbe Pixelzahl)
        static int BildB => Camera.main.pixelWidth; static int BildH => Camera.main.pixelHeight;
        static bool AufSchirm(Vector3 welt) { var p = Camera.main.WorldToScreenPoint(welt); return p.z > 0f && p.x > BildB * 0.08f && p.y > BildH * 0.18f && p.x < BildB * 0.72f && p.y < BildH * 0.85f; }

        // ================================================================ 1 Start
        [UnityTest, Order(1)]
        public IEnumerator Start_SystemeUndLaufzeitEffekte()
        {
            yield return TestHilfen.Laufe(1f);
            Assert.IsNotNull(Stamm.Aktiv, "Stamm"); Assert.IsNotNull(Gelaende.Aktiv, "Gelände"); Assert.IsNotNull(Hindernisse.Aktiv, "Hindernisse");
            Assert.IsNotNull(Sichtfeld.Aktiv, "Sichtfeld"); Assert.IsNotNull(Wirtschaft.Aktiv, "Wirtschaft"); Assert.IsNotNull(Befehle.Aktiv, "Befehle");
            var w = Wirtschaft.Aktiv;
            var namen = w.Lagerfeuer.GetComponentsInChildren<ParticleSystem>(true).Select(p => p.name).ToList();
            foreach (var teil in new[] { "Rauch", "Flammen", "Funken", "Glut" }) Assert.Contains(teil, namen, "Lagerfeuer ohne " + teil + ": " + string.Join(", ", namen));
            foreach (var f in Feuer.Alle)
            {
                var rauch = f.GetComponentsInChildren<ParticleSystem>(true).FirstOrDefault(p => p.name == "Rauch");
                if (rauch != null) Assert.AreEqual(Partikel.Effektebene, rauch.gameObject.layer, f.name + ": Rauch nicht auf der Effektebene");
                Assert.IsNotNull(f.GetComponentInChildren<Light>(true), f.name + " ohne Licht");
            }
            foreach (var p in Person.Alle)
            {
                var schild = p.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Namensschild");
                Assert.IsNotNull(schild, p.Name + " ohne Namensschild"); Assert.AreEqual(Person.Schildebene, schild.gameObject.layer, p.Name + ": Schild nicht auf der Schildebene");
            }
            var hund = DerHund; Assert.IsNotNull(hund); Assert.IsFalse(hund.GetComponent<Streuner>().enabled, "Hund läuft noch mit der Wildtierlogik");
            St.ZaehleMenschen();
            Assert.AreEqual(Person.Alle.Count(p => p != null), St.Erwachsene + St.Kinder, "Stammesgröße in der Leiste stimmt nicht mit den Menschen überein");
        }

        // ================================================================ 2 Sammler
        [UnityTest, Order(2)]
        public IEnumerator Sammler_FindenWegeUndBringenVorraeteHeim()
        {
            int a0 = Sammler.Angekommen, auf0 = Sammler.Aufgegeben, g0 = Wegsuche.Gefunden, f0 = Wegsuche.Gescheitert;
            var sammler = Object.FindObjectsByType<Sammler>(FindObjectsSortMode.None).Where(s => s.enabled).ToList();
            var letzte = sammler.ToDictionary(s => s, s => s.transform.position); var strecke = sammler.ToDictionary(s => s, s => 0f);
            for (int i = 0; i < 60; i++)
            {
                yield return TestHilfen.Laufe(1f);
                foreach (var s in sammler) { strecke[s] += TestHilfen.FlachAbstand(letzte[s], s.transform.position); letzte[s] = s.transform.position; }
            }
            int gefunden = Wegsuche.Gefunden - g0, gescheitert = Wegsuche.Gescheitert - f0;
            Assert.Greater(Sammler.Angekommen - a0, 4, "in 60 s kaum Gänge abgeschlossen");
            Assert.LessOrEqual(gescheitert, Mathf.Max(3, (gefunden + gescheitert) / 7), $"zu viele gescheiterte Wegsuchen ({gescheitert} von {gefunden + gescheitert})");
            Assert.LessOrEqual(Sammler.Aufgegeben - auf0, 3, "Sammler geben Wege auf");
            var steckt = sammler.Where(s => strecke[s] < 1.5f && s.Tut != "Wache" && s.Tut != "Steht" && s.Tut != "Arbeiten").Select(s => s.name + " (" + s.Tut + ")").ToList();
            Assert.IsEmpty(steckt, "Sammler kommen nicht vom Fleck: " + string.Join(", ", steckt));
        }

        // ================================================================ 3 Beeren
        [UnityTest, Order(3)]
        public IEnumerator Beeren_PflueckenLeertDenStrauch()
        {
            var sm = Erwachsene().First();
            var busch = Vorkommen.Alle.Where(v => v != null && v.Vorrat == v.Max).OrderBy(v => TestHilfen.FlachAbstand(v.transform.position, sm.transform.position)).First();
            int v0 = busch.Vorrat;
            sm.Uebernimm(Aufgabe("Beeren sammeln"), new[] { busch.transform });
            yield return TestHilfen.Laufe(60f, () => busch.Vorrat < v0);
            sm.Befohlen = false;
            Assert.Less(busch.Vorrat, v0, sm.name + " hat nicht am Strauch gepflückt");
            Assert.IsTrue(busch.GetComponentsInChildren<MeshFilter>(true).Any(m => m.sharedMesh != null && m.sharedMesh.name.Contains("(Vorrat)")), "Strauch zeigt den Vorrat nicht am Modell");
        }

        // ================================================================ 4 Baum fällen
        [UnityTest, Order(4)]
        public IEnumerator Baum_FaellenHinterlaesstStumpfUndHolz()
        {
            var wirtschaft = Wirtschaft.Aktiv; wirtschaft.enabled = false;        // kein Holzverbrauch während der Messung
            if (St.Wert("Faustkeile") < 2) St.Setze("Faustkeile", 2);
            var sm = Erwachsene().First();
            var baum = TestHilfen.Weltobjekte("Laubbaum", "Nadelbaum").Where(b => b.GetComponent<Faellung>() == null)
                .OrderBy(b => TestHilfen.FlachAbstand(b.position, Mitte)).First(b => Wegsuche.Erreichbar(sm.transform.position, b.position, 0.2f));
            St.Setze("Holz", 10); var ort = baum.position; int h0 = St.Wert("Holz");   // Platz bis zur Obergrenze lassen
            sm.Uebernimm(Aufgabe("Baum fällen"), new[] { baum });
            yield return TestHilfen.Laufe(90f, () => baum == null);
            yield return TestHilfen.Laufe(40f, () => St.Wert("Holz") >= h0 + 2);   // zurücktragen und abladen
            sm.Befohlen = false; wirtschaft.enabled = true;
            Assert.IsTrue(baum == null, "Baum wurde nicht gefällt");
            Assert.IsTrue(TestHilfen.Weltobjekte("Baumstumpf").Any(s => TestHilfen.FlachAbstand(s.position, ort) < 1f), "kein Baumstumpf am Fällort");
            Assert.IsFalse(Hindernisse.Drin(ort, 0.05f) && !TestHilfen.Weltobjekte("Baumstumpf").Any(s => TestHilfen.FlachAbstand(s.position, ort) < 0.5f), "Hindernis des Baums nicht entfernt");
            Assert.GreaterOrEqual(St.Wert("Holz"), h0 + 2, "Holz nicht eingelagert");
        }

        // ================================================================ 5 Befehl bleibt bestehen
        [UnityTest, Order(5)]
        public IEnumerator Befehl_JagdauftragBleibtBestehen()
        {
            if (St.Wert("Speere") < 3) St.Setze("Speere", 3);
            var jaeger = Erwachsene(true).First();
            var beute = Streuner.Alle.Where(s => s != null && s.Art == Streuner.Wesen.Beute && s.Hoehe <= 0f && s.Lebensraum == Streuner.Raum.Land && s.GetComponent<Person>() == null
                && TestHilfen.FlachAbstand(s.transform.position, jaeger.transform.position) < 70f).Select(s => s.transform).ToArray();
            Assume.That(beute.Length, Is.GreaterThan(0), "keine Beute in Reichweite");
            int fleisch = St.Wert("Fleisch");
            jaeger.Uebernimm(Befehle.Jagen, beute);
            yield return TestHilfen.Laufe(45f);
            string aufgabe = jaeger.Aufgabe; bool befohlen = jaeger.Befohlen; jaeger.Befohlen = false;
            Assert.AreEqual("Tiere jagen", aufgabe, "befohlene Jagd vergessen");
            Assert.IsTrue(befohlen, "Befehl verfallen");
        }

        // ================================================================ 6 Holzstapel
        [UnityTest, Order(6)]
        public IEnumerator Holzstapel_WaechstUndSchrumpftMitDemVorrat()
        {
            var hs = Object.FindFirstObjectByType<Holzstapel>(); Assert.IsNotNull(hs);
            St.Setze("Holz", St.Obergrenze("Holz")); yield return TestHilfen.Laufe(1.2f); float voll = hs.transform.localScale.y;
            St.Setze("Holz", 2); yield return TestHilfen.Laufe(1.2f); float leer = hs.transform.localScale.y;
            St.Setze("Holz", 40);
            Assert.Greater(voll, leer * 1.8f, "Holzstapel ändert seine Größe kaum");
        }

        // ================================================================ 7 Feuer
        [UnityTest, Order(7)]
        public IEnumerator Feuer_ErlischtOhneHolzUndSchuetztDannNicht()
        {
            var f = Wirtschaft.Aktiv.Lagerfeuer; var wolf = Streuner.Alle.First(s => s.name.StartsWith("Wolf"));
            Assert.IsTrue(f.Brennt); Assert.IsTrue((bool)TestHilfen.Rufe(wolf, "AmFeuer", f.transform.position + Vector3.right * 2f), "brennendes Feuer schützt nicht");
            St.Setze("Holz", 0);
            yield return TestHilfen.Laufe(45f, () => !f.Brennt);
            Assert.IsFalse(f.Brennt, "Feuer brennt ohne Holz weiter");
            Assert.IsFalse((bool)TestHilfen.Rufe(wolf, "AmFeuer", f.transform.position + Vector3.right * 2f), "erloschenes Feuer schützt noch");
            St.Setze("Holz", 40);
            yield return TestHilfen.Laufe(30f, () => f.Brennt);
            Assert.IsTrue(f.Brennt, "Feuer entzündet sich mit Holz nicht wieder");
        }

        // ================================================================ 8 Raubtiere
        [UnityTest, Order(8)]
        public IEnumerator Raubtier_GreiftAnAberNichtAmFeuer()
        {
            DerHund.enabled = false;
            var sm = Erwachsene().First(); var p = sm.GetComponent<Person>(); var altPos = sm.transform.position; sm.enabled = false;
            var wolf = Streuner.Alle.First(s => s.name.StartsWith("Wolf")); var altMitte = wolf.Mitte; var altR = wolf.Radius; var altWolf = wolf.transform.position;
            try
            {
                var platz = FreierPlatz(24f); Stelle(sm, platz); p.Verletzung = 0f;
                Stelle(wolf, platz + new Vector3(4f, 0f, 0f)); wolf.Mitte = wolf.transform.position; wolf.Radius = 2f; TestHilfen.Schreibe(wolf, "pause", 0f);
                yield return TestHilfen.Laufe(25f, () => p.Verletzung > 0f);
                Assert.Greater(p.Verletzung, 0f, "Wolf greift einen Menschen fern vom Feuer nicht an");
                // am Feuer: sicher
                p.Verletzung = 0f; Stelle(sm, Mitte + new Vector3(1.8f, 0f, 0.9f));
                Stelle(wolf, Mitte + new Vector3(8f, 0f, 0f)); wolf.Mitte = wolf.transform.position; TestHilfen.Schreibe(wolf, "pause", 0f);
                yield return TestHilfen.Laufe(20f);
                Assert.AreEqual(0f, p.Verletzung, 1e-4f, "Wolf greift am brennenden Feuer an");
            }
            finally
            {
                p.Verletzung = 0f; Stelle(sm, altPos); sm.enabled = true;
                Stelle(wolf, altWolf); wolf.Mitte = altMitte; wolf.Radius = altR; DerHund.enabled = true;
            }
        }

        // ================================================================ 9 Hund
        [UnityTest, Order(9)]
        public IEnumerator Hund_StelltRaubtierAmLager()
        {
            var hund = DerHund; hund.enabled = true;
            var wolf = Streuner.Alle.First(s => s.name.StartsWith("Wolf")); var altMitte = wolf.Mitte; var altR = wolf.Radius; var altWolf = wolf.transform.position;
            try
            {
                Stelle(wolf, Mitte + new Vector3(9f, 0f, 1f)); wolf.Mitte = wolf.transform.position; wolf.Radius = 4f;
                bool verteidigt = false, rueckzug = false; float naechster = float.MaxValue, weg = 0f; string tut = ""; var hp0 = hund.transform.position; var letzte = hp0;
                for (int i = 0; i < 250 && !(rueckzug && naechster < wolf.Hundschreck + 0.3f); i++)
                {   // der Wolf weicht zurück, sobald der Hund ihn auf Hundschreck-Abstand stellt: kleinsten Abstand und Rückzug festhalten
                    yield return TestHilfen.Laufe(0.1f);
                    if (hund.Zustand == Hund.Lage.Verteidigung) { verteidigt = true; tut = hund.Tut; }
                    naechster = Mathf.Min(naechster, TestHilfen.FlachAbstand(hund.transform.position, wolf.transform.position));
                    weg += TestHilfen.FlachAbstand(letzte, hund.transform.position); letzte = hund.transform.position;
                    if (TestHilfen.Lies<object>(wolf, "alarm").ToString() == "Rueckzug") rueckzug = true;
                }
                Assert.IsTrue(verteidigt, "Hund verteidigt das Lager nicht");
                StringAssert.Contains("Stellt", tut);
                Assert.Less(naechster, wolf.Hundschreck + 0.3f, $"Hund stellt den Wolf nicht: Hund {hp0} → {hund.transform.position} (Weg {weg:F1} m, {hund.Tut}), Wolf {wolf.transform.position} ({TestHilfen.Lies<object>(wolf, "alarm")}), Lager {Mitte}");
                Assert.IsTrue(rueckzug, "Wolf weicht vor dem Hund nicht zurück");
            }
            finally { Stelle(wolf, altWolf); wolf.Mitte = altMitte; wolf.Radius = altR; }
        }

        [UnityTest, Order(10)]
        public IEnumerator Hund_BegleitetJaeger()
        {
            if (St.Wert("Speere") < 3) St.Setze("Speere", 3);
            var hund = DerHund; var jaeger = Erwachsene(true).First();
            var beute = Streuner.Alle.Where(s => s != null && s.Art == Streuner.Wesen.Beute && s.Hoehe <= 0f && s.Lebensraum == Streuner.Raum.Land && s.GetComponent<Person>() == null).Select(s => s.transform).ToArray();
            jaeger.Uebernimm(Befehle.Jagen, beute);
            yield return TestHilfen.Laufe(30f, () => hund.Zustand == Hund.Lage.Jagd);
            jaeger.Befohlen = false;
            Assert.AreEqual(Hund.Lage.Jagd, hund.Zustand, "Hund geht nicht mit auf die Jagd");
            StringAssert.Contains("Jagd", hund.Tut);
        }

        // ================================================================ 11 Beute
        [UnityTest, Order(11)]
        public IEnumerator Beute_FliehtVorMenschen()
        {
            var sm = Erwachsene().First(); var altPos = sm.transform.position; sm.enabled = false;
            var ren = Streuner.Alle.First(s => s.name.StartsWith("Rentier") || s.name.StartsWith("Hirsch")); var altMitte = ren.Mitte; var altRen = ren.transform.position;
            try
            {
                var platz = FreierPlatz(22f); Stelle(sm, platz); Stelle(ren, platz + new Vector3(2.5f, 0f, 0f)); ren.Mitte = ren.transform.position;
                float d0 = TestHilfen.FlachAbstand(sm.transform.position, ren.transform.position);
                yield return TestHilfen.Laufe(6f, () => ren.Flieht);
                Assert.IsTrue(ren.Flieht, ren.name + " flieht nicht vor dem Menschen");
                yield return TestHilfen.Laufe(4f);
                Assert.Greater(TestHilfen.FlachAbstand(sm.transform.position, ren.transform.position), d0 + 2f, ren.name + " entfernt sich nicht");
            }
            finally { Stelle(sm, altPos); sm.enabled = true; Stelle(ren, altRen); ren.Mitte = altMitte; }
        }

        // ================================================================ 12 Fackelring
        [UnityTest, Order(12)]
        public IEnumerator Fackelring_HaeltWildtiereNachtsFern()
        {
            Tag.Zeit = 0f; Tag.Anwenden();
            var w = Wirtschaft.Aktiv;
            yield return TestHilfen.Laufe(20f, () => w.Fackeln.All(f => f.Brennt));
            Assert.IsTrue(w.Fackeln.All(f => f.Brennt), "Fackeln brennen nachts nicht");
            var tier = Streuner.Alle.First(s => s.name.StartsWith("Hirsch") || s.name.StartsWith("Wildpferd")); var altMitte = tier.Mitte; var altR = tier.Radius; var altPos = tier.transform.position;
            float naechster = float.MaxValue;
            try
            {
                Stelle(tier, Mitte + new Vector3(9.5f, 0f, 2f)); tier.Mitte = Mitte; tier.Radius = 7f;
                for (int i = 0; i < 60; i++)
                {
                    yield return TestHilfen.Laufe(0.5f);
                    float d = Feuer.Alle.Where(f => f != null && f.Brennt).Min(f => TestHilfen.FlachAbstand(f.transform.position, tier.transform.position));
                    naechster = Mathf.Min(naechster, d);
                }
            }
            finally { Stelle(tier, altPos); tier.Mitte = altMitte; tier.Radius = altR; }
            Assert.GreaterOrEqual(naechster, 4.2f, tier.name + " dringt in den Schutz von Feuer oder Fackeln ein (Fackelring)");
        }

        // ================================================================ 13 Abend und Nacht
        [UnityTest, Order(13)]
        public IEnumerator Abend_KinderGehenInsZelt()
        {
            Tag.Zeit = 0.865f; Tag.Anwenden();
            Assert.Less(Tag.Tageslicht, 0.5f, "Testvoraussetzung: Abenddämmerung");
            yield return TestHilfen.Laufe(90f, () => Kinder.All(k => k.ImZelt));
            var draussen = Kinder.Where(k => !k.ImZelt).Select(k => k.Name + " (" + k.Taetigkeit() + ", " + TestHilfen.FlachAbstand(k.transform.position, Mitte).ToString("F1") + " m)").ToList();
            Assert.IsEmpty(draussen, "Kinder abends nicht im Zelt: " + string.Join(", ", draussen));
        }

        [UnityTest, Order(14)]
        public IEnumerator Nacht_WacheAmFeuerAlleAnderenSchlafen()
        {
            Tag.Zeit = 0f; Tag.Anwenden();
            // Heimkehrer (Jagd, Holz) laufen erst zurück und laden ab: bis zu 150 s Zeit
            yield return TestHilfen.Laufe(150f, () => Object.FindObjectsByType<Sammler>(FindObjectsSortMode.None).Count(s => s.Tut == "Wache") >= Mathf.Min(Sammler.Nachtwachen, 2)
                                                       && Kinder.All(k => k.ImZelt)
                                                       && Object.FindObjectsByType<Sammler>(FindObjectsSortMode.None).Count(s => s.enabled && s.Tut != "Wache" && s.Tut != "Schlafen") <= 1);
            var sammler = Object.FindObjectsByType<Sammler>(FindObjectsSortMode.None).Where(s => s.enabled).ToList();
            int erw = sammler.Count(s => s.GetComponent<Person>().Alter >= 18);
            var wachen = sammler.Where(s => s.Tut == "Wache").ToList();
            Assert.AreEqual(Mathf.Min(Sammler.Nachtwachen, erw), wachen.Count, "Anzahl Nachtwachen; Erwachsene: " + string.Join(", ", sammler.Where(s => s.GetComponent<Person>().Alter >= 18).Select(s => s.name + " " + s.Tut + (s.Waechter ? " (Wache)" : "") + " " + TestHilfen.FlachAbstand(s.transform.position, Mitte).ToString("F0") + " m")));
            foreach (var wa in wachen) Assert.Less(TestHilfen.FlachAbstand(wa.transform.position, Mitte), 4.5f, wa.name + " hält Wache außerhalb des Feuerschutzes (4,5 m)");
            Assert.IsTrue(Kinder.All(k => k.ImZelt), "Kinder nachts nicht im Zelt");
            var wach = sammler.Where(s => s.Tut != "Wache" && s.Tut != "Schlafen").Select(s => { var z = TestHilfen.Lies<Vector3>(s, "ziel");
                return $"{s.name} ({s.Tut}, bei {s.transform.position}, Ziel {z} in {TestHilfen.FlachAbstand(s.transform.position, z):F1} m, Tempo {s.TempoWirksam:F2}, Lager {TestHilfen.FlachAbstand(s.transform.position, Mitte):F0} m)"; }).ToList();
            Assert.LessOrEqual(wach.Count, 1, "nachts noch unterwegs: " + string.Join(", ", wach));
            float amb = RenderSettings.ambientSkyColor.maxColorComponent;
            Assert.Less(amb, 0.06f, "Nacht zu hell (Umgebungslicht " + amb.ToString("F3") + ")");
            Assert.Less(Tag.Licht.intensity, 0.2f, "Sonnenlicht nachts an");
            foreach (var f in Wirtschaft.Aktiv.Fackeln) { var l = f.GetComponentInChildren<Light>(); Assert.IsTrue(l.enabled && l.intensity > 0.05f, "Fackel leuchtet nachts nicht"); }
            Assert.IsTrue(Tag.Sterne == null || Tag.Sterne.enabled, "keine Sterne bei klarer Nacht");
            Assert.IsTrue(Tag.MondScheibe == null || Tag.MondScheibe.gameObject.activeInHierarchy || Tag.Sonnenrichtung(0f).y < 0f, "Mond fehlt");
        }

        [UnityTest, Order(15)]
        public IEnumerator Morgen_AlleStehenAuf()
        {
            Tag.Zeit = 0f; Tag.Anwenden(); yield return TestHilfen.Laufe(30f, () => Kinder.All(k => k.ImZelt));
            Tag.Zeit = 0.31f; Tag.Anwenden();
            yield return TestHilfen.Laufe(25f, () => Person.Alle.All(p => !p.ImZelt));
            var drin = Person.Alle.Where(p => p.ImZelt).Select(p => p.Name).ToList();
            Assert.IsEmpty(drin, "morgens noch im Zelt: " + string.Join(", ", drin));
            Assert.IsFalse(Object.FindObjectsByType<Sammler>(FindObjectsSortMode.None).Any(s => s.Tut == "Wache" || s.Tut == "Schlafen"), "Wache oder Schlaf endet morgens nicht");
        }

        // ================================================================ 16 Kinder
        [UnityTest, Order(16)]
        public IEnumerator Kleinkinder_BleibenBeiEinerFrau()
        {
            var klein = Person.Alle.Where(p => p != null && p.Alter <= 7).ToList(); Assume.That(klein.Count, Is.GreaterThan(0));
            int proben = 0, nah = 0;
            for (int i = 0; i < 40; i++)
            {
                yield return TestHilfen.Laufe(1f);
                foreach (var k in klein)
                {
                    proben++;
                    float d = Person.Alle.Where(f => f != null && !f.Maennlich && f.Alter >= 18).Min(f => TestHilfen.FlachAbstand(f.transform.position, k.transform.position));
                    if (d < 6f) nah++;
                }
            }
            Assert.GreaterOrEqual(nah, proben * 0.9f, $"Kleinkinder allein: nur {nah} von {proben} Proben bei einer Frau");
        }

        // ================================================================ 17 Wetter
        [UnityTest, Order(17)]
        public IEnumerator Wetter_RegenRegenbogenSchneeSturm()
        {
            var regen = W.transform.Find("Regen")?.GetComponent<ParticleSystem>(); var schnee = W.transform.Find("Schnee")?.GetComponent<ParticleSystem>();
            Assert.IsNotNull(regen, "Regenpartikel fehlen"); Assert.IsNotNull(schnee, "Schneepartikel fehlen");
            var rb = Object.FindFirstObjectByType<Regenbogen>();
            Tag.Zeit = 0.30f; Tag.Anwenden(); StelleKamera(Mitte, 30f, 270f);               // Morgensonne im Osten, Blick nach Westen
            W.Zustand = Wetter.Art.Regen;
            yield return TestHilfen.Laufe(8f, () => rb.Staerke > 0.3f);
            Assert.Greater(W.Niederschlag, 0.4f, "Regen setzt nicht ein"); Assert.Greater(regen.particleCount, 50, "keine Regentropfen");
            Assert.Greater(rb.Staerke, 0.2f, "kein Regenbogen bei Regen und tiefer Sonne"); Assert.IsTrue(rb.GetComponent<MeshRenderer>().enabled);
            yield return TestHilfen.Bildschirmfoto("wetter_regenbogen");
            Jahr.Setze(3); yield return TestHilfen.Laufe(6f);
            Assert.IsTrue(W.Schnee, "im Winter fällt kein Schnee"); Assert.Greater(schnee.particleCount, 50, "keine Schneeflocken"); Assert.Less(regen.particleCount, 30, "Regen fällt im Winter weiter");
            Assert.Less(rb.Staerke, 0.1f, "Regenbogen bei Schnee");
            yield return TestHilfen.Bildschirmfoto("wetter_schnee");
            Jahr.Setze(1); W.Zustand = Wetter.Art.Sturm; float blitz = 0f, wolken = 0f;
            for (int i = 0; i < 300 && blitz < 0.5f; i++) { yield return TestHilfen.EinBild(); blitz = Mathf.Max(blitz, Tag.Blitz); wolken = Mathf.Max(wolken, W.WolkenTempo); }
            Assert.Greater(W.Windstaerke, 0.6f, "Sturm ohne Wind"); Assert.Greater(blitz, 0.5f, "Sturm ohne Blitze"); Assert.Greater(wolken, 3f, "Wolken ziehen im Sturm nicht schneller");
            W.Zustand = Wetter.Art.Klar; yield return TestHilfen.Laufe(5f);
            Assert.Less(W.Niederschlag, 0.1f, "Regen hört nicht auf");
        }

        // ================================================================ 18 Jahreszeiten und Darstellung
        [UnityTest, Order(18)]
        public IEnumerator Jahreszeiten_ModelleWasserUndBild()
        {
            StelleKamera(Mitte + new Vector3(-6f, 0f, 8f), 34f, 30f); yield return TestHilfen.Laufe(2f);
            var sommerBild = TestHilfen.Rendere(Camera.main); TestHilfen.Speichere(sommerBild, "jahreszeit_sommer");
            Jahr.Setze(3); yield return TestHilfen.Laufe(1f);
            var baum = TestHilfen.Weltobjekte("Laubbaum").First(b => b.Find("Winter") != null);
            Assert.IsTrue(baum.Find("Winter").gameObject.activeSelf, "Wintermodell nicht aktiv"); Assert.IsFalse(baum.Find("Sommer").gameObject.activeSelf, "Sommermodell noch aktiv");
            var block = new MaterialPropertyBlock(); Jahr.Wasser.GetPropertyBlock(block, 0); var see = block.GetColor("_BaseColor");
            Jahr.Wasser.GetPropertyBlock(block, 1); var fluss = block.GetColor("_BaseColor");
            Assert.Greater(see.grayscale, fluss.grayscale + 0.3f, "im Winter friert der See zu, der Fluss bleibt offen");
            var winterBild = TestHilfen.Rendere(Camera.main); TestHilfen.Speichere(winterBild, "jahreszeit_winter");
            System.Func<Color32, bool> weiss = c => Mathf.Min(c.r, Mathf.Min(c.g, c.b)) > 150 && Mathf.Max(c.r, Mathf.Max(c.g, c.b)) - Mathf.Min(c.r, Mathf.Min(c.g, c.b)) < 45;
            float wSommer = TestHilfen.Anteil(sommerBild, weiss), wWinter = TestHilfen.Anteil(winterBild, weiss);   // Gesamthelligkeit taugt nicht: die Wintersonne steht tiefer
            Assert.Greater(wWinter, wSommer + 0.15f, $"Winterlandschaft nicht verschneit (weiße Fläche Sommer {wSommer:P0}, Winter {wWinter:P0})");
            Jahr.Setze(2); yield return TestHilfen.Laufe(0.5f);
            Assert.IsTrue(baum.Find("Herbst").gameObject.activeSelf, "Herbstmodell nicht aktiv");
            Jahr.Setze(1); yield return TestHilfen.Laufe(0.5f);
        }

        [UnityTest, Order(19)]
        public IEnumerator Darstellung_TagNachtUndFeuerschein()
        {
            StelleKamera(FreierPlatz(28f), 30f, 0f); yield return TestHilfen.Laufe(2f);
            var tag = TestHilfen.Rendere(Camera.main); TestHilfen.Speichere(tag, "darstellung_tag");
            Assert.Greater(TestHilfen.Streuung(tag), 0.04f, "Tagbild ohne Kontrast"); Assert.Greater(TestHilfen.Farbvielfalt(tag), 120, "Tagbild ohne Farbvielfalt");
            float hellTag = TestHilfen.Helligkeit(tag); Assert.That(hellTag, Is.InRange(0.15f, 0.9f), "Tagbild über- oder unterbelichtet");
            Tag.Zeit = 0f; Tag.Anwenden(); yield return TestHilfen.Laufe(3f);
            var nacht = TestHilfen.Rendere(Camera.main); TestHilfen.Speichere(nacht, "darstellung_nacht");
            Assert.Less(TestHilfen.Helligkeit(nacht), hellTag * 0.35f, "Nacht abseits des Lagers nicht dunkel genug");
            StelleKamera(Mitte, 22f, 0f); yield return TestHilfen.Laufe(8f);
            var lager = TestHilfen.Rendere(Camera.main); TestHilfen.Speichere(lager, "darstellung_lager_nacht");
            float schein = TestHilfen.Anteil(lager, c => c.r > 170 && c.g > 90 && c.b < c.r * 0.7f);
            Assert.Greater(schein, 0.0015f, "kein Feuerschein im nächtlichen Lager");
            Assert.Greater(TestHilfen.Helligkeit(lager), TestHilfen.Helligkeit(nacht), "Lager nachts nicht heller als die Umgebung");
            yield return TestHilfen.Bildschirmfoto("lager_nacht");
        }

        [UnityTest, Order(20)]
        public IEnumerator Tageslauf_SonneMondUndMondphase()
        {
            var sonneMittag = Tag.Sonnenrichtung(0.5f); Assert.Greater(sonneMittag.y, 0.5f, "Mittagssonne zu tief im Sommer");
            Tag.Zeit = 0.5f; Tag.Anwenden(); yield return TestHilfen.Laufe(0.3f);
            Assert.IsTrue(Tag.SonneScheibe.gameObject.activeInHierarchy, "Sonne mittags unsichtbar"); Assert.Greater(Tag.Licht.intensity, 1f, "Mittagslicht zu schwach");
            float phase = Tag.Mondphase; float dauer = Tag.TagDauer;
            Tag.TagDauer = 6f; Tag.Laufen = true; yield return TestHilfen.Laufe(7f);
            Tag.Laufen = false; Tag.TagDauer = dauer;
            Assert.AreNotEqual(phase, Tag.Mondphase, "Mondphase rückt nach einem Tag nicht weiter");
            Assert.AreEqual(1f / Tag.Mondmonat, Mathf.Repeat(Tag.Mondphase - phase, 1f), 0.02f, "Mondphase rückt nicht um einen Tag weiter");
        }

        // ================================================================ 21 Sichtfeld
        [UnityTest, Order(21)]
        public IEnumerator Sichtfeld_NebelUndMinikarte()
        {
            var sf = Sichtfeld.Aktiv; yield return TestHilfen.Laufe(1f);
            Assert.Greater(sf.Entdeckt(Mitte), 0.5f, "Lager nicht entdeckt"); Assert.Greater(sf.Sichtbar(Mitte), 0.5f, "Lager nicht sichtbar");
            var weit = Mitte + new Vector3(sf.Radius * 0.9f, 0f, -sf.Radius * 0.9f);
            Assume.That(sf.Entdeckt(weit), Is.LessThan(0.5f), "Ecke schon entdeckt");
            var sm = Erwachsene().First(); var alt = sm.transform.position; sm.enabled = false;
            try
            {
                var ziel = Mitte + (weit - Mitte) * 0.85f; Stelle(sm, ziel);
                yield return TestHilfen.Laufe(2f);
                Assert.Greater(sf.Entdeckt(ziel), 0.5f, "Gebiet um einen Menschen wird nicht entdeckt");
            }
            finally { Stelle(sm, alt); sm.enabled = true; }
            var mk = Object.FindFirstObjectByType<Minikarte>(); Assert.AreSame(sf.Textur, mk.Nebel.texture, "Minikarte zeigt nicht das Sichtfeld");
        }

        // ================================================================ 22 Steuerung
        [UnityTest, Order(22)]
        public IEnumerator Steuerung_KlickRahmenTastenRechtsklickUndLeiste()
        {
            var aw = Object.FindFirstObjectByType<Auswahl>(); var e = new Eingabe();
            try
            {
                // Klick auf einen Menschen: ein Erwachsener steht still in der Bildmitte
                var sm0 = Erwachsene().First(); var person = sm0.GetComponent<Person>(); sm0.enabled = false;
                StelleKamera(person.transform.position, 14f, 0f); yield return TestHilfen.Laufe(1.5f);
                Assert.IsTrue(AufSchirm(person.transform.position), $"Mensch nicht im Bild: {Camera.main.WorldToScreenPoint(person.transform.position)} bei {BildB}×{BildH}, Kamera {Camera.main.name} {Camera.main.transform.position}, Ziel {Spiel.Ziel}, Mensch {person.transform.position}");
                var klick = Schirm(person.transform.position + Vector3.up * person.Hoehe * 0.5f);
                yield return e.Klick(klick);
                sm0.enabled = true;
                string diag = $"echt {Eingabe.Echt}, Klick {klick}, HUD {aw.UeberHud(klick)}, Treffer {aw.Naechste(klick)?.T.name}, Maus aktuell {Mouse.current == e.Maus} bei {Mouse.current?.position.ReadValue()}, Taste {e.Maus.leftButton.isPressed}, Modus {UnityEngine.InputSystem.InputSystem.settings.updateMode}, Screen {Screen.width}×{Screen.height}";
                Assert.AreEqual(1, aw.Gewaehlte.Count, "Klick wählt nicht genau einen aus: " + diag); Assert.AreSame(person, aw.Gewaehlt.P, "Klick wählt nicht den angeklickten Menschen");
                StelleKamera(Mitte, 24f, 0f); yield return TestHilfen.Laufe(1.5f);
                Assert.IsTrue(aw.Fenster.gameObject.activeSelf, "Fenster öffnet nicht");
                // Klick ins Leere: eine Bildstelle, unter der weder Wesen noch Weltobjekt liegt (Gras und Büsche sind wählbar)
                Vector2? leer = null;
                for (int gy = 3; gy < 9 && leer == null; gy++) for (int gx = 1; gx < 8 && leer == null; gx++)
                { var q = new Vector2(BildB * gx / 10f, BildH * gy / 10f); if (aw.Naechste(q) == null) leer = q; }
                Assume.That(leer.HasValue, "keine freie Bildstelle gefunden");
                yield return e.Klick(leer.Value);
                Assert.AreEqual(0, aw.Gewaehlte.Count, "Klick ins Leere hebt die Auswahl nicht auf"); Assert.IsFalse(aw.Fenster.gameObject.activeSelf, "Fenster bleibt offen");
                // Rahmen um das Lager
                var nahe = Person.Alle.Where(p => p != null && !p.ImZelt && TestHilfen.FlachAbstand(p.transform.position, Mitte) < 7f).ToList();
                if (nahe.Count >= 2)
                {
                    var pts = nahe.Select(p => Schirm(p.transform.position)).ToList();
                    var a = new Vector2(pts.Min(q => q.x) - 25f, pts.Min(q => q.y) - 25f); var b = new Vector2(pts.Max(q => q.x) + 25f, pts.Max(q => q.y) + 45f);
                    yield return e.Ziehe(a, b);
                    Assert.GreaterOrEqual(aw.Gewaehlte.Count, 2, "Rahmen wählt nicht mehrere aus");
                    Assert.IsTrue(aw.Kacheln.gameObject.activeSelf, "keine Porträtkacheln bei Mehrfachauswahl");
                    // Klick auf die zweite Kachel macht dieses Mitglied zum Hauptporträt
                    yield return TestHilfen.Laufe(0.3f);
                    var zweite = aw.Gewaehlte[1]; var kachel = (RectTransform)aw.Kacheln.GetChild(1);
                    var kEcken = new Vector3[4]; kachel.GetWorldCorners(kEcken); var kMitte = (kEcken[0] + kEcken[2]) * 0.5f;
                    yield return e.Klick(new Vector2(kMitte.x, kMitte.y));
                    Assert.AreSame(zweite, aw.Gewaehlt, "Klick auf eine Porträtkachel holt das Mitglied nicht nach vorn");
                }
                // Gruppentasten
                yield return e.Taste(Key.Digit2); Assert.IsTrue(aw.Gewaehlte.Count > 0 && aw.Gewaehlte.All(z => z.P != null && z.P.Maennlich && z.P.Alter >= 18), "Taste 2 wählt nicht die Männer");
                yield return e.Taste(Key.Digit3); Assert.IsTrue(aw.Gewaehlte.Count > 0 && aw.Gewaehlte.All(z => z.P != null && !z.P.Maennlich && z.P.Alter >= 18), "Taste 3 wählt nicht die Frauen");
                yield return e.Taste(Key.Digit4); Assert.IsTrue(aw.Gewaehlte.Count > 0 && aw.Gewaehlte.All(z => z.P != null && z.P.Alter < 18), "Taste 4 wählt nicht die Kinder");
                yield return e.Taste(Key.Digit1); Assert.AreEqual(Person.Alle.Count(p => p != null), aw.Gewaehlte.Count, "Taste 1 wählt nicht den ganzen Stamm");
                yield return e.Taste(Key.Escape); Assert.AreEqual(0, aw.Gewaehlte.Count, "Escape hebt die Auswahl nicht auf");
                // Rechtsklick: Aufgabe zuweisen
                var sm = Erwachsene().First(); var busch = Vorkommen.Alle.Where(v => v != null && !v.Leer).OrderBy(v => TestHilfen.FlachAbstand(v.transform.position, Mitte)).First();
                StelleKamera(busch.transform.position, 18f, 0f); yield return TestHilfen.Laufe(1.5f);
                aw.Waehle(sm.GetComponent<Person>()); yield return TestHilfen.Laufe(0.2f);
                yield return e.Klick(Schirm(TestHilfen.Umriss(busch.transform).center), rechts: true);
                Assert.AreEqual("Beeren sammeln", sm.Aufgabe, "Rechtsklick auf den Strauch gibt keine Sammelaufgabe"); Assert.IsTrue(sm.Befohlen, "Aufgabe nicht als Befehl markiert");
                sm.Befohlen = false;
                // Rechtsklick auf freie Fläche: hingehen
                var ziel = FreierPlatz(16f); StelleKamera(ziel, 18f, 0f); yield return TestHilfen.Laufe(1.5f);
                aw.Waehle(sm.GetComponent<Person>()); yield return TestHilfen.Laufe(0.2f);
                yield return e.Klick(Schirm(ziel), rechts: true); float startUhr = Time.time;
                // Wartezeit aus Weg und Gehtempo (das Alter bestimmt das Tempo: manche gehen nur gut 0,5 m/s)
                float dauer = 8f + 1.8f * TestHilfen.FlachAbstand(sm.transform.position, ziel) / Mathf.Max(0.2f, TestHilfen.Lies<float>(sm, "TempoWirksam"));
                yield return TestHilfen.Laufe(dauer, () => TestHilfen.FlachAbstand(sm.transform.position, ziel) < 1.5f);
                Assert.Less(TestHilfen.FlachAbstand(sm.transform.position, ziel), 2f, $"Rechtsklick auf freie Fläche: Mensch geht nicht hin (Befehl „{Befehle.Aktiv.Letzter}“, Zustand {TestHilfen.Lies<object>(sm, "zustand")}, Ziel {TestHilfen.Lies<Vector3>(sm, "ziel")} statt {ziel}, Treffer {aw.Naechste(Schirm(ziel))?.T.name ?? "keiner"}, bei {sm.transform.position}, Tempo {TestHilfen.Lies<float>(sm, "TempoWirksam")}, Wegpunkt {TestHilfen.Lies<int>(sm, "wegIndex")}/{TestHilfen.Lies<System.Collections.Generic.List<Vector3>>(sm, "weg")?.Count}, Neuversuche {TestHilfen.Lies<int>(sm, "neuversuche")}, Uhr {Time.time - startUhr:F0} s, {sm.name})");
                sm.Befohlen = false;
                // Klick auf das Männer-Symbol in der Leiste
                var st = Object.FindFirstObjectByType<Spielstatus>(); var eintrag = st.Eintraege.First(x => x.Schluessel == "Maenner");
                var ecken = new Vector3[4]; eintrag.Feld.GetWorldCorners(ecken); var mitteFeld = (ecken[0] + ecken[2]) * 0.5f;
                yield return e.Bewege(new Vector2(mitteFeld.x, mitteFeld.y));
                if (Eingabe.Echt) Assert.IsTrue(st.Hinweisfeld.gameObject.activeSelf, "kein Mouse-over-Hinweis über dem Symbol");
                yield return e.Klick(new Vector2(mitteFeld.x, mitteFeld.y));
                Assert.IsTrue(aw.Gewaehlte.Count > 0 && aw.Gewaehlte.All(z => z.P != null && z.P.Maennlich && z.P.Alter >= 18), "Klick auf das Männer-Symbol wählt nicht die Männer");
                yield return e.Taste(Key.Escape);
                // Kamera: Q dreht um 90°, Minikarte dreht mit, Mausrad zoomt
                StelleKamera(Mitte, 28f, 0f); yield return TestHilfen.Laufe(0.5f);
                yield return e.Bewege(new Vector2(BildB * 0.5f, BildH * 0.5f));
                if (!Eingabe.Echt) { Debug.Log("[Tests] Steuerung: Q, E, Mausrad und Mouse-over nur mit Fensterfokus geprüft"); yield break; }
                // Drehen und Zoomen gleiten in Echtzeit (unscaledDeltaTime) zum Sollwert: Sollwert prüfen, dann die Kamera dorthin setzen
                yield return e.Taste(Key.Q); yield return TestHilfen.Laufe(0.5f);
                float soll = TestHilfen.Lies<float>(Spiel, "sollDrehung");
                Assert.AreEqual(270f, Mathf.Repeat(soll, 360f), 1f, "Q dreht nicht um 90° nach links");
                Spiel.Drehung = soll; yield return TestHilfen.Laufe(0.3f);
                var mk = Object.FindFirstObjectByType<Minikarte>();
                Assert.AreEqual(Mathf.Repeat(Spiel.Drehung, 360f), Mathf.Repeat(mk.Maske.localEulerAngles.z, 360f), 2f, "Minikarte dreht nicht mit der Kamera");
                Assert.Greater(mk.Plaketten[0].anchoredPosition.x, 50f, "Plakette N wandert nicht mit (Blick nach Westen: Norden rechts)");
                yield return e.Taste(Key.E); yield return TestHilfen.Laufe(0.5f);
                Assert.AreEqual(0f, Mathf.DeltaAngle(0f, TestHilfen.Lies<float>(Spiel, "sollDrehung")), 1f, "E dreht nicht zurück");
                Spiel.Drehung = TestHilfen.Lies<float>(Spiel, "sollDrehung");
                float abstand = TestHilfen.Lies<float>(Spiel, "sollAbstand"); yield return e.Rad(120f); yield return TestHilfen.Laufe(0.3f);
                Assert.Less(TestHilfen.Lies<float>(Spiel, "sollAbstand"), abstand - 1f, "Mausrad zoomt nicht heran");
            }
            finally { e.Dispose(); }
        }

        // ================================================================ 23 Fenster
        [UnityTest, Order(23)]
        public IEnumerator Fenster_ZeigtMenschZeltFeuerUndHund()
        {
            var aw = Object.FindFirstObjectByType<Auswahl>();
            var p = Person.Alle.First(x => x != null && x.Alter >= 18 && !x.ImZelt);
            aw.Waehle(p); yield return TestHilfen.Laufe(0.5f);
            Assert.AreEqual(p.Name, aw.NameText.text); StringAssert.Contains("Tempo", aw.GruppeText.text); StringAssert.Contains("Jahre", aw.AlterText.text);
            Assert.IsTrue(aw.VerfassungBalken.transform.parent.gameObject.activeSelf, "Verfassungsbalken fehlt");
            Assert.That(aw.AngebotText.text, Does.Contain("Selbstständig").Or.Contain("Befohlen"), "Angebotszeile sagt nicht, was der Mensch tut");
            var bild = TestHilfen.Rendere(aw.Portraetkamera, 256, 320); TestHilfen.Speichere(bild, "fenster_portraet");
            Assert.Greater(TestHilfen.Streuung(bild), 0.03f, "Porträt leer");
            yield return TestHilfen.Bildschirmfoto("fenster_mensch");
            // Zelt mit Bewohnern (nachts belegt)
            var zelt = TestHilfen.Weltobjekte("Zelt").First();
            var liste = (List<Auswahl.Ziel>)TestHilfen.Rufe(aw, "MitBewohnern", Auswahl.Ziel.VonObjekt(zelt, TestHilfen.Umriss(zelt)));
            aw.WaehleAlle(liste); yield return TestHilfen.Laufe(0.5f);
            StringAssert.Contains("Schlafplatz für 4", aw.AngebotText.text);
            if (liste.Count > 1) { StringAssert.Contains("Schläft hier", aw.AngebotText.text); Assert.IsTrue(aw.Kacheln.gameObject.activeSelf, "Bewohner des Zelts nicht als Kacheln"); }
            // alle Zugeteilten stehen in „Schläft hier“, auch Kinder ohne Sammler (Zelt über den Begleiter)
            foreach (var z in TestHilfen.Weltobjekte("Zelt"))
            {
                aw.WaehleAlle(new List<Auswahl.Ziel> { Auswahl.Ziel.VonObjekt(z, TestHilfen.Umriss(z)) }); yield return TestHilfen.Laufe(0.2f);
                var zugeteilt = Person.Alle.Where(x => x != null && ((x.GetComponent<Sammler>() is Sammler s && s.Zelt == z) || (x.GetComponent<Begleiter>() is Begleiter b && b.Zelt == z))).Select(x => x.Name).ToList();
                foreach (var n in zugeteilt) StringAssert.Contains(n, aw.AngebotText.text, z.name + ": Bewohner fehlt im Fenster");
            }
            // Lagerfeuer: Holzlage und Balken
            var feuer = TestHilfen.Weltobjekte("Lagerfeuer").First();
            aw.WaehleAlle(new List<Auswahl.Ziel> { Auswahl.Ziel.VonObjekt(feuer, TestHilfen.Umriss(feuer)) }); yield return TestHilfen.Laufe(0.5f);
            StringAssert.Contains("Holz", aw.VerfassungText.text, "Feuer zeigt die Holzlage nicht"); Assert.IsTrue(aw.VerfassungBalken.transform.parent.gameObject.activeSelf, "Feuer ohne Balken");
            StringAssert.Contains("Sonnenaufgang", aw.AngebotText.text);
            Assert.Less(TestHilfen.Umriss(feuer).size.y, 2f, "Rauch zählt zum Umriss des Feuers");
            yield return TestHilfen.Bildschirmfoto("fenster_feuer");
            // Hund
            aw.WaehleAlle(new List<Auswahl.Ziel> { Auswahl.Ziel.Von(DerHund.GetComponent<Streuner>()) }); yield return TestHilfen.Laufe(0.5f);
            Assert.AreEqual("Hund", aw.NameText.text);
            Assert.That(aw.TaetigkeitText.text, Does.Contain("Lager").Or.Contain("Jagd").Or.Contain("Stellt"), "Hund ohne Tätigkeit");
            aw.Waehle(null);
        }

        // ================================================================ 24 Leiste und Banner
        [UnityTest, Order(24)]
        public IEnumerator Statusleiste_ZeigtVorraeteUndBanner()
        {
            var st = Object.FindFirstObjectByType<Spielstatus>();
            St.Setze("Holz", 37); yield return TestHilfen.Laufe(0.6f);
            var holz = st.Eintraege.First(x => x.Schluessel == "Holz");
            StringAssert.Contains("37", holz.Zahl.text, "Leiste zeigt den Holzvorrat nicht");
            if (holz.Max != null) StringAssert.Contains(St.Obergrenze("Holz").ToString(), holz.Max.text, "Obergrenze fehlt");
            StringAssert.Contains("°", st.BannerTemperatur.text, "Temperatur fehlt im Banner"); StringAssert.Contains(":", st.BannerUhr.text, "Uhrzeit fehlt");
            Assert.IsFalse(string.IsNullOrEmpty(st.BannerJahreszeit.text)); Assert.IsFalse(string.IsNullOrEmpty(st.BannerWetter.text));
            Assert.IsFalse(string.IsNullOrEmpty(st.BannerName.text), "Stammesname fehlt");
            for (int i = 0; i < 5; i++) Assert.IsFalse(string.IsNullOrEmpty((string)TestHilfen.Rufe(st, "Bannerhinweis", i)), "Banner-Hinweis " + i + " leer");
            yield return TestHilfen.Bildschirmfoto("oberflaeche_tag");
        }

        // ================================================================ 25 Kamera
        [UnityTest, Order(25)]
        public IEnumerator Kamera_MindesthoeheUndGrenze()
        {
            var k = Spiel; StelleKamera(Mitte, 1f, 0f); yield return TestHilfen.Laufe(2f);
            var cam = Camera.main.transform.position;
            Assert.GreaterOrEqual(cam.y - Mathf.Max(Gelaende.HoeheBei(cam), Gelaende.Aktiv.Wasser), k.MinHoehe * 0.95f, "Kamera taucht unter die Baumwipfel");
            // mit gedrückter D-Taste über den Rand hinaus fahren wollen (die Kamera fährt in Echtzeit, im Bildschritt also nur wenig: knapp vor dem Rand starten)
            StelleKamera(k.Mitte + new Vector3(k.Grenze - 0.05f, 0f, 0f), 30f, 0f); yield return TestHilfen.Laufe(1f);
            float x0 = k.Ziel.x; var e = new Eingabe();
            try { yield return e.Halte(Key.D, 4f); } finally { e.Dispose(); }
            Assert.Greater(k.Ziel.x, x0 + 0.001f, "Taste D bewegt die Kamera nicht");
            Assert.LessOrEqual(k.Ziel.x, k.Mitte.x + k.Grenze + 0.01f, "Kamera fährt über die Weltgrenze hinaus");
            StelleKamera(Mitte, 28f, 0f); yield return TestHilfen.Laufe(1f);
        }

        // ================================================================ Ende
        // ================================================================ 26 Erholen
        [UnityTest, Order(26)]
        public IEnumerator Verletzte_ErholenSichAmLagerfeuer()
        {
            // der Holzsammler hat den Holzstapel als Ablageplatz (4,2 m vom Feuer): er muss trotzdem am Feuer heilen
            var sm = Object.FindObjectsByType<Sammler>(FindObjectsSortMode.None).Where(s => s.enabled && s.GetComponent<Person>()?.Alter >= 18)
                .OrderByDescending(s => TestHilfen.FlachAbstand(s.Lager, Mitte)).First();
            var p = sm.GetComponent<Person>(); var feuer = Wirtschaft.Aktiv.Lagerfeuer.transform.position;
            Stelle(sm, FreierPlatz(16f)); p.Verletzung = 0.9f; int kraeuter = St.Wert("Kraeuter"); St.Setze("Kraeuter", 0);
            try
            {
                yield return TestHilfen.Laufe(60f, () => TestHilfen.FlachAbstand(sm.transform.position, feuer) < 2.5f);
                Assert.Less(TestHilfen.FlachAbstand(sm.transform.position, feuer), 2.5f, $"{sm.name} (Ablage {TestHilfen.FlachAbstand(sm.Lager, feuer):F1} m vom Feuer) erholt sich nicht am Lagerfeuer");
                float vorher = p.Verletzung; yield return TestHilfen.Laufe(20f);
                Assert.Less(p.Verletzung, vorher, "Verletzung heilt am Feuer nicht");
            }
            finally { p.Verletzung = 0f; St.Setze("Kraeuter", kraeuter); }
        }

        [UnityTest, Order(99)]
        public IEnumerator Zz_PlayModusBeenden()
        {
            TestHilfen.FreieZeit();
            yield return new ExitPlayMode();
            Assert.IsFalse(Application.isPlaying);
        }
    }
}
