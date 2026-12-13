using UnityEngine;
using UnityEngine.UI;

namespace Landschaft.EditorTools
{
    /// <summary>
    /// Baut das <see cref="Einstellungsfenster"/> (unter dem Steinknopf oben rechts): Titel, Schließkreuz, die Zeile „Modelle“ mit
    /// den Knöpfen Low-Poly und Meshy (<see cref="Modellstil"/>), je Lautstärke eine Zeile mit
    /// Name, Prozentzahl und Regler (Spur, goldene Füllung, Steingriff) und unten „Standard“. Natürliche Größe 330 breit; zur Laufzeit
    /// so groß wie die Kopfleiste (Spielstatus.Skala).
    /// </summary>
    public static class EinstellungenBauer
    {
        const float Breite = 330f, Zeile = 44f, Rand = 14f;

        public static Einstellungsfenster Baue(Transform leinwand, Font font, Spielstatus status)
        {
            int n = Einstellungsfenster.Schluessel.Length;
            float hoehe = Rand + 30f + Zeile + n * Zeile + 40f + Rand;
            var fenster = SpielstatusBauer.Bild(leinwand, "Einstellungsfenster", Gestaltung.Hinweisgrund); fenster.raycastTarget = true;
            var frt = fenster.rectTransform; frt.anchorMin = frt.anchorMax = frt.pivot = Vector2.one; frt.sizeDelta = new Vector2(Breite, hoehe);
            var linie = SpielstatusBauer.Bild(fenster.transform, "Linie", Gestaltung.Gold);
            var lrt = linie.rectTransform; lrt.anchorMin = new Vector2(0f, 1f); lrt.anchorMax = Vector2.one; lrt.pivot = new Vector2(0.5f, 1f); lrt.sizeDelta = new Vector2(0f, 2f); lrt.anchoredPosition = Vector2.zero;

            var titel = SpielstatusBauer.Schrift(fenster.transform, "Einstellungen", font, Gestaltung.Titel, FontStyle.Bold);
            Oben(titel.rectTransform, Rand, Rand, Breite - 2f * Rand - 30f, 24f);

            var kreuz = SpielstatusBauer.Bild(fenster.transform, "Schliessen", new Color(1f, 1f, 1f, 0.06f));
            var krt = kreuz.rectTransform; krt.anchorMin = krt.anchorMax = krt.pivot = Vector2.one; krt.sizeDelta = new Vector2(26f, 26f); krt.anchoredPosition = new Vector2(-Rand + 4f, -Rand + 4f);
            var x = SpielstatusBauer.Schrift(kreuz.transform, "×", font, Gestaltung.Text, FontStyle.Bold); x.alignment = TextAnchor.MiddleCenter;
            SpielstatusBauer.Fuellen(x.rectTransform, 0f);

            // Modellstil: zwei Knöpfe nebeneinander, der geltende golden umrandet und hell (Modellstil, Einstellungsfenster.Zeige)
            var stil = new GameObject("Modellstil", typeof(RectTransform)); stil.transform.SetParent(fenster.transform, false);
            var strz = (RectTransform)stil.transform; Oben(strz, Rand, Rand + 30f, Breite - 2f * Rand, Zeile);
            var stilName = SpielstatusBauer.Schrift(stil.transform, "Modelle", font, Gestaltung.Text, FontStyle.Bold);
            Oben(stilName.rectTransform, 0f, 10f, 90f, 22f);
            Image StilKnopf(string name, string text, float links)
            {
                var k = SpielstatusBauer.Bild(stil.transform, name, new Color(0.36f, 0.3f, 0.25f, 1f)); k.sprite = StrategieBauer.Flaeche();
                Oben(k.rectTransform, links, 6f, 100f, 28f);
                var kk = SpielstatusBauer.Bild(k.transform, "Kante", Color.white); kk.sprite = StrategieBauer.Kante(false); SpielstatusBauer.Fuellen(kk.rectTransform, 0f);
                var kt = SpielstatusBauer.Schrift(k.transform, text, font, Gestaltung.Text, FontStyle.Bold); kt.alignment = TextAnchor.MiddleCenter; SpielstatusBauer.Fuellen(kt.rectTransform, 0f);
                return k;
            }
            var lowPoly = StilKnopf("LowPoly", "Low-Poly", Breite - 2f * Rand - 206f);
            var meshy = StilKnopf("Meshy", "Meshy", Breite - 2f * Rand - 100f);

            var regler = new Einstellungsfenster.Schieber[n];
            for (int i = 0; i < n; i++)
            {
                var zeile = new GameObject("Regler_" + Einstellungsfenster.Schluessel[i], typeof(RectTransform)); zeile.transform.SetParent(fenster.transform, false);
                var zrt = (RectTransform)zeile.transform; Oben(zrt, Rand, Rand + 30f + Zeile + i * Zeile, Breite - 2f * Rand, Zeile);
                var name = SpielstatusBauer.Schrift(zeile.transform, Einstellungsfenster.Titel[i], font, i == 0 ? Gestaltung.Text : Gestaltung.TextGedaempft, i == 0 ? FontStyle.Bold : FontStyle.Normal);
                Oben(name.rectTransform, 0f, 2f, Breite - 2f * Rand - 60f, 20f);
                var wert = SpielstatusBauer.Schrift(zeile.transform, "", font, Gestaltung.Text, FontStyle.Normal); wert.alignment = TextAnchor.MiddleRight;
                var wrt = wert.rectTransform; wrt.anchorMin = wrt.anchorMax = wrt.pivot = Vector2.one; wrt.sizeDelta = new Vector2(60f, 20f); wrt.anchoredPosition = new Vector2(0f, -2f);
                var spur = SpielstatusBauer.Bild(zeile.transform, "Spur", new Color(0f, 0f, 0f, 0.55f)); spur.sprite = StrategieBauer.Flaeche(); spur.type = Image.Type.Simple;
                var srt = spur.rectTransform; srt.anchorMin = new Vector2(0f, 0f); srt.anchorMax = new Vector2(1f, 0f); srt.pivot = new Vector2(0.5f, 0f);
                srt.offsetMin = new Vector2(7f, 9f); srt.offsetMax = new Vector2(-7f, 17f);
                var fuell = SpielstatusBauer.Bild(spur.transform, "Fuellung", Gestaltung.Gold);
                var griff = SpielstatusBauer.Bild(spur.transform, "Griff", new Color(0.78f, 0.7f, 0.58f)); griff.sprite = StrategieBauer.Flaeche();
                var grt = griff.rectTransform; grt.sizeDelta = new Vector2(14f, 20f); grt.pivot = new Vector2(0.5f, 0.5f);
                var gk = SpielstatusBauer.Bild(griff.transform, "Kante", Color.white); gk.sprite = StrategieBauer.Kante(false); SpielstatusBauer.Fuellen(gk.rectTransform, 0f);
                var gs = griff.gameObject.AddComponent<Shadow>(); gs.effectColor = new Color(0f, 0f, 0f, 0.6f); gs.effectDistance = new Vector2(1f, -2f);
                regler[i] = new Einstellungsfenster.Schieber { Schluessel = Einstellungsfenster.Schluessel[i], Feld = zrt, Spur = srt, Fuellung = fuell, Griff = grt, Wert = wert };
            }

            var standard = SpielstatusBauer.Bild(fenster.transform, "Standard", new Color(0.36f, 0.3f, 0.25f, 1f)); standard.sprite = StrategieBauer.Flaeche();
            var strt = standard.rectTransform; strt.anchorMin = strt.anchorMax = strt.pivot = new Vector2(1f, 0f); strt.sizeDelta = new Vector2(110f, 28f); strt.anchoredPosition = new Vector2(-Rand, Rand);
            var sk = SpielstatusBauer.Bild(standard.transform, "Kante", Color.white); sk.sprite = StrategieBauer.Kante(false); SpielstatusBauer.Fuellen(sk.rectTransform, 0f);
            var st = SpielstatusBauer.Schrift(standard.transform, "Standard", font, Gestaltung.Text, FontStyle.Bold); st.alignment = TextAnchor.MiddleCenter; SpielstatusBauer.Fuellen(st.rectTransform, 0f);
            var hinweis = SpielstatusBauer.Schrift(fenster.transform, "Gilt sofort und bleibt gespeichert.", font, Gestaltung.TextGedaempft, FontStyle.Italic);
            var hrt = hinweis.rectTransform; hrt.anchorMin = hrt.anchorMax = hrt.pivot = Vector2.zero; hrt.sizeDelta = new Vector2(Breite - 2f * Rand - 120f, 28f); hrt.anchoredPosition = new Vector2(Rand, Rand);

            var ef = leinwand.gameObject.AddComponent<Einstellungsfenster>();
            ef.Fenster = frt; ef.Schliessen = krt; ef.Standard = strt; ef.Status = status; ef.Regler = regler;
            ef.StilLowPoly = lowPoly; ef.StilMeshy = meshy;
            fenster.gameObject.SetActive(false);
            return ef;
        }

        /// <summary>Kind oben links verankert: Abstand links/oben, Breite, Höhe.</summary>
        static void Oben(RectTransform rt, float links, float oben, float breite, float hoehe)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f); rt.sizeDelta = new Vector2(breite, hoehe); rt.anchoredPosition = new Vector2(links, -oben);
        }
    }
}
