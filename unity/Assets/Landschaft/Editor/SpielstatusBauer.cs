using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using Landschaft;
using UnityEngine.UI;

namespace Landschaft.EditorTools
{
    /// <summary>
    /// Baut die Statusleiste am oberen Bildschirmrand (uGUI): eine Zeile mit vier Gruppen, Stamm, Lebensmittel,
    /// Rohstoffe, Hergestellt, je Posten ein Symbol aus dem Modell, darunter die Zahl und die Bilanz der letzten
    /// Minute. Dazu ein Hinweisfeld, das beim Überfahren mit der Maus Erklärung, Quelle und Rezept zeigt.
    /// Die Symbole rendert SymbolBilder.
    /// </summary>
    public static class SpielstatusBauer
    {
        public struct Posten
        {
            public string Schluessel, Titel, Gruppe, Modell, Hinweis; public int Anfang; public Spielstatus.Warnung Warnen;
            public Posten(string s, string t, string g, string m, int a, string h, Spielstatus.Warnung w = Spielstatus.Warnung.Keine)
            { Schluessel = s; Titel = t; Gruppe = g; Modell = m; Anfang = a; Hinweis = h; Warnen = w; }
        }

        /// <summary>Obergrenzen wie im Webspiel: je Person (Holz 10, Wasser 4, Beeren 5, Pilze 4, Fleisch 8, Fisch 4, Stein 5, Felle 3) oder fest.</summary>
        static readonly (string schluessel, int jePerson, int fest)[] Grenzen =
        {
            ("Holz", 10, 0), ("Wasser", 4, 0), ("Beeren", 5, 0), ("Pilze", 4, 0), ("Fleisch", 8, 0), ("Fisch", 4, 0), ("Nuesse", 4, 0), ("Honig", 2, 0),
            ("Feuerstein", 5, 0), ("Fell", 3, 0), ("Knochen", 3, 0), ("Ocker", 2, 0), ("Kraeuter", 3, 0),
            ("Klingen", 0, 12), ("Speere", 0, 8), ("Faustkeile", 0, 6), ("Koerbe", 0, 10), ("Zelte", 0, 6),
        };

        /// <summary>Gemalte Symbole des Webspiels (public/image) für die Posten, die es dort gibt; der Rest wird aus den Modellen gerendert.</summary>
        static readonly Dictionary<string, string> WebBilder = new Dictionary<string, string>
        {
            { "Holz", "holz" }, { "Wasser", "wasser" }, { "Beeren", "beeren" }, { "Pilze", "piltze" }, { "Fleisch", "fleisch" }, { "Fisch", "fische" },
            { "Feuerstein", "steine" }, { "Fell", "felle" },
        };
        const string WebOrdner = "Assets/Landschaft/UI/Webicons";

        const Spielstatus.Warnung N = Spielstatus.Warnung.Nahrung;

