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
                new Posten("Maenner", "Männer", "Menschen", "Mann_01", 0, "Männer des Stammes: Jäger, Holzsammler, Fischer, Handwerker.\nEin Mann braucht rund 2.800 kcal und 2,8 l Wasser am Tag, mehr bei schwerer Arbeit."),
                new Posten("Frauen", "Frauen", "Menschen", "Frau_01", 0, "Frauen des Stammes: Sammlerinnen, Wasserträgerin.\nEine Frau braucht rund 2.100 kcal und 2,1 l Wasser am Tag, stillend 500 kcal mehr."),
                new Posten("Kinder", "Kinder", "Menschen", "Kind_M", 0, "Kinder: sammeln Nüsse, suchen Feuerstein oder spielen am Lager.\nEin Kind braucht 1.100–1.700 kcal am Tag; Kinder essen zuerst.") }),
            ("Lebensmittel", new[] {
                new Posten("Fleisch", "Fleisch", "Gegenstaende", "Fleischstueck", 6, "Fleisch von der Jagd auf Rentiere, Wildpferde und Wildschweine. 1 kg, 1.500 kcal.\nQuelle: Jäger mit Speer, 3 je Jagd.", N),
                new Posten("Beeren", "Beeren", "Gegenstaende", "Beerenkorb", 0, "Beeren von den Sträuchern der drei Beerenfelder ums Lager.\nQuelle: Sammlerinnen mit Korb, 3 je Korb.", N),
                new Posten("Pilze", "Pilze", "Pflanzen", "Pilze", 5, "Pilze aus den Beerenfeldern und vom Waldrand.\nQuelle: Sammlerin, 1 je Gang.", N),
                new Posten("Fisch", "Fisch", "Gegenstaende", "Fisch_Beute", 3, "Fisch aus dem See, mit der Harpune gestochen.\nQuelle: Fischer am Ufer, 2 je Fang (nicht jeder Stich trifft).", N),
                new Posten("Nuesse", "Nüsse", "Gegenstaende", "Nuesse", 9, "Nüsse unter den Laubbäumen der Wiese.\nQuelle: Kind, 2 je Gang.", N),
                new Posten("Honig", "Honig", "Gegenstaende", "Honigwabe", 1, "Honig aus wilden Bienenstöcken; selten, 0,25 kg, 750 kcal; wird zuletzt gegessen.\nQuelle: keine in dieser Szene.", N),
                new Posten("Wasser", "Wasser", "", "Wasser", 12, "Trinkwasser vom Fluss. Jeder Mensch trinkt täglich.\nQuelle: Wasserträger, 6 je Gang.", Spielstatus.Warnung.Wasser) }),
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

            var leiste = Bild(canvasGo.transform, "Leiste", Gestaltung.Grund);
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
                var titel = Schrift(leiste.transform, z.titel, font, Gestaltung.Titel, FontStyle.Bold);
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
                    var label = Schrift(links.transform, p.Titel, font, new Color(0.85f, 0.82f, 0.75f), FontStyle.Normal); label.alignment = TextAnchor.MiddleCenter;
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
                    var zahl = Schrift(zeile.transform, anfang[p.Schluessel].ToString(), font, Color.white, FontStyle.Bold);
                    var max = Schrift(zeile.transform, "", font, Gestaltung.TextGedaempft, FontStyle.Normal); max.alignment = TextAnchor.LowerLeft;
                    var bilanz = Schrift(rechts.transform, "", font, Gestaltung.Plus, FontStyle.Bold);
                    var be = bilanz.gameObject.AddComponent<LayoutElement>(); be.minWidth = 22f; be.minHeight = 11f;

                    eintraege.Add(new Spielstatus.Eintrag
                    {
                        Schluessel = p.Schluessel, Titel = p.Titel, Zahl = zahl, Bilanz = bilanz, Max = max, Feld = eintrag.GetComponent<RectTransform>(),
                        Balken = balken.rectTransform, BalkenFuellung = fuellung, Hinweis = Hinweis(p), Warnen = p.Warnen,
                    });
                }
            }

            // Hinweisfeld (Mouse-over), anfangs versteckt
            var hinweis = Bild(canvasGo.transform, "Hinweisfeld", Gestaltung.Hinweisgrund);
            var hrt = hinweis.rectTransform; hrt.anchorMin = hrt.anchorMax = new Vector2(0f, 1f); hrt.pivot = new Vector2(0f, 1f);
            var hl = hinweis.gameObject.AddComponent<VerticalLayoutGroup>(); hl.padding = new RectOffset(10, 10, 7, 8);
            hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;
            var hf = hinweis.gameObject.AddComponent<ContentSizeFitter>(); hf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize; hf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var htext = Schrift(hinweis.transform, "", font, Gestaltung.Text, FontStyle.Normal);
            htext.horizontalOverflow = HorizontalWrapMode.Wrap; htext.supportRichText = true; htext.alignment = TextAnchor.UpperLeft;
            var hte = htext.gameObject.AddComponent<LayoutElement>(); hte.preferredWidth = 340f;
            hinweis.gameObject.SetActive(false);

            // Einstellungsknopf oben rechts: setzt die Leiste fort (gleicher Grund), darin ein 3D-Steinknopf wie die Strategieknöpfe
            // (Schlagschatten, Sockel, Körper aus Stein mit dem gemalten Steinrad – ElevenLabs, UI/Status/Einstellungen.png –, Kantenlicht, Rahmen)
            var knopf = Bild(canvasGo.transform, "Einstellungen", Gestaltung.Grund);
            var krt = knopf.rectTransform; krt.anchorMin = krt.anchorMax = krt.pivot = Vector2.one; krt.anchoredPosition = Vector2.zero; krt.sizeDelta = new Vector2(60f, 60f);
            var taste = new GameObject("Steinknopf", typeof(RectTransform)); taste.transform.SetParent(knopf.transform, false);
            var tart = (RectTransform)taste.transform; Fuellen(tart, 7f); tart.offsetMin = new Vector2(7f, 9f); tart.offsetMax = new Vector2(-7f, -5f);
            var schatten = Bild(taste.transform, "Schatten", new Color(0f, 0f, 0f, 0.55f)); schatten.sprite = StrategieBauer.Weich(); schatten.raycastTarget = false;
            Fuellen(schatten.rectTransform, -5f); schatten.rectTransform.anchoredPosition = new Vector2(1.5f, -5f);
            var sockel = Bild(taste.transform, "Sockel", new Color(0.13f, 0.09f, 0.07f, 1f)); sockel.sprite = StrategieBauer.Flaeche(); sockel.raycastTarget = false;
            Fuellen(sockel.rectTransform, 0f); sockel.rectTransform.anchoredPosition = new Vector2(0f, -4f);
            var koerper = Bild(taste.transform, "Koerper", new Color(0.36f, 0.3f, 0.25f, 1f)); koerper.sprite = StrategieBauer.Flaeche(); koerper.raycastTarget = false;
            var kort = koerper.rectTransform; Fuellen(kort, 0f);
            var rad = Bild(koerper.transform, "Symbol", Color.white); rad.sprite = Gemalt("Einstellungen"); rad.preserveAspect = true; rad.raycastTarget = false;
            if (rad.sprite == null) rad.color = new Color(1f, 1f, 1f, 0.15f);
            Fuellen(rad.rectTransform, 4f);
            var kante = Bild(koerper.transform, "Kante", Color.white); kante.sprite = StrategieBauer.Kante(false); kante.raycastTarget = false; Fuellen(kante.rectTransform, 0f);
            var ring = Bild(koerper.transform, "Rahmen", new Color(0.25f, 0.2f, 0.15f, 0.9f)); ring.sprite = StrategieBauer.Ring(); ring.raycastTarget = false; Fuellen(ring.rectTransform, -2f);

            var status = canvasGo.AddComponent<Spielstatus>();
            status.Eintraege = eintraege.ToArray(); status.Leinwand = canvas; status.Hinweisfeld = hrt; status.HinweisText = htext; status.Leiste = lrt; status.Einstellungen = krt;
            status.EinstellungsKoerper = kort; status.EinstellungsSchatten = schatten; status.EinstellungsKante = kante; status.EinstellungsSymbol = rad;
            status.KanteOben = kante.sprite; status.KanteGedrueckt = StrategieBauer.Kante(true);
            EinstellungenBauer.Baue(canvasGo.transform, font, status);   // Fenster mit den Lautstärkereglern
            canvasGo.AddComponent<Schriftmass>().Status = status;   // eine Schriftgröße für alle Texte dieser Leinwand
            hinweis.transform.SetAsLastSibling();
            Banner(canvasGo.transform, font, models, status);
            return stamm;
        }

        /// <summary>Untere Leiste „Felsband“ (Entwurf A, siehe Wiki Gestaltung): Steinplatte im gemalten Holzrahmen des Auswahlfensters, je Abschnitt
        /// ein Ocker-Piktogramm, getrennt durch Steinfugen, ein Abschnitt mit der Mondphase; am Fuß die Tagesbahn, auf der Sonne oder Mond (mit Phase) wandern,
        /// mit Strichen und Uhrzeiten für Auf- und Untergang darüber.</summary>
        static void Banner(Transform leinwand, Font font, List<LandschaftSzene.Model> models, Spielstatus status)
        {
            var banner = Bild(leinwand, "Stammesbanner", Color.white);
            banner.sprite = Unterleiste("Felsband", new Vector4(32f, 32f, 32f, 32f)); banner.type = Image.Type.Sliced; banner.pixelsPerUnitMultiplier = 2f;
            var brt = banner.rectTransform; brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0f); brt.pivot = new Vector2(0.5f, 0f); brt.anchoredPosition = new Vector2(0f, 14f);
            var bl = banner.gameObject.AddComponent<HorizontalLayoutGroup>(); bl.padding = new RectOffset(14, 14, 16, 42);   // Platz für Holzrahmen (14 innen), Tagesbahn und Uhrzeiten bl.spacing = 0f; bl.childAlignment = TextAnchor.MiddleLeft;
            bl.childControlWidth = true; bl.childControlHeight = true; bl.childForceExpandWidth = false; bl.childForceExpandHeight = false;
            var bf = banner.gameObject.AddComponent<ContentSizeFitter>(); bf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize; bf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var schatten = banner.gameObject.AddComponent<Shadow>(); schatten.effectColor = new Color(0f, 0f, 0f, 0.55f); schatten.effectDistance = new Vector2(0f, -4f);

            status.BildSonne = Unterleiste("Sonne"); status.BildMond = Unterleiste("Mond");
            status.JahreszeitBilder = new[] { Unterleiste("Spross"), Unterleiste("Blatt"), Unterleiste("Blatt"), Unterleiste("Flocke") };
            // Reihenfolge wie Wetter.Art: Klar (Sonne/Mond je Tageszeit), Wolkig, Regen, Wind, Sturm, Gewitter
            status.WetterBilder = new[] { null, Unterleiste("Wolke"), Unterleiste("Regen"), Unterleiste("Wind"), Unterleiste("Wind"), Unterleiste("Gewitter") };
            status.BildSchnee = Unterleiste("Flocke");

            // Abschnitt Stamm
            var stamm = Abschnitt(banner.transform, false);
            Piktogramm(stamm.transform, Unterleiste("Hand"));
            status.BannerName = Schrift(stamm.transform, "Stamm am Fluss", font, Gestaltung.Kreide, FontStyle.Bold);
            // Abschnitt Menschen (ausgeblendet, bleibt für Hinweis-Indizes und Tests)
            var chip1 = Abschnitt(banner.transform, true);
            var mensch = Bild(chip1.transform, "Symbol", Color.white); mensch.sprite = SymbolBilder.Symbol(models, "Menschen", "Mann_01"); mensch.preserveAspect = true;
            var me = mensch.gameObject.AddComponent<LayoutElement>(); me.preferredWidth = 22f; me.preferredHeight = 22f;
            status.BannerMenschen = Schrift(chip1.transform, "0", font, Gestaltung.Text, FontStyle.Bold);
            // Abschnitt Jahreszeit
            var chip2 = Abschnitt(banner.transform, true);
            status.BannerJahreszeitPunkt = Piktogramm(chip2.transform, status.JahreszeitBilder[0]);
            status.BannerJahreszeit = Schrift(chip2.transform, "Frühling", font, Gestaltung.Text, FontStyle.Bold);
            status.BannerJahreszeitTag = Schrift(chip2.transform, "1/4", font, Gestaltung.TextGedaempft, FontStyle.Normal);
            // Abschnitt Uhr
            var chip3 = Abschnitt(banner.transform, true);
            status.BannerGestirn = Piktogramm(chip3.transform, status.BildSonne);
            status.BannerUhr = Schrift(chip3.transform, "12:00", font, Gestaltung.Text, FontStyle.Bold);
            status.BannerPhase = Schrift(chip3.transform, "Mittag", font, Gestaltung.TextGedaempft, FontStyle.Normal);
            // Abschnitt Mond: Scheibe mit Phase, Name und zu-/abnehmend
            var chipMond = Abschnitt(banner.transform, true);
            var mondhalter = new GameObject("Mondbild", typeof(RectTransform)); mondhalter.transform.SetParent(chipMond.transform, false);
            var mle = mondhalter.AddComponent<LayoutElement>(); mle.preferredWidth = 22f; mle.preferredHeight = 22f;
            status.BannerMondSchatten = Mondbild(mondhalter.transform, Gestaltung.Hex(0x362c25));
            status.BannerMond = Schrift(chipMond.transform, "Halbmond", font, Gestaltung.Text, FontStyle.Bold);
            status.BannerMondZusatz = Schrift(chipMond.transform, "zunehmend", font, Gestaltung.TextGedaempft, FontStyle.Normal);
            // Abschnitt Wetter
            var chip4 = Abschnitt(banner.transform, true);
            status.BannerWetterPunkt = Piktogramm(chip4.transform, status.BildSonne);
            status.BannerWetter = Schrift(chip4.transform, "Klar", font, Gestaltung.Text, FontStyle.Bold);
            status.BannerWind = Schrift(chip4.transform, "", font, Gestaltung.TextGedaempft, FontStyle.Normal);
            // Abschnitt Temperatur
            var chip5 = Abschnitt(banner.transform, true);
            status.BannerTemperaturPunkt = Piktogramm(chip5.transform, Unterleiste("Feuer"));
            status.BannerTemperatur = Schrift(chip5.transform, "12 °C", font, Gestaltung.Text, FontStyle.Bold);
            status.BannerTemperaturWort = Schrift(chip5.transform, "mild", font, Gestaltung.TextGedaempft, FontStyle.Normal);
            chip1.SetActive(false);   // Mitgliederzahl im Banner ausgeblendet (auf Wunsch); bleibt für Mouse-over-Indizes und Tests erhalten
            status.BannerChips = new[] { chip1.GetComponent<RectTransform>(), chip2.GetComponent<RectTransform>(), chip3.GetComponent<RectTransform>(), chip4.GetComponent<RectTransform>(), chip5.GetComponent<RectTransform>(), chipMond.GetComponent<RectTransform>() };   // Reihenfolge = Bannerhinweis(i)

            // Tagesbahn am Fuß der Platte (0–24 Uhr): dunkle Rinne, Füllung bis jetzt, Sonne oder Mond an der Spitze
            var bahn = Unterleiste("Bahn", new Vector4(6f, 6f, 6f, 6f));
            var spur = Bild(banner.transform, "Fortschritt", Gestaltung.Hex(0x1d1714)); spur.sprite = bahn; spur.type = Image.Type.Sliced; spur.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var srt = spur.rectTransform; srt.anchorMin = new Vector2(0f, 0f); srt.anchorMax = new Vector2(1f, 0f); srt.pivot = new Vector2(0.5f, 0f);
            srt.offsetMin = new Vector2(24f, 19f); srt.offsetMax = new Vector2(-24f, 25f);
            status.BannerFortschritt = Bild(spur.transform, "Fuellung", Gestaltung.Ocker); status.BannerFortschritt.sprite = bahn; status.BannerFortschritt.type = Image.Type.Sliced;
            var frt = status.BannerFortschritt.rectTransform; frt.anchorMin = Vector2.zero; frt.anchorMax = new Vector2(0.5f, 1f); frt.offsetMin = frt.offsetMax = Vector2.zero;
            // Sonnenauf- und -untergang: Kreidestrich auf der Bahn, Uhrzeit darunter (Spielstatus setzt Lage und Text)
            status.BannerAufgang = Sonnenmarke(spur.transform, font, "Aufgang", TextAnchor.UpperRight);
            status.BannerUntergang = Sonnenmarke(spur.transform, font, "Untergang", TextAnchor.UpperLeft);
            // Gestirn auf der Bahn: Schein und Scheibe, folgt der Tageszeit
            var gestirn = new GameObject("Gestirn", typeof(RectTransform)); gestirn.transform.SetParent(spur.transform, false);
            var grt = (RectTransform)gestirn.transform; grt.anchorMin = grt.anchorMax = new Vector2(0.5f, 0.5f); grt.sizeDelta = new Vector2(22f, 22f);
            status.BannerSchein = Bild(gestirn.transform, "Schein", new Color(Gestaltung.Ocker.r, Gestaltung.Ocker.g, Gestaltung.Ocker.b, 0.55f)); status.BannerSchein.sprite = Unterleiste("Schein");
            var sch = status.BannerSchein.rectTransform; sch.anchorMin = sch.anchorMax = new Vector2(0.5f, 0.5f); sch.sizeDelta = new Vector2(40f, 40f);
            status.BannerSonne = Bild(gestirn.transform, "Scheibe", Gestaltung.Gold); status.BannerSonne.sprite = Kreis();
            var sre = status.BannerSonne.rectTransform; sre.anchorMin = Vector2.zero; sre.anchorMax = Vector2.one; sre.offsetMin = sre.offsetMax = Vector2.zero;
            // nachts steht statt der Sonne der Mond mit seiner Phase auf der Bahn
            var bahnmond = new GameObject("Mond", typeof(RectTransform)); bahnmond.transform.SetParent(gestirn.transform, false);
            var bmr = (RectTransform)bahnmond.transform; bmr.anchorMin = Vector2.zero; bmr.anchorMax = Vector2.one; bmr.offsetMin = bmr.offsetMax = Vector2.zero;
            status.BannerBahnMondSchatten = Mondbild(bahnmond.transform, Gestaltung.Hex(0x2c241f));
            status.BannerBahnMond = bahnmond;

            // Verzierung: der gemalte Holzrahmen aus gebundenen Ästen mit Feuersteinspitzen, wie beim Auswahlfenster (Seiten gekachelt, ragt 6 Einheiten hinaus)
            var holz = AuswahlBauer.HolzrahmenSprite();
            if (holz != null)
            {
                var hr = Bild(banner.transform, "Holzrahmen", Color.white); hr.sprite = holz; hr.type = Image.Type.Tiled; hr.fillCenter = false; hr.pixelsPerUnitMultiplier = 1.7f;
                hr.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                var hrt = hr.rectTransform; hrt.anchorMin = Vector2.zero; hrt.anchorMax = Vector2.one; hrt.offsetMin = new Vector2(-6f, -6f); hrt.offsetMax = new Vector2(6f, 6f);
                hr.transform.SetAsLastSibling();
            }
        }

        /// <summary>Mondscheibe in Kreide mit dunkler Schattenscheibe davor (maskiert), dazu ein blasser Kreidering, damit auch der Neumond zu sehen ist.
        /// Gibt den Schatten zurück; Spielstatus verschiebt ihn nach der Mondphase (wie Tagesverlauf.MondSchatten am Himmel).</summary>
        static RectTransform Mondbild(Transform eltern, Color schatten)
        {
            var ring = Bild(eltern, "Ring", new Color(Gestaltung.Kreide.r, Gestaltung.Kreide.g, Gestaltung.Kreide.b, 0.35f)); ring.sprite = Kreis();
            var rr = ring.rectTransform; rr.anchorMin = Vector2.zero; rr.anchorMax = Vector2.one; rr.offsetMin = new Vector2(-1.5f, -1.5f); rr.offsetMax = new Vector2(1.5f, 1.5f);
            var scheibe = Bild(eltern, "Scheibe", Gestaltung.Kreide); scheibe.sprite = Kreis();
            var sr = scheibe.rectTransform; sr.anchorMin = Vector2.zero; sr.anchorMax = Vector2.one; sr.offsetMin = sr.offsetMax = Vector2.zero;
            scheibe.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var sch = Bild(scheibe.transform, "Schatten", schatten); sch.sprite = Kreis();
            var r = sch.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            return r;
        }

        /// <summary>Ein Abschnitt des Felsbands: Piktogramm und Texte nebeneinander, links eine Steinfuge als Trenner (außer beim ersten).</summary>
        static GameObject Abschnitt(Transform eltern, bool fuge)
        {
            var go = new GameObject("Chip", typeof(RectTransform)); go.transform.SetParent(eltern, false);
            var cl = go.AddComponent<HorizontalLayoutGroup>(); cl.padding = new RectOffset(16, 16, 4, 4); cl.spacing = 8f; cl.childAlignment = TextAnchor.MiddleLeft;
            cl.childControlWidth = true; cl.childControlHeight = true; cl.childForceExpandWidth = false; cl.childForceExpandHeight = false;
            go.AddComponent<LayoutElement>().minHeight = 30f;
            if (fuge)
            {
                var f = Bild(go.transform, "Fuge", new Color(Gestaltung.Steinrand.r, Gestaltung.Steinrand.g, Gestaltung.Steinrand.b, 0.75f));
                f.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                var frt = f.rectTransform; frt.anchorMin = new Vector2(0f, 0.12f); frt.anchorMax = new Vector2(0f, 0.88f); frt.pivot = new Vector2(0.5f, 0.5f); frt.sizeDelta = new Vector2(2f, 0f); frt.anchoredPosition = Vector2.zero;
            }
            return go;
        }

        /// <summary>Ocker-Piktogramm im Stil der Höhlenmalerei (weiß gezeichnet, per Farbe getönt), 22 Einheiten.</summary>
        static Image Piktogramm(Transform eltern, Sprite bild)
        {
            var img = Bild(eltern, "Piktogramm", Gestaltung.Ocker); img.sprite = bild; img.preserveAspect = true;
            var le = img.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = 22f; le.preferredHeight = 22f;
            return img;
        }

        public const string UnterleisteOrdner = "Assets/Landschaft/UI/Unterleiste";

        /// <summary>Lädt ein Bild der unteren Leiste als Single-Sprite (mit Rand für Neun-Teilung, wenn angegeben).</summary>
        internal static Sprite Unterleiste(string name, Vector4 rand = default)
        {
            string pfad = $"{UnterleisteOrdner}/{name}.png";
            var ti = UnityEditor.AssetImporter.GetAtPath(pfad) as UnityEditor.TextureImporter;
            if (ti == null) { Debug.LogWarning("Bild der unteren Leiste fehlt: " + pfad); return null; }
            bool mip = rand == Vector4.zero;
            if (ti.textureType != UnityEditor.TextureImporterType.Sprite || ti.spriteImportMode != UnityEditor.SpriteImportMode.Single || ti.spriteBorder != rand || ti.mipmapEnabled != mip || !ti.alphaIsTransparency)
            { ti.textureType = UnityEditor.TextureImporterType.Sprite; ti.spriteImportMode = UnityEditor.SpriteImportMode.Single; ti.spriteBorder = rand; ti.mipmapEnabled = mip; ti.alphaIsTransparency = true; ti.SaveAndReimport(); }
            return UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(pfad);
        }

        static Text Sonnenmarke(Transform spur, Font font, string name, TextAnchor ausrichtung)
        {
            var marke = new GameObject(name, typeof(RectTransform)); marke.transform.SetParent(spur, false);
            var mrt = (RectTransform)marke.transform; mrt.anchorMin = new Vector2(0.25f, 0f); mrt.anchorMax = new Vector2(0.25f, 1f); mrt.pivot = new Vector2(0.5f, 0.5f);
            mrt.sizeDelta = new Vector2(2f, 4f); mrt.anchoredPosition = Vector2.zero;
            var strich = Bild(marke.transform, "Strich", Gestaltung.Kreide);
            var srt = strich.rectTransform; srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f); srt.sizeDelta = new Vector2(3f, 14f);
            var t = Schrift(marke.transform, "06:00", font, Gestaltung.TextGedaempft, FontStyle.Normal);
            t.alignment = ausrichtung == TextAnchor.UpperRight ? TextAnchor.LowerRight : TextAnchor.LowerLeft; var trt = t.rectTransform;
            trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 1f); trt.pivot = new Vector2(ausrichtung == TextAnchor.UpperRight ? 1f : 0f, 0f);   // über der Bahn, neben dem Strich
            trt.anchoredPosition = new Vector2(ausrichtung == TextAnchor.UpperRight ? -4f : 4f, 1f); trt.sizeDelta = new Vector2(120f, 13f);
            t.raycastTarget = false;
            return t;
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

        /// <summary>Gemalte Symbole (ElevenLabs, Tools/status-kacheln.py) je Lagerschlüssel; gehen den gerenderten Modellbildern vor.</summary>
        public const string GemaltOrdner = "Assets/Landschaft/UI/Status";

        /// <summary>Gemaltes Symbol für einen Schlüssel (Maenner, Holz, Speere …) als Sprite; null, wenn es fehlt.</summary>
        internal static Sprite Gemalt(string schluessel)
        {
            string pfad = $"{GemaltOrdner}/{schluessel}.png";
            var ti = UnityEditor.AssetImporter.GetAtPath(pfad) as UnityEditor.TextureImporter;
            if (ti == null) return null;
            if (ti.textureType != UnityEditor.TextureImporterType.Sprite || ti.spriteImportMode != UnityEditor.SpriteImportMode.Single || !ti.mipmapEnabled)
            { ti.textureType = UnityEditor.TextureImporterType.Sprite; ti.spriteImportMode = UnityEditor.SpriteImportMode.Single; ti.mipmapEnabled = true; ti.alphaIsTransparency = true; ti.SaveAndReimport(); }   // Single: sonst liefert Unity Teil-Sprites „…_0“
            return UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(pfad);
        }

        /// <summary>Symbol eines Postens ohne Modellliste (für andere Bauer): gemalt, sonst das schon gerenderte Modellbild.</summary>
        internal static Sprite SymbolFuer(string schluessel)
        {
            var g = Gemalt(schluessel); if (g != null) return g;
            foreach (var z in Zeilen) foreach (var p in z.posten)
                if (p.Schluessel == schluessel) return UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>($"{SymbolBilder.Ordner}/{p.Modell}.png");
            return null;
        }

        static Sprite Symbol(List<LandschaftSzene.Model> models, Posten p)
        {
            var gemalt = Gemalt(p.Schluessel); if (gemalt != null) return gemalt;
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

        internal static void Fuellen(RectTransform rt, float rand) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(rand, rand); rt.offsetMax = new Vector2(-rand, -rand); }

        internal static Image Bild(Transform eltern, string name, Color farbe)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(eltern, false);
            var img = go.AddComponent<Image>(); img.color = farbe; img.raycastTarget = false;
            return img;
        }

        /// <summary>Text in der einen Schriftgröße (<see cref="Gestaltung.Schrift"/>); Schriftmass hält sie zur Laufzeit auf dem Bildschirm gleich.
        /// Hervorhebung nur über Stil und Farbe.</summary>
        internal static Text Schrift(Transform eltern, string inhalt, Font font, Color farbe, FontStyle stil)
        {
            var go = new GameObject("Text", typeof(RectTransform)); go.transform.SetParent(eltern, false);
            var t = go.AddComponent<Text>();
            t.font = font; t.fontSize = Gestaltung.Schrift; t.fontStyle = stil; t.color = farbe; t.text = inhalt; t.raycastTarget = false;
            t.alignment = TextAnchor.MiddleLeft; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            var schatten = go.AddComponent<Shadow>(); schatten.effectColor = Gestaltung.Schatten; schatten.effectDistance = Gestaltung.SchattenVersatz;
            return t;
        }

        /// <summary>Text, der zur Grafik gehört (Tastenbuchstabe, Kompassplakette): feste Größe, Schriftmass lässt ihn aus.</summary>
        internal static Text SchriftFest(Transform eltern, string inhalt, Font font, int groesse, Color farbe, FontStyle stil)
        {
            var t = Schrift(eltern, inhalt, font, farbe, stil); t.fontSize = groesse; t.gameObject.AddComponent<Schriftfest>();
            return t;
        }
    }
}
