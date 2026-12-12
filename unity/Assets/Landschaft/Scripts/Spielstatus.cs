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
        bool angepasst;
        public Text HinweisText;
        public Color Plus = new Color(0.55f, 0.9f, 0.45f), Minus = new Color(1f, 0.5f, 0.4f), Rot = new Color(1f, 0.35f, 0.3f);
        [Tooltip("Füllbalken: grün bis 40 %, gelb bis 75 %, orange bis 100 %, rot voll")]
        public Color BalkenGruen = new Color(0.45f, 0.78f, 0.35f), BalkenGelb = new Color(0.9f, 0.8f, 0.3f), BalkenOrange = new Color(0.95f, 0.6f, 0.25f), BalkenRot = new Color(0.9f, 0.3f, 0.25f);
        [Header("Stammesbanner unten mittig")]
        public Text BannerTemperatur, BannerTemperaturWort; public Image BannerTemperaturPunkt;
        [Tooltip("Chips des Banners für Mouse-over: Menschen, Jahreszeit, Uhr, Wetter, Temperatur")] public RectTransform[] BannerChips;
        public Text BannerName, BannerMenschen, BannerJahreszeit, BannerJahreszeitTag, BannerUhr, BannerPhase, BannerWetter, BannerWind; public Image BannerJahreszeitPunkt, BannerGestirn, BannerFortschritt, BannerWetterPunkt;
        public Color[] JahreszeitFarben = { new Color(0.55f, 0.85f, 0.4f), new Color(0.95f, 0.8f, 0.3f), new Color(0.9f, 0.55f, 0.25f), new Color(0.9f, 0.93f, 1f) };
        static readonly string[] JahreszeitNamen = { "Frühling", "Sommer", "Herbst", "Winter" };

        Stamm stamm; Handwerker[] handwerker; float takt; int gezeigt = -1;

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
            float noetig = LayoutUtility.GetPreferredWidth(Leiste) + 12f;
            var sk = Leinwand.GetComponent<CanvasScaler>();
            if (sk != null && noetig > sk.referenceResolution.x) sk.referenceResolution = new Vector2(noetig, noetig * 9f / 16f);
        }

        void Update()
        {
            Anpassen();
            if ((takt += Time.deltaTime) > 1f) { takt = 0f; Aktualisiere(); }   // Bilanz altert auch ohne neue Ereignisse
            Hinweis();
        }

        public void Aktualisiere()
        {
            for (int i = 0; i < Eintraege.Length; i++)
            {
                var e = Eintraege[i];
                int wert = stamm != null ? stamm.Wert(e.Schluessel) : 0;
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
            if (gezeigt >= 0) HinweisText.text = Hinweistext(gezeigt);
        }

        void Hinweis()
        {
            if (Hinweisfeld == null || HinweisText == null) return;
            var maus = Mouse.current; if (maus == null) { Verstecke(); return; }
            Vector2 pos = maus.position.ReadValue();
            var cam = Leinwand != null && Leinwand.renderMode != RenderMode.ScreenSpaceOverlay ? Leinwand.worldCamera : null;
            int treffer = -1;
            for (int i = 0; i < Eintraege.Length && treffer < 0; i++)
                if (Eintraege[i].Feld != null && RectTransformUtility.RectangleContainsScreenPoint(Eintraege[i].Feld, pos, cam)) treffer = i;
            if (treffer < 0 && BannerChips != null)
                for (int i = 0; i < BannerChips.Length && treffer < 0; i++)
                    if (BannerChips[i] != null && RectTransformUtility.RectangleContainsScreenPoint(BannerChips[i], pos, cam)) treffer = 1000 + i;
            if (treffer < 0) { Verstecke(); return; }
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

        void Verstecke() { if (gezeigt >= 0) { gezeigt = -1; Hinweisfeld.gameObject.SetActive(false); } }

        /// <summary>Banner unten mittig: Stammname, Anzahl Menschen, Jahreszeit mit Tag, Uhrzeit mit Tagesphase, Tagesfortschritt.</summary>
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
                if (BannerJahreszeitPunkt != null) BannerJahreszeitPunkt.color = JahreszeitFarben[j];
            }
            if (tag != null)
            {
                float h = tag.Zeit * 24f; int st = Mathf.FloorToInt(h) % 24, mi = Mathf.FloorToInt((h - Mathf.Floor(h)) * 60f);
                if (BannerUhr != null) BannerUhr.text = st.ToString("00") + ":" + mi.ToString("00");
                string phase = tag.Zeit < 0.2f ? "Nacht" : tag.Zeit < 0.3f ? "Morgen" : tag.Zeit < 0.45f ? "Vormittag" : tag.Zeit < 0.55f ? "Mittag" : tag.Zeit < 0.7f ? "Nachmittag" : tag.Zeit < 0.8f ? "Abend" : "Nacht";
                if (BannerPhase != null) BannerPhase.text = phase;
                if (BannerGestirn != null) BannerGestirn.color = tag.Tageslicht > 0.3f ? new Color(1f, 0.85f, 0.3f) : new Color(0.85f, 0.88f, 0.95f);
                if (BannerFortschritt != null) { var rt = BannerFortschritt.rectTransform; rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(tag.Zeit, 1f); rt.offsetMin = rt.offsetMax = Vector2.zero; }
            }
            var w = Wetter.Aktiv;
            if (w != null && BannerWetter != null)
            {
                string name; Color farbe;
                bool schnee = w.Schnee && w.Niederschlag > 0.05f;
                switch (w.Zustand)
                {
                    case Wetter.Art.Sturm: name = schnee ? "Schneesturm" : "Sturm"; farbe = new Color(0.75f, 0.55f, 0.95f); break;
                    case Wetter.Art.Regen: name = schnee ? "Schnee" : "Regen"; farbe = schnee ? new Color(0.92f, 0.95f, 1f) : new Color(0.4f, 0.6f, 0.95f); break;
                    case Wetter.Art.Wind: name = "Wind"; farbe = new Color(0.6f, 0.85f, 0.8f); break;
                    case Wetter.Art.Wolkig: name = "Wolkig"; farbe = new Color(0.8f, 0.8f, 0.8f); break;
                    default: name = "Klar"; farbe = new Color(1f, 0.85f, 0.3f); break;
                }
                BannerWetter.text = name;
                if (BannerWetterPunkt != null) BannerWetterPunkt.color = farbe;
                if (BannerWind != null) BannerWind.text = w.Windstaerke > 0.05f ? "Wind " + Mathf.RoundToInt(w.Windstaerke * 100f) + " %" : "";
            }
            if (w != null && BannerTemperatur != null)
            {
                int grad = Mathf.RoundToInt(w.Temperatur);
                BannerTemperatur.text = (grad < 0 ? "−" + (-grad) : grad.ToString()) + " °C";
                if (BannerTemperaturWort != null) BannerTemperaturWort.text = w.Temperaturwort;
                if (BannerTemperaturPunkt != null) BannerTemperaturPunkt.color = grad < 0 ? new Color(0.6f, 0.8f, 1f) : grad < 10 ? new Color(0.7f, 0.9f, 0.9f) : grad < 20 ? new Color(0.95f, 0.85f, 0.4f) : new Color(1f, 0.55f, 0.3f);
            }
        }

        /// <summary>Mouse-over-Text für die Chips des unteren Banners.</summary>
        string Bannerhinweis(int i)
        {
            var jahr = Jahresverlauf.Aktiv; var tag = Tagesverlauf.Aktiv; var w = Wetter.Aktiv;
            switch (i)
            {
                case 0: return $"<b>Stamm</b>   {(stamm != null ? stamm.Erwachsene + stamm.Kinder : 0)} Mitglieder: {(stamm != null ? stamm.Erwachsene : 0)} Erwachsene, {(stamm != null ? stamm.Kinder : 0)} Kinder\nKlick auf Männer, Frauen oder Kinder in der oberen Leiste wählt die Gruppe; Tasten 1–4.";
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
                    string wirkung = w.Zustand == Wetter.Art.Sturm ? "Sturm: Bäume biegen sich, Blitze, kein Regenbogen; Tiere drängen sich." : w.Zustand == Wetter.Art.Regen ? (w.Schnee ? "Schnee: Schneedecke, kalt." : "Regen: bei Sonne Regenbogen; Boden dunkler.") : w.Zustand == Wetter.Art.Wind ? "Wind: Wolken ziehen schnell, Rauch und Flammen neigen sich." : w.Zustand == Wetter.Art.Wolkig ? "Wolkig: weniger Licht, kühler." : "Klar: volle Sonne, warm; nachts Sterne und Mond.";
                    return $"<b>{BannerWetter.text}</b>   Wind {Mathf.RoundToInt(w.Windstaerke * 100f)} %, Bewölkung {Mathf.RoundToInt(w.Truebung * 100f)} %, Niederschlag {Mathf.RoundToInt(w.Niederschlag * 100f)} %\n{wirkung} Das Wetter wechselt alle {Mathf.RoundToInt(w.DauerMin / 60f)}–{Mathf.RoundToInt(w.DauerMax / 60f)} min.";
                }
                case 4:
                {
                    if (w == null) return "<b>Temperatur</b>";
                    return $"<b>{BannerTemperatur.text}</b>   {w.Temperaturwort}\nJahreszeit (Winter −6 … Sommer +21 °C), Tageszeit (±4 °C, kältester Punkt gegen 3 Uhr, wärmster gegen 15 Uhr), Sonne bis +2, Wolken −3, Niederschlag −2, Wind bis −4 °C.";
                }
            }
            return "";
        }

        string Hinweistext(int i)
        {
            var e = Eintraege[i];
            int wert = stamm != null ? stamm.Wert(e.Schluessel) : 0, b = stamm != null ? stamm.Bilanz(e.Schluessel) : 0;
            string bilanz = b > 0 ? "+" + b : b < 0 ? "−" + (-b) : "±0";
            int grenze = stamm != null ? stamm.Obergrenze(e.Schluessel) : 0;
            string t = $"<b>{e.Titel}</b>   Bestand {wert}{(grenze > 0 ? " / " + grenze : "")}   letzte Minute {bilanz}\n{e.Hinweis}";
            if (grenze > 0 && wert >= grenze) t += "\n<color=#ffb347>Vorrat voll: mehr passt nicht ins Lager, Überschuss verfällt.</color>";
            if (stamm != null)
            {
                if (e.Warnen == Warnung.Nahrung && stamm.Hunger) t += "\n<color=#ff5a4c>Hunger: es gibt nichts mehr zu essen.</color>";
                if (e.Warnen == Warnung.Wasser && stamm.Durst) t += "\n<color=#ff5a4c>Durst: das Wasser ist aufgebraucht.</color>";
                if (e.Warnen == Warnung.Holz && wert == 0) t += "\n<color=#ff5a4c>Kein Holz: das Feuer sinkt zu Glut zusammen.</color>";
            }
            var r = Rezepte.Fuer(e.Schluessel);
            if (r != null && handwerker != null)
                foreach (var h in handwerker) if (h != null && h.Aktuell == r.Name) t += $"\n<color=#8ee87a>{Person.NameVon(h)} stellt gerade her: {r.Name}</color>";
            if (e.Schluessel == "Maenner" || e.Schluessel == "Frauen" || e.Schluessel == "Kinder")
            {   // Namen der Mitglieder dieser Gruppe
                var namen = new System.Collections.Generic.List<string>();
                foreach (var p in FindObjectsByType<Person>(FindObjectsSortMode.None)) if (p.Gruppe == e.Schluessel) namen.Add(p.Name);
                namen.Sort(); if (namen.Count > 0) t += "\n" + string.Join(", ", namen);
            }
            return t;
        }
    }
}