        public static readonly (string titel, Posten[] posten)[] Zeilen =
        {
            ("Stamm", new[] {
                new Posten("Maenner", "Männer", "Menschen", "Mann_01", 0, "Männer des Stammes: Jäger, Holzsammler, Fischer, Handwerker.\nJeder Erwachsene isst 3 Mahlzeiten und trinkt 3 Wasser je Tag."),
                new Posten("Frauen", "Frauen", "Menschen", "Frau_01", 0, "Frauen des Stammes: Sammlerinnen, Wasserträgerin.\nJede Erwachsene isst 3 Mahlzeiten und trinkt 3 Wasser je Tag."),
                new Posten("Kinder", "Kinder", "Menschen", "Kind_M", 0, "Kinder: sammeln Nüsse, suchen Feuerstein oder spielen am Lager.\nEin Kind isst 1,5 Mahlzeiten und trinkt 1,5 Wasser je Tag.") }),
            ("Lebensmittel", new[] {
                new Posten("Fleisch", "Fleisch", "Gegenstaende", "Fleischstueck", 6, "Fleisch von der Jagd auf Rentiere, Wildpferde und Wildschweine. Wird zuerst gegessen.\nQuelle: Jäger mit Speer, 2 je Jagd.", N),
                new Posten("Beeren", "Beeren", "Gegenstaende", "Beerenkorb", 0, "Beeren von den Sträuchern der drei Beerenfelder ums Lager.\nQuelle: Sammlerinnen mit Korb, 2 je Korb.", N),
                new Posten("Pilze", "Pilze", "Pflanzen", "Pilze", 5, "Pilze aus den Beerenfeldern und vom Waldrand.\nQuelle: Sammlerin, 1 je Gang.", N),
                new Posten("Fisch", "Fisch", "Gegenstaende", "Fisch_Beute", 3, "Fisch aus dem See, mit der Harpune gestochen.\nQuelle: Fischer am Ufer, 1 je Fang (nicht jeder Stich trifft).", N),
                new Posten("Nuesse", "Nüsse", "Gegenstaende", "Nuesse", 9, "Nüsse unter den Laubbäumen der Wiese.\nQuelle: Kind, 2 je Gang.", N),
                new Posten("Honig", "Honig", "Gegenstaende", "Honigwabe", 1, "Honig aus wilden Bienenstöcken; selten und wird zuletzt gegessen.\nQuelle: keine in dieser Szene.", N),
                new Posten("Wasser", "Wasser", "", "Wasser", 12, "Trinkwasser vom Fluss. Jeder Mensch trinkt täglich.\nQuelle: Wasserträgerin, 4 je Gang.", Spielstatus.Warnung.Wasser) }),
            ("Rohstoffe", new[] {
                new Posten("Holz", "Holz", "Lager", "Holzstapel", 24, "Brennholz aus dem Wald. Das Lagerfeuer verbrennt 8 je Tag, nachts jede Fackel 1.\nQuelle: Totholz und Baumstümpfe sammeln, 2 je Gang; Bäume fällen mit Faustkeil, 3 je Baum.", Spielstatus.Warnung.Holz),
                new Posten("Feuerstein", "Feuerstein", "Gegenstaende", "Feuerstein_Knolle", 7, "Feuerstein-Knollen von den Felsen.\nQuelle: Jugendliche sucht an den Felsen, 1 je Gang (nicht immer fündig)."),
                new Posten("Fell", "Fell", "Gegenstaende", "Fellbuendel", 4, "Felle von der Jagd.\nQuelle: Jäger, 1 bei jeder zweiten Jagd."),
                new Posten("Knochen", "Knochen", "", "Knochen", 5, "Knochen von der Jagd, für Schmuck und Werkzeug.\nQuelle: Jäger, 1 bei den meisten Jagden."),
                new Posten("Ocker", "Ocker", "Gegenstaende", "Ocker", 2, "Ocker-Farberde von den Felsen, für Bemalung und Höhlenmalerei.\nQuelle: Jugendliche an den Felsen, selten."),
                new Posten("Kraeuter", "Kräuter", "Pflanzen", "Kraut_01", 0, "Heilkräuter von Kraut und Farn. Ein Schwerverletzter verbraucht eines und heilt sofort ein Stück.\nQuelle: Befehl „Kräuter sammeln“ (Rechtsklick auf Kraut oder Farn), 1 je Gang.") }),
            ("Hergestellt", new[] {
                new Posten("Klingen", "Klingen", "Gegenstaende", "Klinge", 3, "Steinklingen, vom Handwerker aus Feuerstein geschlagen."),
                new Posten("Speere", "Speere", "Menschen", "Speer", 4, "Speere für die Jagd. Ohne Speer bleibt der Jäger am Lager; bei jeder vierten Jagd zerbricht einer."),
                new Posten("Faustkeile", "Faustkeile", "Gegenstaende", "Faustkeil", 2, "Faustkeile zum Hacken. Wer einen Baum fällt, braucht einen; ab und zu geht einer kaputt."),
                new Posten("Koerbe", "Körbe", "Menschen", "Korb", 0, "Körbe der Sammlerinnen."),
                new Posten("Zelte", "Zelte", "Lager", "Zelt_01", 0, "Zelte des Lagers.") }),
        };

