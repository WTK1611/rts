using System.Collections.Generic;
using UnityEngine;
using Landschaft;
using UnityEngine.UI;

namespace Landschaft.EditorTools
{
    /// <summary>
    /// Baut die Statusanzeige oben links (uGUI): ein halbdurchsichtiges Feld mit vier Zeilen, Stamm, Lebensmittel,
    /// Rohstoffe, Hergestellt, je Posten ein Symbol aus dem Modell und eine Zahl. Die Symbole rendert SymbolBilder.
    /// </summary>
    public static class SpielstatusBauer
    {
        public struct Posten { public string Schluessel, Gruppe, Modell; public int Anfang; public Posten(string s, string g, string m, int a) { Schluessel = s; Gruppe = g; Modell = m; Anfang = a; } }

        public static readonly (string titel, Posten[] posten)[] Zeilen =
        {
            ("Stamm", new[] { new Posten("Maenner", "Menschen", "Mann_01", 0), new Posten("Frauen", "Menschen", "Frau_01", 0), new Posten("Kinder", "Menschen", "Kind_M", 0) }),
            ("Lebensmittel", new[] { new Posten("Fleisch", "Gegenstaende", "Fleischstueck", 6), new Posten("Beeren", "Gegenstaende", "Beerenkorb", 0), new Posten("Pilze", "Pflanzen", "Pilze", 5),
                                     new Posten("Fisch", "Gegenstaende", "Fisch_Beute", 3), new Posten("Nuesse", "Gegenstaende", "Nuesse", 9), new Posten("Honig", "Gegenstaende", "Honigwabe", 1), new Posten("Wasser", "", "Wasser", 12) }),
            ("Rohstoffe", new[] { new Posten("Holz", "Lager", "Holzstapel", 24), new Posten("Feuerstein", "Gegenstaende", "Feuerstein_Knolle", 7), new Posten("Fell", "Gegenstaende", "Fellbuendel", 4),
                                  new Posten("Knochen", "", "Knochen", 5), new Posten("Ocker", "Gegenstaende", "Ocker", 2) }),
            ("Hergestellt", new[] { new Posten("Klingen", "Gegenstaende", "Klinge", 3), new Posten("Speere", "Menschen", "Speer", 4), new Posten("Faustkeile", "Gegenstaende", "Faustkeil", 2),
                                    new Posten("Koerbe", "Menschen", "Korb", 0), new Posten("Zelte", "Lager", "Zelt_01", 0) }),
        };

        internal static GameObject Baue(Transform root, List<LandschaftSzene.Model> models, Transform menschen, int zelte, int koerbe)
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Stammdaten
            var stammGo = new GameObject("Stamm"); stammGo.transform.SetParent(root, false);
            var stamm = stammGo.AddComponent<Stamm>(); stamm.Menschen = menschen;
            foreach (var z in Zeilen) foreach (var p in z.posten)
            {
                int a = p.Schluessel == "Zelte" ? zelte : p.Schluessel == "Koerbe" ? koerbe : p.Anfang;
                stamm.Anfang.Add(new Stamm.Posten { Schluessel = p.Schluessel, Menge = a });
            }

            // Leinwand
            var canvasGo = new GameObject("Spielstatus", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(root, false);
            var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1600f, 900f); scaler.matchWidthOrHeight = 0.5f;

            var feld = Bild(canvasGo.transform, "Feld", new Color(0.09f, 0.07f, 0.05f, 0.62f));
            var frt = feld.rectTransform; frt.anchorMin = frt.anchorMax = new Vector2(0f, 1f); frt.pivot = new Vector2(0f, 1f); frt.anchoredPosition = new Vector2(14f, -14f);
            var spalte = feld.gameObject.AddComponent<VerticalLayoutGroup>();
            spalte.padding = new RectOffset(12, 14, 8, 10); spalte.spacing = 4f; spalte.childAlignment = TextAnchor.UpperLeft;
            spalte.childControlWidth = true; spalte.childControlHeight = true; spalte.childForceExpandWidth = false; spalte.childForceExpandHeight = false;
            var passer = feld.gameObject.AddComponent<ContentSizeFitter>();
            passer.horizontalFit = ContentSizeFitter.FitMode.PreferredSize; passer.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var eintraege = new List<Spielstatus.Eintrag>();
            foreach (var z in Zeilen)
            {
                Schrift(feld.transform, z.titel, font, 13, new Color(0.86f, 0.78f, 0.6f), FontStyle.Bold);
                var zeile = new GameObject(z.titel + "_Zeile", typeof(RectTransform)); zeile.transform.SetParent(feld.transform, false);
                var reihe = zeile.AddComponent<HorizontalLayoutGroup>();
                reihe.spacing = 12f; reihe.childAlignment = TextAnchor.MiddleLeft;
                reihe.childControlWidth = true; reihe.childControlHeight = true; reihe.childForceExpandWidth = false; reihe.childForceExpandHeight = false;
                foreach (var p in z.posten)
                {
                    var eintrag = new GameObject(p.Schluessel, typeof(RectTransform)); eintrag.transform.SetParent(zeile.transform, false);
                    var paar = eintrag.AddComponent<HorizontalLayoutGroup>();
                    paar.spacing = 4f; paar.childAlignment = TextAnchor.MiddleLeft;
                    paar.childControlWidth = true; paar.childControlHeight = true; paar.childForceExpandWidth = false; paar.childForceExpandHeight = false;

                    var symbol = Bild(eintrag.transform, "Symbol", Color.white);
                    symbol.sprite = Symbol(models, p); symbol.preserveAspect = true;
                    if (symbol.sprite == null) symbol.color = new Color(1f, 1f, 1f, 0.15f);
                    var le = symbol.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = 30f; le.preferredHeight = 30f; le.minWidth = 30f; le.minHeight = 30f;

                    var zahl = Schrift(eintrag.transform, "0", font, 17, Color.white, FontStyle.Bold);
                    var ze = zahl.gameObject.AddComponent<LayoutElement>(); ze.minWidth = 24f;
                    eintraege.Add(new Spielstatus.Eintrag { Schluessel = p.Schluessel, Text = zahl });
                }
            }
            var status = canvasGo.AddComponent<Spielstatus>(); status.Eintraege = eintraege.ToArray();
            return canvasGo;
        }

        static Sprite Symbol(List<LandschaftSzene.Model> models, Posten p)
        {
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

        static Image Bild(Transform eltern, string name, Color farbe)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(eltern, false);
            var img = go.AddComponent<Image>(); img.color = farbe; img.raycastTarget = false;
            return img;
        }

        static Text Schrift(Transform eltern, string inhalt, Font font, int groesse, Color farbe, FontStyle stil)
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
