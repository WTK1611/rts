using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Landschaft.Tests
{
    /// <summary>
    /// Flicken auf dem Erdball (Wiki: Erdball): liegt die Wanderkarte Frankreich (2,5 km je Feld) richtig auf der Kugel,
    /// fallen die groben Vierecke darunter weg, schließt der Rand an, und stehen Küste, Flüsse und Fundorte am rechten Platz?
    /// </summary>
    [TestFixture, Category("Erdball")]
    public class ErdballFlickenTests
    {
        const string Dir = "Assets/Landschaft/Erde/";
        GameObject go; Erdball erde; Wanderkarte karte; GameObject kgo;

        [OneTimeSetUp]
        public void Laden()
        {
            go = new GameObject("Erdball_Flicken_Test"); go.SetActive(false);
            var jahr = go.AddComponent<Jahresverlauf>(); jahr.Laufen = false;
            erde = go.AddComponent<Erdball>();
            erde.Daten = AssetDatabase.LoadAssetAtPath<TextAsset>(Dir + "Erde_Eiszeit.bytes");
            erde.Fluesse = AssetDatabase.LoadAssetAtPath<TextAsset>(Dir + "Erde_Eiszeit_Fluesse.json");
            erde.Seen = AssetDatabase.LoadAssetAtPath<TextAsset>(Dir + "Erde_Eiszeit_Seen.json");
            erde.Namen = AssetDatabase.LoadAssetAtPath<TextAsset>(Dir + "Erde_Eiszeit_Namen.json");
            erde.FlickenDaten = AssetDatabase.LoadAssetAtPath<TextAsset>(Dir + "Erdball_Flicken_Frankreich.bytes");
            erde.FlickenInfo = AssetDatabase.LoadAssetAtPath<TextAsset>(Dir + "Erdball_Flicken_Frankreich.json");
            erde.Aufloesung = 64; erde.Jahr = jahr; erde.Farben = EditorTools.ErdballSzene.Palette();
            go.SetActive(true);
            // zum Vergleich die Wanderkarte selbst (nur Daten, nicht gebaut)
            kgo = new GameObject("Wanderkarte_Vergleich"); kgo.SetActive(false);
            karte = kgo.AddComponent<Wanderkarte>();
            karte.Daten = erde.FlickenDaten; karte.Info = erde.FlickenInfo; karte.Lade(true);
        }

        [Test]
        public void Pflanzen_NachZone()
        {
            // Sinnbilder je Feld: Steppe voller Gräser, Bäume nur in Kiefern-Birken-Gebieten und Wäldern, nichts auf Meer und Eis
            Assert.Greater(erde.PflanzenAnzahl, 50000, "Frankreich voller Pflanzen");
            int baeume = erde.PflanzenDerArt(Erdball.KIEFER) + erde.PflanzenDerArt(Erdball.BIRKE);
            Assert.Greater(baeume, 3000, "Bäume in Aquitanien und am Mittelmeer");
            Assert.Greater(erde.PflanzenDerArt(Erdball.STEPPENGRAS), baeume, "Mammutsteppe: mehr Gras als Bäume");
            Assert.Greater(erde.PflanzenDerArt(Erdball.BUSCH), 10000, "Zwergsträucher der Tundra");
            Assert.Less(erde.PflanzenEcken, 4000000, "schlichte Formen: nicht zu viele Ecken");
            Assert.IsNotNull(go.transform.Find("Gebaut/Flicken_Pflanzen"));
            Assert.IsNull(Erdball.PflanzenDichte(Erdball.MEER)); Assert.IsNull(Erdball.PflanzenDichte(Erdball.EIS)); Assert.IsNull(Erdball.PflanzenDichte(Erdball.SEE));
            Assert.Greater(Erdball.PflanzenDichte(Erdball.WALD)[Erdball.BIRKE], Erdball.PflanzenDichte(Erdball.TUNDRA)[Erdball.BIRKE]);
            Assert.AreEqual(0f, Erdball.PflanzenDichte(Erdball.STEPPE)[Erdball.KIEFER], "keine Kiefern in der Mammutsteppe");
            // aus der Ferne ausgeblendet, aus der Nähe zu sehen, Taste V schaltet ab
            var zeige = typeof(Erdball).GetMethod("ZeigePflanzen", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            zeige.Invoke(erde, new object[] { erde.Radius * 3f }); Assert.IsFalse(erde.PflanzenSichtbar, "von weit weg keine Pflanzen");
            zeige.Invoke(erde, new object[] { erde.Radius * 1.05f }); Assert.IsTrue(erde.PflanzenSichtbar, "aus der Nähe Pflanzen");
            erde.Pflanzen = false; zeige.Invoke(erde, new object[] { erde.Radius * 1.05f }); Assert.IsFalse(erde.PflanzenSichtbar, "Taste V");
            erde.Pflanzen = true;
        }

        [OneTimeTearDown] public void Weg() { if (go != null) Object.DestroyImmediate(go); if (kgo != null) Object.DestroyImmediate(kgo); }

        [Test]
        public void Flicken_LiegtAufFrankreich()
        {
            Assert.IsTrue(erde.HatFlicken, "Wanderkarte als Flicken gelesen");
            Assert.AreEqual(karte.Breite * karte.Tiefe, erde.FlickenVierecke, "ein Viereck je Feld der Wanderkarte");
            Assert.AreEqual(karte.Breite, erde.FlickenBreite); Assert.AreEqual(karte.Tiefe, erde.FlickenTiefe);
            Assert.IsTrue(erde.ImFlicken(49.6f, -6.6f), "Keltische Ebene im Flicken"); Assert.IsTrue(erde.ImFlicken(54.9f, 3.0f), "Doggerland im Flicken"); Assert.IsTrue(erde.ImFlicken(57.5f, 2f), "Nordsee bis 58° N im Flicken");
            Assert.IsTrue(erde.ImFlicken(44.94f, 1.01f), "Vézère-Tal im Flicken");
            Assert.IsTrue(erde.ImFlicken(51.0f, 2.4f), "Dünkirchen im Flicken");
            Assert.IsFalse(erde.ImFlicken(52.5f, 13.4f), "Berlin nicht im Flicken");
            Assert.IsFalse(erde.ImFlicken(41.9f, 12.5f), "Rom nicht im Flicken");
            // gleiche Projektion wie die Wanderkarte: hin und zurück
            erde.FlickenGrad(188.8f, 121.22f, out float b, out float l);
            Assert.IsTrue(erde.FlickenFeld(b, l, out float x, out float z));
            Assert.AreEqual(188.8f, x, 0.01f); Assert.AreEqual(121.22f, z, 0.01f);
            var p = karte.LaengeBreite(188.8f, 121.22f);
            Assert.AreEqual(p.x, l, 1e-3f, "Länge wie Wanderkarte"); Assert.AreEqual(p.y, b, 1e-3f, "Breite wie Wanderkarte");
            Assert.AreEqual(karte.HoeheM(188.8f, 121.22f), erde.FlickenHoehe(188.8f, 121.22f), 0.01f, "Höhe wie Wanderkarte");
            Assert.IsNotNull(go.transform.Find("Gebaut/Flicken"), "Flicken gebaut");
        }

        [Test]
        public void GrobeKugel_SpartDenFlickenAus()
        {
            Assert.Greater(erde.GrobAusgespart, 20, "grobe Vierecke unter dem Flicken weggelassen");
            // keine grobe Ecke liegt mehr mitten im Flicken (alle Teile der Oberfläche durchsuchen)
            var mitte = erde.Punkt(46.5f, 2.5f).normalized;
            foreach (var mf in go.transform.Find("Gebaut/Oberflaeche").GetComponentsInChildren<MeshFilter>())
                foreach (var v in mf.sharedMesh.vertices)
                    Assert.Less(Vector3.Dot(v.normalized, mitte), 0.99995f, "grobe Kugel mitten im Flicken");
        }

        [Test]
        public void Rand_SchliesstAnDieKugelAn()
        {
            // am Rand (Gewicht 0) folgt der Flicken der groben Kugel, keine Stufe
            float abw = 0f;
            for (int j = 0; j <= erde.FlickenBreite; j += 20)
                foreach (int i in new[] { 0, erde.FlickenTiefe })
                {
                    erde.FlickenGrad(j, i, out float b, out float l);
                    if (!erde.IstLand(b, l) || erde.FlickenZone(j, i) == Erdball.MEER) continue;
                    float grob = Mathf.Max(erde.Abstand(erde.HoeheBei(b, l)), erde.Radius + 0.04f);
                    abw = Mathf.Max(abw, Mathf.Abs(erde.Punkt(b, l).magnitude - grob));
                }
            Assert.Less(abw, 0.05f, "Rand des Flickens springt gegen die Kugel");
            Assert.AreEqual(0f, erde.FlickenGewicht(0f, 200f)); Assert.AreEqual(1f, erde.FlickenGewicht(erde.FlickenBreite / 2f, erde.FlickenTiefe / 2f));
        }

        [Test]
        public void Kueste_UndGebirge_StimmenMitDerWanderkarte()
        {
            // Golf von Biskaya: Meer unter dem Spiegel; Zentralmassiv und Alpen: Land darüber, die Alpen höher
            Assert.Less(erde.Punkt(45.5f, -3.5f).magnitude, erde.Radius, "Biskaya ist Meer");
            Assert.Greater(erde.Punkt(45.0f, 1.0f).magnitude, erde.Radius, "Périgord ist Land");
            Assert.Greater(erde.Punkt(45.8f, 6.9f).magnitude, erde.Punkt(45.0f, 1.0f).magnitude + 0.2f, "Mont-Blanc-Gebiet höher als das Périgord");
            // trockener Ärmelkanal: auf der Wanderkarte Land, im Flicken über dem Meer
            erde.FlickenFeld(50.3f, 0.0f, out float x, out float z);
            Assert.AreNotEqual(Wanderkarte.MEERZ, karte.ZoneBei(x, z), "Ärmelkanal trocken");
            Assert.Greater(erde.Punkt(50.3f, 0.0f).magnitude, erde.Radius, "Ärmelkanal im Flicken trocken");
        }

        [Test]
        public void FluesseUndFundorte_ImFlicken()
        {
            Assert.Greater(erde.FlickenFluesse, 150, "Flüsse der Wanderkarte");
            Assert.IsNotNull(go.transform.Find("Gebaut/Flicken_Fluesse"));
            var fein = erde.Orte.Where(o => o.Fein && o.art == "Menschen" && !o.name.StartsWith("Stamm: ")).ToList();
            Assert.IsTrue(erde.Orte.Any(o => o.Fein && o.name == "Bretagne"), "Name Bretagne im Flicken");
            Assert.IsTrue(erde.Orte.Any(o => o.Fein && o.name.StartsWith("Stamm: 25 Menschen")), "Stamm zum Größenvergleich");
            Assert.IsTrue(erde.ImFlicken(erde.StammLager.x, erde.StammLager.y));
            Assert.AreEqual(Zoomkette.StammOrt.x, erde.StammLager.x, 0.01f, "derselbe Stamm wie auf der Wanderkarte (Vézère-Tal)"); Assert.AreEqual(Zoomkette.StammOrt.y, erde.StammLager.y, 0.01f);
            Assert.IsTrue(erde.ImFlicken(48.39f, -4.49f), "Brest im Flicken"); Assert.Greater(erde.Punkt(48.39f, -4.49f).magnitude, erde.Radius, "Bretagne ist Land");
            Assert.AreEqual(karte.Orte.Count(o => o.art == "Menschen"), fein.Count, "jeder Fundort der Wanderkarte");
            Assert.IsTrue(fein.Any(o => o.name == "Bonn-Oberkassel") && fein.Any(o => o.name == "Lascaux"));
            foreach (var o in fein)
            {
                Assert.IsTrue(erde.ImFlicken(o.breite, o.laenge), o.name + " außerhalb");
                Assert.Greater(o.Schild.localPosition.magnitude, erde.Radius, o.name + " unter Wasser");
            }
            Assert.IsTrue(erde.Orte.Any(o => o.ImFlicken && o.art == "Menschen"), "grobe Sammelorte im Flicken erkannt");
            // Taste M springt nur die groben Fundorte an
            var kam = new GameObject("Kamera_Test").AddComponent<ErdballKamera>(); kam.Erde = erde;
            try
            {
                for (int n = 0; n < 60; n++) { kam.NaechsterFundort(); StringAssert.DoesNotContain("Bonn-Oberkassel", kam.Fundort ?? ""); }
                kam.Breite = 45f; kam.Laenge = 1f; Assert.Less(kam.NaechsterAbstand, kam.MinAbstand, "über dem Flicken näher heran");
                kam.Breite = 0f; kam.Laenge = 100f; Assert.AreEqual(kam.MinAbstand, kam.NaechsterAbstand, "sonst nicht");
                // nah über Frankreich bleibt die Kamera über dem Flicken, von weit weg darf sie überall hin
                kam.MinAbstand = 70f; kam.Abstand = 67f; kam.Breite = 46.5f; kam.Laenge = 2.5f; kam.BleibUeberFlicken();
                kam.Laenge = 40f; kam.BleibUeberFlicken();
                Assert.IsTrue(erde.ImFlicken(kam.Breite, kam.Laenge), "nah: Kamera verlässt Frankreich nicht");
                Assert.AreEqual(2.5f, kam.Laenge, 1e-4f);
                kam.Abstand = 150f; kam.Laenge = 40f; kam.BleibUeberFlicken();
                Assert.AreEqual(40f, kam.Laenge, 1e-4f, "weit weg: frei drehen");
            }
            finally { Object.DestroyImmediate(kam.gameObject); }
        }
    
        [Test]
        public void Zoomkette_ErdballUndWanderkarte()
        {
            // Erdball: ganz nah über dem Stamm geht es weiter hinein auf die Wanderkarte, über der Sahara nicht
            var kam = new GameObject("Zoom_Kamera").AddComponent<ErdballKamera>(); kam.Erde = erde;
            try
            {
                var s = Zoomkette.StammOrt;
                kam.Setze(s.x, s.y, kam.NaechsterAbstandBei(s.x, s.y), 0f);
                Assert.IsTrue(kam.AmFlickenRand, "nah über dem Stamm: weiter zur Wanderkarte");
                kam.Setze(s.x, s.y, kam.MinAbstand * 1.5f, kam.MinAbstand * 1.5f);
                Assert.IsFalse(kam.AmFlickenRand, "noch weit oben");
                kam.Setze(25f, 10f, kam.NaechsterAbstandBei(25f, 10f), 0f);
                Assert.IsFalse(kam.AmFlickenRand, "außerhalb Frankreichs keine Wanderkarte");
            }
            finally { Object.DestroyImmediate(kam.gameObject); }
            // dieselbe Stelle auf der Wanderkarte: der Stamm steht am Startpunkt, hin und zurück ändert nichts
            var p = karte.Punkt(Zoomkette.StammOrt.y, Zoomkette.StammOrt.x);
            Assert.Less(Vector2.Distance(new Vector2(p.x, p.z), new Vector2(karte.Start.x, karte.Start.z)), 2f, "Stamm am Start der Wanderkarte");
            var lb = karte.LaengeBreite(p.x, p.z);
            Assert.AreEqual(Zoomkette.StammOrt.y, lb.x, 0.01f); Assert.AreEqual(Zoomkette.StammOrt.x, lb.y, 0.01f);
        }
}
}