        /// <summary>Baut Stamm und Leiste; gibt den Stamm zurück, damit der Szenenbauer die Wirtschaft anhängen kann.</summary>
        internal static Stamm Baue(Transform root, List<LandschaftSzene.Model> models, Transform menschen, int zelte, int koerbe)
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Stammdaten
            var stammGo = new GameObject("Stamm"); stammGo.transform.SetParent(root, false);
            var stamm = stammGo.AddComponent<Stamm>(); stamm.Menschen = menschen; stamm.Name = "am Fluss";
            foreach (var g in Grenzen) stamm.Grenzen.Add(new Stamm.Grenze { Schluessel = g.schluessel, JePerson = g.jePerson, Fest = g.fest });
            var anfang = new Dictionary<string, int>();
            foreach (var z in Zeilen) foreach (var p in z.posten)
            {
                int a = p.Schluessel == "Zelte" ? zelte : p.Schluessel == "Koerbe" ? koerbe : p.Anfang;
                stamm.Anfang.Add(new Stamm.Posten { Schluessel = p.Schluessel, Menge = a }); anfang[p.Schluessel] = a;
            }

            // Leinwand: Breite 1600 wird immer auf die Bildschirmbreite gestreckt, damit die Zeile hineinpasst
            var canvasGo = new GameObject("Spielstatus", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(root, false);
            var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1600f, 900f); scaler.matchWidthOrHeight = 0f;

            var leiste = Bild(canvasGo.transform, "Leiste", new Color(0.09f, 0.07f, 0.05f, 0.66f));
            var lrt = leiste.rectTransform; lrt.anchorMin = new Vector2(0f, 1f); lrt.anchorMax = new Vector2(1f, 1f); lrt.pivot = new Vector2(0.5f, 1f);
            lrt.anchoredPosition = Vector2.zero; lrt.sizeDelta = new Vector2(0f, 60f);
            var reihe = leiste.gameObject.AddComponent<HorizontalLayoutGroup>();
            reihe.padding = new RectOffset(10, 10, 3, 3); reihe.spacing = 7f; reihe.childAlignment = TextAnchor.MiddleLeft;
            reihe.childControlWidth = true; reihe.childControlHeight = true; reihe.childForceExpandWidth = false; reihe.childForceExpandHeight = false;

