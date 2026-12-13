using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Landschaft
{
    /// <summary>
    /// Statusleiste am oberen Bildschirmrand: hält je Posten Zahl, Bilanz (Zuwachs oder Verbrauch der letzten
    /// Minute, grün oder rot) und einen Erklärtext. Fährt die Maus über einen Posten, erscheint darunter ein
    /// Hinweisfeld mit Erklärung, Quelle, Rezept und den aktuellen Zahlen. Die Oberfläche baut SpielstatusBauer.
    /// </summary>
    public sealed class Spielstatus : MonoBehaviour
    {
        public enum Warnung { Keine, Nahrung, Wasser, Holz }

        [Serializable]
        public struct Eintrag
        {
            public string Schluessel, Titel; public Text Zahl, Bilanz, Max; public RectTransform Feld, Balken; public Image BalkenFuellung;
            [TextArea(2, 8)] public string Hinweis; public Warnung Warnen;
        }
        public Eintrag[] Eintraege = Array.Empty<Eintrag>();
        public Canvas Leinwand;
        public RectTransform Hinweisfeld, Leiste;
        bool angepasst; float naturBreite, grundAbstand; HorizontalLayoutGroup reihe;
        [Header("Größe der Kopfleiste")]
        [Tooltip("Knopf oben rechts (gemaltes Steinrad), rechts an die Leiste angesetzt")] public RectTransform Einstellungen;
        [Tooltip("3D-Steinknopf darin: Körper (hebt sich, sinkt beim Drücken), Schlagschatten, Kantenlicht, Steinrad")] public RectTransform EinstellungsKoerper;
        public Image EinstellungsSchatten, EinstellungsKante, EinstellungsSymbol;
        public Sprite KanteOben, KanteGedrueckt;
        [Tooltip("Höhe der Leiste in Leinwandeinheiten beim Bau")] public float LeistenHoehe = 60f;
        [Tooltip("Die Leiste wird so groß, dass sie mit dem Knopf die Bildbreite füllt, aber höchstens dieser Anteil der Bildhöhe")] public float HoeheMax = 0.1f;
        public float SkalaMin = 0.4f;
        /// <summary>Vergrößerung der Kopfleiste gegenüber dem Bau (1 = so groß wie auf der 1600er Leinwand).</summary>
        public float Skala { get; private set; } = 1f;
        /// <summary>Lage des Steinknopfs: −1 gedrückt (oder Fenster offen), 0 ruhig, 1 Maus darüber (gehoben).</summary>
        public int KnopfLage { get; private set; }
        float knopfDruck; bool ueberKnopf;
        /// <summary>Klick auf den Einstellungsknopf oben rechts: öffnet und schließt das <see cref="Einstellungsfenster"/>.</summary>
        public static event Action EinstellungenGeklickt;
        public Text HinweisText;
        public Color Plus = Gestaltung.Plus, Minus = Gestaltung.Minus, Rot = Gestaltung.Warnung;
        [Tooltip("Füllbalken: grün bis 40 %, gelb bis 75 %, orange bis 100 %, rot voll")]
        public Color BalkenGruen = Gestaltung.BalkenGruen, BalkenGelb = Gestaltung.BalkenGelb, BalkenOrange = Gestaltung.BalkenOrange, BalkenRot = Gestaltung.BalkenRot;
        [Header("Stammesbanner unten mittig")]
        public Text BannerTemperatur, BannerTemperaturWort; public Image BannerTemperaturPunkt;
        [Tooltip("Chips des Banners für Mouse-over: Menschen, Jahreszeit, Uhr, Wetter, Temperatur")] public RectTransform[] BannerChips;
        public Text BannerName, BannerMenschen, BannerJahreszeit, BannerJahreszeitTag, BannerUhr, BannerPhase, BannerWetter, BannerWind; public Image BannerJahreszeitPunkt, BannerGestirn, BannerFortschritt, BannerWetterPunkt;
        [Tooltip("Uhrzeit von Sonnenauf- und -untergang unter dem Tagesstreifen; ihr Elternteil ist der Strich auf dem Streifen")] public Text BannerAufgang, BannerUntergang;
        [Tooltip("Felsband: Sonne bzw. Mond auf der Tagesbahn und ihr Schein")] public Image BannerSonne, BannerSchein;
        [Tooltip("Ocker-Piktogramme des Felsbands: Jahreszeiten (Spross, Blatt, Blatt, Flocke), Wetter nach Wetter.Art (Klar = Sonne/Mond), Schnee, Sonne, Mond")]
        public Sprite[] JahreszeitBilder = new Sprite[0], WetterBilder = new Sprite[0]; public Sprite BildSchnee, BildSonne, BildMond;
        [Tooltip("Mondabschnitt: Name der Phase, zu-/abnehmend, Schattenscheibe vor dem Mondbild")] public Text BannerMond, BannerMondZusatz; public RectTransform BannerMondSchatten;
        [Tooltip("Mond mit Phase auf der Tagesbahn (nachts statt der Sonne) und seine Schattenscheibe")] public GameObject BannerBahnMond; public RectTransform BannerBahnMondSchatten;
        public Color[] JahreszeitFarben = { new Color(0.55f, 0.85f, 0.4f), new Color(0.95f, 0.8f, 0.3f), new Color(0.9f, 0.55f, 0.25f), new Color(0.9f, 0.93f, 1f) };
        static readonly string[] JahreszeitNamen = { "Frühling", "Sommer", "Herbst", "Winter" };

        [Tooltip("Ändert sich ein Bestand, springt die Bilanz (+6) groß auf und schrumpft in PulsDauer s auf ihre Größe")]
        public float PulsDauer = Gestaltung.Puls, PulsGroesse = Gestaltung.PulsGroesse;

        Stamm stamm; Handwerker[] handwerker; float takt; int gezeigt = -1;
        int[] alteWerte = Array.Empty<int>(); float[] puls = Array.Empty<float>();

        void Start()
        {
            stamm = Stamm.Aktiv ?? FindAnyObjectByType<Stamm>();
            if (stamm != null) stamm.Geaendert += Aktualisiere;
            handwerker = FindObjectsByType<Handwerker>();
            if (Hinweisfeld != null) Hinweisfeld.gameObject.SetActive(false);
            Aktualisiere();
        }

        void OnDestroy() { if (stamm != null) stamm.Geaendert -= Aktualisiere; }

        /// <summary>Nach dem ersten Layout: Gruppentitel bekommen ihre Breite, und die Leinwand wird so skaliert, dass alles in eine Zeile passt.</summary>
        void Anpassen()
        {
            if (angepasst || Leiste == null || Leinwand == null) return;
            angepasst = true;
            foreach (Transform c in Leiste)
            {
                var t = c.GetComponent<Text>(); var le = c.GetComponent<LayoutElement>();
                if (t != null && le != null) le.minWidth = Mathf.Ceil(t.preferredWidth) + 3f;
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(Leiste);
            reihe = Leiste.GetComponent<HorizontalLayoutGroup>(); grundAbstand = reihe != null ? reihe.spacing : 0f;
            naturBreite = LayoutUtility.GetPreferredWidth(Leiste);   // die Leiste wächst danach in Einpassen() mit der Bildbreite
        }

        /// <summary>Kopfleiste und Einstellungsknopf füllen zusammen die Bildbreite; die Symbole wachsen und schrumpfen mit,
        /// aber die Leiste wird nie höher als HoeheMax der Bildhöhe (sehr breite, flache Fenster) und nie kleiner als SkalaMin.</summary>
        void Einpassen()
        {
            if (Leiste == null || Leinwand == null || naturBreite <= 0f) return;
            var bild = Leinwand.pixelRect;   // im Editor weicht Screen.height von der Spielansicht ab
            float sf = Mathf.Max(0.01f, Leinwand.scaleFactor), breite = bild.width / sf, h = LeistenHoehe;
            float knopf = Einstellungen != null ? h : 0f;
            float k = breite / (naturBreite + knopf);
            k = Mathf.Max(SkalaMin, Mathf.Min(k, HoeheMax * bild.height / (h * sf)));
            Skala = k;
            Leiste.anchorMin = Leiste.anchorMax = Leiste.pivot = new Vector2(0f, 1f);
            Leiste.anchoredPosition = Vector2.zero; Leiste.localScale = new Vector3(k, k, 1f);
            Leiste.sizeDelta = new Vector2(breite / k - knopf, h);
            if (reihe != null)
            {   // bremst die Höhe (sehr breites Fenster), verteilt sich der übrige Platz gleichmäßig zwischen die Posten statt als Lücke vor dem Knopf
                int n = 0; foreach (Transform c in Leiste) if (c.gameObject.activeSelf) n++;
                float rest = Leiste.sizeDelta.x - naturBreite;
                float abstand = grundAbstand + (n > 1 && rest > 0f ? rest / (n - 1) : 0f);
                if (!Mathf.Approximately(reihe.spacing, abstand)) reihe.spacing = abstand;
            }
            if (Einstellungen == null) return;
            Einstellungen.anchorMin = Einstellungen.anchorMax = Einstellungen.pivot = Vector2.one;
            Einstellungen.anchoredPosition = Vector2.zero; Einstellungen.sizeDelta = new Vector2(knopf, h); Einstellungen.localScale = new Vector3(k, k, 1f);
        }

        static void Sonnenmarke(Text t, float stunde, string vor)
        {
            if (t == null) return;
            var rt = (RectTransform)t.transform.parent; float x = Mathf.Repeat(stunde, 24f) / 24f;
            rt.anchorMin = new Vector2(x, 0f); rt.anchorMax = new Vector2(x, 1f);
            int min = Mathf.RoundToInt(Mathf.Repeat(stunde, 24f) * 60f) % (24 * 60);
            string text = vor + (min / 60).ToString("00") + ":" + (min % 60).ToString("00");
            if (t.text != text) t.text = text;
        }

        /// <summary>Bilanz-Puls: von PulsGroesse mit Nachfedern auf 1 (links verankert, damit die Zahl nicht wandert).</summary>
        void Pulse()
        {
            for (int i = 0; i < puls.Length && i < Eintraege.Length; i++)
            {
                var t = Eintraege[i].Bilanz; if (t == null) continue;
                var rt = t.rectTransform;
                if (puls[i] <= 0f) { if (rt.localScale.x != 1f) rt.localScale = Vector3.one; continue; }
                puls[i] = Mathf.Max(0f, puls[i] - Time.unscaledDeltaTime);
                float u = 1f - puls[i] / Mathf.Max(0.01f, PulsDauer);              // 0 → 1
                float k = 1f - Mathf.Pow(1f - u, 3f);                               // schnell klein, dann sanft
                float f = Mathf.LerpUnclamped(PulsGroesse, 1f, k) - Mathf.Sin(u * Mathf.PI) * 0.12f * (1f - u);
                if (rt.pivot.x != 0f) rt.pivot = new Vector2(0f, 0.5f);
                rt.localScale = new Vector3(f, f, 1f);
            }
        }

        /// <summary>Für Tests: läuft gerade ein Bilanz-Puls bei diesem Posten?</summary>
        public bool Pulsiert(string schluessel)
        {
            for (int i = 0; i < Eintraege.Length && i < puls.Length; i++) if (Eintraege[i].Schluessel == schluessel) return puls[i] > 0f;
            return false;
        }

        void Update()
        {
            Pulse();
            Anpassen();
            Einpassen();
            if ((takt += Time.deltaTime) > 1f) { takt = 0f; Aktualisiere(); }   // Bilanz altert auch ohne neue Ereignisse
            Hinweis();
            KnopfZeigen();
        }

        /// <summary>Steinknopf wie die Strategieknöpfe: gehoben unter der Maus, eingedrückt beim Klick und solange das Fenster offen ist;
        /// das Steinrad dreht sich dann ein Stück.</summary>
        void KnopfZeigen()
        {
            if (EinstellungsKoerper == null) return;
            if (knopfDruck > 0f) knopfDruck -= Time.unscaledDeltaTime;
            int lage = knopfDruck > 0f || Einstellungsfenster.Offen ? -1 : ueberKnopf ? 1 : 0; KnopfLage = lage;
            float f = 1f - Mathf.Exp(-25f * Time.unscaledDeltaTime);
            EinstellungsKoerper.anchoredPosition = Vector2.Lerp(EinstellungsKoerper.anchoredPosition, new Vector2(0f, lage < 0 ? -3f : lage > 0 ? 1.5f : 0f), f);
            EinstellungsKoerper.localScale = Vector3.one * (lage > 0 ? 1.04f : 1f);
            if (EinstellungsSchatten != null)
            {
                EinstellungsSchatten.rectTransform.anchoredPosition = new Vector2(1.5f, lage < 0 ? -2f : lage > 0 ? -7f : -5f);
                EinstellungsSchatten.color = new Color(0f, 0f, 0f, lage < 0 ? 0.3f : lage > 0 ? 0.62f : 0.55f);
            }
            if (EinstellungsKante != null) { var g = lage < 0 ? KanteGedrueckt : KanteOben; if (g != null && EinstellungsKante.sprite != g) EinstellungsKante.sprite = g; }
            if (EinstellungsSymbol != null)
            {
                EinstellungsSymbol.color = lage < 0 ? new Color(0.84f, 0.84f, 0.84f) : lage > 0 ? Color.white : new Color(0.94f, 0.94f, 0.94f);
                float soll = Einstellungsfenster.Offen ? -45f : 0f, ist = EinstellungsSymbol.rectTransform.localEulerAngles.z;
                EinstellungsSymbol.rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.LerpAngle(ist, soll, 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime)));
            }
        }

        public void Aktualisiere()
        {
            if (alteWerte.Length != Eintraege.Length)
            {
                alteWerte = new int[Eintraege.Length]; puls = new float[Eintraege.Length];
                for (int i = 0; i < alteWerte.Length; i++) alteWerte[i] = int.MinValue;
            }
            for (int i = 0; i < Eintraege.Length; i++)
            {
                var e = Eintraege[i];
                int wert = stamm != null ? stamm.Wert(e.Schluessel) : 0;
                bool neu = alteWerte[i] != int.MinValue && alteWerte[i] != wert; alteWerte[i] = wert;
                if (e.Zahl != null)
                {
                    e.Zahl.text = wert.ToString();
                    bool warnt = stamm != null && (e.Warnen == Warnung.Nahrung && stamm.Hunger || e.Warnen == Warnung.Wasser && stamm.Durst || e.Warnen == Warnung.Holz && wert == 0);
                    e.Zahl.color = warnt ? Rot : Color.white;
                }
                if (e.Bilanz != null)
                {
                    int b = stamm != null ? stamm.Bilanz(e.Schluessel) : 0;
                    e.Bilanz.text = b > 0 ? "+" + b : b < 0 ? "−" + (-b) : "";
                    e.Bilanz.color = b >= 0 ? Plus : Minus;
                    if (neu && b != 0) puls[i] = PulsDauer;   // neuer Zugang oder Verbrauch: Bilanz springt auf
                }
                int grenze = stamm != null ? stamm.Obergrenze(e.Schluessel) : 0;
                if (e.Max != null) e.Max.text = grenze > 0 ? "/" + grenze : "";
                if (e.BalkenFuellung != null && e.Balken != null)
                {
                    float anteil = grenze > 0 ? Mathf.Clamp01(wert / (float)grenze) : 0f;
                    e.Balken.gameObject.SetActive(grenze > 0);
                    var rt = e.BalkenFuellung.rectTransform; rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(anteil, 1f); rt.offsetMin = rt.offsetMax = Vector2.zero;
                    e.BalkenFuellung.color = anteil >= 1f ? BalkenRot : anteil >= 0.75f ? BalkenOrange : anteil >= 0.4f ? BalkenGelb : BalkenGruen;
                }
            }
            Banner();
            if (gezeigt >= 1000 && gezeigt < 2000) HinweisText.text = Bannerhinweis(gezeigt - 1000);   // Banner-Chip unter der Maus
            else if (gezeigt >= 0 && gezeigt < Eintraege.Length) HinweisText.text = Hinweistext(gezeigt);
        }

        void Hinweis()
        {
            if (Hinweisfeld == null || HinweisText == null) return;
            var maus = Mouse.current; if (maus == null) { ueberKnopf = false; Verstecke(); return; }
            Vector2 pos = maus.position.ReadValue();
            var cam = Leinwand != null && Leinwand.renderMode != RenderMode.ScreenSpaceOverlay ? Leinwand.worldCamera : null;
            int treffer = -1;
            for (int i = 0; i < Eintraege.Length && treffer < 0; i++)
                if (Eintraege[i].Feld != null && RectTransformUtility.RectangleContainsScreenPoint(Eintraege[i].Feld, pos, cam)) treffer = i;
            if (treffer < 0 && BannerChips != null)
                for (int i = 0; i < BannerChips.Length && treffer < 0; i++)
                    if (BannerChips[i] != null && BannerChips[i].gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(BannerChips[i], pos, cam)) treffer = 1000 + i;
            if (treffer < 0 && Einstellungen != null && Einstellungen.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(Einstellungen, pos, cam)) treffer = 2000;
            ueberKnopf = treffer == 2000;
            if (treffer < 0) { Verstecke(); return; }
            if (treffer == 2000)
            {   // Einstellungsknopf oben rechts: Hinweis darunter, rechtsbündig
                if (maus.leftButton.wasPressedThisFrame) { knopfDruck = 0.14f; EinstellungenGeklickt?.Invoke(); }
                if (treffer != gezeigt) { gezeigt = treffer; Hinweisfeld.gameObject.SetActive(true); }
                HinweisText.text = Einstellungshinweis;
                LayoutRebuilder.ForceRebuildLayoutImmediate(Hinweisfeld);
                var ek = new Vector3[4]; Einstellungen.GetWorldCorners(ek);
                float esk = Leinwand != null ? Leinwand.scaleFactor : 1f;
                var eq = ek[0]; eq.y -= 6f * esk; eq.x = Screen.width - 8f - Hinweisfeld.rect.width * esk;
                Hinweisfeld.position = eq; return;
            }
            if (treffer >= 1000)
            {   // unteres Banner: Hinweis über dem Chip
                if (treffer != gezeigt) { gezeigt = treffer; Hinweisfeld.gameObject.SetActive(true); }
                HinweisText.text = Bannerhinweis(treffer - 1000);
                LayoutRebuilder.ForceRebuildLayoutImmediate(Hinweisfeld);
                var eck = new Vector3[4]; BannerChips[treffer - 1000].GetWorldCorners(eck);
                float sk = Leinwand != null ? Leinwand.scaleFactor : 1f;
                var q = eck[1]; q.y += (6f + Hinweisfeld.rect.height) * sk;
                float br = Hinweisfeld.rect.width * sk; if (q.x + br > Screen.width - 8f) q.x = Screen.width - 8f - br;
                Hinweisfeld.position = q; return;
            }
            if (maus.leftButton.wasPressedThisFrame)
            {   // Schnellauswahl per Klick auf das Symbol: wie die Tasten 2, 3, 4
                var aw = UnityEngine.Object.FindFirstObjectByType<Auswahl>(); string k = Eintraege[treffer].Schluessel;
                int gruppe = k == "Maenner" ? 2 : k == "Frauen" ? 3 : k == "Kinder" ? 4 : 0;
                if (aw != null && gruppe > 0) aw.WaehleGruppe(gruppe);
                var sp = gruppe == 0 ? Speicher.Fuer(k) : null;
                if (aw != null && sp != null)
                {   // Rohstoff: seinen Speicher im Lager wählen und die Kamera hinfahren
                    aw.WaehleObjekt(sp.transform);
                    var kam = Camera.main != null ? Camera.main.GetComponent<Spielkamera>() : null; if (kam != null) kam.Ziel = sp.transform.position;
                }
            }
            if (treffer != gezeigt)
            {
                gezeigt = treffer;
                Hinweisfeld.gameObject.SetActive(true);
                HinweisText.text = Hinweistext(treffer);
                LayoutRebuilder.ForceRebuildLayoutImmediate(Hinweisfeld);
            }
            // unter dem Posten, aber nicht über den rechten Rand hinaus
            var ecken = new Vector3[4]; Eintraege[treffer].Feld.GetWorldCorners(ecken);
            float skala = Leinwand != null ? Leinwand.scaleFactor : 1f;
            var p = ecken[0]; p.y -= 6f * skala;
            float breite = Hinweisfeld.rect.width * skala;
            if (p.x + breite > Screen.width - 8f) p.x = Screen.width - 8f - breite;
            Hinweisfeld.position = p;
        }

        public const string Einstellungshinweis = "<b>Einstellungen</b>\nLautstärke von Umgebung, Wetter, Tierrufen, Donner und Auswahllauten. Klick öffnet und schließt das Fenster.";

        void Verstecke() { if (gezeigt >= 0) { gezeigt = -1; Hinweisfeld.gameObject.SetActive(false); } }

        /// <summary>Banner unten mittig (Felsband): Stammname, Jahreszeit, Uhrzeit mit Tagesphase, Wetter, Temperatur je mit Ocker-Piktogramm; Tagesbahn mit wanderndem Gestirn.</summary>
        void Banner()
        {
            if (BannerName != null && stamm != null) BannerName.text = "Stamm " + stamm.Name;
            if (BannerMenschen != null && stamm != null) BannerMenschen.text = (stamm.Erwachsene + stamm.Kinder).ToString();
            var jahr = Jahresverlauf.Aktiv; var tag = Tagesverlauf.Aktiv;
            if (jahr != null)
            {
                int j = Mathf.Clamp(jahr.Jahreszeit, 0, 3);
                if (BannerJahreszeit != null) BannerJahreszeit.text = JahreszeitNamen[j];
                if (BannerJahreszeitTag != null) BannerJahreszeitTag.text = (j + 1) + "/4";   // wie im Webspiel: Jahreszeit 1 bis 4
                if (BannerJahreszeitPunkt != null)
                {
                    if (j < JahreszeitBilder.Length && JahreszeitBilder[j] != null) { BannerJahreszeitPunkt.sprite = JahreszeitBilder[j]; BannerJahreszeitPunkt.color = j == 2 ? Gestaltung.Roetel : j == 3 ? Gestaltung.Kreide : Gestaltung.Ocker; }
                    else BannerJahreszeitPunkt.color = JahreszeitFarben[j];
                }
            }
            if (tag != null)
            {
                float h = tag.Zeit * 24f; int st = Mathf.FloorToInt(h) % 24, mi = Mathf.FloorToInt((h - Mathf.Floor(h)) * 60f);
                if (BannerUhr != null) BannerUhr.text = st.ToString("00") + ":" + mi.ToString("00");
                string phase = tag.Zeit < 0.2f ? "Nacht" : tag.Zeit < 0.3f ? "Morgen" : tag.Zeit < 0.45f ? "Vormittag" : tag.Zeit < 0.55f ? "Mittag" : tag.Zeit < 0.7f ? "Nachmittag" : tag.Zeit < 0.8f ? "Abend" : "Nacht";
                if (BannerPhase != null) BannerPhase.text = phase;
                bool hell = tag.Tageslicht > 0.3f;
                if (BannerGestirn != null)
                {
                    var bild = hell ? BildSonne : BildMond;
                    if (bild != null) { BannerGestirn.sprite = bild; BannerGestirn.color = hell ? Gestaltung.Ocker : Gestaltung.Kreide; }
                    else BannerGestirn.color = hell ? new Color(1f, 0.85f, 0.3f) : new Color(0.85f, 0.88f, 0.95f);
                }
                if (BannerFortschritt != null)
                {
                    var rt = BannerFortschritt.rectTransform; rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(tag.Zeit, 1f); rt.offsetMin = rt.offsetMax = Vector2.zero;
                    if (BannerSonne != null) BannerFortschritt.color = hell ? Gestaltung.Ocker : Color.Lerp(Gestaltung.TextGedaempft, Gestaltung.Kreide, 0.5f);   // Felsband: Ocker am Tag, Kreide nachts
                }
                if (BannerSonne != null)
                {   // Gestirn wandert auf der Bahn: Sonne gold mit Ockerschein, Mond in Kreide
                    var g = (RectTransform)BannerSonne.transform.parent; g.anchorMin = g.anchorMax = new Vector2(tag.Zeit, 0.5f); g.anchoredPosition = Vector2.zero;
                    BannerSonne.color = hell ? Gestaltung.Gold : Gestaltung.Kreide;
                    if (BannerBahnMond != null) { BannerSonne.enabled = hell; if (BannerBahnMond.activeSelf == hell) BannerBahnMond.SetActive(!hell); }
                    if (BannerSchein != null) { var c = hell ? Gestaltung.Ocker : Color.white; c.a = hell ? 0.55f : 0.3f; BannerSchein.color = c; }
                }
                {   // Sonnenauf- und -untergang am Streifen (der Streifen zeigt 0–24 Uhr)
                    float auf = 12f - tag.Tageslaenge * 0.5f, unter = 12f + tag.Tageslaenge * 0.5f;
                    Sonnenmarke(BannerAufgang, auf, "Aufgang "); Sonnenmarke(BannerUntergang, unter, "Untergang ");
                }
            }
            if (tag != null)
            {   // Mond: Phase als Name und als Schattenscheibe, im Abschnitt und auf der Bahn
                string zusatz; string name = Mondname(tag.Mondphase, out zusatz);
                if (BannerMond != null && BannerMond.text != name) BannerMond.text = name;
                if (BannerMondZusatz != null && BannerMondZusatz.text != zusatz) BannerMondZusatz.text = zusatz;
                Mondschatten(BannerMondSchatten, tag.Mondphase); Mondschatten(BannerBahnMondSchatten, tag.Mondphase);
            }
            var w = Wetter.Aktiv;
            if (w != null && BannerWetter != null)
            {
                string name; Color farbe;
                bool schnee = w.Schnee && w.Niederschlag > 0.05f;
                switch (w.Zustand)
                {
                    case Wetter.Art.Sturm: name = schnee ? "Schneesturm" : "Sturm"; farbe = new Color(0.75f, 0.55f, 0.95f); break;
                    case Wetter.Art.Gewitter: name = "Gewitter"; farbe = new Color(0.98f, 0.85f, 0.35f); break;
                    case Wetter.Art.Regen: name = schnee ? "Schnee" : "Regen"; farbe = schnee ? new Color(0.92f, 0.95f, 1f) : new Color(0.4f, 0.6f, 0.95f); break;
                    case Wetter.Art.Wind: name = "Wind"; farbe = new Color(0.6f, 0.85f, 0.8f); break;
                    case Wetter.Art.Wolkig: name = "Wolkig"; farbe = new Color(0.8f, 0.8f, 0.8f); break;
                    default: name = "Klar"; farbe = new Color(1f, 0.85f, 0.3f); break;
                }
                BannerWetter.text = name;
                if (BannerWetterPunkt != null)
                {
                    int a = (int)w.Zustand; bool hellJetzt = tag == null || tag.Tageslicht > 0.3f;
                    Sprite bild = schnee && BildSchnee != null ? BildSchnee : a < WetterBilder.Length && WetterBilder[a] != null ? WetterBilder[a] : (WetterBilder.Length > 0 ? (hellJetzt ? BildSonne : BildMond) : null);
                    if (bild != null) { BannerWetterPunkt.sprite = bild; BannerWetterPunkt.color = schnee || (!hellJetzt && a == 0) ? Gestaltung.Kreide : Gestaltung.Ocker; }
                    else BannerWetterPunkt.color = farbe;
                }
                if (BannerWind != null) BannerWind.text = w.Windstaerke > 0.05f ? "Wind " + Mathf.RoundToInt(w.Windstaerke * 100f) + " %" : "";
            }
            if (w != null && BannerTemperatur != null)
            {
                int grad = Mathf.RoundToInt(w.Temperatur);
                BannerTemperatur.text = (grad < 0 ? "−" + (-grad) : grad.ToString()) + " °C";
                if (BannerTemperaturWort != null) BannerTemperaturWort.text = w.Temperaturwort;
                if (BannerTemperaturPunkt != null)
                {
                    if (BannerSonne != null)
                    {   // Felsband: Feuer in Ocker, bei Kälte (unter 5 °C) warnt Rötel, die Zahl in Minus-Rot
                        bool kalt = grad < 5; BannerTemperaturPunkt.color = kalt ? Gestaltung.Roetel : Gestaltung.Ocker;
                        BannerTemperatur.color = kalt ? Gestaltung.Minus : Gestaltung.Text;
                    }
                    else BannerTemperaturPunkt.color = grad < 0 ? new Color(0.6f, 0.8f, 1f) : grad < 10 ? new Color(0.7f, 0.9f, 0.9f) : grad < 20 ? new Color(0.95f, 0.85f, 0.4f) : new Color(1f, 0.55f, 0.3f);
                }
            }
        }

        /// <summary>Beleuchteter Anteil der Mondscheibe: 0 Neumond, 1 Vollmond (wie Tagesverlauf).</summary>
        public static float Mondlicht(float phase) => (1f - Mathf.Cos(phase * Mathf.PI * 2f)) * 0.5f;

        /// <summary>Name der Mondphase und ob er zu- oder abnimmt (0 Neumond, 0,25 zunehmender Halbmond, 0,5 Vollmond, 0,75 abnehmender Halbmond).</summary>
        public static string Mondname(float phase, out string zusatz)
        {
            phase = Mathf.Repeat(phase, 1f); float f = Mondlicht(phase);
            zusatz = f < 0.03f || f > 0.97f ? "" : phase < 0.5f ? "zunehmend" : "abnehmend";
            if (f < 0.03f) return "Neumond";
            if (f > 0.97f) return "Vollmond";
            if (Mathf.Abs(f - 0.5f) < 0.12f) return "Halbmond";
            return f < 0.5f ? "Sichel" : "Dreiviertelmond";
        }

        /// <summary>Schiebt die Schattenscheibe vor dem Mondbild nach der Phase: zunehmend nach links (rechts hell), abnehmend nach rechts; bei Vollmond ganz hinaus.</summary>
        static void Mondschatten(RectTransform schatten, float phase)
        {
            if (schatten == null) return;
            float breite = ((RectTransform)schatten.parent).rect.width; phase = Mathf.Repeat(phase, 1f);
            schatten.anchoredPosition = new Vector2((phase < 0.5f ? -1f : 1f) * breite * Mondlicht(phase), 0f);
        }

        /// <summary>Mouse-over-Text für die Chips des unteren Banners.</summary>
        string Bannerhinweis(int i)
        {
            var jahr = Jahresverlauf.Aktiv; var tag = Tagesverlauf.Aktiv; var w = Wetter.Aktiv;
            switch (i)
            {
                case 0: return $"<b>Stamm</b>   {(stamm != null ? stamm.Erwachsene + stamm.Kinder : 0)} Mitglieder: {(stamm != null ? stamm.Erwachsene : 0)} Erwachsene, {(stamm != null ? stamm.Kinder : 0)} Kinder\nKlick auf Männer, Frauen oder Kinder in der oberen Leiste wählt die Gruppe; Tasten 1–4.{Zusammenhaltszeile()}";
                case 1:
                {
                    int j = jahr != null ? Mathf.Clamp(jahr.Jahreszeit, 0, 3) : 0; float f = jahr != null ? jahr.Fortschritt : 0f;
                    string[] folgen = { "Beeren wachsen noch nicht nach; Tag 12 h", "Beeren wachsen nach, Tag bis 16 h, warm", "Beeren wachsen nach, Laub färbt sich, Tag 12 h", "See zugefroren, Schnee, Tag 8 h, kein Nachwuchs, Nächte lang und sehr kalt" };
                    return $"<b>{JahreszeitNamen[j]}</b>   Jahreszeit {j + 1} von 4, zu {Mathf.RoundToInt(f * 100f)} % vorbei{(jahr != null ? ", je " + Mathf.RoundToInt(jahr.JahreszeitDauer / 60f) + " min" : "")}\n{folgen[j]}";
                }
                case 2:
                {
                    if (tag == null) return "<b>Uhrzeit</b>";
                    float h = tag.Zeit * 24f; int st = Mathf.FloorToInt(h) % 24, mi = Mathf.FloorToInt((h - Mathf.Floor(h)) * 60f);
                    float auf = 12f - tag.Tageslaenge * 0.5f, unter = 12f + tag.Tageslaenge * 0.5f;
                    return $"<b>{st:00}:{mi:00}</b>   Tag {Mathf.RoundToInt(tag.TagDauer / 60f)} min; Sonnenaufgang {Mathf.FloorToInt(auf)}:{Mathf.RoundToInt((auf - Mathf.Floor(auf)) * 60f):00}, Untergang {Mathf.FloorToInt(unter)}:{Mathf.RoundToInt((unter - Mathf.Floor(unter)) * 60f):00}; Tageslicht {Mathf.RoundToInt(tag.Tageslicht * 100f)} %\nNacht: Menschen schlafen (Kinder ab der Abenddämmerung), zwei Erwachsene halten Wache am Feuer; Fackeln brennen und verbrauchen Holz. Der Balken unten zeigt den Tagesfortschritt.";
                }
                case 3:
                {
                    if (w == null) return "<b>Wetter</b>";
                    string wirkung = w.Zustand == Wetter.Art.Gewitter ? "Gewitter: Starkregen, Blitze schlagen in der Ferne ein, Donner rollt nach (je weiter, desto später)." : w.Zustand == Wetter.Art.Sturm ? "Sturm: Bäume biegen sich, Wetterleuchten, kein Regenbogen; Tiere drängen sich." : w.Zustand == Wetter.Art.Regen ? (w.Schnee ? "Schnee: Schneedecke, kalt." : "Regen: bei Sonne Regenbogen; Boden dunkler.") : w.Zustand == Wetter.Art.Wind ? "Wind: Wolken ziehen schnell, Rauch und Flammen neigen sich." : w.Zustand == Wetter.Art.Wolkig ? "Wolkig: weniger Licht, kühler." : "Klar: volle Sonne, warm; nachts Sterne und Mond.";
                    return $"<b>{BannerWetter.text}</b>   Wind {Mathf.RoundToInt(w.Windstaerke * 100f)} %, Bewölkung {Mathf.RoundToInt(w.Truebung * 100f)} %, Niederschlag {Mathf.RoundToInt(w.Niederschlag * 100f)} %\n{wirkung} Das Wetter wechselt alle {Mathf.RoundToInt(w.DauerMin / 60f)}–{Mathf.RoundToInt(w.DauerMax / 60f)} min.";
                }
                case 5:
                {
                    if (tag == null) return "<b>Mond</b>";
                    string zusatz; string name = Mondname(tag.Mondphase, out zusatz);
                    float bisVoll = Mathf.Repeat(0.5f - tag.Mondphase, 1f) * tag.Mondmonat;
                    return $"<b>{name}</b>   {zusatz}{(zusatz != "" ? ", " : "")}{Mathf.RoundToInt(Mondlicht(tag.Mondphase) * 100f)} % beleuchtet; Vollmond {(bisVoll < 0.5f ? "jetzt" : "in " + Mathf.RoundToInt(bisVoll) + " Tagen")}, Umlauf {tag.Mondmonat:0.#} Tage.\nDer Mond steht der Sonne gegenüber: er geht auf, wenn sie untergeht. Je voller, desto heller die Nacht (Vollmond knapp doppelt so hell wie Neumond).";
                }
                case 4:
                {
                    if (w == null) return "<b>Temperatur</b>";
                    return $"<b>{BannerTemperatur.text}</b>   {w.Temperaturwort}\nJahreszeit (Winter −6 … Sommer +21 °C), Tageszeit (±4 °C, kältester Punkt gegen 3 Uhr, wärmster gegen 15 Uhr), Sonne bis +2, Wolken −3, Niederschlag −2, Wind bis −4 °C.";
                }
            }
            return "";
        }

        /// <summary>Namen derer, die hungern (Energie leer) bzw. kein Wasser mehr haben.</summary>
        static string Hungernde(bool essen)
        {
            var namen = new System.Collections.Generic.List<string>();
            foreach (var k in Koerper.Alle) if (k != null && !k.Tot && (essen ? k.Hungert : k.Wasser <= 0f)) namen.Add(Person.NameVon(k));
            return namen.Count == 0 ? "niemand" : string.Join(", ", namen);
        }

        string Hinweistext(int i)
        {
            var e = Eintraege[i];
            int wert = stamm != null ? stamm.Wert(e.Schluessel) : 0, b = stamm != null ? stamm.Bilanz(e.Schluessel) : 0;
            string bilanz = b > 0 ? "+" + b : b < 0 ? "−" + (-b) : "±0";
            int grenze = stamm != null ? stamm.Obergrenze(e.Schluessel) : 0;
            string t = $"<b>{e.Titel}</b>   Bestand {wert}{(grenze > 0 ? " / " + grenze : "")}   letzte Minute {bilanz}\n{e.Hinweis}";
            if (grenze > 0 && wert >= grenze) t += "\n<color=#ffb347>Vorrat voll: mehr passt nicht ins Lager, Überschuss verfällt.</color>";
            { var lager = Speicher.Fuer(e.Schluessel); if (lager != null) t += "\n<color=#c8b48a>Lager: " + lager.Titel + " (Klick zeigt es)</color>"; }
            if (stamm != null)
            {
                float kcal = Ernaehrung.Kcal(e.Schluessel);
                if (kcal > 0f)
                {   // Brennwert und Reichweite aller Lebensmittel
                    string portion = ""; foreach (var sp in Ernaehrung.Speisen) if (sp.Schluessel == e.Schluessel) portion = sp.Portion;
                    float vorrat = stamm.VorratKcal(), bedarf = Wirtschaft.BedarfStamm();
                    t += $"\n1 Einheit = {portion}, {Auswahl.Zahl(kcal)} kcal. Alle Lebensmittel: {Auswahl.Zahl(vorrat)} kcal, der Stamm braucht {Auswahl.Zahl(bedarf)} kcal am Tag"
                       + (bedarf > 0f ? $", reicht {(vorrat / bedarf).ToString("0.0", System.Globalization.CultureInfo.GetCultureInfo("de-DE"))} Tage." : ".");
                }
                if (e.Schluessel == "Wasser") t += $"\n1 Einheit = 1 l. Der Stamm trinkt rund {Mathf.RoundToInt(Wirtschaft.BedarfStamm() * Ernaehrung.MlJeKcal / 1000f)} l am Tag (1 ml je kcal).";
                if (e.Warnen == Warnung.Nahrung && stamm.Hunger) t += "\n<color=#ff5a4c>Hunger: " + Hungernde(true) + " zehren von der Reserve.</color>";
                if (e.Warnen == Warnung.Wasser && stamm.Durst) t += "\n<color=#ff5a4c>Durst: " + Hungernde(false) + " haben kein Wasser mehr.</color>";
                if (e.Warnen == Warnung.Holz && wert == 0) t += "\n<color=#ff5a4c>Kein Holz: das Feuer sinkt zu Glut zusammen.</color>";
            }
            var r = Rezepte.Fuer(e.Schluessel);
            if (r != null && handwerker != null)
                foreach (var h in handwerker) if (h != null && h.Aktuell == r.Name) t += $"\n<color=#8ee87a>{Person.NameVon(h)} stellt gerade her: {r.Name}</color>";
            if (e.Schluessel == "Maenner" || e.Schluessel == "Frauen" || e.Schluessel == "Kinder")
            {   // Namen der Mitglieder dieser Gruppe
                t += Zusammenhaltszeile();
                var namen = new System.Collections.Generic.List<string>();
                foreach (var p in FindObjectsByType<Person>(FindObjectsSortMode.None)) if (p.Gruppe == e.Schluessel && !p.Tot) namen.Add(p.Name);
                namen.Sort(); if (namen.Count > 0) t += "\n" + string.Join(", ", namen);
            }
            return t;
        }

        /// <summary>„Zusammenhalt 62 %“ mit Erklärung, für die Hinweise zum Stamm.</summary>
        static string Zusammenhaltszeile()
        {
            var st = Stamm.Aktiv; if (st == null) return "";
            int z = Mathf.RoundToInt(st.Zusammenhalt * 100f);
            string farbe = z < 30 ? "#ff8a5c" : z >= 70 ? "#8ee87a" : "#f2e6d0";
            return $"\n<color={farbe}>Zusammenhalt {z} %</color>: Feiern (F) stärkt ihn, ohne Fest schwindet er (−17 % am Tag). Unter 50 % ermüden alle schneller und leisten weniger; darüber trägt der Stamm Müde und Hungrige mit.";
        }
    }
}
