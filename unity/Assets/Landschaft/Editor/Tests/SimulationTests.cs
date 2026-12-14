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
            if (Spiel != null) Spiel.Randscrollen = false;   // die Testmaus steht bei (0,0), also am Rand
            Tag.Laufen = false; Tag.Zeit = 0.45f; Tag.Anwenden();
            Jahr.Laufen = false; if (Jahr.Jahreszeit != 1) Jahr.Setze(1);
            W.Automatisch = false; W.Zustand = Wetter.Art.Klar; W.Uebergang = 1f;
            if (St.Wert("Holz") < 30) St.Setze("Holz", 40);
            var wi = Object.FindFirstObjectByType<Wirtschaft>(FindObjectsInactive.Include); if (wi != null) wi.enabled = true;   // abgeschaltet ist Wirtschaft.Aktiv null
            var h = DerHund; if (h != null) h.enabled = true;
            foreach (var s in Object.FindObjectsByType<Sammler>(FindObjectsSortMode.None)) if (!s.enabled && s.GetComponent<Begleiter>() == null) s.enabled = true;
            if (Strategie.Laufend != Strategie.Art.Selbst) Strategie.Setze(Strategie.Art.Selbst);
            Koerper.AlleAuffrischen(); Koerper.GrabNach = 20f;   // satt und ausgeruht: die Zeit steht, sonst würden alle müde
            foreach (var k in new[] { "Beeren", "Fleisch", "Fisch", "Pilze", "Nuesse" }) if (St.Wert(k) < 4) St.Setze(k, 6);
            if (St.Wert("Wasser") < 10) St.Setze("Wasser", 20);
        }

        // ---------------------------------------------------------------- Hilfen
        static Befehle.Aufgabe Aufgabe(string name) => Befehle.Aufgaben.First(a => a.aufgabe.Name == name).aufgabe;

        static List<Sammler> Erwachsene(bool? maennlich = null) => Object.FindObjectsByType<Sammler>(FindObjectsSortMode.None)
            .Where(s => s.enabled && s.GetComponent<Person>() is Person p && p.Alter >= 18 && p.Alter < 55 && !p.ImZelt && (maennlich == null || p.Maennlich == maennlich) && !s.Waechter)
            .OrderBy(s => TestHilfen.FlachAbstand(s.transform.position, Mitte)).ToList();

        static List<Person> Kinder => Person.Alle.Where(p => p != null && p.Alter < 12).ToList();

        /// <summary>Freie Landstelle im Abstand r vom Lager: kein Wasser, kein Hindernis, kein Feuer (auch keine Fackel) näher als feuer m.</summary>
        static Vector3 FreierPlatz(float r, float feuer = 10f)
        {
            var g = Gelaende.Aktiv;
            for (int k = 0; k < 48; k++)
            {
                float a = k * 7.5f * Mathf.Deg2Rad; var p = Mitte + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                bool frei = true;
                for (int i = 0; i < 12 && frei; i++) { var q = p + new Vector3(Mathf.Cos(i * 0.52f), 0f, Mathf.Sin(i * 0.52f)) * 4f; if (g.Hoehe(q.x, q.z) < g.Wasser + 0.3f) frei = false; }
                if (!frei || g.Hoehe(p.x, p.z) < g.Wasser + 0.3f || Hindernisse.Drin(p, 1.5f)) continue;
                if (Feuer.Alle.Any(f => f != null && TestHilfen.FlachAbstand(f.transform.position, p) < feuer)) continue;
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
            Assert.LessOrEqual(gescheitert, Mathf.Max(3, (gefunden + gescheitert) / 7), $"zu viele gescheiterte Wegsuchen ({gescheitert} von {gefunden + gescheitert}): " + string.Join("; ", Wegsuche.Fehlschlaege.Skip(Mathf.Max(0, Wegsuche.Fehlschlaege.Count - gescheitert))));
            int aufgegeben = Sammler.Aufgegeben - auf0;
            Assert.LessOrEqual(aufgegeben, 3, "Sammler geben Wege auf: " + string.Join("; ", Sammler.Aufgaben.Skip(Mathf.Max(0, Sammler.Aufgaben.Count - aufgegeben))));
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
            var hs = Speicher.Fuer("Holz"); Assert.IsNotNull(hs); Assert.IsTrue(hs.Wachsen);
            St.Setze("Holz", St.Obergrenze("Holz")); yield return TestHilfen.Laufe(1.2f); float voll = hs.transform.localScale.y;
            St.Setze("Holz", 2); yield return TestHilfen.Laufe(1.2f); float leer = hs.transform.localScale.y;
            St.Setze("Holz", 40);
            Assert.Greater(voll, leer * 1.8f, "Holzstapel ändert seine Größe kaum");
        }

        [UnityTest, Order(6)]
        public IEnumerator Speicher_ZeigenDenVorratImLagerUndImFenster()
        {
            var tg = Speicher.Fuer("Fisch"); Assert.IsNotNull(tg, "kein Speicher für Fisch"); Assert.AreEqual("Trockengestell", tg.Titel);
            CollectionAssert.AreEquivalent(new[] { "Fleisch", "Fisch", "Fell" }, tg.Schluessel);
            var alt = tg.Schluessel.ToDictionary(k => k, k => St.Wert(k));
            // leer: nichts hängt; voll: alles
            foreach (var k in tg.Schluessel) St.Setze(k, 0);
            yield return TestHilfen.Laufe(0.8f);
            Assert.IsTrue(tg.Reihen.SelectMany(r => r.Stuecke).All(x => !x.activeSelf), "leeres Trockengestell zeigt Ware");
            StelleKamera(tg.transform.position, 5f, 0f); yield return TestHilfen.Laufe(1.5f);
            var leer = TestHilfen.Rendere(Camera.main); TestHilfen.Speichere(leer, "speicher_leer");
            foreach (var k in tg.Schluessel) St.Setze(k, St.Obergrenze(k));
            yield return TestHilfen.Laufe(0.8f);
            Assert.IsTrue(tg.Reihen.SelectMany(r => r.Stuecke).All(x => x.activeSelf), "volles Trockengestell zeigt nicht alles");
            var voll = TestHilfen.Rendere(Camera.main); TestHilfen.Speichere(voll, "speicher_voll");
            St.Setze("Fisch", St.Obergrenze("Fisch") / 2); St.Setze("Fell", 1);
            yield return TestHilfen.Laufe(0.8f);
            var fische = tg.Reihen.First(r => r.Schluessel == "Fisch").Stuecke; var felle = tg.Reihen.First(r => r.Schluessel == "Fell").Stuecke;
            Assert.AreEqual(Speicher.Sichtbar(St.Wert("Fisch"), St.Obergrenze("Fisch"), fische.Length), fische.Count(x => x.activeSelf), "halbe Fische");
            Assert.AreEqual(1, felle.Count(x => x.activeSelf), "ein Fell");
            // im linken Kasten: drei Zeilen mit Bestand / Obergrenze
            var aw = Object.FindFirstObjectByType<Auswahl>(); aw.WaehleObjekt(tg.transform); yield return TestHilfen.Laufe(0.6f);
            Assert.AreEqual("Trockengestell", aw.NameText.text);
            // Auswahlring: sichtbar von oben (Fläche nach oben) und außen um das Gestell
            var ring = Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).FirstOrDefault(m => m.name == "Auswahlring" && m.gameObject.activeInHierarchy);
            Assert.IsNotNull(ring, "kein Auswahlring um das Trockengestell");
            Assert.Greater(ring.sharedMesh.normals[0].y, 0.5f, "Auswahlring zeigt nach unten (von oben unsichtbar)");
            var umr = TestHilfen.Umriss(tg.transform);
            Assert.Greater(ring.sharedMesh.bounds.extents.x, 0.5f * Mathf.Max(umr.size.x, umr.size.z), "Auswahlring liegt unter dem Gestell");
            Assert.Greater(Object.FindFirstObjectByType<Auswahl>().Ringnetz.normals[0].y, 0.5f, "Ring für Menschen zeigt nach unten");
            for (int i = 0; i < 3; i++)
            {
                Assert.IsTrue(aw.SpeicherBalken[i].transform.parent.parent.gameObject.activeSelf, "Zeile " + i + " fehlt");
                string k = tg.Schluessel[i];
                Assert.AreEqual(k, aw.SpeicherTitel[i].text); Assert.AreEqual(St.Wert(k) + " / " + St.Obergrenze(k), aw.SpeicherWert[i].text);
                Assert.AreEqual(Mathf.Clamp01((float)St.Wert(k) / St.Obergrenze(k)), aw.SpeicherBalken[i].rectTransform.anchorMax.x, 0.02f, k + ": Balken");
            }
            StringAssert.Contains("Vorrat", aw.VerfassungText.text); StringAssert.Contains("Speichert: Fleisch, Fisch, Fell", aw.AngebotText.text);
            StelleKamera(tg.transform.position + Vector3.right * 0.4f, 6f, 0f); yield return TestHilfen.Laufe(1.5f);
            yield return TestHilfen.Bildschirmfoto("speicher_trockengestell");
            // ein Mensch gewählt: die Zeilen verschwinden
            aw.Waehle(Person.Alle.First(p => p != null)); yield return TestHilfen.Laufe(0.3f);
            Assert.IsFalse(aw.SpeicherBalken[0].transform.parent.parent.gameObject.activeSelf, "Speicherzeile bei einem Menschen");
            aw.WaehleAlle(new List<Auswahl.Ziel>());
            foreach (var kv in alt) St.Setze(kv.Key, kv.Value);
            // Korb: die Füllung steigt mit dem Vorrat
            var korb = Speicher.Fuer("Beeren"); Assert.AreEqual("Beerenkorb", korb.Titel); Assert.IsNotNull(korb.Fuellung);
            int beeren = St.Wert("Beeren");
            St.Setze("Beeren", 0); yield return TestHilfen.Laufe(0.8f); Assert.IsFalse(korb.Fuellung.gameObject.activeSelf, "leerer Korb zeigt Beeren");
            St.Setze("Beeren", 3); yield return TestHilfen.Laufe(0.8f); float wenig = korb.Fuellung.localPosition.y; Assert.IsTrue(korb.Fuellung.gameObject.activeSelf);
            St.Setze("Beeren", St.Obergrenze("Beeren")); yield return TestHilfen.Laufe(0.8f); float viel = korb.Fuellung.localPosition.y;
            Assert.Greater(viel, wenig + 0.04f, "Beeren steigen im Korb nicht");
            St.Setze("Beeren", beeren);
            // Übersicht des Lagers
            StelleKamera(Mitte, 14f, 200f); yield return TestHilfen.Laufe(2f);
            yield return TestHilfen.Bildschirmfoto("speicher_lager");
        }

        [UnityTest, Order(6)]
        public IEnumerator Speicher_SammlerLadenAmPassendenSpeicherAb()
        {
            int geprueft = 0;
            foreach (var s in Object.FindObjectsByType<Sammler>(FindObjectsSortMode.None))
            {
                var k = s.Hauptertrag; if (k == null) continue;
                var sp = s.Abladeort; Assert.IsNotNull(sp, s.name + ": kein Speicher für " + k);
                CollectionAssert.Contains(sp.Schluessel, k, s.name + " lädt " + k + " am " + sp.Titel + " ab"); geprueft++;
            }
            Assert.Greater(geprueft, 4, "zu wenige Sammler mit Ertrag");
            // wer gerade heimträgt, geht zum Speicher, nicht zum alten Ablageplatz am Feuer
            var traeger = Object.FindObjectsByType<Sammler>(FindObjectsSortMode.None).Where(s => s.Hauptertrag != null).ToList();
            Sammler erster = null; yield return TestHilfen.Laufe(90f, () => (erster = traeger.FirstOrDefault(s => s.Tut == "Abladen")) != null);
            Assert.IsNotNull(erster, "niemand hat in 90 s abgeladen");
            Assert.Less(TestHilfen.FlachAbstand(erster.transform.position, erster.Abladeort.Ablage.position), 1.6f, erster.name + " lädt nicht am " + erster.Abladeort.Titel + " ab");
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
                    var bg = k.GetComponent<Begleiter>();   // spielt es im Lager, ist die Mutter am Feuer: dann zählt der Spielring mit
                    float erlaubt = bg != null && bg.Spielt ? bg.Lagerweite + bg.SpielAussen : 6f;
                    if (d < erlaubt) nah++;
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
            // Gewitter: Blitzstrahl bis zum Boden, Donner kommt um die Schalllaufzeit später
            var gw = W.Blitzer; Assert.IsNotNull(gw, "Wetter hat kein Gewitter");
            Assert.IsNotNull(Object.FindFirstObjectByType<AudioListener>(), "niemand hört den Donner (kein AudioListener)");
            int sichtbare = gw.Sichtbare, donner = gw.Donner; StelleKamera(Mitte, 40f, 0f);
            W.Zustand = Wetter.Art.Gewitter;
            yield return TestHilfen.Laufe(40f, () => gw.Sichtbare > sichtbare && gw.Sichtbar);   // ein neuer Strahl, nicht der letzte Sturmblitz
            Assert.Greater(gw.Sichtbare, sichtbare, "Gewitter ohne sichtbaren Blitz"); Assert.IsTrue(gw.Sichtbar, "Blitzstrahl nicht zu sehen");
            yield return TestHilfen.Bildschirmfoto("wetter_gewitter");
            float blitzZeit = Time.time, erwartet = gw.LetzteEntfernung / gw.Schall;
            Assert.That(gw.LetzteEntfernung, Is.InRange(gw.NahMin - 1f, gw.FernMax + 1f), "Einschlag nicht in 40–220 m");
            yield return TestHilfen.Laufe(3f, () => gw.Donner > donner);
            Assert.Greater(gw.Donner, donner, "kein Donner nach dem Blitz");
            Assert.GreaterOrEqual(Time.time - blitzZeit + 0.15f, erwartet, "Donner kommt vor der Schalllaufzeit");
            Assert.Greater(W.Niederschlag, 0.6f, "Gewitter ohne Starkregen");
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
            // das Lagerfeuer erhellt viel mehr Raum als eine Fackel: Reichweite mindestens doppelt, Helligkeit mindestens dreifach
            var lf = Wirtschaft.Aktiv.Lagerfeuer.GetComponentInChildren<Light>();
            foreach (var fa in Wirtschaft.Aktiv.Fackeln)
            {
                var fl = fa.GetComponentInChildren<Light>(); if (fl == null) continue;
                Assert.GreaterOrEqual(lf.range, 2f * fl.range, "Lagerfeuer reicht kaum weiter als " + fa.name);
                Assert.GreaterOrEqual(lf.intensity, 3f * fl.intensity, "Lagerfeuer kaum heller als " + fa.name);
            }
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

        /// <summary>Im Entdeckten ohne Sicht ist der Zustand unbekannt: Tiere aus und nicht wählbar, Vorrat bleibt beim zuletzt gesehenen
        /// Stand, das Fenster sagt „Zustand unbekannt“. Sobald wieder jemand hinsieht, stimmt alles wieder.</summary>
        [UnityTest, Order(21)]
        public IEnumerator Sichtfeld_ImNebelKeinZustand()
        {
            var sf = Sichtfeld.Aktiv; var aw = Object.FindFirstObjectByType<Auswahl>();
            // ein Ort weit draußen, den gerade niemand sieht; ein Beerenstrauch wird für den Test dorthin gestellt
            Vector3 ort = Vector3.zero; bool frei = false;
            for (int i = 0; i < 16 && !frei; i++)
            {
                ort = Gelaende.AufBoden(Mitte + Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward * sf.Radius * 0.7f);
                frei = sf.Sichtbar(ort) < 0.05f && Person.Alle.All(p => p == null || TestHilfen.FlachAbstand(p.transform.position, ort) > sf.Sichtweite * 2f);
            }
            Assume.That(frei, "kein Ort im Nebel");
            var busch = Vorkommen.Alle.First(v => v != null); var altBusch = busch.transform.position;
            busch.transform.position = ort;
            var sm = Erwachsene().First(); var altSm = sm.transform.position; sm.enabled = false;
            var tier = Streuner.Alle.First(x => x != null && x.isActiveAndEnabled && x.GetComponent<Person>() == null && !Sichtfeld.Eigener(x.transform) && x.Lebensraum == Streuner.Raum.Land && x.Hoehe <= 0f);
            var altTier = tier.transform.position; tier.enabled = false; int altVorrat = busch.Vorrat;
            bool TierZuSehen() => tier.GetComponentsInChildren<Renderer>(true).Any(r => r.enabled);
            try
            {
                Stelle(tier, ort + Vector3.right * 1.5f); Stelle(sm, ort + Vector3.back * 1.5f);
                yield return TestHilfen.Laufe(1.2f);
                Assert.IsTrue(Sichtfeld.Gesehen(ort), "der Mensch sieht den Strauch nicht"); Assert.IsTrue(TierZuSehen(), "Tier neben dem Menschen unsichtbar");
                Assert.AreEqual(busch.Vorrat, busch.Gezeigt, "Strauch zeigt im Blick nicht den Vorrat");
                aw.WaehleAlle(new List<Auswahl.Ziel> { Auswahl.Ziel.Von(tier) }); yield return TestHilfen.Laufe(0.3f);
                Assert.AreEqual(1, aw.Gewaehlte.Count, "Tier im Blick nicht wählbar");
                // der Mensch geht weg: Gebiet bleibt entdeckt, der Zustand ist unbekannt
                Stelle(sm, altSm); yield return TestHilfen.Laufe(1.2f);
                Assert.Greater(sf.Entdeckt(ort), 0.5f, "Gebiet vergessen"); Assert.IsFalse(Sichtfeld.Gesehen(ort), "Gebiet noch im Blick");
                Assert.IsFalse(TierZuSehen(), "Tier im Nebel zu sehen");
                Assert.AreEqual(0, aw.Gewaehlte.Count, "Tier im Nebel bleibt gewählt");
                yield return TestHilfen.Bildschirmfoto("nebel_ohne_tier");
                aw.WaehleAlle(new List<Auswahl.Ziel> { Auswahl.Ziel.VonObjekt(busch.transform, TestHilfen.Umriss(busch.transform)) }); yield return TestHilfen.Laufe(0.3f);
                StringAssert.Contains("Zustand unbekannt", aw.TaetigkeitText.text, "Fenster nennt den Zustand im Nebel");
                aw.Waehle(null);
                int gesehen = busch.Gezeigt; busch.Vorrat = gesehen > busch.Max / 2 ? 0 : busch.Max;   // im Nebel ändert sich der Vorrat
                yield return TestHilfen.Laufe(1f);
                Assert.AreEqual(gesehen, busch.Gezeigt, "Strauch zeigt im Nebel den neuen Vorrat");
                // wieder hingehen: alles wird aktuell
                Stelle(sm, ort + Vector3.back * 1.5f); yield return TestHilfen.Laufe(1.2f);
                Assert.AreEqual(busch.Vorrat, busch.Gezeigt, "Strauch holt den Vorrat im Blick nicht nach"); Assert.IsTrue(TierZuSehen(), "Tier im Blick bleibt unsichtbar");
            }
            finally { aw.Waehle(null); Stelle(sm, altSm); sm.enabled = true; Stelle(tier, altTier); tier.enabled = true; busch.Vorrat = altVorrat; busch.transform.position = altBusch; }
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
                // Klick ins Leere: eine Bildstelle, unter der weder Wesen noch Weltobjekt noch Oberfläche liegt (Gras und Büsche sind wählbar)
                Vector2? leer = null;
                for (int gy = 3; gy < 9 && leer == null; gy++) for (int gx = 1; gx < 8 && leer == null; gx++)
                { var q = new Vector2(BildB * gx / 10f, BildH * gy / 10f); if (aw.Naechste(q) == null && !aw.UeberHud(q)) leer = q; }   // nicht auf Fenster, Leiste oder Banner: dort zählt ein Klick nicht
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
            // ein wacher Sammler (kein Handwerker, kein Tagschläfer im Zelt): nur der hat eine Angebotszeile mit Aufgabe
            var p = Person.Alle.First(x => x != null && x.Alter >= 18 && !x.ImZelt && x.GetComponent<Sammler>() is Sammler sx && sx.enabled && sx.Tut != "Schlafen");
            aw.Waehle(p); yield return TestHilfen.Laufe(0.5f);
            Assert.AreEqual(p.Name + " (" + p.Alter + ")", aw.NameText.text, "Alter steht nicht hinter dem Namen");
            Assert.IsTrue(aw.GeschlechtBild.gameObject.activeSelf, "Geschlechtszeichen fehlt");
            Assert.AreSame(p.Maennlich ? aw.ZeichenMaennlich : aw.ZeichenWeiblich, aw.GeschlechtBild.sprite, "falsches Geschlechtszeichen");
            Assert.IsFalse(aw.AlterText.gameObject.activeSelf, "eigene Alterszeile bei Menschen überflüssig");
            Assert.AreEqual(p.Tempo, aw.TempoBalken.rectTransform.anchorMax.x, 0.02f, "Tempobalken"); Assert.AreEqual(p.Kraft, aw.KraftBalken.rectTransform.anchorMax.x, 0.02f, "Kraftbalken");
            Assert.IsTrue(aw.EnergieBalken.transform.parent.parent.gameObject.activeSelf, "Energiebalken fehlt"); Assert.IsTrue(aw.MuedeBalken.transform.parent.parent.gameObject.activeSelf, "Müdigkeitsbalken fehlt");
            Assert.AreEqual(p.Koerper.EnergieAnteil, aw.EnergieBalken.rectTransform.anchorMax.x, 0.02f, "Energiebalken zeigt nicht die Energie");
            Assert.AreEqual(p.Koerper.Muedigkeit, aw.MuedeBalken.rectTransform.anchorMax.x, 0.02f, "Müdigkeitsbalken zeigt nicht die Müdigkeit");
            StringAssert.Contains("kcal", aw.KoerperText.text, "Körperzeile ohne kcal"); StringAssert.Contains("Bedarf", aw.KoerperText.text);
            StringAssert.DoesNotContain("Tempo", aw.GruppeText.text, "Tempo steht noch als Text da");
            Assert.IsTrue(aw.VerfassungBalken.transform.parent.gameObject.activeSelf, "Verfassungsbalken fehlt");
            Assert.That(aw.AngebotText.text, Does.Contain("Selbstständig").Or.Contain("Befohlen").Or.Contain("Aufgabe:"), "Angebotszeile sagt nicht, was der Mensch tut");
            var bild = TestHilfen.Rendere(aw.Portraetkamera, 256, 320); TestHilfen.Speichere(bild, "fenster_portraet");
            Assert.Greater(TestHilfen.Streuung(bild), 0.03f, "Porträt leer");
            yield return TestHilfen.Bildschirmfoto("fenster_mensch");
            // Zelt mit Bewohnern (nachts belegt)
            var zelt = TestHilfen.Weltobjekte("Zelt").First();
            var liste = (List<Auswahl.Ziel>)TestHilfen.Rufe(aw, "MitBewohnern", Auswahl.Ziel.VonObjekt(zelt, TestHilfen.Umriss(zelt)));
            aw.WaehleAlle(liste); yield return TestHilfen.Laufe(0.5f);
            StringAssert.Contains("Schlafplatz für 4", aw.AngebotText.text);
            if (liste.Count > 1) { StringAssert.Contains("Schläft hier", aw.AngebotText.text); Assert.IsTrue(aw.Kacheln.gameObject.activeSelf, "Bewohner des Zelts nicht als Kacheln"); }
            // das Fenster bleibt unter 60 % der Bildhöhe (Porträt und Kacheln schrumpfen, die Schrift nicht)
            yield return TestHilfen.Laufe(0.3f);
            var fe = new Vector3[4]; aw.Fenster.GetWorldCorners(fe); float bildH = aw.Fenster.GetComponentInParent<Canvas>().rootCanvas.pixelRect.height;
            Assert.LessOrEqual(fe[1].y - fe[0].y, bildH * aw.FensterHoeheMax + 2f, "Auswahlfenster höher als " + Mathf.RoundToInt(aw.FensterHoeheMax * 100f) + " % der Bildhöhe (Faktor " + aw.FensterFaktor.ToString("0.00") + ")");
            yield return TestHilfen.Bildschirmfoto("fenster_zelt");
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
            // Zugang: Bilanz „+3“ springt groß auf und schrumpft auf ihre Größe zurück
            St.Fuege("Holz", 3); yield return TestHilfen.EinBild();
            Assert.IsTrue(st.Pulsiert("Holz"), "Bilanz pulsiert nach einem Zugang nicht");
            StringAssert.StartsWith("+", holz.Bilanz.text, "Bilanz zeigt den Zugang nicht"); Assert.Greater(holz.Bilanz.rectTransform.localScale.x, 1.3f, "Bilanz springt nicht groß auf");
            for (int i = 0; i < 400 && st.Pulsiert("Holz"); i++) yield return TestHilfen.EinBild();
            yield return TestHilfen.EinBild(); Assert.AreEqual(1f, holz.Bilanz.rectTransform.localScale.x, 0.01f, "Bilanz schrumpft nicht auf ihre Größe");
            // Größe: Leiste und Einstellungsknopf füllen die Bildbreite, die Leiste bleibt flach genug
            Assert.IsNotNull(st.Einstellungen, "Einstellungsknopf fehlt");
            var le = new Vector3[4]; st.Leiste.GetWorldCorners(le); var ke = new Vector3[4]; st.Einstellungen.GetWorldCorners(ke);
            Assert.AreEqual(0f, le[0].x, 1f, "Leiste beginnt nicht am linken Rand"); var bild = st.Leinwand.pixelRect; Assert.AreEqual(bild.width, ke[2].x, 1f, "Einstellungsknopf sitzt nicht am rechten Rand");
            Assert.AreEqual(le[2].x, ke[0].x, 1f, "Lücke zwischen Leiste und Knopf"); Assert.AreEqual(bild.height, ke[1].y, 1f, "Knopf nicht oben");
            Assert.LessOrEqual(le[1].y - le[0].y, bild.height * st.HoeheMax + 1f, "Leiste höher als erlaubt");
            var naturW = UnityEngine.UI.LayoutUtility.GetPreferredWidth(st.Leiste) * st.Skala; Assert.LessOrEqual(naturW, le[2].x - le[0].x + 1f, "Posten ragen in den Knopf");
            StringAssert.Contains("°", st.BannerTemperatur.text, "Temperatur fehlt im Banner"); StringAssert.Contains(":", st.BannerUhr.text, "Uhrzeit fehlt");
            Assert.IsFalse(string.IsNullOrEmpty(st.BannerJahreszeit.text)); Assert.IsFalse(string.IsNullOrEmpty(st.BannerWetter.text));
            Assert.IsFalse(string.IsNullOrEmpty(st.BannerName.text), "Stammesname fehlt");
            {   // Felsband: Gestirn steht auf der Bahn bei der Tageszeit, Füllung reicht bis dorthin, Piktogramm passt zu Tag/Nacht
                var tag = Tagesverlauf.Aktiv; var g = (RectTransform)st.BannerSonne.transform.parent;
                Assert.AreEqual(tag.Zeit, g.anchorMin.x, 0.02f, "Gestirn steht nicht bei der Tageszeit");
                Assert.AreEqual(tag.Zeit, st.BannerFortschritt.rectTransform.anchorMax.x, 0.02f, "Tagesbahn nicht bis jetzt gefüllt");
                Assert.AreEqual(tag.Tageslicht > 0.3f ? st.BildSonne : st.BildMond, st.BannerGestirn.sprite, "Uhr-Piktogramm passt nicht zur Tageszeit");
                Assert.AreEqual(st.JahreszeitBilder[Mathf.Clamp(Jahresverlauf.Aktiv.Jahreszeit, 0, 3)], st.BannerJahreszeitPunkt.sprite, "Jahreszeit-Piktogramm falsch");
                var be = new Vector3[4]; st.BannerName.transform.parent.parent.GetComponent<RectTransform>().GetWorldCorners(be);
                // Mond: Abschnitt nennt die Phase; auf der Bahn steht nachts der Mond statt der Sonne
                string zusatz; Assert.AreEqual(Spielstatus.Mondname(tag.Mondphase, out zusatz), st.BannerMond.text, "Mondphase im Banner falsch");
                Assert.AreEqual(tag.Tageslicht <= 0.3f, st.BannerBahnMond.activeSelf, "Mond auf der Bahn passt nicht zu Tag/Nacht");
                Assert.Greater(be[0].y, 0f, "Felsband ragt unten aus dem Bild"); Assert.Less(be[2].x - be[0].x, st.Leinwand.pixelRect.width, "Felsband breiter als das Bild");
            }
            for (int i = 0; i < st.BannerChips.Length; i++) Assert.IsFalse(string.IsNullOrEmpty((string)TestHilfen.Rufe(st, "Bannerhinweis", i)), "Banner-Hinweis " + i + " leer");
            TestHilfen.PruefeSchrift(st);   // eine Schriftgröße überall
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

        // ================================================================ 27–32 Stammesstrategien
        static StrategieLeiste Leiste => Object.FindFirstObjectByType<StrategieLeiste>();
        static List<Sammler> Beteiligte => Object.FindObjectsByType<Sammler>(FindObjectsSortMode.None)
            .Where(s => s.enabled && s.GetComponent<Person>() is Person p && !p.Schwerverletzt && !s.Waechter).ToList();

        [UnityTest, Order(27)]
        public IEnumerator Strategie_AlleZumLagerUndZurueck()
        {
            Assert.IsNotNull(Leiste, "Strategieleiste fehlt in der Szene"); Assert.AreEqual(Strategie.Knoepfe.Length, Leiste.Knoepfe.Length);
            foreach (var r in Leiste.Rahmen) Assert.IsNotNull(r.transform.parent.Find("Bild").GetComponent<UnityEngine.UI.Image>().sprite, "Knopfbild fehlt: " + r.transform.parent.name);
            var e = new Eingabe();
            try
            {
                yield return e.Taste(Key.H);
                Assert.AreEqual(Strategie.Art.Lager, Strategie.Laufend, "Taste H wählt „Alle zum Lager“ nicht");
                var feuer = Mitte;
                yield return TestHilfen.Laufe(45f, () => Beteiligte.All(s => TestHilfen.FlachAbstand(s.transform.position, feuer) < 5f));
                var fern = Beteiligte.Where(s => TestHilfen.FlachAbstand(s.transform.position, feuer) >= 5f).Select(s => $"{s.name} {TestHilfen.FlachAbstand(s.transform.position, feuer):F1} m ({s.Tut})").ToList();
                Assert.IsEmpty(fern, "nicht am Feuer: " + string.Join(", ", fern));
                StringAssert.Contains("am Feuer", Strategie.Meldung); Assert.Greater(Strategie.Fortschritt, 0.99f, "Fortschrittsbalken nicht voll");
                Assert.IsTrue(Leiste.Balken[0].transform.parent.gameObject.activeSelf, "Fortschrittsbalken am Knopf fehlt");
                yield return TestHilfen.Bildschirmfoto("strategie_lager");
                yield return TestHilfen.Laufe(20f);   // sie bleiben, auch nach der Wartezeit von 15 s
                Assert.IsTrue(Beteiligte.All(s => TestHilfen.FlachAbstand(s.transform.position, feuer) < 5f), "jemand verlässt das Lager trotz Strategie");
                yield return e.Taste(Key.T);
                Assert.AreEqual(Strategie.Art.Selbst, Strategie.Laufend);
                yield return TestHilfen.Laufe(20f, () => Beteiligte.Any(s => s.Tut == "Hin" || s.Tut == "Arbeiten"));
                Assert.IsTrue(Beteiligte.Any(s => s.Tut == "Hin" || s.Tut == "Arbeiten"), "nach T geht niemand wieder an die Arbeit");
            }
            finally { e.Dispose(); }
        }

        [UnityTest, Order(28)]
        public IEnumerator Strategie_AlleSammelnUndEinzelbefehl()
        {
            var e = new Eingabe();
            try
            {
                yield return e.Taste(Key.G);
                Assert.AreEqual(Strategie.Art.Sammeln, Strategie.Laufend); Assert.IsTrue(Leiste.FeldSichtbar, "Auswahlfeld öffnet nicht");
                string sache = Strategie.Ressource;
                Assert.AreEqual(Strategie.Alles, sache, "G allein wählt eine bestimmte Sache statt alles");
                List<Sammler> Sammelnde() => Beteiligte.Where(s => s.GetComponent<Person>().Alter >= 12).ToList();
                yield return TestHilfen.Laufe(45f, () => Sammelnde().All(s => Strategie.SammeltGewaehltes(s.Aufgabe)));
                var andere = Sammelnde().Where(s => !Strategie.SammeltGewaehltes(s.Aufgabe)).Select(s => $"{s.name}: {s.Aufgabe} ({s.Tut})").ToList();
                Assert.IsEmpty(andere, "sammeln nicht: " + string.Join(", ", andere));
                var sachen = Sammelnde().Select(s => s.Aufgabe).Distinct().ToList();
                Assert.Greater(sachen.Count, 1, "bei „Alles sammeln“ holen alle dieselbe Sache: " + string.Join(", ", sachen));
                // Feld nach 6 s zu: G öffnet es wieder, ohne weiterzuschalten
                if (!Leiste.FeldSichtbar) { yield return e.Taste(Key.G); Assert.AreEqual(sache, Strategie.Ressource, "G bei geschlossenem Feld schaltet weiter"); Assert.IsTrue(Leiste.FeldSichtbar, "G öffnet das Feld nicht wieder"); }
                // noch einmal G bei offenem Feld: nächste Sache; Klick im Feld wählt eine bestimmte
                yield return e.Taste(Key.G);
                Assert.AreEqual(Strategie.Ressourcen[(System.Array.IndexOf(Strategie.Ressourcen, sache) + 1) % Strategie.Ressourcen.Length], Strategie.Ressource, "zweites G wählt nicht die nächste Sache");
                TestHilfen.PruefeSchrift(Object.FindFirstObjectByType<Spielstatus>());   // eine Schriftgröße auch im offenen Auswahlfeld
                yield return TestHilfen.EinBild();
                foreach (var et in Leiste.EintragTexte) Assert.LessOrEqual(et.preferredWidth, et.rectTransform.rect.width + 1f, "„" + et.text + "“ ragt aus dem Auswahlfeld");
                int pilze = System.Array.IndexOf(Strategie.Ressourcen, "Pilze sammeln");
                var rt = Leiste.Eintraege[pilze]; var ecken = new Vector3[4]; rt.GetWorldCorners(ecken);
                yield return TestHilfen.Bildschirmfoto("strategie_sammeln");
                rt.GetWorldCorners(ecken); yield return e.Klick((ecken[0] + ecken[2]) / 2f);
                Assert.AreEqual("Pilze sammeln", Strategie.Ressource, "Klick ins Auswahlfeld wählt nicht");
                yield return TestHilfen.Laufe(45f, () => Sammelnde().All(s => s.Aufgabe == "Pilze sammeln" || s.Ausgenommen));
                Assert.IsTrue(Sammelnde().All(s => s.Aufgabe == "Pilze sammeln"), "nach der Wahl im Feld sammeln nicht alle Pilze"); Assert.IsFalse(Leiste.FeldSichtbar, "Feld bleibt nach der Wahl offen");
                // Einzelbefehl nimmt nur den Befohlenen heraus
                var einer = Sammelnde().First(); var aufgabe = Aufgabe("Holz sammeln");
                einer.Uebernimm(aufgabe, TestHilfen.Weltobjekte("Totholz").Take(3).ToArray());
                yield return TestHilfen.Laufe(5f);
                Assert.IsTrue(einer.Ausgenommen, "Einzelbefehl nimmt nicht aus der Strategie"); Assert.AreEqual("Holz sammeln", einer.Aufgabe);
                yield return e.Taste(Key.G);   // Wechsel: alle wieder dabei
                yield return TestHilfen.Laufe(1f);
                Assert.IsFalse(einer.Ausgenommen, "Strategiewechsel holt den Befohlenen nicht zurück");
            }
            finally { e.Dispose(); }
        }

        [UnityTest, Order(29)]
        public IEnumerator Strategie_VerteidigenVertreibtRaubtier()
        {
            var wolf = Streuner.Alle.First(s => s.name.StartsWith("Wolf")); var altMitte = wolf.Mitte; var altR = wolf.Radius; var altWolf = wolf.transform.position;
            DerHund.enabled = false;
            try
            {
                var platz = FreierPlatz(12f, 6f); Stelle(wolf, platz); wolf.Mitte = platz; wolf.Radius = 1.5f;   // 12 m: unter 0,6 × Tagesradius (13,2), 6 m von jeder Fackel (Schutz 4,5)
                yield return TestHilfen.Laufe(0.5f);
                Assert.AreSame(wolf, Strategie.Gefahr(), "Wolf 12 m vor dem Lager gilt nicht als Gefahr");
                var e = new Eingabe(); try { yield return e.Taste(Key.V); } finally { e.Dispose(); }
                Assert.AreEqual(Strategie.Art.Verteidigen, Strategie.Laufend);
                bool rueckzug = false; int meiste = 0;
                yield return TestHilfen.Laufe(60f, () => { meiste = Mathf.Max(meiste, Strategie.Verteidiger(wolf.transform.position, 3f)); rueckzug |= wolf.Tut == "Rueckzug"; return rueckzug; });
                Assert.GreaterOrEqual(meiste, 2, $"Verteidiger erreichen den Wolf nicht ({Beteiligte.Count(s => s.Verteidigt)} verteidigen)");
                Assert.IsTrue(rueckzug, "Wolf zieht sich vor den Verteidigern nicht zurück");
                foreach (var s in Beteiligte.Where(s => s.GetComponent<Person>().Alter < 16 || s.GetComponent<Person>().Alter >= 55))
                    Assert.IsFalse(s.Verteidigt, s.name + " ist zu jung oder zu alt zum Verteidigen");
                yield return TestHilfen.Bildschirmfoto("strategie_verteidigen");
            }
            finally { Stelle(wolf, altWolf); wolf.Mitte = altMitte; wolf.Radius = altR; DerHund.enabled = true; }
        }

        [UnityTest, Order(30)]
        public IEnumerator Strategie_AlleJagenErlegenBeute()
        {
            if (St.Wert("Speere") < 4) St.Setze("Speere", 6);
            int treffer = Sammler.Treffer, fleisch = St.Wert("Fleisch"), erlegt = Streuner.Erlegte.Count;
            var e = new Eingabe(); try { yield return e.Taste(Key.J); } finally { e.Dispose(); }
            Assert.AreEqual(Strategie.Art.Jagen, Strategie.Laufend);
            yield return TestHilfen.Laufe(5f);
            var jaeger = Beteiligte.Where(s => s.GetComponent<Person>().Alter >= 16 && s.GetComponent<Person>().Alter < 55).ToList();
            Assert.IsTrue(jaeger.Any(s => s.Tut == "Pirsch" || s.Tut == "Wurf"), "niemand pirscht sich an: " + string.Join(", ", jaeger.Select(s => s.name + " " + s.Tut)));
            yield return TestHilfen.Laufe(180f, () => Sammler.Treffer > treffer);
            Assert.Greater(Sammler.Treffer, treffer, $"in 180 s kein Treffer ({Sammler.Wuerfe} Würfe)");
            Assert.Greater(Streuner.Erlegte.Count, erlegt, "erlegtes Tier nicht vermerkt");
            var tier = Streuner.Erlegte.Last().tier; Assert.IsFalse(tier.gameObject.activeSelf, "erlegtes Tier ist noch da");
            yield return TestHilfen.Laufe(90f, () => St.Wert("Fleisch") > fleisch);
            Assert.Greater(St.Wert("Fleisch"), fleisch, "Beute kommt nicht im Lager an");
            tier.Wiederkehr(); Streuner.Erlegte.RemoveAll(x => x.tier == tier);
            Assert.IsTrue(tier.gameObject.activeSelf, "Nachwuchs kehrt nicht zurück");
        }

        [UnityTest, Order(31)]
        public IEnumerator Strategie_ZelteUndErholen()
        {
            int kraeuter = St.Wert("Kraeuter");
            Strategie.Setze(Strategie.Art.Zelte);   // Z liegt auf QWERTZ an anderer Stelle als auf QWERTY: hier direkt
            List<Sammler> MitZelt() => Beteiligte.Where(s => s.Zelt != null).ToList();
            Assert.IsNotEmpty(MitZelt(), "niemand hat ein Zelt");
            yield return TestHilfen.Laufe(45f, () => MitZelt().All(s => s.GetComponent<Person>().ImZelt));
            var draussen = MitZelt().Where(s => !s.GetComponent<Person>().ImZelt).Select(s => s.name + " (" + s.Tut + ")").ToList();
            Assert.IsEmpty(draussen, "nicht im Zelt: " + string.Join(", ", draussen));
            yield return TestHilfen.Laufe(1f);
            foreach (var s in MitZelt())
            {   // das Schild über dem Zelt nennt jeden, der drin liegt
                var schild = s.Zelt.GetComponent<Zeltschild>(); Assert.IsNotNull(schild, "Zelt ohne Namensschild: " + s.Zelt.name);
                StringAssert.Contains(s.GetComponent<Person>().Name, schild.Text, "Name fehlt über " + s.Zelt.name);
            }
            StelleKamera(MitZelt()[0].Zelt.position, 14f, 0f); yield return TestHilfen.Laufe(1.5f);
            yield return TestHilfen.Bildschirmfoto("zelt_namen");
            yield return TestHilfen.Laufe(20f);
            Assert.IsTrue(MitZelt().All(s => s.GetComponent<Person>().ImZelt), "verlässt das Zelt am Tag trotz Strategie");
            var e = new Eingabe(); try { yield return e.Taste(Key.R); } finally { e.Dispose(); }
            Assert.AreEqual(Strategie.Art.Erholen, Strategie.Laufend);
            var feuer = Mitte;
            yield return TestHilfen.Laufe(45f, () => Beteiligte.All(s => TestHilfen.FlachAbstand(s.transform.position, feuer) < 5f));
            Assert.IsTrue(Beteiligte.All(s => !s.GetComponent<Person>().ImZelt), "jemand bleibt im Zelt");
            Assert.IsTrue(Beteiligte.All(s => TestHilfen.FlachAbstand(s.transform.position, feuer) < 5f), "nicht alle ruhen am Feuer");
            Assert.AreEqual(kraeuter, St.Wert("Kraeuter"), "Ausruhen verbraucht Kräuter");
        }

        [UnityTest, Order(32)]
        public IEnumerator Strategie_NachtGehtVor()
        {
            Strategie.Setze(Strategie.Art.Sammeln, "Beeren sammeln");
            yield return TestHilfen.Laufe(3f);
            Tag.Zeit = 0.98f; Tag.Anwenden();   // tiefe Nacht
            Assert.IsTrue(Wirtschaft.Nacht, "Testzeit ist keine Nacht");
            string[] nachts = { "Schlafen", "ZumSchlafplatz", "ZurWache", "Wache", "Zurueck", "Abladen" };
            yield return TestHilfen.Laufe(40f, () => Beteiligte.All(s => nachts.Contains(s.Tut)));
            var wach = Beteiligte.Where(s => !nachts.Contains(s.Tut)).Select(s => s.name + " " + s.Tut).ToList();
            Assert.IsEmpty(wach, "Strategie geht vor der Nachtruhe: " + string.Join(", ", wach));
        }

        // ================================================================ 40 Geräusche
        [UnityTest, Order(40)]
        public IEnumerator Geraeusche_JahreszeitWetterUndAuswahl()
        {
            var g = Geraeusche.Aktiv; Assert.IsNotNull(g, "keine Geräusche in der Szene");
            Assert.IsNotNull(Object.FindFirstObjectByType<AudioListener>(), "kein AudioListener");
            // Winternacht: die Winter-Nachtschleife ist zu hören, die Sommerschleifen nicht
            float blende = g.Blende; g.Blende = 50f;   // der Test treibt die Spielzeit schneller als die Überblendung (unskalierte Zeit)
            W.Automatisch = false; W.Zustand = Wetter.Art.Klar; Jahr.Setze(3); Tag.Zeit = 0f; Tag.Anwenden();
            yield return TestHilfen.Laufe(4f, () => g.Lautstaerke("Umgebung_Nacht_3") > 0.3f);
            Assert.Greater(g.Lautstaerke("Umgebung_Nacht_3"), 0.3f, "Winternacht nicht zu hören");
            Assert.Less(g.Lautstaerke("Umgebung_Tag_1") + g.Lautstaerke("Umgebung_Nacht_1"), 0.05f, "Sommer im Winter zu hören");
            // Regen im Sommer am Tag
            Jahr.Setze(1); Tag.Zeit = 0.5f; Tag.Anwenden(); W.Zustand = Wetter.Art.Regen;
            yield return TestHilfen.Laufe(10f, () => g.Lautstaerke("Regen") > 0.3f);
            Assert.Greater(g.Lautstaerke("Regen"), 0.3f, "Regen nicht zu hören");
            Assert.Greater(g.Lautstaerke("Umgebung_Tag_1"), 0.05f, "Sommertag nicht zu hören");
            W.Zustand = Wetter.Art.Klar; yield return TestHilfen.Laufe(6f);
            // Gewitter spielt einen aufgenommenen Donner
            Assert.Greater(W.Blitzer.NahKlaenge.Length, 0, "Gewitter ohne aufgenommenen Donner");
            // Auswahl: eine Frau wählen → Frauenlaut
            var aw = Object.FindFirstObjectByType<Auswahl>(); int vorher = g.Gespielt;
            var frau = Person.Alle.First(p => p != null && !p.Maennlich && p.Alter >= 18);
            aw.Waehle(frau); yield return TestHilfen.Laufe(0.3f);
            Assert.AreEqual("Frau", g.Letzter, "falscher Auswahllaut"); Assert.Greater(g.Gespielt, vorher, "kein Auswahllaut");
            var hund = DerHund.GetComponent<Streuner>();
            aw.WaehleAlle(new List<Auswahl.Ziel> { Auswahl.Ziel.Von(hund) }); yield return TestHilfen.Laufe(0.3f);
            Assert.AreEqual("Hund", g.Letzter, "Hund bellt nicht");
            aw.Waehle(null); g.Blende = blende;
        }

        [UnityTest, Order(40)]
        public IEnumerator Tierrufe_AusDemTierUndAusDerFerne()
        {
            var tr = Tierrufe.Aktiv; Assert.IsNotNull(tr, "keine Tierrufe in der Szene");
            Assert.AreEqual(Tierrufe.Tabelle.Length, tr.Rufe.Count, "nicht jeder Ruf der Tabelle hat Clips");
            foreach (var k in tr.Rufe) Assert.Greater(k.Clips.Length, 0, "keine Aufnahme für " + k.Name);
            bool stumm = tr.Stumm; tr.Stumm = false;
            try
            {
                // ein Wolf heult: 3D aus dem Wolf
                var wolf = Streuner.Alle.FirstOrDefault(x => x != null && x.isActiveAndEnabled && x.name.StartsWith("Wolf"));
                Assume.That(wolf != null, "kein Wolf in der Szene");
                int vorher = tr.Gespielt; tr.Spiele("Wolf_heult", wolf.transform);
                Assert.AreEqual("Wolf_heult", tr.Letzter); Assert.AreSame(wolf.transform, tr.LetzteQuelle); Assert.Greater(tr.Gespielt, vorher);
                yield return TestHilfen.Laufe(0.3f);
                Assert.IsTrue(tr.Klingt, "Wolfsgeheul klingt nicht");
                // Gänse in der Ferne: Ruf auch ohne Tier in der Nähe (Fern), Rentier nur mit Tier
                Assert.IsTrue(tr.Loese("Gaense"), "Gänse rufen nicht aus der Ferne");
                // Alarm: ein jagendes Raubtier ruft sofort
                vorher = tr.Gespielt; Assert.IsTrue(tr.Loese("Baer") || Streuner.Alle.All(x => x == null || !x.name.StartsWith("Hoehlenbaer")), "Bär brüllt nicht");
            }
            finally { tr.Stumm = stumm; }
        }

        [UnityTest, Order(40)]
        public IEnumerator Modellstil_SchalterWechseltBaeumeZelteMenschenUndTiere()
        {
            var ef = Einstellungsfenster.Aktiv; Assert.IsNotNull(ef, "kein Einstellungsfenster");
            Assert.IsNotNull(ef.StilLowPoly, "kein Knopf Low-Poly"); Assert.IsNotNull(ef.StilMeshy, "kein Knopf Meshy");
            var stile = Modellstil.Alle.Where(m => m != null).ToList();
            Assert.IsTrue(stile.Any(m => m.name.StartsWith("Laubbaum")), "kein umschaltbarer Laubbaum");
            Assert.IsTrue(stile.Any(m => m.name.StartsWith("Nadelbaum")), "kein umschaltbarer Nadelbaum");
            Assert.AreEqual(3, stile.Count(m => m.name.StartsWith("Zelt")), "nicht alle drei Zelte umschaltbar");
            var ohne = Person.Alle.Where(p => p != null && p.GetComponent<Modellstil>() == null).Select(p => p.name).ToArray();
            Assert.IsEmpty(ohne, "Menschen ohne Low-Poly-Fassung: " + string.Join(", ", ohne));
            Assert.IsTrue(stile.Any(m => m.name.StartsWith("Wolf_")), "kein umschaltbarer Wolf");
            Assert.IsTrue(stile.Any(m => m.name.StartsWith("Hirsch_")), "kein umschaltbarer Hirsch");
            var figuren = stile.Select(m => m.GetComponent<ClipSpieler>()).Where(c => c != null).ToList();
            Assert.IsTrue(figuren.All(c => c.Begleiter != null && c.Begleiter.transform.parent == c.transform), "umschaltbare Figur ohne Low-Poly-Begleiter");
            bool vorher = Modellstil.MeshyAn; Einstellungsfenster.Merken = false;
            try
            {
                foreach (var meshy in new[] { false, true })
                {
                    Modellstil.Setze(meshy); yield return TestHilfen.Laufe(0.2f);
                    foreach (var m in stile)
                    {
                        Assert.AreEqual(meshy, m.Meshy.activeSelf, m.name + ": Meshy-Gruppe falsch bei " + Modellstil.Name(meshy));
                        Assert.AreEqual(!meshy, m.LowPoly.activeSelf, m.name + ": Low-Poly-Gruppe falsch bei " + Modellstil.Name(meshy));
                        Assert.IsTrue(m.GetComponentsInChildren<Renderer>().Length > 0, m.name + " hat bei " + Modellstil.Name(meshy) + " kein Netz");
                    }
                    if (!meshy)
                        foreach (var c in figuren)
                            Assert.AreEqual(c.Aktuell, c.Begleiter.Aktuell, c.name + ": Low-Poly-Figur spielt nicht denselben Clip");
                    ef.Oeffne(); ef.Zeige();
                    Assert.Greater((meshy ? ef.StilMeshy : ef.StilLowPoly).color.r, (meshy ? ef.StilLowPoly : ef.StilMeshy).color.r, "der gewählte Knopf ist nicht hervorgehoben");
                    var baum = stile.First(m => m.name.StartsWith("Laubbaum"));
                    StelleKamera(baum.transform.position, 9f, 35f); ef.Schliesse(); yield return TestHilfen.Laufe(0.3f);
                    yield return TestHilfen.Bildschirmfoto(meshy ? "modellstil_meshy" : "modellstil_lowpoly");
                }
            }
            finally { Modellstil.Setze(vorher); Einstellungsfenster.Merken = true; ef.Schliesse(); }
        }

        [UnityTest, Order(40)]
        public IEnumerator Einstellungen_SteinknopfOeffnetReglerFenster()
        {
            var st = Object.FindFirstObjectByType<Spielstatus>(); var ef = Einstellungsfenster.Aktiv; var g = Geraeusche.Aktiv;
            Assert.IsNotNull(ef, "kein Einstellungsfenster"); Assert.IsNotNull(st.EinstellungsKoerper, "Einstellungsknopf ohne 3D-Körper");
            Assert.IsNotNull(st.EinstellungsSchatten, "Einstellungsknopf ohne Schatten"); Assert.AreEqual(6, ef.Regler.Length, "nicht sechs Regler");
            Assert.IsFalse(Einstellungsfenster.Offen, "Fenster ist beim Start offen");
            var alt = Einstellungsfenster.Schluessel.ToDictionary(k => k, Einstellungsfenster.Aktuell);
            Einstellungsfenster.Merken = false; var e = new Eingabe();
            try
            {
                var ek = new Vector3[4]; st.Einstellungen.GetWorldCorners(ek); var mitte = (Vector2)((ek[0] + ek[2]) * 0.5f);
                yield return e.Klick(mitte);
                yield return TestHilfen.Laufe(0.3f);
                if (!Einstellungsfenster.Offen && Eingabe.Echt)
                {   // kam der eingespielte Klick überhaupt an? (Fokus kann mitten im Lauf wechseln)
                    var mp = Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
                    bool drin = RectTransformUtility.RectangleContainsScreenPoint(st.Einstellungen, mitte, null);
                    Assert.IsTrue(drin, $"Knopfmitte {mitte} liegt nicht im eigenen Rechteck");
                    if ((mp - mitte).sqrMagnitude > 4f)
                    {
                        Debug.LogWarning($"Einstellungen-Test: Maus steht bei {mp}, Klick ging nach {mitte} – Eingabe kam nicht an, öffne direkt");
                        ef.Oeffne(); yield return TestHilfen.Laufe(0.3f);
                    }
                    else Assert.Fail($"Klick kam bei {mp} an, Knopf getroffen, Fenster bleibt zu");
                }
                Assert.IsTrue(Einstellungsfenster.Offen, "Klick auf den Steinknopf öffnet das Fenster nicht");
                Assert.AreEqual(-1, st.KnopfLage, "Steinknopf bleibt bei offenem Fenster nicht gedrückt");
                Assert.Less(st.EinstellungsKoerper.anchoredPosition.y, -1f, "Knopfkörper sinkt nicht ein");
                // Fenster liegt unter dem Knopf und im Bild
                var fe = new Vector3[4]; ef.Fenster.GetWorldCorners(fe);
                Assert.LessOrEqual(fe[1].y, ek[0].y + 1f, "Fenster überdeckt den Knopf"); Assert.GreaterOrEqual(fe[0].y, 0f, "Fenster ragt unten aus dem Bild");
                // Regler: Gesamt auf ein Viertel
                var r = ef.Regler.First(x => x.Schluessel == "Gesamt"); var se = new Vector3[4]; r.Spur.GetWorldCorners(se);
                var punkt = new Vector2(Mathf.Lerp(se[0].x, se[3].x, 0.25f), (se[0].y + se[1].y) * 0.5f);
                Assert.AreEqual(0.25f, Einstellungsfenster.Anteil(r.Spur, punkt), 0.02f, "Reglerspur rechnet falsch");
                if (Eingabe.Echt) yield return e.Klick(punkt); else Einstellungsfenster.Setze("Gesamt", Einstellungsfenster.Anteil(r.Spur, punkt));
                yield return TestHilfen.Laufe(0.2f);
                Assert.AreEqual(0.25f, g.Gesamt, 0.03f, "Regler ändert die Gesamtlautstärke nicht");
                Assert.AreEqual("25 %", r.Wert.text, "Prozentzahl folgt dem Regler nicht");
                Einstellungsfenster.Setze("Tiere", 0.4f); Assert.AreEqual(0.4f, Tierrufe.Aktiv.Lautstaerke, 1e-4f, "Tierrufe folgen dem Regler nicht");
                Einstellungsfenster.Setze("Donner", 0.3f); Assert.AreEqual(0.3f, W.Blitzer.Lautstaerke, 1e-4f, "Donner folgt dem Regler nicht");
                Einstellungsfenster.Zuruecksetzen(); Assert.AreEqual(Gestaltung.TonGesamt, g.Gesamt, 1e-4f, "Standard setzt nicht zurück");
                // Escape schließt
                if (Eingabe.Echt) yield return e.Taste(Key.Escape); else ef.Schliesse();
                yield return TestHilfen.Laufe(0.3f);
                Assert.IsFalse(Einstellungsfenster.Offen, "Escape schließt das Fenster nicht"); Assert.AreNotEqual(-1, st.KnopfLage, "Knopf bleibt gedrückt");
            }
            finally
            {
                ef.Schliesse(); foreach (var kv in alt) Einstellungsfenster.Anwenden(kv.Key, kv.Value); Einstellungsfenster.Merken = true; e.Dispose();
            }
        }

        // ================================================================ 41 Ernährung
        /// <summary>Ein Klon eines Stammesmitglieds (für Tests, die sterben lassen): zählt im Stamm mit, bis er tot ist.</summary>
        static Sammler Klon(string modell, Vector3 ort)
        {
            var vorlage = Object.FindObjectsByType<Sammler>(FindObjectsSortMode.None).First(s => s.enabled && s.name.StartsWith(modell) && s.GetComponent<Begleiter>() == null);
            var go = Object.Instantiate(vorlage.gameObject, vorlage.transform.parent); go.name = modell + "_Test";
            var schild = go.transform.Find("Namensschild"); if (schild != null) Object.DestroyImmediate(schild.gameObject);   // Person.Start baut ein eigenes
            go.GetComponent<Person>().Name = "Testa"; Stelle(go.transform, ort);
            return go.GetComponent<Sammler>();
        }

        [UnityTest, Order(41)]
        public IEnumerator Ernaehrung_JederHatEinenKoerperUndVerbrauchtNachTaetigkeit()
        {
            foreach (var p in Person.Alle.Where(x => x != null))
            {
                var k = p.Koerper; Assert.IsNotNull(k, p.Name + " ohne Körper");
                Assert.That(k.Tagesbedarf, Is.InRange(1000f, 3300f), p.Name + " (" + p.Alter + "): Tagesbedarf"); Assert.That(k.Groesse, Is.InRange(0.85f, 1.75f), p.Name + ": Größe");
            }
            var maenner = Erwachsene(true); Assert.GreaterOrEqual(maenner.Count, 2, "zu wenige Männer");
            var faeller = maenner[0]; var raster = maenner[1];
            var baeume = TestHilfen.Weltobjekte("Laubbaum", "Nadelbaum").OrderBy(t => TestHilfen.FlachAbstand(t.position, Mitte)).Take(6).ToArray();
            St.Setze("Faustkeile", Mathf.Max(5, St.Wert("Faustkeile")));
            faeller.Uebernimm(Befehle.Aufgaben.First(a => a.aufgabe.Name == "Holz sammeln").aufgabe, TestHilfen.Weltobjekte("Totholz", "Baumstumpf").OrderBy(t => TestHilfen.FlachAbstand(t.position, Mitte)).Take(4).ToArray());
            var platz = Hindernisse.Schiebe(Mitte + new Vector3(2.5f, 0f, 1f), 0.5f); Stelle(raster, platz); raster.Gehe(platz);
            raster.Selbststaendig = false;   // sonst geht er nach der Wartezeit von 15 s wieder an die Arbeit
            float f, r;
            try
            {
                yield return TestHilfen.Laufe(3f);
                float f0 = faeller.GetComponent<Koerper>().VerbrauchHeute, r0 = raster.GetComponent<Koerper>().VerbrauchHeute;
                yield return TestHilfen.Laufe(40f);
                f = faeller.GetComponent<Koerper>().VerbrauchHeute - f0; r = raster.GetComponent<Koerper>().VerbrauchHeute - r0;
            }
            finally { raster.Selbststaendig = true; }
            Debug.Log($"[Ernährung] 40 s: Holzsammler {f:F0} kcal, Rastender {r:F0} kcal");
            Assert.Greater(f, r * 1.6f, "Holzsammeln verbraucht nicht mehr als Rasten");
            var bmr = raster.GetComponent<Koerper>().Grundumsatz; Assert.AreEqual(bmr * Ernaehrung.Wirksam(1.4f) * raster.GetComponent<Koerper>().Kaelte * 40f / Ernaehrung.TagDauer, r, r * 0.25f, "Rasten ≈ 1,22 × Grundumsatz (MET 1,4)");
        }

        [UnityTest, Order(42)]
        public IEnumerator Ernaehrung_ImbissMachtSattUndLeeresLagerMachtLangsam()
        {
            // volles Lager: wer ausgehungert ist, isst beim Imbiss, bis er satt ist; das Lager nimmt ab
            St.Setze("Fleisch", 20); St.Setze("Beeren", 10); St.Setze("Wasser", 30); St.Reste.Clear();
            var alle = Koerper.Alle.Where(k => k != null && !k.Tot).ToList();
            foreach (var k in alle) k.Energie = 0.05f * k.Kapazitaet;
            float vorrat = St.VorratKcal();
            yield return TestHilfen.Laufe(2.5f);
            Assert.IsTrue(alle.All(k => k.EnergieAnteil > 0.9f), "nicht satt: " + string.Join(", ", alle.Where(k => k.EnergieAnteil <= 0.9f).Select(k => Person.NameVon(k))));
            Assert.Less(St.VorratKcal(), vorrat - alle.Sum(k => 0.8f * k.Kapazitaet), "Lager nimmt nicht ab"); Assert.IsFalse(St.Hunger, "Hunger trotz vollem Lager");
            Assert.AreEqual(0, St.Wert("Beeren"), "Beeren nicht zuerst gegessen");
            // leeres Lager: die Energie bleibt leer, die Verfassung fällt, das Tempo sinkt
            foreach (var k in Ernaehrung.Speisefolge) St.Setze(k, 0); St.Reste.Clear();
            var mann = Erwachsene(true).First(); var kp = mann.GetComponent<Koerper>(); var p = mann.GetComponent<Person>();
            kp.Energie = 0f; kp.Reserve = 0.45f * kp.ReserveVoll; kp.Muedigkeit = 0.5f;
            yield return TestHilfen.Laufe(2f);
            Assert.IsTrue(St.Hunger, "Stamm meldet keinen Hunger"); Assert.IsTrue(kp.Hungert);
            Assert.Less(p.Verfassung(), 0.8f, "Verfassung trotz Hunger gut"); Assert.Less(p.Tempo, p.Tempofaktor * 0.95f, "Hunger macht nicht langsamer");
            Assert.Less(mann.TempoWirksam, mann.Tempo * p.Tempofaktor + 1e-3f);
            StringAssert.Contains("hungert", p.VerfassungText());
            var aw = Object.FindFirstObjectByType<Auswahl>(); aw.Waehle(p); yield return TestHilfen.Laufe(0.5f);
            Assert.AreEqual(aw.Schlecht, aw.EnergieBalken.color, "Energiebalken unter 25 % nicht rot");
            yield return TestHilfen.Bildschirmfoto("fenster_hunger");
            aw.Waehle(null);
        }

        [UnityTest, Order(43)]
        public IEnumerator Ernaehrung_UebermuedeteSchlafenAmTag()
        {
            var mann = Erwachsene(true).First(); var kp = mann.GetComponent<Koerper>();
            kp.Muedigkeit = 0.95f;
            yield return TestHilfen.Laufe(90f, () => mann.Tut == "Schlafen");
            Assert.AreEqual("Schlafen", mann.Tut, "übermüdet, aber er schläft nicht (" + mann.Tut + ")");
            Assert.IsTrue(kp.Schlaeft); float m0 = kp.Muedigkeit;
            yield return TestHilfen.Laufe(5f);
            Assert.Less(kp.Muedigkeit, m0, "Schlaf senkt die Müdigkeit nicht");
            kp.Muedigkeit = 0.4f;
            yield return TestHilfen.Laufe(25f, () => mann.Tut != "Schlafen");
            Assert.AreNotEqual("Schlafen", mann.Tut, "ausgeschlafen, aber er steht nicht auf");
        }

        [UnityTest, Order(44)]
        public IEnumerator Ernaehrung_KraftlosAmEndeTodUndGrab()
        {
            var aw = Object.FindFirstObjectByType<Auswahl>();
            int maenner = St.Wert("Maenner");
            var klon = Klon("Mann", FreierPlatz(16f)); var kp = klon.GetComponent<Koerper>(); var p = klon.GetComponent<Person>();
            yield return TestHilfen.Laufe(1f);
            St.ZaehleMenschen(); Assert.AreEqual(maenner + 1, St.Wert("Maenner"), "Klon zählt nicht mit");
            Koerper.GrabNach = 3f; int tote = Koerper.Tote.Count;
            try
            {
                foreach (var k in Ernaehrung.Speisefolge) St.Setze(k, 0); St.Reste.Clear();
                // kraftlos: nur noch leichte Arbeit
                kp.Energie = 0f; kp.Reserve = 0.4f * kp.ReserveVoll; kp.Muedigkeit = 0.3f; kp.Rechne();
                Assert.IsTrue(kp.Kraftlos, "Verfassung " + kp.Verfassung);
                klon.Uebernimm(Befehle.Aufgaben.First(a => a.aufgabe.Name == "Baum fällen").aufgabe, TestHilfen.Weltobjekte("Laubbaum").Take(3).ToArray());
                klon.Befohlen = false; yield return TestHilfen.Laufe(8f);
                Assert.IsTrue(Ernaehrung.Leicht(klon.Aufgabe) || klon.Tut == "Steht", "kraftlos und doch schwere Arbeit: " + klon.Aufgabe + " (" + klon.Tut + ")");
                // am Ende: geht ans Feuer und legt sich hin
                kp.Reserve = 0.2f * kp.ReserveVoll; kp.Rechne(); Assert.IsTrue(kp.AmEnde, "Verfassung " + kp.Verfassung);
                aw.Waehle(p);
                // Lager leer halten (Sammler liefern weiter ab, sonst isst er sich wieder hoch) und die Reserve halten, bis er liegt
                bool Haelt() { foreach (var k in Ernaehrung.Speisefolge) St.Setze(k, 0); St.Reste.Clear(); kp.Energie = 0f; kp.Reserve = Mathf.Clamp(kp.Reserve, 0.15f * kp.ReserveVoll, 0.2f * kp.ReserveVoll); return kp.Liegt; }
                yield return TestHilfen.Laufe(120f, Haelt);
                Assert.IsTrue(kp.Liegt, "am Ende, aber er legt sich nicht hin (" + klon.Tut + ")");
                Assert.Less(TestHilfen.FlachAbstand(klon.transform.position, Mitte), 10f, "liegt nicht am Feuer bzw. Zelt");
                Assert.IsTrue(Meldungen.Verlauf.Any(m => m.Contains("am Ende")), "keine Meldung „am Ende“");
                yield return TestHilfen.Bildschirmfoto("fenster_am_ende");
                // Tod
                kp.Reserve = 0f; yield return TestHilfen.Laufe(1f);
                Assert.IsTrue(kp.Tot && p.Tot, "stirbt nicht bei leerer Reserve"); Assert.AreEqual("verhungert", kp.Todesgrund);
                Assert.IsTrue(Meldungen.Verlauf.Last(m => m.Contains("Testa")).Contains("verhungert"), "keine Todesmeldung");
                Assert.AreEqual(tote + 1, Koerper.Tote.Count); Assert.AreEqual(maenner, St.Wert("Maenner"), "Stamm zählt den Toten noch");
                Assert.IsFalse(Person.Alle.Contains(p)); Assert.IsFalse(Sammler.Alle.Contains(klon)); Assert.IsFalse(aw.Gewaehlte.Any(z => z != null && z.P == p), "Auswahl hält den Toten");
                var ort = kp.Grabplatz(); bool imZelt = p.ImZelt; var zelt = klon.Zelt;
                if (imZelt) Assert.Greater(TestHilfen.FlachAbstand(ort, zelt.position), 1.8f, "Grab im Zelt statt dahinter");
                yield return TestHilfen.Laufe(4f);
                Assert.IsTrue(klon == null, "der Tote verschwindet nicht");
                var grab = Grab.Alle.LastOrDefault(); Assert.IsNotNull(grab, "kein Grab"); Assert.AreEqual("Grab_Testa", grab.name);
                Assert.Less(TestHilfen.FlachAbstand(grab.transform.position, ort), 0.1f, "Grab nicht an der Stelle");
                Assert.GreaterOrEqual(grab.transform.childCount, 8, "Grabhügel zu klein"); StringAssert.Contains("verhungert", Befehle.Beschreibung(grab.name));
                StelleKamera(grab.transform.position, 6f, 30f); yield return TestHilfen.Laufe(0.5f);
                yield return TestHilfen.Bildschirmfoto("grab");
            }
            finally { if (klon != null) Object.Destroy(klon.gameObject); Koerper.GrabNach = 20f; aw.Waehle(null); }
        }

        [UnityTest, Order(45)]
        public IEnumerator Ernaehrung_KinderFolgenNachDemTodDerMutterEinerAnderenFrau()
        {
            var kind = Object.FindObjectsByType<Begleiter>(FindObjectsSortMode.None).First(b => b.enabled && b.Folgt);
            var mutter = Klon("Frau", kind.transform.position + new Vector3(1f, 0f, 0f));
            yield return TestHilfen.Laufe(1f);
            kind.Mutter = mutter; Koerper.GrabNach = 2f;
            try
            {
                yield return TestHilfen.Laufe(1f);
                mutter.GetComponent<Koerper>().Stirb("verhungert");
                yield return TestHilfen.Laufe(3f);
                Assert.IsNotNull(kind.Mutter, "Kind sucht sich keine andere Frau"); Assert.AreNotSame(mutter, kind.Mutter, "Kind folgt der Toten");
                Assert.IsFalse(kind.Mutter.GetComponent<Person>().Tot);
            }
            finally { if (mutter != null) Object.Destroy(mutter.gameObject); Koerper.GrabNach = 20f; }
        }

        // ================================================================ 46 Feiern
        [UnityTest, Order(46)]
        public IEnumerator Strategie_FeiernAmTotempfahl()
        {
            var st = St; var wi = Wirtschaft.Aktiv; st.Zusammenhalt = 0.5f;
            Assert.IsTrue(Leiste.Taste("F"), "Taste F gehört zu keinem Knopf");
            try
            {
                Assert.AreEqual(Strategie.Art.Feiern, Strategie.Laufend, "F wählt „Feiern“ nicht");
                var totem = Strategie.Totem; Assert.IsNotNull(totem, "kein Totempfahl als Festplatz gefunden");
                Assert.Less(TestHilfen.FlachAbstand(Strategie.Festplatz, totem.position), 0.01f);
                yield return TestHilfen.Laufe(60f, () => Beteiligte.Count(s => s.AmFest) >= Beteiligte.Count * 0.8f);
                var da = Beteiligte.Where(s => s.AmFest).ToList();
                Assert.GreaterOrEqual(da.Count, Beteiligte.Count * 0.8f, "zu wenige am Fest: " + string.Join(", ", Beteiligte.Where(s => !s.AmFest).Select(s => s.name + " (" + s.Tut + ")")));
                foreach (var s in da) Assert.Less(TestHilfen.FlachAbstand(s.transform.position, totem.position), Strategie.FestRadius + 1.5f, s.name + " feiert nicht am Totempfahl");
                StringAssert.Contains("Feiern am Totempfahl", Strategie.Meldung); StringAssert.Contains("Zusammenhalt", Strategie.Meldung);
                // Tanzen: der Reigen dreht sich
                yield return TestHilfen.Laufe(31f, () => Strategie.FestPhase == "Tanzen" && Strategie.Tanzzeit % Strategie.TanzDauer < 8f);
                Assert.AreEqual("Tanzen", Strategie.FestPhase);
                var taenzer = da.First(s => s.AmFest); var vorher = taenzer.transform.position;
                yield return TestHilfen.Laufe(3f);
                Assert.AreEqual("Tanzen", taenzer.GetComponent<Koerper>().Taetigkeit, "tanzt nicht"); Assert.IsTrue(taenzer.GetComponent<Koerper>().Feiert);
                Assert.Greater(TestHilfen.FlachAbstand(vorher, taenzer.transform.position), 0.3f, "der Reigen dreht sich nicht");
                StringAssert.Contains("Tanzt", taenzer.GetComponent<Person>().Taetigkeit());
                StelleKamera(totem.position, 9f, 35f); yield return TestHilfen.Laufe(0.3f);
                yield return TestHilfen.Bildschirmfoto("feiern");
                // Erholung und Festmahl
                var k = taenzer.GetComponent<Koerper>(); k.Muedigkeit = 0.6f; k.Energie = 0.4f * k.Kapazitaet; float opfer = wi.OpferHeute, gegessen = wi.GegessenHeute;
                yield return TestHilfen.Laufe(3f);
                Assert.Greater(k.EnergieAnteil, 0.9f, "Festmahl: wer unter 60 % fällt, isst nicht nach");
                Assert.Greater(wi.OpferHeute, opfer, "keine Opfergabe beim Festmahl");
                yield return TestHilfen.Laufe(20f);
                Assert.Less(k.Muedigkeit, 0.6f - 0.05f, "das Fest erholt nicht (Müdigkeit " + k.Muedigkeit.ToString("F2") + ")");
                // Beten
                yield return TestHilfen.Laufe(31f, () => Strategie.FestPhase == "Beten");
                Assert.AreEqual("Beten", Strategie.FestPhase); yield return TestHilfen.Laufe(1f);
                StringAssert.Contains("Betet zum Totempfahl", taenzer.GetComponent<Person>().Taetigkeit());
                Assert.Greater(st.Zusammenhalt, 0.62f, "Zusammenhalt steigt beim Fest nicht");
                var hw = Object.FindFirstObjectByType<Handwerker>(); if (hw != null) Assert.IsTrue(hw.Feiert, "Handwerker feiert nicht mit");
            }
            finally { Strategie.Setze(Strategie.Art.Selbst); st.Zusammenhalt = 0.5f; }
            yield return TestHilfen.Laufe(20f, () => Beteiligte.Any(s => s.Tut == "Hin" || s.Tut == "Arbeiten"));
            Assert.IsTrue(Beteiligte.Any(s => s.Tut == "Hin" || s.Tut == "Arbeiten"), "nach dem Fest geht niemand wieder an die Arbeit");
        }

        [UnityTest, Order(47)]
        public IEnumerator Strategie_LagerAbbauenWandernAufbauen()
        {
            var lu = Lagerumzug.Aktiv; Assert.IsNotNull(lu, "Lagerumzug fehlt"); var sl = Leiste;
            int iu = System.Array.FindIndex(Strategie.Knoepfe, x => x.Art == Strategie.Art.Umzug);
            var feuer = Wirtschaft.Aktiv.Lagerfeuer; var start = feuer.transform.position;
            var abstaende = lu.Teile.ToDictionary(t => t, t => TestHilfen.FlachAbstand(t.T.position, start));
            var sm = Beteiligte.First(s => s.GetComponent<Person>().Alter >= 12); var smLager = sm.Lager - start;
            var hw = Object.FindFirstObjectByType<Handwerker>();
            Assert.GreaterOrEqual(lu.Teile.Count, 20, "zu wenige Lagerteile erfasst: " + string.Join(", ", lu.Teile.Select(t => t.Name)));
            foreach (var n in new[] { "Zelt", "Fackel", "Holzstapel", "Trockengestell", "Vorratsgrube", "Totem", "Lagerfeuer" })
                Assert.IsTrue(lu.Teile.Any(t => t.Name.StartsWith(n)), n + " gehört nicht zum Lager");
            int holz = St.Wert("Holz"), beeren = St.Wert("Beeren");
            try
            {
                // Abbau: Knopf U, die Bauleute packen Teil für Teil, das Feuer zuletzt
                Assert.IsTrue(sl.Taste("U"), "Taste U gehört zu keinem Knopf");
                Assert.AreEqual(Strategie.Art.Umzug, Strategie.Laufend); Assert.AreEqual(Lagerumzug.Phase.Abbau, Lagerumzug.Stand);
                Assert.AreEqual(-1, sl.Lage(iu), "der laufende Knopf ist nicht eingedrückt");
                // Zelte bauen sich in Stufen ab: mindestens eines zeigt unterwegs eine Baustufe (Gerüst oder halbe Hülle)
                var zeltbauten = Object.FindObjectsByType<Zeltbau>(FindObjectsSortMode.None);
                Assert.AreEqual(3, zeltbauten.Length, "nicht jedes Zelt hat Baustufen");
                bool abbauStufe = false, aufbauStufe = false;
                bool InStufe() => zeltbauten.Any(z => z.Stufe >= 0 && z.Stufe < z.Stufen.Length && z.Stufen[z.Stufe].activeInHierarchy);
                yield return TestHilfen.Laufe(30f, () => { abbauStufe |= InStufe(); return lu.Verpackt >= lu.Teile.Count / 2; });
                Assert.Greater(lu.Verpackt, 0, "niemand baut ab: " + string.Join(", ", Beteiligte.Select(s => s.name + " (" + s.Tut + ")")));
                Assert.IsTrue(Beteiligte.Any(s => s.Tut == "Bauen"), "niemand ist beim Abbauen");
                Assert.IsTrue(lu.Teile.Where(t => t.Feuer).All(t => !t.Weg) || lu.Teile.Where(t => !t.Feuer).All(t => t.Weg), "das Feuer wurde vor den anderen Teilen eingepackt");
                StringAssert.Contains("Teile verpackt", Strategie.Meldung);
                StelleKamera(start, 14f, 35f); yield return TestHilfen.Laufe(0.3f); yield return TestHilfen.Bildschirmfoto("umzug_abbau");
                yield return TestHilfen.Laufe(120f, () => { abbauStufe |= InStufe(); return Lagerumzug.Stand == Lagerumzug.Phase.Unterwegs; });
                Assert.IsTrue(abbauStufe, "beim Abbau zeigt kein Zelt eine Baustufe");
                Assert.AreEqual(Lagerumzug.Phase.Unterwegs, Lagerumzug.Stand, "Abbau wird nicht fertig: " + string.Join(", ", lu.Teile.Where(t => !t.Weg).Select(t => t.Name)));
                yield return TestHilfen.Laufe(1f);   // die letzten Teile schrumpfen noch
                foreach (var t in lu.Teile) if (t.T != feuer.transform) Assert.IsFalse(t.T.gameObject.activeSelf, t.Name + " steht noch");
                Assert.IsFalse(feuer.GetComponentsInChildren<Renderer>().Any(r => r.enabled), "das Feuer ist noch zu sehen");
                Assert.IsTrue(Lagerumzug.Gepackt);
                Assert.AreEqual(holz, St.Wert("Holz"), 2, "Vorräte gehen beim Abbau verloren (Holz)"); Assert.AreEqual(beeren, St.Wert("Beeren"), 2, "Vorräte gehen beim Abbau verloren (Beeren)");
                Assert.AreEqual("Lager aufbauen", Strategie.TitelVon(Strategie.Knoepfe[iu]), "der Knopf heißt unterwegs nicht „Lager aufbauen“");
                yield return TestHilfen.Laufe(0.2f);
                Assert.AreSame(sl.BildAufbauen, sl.Bilder[iu].sprite, "der Knopf zeigt unterwegs nicht das Aufbaubild");
                Assert.Greater(lu.Buendelzahl, 3, "kaum jemand trägt ein Bündel");
                Assert.IsTrue(Beteiligte.Where(s => s.GetComponent<Person>().Alter >= 12).All(s => s.Zelt == null || !s.GetComponent<Person>().ImZelt), "jemand liegt noch in einem eingepackten Zelt");

                // Wandern: Rechtsklick ins Wasser geht nicht, auf freien Boden führt er den Stamm
                Vector3 ziel = Vector3.zero; bool gefunden = false;
                for (int r = 22; r <= 40 && !gefunden; r += 6)
                    for (int w = 0; w < 360 && !gefunden; w += 30)
                    {
                        var p = Gelaende.AufBoden(start + Quaternion.Euler(0f, w, 0f) * Vector3.forward * r);
                        if (lu.Passt(p, out _) && !Hindernisse.Drin(p, 1.5f)) { ziel = p; gefunden = true; }
                    }
                Assert.IsTrue(gefunden, "kein freier Platz für das Lager im Umkreis");
                Vector3? nass = null;
                for (int r = 10; r < 200 && nass == null; r += 5) for (int w = 0; w < 360; w += 15) { var p = start + Quaternion.Euler(0f, w, 0f) * Vector3.forward * r; if (Gelaende.HoeheBei(p) < Gelaende.Aktiv.Wasser - 0.3f) { nass = p; break; } }
                if (nass != null) { Assert.IsFalse(lu.Ziehe(nass.Value), "der Stamm zieht ins Wasser"); StringAssert.Contains("Wasser", lu.Meldung); }
                StelleKamera(ziel, 20f, 35f); yield return TestHilfen.Laufe(0.2f);
                Befehle.Aktiv.Befehl(Camera.main.WorldToScreenPoint(ziel));   // Rechtsklick auf den Boden
                if (TestHilfen.FlachAbstand(feuer.transform.position, ziel) > 1f) Assert.IsTrue(lu.Ziehe(ziel), "Ziehe verweigert einen freien Platz: " + lu.Meldung);
                Assert.Less(TestHilfen.FlachAbstand(feuer.transform.position, ziel), 3f, "der Zugpunkt liegt nicht am Ziel");
                Assert.Less(TestHilfen.FlachAbstand(sm.Lager - feuer.transform.position, smLager), 0.05f, "die Ablage wandert nicht mit");
                yield return TestHilfen.Laufe(90f, () => Beteiligte.Count(s => TestHilfen.FlachAbstand(s.transform.position, ziel) < 5f) >= Beteiligte.Count * 0.85f);
                var fehlen = Beteiligte.Where(s => TestHilfen.FlachAbstand(s.transform.position, ziel) >= 5f).Select(s => s.name + " (" + s.Tut + ")").ToList();
                Assert.LessOrEqual(fehlen.Count, Beteiligte.Count * 0.15f, "nicht mitgezogen: " + string.Join(", ", fehlen));
                StringAssert.Contains("beim Zug", Strategie.Meldung);
                Assert.IsFalse(feuer.GetComponentsInChildren<Renderer>().Any(r => r.enabled) || lu.Teile.Any(t => t.T != feuer.transform && t.T.gameObject.activeSelf), "unterwegs steht wieder ein Lagerteil: " + string.Join(", ", lu.Teile.Where(t => !t.Weg).Select(t => t.Name)));
                if (hw != null) { yield return TestHilfen.Laufe(30f, () => !hw.Geht); Assert.Less(TestHilfen.FlachAbstand(hw.transform.position, ziel), 5f, "der Handwerker geht nicht mit"); }
                StelleKamera(ziel, 12f, 35f); yield return TestHilfen.Laufe(0.3f); yield return TestHilfen.Bildschirmfoto("umzug_unterwegs");

                // Aufbau: derselbe Knopf, Feuer zuerst, alle Teile in gleichem Abstand wie vorher
                Assert.IsTrue(sl.Taste("U")); Assert.AreEqual(Lagerumzug.Phase.Aufbau, Lagerumzug.Stand, "Aufbau beginnt nicht: " + lu.Meldung);
                Assert.Less(TestHilfen.FlachAbstand(feuer.transform.position, ziel), 6.5f, "das Lager wird zu weit vom Zugpunkt aufgebaut");
                yield return TestHilfen.Laufe(150f, () => { aufbauStufe |= InStufe(); return Lagerumzug.Stand == Lagerumzug.Phase.Steht; });
                Assert.IsTrue(aufbauStufe, "beim Aufbau zeigt kein Zelt eine Baustufe");
                foreach (var z in zeltbauten) { Assert.AreEqual(z.Stufen.Length, z.Stufe, z.name + " ist nach dem Aufbau nicht fertig"); Assert.IsFalse(z.Stufen.Any(x => x.activeSelf), z.name + " zeigt noch ein Gerüst"); }
                Assert.AreEqual(Lagerumzug.Phase.Steht, Lagerumzug.Stand, "Aufbau wird nicht fertig: " + string.Join(", ", lu.Teile.Where(t => t.Weg).Select(t => t.Name)));
                Assert.AreEqual(Strategie.Art.Selbst, Strategie.Laufend, "nach dem Aufbau arbeitet nicht wieder jeder für sich");
                var mitte = feuer.transform.position;
                foreach (var t in lu.Teile)
                {
                    Assert.IsTrue(t.T.gameObject.activeInHierarchy, t.Name + " fehlt im neuen Lager");
                    Assert.AreEqual(abstaende[t], TestHilfen.FlachAbstand(t.T.position, mitte), 0.05f, t.Name + " steht anders als im alten Lager");
                }
                Assert.IsTrue(feuer.GetComponentsInChildren<Renderer>().Any(r => r.enabled), "das Feuer ist nicht zu sehen");
                Assert.AreEqual(0, lu.Buendelzahl, "Bündel bleiben auf dem Rücken");
                Assert.AreEqual("Lager abbauen", Strategie.TitelVon(Strategie.Knoepfe[iu]));
                yield return TestHilfen.Laufe(12f); Assert.IsTrue(feuer.Brennt, "das Feuer brennt im neuen Lager nicht");
                StelleKamera(mitte, 14f, 35f); yield return TestHilfen.Laufe(0.3f); yield return TestHilfen.Bildschirmfoto("umzug_aufgebaut");
                // 3D-Knöpfe: eine andere Strategie eindrücken, Umzug ruht wieder
                Strategie.Setze(Strategie.Art.Lager); yield return TestHilfen.Laufe(0.5f);
                int il = System.Array.FindIndex(Strategie.Knoepfe, x => x.Art == Strategie.Art.Lager);
                Assert.AreEqual(-1, sl.Lage(il)); Assert.AreEqual(0, sl.Lage(iu));
                Assert.Less(sl.Koerper[il].anchoredPosition.y, -2f, "der laufende Knopf sitzt nicht tiefer"); Assert.AreSame(sl.GlanzGedrueckt, sl.Glanz[il].sprite);
                Assert.AreSame(sl.GlanzOben, sl.Glanz[iu].sprite);
                yield return TestHilfen.Bildschirmfoto("strategie_knoepfe");
            }
            finally { lu.StelleZurueck(start); Strategie.Setze(Strategie.Art.Selbst); }
            yield return TestHilfen.Laufe(1f);
            Assert.Less(TestHilfen.FlachAbstand(feuer.transform.position, start), 0.01f);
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