            var eintraege = new List<Spielstatus.Eintrag>();
            bool erste = true;
            foreach (var z in Zeilen)
            {
                if (!erste)
                {   // dünner Trennstrich zwischen den Gruppen
                    var strich = Bild(leiste.transform, "Trenner", new Color(1f, 1f, 1f, 0.22f));
                    var se = strich.gameObject.AddComponent<LayoutElement>(); se.preferredWidth = 1f; se.preferredHeight = 30f; se.minWidth = 1f;
                }
                erste = false;
                var titel = Schrift(leiste.transform, z.titel, font, 11, new Color(0.86f, 0.78f, 0.6f), FontStyle.Bold);
                titel.alignment = TextAnchor.MiddleLeft; titel.gameObject.name = z.titel;
                var te = titel.gameObject.AddComponent<LayoutElement>(); te.minWidth = Mathf.Ceil(titel.preferredWidth) + 2f;   // nie von den Posten überdeckt
                foreach (var p in z.posten)
                {
                    var eintrag = new GameObject(p.Schluessel, typeof(RectTransform)); eintrag.transform.SetParent(leiste.transform, false);
                    var paar = eintrag.AddComponent<HorizontalLayoutGroup>();
                    paar.spacing = 3f; paar.childAlignment = TextAnchor.MiddleLeft;
                    paar.childControlWidth = true; paar.childControlHeight = true; paar.childForceExpandWidth = false; paar.childForceExpandHeight = false;

                    // links: Beschriftung über dem Symbol, darunter der Füllbalken (wie die alte Leiste des Webspiels)
                    var links = new GameObject("Symbolspalte", typeof(RectTransform)); links.transform.SetParent(eintrag.transform, false);
                    var ls = links.AddComponent<VerticalLayoutGroup>(); ls.spacing = 1f; ls.childAlignment = TextAnchor.UpperCenter;
                    ls.childControlWidth = true; ls.childControlHeight = true; ls.childForceExpandWidth = false; ls.childForceExpandHeight = false;
                    var label = Schrift(links.transform, p.Titel, font, 9, new Color(0.85f, 0.82f, 0.75f), FontStyle.Normal); label.alignment = TextAnchor.MiddleCenter;
                    var lle = label.gameObject.AddComponent<LayoutElement>(); lle.preferredHeight = 10f; lle.minWidth = 34f;
                    var symbol = Bild(links.transform, "Symbol", Color.white);
                    symbol.sprite = Symbol(models, p); symbol.preserveAspect = true;
                    if (symbol.sprite == null) symbol.color = new Color(1f, 1f, 1f, 0.15f);
                    var le = symbol.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = 32f; le.preferredHeight = 32f; le.minWidth = 32f; le.minHeight = 32f;
                    var balken = Bild(links.transform, "Balken", new Color(1f, 1f, 1f, 0.18f));
                    var bale = balken.gameObject.AddComponent<LayoutElement>(); bale.preferredHeight = 3f; bale.minHeight = 3f; bale.preferredWidth = 32f;
                    var fuellung = Bild(balken.transform, "Fuellung", new Color(0.45f, 0.78f, 0.35f));
                    var frt = fuellung.rectTransform; frt.anchorMin = Vector2.zero; frt.anchorMax = new Vector2(0.5f, 1f); frt.offsetMin = frt.offsetMax = Vector2.zero;

                    // rechts: Bestand fett, Obergrenze gedämpft, darunter die Bilanz
                    var rechts = new GameObject("Zahlen", typeof(RectTransform)); rechts.transform.SetParent(eintrag.transform, false);
                    var rs = rechts.AddComponent<VerticalLayoutGroup>(); rs.spacing = -2f; rs.childAlignment = TextAnchor.MiddleLeft;
                    rs.childControlWidth = true; rs.childControlHeight = true; rs.childForceExpandWidth = false; rs.childForceExpandHeight = false;
                    var zeile = new GameObject("Bestand", typeof(RectTransform)); zeile.transform.SetParent(rechts.transform, false);
                    var zl = zeile.AddComponent<HorizontalLayoutGroup>(); zl.spacing = 0f; zl.childAlignment = TextAnchor.LowerLeft;
                    zl.childControlWidth = true; zl.childControlHeight = true; zl.childForceExpandWidth = false; zl.childForceExpandHeight = false;
                    var zahl = Schrift(zeile.transform, anfang[p.Schluessel].ToString(), font, 15, Color.white, FontStyle.Bold);
                    var max = Schrift(zeile.transform, "", font, 11, new Color(0.65f, 0.63f, 0.58f), FontStyle.Normal); max.alignment = TextAnchor.LowerLeft;
                    var bilanz = Schrift(rechts.transform, "", font, 10, new Color(0.55f, 0.9f, 0.45f), FontStyle.Bold);
                    var be = bilanz.gameObject.AddComponent<LayoutElement>(); be.minWidth = 22f; be.minHeight = 11f;

                    eintraege.Add(new Spielstatus.Eintrag
                    {
                        Schluessel = p.Schluessel, Titel = p.Titel, Zahl = zahl, Bilanz = bilanz, Max = max, Feld = eintrag.GetComponent<RectTransform>(),
                        Balken = balken.rectTransform, BalkenFuellung = fuellung, Hinweis = Hinweis(p), Warnen = p.Warnen,
                    });
                }
            }

            // Hinweisfeld (Mouse-over), anfangs versteckt
            var hinweis = Bild(canvasGo.transform, "Hinweisfeld", new Color(0.07f, 0.06f, 0.05f, 0.94f));
            var hrt = hinweis.rectTransform; hrt.anchorMin = hrt.anchorMax = new Vector2(0f, 1f); hrt.pivot = new Vector2(0f, 1f);
            var hl = hinweis.gameObject.AddComponent<VerticalLayoutGroup>(); hl.padding = new RectOffset(10, 10, 7, 8);
            hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;
            var hf = hinweis.gameObject.AddComponent<ContentSizeFitter>(); hf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize; hf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var htext = Schrift(hinweis.transform, "", font, 12, new Color(0.95f, 0.93f, 0.88f), FontStyle.Normal);
            htext.horizontalOverflow = HorizontalWrapMode.Wrap; htext.supportRichText = true; htext.alignment = TextAnchor.UpperLeft;
            var hte = htext.gameObject.AddComponent<LayoutElement>(); hte.preferredWidth = 340f;
            hinweis.gameObject.SetActive(false);

