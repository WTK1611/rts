using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Landschaft.Tests
{
    /// <summary>
    /// Erdball vor 21 000 Jahren (Wiki: Erdball): stimmen Geografie, Eis, Meer, Klimazonen, Flüsse, Seen und Fundorte,
    /// wechseln die Jahreszeiten je Halbkugel, und hat die gebaute Szene Himmel, Mond, Sterne, Wetter und Kamera?
    /// </summary>
    [TestFixture, Category("Erdball")]
    public class ErdballTests
    {
        const string Dir = "Assets/Landschaft/Erde/";
        GameObject go; Erdball erde; Jahresverlauf jahr;

        [OneTimeSetUp]
        public void Laden()
        {
            go = new GameObject("Erdball_Test"); go.SetActive(false);
            jahr = go.AddComponent<Jahresverlauf>(); jahr.Laufen = false;
            erde = go.AddComponent<Erdball>();
            erde.Daten = AssetDatabase.LoadAssetAtPath<TextAsset>(Dir + "Erde_Eiszeit.bytes");
            erde.Fluesse = AssetDatabase.LoadAssetAtPath<TextAsset>(Dir + "Erde_Eiszeit_Fluesse.json");
            erde.Seen = AssetDatabase.LoadAssetAtPath<TextAsset>(Dir + "Erde_Eiszeit_Seen.json");
            erde.Namen = AssetDatabase.LoadAssetAtPath<TextAsset>(Dir + "Erde_Eiszeit_Namen.json");
            erde.Aufloesung = 32; erde.Jahr = jahr; erde.Farben = EditorTools.ErdballSzene.Palette();
            go.SetActive(true);
            Assert.IsTrue(erde.Geladen, "Erde_Eiszeit.bytes nicht gelesen");
        }

        [OneTimeTearDown] public void Weg() { if (go != null) Object.DestroyImmediate(go); }

        [Test]
        public void Geografie_HoehenUndMeeresspiegel()
        {
            Assert.Greater(erde.HoeheBei(27.99f, 86.93f), 5500f, "Himalaya (Mount Everest, Mittel einer 28-km-Zelle)");
            Assert.Less(erde.HoeheBei(11.35f, 142.2f), -8000f, "Marianengraben");
            Assert.Greater(erde.HoeheBei(-19.5f, -67.5f), 3500f, "Altiplano (Salar de Uyuni)");
            // trockenes Land, das heute Meer ist (Meer 120 m tiefer)
            Assert.IsTrue(erde.IstLand(54.5f, 3f), "Doggerland (Nordsee)");
            Assert.IsTrue(erde.IstLand(65.5f, -169f), "Beringia (Beringstraße)");
            Assert.IsTrue(erde.IstLand(2f, 107f), "Sundaland");
            Assert.IsTrue(erde.IstLand(-10f, 142f), "Sahul (Torres-Straße)");
            Assert.IsTrue(erde.IstLand(27f, 51f), "Persischer Golf");
            Assert.AreEqual(Erdball.MEER, erde.ZoneBei(35f, 18f), "Mittelmeer bleibt Meer");
            Assert.AreEqual(Erdball.MEER, erde.ZoneBei(0f, -150f), "Pazifik");
            Assert.AreEqual(Erdball.SEE, erde.ZoneBei(43f, 34f), "Schwarzes Meer als abgeschlossener See");
        }

        [Test]
        public void Eiszeit_EisschildeUndKlimazonen()
        {
            Assert.AreEqual(Erdball.EIS, erde.ZoneBei(60f, -85f), "Laurentidischer Eisschild über der Hudson Bay");
            Assert.AreEqual(Erdball.EIS, erde.ZoneBei(64f, 18f), "Fennoskandischer Eisschild");
            Assert.AreEqual(Erdball.EIS, erde.ZoneBei(56.5f, -4f), "Britisch-Irischer Eisschild über Schottland");
            Assert.AreEqual(Erdball.EIS, erde.ZoneBei(-80f, 0f), "Antarktis");
            Assert.AreEqual(Erdball.EIS, erde.ZoneBei(72f, -40f), "Grönland");
            Assert.AreNotEqual(Erdball.EIS, erde.ZoneBei(65f, 130f), "Ostsibirien blieb eisfrei (zu trocken)");
            Assert.AreNotEqual(Erdball.EIS, erde.ZoneBei(48f, 2f), "Paris eisfrei");
            Assert.Greater(erde.HoeheBei(60f, -85f), 2000f, "Eiskuppel über der Hudson Bay mehrere km dick");
            Assert.AreEqual(Erdball.WUESTE, erde.ZoneBei(23f, 10f), "Sahara");
            Assert.AreEqual(Erdball.REGEN, erde.ZoneBei(-3f, -62f), "Regenwald in Amazonien (Rückzugsgebiet)");
            var steppe = new[] { Erdball.STEPPE, Erdball.TUNDRA, Erdball.KIES };
            CollectionAssert.Contains(steppe, erde.ZoneBei(50f, 60f), "Mammutsteppe in Kasachstan");
            CollectionAssert.Contains(steppe, erde.ZoneBei(51f, 10f), "Steppe/Tundra in Mitteleuropa");
            Assert.AreEqual(2, erde.MeereisBei(85f, 0f), "Nordpolarmeer ganzjährig gefroren");
            Assert.AreEqual(1, erde.MeereisBei(50f, -30f), "Nordatlantik im Winter bis 50° N vereist");
            Assert.AreEqual(0, erde.MeereisBei(0f, -30f), "kein Meereis am Äquator");
        }

        [Test]
        public void FluesseSeenUndFundorte()
        {
            Assert.Greater(erde.AnzahlFluesse, 500, "Flüsse aus Natural Earth");
            Assert.Greater(erde.AnzahlSeen, 300, "Seen aus Natural Earth");
            var seen = erde.Seen.text;
            StringAssert.Contains("Bonneville", seen, "eiszeitlicher Lake Bonneville");
            StringAssert.DoesNotContain("\"Lake Victoria\"", seen, "Victoriasee war vor 21 000 Jahren trocken");
            var menschen = erde.Orte.Where(o => o.art == "Menschen").ToList();
            Assert.GreaterOrEqual(menschen.Count, 40, "Fundorte der Menschen");
            // Küstenfundorte (Grotte Cosquer, Haua Fteah) dürfen in einer Meereszelle liegen, wenn eine Nachbarzelle (0,25°) Land ist
            bool LandNah(float b, float l) { for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) if (erde.IstLand(b + i * 0.25f, l + j * 0.25f)) return true; return false; }
            foreach (var o in menschen) Assert.IsTrue(LandNah(o.breite, o.laenge), o.name + " liegt im Meer");
            foreach (var o in menschen) Assert.AreNotEqual(Erdball.EIS, erde.ZoneBei(o.breite, o.laenge), o.name + " liegt auf dem Eis");
        }

        [Test]
        public void Jungsteinzeit_ZweiteEbeneMitSteinmalen()
        {
            var spaet = erde.Orte.Where(o => o.art == "Jungsteinzeit").ToList();
            Assert.GreaterOrEqual(spaet.Count, 25, "Orte der jüngeren Steinzeit");
            foreach (var n in new[] { "Göbekli Tepe", "Çatalhöyük", "Jericho", "Carnac", "Stonehenge", "Skara Brae", "Karnak" })
                Assert.IsTrue(spaet.Any(o => o.name == n), n + " fehlt");
            Assert.IsTrue(spaet.All(o => o.alter < 12000), "jünger als die Eiszeit");
            erde.Jungsteinzeit = false; erde.ZeigeEbenen();
            Assert.IsTrue(spaet.All(o => !o.Schild.gameObject.activeSelf), "Ebene ist zu Beginn aus");
            erde.Jungsteinzeit = true; erde.ZeigeEbenen();
            Assert.IsTrue(spaet.All(o => o.Schild.gameObject.activeSelf), "Taste J zeigt die Ebene");
            Assert.IsTrue(erde.Orte.Where(o => o.art == "Menschen").All(o => !o.Schild.gameObject.activeSelf), "dafür sind die Eiszeit-Fundorte aus");
            StringAssert.Contains("vor 5.000 J.", spaet.First(o => o.name == "Stonehenge").Schild.GetComponent<TextMesh>().text);
            erde.Jungsteinzeit = false; erde.ZeigeEbenen();
        }

        [Test]
        public void Jahreszeiten_JeHalbkugel()
        {
            jahr.Setze(3); erde.Faerbe();      // Nordwinter = Südsommer
            Assert.AreEqual(1, erde.JahreszeitSued);
            int z = erde.ZoneBei(70f, 128f);
            CollectionAssert.Contains(new[] { Erdball.TUNDRA, Erdball.STEPPE, Erdball.KIES }, z, "Lena-Mündung: Tundra oder Steppe");
            Assert.AreEqual(erde.Farben[z * 12 + 3 * 3 + 1], erde.FarbeBei(70f, 128f), "Sibirien im Winterkleid");
            Assert.AreEqual(erde.Farben[Erdball.WUESTE * 12 + 1 * 3 + 1], erde.FarbeBei(23f, 10f), "Sahara ohne Schnee");
            Assert.IsTrue(erde.MeereisNordSichtbar, "Meereis Nord im Winter");
            Assert.IsFalse(erde.MeereisSuedSichtbar, "kein Wintereis im Südsommer");
            jahr.Setze(1); erde.Faerbe();
            Assert.AreEqual(erde.Farben[z * 12 + 1 * 3 + 1], erde.FarbeBei(70f, 128f), "Sibirien im Sommer");
            Assert.IsFalse(erde.MeereisNordSichtbar); Assert.IsTrue(erde.MeereisSuedSichtbar, "Meereis Süd im Südwinter");
            foreach (var c in erde.Farben) Assert.AreNotEqual(Color.magenta, c, "Farbe aus einer Bodenplatte fehlt");
        }

        [Test]
        public void Himmel_SonneFolgtDerAchsneigung()
        {
            var h = new GameObject("Himmel_Test").AddComponent<ErdballHimmel>();
            try
            {
                h.Jahr = jahr;
                jahr.Setze(0); Assert.AreEqual(0f, h.Deklination, 0.5f, "Frühlingsanfang: Sonne über dem Äquator");
                jahr.Setze(1); Assert.AreEqual(ErdballHimmel.Achsneigung, h.Deklination, 0.5f, "Sommeranfang: Sonne über dem nördlichen Wendekreis");
                jahr.Setze(3); Assert.AreEqual(-ErdballHimmel.Achsneigung, h.Deklination, 0.5f, "Winteranfang: Sonne über dem südlichen Wendekreis");
            }
            finally { Object.DestroyImmediate(h.gameObject); }
        }

        [Test, Category("Szene")]
        public void Szene_HatHimmelWetterUndKamera()
        {
            if (Application.isPlaying) Assert.Ignore("spielt");
            EditorTools.ErdballSzene.Build(64f, 48);
            EditorSceneManager.OpenScene(EditorTools.ErdballSzene.ScenePath, OpenSceneMode.Single);
            var e = Object.FindFirstObjectByType<Erdball>(); Assert.IsNotNull(e, "Erdball");
            Assert.IsTrue(e.Geladen); Assert.IsNotNull(e.Boden); Assert.IsNotNull(e.Meer); Assert.IsNotNull(e.Lufthuelle); Assert.IsNotNull(e.Stein, "Steinmal-Material");
            var h = Object.FindFirstObjectByType<ErdballHimmel>(); Assert.IsNotNull(h, "Himmel");
            Assert.IsNotNull(h.Sonne); Assert.AreEqual(LightType.Directional, h.Sonne.type);
            Assert.IsNotNull(h.Mond); Assert.IsNotNull(h.Sterne); Assert.IsNotNull(h.SonnenScheibe);
            var w = Object.FindFirstObjectByType<ErdballWetter>(); Assert.IsNotNull(w, "Wetter");
            Assert.AreEqual(e.transform, w.transform.parent, "Wolken drehen mit der Erde");
            Assert.GreaterOrEqual(w.Formen.Length, 3); Assert.IsNotNull(w.Regen); Assert.IsNotNull(w.Schnee); Assert.IsNotNull(w.Blitz);
            var k = Object.FindFirstObjectByType<ErdballKamera>(); Assert.IsNotNull(k, "Kamera");
            Assert.AreEqual("MainCamera", k.tag);
            Assert.Greater(k.GetComponent<Camera>().farClipPlane, 2000f, "Sterne in Sichtweite");
            Assert.IsNotNull(Object.FindFirstObjectByType<Jahresverlauf>(), "Jahresverlauf als Uhr");
            // die Erde dreht sich: nach einem halben Tag zeigt die andere Seite zur Sonne
            h.Tageszeit = 0.5f; h.Stelle(); var a = e.transform.rotation * Vector3.right;
            Assert.Greater(Vector3.Dot(a, h.SonnenRichtung), 0.9f, "Greenwich mittags zur Sonne");
            h.Tageszeit = 0f; h.Stelle(); a = e.transform.rotation * Vector3.right;
            Assert.Less(Vector3.Dot(a, h.SonnenRichtung), -0.9f, "Greenwich um Mitternacht abgewandt");
        }
    }
}
