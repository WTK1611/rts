using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Landschaft.Tests
{
    /// <summary>
    /// Rechenlogik ohne Szene: Wegsuche, Hindernisse, Stamm und Vorräte, Rezepte, Alter, Verletzung, Sonne, Mond,
    /// Temperatur, Holzbedarf, Beerenvorrat, Beschreibungen und Namen. Jeder Test baut sich seine kleine Welt selbst.
    /// </summary>
    [TestFixture, Category("Logik")]
    public class LogikTests
    {
        readonly List<GameObject> erzeugt = new List<GameObject>();
        Gelaende altGelaende; Hindernisse altHindernisse; Tagesverlauf altTag; Jahresverlauf altJahr; Wirtschaft altWirtschaft;

        [SetUp]
        public void Vorher()
        {
            altGelaende = Landschaft.Gelaende.Aktiv; altHindernisse = Landschaft.Hindernisse.Aktiv; altTag = Tagesverlauf.Aktiv; altJahr = Jahresverlauf.Aktiv; altWirtschaft = Wirtschaft.Aktiv;
        }

        [TearDown]
        public void Nachher()
        {
            foreach (var g in erzeugt) TestHilfen.Zerstoere(g); erzeugt.Clear();
            TestHilfen.Schreibe(typeof(Landschaft.Gelaende), "Aktiv", altGelaende); Landschaft.Hindernisse.Aktiv = altHindernisse; Tagesverlauf.Aktiv = altTag;
            Jahresverlauf.Aktiv = altJahr; Wirtschaft.Aktiv = altWirtschaft; Wegsuche.Verwerfen(); Landschaft.Hindernisse.Version++;
            if (Landschaft.Stamm.Aktiv == null) TestHilfen.Schreibe(typeof(Landschaft.Stamm), "Aktiv", null);
        }

        T Neu<T>(string name) where T : Component { var g = new GameObject("Test_" + name); erzeugt.Add(g); return g.AddComponent<T>(); }

        /// <summary>Gelände 40 m × 40 m um den Ursprung; hoehe(x, z) bestimmt die Knotenhöhen (Wasser liegt bei −0,45).</summary>
        Gelaende BaueGelaende(System.Func<float, float, float> hoehe = null, int n = 41)
        {
            var g = Neu<Gelaende>("Gelaende"); g.N = n; g.Zelle = 1f; g.Ursprung = -20f; g.Wasser = -0.45f; g.Hoehen = new float[n * n];
            for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) g.Hoehen[j * n + i] = hoehe != null ? hoehe(-20f + i, -20f + j) : 0f;
            TestHilfen.Rufe(g, "OnEnable"); return g;
        }

        Hindernisse BaueHindernisse(params (float x, float z, float r)[] kreise)
        {
            var h = Neu<Hindernisse>("Hindernisse");
            foreach (var k in kreise) h.Kreise.Add(new Hindernisse.Kreis { x = k.x, z = k.z, r = k.r });
            TestHilfen.Rufe(h, "OnEnable"); return h;
        }

        static (float, float, float)[] Mauer(float x, float z0, float z1, float r = 0.6f)
        {
            var l = new List<(float, float, float)>(); for (float z = z0; z <= z1 + 1e-3f; z += 1f) l.Add((x, z, r)); return l.ToArray();
        }

        static void PruefeWegFrei(Vector3 start, List<Vector3> weg, float koerper)
        {
            var a = start;
            foreach (var b in weg)
            {
                float d = TestHilfen.FlachAbstand(a, b);
                for (float s = 0f; s <= d; s += 0.1f)
                {
                    var p = Vector3.Lerp(a, b, d > 0f ? s / d : 0f);
                    Assert.IsFalse(Landschaft.Hindernisse.Drin(p, koerper * 0.5f), $"Weg führt durch ein Hindernis bei {p}");
                }
                a = b;
            }
        }

        // ---------------------------------------------------------------- Wegsuche
        [Test]
        public void Wegsuche_OhneHindernis_GeradeLinie()
        {
            BaueGelaende(); BaueHindernisse();
            var weg = Wegsuche.Finde(new Vector3(-8, 0, -3), new Vector3(8, 0, 4), 0.2f);
            Assert.IsNotNull(weg, "kein Weg auf freiem Feld");
            Assert.LessOrEqual(weg.Count, 2, "freier Weg sollte nach der Glättung höchstens zwei Wegpunkte haben");
            Assert.Less(TestHilfen.FlachAbstand(weg.Last(), new Vector3(8, 0, 4)), 0.01f, "letzter Wegpunkt ist nicht das Ziel");
        }

        [Test]
        public void Wegsuche_UmgehtMauer()
        {
            BaueGelaende(); BaueHindernisse(Mauer(0f, -12f, 12f));
            var start = new Vector3(-8, 0, 0); var ziel = new Vector3(8, 0, 0);
            var weg = Wegsuche.Finde(start, ziel, 0.2f);
            Assert.IsNotNull(weg, "kein Weg um die Mauer");
            PruefeWegFrei(start, weg, 0.2f);
            float laenge = 0f; var a = start; foreach (var b in weg) { laenge += TestHilfen.FlachAbstand(a, b); a = b; }
            Assert.Greater(laenge, 16f + 4f, "Weg müsste um die Mauerenden herumführen");
            Assert.Less(laenge, 60f, "Umweg unverhältnismäßig lang");
        }

        [Test]
        public void Wegsuche_AusStrauchringHeraus()
        {
            // Sträucher dicht um einen Pflückplatz (wie in der großen Welt bei (−7; −4,8)): hinein und wieder heraus
            var ring = new (float, float, float)[6];
            // Lücken von 0,6 m zwischen den Sträuchern: zu Fuß passierbar (Schieberand), im Sicherheitsraster zu
            for (int i = 0; i < 6; i++) ring[i] = (1.2f * Mathf.Cos(i * Mathf.PI / 3f), 1.2f * Mathf.Sin(i * Mathf.PI / 3f), 0.3f);
            BaueGelaende(); BaueHindernisse(ring);
            Assert.IsNull(Wegsuche.Finde(Vector3.zero, new Vector3(10, 0, 3), 0.2f, durchschlupf: false), "Testaufbau: Ring ist nicht dicht");
            Assert.IsNotNull(Wegsuche.Finde(Vector3.zero, new Vector3(10, 0, 3), 0.2f), "kommt aus dem Strauchring nicht heraus");
            Assert.IsNotNull(Wegsuche.Finde(new Vector3(10, 0, 3), Vector3.zero, 0.2f), "kommt in den Strauchring nicht hinein");
            // weit weg von Start und Ziel bleibt eine Mauer dicht: Durchschlüpfen nur in der Nähe
            BaueGelaende(); BaueHindernisse(Mauer(0f, -12f, 12f));
            var weg = Wegsuche.Finde(new Vector3(-8, 0, 0), new Vector3(8, 0, 0), 0.2f);
            Assert.IsNotNull(weg); PruefeWegFrei(new Vector3(-8, 0, 0), weg, 0.2f);
            // ein geschlossener Ring (zu Fuß nicht passierbar) bleibt zu
            for (int i = 0; i < 6; i++) ring[i] = (0.8f * Mathf.Cos(i * Mathf.PI / 3f), 0.8f * Mathf.Sin(i * Mathf.PI / 3f), 0.4f);
            BaueGelaende(); BaueHindernisse(ring);
            Assert.IsNull(Wegsuche.Finde(Vector3.zero, new Vector3(10, 0, 3), 0.2f), "Weg durch einen geschlossenen Strauchring");
        }

        [Test]
        public void Wegsuche_KeinWegUeberWasser()
        {
            BaueGelaende((x, z) => Mathf.Abs(x) < 3f ? -2f : 0.2f); BaueHindernisse();
            Assert.IsNull(Wegsuche.Finde(new Vector3(-10, 0, 0), new Vector3(10, 0, 0), 0.2f), "Weg durch einen Wassergraben gefunden");
            Assert.IsFalse(Wegsuche.Erreichbar(new Vector3(-10, 0, 0), new Vector3(10, 0, 0), 0.2f));
            Assert.IsTrue(Wegsuche.Erreichbar(new Vector3(-10, 0, -5), new Vector3(-6, 0, 8), 0.2f), "gleiche Uferseite muss erreichbar sein");
        }

        [Test]
        public void Wegsuche_NeuesHindernis_VerwirftRaster()
        {
            BaueGelaende(); var h = BaueHindernisse();
            var start = new Vector3(-8, 0, 0); var ziel = new Vector3(8, 0, 0);
            Assert.LessOrEqual(Wegsuche.Finde(start, ziel, 0.2f).Count, 2);
            int v = Landschaft.Hindernisse.Version;
            foreach (var k in Mauer(0f, -4f, 4f)) h.Fuege(new Vector3(k.Item1, 0, k.Item2), k.Item3);
            Assert.Greater(Landschaft.Hindernisse.Version, v, "Version zählt bei Fuege nicht hoch");
            var weg = Wegsuche.Finde(start, ziel, 0.2f);
            Assert.IsNotNull(weg); Assert.Greater(weg.Count, 1, "Weg ignoriert das neue Hindernis");
            PruefeWegFrei(start, weg, 0.2f);
        }

        [Test]
        public void Wegsuche_StartImHindernis_FindetFreieZelle()
        {
            BaueGelaende(); BaueHindernisse((0f, 0f, 1.2f));
            var weg = Wegsuche.Finde(new Vector3(0.3f, 0, 0.2f), new Vector3(8, 0, 8), 0.2f);
            Assert.IsNotNull(weg, "aus einem Hindernis heraus (z. B. am Zelteingang) muss ein Weg gefunden werden");
        }

        [Test]
        public void Wegsuche_ZaehltErfolgUndFehlschlag()
        {
            BaueGelaende((x, z) => Mathf.Abs(x) < 3f ? -2f : 0.2f); BaueHindernisse();
            int g = Wegsuche.Gefunden, f = Wegsuche.Gescheitert;
            Wegsuche.Finde(new Vector3(-10, 0, 0), new Vector3(-6, 0, 5), 0.2f);
            Wegsuche.Finde(new Vector3(-10, 0, 0), new Vector3(10, 0, 0), 0.2f);
            Assert.AreEqual(g + 1, Wegsuche.Gefunden); Assert.AreEqual(f + 1, Wegsuche.Gescheitert);
        }

        // ---------------------------------------------------------------- Hindernisse
        [Test]
        public void Hindernisse_DrinUndSchiebe()
        {
            BaueHindernisse((2f, 3f, 1f));
            Assert.IsTrue(Landschaft.Hindernisse.Drin(new Vector3(2.5f, 0, 3f), 0f));
            Assert.IsFalse(Landschaft.Hindernisse.Drin(new Vector3(4f, 0, 3f), 0f));
            Assert.IsTrue(Landschaft.Hindernisse.Drin(new Vector3(3.2f, 0, 3f), 0.3f), "Rand wird nicht berücksichtigt");
            var p = Landschaft.Hindernisse.Schiebe(new Vector3(2.4f, 0, 3.1f), 0.2f);
            // Schiebe lässt Figuren bis auf 0,6 Körperbreite heran (sie dürfen Hindernisse berühren): Radius 1 + 0,6 · 0,2
            Assert.GreaterOrEqual(TestHilfen.FlachAbstand(p, new Vector3(2f, 0, 3f)), 1.119f, "Schiebe drückt nicht aus dem Hindernis");
            Assert.AreEqual(new Vector3(5f, 0, 5f), Landschaft.Hindernisse.Schiebe(new Vector3(5f, 0, 5f), 0.2f), "freier Punkt darf nicht verschoben werden");
        }

        [Test]
        public void Hindernisse_LenkeWeichtAus()
        {
            BaueHindernisse((0f, 0f, 1f));
            int seite = 0;
            var r = Landschaft.Hindernisse.Lenke(new Vector3(-2.2f, 0, 0.05f), new Vector3(3f, 0, 0), 0.2f, ref seite, true);   // Lenke schaut 1,6 m + Radius voraus
            Assert.Greater(r.sqrMagnitude, 0.5f, "Lenke liefert keine Richtung");
            Assert.Greater(Mathf.Abs(r.normalized.z), 0.1f, "Lenke läuft geradewegs auf das Hindernis zu");
        }

        [Test]
        public void Hindernisse_EntferneNaechsten()
        {
            var h = BaueHindernisse((0f, 0f, 1f), (5f, 0f, 1f));
            int v = Landschaft.Hindernisse.Version;
            Landschaft.Hindernisse.Entferne(new Vector3(4.6f, 0, 0.2f), 1f);
            Assert.AreEqual(1, h.Kreise.Count); Assert.AreEqual(0f, h.Kreise[0].x, 1e-4f);
            Assert.Greater(Landschaft.Hindernisse.Version, v);
            Landschaft.Hindernisse.Entferne(new Vector3(20f, 0, 0), 1f);
            Assert.AreEqual(1, h.Kreise.Count, "Entferne darf außerhalb der Weite nichts löschen");
        }

        // ---------------------------------------------------------------- Stamm und Wirtschaft
        Stamm BaueStamm(params (string s, int n)[] anfang)
        {
            var st = Neu<Stamm>("Stamm");
            foreach (var a in anfang) st.Anfang.Add(new Stamm.Posten { Schluessel = a.s, Menge = a.n });
            st.Grenzen.Add(new Stamm.Grenze { Schluessel = "Beeren", JePerson = 10 });
            st.Grenzen.Add(new Stamm.Grenze { Schluessel = "Speere", Fest = 8 });
            TestHilfen.Rufe(st, "Awake"); return st;
        }

        [Test]
        public void Stamm_ObergrenzeKapptVorrat()
        {
            var st = BaueStamm(("Maenner", 2), ("Frauen", 2), ("Kinder", 1), ("Beeren", 40), ("Speere", 7));
            Assert.AreEqual(50, st.Obergrenze("Beeren"), "Obergrenze = 10 je Person bei 5 Personen");
            st.Fuege("Beeren", 30); Assert.AreEqual(50, st.Wert("Beeren"), "Überschuss muss verfallen");
            st.Fuege("Speere", 5); Assert.AreEqual(8, st.Wert("Speere"), "feste Obergrenze");
            st.Fuege("Holz", 999); Assert.AreEqual(999, st.Wert("Holz"), "ohne Obergrenze kein Kappen");
            st.Fuege("Beeren", -80); Assert.AreEqual(0, st.Wert("Beeren"), "Vorrat darf nicht negativ werden");
        }

        [Test]
        public void Stamm_NimmNurWennVorhanden()
        {
            var st = BaueStamm(("Holz", 3));
            Assert.IsFalse(st.Nimm("Holz", 4)); Assert.AreEqual(3, st.Wert("Holz"));
            Assert.IsTrue(st.Nimm("Holz", 3)); Assert.AreEqual(0, st.Wert("Holz"));
        }

        [Test]
        public void Stamm_BilanzZaehltAenderungen()
        {
            var st = BaueStamm(("Holz", 10));
            st.Fuege("Holz", 5); st.Fuege("Holz", -2); st.Fuege("Fisch", 1);
            Assert.AreEqual(3, st.Bilanz("Holz")); Assert.AreEqual(1, st.Bilanz("Fisch"));
        }

        [Test]
        public void Rezepte_SindVollstaendig()
        {
            Assert.Greater(Rezepte.Alle.Length, 3, "zu wenige Rezepte");
            Assert.AreEqual(Rezepte.Alle.Length, Rezepte.Alle.Select(r => r.Ergebnis).Distinct().Count(), "doppelte Rezeptergebnisse");
            foreach (var r in Rezepte.Alle)
            {
                Assert.IsFalse(string.IsNullOrEmpty(r.Name), "Rezept ohne Namen");
                Assert.Greater(r.Zutaten.Length, 0, r.Name + " ohne Zutaten"); Assert.Greater(r.Dauer, 0f, r.Name + " ohne Dauer");
                Assert.AreSame(r, Rezepte.Fuer(r.Ergebnis));
            }
            var speer = Rezepte.Fuer("Speere"); Assert.IsNotNull(speer, "Speer-Rezept fehlt");
            var leer = BaueStamm(); Assert.IsFalse(speer.Machbar(leer));
            var voll = BaueStamm(speer.Zutaten.Select(z => (z.schluessel, z.menge)).ToArray()); Assert.IsTrue(speer.Machbar(voll));
        }

        [Test]
        public void Wirtschaft_HolzBedarfBisMorgen()
        {
            var w = Neu<Wirtschaft>("Wirtschaft"); w.Fackeln = new Feuer[6];
            Tagesverlauf.Aktiv = null;
            Assert.AreEqual(w.FeuerHolzJeTag * 0.5f, w.HolzBisMorgen(), 1e-4f, "ohne Tagesverlauf: halber Tagesbedarf");
            Assert.AreEqual(14f, w.HolzJeTag, 1e-4f, "8 Holz für das Feuer + 6 Fackeln je 1");
            var tag = Neu<Tagesverlauf>("Tag"); Tagesverlauf.Aktiv = tag; Jahresverlauf.Aktiv = null;
            tag.Zeit = 0.30f; float morgens = w.HolzBisMorgen();
            tag.Zeit = 0.60f; float mittags = w.HolzBisMorgen();
            tag.Zeit = 0.90f; float nachts = w.HolzBisMorgen();
            Assert.Greater(morgens, mittags); Assert.Greater(mittags, nachts);
            Assert.Greater(nachts, 0f); Assert.LessOrEqual(morgens, w.FeuerHolzJeTag + 6f * 2f, "mehr als ein voller Tag Bedarf");
        }

        // ---------------------------------------------------------------- Menschen
        [TestCase(2, 0.4f, 0.2f, "Kleinkind")]
        [TestCase(7, 0.65f, 0.45f, "Kind")]
        [TestCase(15, 0.9f, 0.75f, "Jugendlich")]
        [TestCase(25, 1f, 1f, "Erwachsen")]
        [TestCase(45, 0.92f, 0.9f, "Erwachsen")]
        [TestCase(62, 0.7f, 0.6f, "Alt")]
        public void Person_AlterBestimmtTempoUndKraft(int alter, float tempo, float kraft, string klasse)
        {
            var p = Neu<Person>("Person"); p.Alter = alter;
            Assert.AreEqual(tempo, p.Tempofaktor, 1e-4f); Assert.AreEqual(kraft, p.Kraftfaktor, 1e-4f); Assert.AreEqual(klasse, p.Altersklasse);
        }

        [Test]
        public void Person_VerletzungSenktVerfassung()
        {
            var p = Neu<Person>("Person"); p.Name = "Testa"; int vorher = Person.Angriffe;
            Assert.AreEqual(1f, p.Verfassung(), 1e-4f); StringAssert.StartsWith("Gut", p.VerfassungText());
            p.Verletze(0.35f, "Wolf");
            Assert.AreEqual(vorher + 1, Person.Angriffe); Assert.AreEqual(0f, p.SeitAngriff, 1e-4f);
            Assert.Less(p.Verfassung(), 0.9f); StringAssert.Contains("verletzt", p.VerfassungText());
            p.Verletze(0.9f, "Höhlenbär");
            Assert.AreEqual(1f, p.Verletzung, 1e-4f, "Verletzung über 1"); Assert.IsTrue(p.Schwerverletzt);
            StringAssert.StartsWith("Am Ende", p.VerfassungText());
        }

        // ---------------------------------------------------------------- Ernährung
        [TestCase(29, true, 1.66f, 57.87f, 1564.4f, 2816f)]
        [TestCase(29, false, 1.56f, 49.89f, 1229.4f, 2090f)]
        [TestCase(15, true, 1.60f, 49.92f, 1524.6f, 2744f)]
        [TestCase(8, true, 1.25f, 25.0f, 1062.5f, 1700f)]
        [TestCase(3, true, 0.95f, 14.44f, 822.8f, 1152f)]
        [TestCase(60, true, 1.6467f, 54.23f, 1219.1f, 1951f)]
        public void Ernaehrung_GroesseGewichtUndGrundumsatz(int alter, bool mann, float groesse, float gewicht, float bmr, float bedarf)
        {
            float g = Ernaehrung.Groesse(alter, mann), w = Ernaehrung.Gewicht(alter, mann, g), b = Ernaehrung.Grundumsatz(w, alter, mann);
            Assert.AreEqual(groesse, g, 0.001f, "Größe"); Assert.AreEqual(gewicht, w, 0.05f, "Gewicht"); Assert.AreEqual(bmr, b, 1f, "Grundumsatz nach Schofield");
            Assert.AreEqual(bedarf, Ernaehrung.Tagesbedarf(b, alter, mann), 1.5f, "Tagesbedarf");
            float st = Ernaehrung.Streuung("Wilhelm"); Assert.That(st, Is.InRange(0.96f, 1.04f)); Assert.AreEqual(st, Ernaehrung.Streuung("Wilhelm"), "Streuung nicht fest");
        }

        [Test]
        public void Strategie_FeiernWerte()
        {
            var k = Strategie.KnopfVon(Strategie.Art.Feiern);
            Assert.AreEqual("F", k.Taste); Assert.AreEqual("Feiern", k.Bild); Assert.AreEqual("Feiern", k.Titel);
            int f = System.Array.FindIndex(Strategie.Knoepfe, x => x.Art == Strategie.Art.Feiern), t = System.Array.FindIndex(Strategie.Knoepfe, x => x.Art == Strategie.Art.Selbst);
            Assert.AreEqual(t - 1, f, "Feiern steht direkt über „Jeder seine Arbeit“");
            Assert.AreEqual(1, Strategie.Knoepfe.Count(x => x.Taste == "F"), "Taste F doppelt belegt");
            Assert.IsTrue(System.IO.File.Exists("Assets/Landschaft/UI/Strategien/Feiern.png"), "Knopfbild Feiern fehlt");
            Assert.AreEqual(4.5f, Ernaehrung.Faktor("Tanzen", "")); Assert.AreEqual(1.8f, Ernaehrung.Faktor("Singen", "")); Assert.AreEqual(1.3f, Ernaehrung.Faktor("Beten", ""));
            Assert.AreEqual(3f, Ernaehrung.Faktor("Spielen", ""), "spielende Kinder");
            Assert.AreEqual(1f, Ernaehrung.ZusammenhaltLeistung(0.5f), 1e-5f, "Zusammenhalt 0,5 ist neutral"); Assert.AreEqual(1f, Ernaehrung.ZusammenhaltMuede(0.5f), 1e-5f);
            Assert.AreEqual(0.94f, Ernaehrung.ZusammenhaltLeistung(0f), 1e-5f); Assert.AreEqual(1.06f, Ernaehrung.ZusammenhaltLeistung(1f), 1e-5f);
            Assert.AreEqual(1.15f, Ernaehrung.ZusammenhaltMuede(0f), 1e-5f); Assert.AreEqual(0.85f, Ernaehrung.ZusammenhaltMuede(1f), 1e-5f);
            Assert.AreEqual(Strategie.FestTakt, Strategie.TanzDauer + Strategie.SingDauer + 8f, 1e-5f, "Takt: 14 s Tanz, 8 s Gesang, 8 s Gebet");
        }

        [Test]
        public void Ernaehrung_LebensmittelUndTaetigkeit()
        {
            Assert.AreEqual(1500f, Ernaehrung.Kcal("Fleisch")); Assert.AreEqual(880f, Ernaehrung.Kcal("Fisch")); Assert.AreEqual(1260f, Ernaehrung.Kcal("Nuesse"));
            Assert.AreEqual(750f, Ernaehrung.Kcal("Honig")); Assert.AreEqual(250f, Ernaehrung.Kcal("Beeren")); Assert.AreEqual(125f, Ernaehrung.Kcal("Pilze"));
            Assert.AreEqual(0f, Ernaehrung.Kcal("Kraeuter"), "Kräuter sind Heilmittel"); Assert.AreEqual(0f, Ernaehrung.Kcal("Holz"));
            Assert.AreEqual("Beeren", Ernaehrung.Speisefolge[0], "Verderbliches zuerst"); Assert.AreEqual("Honig", Ernaehrung.Speisefolge[5]);
            foreach (var sp in Ernaehrung.Speisen) Assert.Contains(sp.Schluessel, Ernaehrung.Speisefolge, sp.Schluessel + " wird nie gegessen");
            Assert.AreEqual(0.9f, Ernaehrung.Faktor("Schlafen", "")); Assert.AreEqual(1.2f, Ernaehrung.Faktor("Erholen", "")); Assert.AreEqual(1.4f, Ernaehrung.Faktor("Wache", ""));
            Assert.AreEqual(3f, Ernaehrung.Faktor("Hin", "Beeren sammeln")); Assert.AreEqual(4.5f, Ernaehrung.Faktor("Zurueck", "Holz sammeln"));
            Assert.AreEqual(6f, Ernaehrung.Faktor("Arbeiten", "Baum fällen")); Assert.AreEqual(2.5f, Ernaehrung.Faktor("Arbeiten", "Beeren sammeln"));
            Assert.AreEqual(4f, Ernaehrung.Faktor("Arbeiten", "Holz sammeln")); Assert.AreEqual(3.5f, Ernaehrung.Faktor("Arbeiten", "Feuerstein suchen"));
            Assert.AreEqual(8f, Ernaehrung.Faktor("Verteidigt", "", eilt: true)); Assert.AreEqual(6.5f, Ernaehrung.Faktor("Verteidigt", "", kaempft: true));
            Assert.AreEqual(1.4f, Ernaehrung.Faktor("Verteidigt", ""), "wer nur bereitsteht, kämpft nicht");
            Assert.AreEqual(2.65f, Ernaehrung.Wirksam(4f), 1e-4f, "wirksamer Faktor"); Assert.AreEqual(0.9f, Ernaehrung.Wirksam(0.9f), "Schlaf bleibt");
            foreach (var r in Rezepte.Alle) Assert.Greater(Ernaehrung.Handwerk(r.Name), 1.5f, r.Name + " ohne Handwerksfaktor");
            foreach (var w in Befehle.Selbstwahl) Assert.Greater(Ernaehrung.Arbeit(w.aufgabe.Name), 2f, w.aufgabe.Name);
            Assert.IsTrue(Ernaehrung.Leicht("Beeren sammeln")); Assert.IsFalse(Ernaehrung.Leicht("Baum fällen")); Assert.IsFalse(Ernaehrung.Leicht("Tiere jagen"));
            Assert.AreEqual(1.10f, Ernaehrung.Kaelte(5f, false), 1e-4f); Assert.AreEqual(1f, Ernaehrung.Kaelte(5f, true), "am Feuer kein Kältezuschlag");
            Assert.AreEqual(1.25f, Ernaehrung.Kaelte(-20f, false), 1e-4f, "höchstens +25 %"); Assert.AreEqual(1f, Ernaehrung.Kaelte(20f, false));
        }

        [Test]
        public void Ernaehrung_VerfassungStufenUndTodesgrund()
        {
            Assert.AreEqual(0.97f, Ernaehrung.Verfassung(1f, 1f, 1f, 0.1f, 1f), 1e-3f, "satt und ausgeruht");
            float wache = Ernaehrung.Verfassung(1f, 0.7f, 1f, 0.9f, 1f); Assert.AreEqual(0.667f, wache, 1e-3f, "nach der Nachtwache"); Assert.AreEqual("Angeschlagen", Ernaehrung.Stufe(wache));
            float leer = Ernaehrung.Verfassung(1f, 0f, 1f, 0.3f, 1f); Assert.AreEqual("Angeschlagen", Ernaehrung.Stufe(leer), "leerer Magen, volle Reserve: " + leer);
            float hunger = Ernaehrung.Verfassung(0.6f, 0f, 0.42f, 0.3f, 1f); Assert.AreEqual("Kraftlos", Ernaehrung.Stufe(hunger), "hungernd: " + hunger);
            Assert.AreEqual("Gut", Ernaehrung.Stufe(0.85f)); Assert.AreEqual("Am Ende", Ernaehrung.Stufe(0.1f)); Assert.AreEqual("Tot", Ernaehrung.Stufe(0.01f));
            Assert.AreEqual(1f, Ernaehrung.Zustandsfaktor(0.9f)); Assert.AreEqual(0.85f, Ernaehrung.Zustandsfaktor(0.5f), 1e-4f); Assert.AreEqual(0.5f, Ernaehrung.Zustandsfaktor(0.25f), 1e-4f);
            Assert.AreEqual(0f, Ernaehrung.Zustandsfaktor(0.2f), "am Ende keine Arbeit");
            Assert.AreEqual(1f, Ernaehrung.Energiefaktor(0.5f)); Assert.AreEqual(0.7f, Ernaehrung.Energiefaktor(0f), 1e-4f);
            Assert.AreEqual(1f, Ernaehrung.Muedefaktor(0.5f)); Assert.AreEqual(0.76f, Ernaehrung.Muedefaktor(1f), 1e-4f);
            Assert.AreEqual(1f, Ernaehrung.Lebensfaktor(1f, 0f, 0f)); Assert.AreEqual(0f, Ernaehrung.Lebensfaktor(0f, 0f, 0f), "leere Reserve");
            Assert.AreEqual(0f, Ernaehrung.Lebensfaktor(1f, 1f, 0f), "ausgetrocknet"); Assert.AreEqual(0.25f, Ernaehrung.Lebensfaktor(1f, 0f, 1f), 1e-4f, "schwer verletzt, nicht sofort tot");
            Assert.AreEqual("verhungert", Ernaehrung.Todesgrund(0.01f, 0f, 0f)); Assert.AreEqual("verdurstet", Ernaehrung.Todesgrund(1f, 0.99f, 0f));
            Assert.AreEqual("den Wunden erlegen", Ernaehrung.Todesgrund(0.5f, 0f, 1f));
        }

        /// <summary>Ein Körper ohne Szene: 2/3 des Tages wach (Faktor 2,2), 1/3 Schlaf; meldet die Tage bis zu den Stufen.</summary>
        Koerper Testkoerper(string name, int alter, bool mann)
        {
            var p = Neu<Person>(name); p.Name = name; p.Alter = alter; p.Maennlich = mann;
            var k = p.gameObject.AddComponent<Koerper>(); k.Richte(); return k;
        }
        static void Tagesgang(Koerper k, float t)
        {
            float tagAnteil = (t / Ernaehrung.TagDauer) % 1f; bool schlaf = tagAnteil > 2f / 3f;
            k.TestFaktor = schlaf ? 0.9f : 2.2f; k.TestSchlaf = schlaf;
        }

        [Test]
        public void Ernaehrung_VerfallBisZumTod()
        {
            var tag = Tagesverlauf.Aktiv; Tagesverlauf.Aktiv = null;   // Tag = 480 s
            try
            {
                var k = Testkoerper("Hungrig", 29, true); float kraftlos = -1f, amEnde = -1f, tot = -1f, leer = -1f;
                for (float t = 0f; t < 5f * 480f && !k.Tot; t += 1f)
                {
                    Tagesgang(k, t); k.Trink(k.Durst); k.Schritt(1f);
                    if (leer < 0f && k.Energie <= 0f) leer = t / 480f;
                    if (kraftlos < 0f && k.Kraftlos) kraftlos = t / 480f;
                    if (amEnde < 0f && k.AmEnde) amEnde = t / 480f;
                    if (k.Tot) tot = t / 480f;
                }
                Debug.Log($"[Ernährung] ohne Essen: Energie leer {leer:F2}, kraftlos {kraftlos:F2}, am Ende {amEnde:F2}, Tod {tot:F2} Tage");
                Assert.That(leer, Is.InRange(0.3f, 0.8f), "Energie leer"); Assert.That(kraftlos, Is.InRange(0.8f, 1.8f), "kraftlos");
                Assert.That(amEnde, Is.InRange(1.5f, 2.6f), "am Ende"); Assert.That(tot, Is.InRange(2.5f, 3.5f), "Tod nach etwa 3 Tagen");
                Assert.AreEqual("verhungert", k.Todesgrund); Assert.IsTrue(k.GetComponent<Person>().Tot);

                var d = Testkoerper("Durstig", 29, false); float dTot = -1f, dKraftlos = -1f;
                for (float t = 0f; t < 3f * 480f && !d.Tot; t += 1f)
                {
                    Tagesgang(d, t); d.Iss(d.Hunger); d.Schritt(1f);
                    if (dKraftlos < 0f && d.Kraftlos) dKraftlos = t / 480f;
                    if (d.Tot) dTot = t / 480f;
                }
                Debug.Log($"[Ernährung] ohne Wasser: kraftlos {dKraftlos:F2}, Tod {dTot:F2} Tage");
                Assert.That(dTot, Is.InRange(1.2f, 1.8f), "ohne Wasser Tod nach etwa 1,5 Tagen"); Assert.AreEqual("verdurstet", d.Todesgrund);

                // wer kraftlos ist und wieder isst, erholt sich
                var e = Testkoerper("Erholt", 35, true);
                for (float t = 0f; !e.Kraftlos && t < 3f * 480f; t += 1f) { Tagesgang(e, t); e.Trink(e.Durst); e.Schritt(1f); }
                Assert.IsTrue(e.Kraftlos); float v0 = e.Verfassung;
                for (float t = 0f; t < 2f * 480f; t += 1f) { Tagesgang(e, t); if (t % 160f < 1f) { e.Iss(e.Hunger); e.Trink(e.Durst); } e.Schritt(1f); }
                Assert.IsFalse(e.Tot, "trotz Essen gestorben"); Assert.Greater(e.Verfassung, v0 + 0.2f, "Verfassung steigt nach dem Essen nicht");
                Assert.Greater(e.ReserveAnteil, 0.5f, "Reserve baut sich nicht wieder auf");
            }
            finally { Tagesverlauf.Aktiv = tag; }
        }

        [Test]
        public void Ernaehrung_ResteUndReihenfolgeBeimEssen()
        {
            var st = Neu<Stamm>("Stamm"); st.Setze("Fleisch", 1); st.Setze("Beeren", 1);
            Assert.AreEqual(400f, st.NimmKcal(400f), 0.01f);
            Assert.AreEqual(0, st.Wert("Beeren"), "Beeren zuerst"); Assert.AreEqual(0, st.Wert("Fleisch"), "Fleisch angebrochen");
            Assert.AreEqual(1350f, st.Reste["Fleisch"], 0.01f, "Rest des Fleischs bleibt liegen");
            Assert.AreEqual(1000f, st.NimmKcal(1000f), 0.01f); Assert.AreEqual(350f, st.Reste["Fleisch"], 0.01f, "Rest wird zuerst gegessen");
            Assert.AreEqual(350f, st.NimmKcal(1000f), 0.01f, "mehr als da ist"); Assert.AreEqual(0f, st.VorratKcal(), 0.01f);
            st.Setze("Wasser", 2); Assert.AreEqual(1500f, st.NimmMl(1500f), 0.01f); Assert.AreEqual(0, st.Wert("Wasser")); Assert.AreEqual(500f, st.Reste["Wasser"], 0.01f);

            // knapp: ein Kind und eine Alte werden vor dem Erwachsenen satt
            var w = Neu<Wirtschaft>("Wirtschaft");
            var mann = Testkoerper("Mann", 30, true); var kind = Testkoerper("Kind", 8, false); var alte = Testkoerper("Alte", 62, false);
            foreach (var k in new[] { mann, kind, alte }) { k.Energie = 0f; Koerper.Alle.Add(k); }
            try
            {
                st.Setze("Fleisch", 1); st.Reste.Clear(); float angebot = 1500f;
                Assert.Less(kind.Hunger, angebot); Assert.Greater(kind.Hunger + alte.Hunger + mann.Hunger, angebot);
                Assert.AreEqual(1, Wirtschaft.Rang(kind)); Assert.AreEqual(3, Wirtschaft.Rang(alte)); Assert.AreEqual(4, Wirtschaft.Rang(mann));
                w.Mahlzeit(st, false);
                Assert.AreEqual(1f, kind.EnergieAnteil, 1e-3f, "Kind zuerst satt"); Assert.Less(mann.EnergieAnteil, 0.5f, "Erwachsener hungert zuerst");
                Assert.Greater(alte.Energie, 0f, "Alte vor dem Mann");
            }
            finally { foreach (var k in new[] { mann, kind, alte }) Koerper.Alle.Remove(k); }
        }

        [Test]
        public void Namen_PoolsGefuellt()
        {
            foreach (var kv in Namen.Sprachen)
            {
                Assert.Greater(kv.Value.Maenner.Length, 10, kv.Key + ": zu wenige Männernamen");
                Assert.Greater(kv.Value.Frauen.Length, 10, kv.Key + ": zu wenige Frauennamen");
                Assert.Greater(kv.Value.Staemme.Length, 3, kv.Key + ": zu wenige Stammesnamen");
                Assert.AreEqual(kv.Value.Maenner.Length, kv.Value.Maenner.Distinct().Count(), kv.Key + ": doppelte Männernamen");
                Assert.AreEqual(kv.Value.Frauen.Length, kv.Value.Frauen.Distinct().Count(), kv.Key + ": doppelte Frauennamen");
            }
            Assert.IsTrue(Namen.Sprachen.ContainsKey("de"));
        }

        // ---------------------------------------------------------------- Zeit, Sonne, Mond, Wetter
        [TestCase(0, 0f, 12f, 12f)]     // Frühlingsanfang: Tag-und-Nacht-Gleiche
        [TestCase(1, 0f, 15.5f, 16.5f)] // Sommeranfang (Sonnenwende): ~16 h bei 48° Breite
        [TestCase(3, 0f, 7.5f, 8.5f)]   // Winteranfang: ~8 h
        public void Tagesverlauf_TageslaengeNachBreitengrad(int jahreszeit, float fortschritt, float min, float max)
        {
            var tag = Neu<Tagesverlauf>("Tag"); tag.Breitengrad = 48f;
            var jahr = Neu<Jahresverlauf>("Jahr"); jahr.Jahreszeit = jahreszeit; Jahresverlauf.Aktiv = jahr;
            float l = tag.Tageslaenge;
            Assert.GreaterOrEqual(l, min - 0.05f, $"Tageslänge {l:F1} h"); Assert.LessOrEqual(l, max + 0.05f, $"Tageslänge {l:F1} h");
        }

        [Test]
        public void Tagesverlauf_SonneImOstenSuedenWesten()
        {
            var tag = Neu<Tagesverlauf>("Tag"); tag.Breitengrad = 48f;
            var jahr = Neu<Jahresverlauf>("Jahr"); jahr.Jahreszeit = 1; Jahresverlauf.Aktiv = jahr;   // Sommeranfang
            var mittag = tag.Sonnenrichtung(0.5f); var morgen = tag.Sonnenrichtung(0.3f); var abend = tag.Sonnenrichtung(0.7f); var nacht = tag.Sonnenrichtung(0f);
            Assert.Less(mittag.z, 0f, "Mittags steht die Sonne im Süden (−z)");
            Assert.AreEqual(65.4f, Mathf.Asin(mittag.y) * Mathf.Rad2Deg, 1.5f, "Mittagshöhe zur Sommersonnenwende bei 48°");
            Assert.Greater(morgen.x, 0.3f, "Vormittags im Osten (+x)"); Assert.Less(abend.x, -0.3f, "Nachmittags im Westen (−x)");
            Assert.Less(nacht.y, 0f, "Um Mitternacht unter dem Horizont");
            jahr.Jahreszeit = 3; Assert.AreEqual(18.6f, Mathf.Asin(tag.Sonnenrichtung(0.5f).y) * Mathf.Rad2Deg, 1.5f, "Mittagshöhe zur Wintersonnenwende");
        }

        [TestCase(-10f, "eisig")]
        [TestCase(0f, "frostig")]
        [TestCase(6f, "kalt")]
        [TestCase(13f, "mild")]
        public void Wetter_Temperaturwort(float grad, string wort)
        {
            var w = Neu<Wetter>("Wetter"); w.Temperatur = grad; Assert.AreEqual(wort, w.Temperaturwort);
        }

        [Test]
        public void Wetter_TemperaturFolgtJahreszeitTagUndWetter()
        {
            var w = Neu<Wetter>("Wetter"); var jahr = Neu<Jahresverlauf>("Jahr"); var tag = Neu<Tagesverlauf>("Tag");
            w.Jahr = jahr; w.Tag = tag; tag.Zeit = 0.62f;
            float T(int j) { jahr.Jahreszeit = j; TestHilfen.Schreibe(jahr, "zeit", jahr.JahreszeitDauer * 0.5f); TestHilfen.Rufe(w, "Temperaturen"); return w.Temperatur; }
            float fr = T(0), so = T(1), he = T(2), wi = T(3);
            Assert.Greater(so, fr); Assert.Greater(so, he); Assert.Less(wi, fr); Assert.Less(wi, he);
            Assert.Less(wi, 3f, "Winter muss frostig sein"); Assert.Greater(so, 18f, "Sommer muss warm sein");
            jahr.Jahreszeit = 1; tag.Zeit = 0.12f; TestHilfen.Rufe(w, "Temperaturen"); float nachts = w.Temperatur;
            tag.Zeit = 0.62f; TestHilfen.Rufe(w, "Temperaturen"); float tags = w.Temperatur;
            Assert.Greater(tags, nachts + 5f, "Tagesgang fehlt");
            w.Niederschlag = 1f; w.Windstaerke = 1f; w.Truebung = 1f; TestHilfen.Rufe(w, "Temperaturen");
            Assert.Less(w.Temperatur, tags - 6f, "Sturm und Regen kühlen nicht");
        }

        // ---------------------------------------------------------------- Beerenvorrat
        [Test]
        public void Vorkommen_PflueckenEntferntBeeren()
        {
            var g = new GameObject("Test_Beerenstrauch"); erzeugt.Add(g);
            var mesh = new Mesh { name = "Strauch" };
            var v = new List<Vector3>(); var blatt = new List<int>(); var beere = new List<int>();
            for (int k = 0; k < 20; k++) { int b = v.Count; v.Add(new Vector3(k, 0, 0)); v.Add(new Vector3(k, 1, 0)); v.Add(new Vector3(k + 1, 0, 0)); (k < 4 ? blatt : beere).AddRange(new[] { b, b + 1, b + 2 }); }
            mesh.SetVertices(v); mesh.subMeshCount = 2; mesh.SetTriangles(blatt, 0); mesh.SetTriangles(beere, 1);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = g.AddComponent<MeshRenderer>(); var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            mr.sharedMaterials = new[] { new Material(sh) { name = "Blatt" }, new Material(sh) { name = "Beere_Rot" } };
            var vk = g.AddComponent<Vorkommen>(); vk.Max = 8; vk.Vorrat = 8; TestHilfen.Rufe(vk, "OnEnable");
            var netz = g.GetComponent<MeshFilter>().sharedMesh;
            Assert.AreNotSame(mesh, netz, "Vorkommen arbeitet nicht auf einer Kopie (würde das Modell für alle Sträucher ändern)");
            Assert.AreEqual(16 * 3, netz.GetTriangles(1).Length);
            Assert.AreEqual(4, vk.Nimm(4)); Assert.AreEqual(4, vk.Vorrat);
            Assert.AreEqual(8 * 3, netz.GetTriangles(1).Length, "halber Vorrat: halbe Beeren");
            Assert.AreEqual(4 * 3, netz.GetTriangles(0).Length, "Blätter dürfen nicht verschwinden");
            Assert.AreEqual(4, vk.Nimm(10)); Assert.IsTrue(vk.Leer); Assert.AreEqual(0, netz.GetTriangles(1).Length);
            Assert.AreEqual(0, vk.Nimm(2), "leerer Strauch gibt nichts");
            TestHilfen.Rufe(vk, "OnDisable"); Assert.AreSame(mesh, g.GetComponent<MeshFilter>().sharedMesh, "OnDisable stellt das Originalnetz nicht wieder her");
        }

        [Test]
        public void Vorkommen_ZweiBeerenTeilnetzeEinMesh()
        {   // Frühlingsstrauch: Blüten und Beeren tragen beide ein Vorratsmaterial; früher entstand eine Kopie der Kopie (im Spiel nicht lesbar)
            var g = new GameObject("Test_Fruehlingsstrauch"); erzeugt.Add(g);
            var mesh = new Mesh { name = "Fruehling" };
            var v = new List<Vector3>(); var t = new[] { new List<int>(), new List<int>(), new List<int>() };
            for (int k = 0; k < 24; k++) { int b = v.Count; v.Add(new Vector3(k, 0, 0)); v.Add(new Vector3(k, 1, 0)); v.Add(new Vector3(k + 1, 0, 0)); t[k % 3].AddRange(new[] { b, b + 1, b + 2 }); }
            mesh.SetVertices(v); mesh.subMeshCount = 3; for (int i = 0; i < 3; i++) mesh.SetTriangles(t[i], i);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = g.AddComponent<MeshRenderer>(); var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            mr.sharedMaterials = new[] { new Material(sh) { name = "Blatt" }, new Material(sh) { name = "Beere_Rot" }, new Material(sh) { name = "Beere_Blau" } };
            var vk = g.AddComponent<Vorkommen>(); vk.Max = 4; vk.Vorrat = 4; TestHilfen.Rufe(vk, "OnEnable");
            var netz = g.GetComponent<MeshFilter>().sharedMesh;
            Assert.AreNotSame(mesh, netz); StringAssert.DoesNotContain("(Vorrat) (Vorrat)", netz.name, "Kopie einer Kopie");
            vk.Nimm(2);
            Assert.AreEqual(4 * 3, netz.GetTriangles(1).Length, "erstes Beeren-Teilnetz halbiert"); Assert.AreEqual(4 * 3, netz.GetTriangles(2).Length, "zweites Beeren-Teilnetz halbiert");
            Assert.AreEqual(8 * 3, netz.GetTriangles(0).Length, "Blätter bleiben");
            TestHilfen.Rufe(vk, "OnDisable");
            Assert.AreSame(mesh, g.GetComponent<MeshFilter>().sharedMesh, "OnDisable stellt bei zwei Teilnetzen nicht das Original her");
            Assert.IsTrue(netz == null, "Netzkopie wird beim Abschalten nicht freigegeben");
        }

        // ---------------------------------------------------------------- Skriptdateien
        [Test]
        public void Komponenten_LiegenInGleichnamigenDateien()
        {   // Unity speichert ein MonoBehaviour nur, wenn es in einer Datei gleichen Namens steht; sonst „Missing Script“ nach dem Laden
            var typen = typeof(Stamm).Assembly.GetTypes().Where(t => t.Namespace == "Landschaft" && typeof(MonoBehaviour).IsAssignableFrom(t) && !t.IsAbstract && !t.IsNested).ToList();
            Assert.Greater(typen.Count, 20);
            var skripte = UnityEditor.AssetDatabase.FindAssets("t:MonoScript", new[] { "Assets/Landschaft" })
                .Select(g => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.MonoScript>(UnityEditor.AssetDatabase.GUIDToAssetPath(g)))
                .Where(m => m != null && m.GetClass() != null).Select(m => m.GetClass()).ToHashSet();
            var fehlt = typen.Where(t => !skripte.Contains(t)).Select(t => t.Name).ToList();
            Assert.IsEmpty(fehlt, "Komponenten ohne gleichnamige Datei: " + string.Join(", ", fehlt));
        }

        // ---------------------------------------------------------------- Beschreibungen
        [TestCase("Beerenstrauch_01", "Beeren")]
        [TestCase("Laubbaum_02", "Holz")]
        [TestCase("Totholz_01", "Holz")]
        [TestCase("Fels_03", "Feuerstein")]
        [TestCase("Lagerfeuer_01", "Raubtiere")]
        [TestCase("Fackel", "Licht am Abend")]
        [TestCase("Zelt_01", "Schlafplatz für 4")]
        [TestCase("Zelt_Mammut", "Schlafplatz für 4")]
        [TestCase("Holzstapel", "Speichert: Holz")]
        [TestCase("Vorratsgrube", "Speichert")]
        [TestCase("Kraut_01", "Heilkraft")]
        public void Befehle_BeschreibungNenntAngebot(string objekt, string erwartet)
        {
            StringAssert.Contains(erwartet, Befehle.Beschreibung(objekt));
        }

        // ---------------------------------------------------------------- Zeltbau
        [TestCase(0f, -1)]
        [TestCase(0.02f, -1)]
        [TestCase(0.05f, 0)]
        [TestCase(0.4f, 1)]
        [TestCase(0.8f, 2)]
        [TestCase(0.99f, 2)]
        [TestCase(1f, 3)]
        public void Zeltbau_StufeFolgtDemFortschritt(float fortschritt, int stufe)
        {
            Assert.AreEqual(stufe, Zeltbau.Stufe_(fortschritt, 3));
        }

        [TestCase(0, 60, 5, 0)]
        [TestCase(1, 60, 5, 1)]
        [TestCase(30, 60, 5, 3)]
        [TestCase(60, 60, 5, 5)]
        [TestCase(200, 60, 5, 5)]
        public void Speicher_SichtbareStueckeFolgenDemVorrat(int bestand, int grenze, int plaetze, int erwartet)
        {
            Assert.AreEqual(erwartet, Speicher.Sichtbar(bestand, grenze, plaetze));
        }

        [TestCase("Trockengestell", "Fleisch, Fisch und Felle")]
        [TestCase("Vorratsgrube", "Nüsse und Honig")]
        [TestCase("Beerenkorb_Vorrat", "Beeren")]
        [TestCase("Wasserschlaeuche", "Wasser")]
        [TestCase("Werkplatz", "Feuerstein und Ocker")]
        public void Speicher_BeschreibungStimmt(string objekt, string erwartet)
        {
            StringAssert.Contains(erwartet, Befehle.Beschreibung(objekt));
        }

        [Test]
        public void Speicher_OrtInDerMeldung()
        {
            Assert.AreEqual("in den Beerenkorb", Sammler.Speicherort("Beerenkorb"));
            Assert.AreEqual("ans Trockengestell", Sammler.Speicherort("Trockengestell"));
            Assert.AreEqual("in die Vorratsgrube", Sammler.Speicherort("Vorratsgrube"));
            Assert.AreEqual("auf den Holzstapel", Sammler.Speicherort("Holzstapel"));
            Assert.AreEqual("Nüsse", Auswahl.Speichername("Nuesse")); Assert.AreEqual("Kräuter", Auswahl.Speichername("Kraeuter"));
        }

        [Test]
        public void Befehle_AufgabenDeckenWeltobjekteAb()
        {
            var namen = Befehle.Aufgaben.Select(a => a.aufgabe.Name).ToList();
            foreach (var n in new[] { "Beeren sammeln", "Pilze sammeln", "Kräuter sammeln", "Baum fällen", "Holz sammeln", "Feuerstein suchen" })
                CollectionAssert.Contains(namen, n);
            foreach (var a in Befehle.Aufgaben) { Assert.Greater(a.aufgabe.Dauer, 0f, a.aufgabe.Name); Assert.Greater(a.aufgabe.Ertraege.Length, 0, a.aufgabe.Name); }
            Assert.AreEqual("Tiere jagen", Befehle.Jagen.Name); Assert.AreEqual("Speere", Befehle.Jagen.Braucht);
            Assert.AreEqual("Wasser holen", Befehle.WasserHolen.Name); Assert.AreEqual("Fische fangen", Befehle.Fischen.Name);
        }

        [Test]
        public void Jahresverlauf_VierJahreszeiten()
        {
            CollectionAssert.AreEqual(new[] { "Fruehling", "Sommer", "Herbst", "Winter" }, Jahresverlauf.Namen);
        }

        [Test]
        public void Strategie_UmzugWerte()
        {
            var k = Strategie.KnopfVon(Strategie.Art.Umzug);
            Assert.AreEqual("U", k.Taste); Assert.AreEqual("Lager abbauen", k.Titel); Assert.AreEqual("Abbauen", k.Bild);
            Assert.AreEqual(Lagerumzug.Phase.Steht, Lagerumzug.Stand, "ohne Umzug steht das Lager");
            Assert.AreEqual("Lager abbauen", Strategie.TitelVon(k)); Assert.AreEqual("Abbauen", Strategie.BildVon(k));
            Assert.AreEqual(1, Strategie.Knoepfe.Count(x => x.Taste == "U"), "Taste U doppelt belegt");
            foreach (var bild in new[] { "Abbauen", "Aufbauen" }) Assert.IsTrue(System.IO.File.Exists("Assets/Landschaft/UI/Strategien/" + bild + ".png"), "Knopfbild fehlt: " + bild);
            StringAssert.Contains("Rechtsklick", k.Hinweis); StringAssert.Contains("Lager aufbauen", k.Hinweis);
        }

        [Test]
        public void Strategie_TastenEindeutigUndFrei()
        {
            var tasten = Strategie.Knoepfe.Select(k => k.Taste.ToUpperInvariant()).ToList();
            CollectionAssert.AllItemsAreUnique(tasten, "Strategietasten doppelt");
            foreach (var belegt in new[] { "W", "A", "S", "D", "Q", "E", "1", "2", "3", "4" }) CollectionAssert.DoesNotContain(tasten, belegt, "Taste schon belegt: " + belegt);
            CollectionAssert.AreEquivalent(System.Enum.GetValues(typeof(Strategie.Art)).Cast<Strategie.Art>(), Strategie.Knoepfe.Select(k => k.Art), "jede Strategie hat genau einen Knopf");
            foreach (var k in Strategie.Knoepfe) { Assert.IsFalse(string.IsNullOrEmpty(k.Titel)); Assert.IsFalse(string.IsNullOrEmpty(k.Hinweis)); Assert.IsFalse(string.IsNullOrEmpty(k.Bild)); }
        }

        [Test]
        public void Strategie_SetzenZaehltUndSammelnWechseltSache()
        {
            int stand = Strategie.Stand;
            try
            {
                Strategie.Setze(Strategie.Art.Sammeln, "Pilze sammeln");
                Assert.AreEqual(Strategie.Art.Sammeln, Strategie.Laufend); Assert.AreEqual(stand + 1, Strategie.Stand);
                Strategie.NaechsteRessource(); Assert.AreEqual("Kräuter sammeln", Strategie.Ressource); Assert.AreEqual(stand + 2, Strategie.Stand);
                Strategie.Setze(Strategie.Art.Sammeln, "Fische fangen"); Strategie.NaechsteRessource(); Assert.AreEqual(Strategie.Alles, Strategie.Ressource, "Liste läuft im Kreis");
                Assert.AreEqual(Strategie.Alles, Strategie.Ressourcen[0], "„Alles sammeln“ steht nicht zuerst im Feld");
                Assert.IsTrue(Strategie.SammeltGewaehltes("Holz sammeln") && Strategie.SammeltGewaehltes("Kräuter sammeln"), "„Alles sammeln“ zählt nicht jede Sache");
                Assert.IsFalse(Strategie.SammeltGewaehltes("Tiere jagen") || Strategie.SammeltGewaehltes("Baum fällen"), "„Alles sammeln“ zählt Jagd oder Fällen");
                Strategie.Setze(Strategie.Art.Sammeln, "Pilze sammeln"); Assert.IsFalse(Strategie.SammeltGewaehltes("Beeren sammeln"));
                foreach (var r in Strategie.Ressourcen) if (r != Strategie.Alles) Assert.IsNotNull(Befehle.WahlFuer(r).aufgabe, "keine Aufgabe für " + r);
            }
            finally { Strategie.Setze(Strategie.Art.Selbst, Strategie.Alles); }
        }

        [Test]
        public void Strategie_TrefferUndErtragNachGroesse()
        {
            var tiere = new Dictionary<string, Streuner>();
            foreach (var n in new[] { "Hirsch_01", "Mammut_01", "Mammut_Kalb_01", "Hase_01" }) { var s = Neu<Streuner>(n); s.gameObject.name = n; tiere[n] = s; }
            float hirsch = Strategie.Trefferchance(tiere["Hirsch_01"], 1f, 0);
            Assert.AreEqual(0.6f, hirsch, 1e-4f, "Erwachsener allein am Hirsch: 0,3 + 0,3");
            Assert.Less(Strategie.Trefferchance(tiere["Hirsch_01"], 0.6f, 0), hirsch, "Alte treffen schlechter");
            Assert.Greater(Strategie.Trefferchance(tiere["Hirsch_01"], 1f, 2), hirsch, "mehr Jäger treffen öfter");
            Assert.AreEqual(Strategie.Trefferchance(tiere["Hirsch_01"], 1f, 3), Strategie.Trefferchance(tiere["Hirsch_01"], 1f, 9), 1e-4f, "Helfer zählen höchstens dreifach");
            Assert.Less(Strategie.Trefferchance(tiere["Mammut_01"], 1f, 0), Strategie.Trefferchance(tiere["Mammut_Kalb_01"], 1f, 0), "Mammut schwerer als Kalb");
            int Fleisch(string n) => Strategie.Beuteertrag(n).First(e => e.Schluessel == "Fleisch").Menge;
            Assert.AreEqual(1, Fleisch("Hase_01")); Assert.AreEqual(3, Fleisch("Hirsch_01")); Assert.AreEqual(4, Fleisch("Mammut_Kalb_01")); Assert.AreEqual(6, Fleisch("Mammut_01"));
            Assert.IsTrue(Strategie.Beuteertrag("Wildschwein_01").Any(e => e.Schluessel == "Fell"), "großes Tier gibt Fell");
            Assert.IsFalse(Strategie.Beuteertrag("Gans_01").Any(e => e.Schluessel == "Fell"), "Gans hat kein Fell");
        }

        [Test]
        public void Sammler_NeigungStattFesterRollen()
        {
            var mann = Neu<Person>("Mann"); mann.Maennlich = true; mann.Alter = 30;
            var frau = Neu<Person>("Frau"); frau.Maennlich = false; frau.Alter = 30;
            var kind = Neu<Person>("Kind"); kind.Maennlich = true; kind.Alter = 12;
            Assert.Less(Sammler.Neigung(mann, "Tiere jagen"), 0f); Assert.AreEqual(0f, Sammler.Neigung(mann, "Beeren sammeln"));
            Assert.Less(Sammler.Neigung(frau, "Pilze sammeln"), 0f); Assert.AreEqual(0f, Sammler.Neigung(frau, "Tiere jagen"));
            Assert.AreEqual(0f, Sammler.Neigung(kind, "Tiere jagen"), "unter 16 keine Neigung");
            Assert.LessOrEqual(Mathf.Abs(Sammler.Neigung(mann, "Fische fangen")), 0.2f, "nur eine Neigung, kein Verbot");
        }

        [Test]
        public void Hund_NahFindetHund()
        {
            var h = Neu<Hund>("Hund"); h.transform.position = new Vector3(3, 0, 0); TestHilfen.Rufe(h, "OnEnable");
            try
            {
                Assert.AreSame(h, Hund.Nah(new Vector3(4, 0, 0), 2f));
                Assert.IsNull(Hund.Nah(new Vector3(10, 0, 0), 2f));
            }
            finally { TestHilfen.Rufe(h, "OnDisable"); }
        }

        [Test]
        public void Randscrollen_RichtungNachMausposition()
        {
            Vector2 R(float x, float y) => Spielkamera.Randrichtung(new Vector2(x, y), 1600f, 900f, 8f);
            Assert.AreEqual(Vector2.zero, R(800f, 450f), "Mitte schiebt");
            Assert.AreEqual(new Vector2(-1f, 0f), R(3f, 450f), "linker Rand");
            Assert.AreEqual(new Vector2(1f, 0f), R(1597f, 450f), "rechter Rand");
            Assert.AreEqual(new Vector2(0f, 1f), R(800f, 899f), "oberer Rand");
            Assert.AreEqual(new Vector2(0f, -1f), R(800f, 2f), "unterer Rand");
            Assert.AreEqual(new Vector2(1f, 1f), R(1600f, 900f), "Ecke oben rechts");
            Assert.AreEqual(new Vector2(-1f, 0f), R(-40f, 450f), "Maus links jenseits des Rands schiebt nicht");
            Assert.AreEqual(new Vector2(0f, 1f), R(800f, 950f), "Maus über dem oberen Rand hinaus schiebt nicht");
            Assert.AreEqual(new Vector2(1f, -1f), R(1700f, -30f), "Maus jenseits der Ecke unten rechts schiebt nicht");
        }

        [Test]
        public void Banner_Mondphasen()
        {
            string z;
            Assert.AreEqual("Neumond", Spielstatus.Mondname(0f, out z)); Assert.AreEqual("", z);
            Assert.AreEqual("Sichel", Spielstatus.Mondname(0.1f, out z)); Assert.AreEqual("zunehmend", z);
            Assert.AreEqual("Halbmond", Spielstatus.Mondname(0.25f, out z)); Assert.AreEqual("zunehmend", z);
            Assert.AreEqual("Dreiviertelmond", Spielstatus.Mondname(0.38f, out z));
            Assert.AreEqual("Vollmond", Spielstatus.Mondname(0.5f, out z)); Assert.AreEqual("", z);
            Assert.AreEqual("Halbmond", Spielstatus.Mondname(0.75f, out z)); Assert.AreEqual("abnehmend", z);
            Assert.AreEqual("Sichel", Spielstatus.Mondname(0.92f, out z)); Assert.AreEqual("abnehmend", z);
            Assert.AreEqual(1f, Spielstatus.Mondlicht(0.5f), 1e-4f); Assert.AreEqual(0f, Spielstatus.Mondlicht(1f), 1e-4f);
        }

        [Test]
        public void Tierrufe_NachTageszeitUndJahreszeit()
        {
            // Wolf heult nachts viel öfter als am Tag, Gänse ziehen im Winter fort, der Hirsch röhrt in der Brunft (Herbst)
            Assert.Greater(Tierrufe.Gewicht("Wolf_heult", 0f, 1), 3f * Tierrufe.Gewicht("Wolf_heult", 1f, 1), "Wolf nachts nicht lauter");
            Assert.AreEqual(0f, Tierrufe.Gewicht("Gaense", 1f, 3), 1e-5f, "Gänse rufen im Winter");
            Assert.Greater(Tierrufe.Gewicht("Hirsch", 0.5f, 2), 3f * Tierrufe.Gewicht("Hirsch", 0.5f, 0), "keine Brunft im Herbst");
            Assert.AreEqual(0f, Tierrufe.Gewicht("Adler", 0f, 1), 1e-5f, "Adler ruft nachts");
            Assert.Less(Tierrufe.Gewicht("Baer", 0.5f, 3), 0.2f * Tierrufe.Gewicht("Baer", 0.5f, 1), "Bär ruft in der Winterruhe");
            Assert.AreEqual(0f, Tierrufe.Gewicht("Unbekannt", 0.5f, 1), 1e-5f);
            // jede Zeile der Tabelle hat Arten, einen Abstand und mindestens einmal im Jahr ein Gewicht
            foreach (var r in Tierrufe.Tabelle)
            {
                Assert.Greater(r.Arten.Length, 0, r.Name); Assert.Greater(r.Abstand, 0f, r.Name); Assert.AreEqual(4, r.Jahreszeit.Length, r.Name);
                float jahr = 0f; for (int j = 0; j < 4; j++) jahr += Tierrufe.Gewicht(r, 0f, j) + Tierrufe.Gewicht(r, 1f, j);
                Assert.Greater(jahr, 0f, r.Name + " ruft nie");
            }
        }

        [Test]
        public void Einstellungen_ReglerVorgabenUndProzent()
        {
            Assert.AreEqual(6, Einstellungsfenster.Schluessel.Length); Assert.AreEqual(Einstellungsfenster.Schluessel.Length, Einstellungsfenster.Titel.Length);
            Assert.AreEqual(Gestaltung.TonGesamt, Einstellungsfenster.Vorgabe("Gesamt")); Assert.AreEqual(Gestaltung.TonTiere, Einstellungsfenster.Vorgabe("Tiere"));
            Assert.AreEqual(Gestaltung.TonDonner, Einstellungsfenster.Vorgabe("Donner")); Assert.AreEqual(Gestaltung.TonAuswahl, Einstellungsfenster.Vorgabe("Auswahl"));
            foreach (var k in Einstellungsfenster.Schluessel) { float v = Einstellungsfenster.Vorgabe(k); Assert.IsTrue(v > 0f && v <= 1f, k); }
            Assert.AreEqual("0 %", Einstellungsfenster.Prozent(0f)); Assert.AreEqual("55 %", Einstellungsfenster.Prozent(0.55f)); Assert.AreEqual("100 %", Einstellungsfenster.Prozent(1.4f));
            Assert.AreEqual("Staemme.Ton.Tiere", Einstellungsfenster.Prefs("Tiere"));
            // Anteil auf einer Spur: links 0, Mitte ½, rechts 1, außerhalb begrenzt (Bildschirmpunkte einer Overlay-Leinwand = Weltkoordinaten)
            var go = new GameObject("Spur", typeof(RectTransform)); var rt = (RectTransform)go.transform;
            try
            {
                rt.sizeDelta = new Vector2(200f, 10f); rt.position = new Vector3(300f, 100f, 0f);
                Assert.AreEqual(0f, Einstellungsfenster.Anteil(rt, new Vector2(200f, 100f)), 0.01f);
                Assert.AreEqual(0.5f, Einstellungsfenster.Anteil(rt, new Vector2(300f, 100f)), 0.01f);
                Assert.AreEqual(0.75f, Einstellungsfenster.Anteil(rt, new Vector2(350f, 104f)), 0.01f);
                Assert.AreEqual(1f, Einstellungsfenster.Anteil(rt, new Vector2(900f, 100f)), 0.01f);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Geraeusche_KlangFuerUndLautstaerken()
        {
            Assert.AreEqual("Mann", Geraeusche.KlangFuerPerson(true, 30)); Assert.AreEqual("Frau", Geraeusche.KlangFuerPerson(false, 17));
            Assert.AreEqual("Kind", Geraeusche.KlangFuerPerson(true, 11)); Assert.AreEqual("Kind", Geraeusche.KlangFuerPerson(false, 3));
            foreach (var t in new[] { "Hund", "Wolf", "Hirsch", "Wildschwein", "Wildpferd", "Hoehlenbaer", "Mammut", "Hase", "Biber", "Ente", "Fische" })
                Assert.AreEqual(t, Geraeusche.KlangFuerTier(t + "_3"), t);
            var dinge = new Dictionary<string, string> {
                { "Lagerfeuer_01", "Feuer" }, { "Fackel_2", "Feuer" }, { "Zelt_1", "Zelt" }, { "Laubbaum_4", "Laubbaum" }, { "Nadelbaum_2", "Nadelbaum" }, { "Totbaum_1", "Nadelbaum" },
                { "Beerenstrauch_3", "Strauch" }, { "Pilze_1", "Strauch" }, { "Kraut_2", "Strauch" }, { "Farn_1", "Strauch" }, { "Schilf_1", "Strauch" },
                { "Fels_7", "Fels" }, { "Feuerstein_1", "Fels" }, { "Wasserstelle", "Wasser" }, { "Fischplatz", "Wasser" },
                { "Holzstapel", "Holz" }, { "Totholz_2", "Holz" }, { "Baumstumpf_1", "Holz" }, { "Trockengestell", "Holz" },
                { "Vorratsgrube_1", "Vorratsgrube" }, { "Totem", "Heilig" }, { "Steinkreis", "Heilig" }, { "Opferstein", "Heilig" }, { "Stein_3", "Fels" }, { "Hoehlenmalerei", "Heilig" }, { "Unbekannt", "Sonst" } };
            foreach (var kv in dinge) Assert.AreEqual(kv.Value, Geraeusche.KlangFuerDing(kv.Key), kv.Key);
            // Lautstärken: nur die aktive Jahreszeit, Tag/Nacht nach Tageslicht, Regen dämpft, Sturm löst Wind ab, Schnee statt Regen
            var z = Geraeusche.Ziele(3, 0f, 0f, 0f, false, false, 1f, 1f);
            Assert.AreEqual(1f, z[7], 1e-4f, "Winternacht"); Assert.AreEqual(0f, z[3], 1e-4f, "Wintertag nachts"); Assert.AreEqual(0f, z[5] + z[4] + z[6], 1e-4f, "andere Jahreszeit hörbar");
            z = Geraeusche.Ziele(1, 1f, 0f, 1f, false, false, 1f, 1f);
            Assert.AreEqual(0.4f, z[1], 1e-4f, "Regen dämpft die Umgebung nicht"); Assert.AreEqual(1f, z[10], 1e-4f, "Regen"); Assert.AreEqual(0f, z[11], 1e-4f, "Starkregen ohne Gewitter");
            z = Geraeusche.Ziele(1, 1f, 0f, 1f, false, true, 1f, 1f); Assert.AreEqual(1f, z[11], 1e-4f, "Starkregen im Gewitter");
            z = Geraeusche.Ziele(3, 1f, 0f, 1f, true, false, 1f, 1f); Assert.AreEqual(0f, z[10], 1e-4f, "Regen im Winter"); Assert.AreEqual(1f, z[12], 1e-4f, "Schneetreiben");
            z = Geraeusche.Ziele(1, 1f, 1f, 0f, false, false, 1f, 1f); Assert.AreEqual(1f, z[9], 1e-4f, "Sturm"); Assert.AreEqual(0f, z[8], 1e-4f, "Wind neben Sturm");
            z = Geraeusche.Ziele(1, 1f, 0.5f, 0f, false, false, 1f, 1f); Assert.Greater(z[8], 0.5f, "Wind"); Assert.AreEqual(0f, z[9], 1e-4f, "Sturm bei mäßigem Wind");
        }
    }
}