            var status = canvasGo.AddComponent<Spielstatus>();
            status.Eintraege = eintraege.ToArray(); status.Leinwand = canvas; status.Hinweisfeld = hrt; status.HinweisText = htext; status.Leiste = lrt;
            Banner(canvasGo.transform, font, models, status);
            return stamm;
        }

        /// <summary>Stammesbanner unten mittig: Punkt, "Stamm …", Menschen-Chip, Jahreszeit-Chip mit Tag, Uhr-Chip mit Tagesphase, Tagesfortschritt.</summary>
        static void Banner(Transform leinwand, Font font, List<LandschaftSzene.Model> models, Spielstatus status)
        {
            var banner = Bild(leinwand, "Stammesbanner", new Color(0.06f, 0.07f, 0.06f, 0.88f));
            var brt = banner.rectTransform; brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0f); brt.pivot = new Vector2(0.5f, 0f); brt.anchoredPosition = new Vector2(0f, 14f);
            var bl = banner.gameObject.AddComponent<HorizontalLayoutGroup>(); bl.padding = new RectOffset(16, 16, 8, 10); bl.spacing = 10f; bl.childAlignment = TextAnchor.MiddleLeft;
            bl.childControlWidth = true; bl.childControlHeight = true; bl.childForceExpandWidth = false; bl.childForceExpandHeight = false;
            var bf = banner.gameObject.AddComponent<ContentSizeFitter>(); bf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize; bf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var punkt = Bild(banner.transform, "Punkt", new Color(0.35f, 0.55f, 1f)); punkt.sprite = Kreis();
            var pe = punkt.gameObject.AddComponent<LayoutElement>(); pe.preferredWidth = 12f; pe.preferredHeight = 12f;
            status.BannerName = Schrift(banner.transform, "Stamm am Fluss", font, 17, Color.white, FontStyle.Bold);

            // Chip Menschen
            var chip1 = Chip(banner.transform, new Color(0.18f, 0.2f, 0.19f));
            var mensch = Bild(chip1.transform, "Symbol", Color.white); mensch.sprite = SymbolBilder.Symbol(models, "Menschen", "Mann_01"); mensch.preserveAspect = true;
            var me = mensch.gameObject.AddComponent<LayoutElement>(); me.preferredWidth = 16f; me.preferredHeight = 16f;
            status.BannerMenschen = Schrift(chip1.transform, "0", font, 13, Color.white, FontStyle.Bold);
            // Chip Jahreszeit
            var chip2 = Chip(banner.transform, new Color(0.14f, 0.24f, 0.16f));
            status.BannerJahreszeitPunkt = Bild(chip2.transform, "Punkt", new Color(0.55f, 0.85f, 0.4f)); status.BannerJahreszeitPunkt.sprite = Kreis();
            var je = status.BannerJahreszeitPunkt.gameObject.AddComponent<LayoutElement>(); je.preferredWidth = 10f; je.preferredHeight = 10f;
            status.BannerJahreszeit = Schrift(chip2.transform, "Frühling", font, 13, Color.white, FontStyle.Bold);
            status.BannerJahreszeitTag = Schrift(chip2.transform, "1/4", font, 10, new Color(0.75f, 0.8f, 0.72f), FontStyle.Normal);
            // Chip Uhr
            var chip3 = Chip(banner.transform, new Color(0.26f, 0.22f, 0.12f));
            status.BannerGestirn = Bild(chip3.transform, "Gestirn", new Color(1f, 0.85f, 0.3f)); status.BannerGestirn.sprite = Kreis();
            var ge = status.BannerGestirn.gameObject.AddComponent<LayoutElement>(); ge.preferredWidth = 12f; ge.preferredHeight = 12f;
            status.BannerUhr = Schrift(chip3.transform, "12:00", font, 13, Color.white, FontStyle.Bold);
            status.BannerPhase = Schrift(chip3.transform, "Mittag", font, 10, new Color(0.9f, 0.85f, 0.7f), FontStyle.Normal);

