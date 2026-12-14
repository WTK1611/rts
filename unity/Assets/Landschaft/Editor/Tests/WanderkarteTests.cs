using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Landschaft.Tests
{
    /// <summary>
    /// Wanderkarte Frankreich vor 21 000 Jahren (Wiki: Wanderkarte): Maßstab (1 Feld = 500 m, 50 Bildschirmseiten Nord–Süd, Kacheln mit Detailstufen),
    /// Geografie (Gebirge, Meer 120 m tiefer, trockener Ärmelkanal, Gletscher), Flüsse, Fundorte, Wegsuche des Stammes und die Szene.
    /// </summary>
    [TestFixture, Category("Wanderkarte")]
    public class WanderkarteTests
    {
        const string Dir = "Assets/Landschaft/Erde/";
        GameObject go; Wanderkarte karte;

        [OneTimeSetUp]
        public void Laden()
        {
            go = new GameObject("Wanderkarte_Test"); go.SetActive(false);
            karte = go.AddComponent<Wanderkarte>();
            karte.Daten = AssetDatabase.LoadAssetAtPath<TextAsset>(Dir + "Wanderkarte_Frankreich.bytes");
            karte.Info = AssetDatabase.LoadAssetAtPath<TextAsset>(Dir + "Wanderkarte_Frankreich.json");
            karte.Lade();
            Assert.IsTrue(karte.Geladen, "Wanderkarte_Frankreich.bytes nicht gelesen");
        }

        [OneTimeTearDown] public void Weg() { if (go != null) Object.DestroyImmediate(go); }

        float HoeheM(float lon, float lat) { var p = karte.Punkt(lon, lat); return karte.HoeheM(p.x, p.z); }
        int Zone(float lon, float lat) { var p = karte.Punkt(lon, lat); return karte.ZoneBei(p.x, p.z); }

        [Test]
        public void Massstab_EinFeldFuenfhundertMeter()
        {
            Assert.AreEqual(0.5f, karte.Km, 1e-4f);
            Assert.AreEqual(3200, karte.Breite); Assert.AreEqual(3500, karte.Tiefe);
            Assert.AreEqual(Wanderkarte.MEERZ, Zone(-12f, 50f), "Westrand hinter der Schelfkante im Atlantik");
            // seit 14.12.2026 mit der Keltischen Ebene, Cornwall, Südengland, Doggerland und Jütland; im Norden bis 58° N die Eisschilde
            Assert.AreNotEqual(Wanderkarte.MEERZ, Zone(-6.6f, 49.6f), "Keltische Ebene trocken");
            Assert.AreNotEqual(Wanderkarte.MEERZ, Zone(3.0f, 54.9f), "Doggerland trocken");
            Assert.AreNotEqual(Wanderkarte.MEERZ, Zone(9.0f, 56.5f), "Jütland Land"); Assert.AreNotEqual(Wanderkarte.EIS, Zone(9.0f, 56.5f), "Jütland eisfrei");
            Assert.AreEqual(Wanderkarte.EIS, Zone(-3.2f, 55.95f), "Schottland unter dem Eisschild");
            Assert.AreEqual(Wanderkarte.EIS, Zone(-4.0f, 53.0f), "Wales unter dem Eisschild");
            Assert.AreNotEqual(Wanderkarte.EIS, Zone(-0.13f, 51.5f), "London eisfrei");
            // Paris – Lyon: 392 km Luftlinie
            float km = karte.AbstandKm(karte.Punkt(2.35f, 48.86f), karte.Punkt(4.84f, 45.76f));
            Assert.AreEqual(392f, km, 392f * 0.03f, "Paris–Lyon");
            // Dünkirchen – Pyrenäen (Col du Perthus): rund 945 km
            km = karte.AbstandKm(karte.Punkt(2.37f, 51.03f), karte.Punkt(2.86f, 42.46f));
            Assert.AreEqual(945f, km, 15f, "Dünkirchen–Pyrenäen");
        }

        [Test]
        public void Geografie_GebirgeMeerUndEis()
        {
            Assert.Greater(HoeheM(6.865f, 45.833f), 4000f, "Mont Blanc (Eisoberfläche)");
            Assert.AreEqual(Wanderkarte.EIS, Zone(6.865f, 45.833f), "Mont Blanc unter Eis");
            Assert.AreEqual(Wanderkarte.EIS, Zone(7.2f, 46.2f), "Wallis unter dem Rhônegletscher");
            Assert.Greater(HoeheM(0.03f, 42.68f), 2400f, "Pyrenäen");
            Assert.Greater(HoeheM(2.81f, 45.11f), 1300f, "Cantal im Zentralmassiv");
            Assert.Less(HoeheM(2.35f, 48.86f), 150f, "Paris im Becken"); Assert.AreNotEqual(Wanderkarte.EIS, Zone(2.35f, 48.86f));
            Assert.AreEqual(Wanderkarte.MEERZ, Zone(-4f, 45.5f), "Golf von Biskaya");
            Assert.AreEqual(Wanderkarte.MEERZ, Zone(5f, 42.4f), "Mittelmeer");
            Assert.AreNotEqual(Wanderkarte.MEERZ, Zone(0f, 50.2f), "Ärmelkanal trocken (Meer 120 m tiefer)");
            Assert.AreNotEqual(Wanderkarte.MEERZ, Zone(1.5f, 51.0f), "Straße von Dover trocken");
            Assert.AreNotEqual(Wanderkarte.EIS, Zone(4.84f, 45.6f), "Lyon knapp vor dem Gletscher");
            Assert.AreNotEqual(Wanderkarte.EIS, Zone(-0.58f, 44.84f), "Bordeaux eisfrei");
            int eis = 0, meer = 0, land = 0;
            for (int i = 0; i < karte.Tiefe; i += 10) for (int j = 0; j < karte.Breite; j += 10)
                { int z = karte.ZoneFeld(j, i); if (z == Wanderkarte.EIS) eis++; else if (z == Wanderkarte.MEERZ) meer++; else land++; }
            float n = eis + meer + land;
            Assert.That(eis / n, Is.InRange(0.06f, 0.35f), "Anteil Gletscher (seit der Karte bis 58° N liegt das obere Drittel unter den Eisschilden)"); Assert.That(meer / n, Is.InRange(0.06f, 0.3f), "Anteil Meer (der Westrand liegt seit dem 14.12.2026 im Atlantik hinter der Schelfkante)");
        }

        [Test]
        public void Fluesse_UndNamen()
        {
            Assert.GreaterOrEqual(karte.AnzahlFluesse, 100, "Flussläufe");
            var namen = karte.Orte.Where(o => o.art == "Fluss").Select(o => o.name).ToList();
            foreach (var f in new[] { "Seine", "Loire", "Rhône", "Garonne", "Dordogne" }) Assert.Contains(f, namen, f + " fehlt");
            foreach (var g in new[] { "Alpen", "Pyrenäen", "Zentralmassiv", "Ärmelkanal (trocken)" })
                Assert.IsTrue(karte.Orte.Any(o => o.name == g), g + " fehlt");
        }

        [Test]
        public void Fundorte_AufLandUndVorDemEis()
        {
            var fund = karte.Orte.Where(o => o.art == "Menschen").ToList();
            Assert.GreaterOrEqual(fund.Count, 20, "Fundorte der Eiszeit");
            foreach (var n in new[] { "Lascaux", "Chauvet-Höhle", "Grotte Cosquer", "Pincevent", "Altamira" }) Assert.IsTrue(fund.Any(o => o.name == n), n + " fehlt");
            foreach (var o in fund)
            {
                Assert.AreNotEqual(Wanderkarte.MEERZ, karte.ZoneBei(o.x, o.z), o.name + " im Meer");
                // jüngere Fundorte (nach 18 000 Jahren) durften dort liegen, wo das Eis schon geschmolzen war
                // ein Fundort am Gletscherrand (Gargas bei Montréjeau) darf im Eis liegen, wenn höchstens 5 km weiter eisfreies Land beginnt:
                // die Eisränder sind von Hand gesetzt und auf 2,5 km gerechnet, das Raster verschiebt sie um ein grobes Feld
                bool eisfrei = false; int r = Mathf.RoundToInt(5f / karte.Km);
                for (int a = -r; a <= r; a++) for (int b = -r; b <= r; b++) eisfrei |= karte.ZoneBei(o.x + a, o.z + b) != Wanderkarte.EIS;
                if (o.alter >= 18000) Assert.IsTrue(eisfrei, o.name + " unter dem Eis");
            }
            Assert.IsTrue(karte.Orte.Any(o => o.art == "Jungsteinzeit" && o.name == "Carnac"), "Carnac in der Ebene J");
            Assert.IsTrue(karte.Begehbar((int)karte.Start.x, (int)karte.Start.z), "Start im Vézère-Tal");
        }

        [Test]
        public void ErdballFlicken_GrobeFassungDerselbenKarte()
        {
            var fgo = new GameObject("Flicken_Vergleich"); fgo.SetActive(false);
            try
            {
                var grob = fgo.AddComponent<Wanderkarte>();
                grob.Daten = AssetDatabase.LoadAssetAtPath<TextAsset>(Dir + "Erdball_Flicken_Frankreich.bytes");
                grob.Info = AssetDatabase.LoadAssetAtPath<TextAsset>(Dir + "Erdball_Flicken_Frankreich.json");
                grob.Lade(true);
                Assert.AreEqual(2.5f, grob.Km, 1e-4f); Assert.AreEqual(640, grob.Breite); Assert.AreEqual(700, grob.Tiefe);
                Assert.AreEqual(karte.Lon0, grob.Lon0, 1e-4f); Assert.AreEqual(karte.Lat0, grob.Lat0, 1e-4f);
                // gleiche Orte, gleiche Gegend: 5 feine Felder je grobes, Zonen stimmen meist überein
                var pf = karte.Punkt(1.01f, 44.94f); var pg = grob.Punkt(1.01f, 44.94f);
                Assert.AreEqual(pg.x * 5f, pf.x, 0.05f); Assert.AreEqual(pg.z * 5f, pf.z, 0.05f);
                int gleich = 0, n = 0;
                for (int i = 0; i < grob.Tiefe; i += 7) for (int j = 0; j < grob.Breite; j += 7) { n++; if (grob.ZoneFeld(j, i) == karte.ZoneFeld(j * 5 + 2, i * 5 + 2)) gleich++; }
                Assert.Greater(gleich / (float)n, 0.85f, "Zonen grob und fein");
                Assert.AreEqual(karte.AnzahlFluesse, grob.AnzahlFluesse, "dieselben Flüsse");
            }
            finally { Object.DestroyImmediate(fgo); }
        }

        [Test]
        public void Stamm_FindetWegeUmMeerUndEis()
        {
            var sg = new GameObject("Stamm_Test"); var st = sg.AddComponent<Wanderstamm>(); st.Karte = karte;
            try
            {
                var a = karte.Punkt(1.01f, 44.94f); var b = karte.Punkt(2.87f, 48.4f);   // Vézère → Pincevent
                var w = st.SucheWeg(new Vector2Int((int)a.x, (int)a.z), new Vector2Int((int)b.x, (int)b.z));
                Assert.IsNotNull(w, "Weg Vézère–Pincevent");
                foreach (var f in w) Assert.IsTrue(karte.Begehbar(f.x, f.y), "Weg über Meer oder Eis");
                float luft = karte.AbstandKm(a, b) / karte.Km / st.Raster;   // gesucht wird auf Blöcken zu 2,5 km
                Assert.AreEqual(5, st.Raster, "Blöcke zu 5 × 5 Feldern");
                Assert.That(w.Count, Is.InRange(luft * 0.7f, luft * 1.6f), "Weg nicht viel länger als die Luftlinie");
                Assert.AreEqual(new Vector2Int((int)a.x, (int)a.z), w[0]); Assert.AreEqual(new Vector2Int((int)b.x, (int)b.z), w[w.Count - 1]);
                // auf den Mont Blanc kommt niemand: das nächste begehbare Feld liegt vor dem Eis
                var mb = karte.Punkt(6.865f, 45.833f);
                Assert.IsFalse(karte.Begehbar((int)mb.x, (int)mb.z));
                // wandern: ein Tag in der Steppe bringt 25 km
                sg.transform.position = a; st.TagDauer = 2.5f;
                Assert.IsTrue(st.Ziel(b));
                for (int i = 0; i < 101; i++) st.Schritt(0.025f);
                Assert.AreEqual(2, st.Tag, "nach 2,5 s ist ein Tag vergangen");
                Assert.That(st.GewandertKm, Is.InRange(15f, 26f), "Tagesstrecke");
            }
            finally { Object.DestroyImmediate(sg); }
        }

        [Test]
        public void Szene_FuenfzigBildschirmseitenVonNordNachSued()
        {
            if (Application.isPlaying) Assert.Ignore("spielt");
            EditorTools.WanderkarteSzene.Build();
            EditorSceneManager.OpenScene(EditorTools.WanderkarteSzene.ScenePath, OpenSceneMode.Single);
            var k = Object.FindFirstObjectByType<Wanderkarte>(); Assert.IsNotNull(k, "Wanderkarte");
            Assert.IsTrue(k.Geladen); Assert.IsNotNull(k.Boden); Assert.IsNotNull(k.Meer); Assert.IsNotNull(k.Fluss);
            Assert.Greater(k.AnzahlBaeume, 1000, "Bäume in Wald und Kiefern-Birken-Gebieten");
            foreach (var m in k.Nadelbaum.Concat(k.Laubbaum))
                foreach (var mf in m.GetComponentsInChildren<MeshFilter>()) Assert.IsTrue(mf.sharedMesh.isReadable, m.name + ": im Spiel nur lesbare Meshes zusammenfassbar");
            Assert.IsNotNull(Object.FindFirstObjectByType<Jahresverlauf>(), "Jahresverlauf");
            var st = Object.FindFirstObjectByType<Wanderstamm>(); Assert.IsNotNull(st, "Stamm");
            Assert.GreaterOrEqual(st.transform.Cast<Transform>().Count(t => t.name.StartsWith("Figur")), 5, "Figuren des Stammes");
            var kam = Object.FindFirstObjectByType<Spielkamera>(); Assert.IsNotNull(kam, "Spielkamera");
            var cam = kam.GetComponent<Camera>(); Assert.AreEqual("MainCamera", cam.tag);
            float seite = Wanderstamm.Seitentiefe(kam.Abstand, kam.Neigung, cam.fieldOfView);
            float strecke = k.AbstandKm(k.Punkt(2.37f, 51.03f), k.Punkt(2.86f, 42.46f)) / k.Km;
            Assert.AreEqual(50f, strecke / seite, 1.5f, "Dünkirchen bis Pyrenäen in 50 Bildschirmseiten");
            Assert.AreEqual(1300f, kam.MaxAbstand, 1f, "weit heraus: ganz Frankreich");
            // Kacheln mit Detailstufen: am Stamm jedes Feld, weit weg grob; Bäume nur nah
            cam.transform.rotation = Quaternion.Euler(kam.Neigung, 0, 0); cam.transform.position = st.transform.position - cam.transform.forward * kam.Abstand;
            k.Verfeinere(cam, true);
            Assert.AreEqual(25 * 28, k.AnzahlKacheln, "Kacheln zu 128 × 128 Feldern");
            Assert.AreEqual(0, k.StufeBei(st.transform.position.x, st.transform.position.z), "am Stamm jedes Feld");
            Assert.GreaterOrEqual(k.StufeBei(3100f, 3400f), 3, "Nordostecke grob (8 × 8 Felder und mehr je Viereck)");
            Assert.Greater(k.BaeumeGebaut, 50, "Bäume nahe dem Stamm"); Assert.Less(k.BaeumeGebaut, k.AnzahlBaeume / 4, "nicht alle Bäume gebaut");
            cam.transform.position = new Vector3(k.Breite / 2f, 0, k.Tiefe / 2f) - cam.transform.forward * kam.MaxAbstand;
            k.Verfeinere(cam, true);
            Assert.GreaterOrEqual(k.FeinsteStufe, 1, "von ganz weit oben nirgends jedes Feld");
            // die Rechnung stimmt mit der Kamera: Strahlen durch oberen und unteren Bildrand treffen den Boden so weit auseinander
            cam.transform.rotation = Quaternion.Euler(kam.Neigung, 0, 0); cam.transform.position = new Vector3(200, 0, 200) - cam.transform.forward * kam.Abstand;
            var boden = new Plane(Vector3.up, Vector3.zero); cam.aspect = 16f / 9f;
            var oben = cam.ViewportPointToRay(new Vector3(0.5f, 1f)); var unten = cam.ViewportPointToRay(new Vector3(0.5f, 0f));
            boden.Raycast(oben, out float to); boden.Raycast(unten, out float tu);
            Assert.AreEqual(seite, oben.GetPoint(to).z - unten.GetPoint(tu).z, 0.5f, "Seitentiefe gegen Kamerastrahlen");
        }
    }
}
