using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Landschaft.Tests
{
    /// <summary>
    /// Baut die Sammel-Testszene einmal neu und prüft ihren Aufbau ohne Play-Modus: Gelände, Wasser, Himmel,
    /// Lager, Menschen, Tiere, Oberfläche, Kameras, Effekte und dass nichts fehlt oder ineinander steht.
    /// </summary>
    [TestFixture, Category("Szene")]
    public class SzenenTests
    {
        [OneTimeSetUp]
        public void SzeneBauen()
        {
            if (Application.isPlaying) EditorApplication.isPlaying = false;
            TestHilfen.OeffneSzene(neuBauen: true);
            // frisch von der Platte laden: so zeigen sich Fehler, die erst beim Speichern entstehen (z. B. fehlende Skripte)
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(TestHilfen.Szene, UnityEditor.SceneManagement.OpenSceneMode.Single);
            Assert.IsNotNull(TestHilfen.Wurzel, "Szenenwurzel „Sammeltest“ fehlt nach dem Bau");
        }

        static T Eine<T>() where T : Object { var o = Object.FindFirstObjectByType<T>(FindObjectsInactive.Include); Assert.IsNotNull(o, typeof(T).Name + " fehlt in der Szene"); return o; }
        static Vector3 Lagermitte => TestHilfen.Weltobjekte("Lagerfeuer").First().position;

        // ---------------------------------------------------------------- Vollständigkeit
        [Test]
        public void Szene_KeineFehlendenSkripteNetzeOderMaterialien()
        {
            int skripte = 0; var ohneNetz = new List<string>(); var ohneMaterial = new List<string>();
            foreach (var t in TestHilfen.Wurzel.GetComponentsInChildren<Transform>(true))
            {
                skripte += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                var mf = t.GetComponent<MeshFilter>(); if (mf != null && mf.sharedMesh == null) ohneNetz.Add(t.name);
                var r = t.GetComponent<MeshRenderer>(); if (r != null && r.sharedMaterials.Any(m => m == null)) ohneMaterial.Add(t.name);
            }
            Assert.AreEqual(0, skripte, "fehlende Skripte");
            Assert.IsEmpty(ohneNetz, "Objekte ohne Netz: " + string.Join(", ", ohneNetz.Take(10)));
            Assert.IsEmpty(ohneMaterial, "Objekte ohne Material: " + string.Join(", ", ohneMaterial.Take(10)));
        }

        [Test]
        public void Szene_AlleSystemeVorhanden()
        {
            Eine<Gelaende>(); Eine<Hindernisse>(); Eine<Stamm>(); Eine<Wirtschaft>(); Eine<Tagesverlauf>(); Eine<Jahresverlauf>();
            Eine<Wetter>(); Eine<Regenbogen>(); Eine<Sichtfeld>(); Eine<Spielstatus>(); Eine<Auswahl>(); Eine<Befehle>(); Eine<Minikarte>();
            Eine<Spielkamera>(); Eine<Schaerfe>(); Eine<Hund>();
            var g = Eine<Geraeusche>();
            Assert.IsTrue(g.UmgebungTag.All(c => c != null) && g.UmgebungNacht.All(c => c != null), "Umgebungsschleife fehlt");
            Assert.IsNotNull(g.Wind); Assert.IsNotNull(g.Sturm); Assert.IsNotNull(g.Regen); Assert.IsNotNull(g.Starkregen); Assert.IsNotNull(g.Schneetreiben);
            var leer = g.Auswahllaute.Where(k => k.Clips == null || k.Clips.Length == 0).Select(k => k.Name).ToList();
            Assert.IsEmpty(leer, "Auswahllaute ohne Clip: " + string.Join(", ", leer)); Assert.AreEqual(25, g.Auswahllaute.Count, "Anzahl Auswahllaute");
            var gw = Eine<Wetter>().GetComponent<Gewitter>(); Assert.IsNotNull(gw, "Gewitter nicht vorbereitet");
            Assert.Greater(gw.NahKlaenge.Length, 0, "Donner nah fehlt"); Assert.Greater(gw.FernKlaenge.Length, 0, "Donner fern fehlt");
            Assert.Greater(Object.FindObjectsByType<Wolke>(FindObjectsSortMode.None).Length, 2, "zu wenige Wolken");
            Assert.IsNotNull(GameObject.Find("Sonne"), "Sonne fehlt"); Assert.IsNotNull(TestHilfen.Finde("Mond").FirstOrDefault(), "Mond fehlt");
            Assert.IsNotNull(TestHilfen.Finde("Sterne").FirstOrDefault(), "Sterne fehlen"); Assert.IsNotNull(TestHilfen.Finde("Himmel").FirstOrDefault(), "Himmel fehlt");
        }

        // ---------------------------------------------------------------- Gelände und Wasser
        [Test]
        public void Gelaende_OrganischeFormUndHoehenunterschiede()
        {
            var g = Eine<Gelaende>();
            var radien = new List<float>();
            for (int k = 0; k < 72; k++)
            {
                // von außen nach innen bis zur ersten Landstelle: See und Fluss im Inneren zählen nicht als Küste
                float a = k * 5f * Mathf.Deg2Rad; float r = 200f;
                while (r > 2f && g.Hoehe(Mathf.Cos(a) * r, Mathf.Sin(a) * r) <= g.Wasser) r -= 0.5f;
                radien.Add(r);
            }
            float mittel = radien.Average(), streu = Mathf.Sqrt(radien.Select(r => (r - mittel) * (r - mittel)).Average());
            Assert.Greater(mittel, 40f, "Insel zu klein für die große Welt (Radius 23–27 m × Größe 2)");
            Assert.Greater(streu / mittel, 0.04f, "Küste fast kreisrund");
            // kein Quadrat: Abstand der Küste in den Diagonalen nicht ≈ √2 × Achsen
            float achse = (radien[0] + radien[18] + radien[36] + radien[54]) / 4f, diag = (radien[9] + radien[27] + radien[45] + radien[63]) / 4f;
            Assert.Less(diag / achse, 1.3f, "Insel wirkt quadratisch");
            float min = float.MaxValue, max = float.MinValue;
            for (float x = -60f; x <= 60f; x += 2f) for (float z = -60f; z <= 60f; z += 2f) { float h = g.Hoehe(x, z); if (h > g.Wasser) { min = Mathf.Min(min, h); max = Mathf.Max(max, h); } }
            Assert.Greater(max - min, 3f, "zu wenig Höhenunterschied an Land");
            Assert.Greater(g.N, 300, "Gelände zu grob aufgelöst");
        }

        [Test]
        public void Wasser_SeeFlussUndMeer()
        {
            var wasser = TestHilfen.Finde("Wasser").Select(t => t.GetComponent<MeshFilter>()).FirstOrDefault(m => m != null);
            Assert.IsNotNull(wasser, "Wasserfläche fehlt");
            Assert.GreaterOrEqual(wasser.sharedMesh.subMeshCount, 2, "See und Fluss als eigene Teilnetze erwartet");
            Assert.Greater(wasser.sharedMesh.GetTriangles(0).Length, 30, "See zu klein"); Assert.Greater(wasser.sharedMesh.GetTriangles(1).Length, 30, "Fluss zu klein");
            var meer = TestHilfen.Finde("Meer").FirstOrDefault(); Assert.IsNotNull(meer, "Meer fehlt"); Assert.IsNotNull(meer.GetComponent<Wellen>(), "Meer ohne Wellen");
        }

        // ---------------------------------------------------------------- Natur
        [Test]
        public void Baeume_ZufaelligGedrehtMitVierJahreszeiten()
        {
            var baeume = TestHilfen.Weltobjekte("Laubbaum", "Nadelbaum");
            Assert.Greater(baeume.Count, 60, "zu wenige Bäume");
            var winkel = baeume.Select(b => b.eulerAngles.y).ToList(); float m = winkel.Average();
            float streu = Mathf.Sqrt(winkel.Select(w => (w - m) * (w - m)).Average());
            Assert.Greater(streu, 60f, "Bäume sind nicht zufällig gedreht");
            int mitVarianten = baeume.Count(b => Jahresverlauf.Namen.All(n => b.Find(n) != null || b.Find("LowPoly/" + n) != null && b.Find("Meshy/" + n) != null));
            Assert.GreaterOrEqual(mitVarianten, baeume.Count * 9 / 10, "Bäume ohne die vier Jahreszeiten-Varianten");
            var skal = baeume.Select(b => b.localScale.y).ToList(); Assert.Greater(skal.Max() - skal.Min(), 0.1f, "alle Bäume gleich groß");
        }

        [Test]
        public void Natur_GrasBeerenUndPflanzen()
        {
            Assert.Greater(TestHilfen.Weltobjekte("Gras").Count, 300, "zu wenig Gras");
            var straeucher = TestHilfen.Weltobjekte("Beerenstrauch"); Assert.Greater(straeucher.Count, 8, "zu wenige Beerensträucher");
            foreach (var s in straeucher) Assert.IsNotNull(s.GetComponent<Vorkommen>(), s.name + " ohne Beerenvorrat");
            Assert.Greater(TestHilfen.Weltobjekte("Pilze").Count, 2, "keine Pilze"); Assert.Greater(TestHilfen.Weltobjekte("Kraut", "Farn").Count, 2, "keine Kräuter");
            Assert.Greater(TestHilfen.Weltobjekte("Fels", "Stein").Count, 5, "zu wenige Felsen");
            Assert.Greater(TestHilfen.Weltobjekte("Schilf").Count, 20, "zu wenig Schilf an See und Fluss");
        }

        // ---------------------------------------------------------------- Lager
        [Test]
        public void Lager_FeuerInDerMitteZelteRingsumFackelringAussen()
        {
            var mitte = Lagermitte;
            var zelte = TestHilfen.Weltobjekte("Zelt"); Assert.AreEqual(3, zelte.Count, "drei Zelte erwartet");
            CollectionAssert.AreEquivalent(new[] { "Zelt_Stangen", "Zelt_Mammut", "Zelt_Kuppel" }, zelte.Select(z => z.name).ToArray(), "je ein Stangenzelt, eine Mammutknochenhütte, eine Kuppelhütte");
            foreach (var z in zelte)
            {
                var ms = z.GetComponent<Modellstil>(); Assert.IsNotNull(ms, z.name + " lässt sich nicht auf Low-Poly umschalten");
                Assert.IsTrue(ms.LowPoly != null && ms.Meshy != null && ms.LowPoly.transform.childCount == 4 && ms.Meshy.transform.childCount == 4, z.name + ": Gruppen LowPoly/Meshy mit je vier Jahreszeiten erwartet");
                var zb = z.GetComponent<Zeltbau>(); Assert.IsNotNull(zb, z.name + " hat keinen Auf- und Abbau");
                Assert.AreEqual(3, zb.Stufen.Length, z.name + ": drei Baustufen erwartet");
                Assert.IsTrue(zb.Stufen.All(x => x != null && !x.activeSelf && x.GetComponentInChildren<MeshRenderer>(true) != null), z.name + ": Baustufen fehlen oder sind zu sehen");
            }
            foreach (var z in zelte) Assert.AreEqual(3.4f, TestHilfen.FlachAbstand(z.position, mitte), 0.7f, z.name + " nicht im Zeltring");
            var winkel = zelte.Select(z => Mathf.Atan2(z.position.z - mitte.z, z.position.x - mitte.x) * Mathf.Rad2Deg).OrderBy(w => w).ToList();
            Assert.AreEqual(120f, Mathf.DeltaAngle(winkel[0], winkel[1]), 15f, "Zelte nicht gleichmäßig verteilt"); Assert.AreEqual(120f, Mathf.DeltaAngle(winkel[1], winkel[2]), 15f);
            foreach (var z in zelte)
            {   // Eingang zeigt zum Feuer: Vorderseite (+z des Modells) Richtung Mitte
                var zurMitte = (mitte - z.position); zurMitte.y = 0f;
                Assert.Greater(Vector3.Dot(z.forward, zurMitte.normalized), 0.7f, z.name + ": Eingang zeigt nicht zum Feuer");
            }
            var fackeln = TestHilfen.Finde("Fackel").Where(t => t.GetComponentInChildren<Feuer>(true) != null && t.name == "Fackel").ToList();
            Assert.AreEqual(6, fackeln.Count, "sechs Fackeln erwartet");
            foreach (var f in fackeln) Assert.AreEqual(5.2f, TestHilfen.FlachAbstand(f.position, mitte), 0.6f, "Fackel nicht im äußeren Ring");
            Assert.Greater(fackeln.Min(f => TestHilfen.FlachAbstand(f.position, mitte)), zelte.Max(z => TestHilfen.FlachAbstand(z.position, mitte)), "Fackeln müssen außen um die Zelte stehen");
        }

        [Test]
        public void Lager_KeineUeberlappungen()
        {
            var teile = TestHilfen.Weltobjekte("Zelt", "Holzstapel", "Trockengestell", "Vorratsgrube", "Totem", "Lagerfeuer", "Kraeutergestell", "Wasserschlaeuche", "Knochenhaufen", "Werkplatz").ToList();
            teile.AddRange(TestHilfen.Finde("Fackel").Where(t => t.name == "Fackel"));
            var konflikte = new List<string>();
            for (int i = 0; i < teile.Count; i++) for (int j = i + 1; j < teile.Count; j++)
            {
                var a = TestHilfen.Umriss(teile[i]); var b = TestHilfen.Umriss(teile[j]);
                // Grundfläche als Kreis (80 % der halben kleineren Kantenlänge): verdrehte Kästen zählen nicht als Überlappung
                float ra = 0.8f * 0.5f * Mathf.Min(a.size.x, a.size.z), rb = 0.8f * 0.5f * Mathf.Min(b.size.x, b.size.z);
                if (TestHilfen.FlachAbstand(teile[i].position, teile[j].position) < ra + rb) konflikte.Add(teile[i].name + " ↔ " + teile[j].name);
            }
            Assert.IsEmpty(konflikte, "Lagerteile stehen ineinander: " + string.Join(", ", konflikte));
        }

        /// <summary>Rohstoffe der Statusleiste, die einen Speicher im Lager haben (Hergestelltes nicht).</summary>
        static readonly string[] Rohstoffe = { "Holz", "Beeren", "Pilze", "Nuesse", "Honig", "Wasser", "Fleisch", "Fisch", "Fell", "Knochen", "Feuerstein", "Ocker", "Kraeuter" };

        [Test]
        public void Lager_JederRohstoffHatGenauEinenSpeicher()
        {
            var alle = Object.FindObjectsByType<Speicher>(FindObjectsSortMode.None);
            var feuer = TestHilfen.Weltobjekte("Lagerfeuer").First().transform.position;
            foreach (var k in Rohstoffe)
            {
                var t = alle.Where(s => s.Schluessel.Contains(k)).ToList();
                Assert.AreEqual(1, t.Count, k + ": nicht genau ein Speicher (" + string.Join(", ", t.Select(s => s.Titel)) + ")");
                var sp = t[0];
                Assert.IsFalse(string.IsNullOrEmpty(sp.Titel), k + ": Speicher ohne Titel");
                Assert.IsNotNull(sp.Ablage, sp.Titel + ": keine Ablage");
                Assert.Less(TestHilfen.FlachAbstand(sp.transform.position, feuer), 6f, sp.Titel + " steht nicht im Lager");
                Assert.Greater(TestHilfen.FlachAbstand(sp.Ablage.position, feuer), 0.9f, sp.Titel + ": Ablage liegt im Feuer");
                bool zeigt = sp.Wachsen || (sp.Fuellung != null && sp.Schluessel[0] == k) || sp.Reihen.Any(r => r.Schluessel == k && r.Stuecke.Length > 0 && r.Stuecke.All(x => x != null && x.GetComponentInChildren<Renderer>(true) != null));
                Assert.IsTrue(zeigt, sp.Titel + " zeigt den Vorrat an " + k + " nicht");
                Assert.IsFalse(sp.gameObject.isStatic, sp.Titel + " ist statisch (Stücke könnten nicht schalten)");
            }
            // kein Speicher steht in einem Zelt
            foreach (var z in TestHilfen.Weltobjekte("Zelt"))
                foreach (var sp in alle) Assert.Greater(TestHilfen.FlachAbstand(sp.transform.position, z.transform.position), 1.4f, sp.Titel + " steht im " + z.name);
        }

        [Test]
        public void Lager_HolzstapelUndFeuer()
        {
            var hs = TestHilfen.Weltobjekte("Holzstapel").FirstOrDefault(); Assert.IsNotNull(hs); var hsp = hs.GetComponent<Speicher>(); Assert.IsNotNull(hsp, "Holzstapel ist kein Speicher"); Assert.IsTrue(hsp.Wachsen, "Holzstapel wächst nicht mit dem Vorrat");
            var w = Eine<Wirtschaft>(); Assert.IsNotNull(w.Lagerfeuer, "Wirtschaft kennt das Lagerfeuer nicht"); Assert.AreEqual(6, w.Fackeln.Length);
            Assert.AreEqual(1f, w.Lagerfeuer.Staerke, 1e-3f); foreach (var f in w.Fackeln) { Assert.IsNotNull(f); Assert.Less(f.Staerke, 0.5f, "Fackel heller als ein halbes Lagerfeuer"); }
            Assert.AreSame(w.Lagerfeuer, Auswahl.Ziel.FeuerVon(TestHilfen.Weltobjekte("Lagerfeuer").First()), "Klick aufs Lagerfeuer findet seine Flammen nicht");
        }

        // ---------------------------------------------------------------- Menschen und Tiere
        [Test]
        public void Menschen_NamenRollenZelteUndKinder()
        {
            var personen = Object.FindObjectsByType<Person>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.GreaterOrEqual(personen.Length, 10, "zu wenige Menschen");
            Assert.IsTrue(personen.All(p => !string.IsNullOrEmpty(p.Name)), "Mensch ohne Namen");
            Assert.AreEqual(personen.Length, personen.Select(p => p.Name).Distinct().Count(), "doppelte Namen");
            Assert.Greater(personen.Count(p => p.Alter < 12), 1, "zu wenige Kinder"); Assert.Greater(personen.Count(p => p.Alter >= 55), 0, "keine Alten");
            foreach (var p in personen.Where(p => p.Alter < 12))
            {
                var b = p.GetComponent<Begleiter>(); Assert.IsNotNull(b, p.Name + " (" + p.Alter + ") ohne Begleiter: Kinder dürfen nie allein sein");
                Assert.AreEqual(p.Alter <= 7, b.Folgt, p.Name + ": Kinder bis 7 folgen der Mutter, ältere nicht");
                Assert.IsNotNull(b.Zelt, p.Name + " hat kein Zelt für die Nacht");
            }
            var belegung = new Dictionary<Transform, int>();
            foreach (var p in personen)
            {
                var zelt = p.GetComponent<Begleiter>()?.Zelt ?? p.GetComponent<Sammler>()?.Zelt; if (zelt == null) continue;
                belegung[zelt] = belegung.TryGetValue(zelt, out var n) ? n + 1 : 1;
            }
            foreach (var kv in belegung) Assert.LessOrEqual(kv.Value, 4, kv.Key.name + " überbelegt");
            Assert.Greater(Object.FindObjectsByType<Sammler>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, 5, "zu wenige Sammler");
        }

        [Test]
        public void Tiere_HerdenRaubtiereUndWildAusserhalbDesLagers()
        {
            var tiere = Object.FindObjectsByType<Streuner>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(x => x.GetComponent<Person>() == null).ToArray();   // streifende Kinder nutzen Streuner
            Assert.Greater(tiere.Length, 30, "zu wenige Tiere");
            foreach (var art in new[] { "Wolf", "Hoehlenbaer", "Hoehlenloewe", "Saebelzahnkatze" })
            {
                var t = tiere.Where(x => x.name.StartsWith(art)).ToList(); Assert.IsNotEmpty(t, art + " fehlt");
                Assert.IsTrue(t.All(x => x.Art == Streuner.Wesen.Raubtier), art + " ist kein Raubtier");
            }
            foreach (var art in new[] { "Rentier", "Hirsch", "Wildpferd", "Mammut", "Hase" })
                Assert.IsTrue(tiere.Where(x => x.name.StartsWith(art)).All(x => x.Art == Streuner.Wesen.Beute), art + " ist keine Beute");
            Assert.IsTrue(tiere.Any(x => x.Lebensraum == Streuner.Raum.Wasser), "keine Wassertiere");
            Assert.IsTrue(tiere.Any(x => x.Hoehe > 0f), "keine Vögel");
            int gruppen = tiere.Count(x => x.Leittier != null); Assert.Greater(gruppen, 10, "Tiere ziehen nicht in Gruppen");
            var mitte = Lagermitte;
            foreach (var kind in Object.FindObjectsByType<Streuner>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(x => x.GetComponent<Person>() != null))
                Assert.IsFalse(TestHilfen.Lies<bool>(kind, "Wild"), kind.name + " gilt als Wildtier und darf nicht ins Lager");
            var drin = tiere.Where(x => TestHilfen.Lies<bool>(x, "Wild") && TestHilfen.FlachAbstand(x.transform.position, mitte) < 6f).Select(x => x.name).ToList();
            Assert.IsEmpty(drin, "Wildtiere starten im sicheren Lager: " + string.Join(", ", drin));
            var hund = Eine<Hund>(); Assert.IsNotNull(hund.GetComponent<Streuner>()); Assert.AreEqual(mitte.x, hund.Lager.x, 0.5f);
        }

        // ---------------------------------------------------------------- Oberfläche
        [Test]
        public void Oberflaeche_StatusleisteMitModellsymbolen()
        {
            var s = Eine<Spielstatus>();
            Assert.GreaterOrEqual(s.Eintraege.Length, 20, "zu wenige Einträge in der Statusleiste");
            foreach (var e in s.Eintraege)
            {
                Assert.IsNotNull(e.Zahl, e.Schluessel + " ohne Zahl");
                var bilder = e.Feld.GetComponentsInChildren<Image>(true).Where(i => i.sprite != null && i.sprite.texture != null && i.sprite.texture.width >= 32).ToList();
                Assert.IsNotEmpty(bilder, e.Schluessel + " ohne Symbol");
                var pfad = AssetDatabase.GetAssetPath(bilder[0].sprite).ToLowerInvariant();
                StringAssert.DoesNotContain("web", pfad, e.Schluessel + ": Symbol aus dem Webspiel statt vom 3D-Modell");
            }
            foreach (var schluessel in new[] { "Maenner", "Frauen", "Kinder", "Holz", "Beeren", "Fleisch", "Fell", "Speere", "Zelte" })
                Assert.IsTrue(s.Eintraege.Any(e => e.Schluessel == schluessel), schluessel + " fehlt in der Leiste");
            Assert.IsNotNull(s.BannerName); Assert.IsNotNull(s.BannerUhr); Assert.IsNotNull(s.BannerJahreszeit); Assert.IsNotNull(s.BannerWetter); Assert.IsNotNull(s.BannerTemperatur);
            // Felsband: Steinplatte, Piktogramme je Jahreszeit und Wetter, Gestirn auf der Tagesbahn
            var band = s.BannerName.transform.parent.parent.GetComponent<UnityEngine.UI.Image>();
            Assert.IsNotNull(band.sprite, "Felsband ohne Steinplatte"); Assert.AreEqual(UnityEngine.UI.Image.Type.Sliced, band.type, "Steinplatte nicht neungeteilt");
            Assert.IsNotNull(s.BannerSonne, "Gestirn auf der Tagesbahn fehlt"); Assert.IsNotNull(s.BannerBahnMond, "Mond auf der Tagesbahn fehlt"); Assert.IsNotNull(s.BannerMond, "Mondabschnitt fehlt"); Assert.IsNotNull(s.BannerMondSchatten);
            Assert.IsNotNull(band.transform.Find("Holzrahmen"), "Felsband ohne Holzrahmen"); Assert.AreEqual(6, s.BannerChips.Length, "Banner-Abschnitte für den Hinweis"); Assert.IsNotNull(s.BildSonne); Assert.IsNotNull(s.BildMond); Assert.IsNotNull(s.BildSchnee);
            Assert.AreEqual(4, s.JahreszeitBilder.Length); Assert.IsTrue(s.JahreszeitBilder.All(b => b != null), "Jahreszeit-Piktogramm fehlt");
            Assert.AreEqual(System.Enum.GetValues(typeof(Wetter.Art)).Length, s.WetterBilder.Length, "Wetter-Piktogramme passen nicht zu Wetter.Art");
            for (int i = 1; i < s.WetterBilder.Length; i++) Assert.IsNotNull(s.WetterBilder[i], "Wetter-Piktogramm fehlt: " + (Wetter.Art)i);
        }

        [Test]
        public void Oberflaeche_KamerasLassenRauchUndNamenWeg()
        {
            int rauch = 1 << Partikel.Effektebene, schild = 1 << Person.Schildebene;
            var a = Eine<Auswahl>(); var mk = Eine<Minikarte>();
            foreach (var cam in new[] { a.Portraetkamera, a.Kachelkamera, mk.Kartenkamera })
            {
                Assert.IsNotNull(cam); Assert.AreEqual(0, cam.cullingMask & rauch, cam.name + " zeigt Rauch (große Quadrate im Porträt)");
                Assert.AreEqual(0, cam.cullingMask & schild, cam.name + " zeigt Namensschilder");
            }
            Assert.AreNotEqual(0, Camera.main.cullingMask & rauch, "Spielkamera muss den Rauch zeigen");
        }

        [Test]
        public void Oberflaeche_MinikarteMitHimmelsrichtungen()
        {
            var mk = Eine<Minikarte>();
            Assert.IsNotNull(mk.Maske, "Minikarte ohne drehbare Maske"); Assert.AreEqual(4, mk.Plaketten?.Length ?? 0, "vier Himmelsrichtungen erwartet");
            var texte = mk.Plaketten.Select(p => p.GetComponentInChildren<Text>().text).ToArray(); CollectionAssert.AreEquivalent(new[] { "N", "O", "S", "W" }, texte);
            Assert.Greater(mk.Plaketten[0].anchoredPosition.y, 0f, "Norden steht anfangs nicht oben");
            Assert.IsTrue(mk.Kartenkamera.orthographic, "Kartenkamera nicht orthografisch");
        }

        // ---------------------------------------------------------------- Kamera und Effekte
        [Test]
        public void Kamera_MindesthoeheUeberDemHoechstenBaum()
        {
            var spiel = Eine<Spielkamera>();
            float hoechster = TestHilfen.Weltobjekte("Laubbaum", "Nadelbaum", "Mammutbaum", "Totbaum").Max(b => TestHilfen.Umriss(b).size.y);
            Assert.AreEqual(hoechster * 1.2f, spiel.MinHoehe, hoechster * 0.25f, "Mindesthöhe = höchster Baum + 20 %");
            Assert.GreaterOrEqual(spiel.MinAbstand, spiel.MinHoehe);
            Assert.Greater(spiel.MaxAbstand, spiel.MinAbstand * 3f);
        }

        [Test]
        public void Effekte_VolumeMitTiefenschaerfeUndBloom()
        {
            var vol = Object.FindObjectsByType<Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(v => v.isGlobal);
            Assert.IsNotNull(vol, "kein globales Volume"); Assert.IsNotNull(vol.sharedProfile, "Volume ohne Profil");
            Assert.IsTrue(vol.sharedProfile.Has<DepthOfField>(), "keine Tiefenschärfe"); Assert.IsTrue(vol.sharedProfile.Has<Bloom>(), "kein Bloom");
            Assert.IsNotNull(Eine<Schaerfe>().Volume, "Autofokus ohne Volume");
        }

        [Test]
        public void Strategie_KnoepfeSindDreidimensional()
        {
            var sl = Object.FindFirstObjectByType<StrategieLeiste>(); Assert.IsNotNull(sl, "Strategieleiste fehlt");
            Assert.IsNotNull(Object.FindFirstObjectByType<Lagerumzug>(), "Lagerumzug fehlt in der Szene");
            Assert.IsNotNull(sl.BildAbbauen); Assert.IsNotNull(sl.BildAufbauen); Assert.IsNotNull(sl.GlanzOben); Assert.IsNotNull(sl.GlanzGedrueckt);
            for (int i = 0; i < sl.Knoepfe.Length; i++)
            {
                var k = sl.Knoepfe[i]; string n = Strategie.Knoepfe[i].Titel;
                foreach (var teil in new[] { "Schatten", "Sockel", "Koerper" }) Assert.IsNotNull(k.Find(teil), n + ": " + teil + " fehlt");
                Assert.AreEqual(0, k.Find("Schatten").GetSiblingIndex(), n + ": Schatten liegt nicht zuunterst");
                Assert.Less(k.Find("Sockel").GetComponent<RectTransform>().anchoredPosition.y, -2f, n + ": Sockel zeigt keine Dicke");
                foreach (var teil in new[] { "Bild", "Kante", "Rahmen" }) Assert.IsNotNull(k.Find("Koerper/" + teil), n + ": " + teil + " liegt nicht auf dem Körper");
                Assert.AreSame(sl.Koerper[i], k.Find("Koerper")); Assert.AreSame(sl.Bilder[i].transform, k.Find("Koerper/Bild"));
            }
        }
    }
}