            // Chip Wetter
            var chip4 = Chip(banner.transform, new Color(0.14f, 0.2f, 0.26f));
            status.BannerWetterPunkt = Bild(chip4.transform, "Punkt", new Color(1f, 0.85f, 0.3f)); status.BannerWetterPunkt.sprite = Kreis();
            var we = status.BannerWetterPunkt.gameObject.AddComponent<LayoutElement>(); we.preferredWidth = 10f; we.preferredHeight = 10f;
            status.BannerWetter = Schrift(chip4.transform, "Klar", font, 13, Color.white, FontStyle.Bold);
            status.BannerWind = Schrift(chip4.transform, "", font, 10, new Color(0.75f, 0.82f, 0.9f), FontStyle.Normal);

            // Chip Temperatur
            var chip5 = Chip(banner.transform, new Color(0.24f, 0.16f, 0.16f));
            status.BannerTemperaturPunkt = Bild(chip5.transform, "Punkt", new Color(0.95f, 0.85f, 0.4f)); status.BannerTemperaturPunkt.sprite = Kreis();
            var te = status.BannerTemperaturPunkt.gameObject.AddComponent<LayoutElement>(); te.preferredWidth = 10f; te.preferredHeight = 10f;
            status.BannerTemperatur = Schrift(chip5.transform, "12 °C", font, 13, Color.white, FontStyle.Bold);
            status.BannerTemperaturWort = Schrift(chip5.transform, "mild", font, 10, new Color(0.9f, 0.8f, 0.78f), FontStyle.Normal);
            status.BannerChips = new[] { chip1.GetComponent<RectTransform>(), chip2.GetComponent<RectTransform>(), chip3.GetComponent<RectTransform>(), chip4.GetComponent<RectTransform>(), chip5.GetComponent<RectTransform>() };

