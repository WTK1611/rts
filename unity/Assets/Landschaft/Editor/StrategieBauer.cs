using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Landschaft.EditorTools
{
    /// <summary>Baut die Strategieleiste als Spalte am rechten Rand, senkrecht mittig zwischen Kopfleiste (60 px) und
    /// Minikarte (238 px über 14 px Rand): Knöpfe 52 × 52 mit Bild, Taste, Rahmen und Fortschrittsbalken. Links daneben
    /// die Meldungszeile (wandert zum Knopf unter der Maus bzw. zur laufenden Strategie) und das Auswahlfeld für
    /// „Alle sammeln“. Bilder: Assets/Landschaft/UI/Strategien/*.png (ElevenLabs, zugeschnitten mit
    /// unity/Tools/strategie-kacheln.py).</summary>
    public static class StrategieBauer
    {
        public const string Ordner = "Assets/Landschaft/UI/Strategien";
        const float Groesse = 52f, Abstand = 6f, Rand = 16f;
        /// <summary>Kopfleiste oben und Minikarte unten (Höhe samt Rand), zwischen denen die Spalte mittig steht.</summary>
        const float Kopf = 60f, Karte = 14f + 238f;

        public static StrategieLeiste Baue(Transform leinwand, Font font, List<RectTransform> gesperrt)
        {
            var leiste = new GameObject("Strategieleiste", typeof(RectTransform)); leiste.transform.SetParent(leinwand, false);
            var lrt = (RectTransform)leiste.transform; lrt.anchorMin = lrt.anchorMax = lrt.pivot = new Vector2(1f, 0.5f);
            int n = Strategie.Knoepfe.Length;
            lrt.anchoredPosition = new Vector2(-Rand, (Karte - Kopf) * 0.5f); lrt.sizeDelta = new Vector2(Groesse, n * Groesse + (n - 1) * Abstand);
            var sl = leinwand.gameObject.AddComponent<StrategieLeiste>(); sl.Leiste = lrt;   // Kopfleiste und Minikarte sucht die Leiste selbst (Einpassen)
            sl.Knoepfe = new RectTransform[n]; sl.Rahmen = new Image[n]; sl.Balken = new Image[n];
            var ring = Ring();
            for (int i = 0; i < n; i++)
            {
                var k = Strategie.Knoepfe[i];
                var knopf = new GameObject("Knopf_" + k.Bild, typeof(RectTransform)); knopf.transform.SetParent(leiste.transform, false);
                var krt = (RectTransform)knopf.transform; krt.anchorMin = krt.anchorMax = krt.pivot = new Vector2(0.5f, 1f);
                krt.anchoredPosition = new Vector2(0f, -i * (Groesse + Abstand)); krt.sizeDelta = new Vector2(Groesse, Groesse);
                var bild = SpielstatusBauer.Bild(knopf.transform, "Bild", Color.white); bild.sprite = Bildsprite(k.Bild); bild.preserveAspect = true;
                Fuellen(bild.rectTransform, 0f);
                var rahmen = SpielstatusBauer.Bild(knopf.transform, "Rahmen", new Color(0.25f, 0.2f, 0.15f, 0.9f)); rahmen.sprite = ring;
                Fuellen(rahmen.rectTransform, -2f);
                var taste = SpielstatusBauer.SchriftFest(knopf.transform, k.Taste, font, 11, new Color(0.95f, 0.9f, 0.8f), FontStyle.Bold);
                var trt = taste.rectTransform; trt.anchorMin = trt.anchorMax = trt.pivot = Vector2.one; trt.anchoredPosition = new Vector2(-5f, -3f); trt.sizeDelta = new Vector2(14f, 14f);
                taste.alignment = TextAnchor.UpperRight;
                var spur = SpielstatusBauer.Bild(knopf.transform, "Spur", new Color(0f, 0f, 0f, 0.55f));
                var srt = spur.rectTransform; srt.anchorMin = new Vector2(0f, 0f); srt.anchorMax = new Vector2(1f, 0f); srt.pivot = new Vector2(0.5f, 0f);
                srt.offsetMin = new Vector2(7f, 5f); srt.offsetMax = new Vector2(-7f, 9f);
                var balken = SpielstatusBauer.Bild(spur.transform, "Fuellung", new Color(0.96f, 0.82f, 0.48f));
                var brt = balken.rectTransform; brt.anchorMin = Vector2.zero; brt.anchorMax = new Vector2(0.5f, 1f); brt.offsetMin = brt.offsetMax = Vector2.zero;
                spur.gameObject.SetActive(false);
                sl.Knoepfe[i] = krt; sl.Rahmen[i] = rahmen; sl.Balken[i] = balken;
            }
            // Meldungszeile links neben der Spalte, rechtsbündig; StrategieLeiste setzt sie auf die Höhe des Knopfs
            var meldung = SpielstatusBauer.Schrift(leiste.transform, "", font, new Color(0.95f, 0.9f, 0.8f), FontStyle.Bold);
            var mrt = meldung.rectTransform; mrt.anchorMin = mrt.anchorMax = new Vector2(0f, 1f); mrt.pivot = new Vector2(1f, 0.5f);
            mrt.anchoredPosition = new Vector2(-10f, -Groesse * 0.5f); mrt.sizeDelta = new Vector2(360f, 48f);
            meldung.alignment = TextAnchor.MiddleRight; meldung.horizontalOverflow = HorizontalWrapMode.Wrap; meldung.name = "Strategiemeldung";
            sl.MeldungText = meldung;
            // Auswahlfeld für „Alle sammeln“ links neben dessen Knopf, oben bündig
            int g = System.Array.FindIndex(Strategie.Knoepfe, x => x.Art == Strategie.Art.Sammeln);
            var feld = SpielstatusBauer.Bild(leiste.transform, "Sammelauswahl", new Color(0.06f, 0.07f, 0.06f, 0.92f));
            var frt = feld.rectTransform; frt.anchorMin = frt.anchorMax = frt.pivot = new Vector2(0f, 1f); frt.pivot = new Vector2(1f, 1f);
            int m = Strategie.Ressourcen.Length; const float zeile = 24f;
            frt.anchoredPosition = new Vector2(-10f, -g * (Groesse + Abstand)); frt.sizeDelta = new Vector2(186f, m * zeile + 10f);
            sl.Auswahlfeld = frt; sl.Eintraege = new RectTransform[m]; sl.EintragTexte = new Text[m];
            for (int i = 0; i < m; i++)
            {
                var e = new GameObject("Eintrag_" + i, typeof(RectTransform)); e.transform.SetParent(feld.transform, false);
                var ert = (RectTransform)e.transform; ert.anchorMin = new Vector2(0f, 1f); ert.anchorMax = new Vector2(1f, 1f); ert.pivot = new Vector2(0.5f, 1f);
                ert.offsetMin = new Vector2(6f, -(5f + (i + 1) * zeile)); ert.offsetMax = new Vector2(-6f, -(5f + i * zeile));
                // Symbol der Sache wie in der Statusleiste, Text rechts daneben
                var symbol = SpielstatusBauer.Bild(e.transform, "Symbol", Color.white); symbol.preserveAspect = true; symbol.raycastTarget = false;
                symbol.sprite = Strategie.Ressourcen[i] == Strategie.Alles ? Bildsprite("Sammeln") : SpielstatusBauer.SymbolFuer(Strategie.RessourcenSchluessel[i]); symbol.enabled = symbol.sprite != null;
                var srt = symbol.rectTransform; srt.anchorMin = srt.anchorMax = new Vector2(0f, 0.5f); srt.pivot = new Vector2(0f, 0.5f);
                srt.anchoredPosition = new Vector2(0f, 0f); srt.sizeDelta = new Vector2(20f, 20f);
                var t = SpielstatusBauer.Schrift(e.transform, Strategie.Ressourcen[i], font, Color.white, FontStyle.Normal);
                Fuellen(t.rectTransform, 0f); t.rectTransform.offsetMin = new Vector2(26f, 0f);
                sl.Eintraege[i] = ert; sl.EintragTexte[i] = t;
            }
            gesperrt.Add(lrt); gesperrt.Add(frt);
            return sl;
        }

        static void Fuellen(RectTransform rt, float rand) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(rand, rand); rt.offsetMax = new Vector2(-rand, -rand); }

        static Sprite Bildsprite(string name)
        {
            string pfad = $"{Ordner}/{name}.png";
            var ti = UnityEditor.AssetImporter.GetAtPath(pfad) as UnityEditor.TextureImporter;
            if (ti != null && (ti.textureType != UnityEditor.TextureImporterType.Sprite || ti.mipmapEnabled))
            { ti.textureType = UnityEditor.TextureImporterType.Sprite; ti.mipmapEnabled = false; ti.alphaIsTransparency = true; ti.SaveAndReimport(); }
            return UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(pfad);
        }

        /// <summary>Abgerundeter Rahmenring (weiß, 4 px breit bei 128 px), wird eingefärbt: hell für die laufende Strategie.</summary>
        static Sprite Ring() => SpielstatusBauer.Form("Strategierahmen", 128, (x, y, n) =>
        {
            float h = n / 2f, r = 26f, b = h - 2f;
            var p = new Vector2(Mathf.Abs(x + 0.5f - h), Mathf.Abs(y + 0.5f - h));
            var q = new Vector2(Mathf.Max(p.x - b + r, 0f), Mathf.Max(p.y - b + r, 0f));
            float d = q.magnitude + Mathf.Min(Mathf.Max(p.x - b + r, p.y - b + r), 0f) - r;   // Abstand zum Rand des abgerundeten Quadrats
            float a = Mathf.Clamp01(3f - Mathf.Abs(d + 3f));                                   // Ring von 6 px innen am Rand
            return new Color(1f, 1f, 1f, a);
        });
    }
}