            // Tagesfortschritt als Streifen am unteren Rand des Banners
            var spur = Bild(banner.transform, "Fortschritt", new Color(1f, 1f, 1f, 0.12f)); spur.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var srt = spur.rectTransform; srt.anchorMin = new Vector2(0f, 0f); srt.anchorMax = new Vector2(1f, 0f); srt.pivot = new Vector2(0.5f, 0f); srt.anchoredPosition = Vector2.zero; srt.sizeDelta = new Vector2(0f, 4f);
            status.BannerFortschritt = Bild(spur.transform, "Fuellung", new Color(0.45f, 0.78f, 0.35f));
            var frt = status.BannerFortschritt.rectTransform; frt.anchorMin = Vector2.zero; frt.anchorMax = new Vector2(0.5f, 1f); frt.offsetMin = frt.offsetMax = Vector2.zero;
        }

        static GameObject Chip(Transform eltern, Color farbe)
        {
            var chip = Bild(eltern, "Chip", farbe);
            var cl = chip.gameObject.AddComponent<HorizontalLayoutGroup>(); cl.padding = new RectOffset(8, 8, 4, 4); cl.spacing = 5f; cl.childAlignment = TextAnchor.MiddleLeft;
            cl.childControlWidth = true; cl.childControlHeight = true; cl.childForceExpandWidth = false; cl.childForceExpandHeight = false;
            return chip.gameObject;
        }

        /// <summary>Weißer, weich gerandeter Kreis für Punkte, Sonne und Mond im Banner; liegt als Asset bei den Symbolen.</summary>
        static Sprite Kreis() => Form("Kreis", 32, (x, y, n) =>
        {
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
            return new Color(1f, 1f, 1f, Mathf.Clamp01((1f - d) * n / 2f));
        });

        /// <summary>Zeichnet eine Form pixelweise, legt sie als PNG-Sprite unter den Symbolen ab und gibt sie zurück (vorhandene wird wiederverwendet).</summary>
        internal static Sprite Form(string name, int n, System.Func<int, int, int, Color> pixel)
        {
            string pfad = $"{SymbolBilder.Ordner}/{name}.png";
            var vorhanden = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(pfad); if (vorhanden != null) return vorhanden;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) tex.SetPixel(x, y, pixel(x, y, n));
            tex.Apply();
            System.IO.Directory.CreateDirectory(SymbolBilder.Ordner);
            System.IO.File.WriteAllBytes(pfad, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
            UnityEditor.AssetDatabase.ImportAsset(pfad, UnityEditor.ImportAssetOptions.ForceSynchronousImport);
            var ti = UnityEditor.AssetImporter.GetAtPath(pfad) as UnityEditor.TextureImporter;
            if (ti != null) { ti.textureType = UnityEditor.TextureImporterType.Sprite; ti.mipmapEnabled = false; ti.alphaIsTransparency = true; ti.SaveAndReimport(); }
            return UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(pfad);
        }

        /// <summary>Erklärtext eines Postens: Beschreibung, dazu Rezept und Verwendung aus der Rezeptliste.</summary>
        static string Hinweis(Posten p)
        {
            var sb = new StringBuilder(p.Hinweis);
            var r = Rezepte.Fuer(p.Schluessel);
            if (r != null)
                sb.Append("\nHerstellen (Handwerker am Feuer): ").Append(string.Join(" + ", r.Zutaten.Select(z => $"{z.menge} {Titel(z.schluessel)}")))
                  .Append($" → {r.Menge} {r.Name}, etwa {Mathf.RoundToInt(r.Dauer)} s. Vorrat bis {r.Soll}.");
            var verwendung = Rezepte.Alle.Where(x => x.Zutaten.Any(z => z.schluessel == p.Schluessel))
                .Select(x => $"{x.Name} ({x.Zutaten.First(z => z.schluessel == p.Schluessel).menge})").ToArray();
            if (verwendung.Length > 0) sb.Append("\nGebraucht für: ").Append(string.Join(", ", verwendung)).Append('.');
            return sb.ToString();
        }

        static string Titel(string schluessel)
        {
            foreach (var z in Zeilen) foreach (var p in z.posten) if (p.Schluessel == schluessel) return p.Titel;
            return schluessel;
        }

        /// <summary>Symbole der Leiste aus den 3D-Modellen rendern (false) statt der gemalten Webspiel-Bilder (true).</summary>
        const bool NutzeWebBilder = false;

        static Sprite Symbol(List<LandschaftSzene.Model> models, Posten p)
        {
            if (NutzeWebBilder && WebBilder.TryGetValue(p.Schluessel, out var web))
            {   // gemaltes Symbol des Webspiels, als Sprite importiert (aus: die Leiste zeigt Bilder der 3D-Modelle)
                string pfad = $"{WebOrdner}/{web}.png";
                var ti = UnityEditor.AssetImporter.GetAtPath(pfad) as UnityEditor.TextureImporter;
                if (ti != null && ti.textureType != UnityEditor.TextureImporterType.Sprite) { ti.textureType = UnityEditor.TextureImporterType.Sprite; ti.mipmapEnabled = false; ti.SaveAndReimport(); }
                var sp = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(pfad); if (sp != null) return sp;
            }
            if (!string.IsNullOrEmpty(p.Gruppe)) return SymbolBilder.Symbol(models, p.Gruppe, p.Modell);
            string datei = $"{SymbolBilder.Ordner}/{p.Modell}.png";
            var alt = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(datei); if (alt != null) return alt;
            switch (p.Modell)
            {
                case "Wasser": return SymbolBilder.Rendern(SymbolBilder.Tropfen(), "Wasser");
                case "Knochen": return SymbolBilder.Rendern(SymbolBilder.Knochen(), "Knochen");
            }
            return null;
        }

        internal static Image Bild(Transform eltern, string name, Color farbe)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(eltern, false);
            var img = go.AddComponent<Image>(); img.color = farbe; img.raycastTarget = false;
            return img;
        }

        internal static Text Schrift(Transform eltern, string inhalt, Font font, int groesse, Color farbe, FontStyle stil)
        {
            var go = new GameObject("Text", typeof(RectTransform)); go.transform.SetParent(eltern, false);
            var t = go.AddComponent<Text>();
            t.font = font; t.fontSize = groesse; t.fontStyle = stil; t.color = farbe; t.text = inhalt; t.raycastTarget = false;
            t.alignment = TextAnchor.MiddleLeft; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            var schatten = go.AddComponent<Shadow>(); schatten.effectColor = new Color(0f, 0f, 0f, 0.8f); schatten.effectDistance = new Vector2(1f, -1f);
            return t;
        }
    }
}
