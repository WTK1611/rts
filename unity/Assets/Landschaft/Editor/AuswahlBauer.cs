using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Landschaft.EditorTools
{
    /// <summary>Baut das Auswahlfenster links (Porträt, Name, Alter, Verfassung, Tätigkeit) und die Porträtkamera.</summary>
    public static class AuswahlBauer
    {
        /// <summary>Legt die Ebene „Namensschilder“ (erste freie Nutzerebene ab 8) an, falls sie fehlt.</summary>
        public static int Schildebene()
        {
            int e = LayerMask.NameToLayer("Namensschilder"); if (e >= 0) return e;
            var tm = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var ebenen = tm.FindProperty("layers");
            for (int i = 8; i < ebenen.arraySize; i++)
            {
                var p = ebenen.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(p.stringValue)) { p.stringValue = "Namensschilder"; tm.ApplyModifiedProperties(); return i; }
            }
            return 2;
        }

        /// <summary>Zeile „Tempo ▬▬▬▭“: Beschriftung 40 px, darunter liegt die Spur mit der farbigen Füllung (Breite = Wert 0 … 1).</summary>
        static Image Balkenzeile(Transform eltern, Font font, string titel, Color farbe)
        {
            var zeile = new GameObject(titel + "zeile", typeof(RectTransform)); zeile.transform.SetParent(eltern, false);
            var hl = zeile.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 6f; hl.childAlignment = TextAnchor.MiddleLeft;
            hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;
            var t = SpielstatusBauer.Schrift(zeile.transform, titel, font, new Color(0.8f, 0.78f, 0.72f), FontStyle.Normal);
            t.gameObject.AddComponent<LayoutElement>().preferredWidth = 58f;
            var spur = SpielstatusBauer.Bild(zeile.transform, "Spur", new Color(1f, 1f, 1f, 0.15f));
            var le = spur.gameObject.AddComponent<LayoutElement>(); le.preferredHeight = 5f; le.flexibleWidth = 1f;
            var f = SpielstatusBauer.Bild(spur.transform, "Fuellung", farbe);
            var rt = f.rectTransform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            return f;
        }

        /// <summary>Zeile für einen Speicher: Name, Balken, „6 / 60“ (Name und Zahl setzt Auswahl je Schlüssel).</summary>
        static (Image balken, Text titel, Text wert) Speicherzeile(Transform eltern, Font font, int i)
        {
            var zeile = new GameObject("Speicherzeile" + i, typeof(RectTransform)); zeile.transform.SetParent(eltern, false);
            var hl = zeile.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 6f; hl.childAlignment = TextAnchor.MiddleLeft;
            hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;
            var t = SpielstatusBauer.Schrift(zeile.transform, "Fleisch", font, new Color(0.8f, 0.78f, 0.72f), FontStyle.Normal);
            t.gameObject.AddComponent<LayoutElement>().preferredWidth = 58f;
            var spur = SpielstatusBauer.Bild(zeile.transform, "Spur", new Color(1f, 1f, 1f, 0.15f));
            var le = spur.gameObject.AddComponent<LayoutElement>(); le.preferredHeight = 5f; le.flexibleWidth = 1f;
            var f = SpielstatusBauer.Bild(spur.transform, "Fuellung", new Color(0.45f, 0.78f, 0.35f));
            var rt = f.rectTransform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var w = SpielstatusBauer.Schrift(zeile.transform, "6 / 60", font, new Color(0.9f, 0.88f, 0.8f), FontStyle.Normal);
            w.alignment = TextAnchor.MiddleRight; w.gameObject.AddComponent<LayoutElement>().preferredWidth = 52f;
            zeile.SetActive(false);
            return (f, t, w);
        }

        /// <summary>Abstand eines Punkts zur Strecke a–b (für die Geschlechtszeichen).</summary>
        static float Strecke(Vector2 p, Vector2 a, Vector2 b) { var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude); return Vector2.Distance(p, a + ab * t); }
        static float Linie(float d, float breite) => Mathf.Clamp01(breite / 2f - d + 0.5f);

        /// <summary>♂: Ring mit Pfeil nach rechts oben (hellblau).</summary>
        static Sprite Maennlich() => SpielstatusBauer.Form("Zeichen_Maennlich", 64, (x, y, n) =>
        {
            var p = new Vector2(x + 0.5f, y + 0.5f); var c = new Vector2(26f, 26f); float w = 5f;
            float a = Linie(Mathf.Abs(Vector2.Distance(p, c) - 14f), w);
            a = Mathf.Max(a, Linie(Strecke(p, new Vector2(36f, 36f), new Vector2(56f, 56f)), w));
            a = Mathf.Max(a, Linie(Strecke(p, new Vector2(56f, 56f), new Vector2(42f, 56f)), w));
            a = Mathf.Max(a, Linie(Strecke(p, new Vector2(56f, 56f), new Vector2(56f, 42f)), w));
            return new Color(0.55f, 0.78f, 1f, a);
        });

        /// <summary>♀: Ring mit Kreuz nach unten (rosa).</summary>
        static Sprite Weiblich() => SpielstatusBauer.Form("Zeichen_Weiblich", 64, (x, y, n) =>
        {
            var p = new Vector2(x + 0.5f, y + 0.5f); var c = new Vector2(32f, 40f); float w = 5f;
            float a = Linie(Mathf.Abs(Vector2.Distance(p, c) - 14f), w);
            a = Mathf.Max(a, Linie(Strecke(p, new Vector2(32f, 26f), new Vector2(32f, 4f)), w));
            a = Mathf.Max(a, Linie(Strecke(p, new Vector2(22f, 14f), new Vector2(42f, 14f)), w));
            return new Color(1f, 0.6f, 0.75f, a);
        });

        public const string HolzrahmenPfad = "Assets/Landschaft/UI/Auswahl/Rahmen.png";

        /// <summary>Rahmen aus vier gebundenen Ästen: Ecken 34 px plus eine Musterperiode je Seite (Tools/auswahlrahmen.py), Rand 34 px; die Seiten werden gekachelt. null, wenn die Datei fehlt.</summary>
        internal static Sprite HolzrahmenSprite()
        {
            var ti = UnityEditor.AssetImporter.GetAtPath(HolzrahmenPfad) as UnityEditor.TextureImporter;
            if (ti == null) return null;
            var rand = new Vector4(34f, 34f, 34f, 34f);
            if (ti.textureType != UnityEditor.TextureImporterType.Sprite || ti.spriteImportMode != UnityEditor.SpriteImportMode.Single || ti.spriteBorder != rand)
            { ti.textureType = UnityEditor.TextureImporterType.Sprite; ti.spriteImportMode = UnityEditor.SpriteImportMode.Single; ti.spriteBorder = rand; ti.mipmapEnabled = false; ti.alphaIsTransparency = true; ti.SaveAndReimport(); }
            return UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(HolzrahmenPfad);
        }

        public static Auswahl Baue(Transform leinwand, Font font, RectTransform[] gesperrt)
        {
            int schildebene = Schildebene();
            var fenster = SpielstatusBauer.Bild(leinwand, "Auswahlfenster", Gestaltung.Fenstergrund);
            var frt = fenster.rectTransform; frt.anchorMin = frt.anchorMax = new Vector2(0f, 0.5f); frt.pivot = new Vector2(0f, 0.5f);
            frt.anchoredPosition = new Vector2(14f, 0f); frt.sizeDelta = new Vector2(200f, 0f);
            var spalte = fenster.gameObject.AddComponent<VerticalLayoutGroup>(); spalte.padding = new RectOffset(15, 15, 15, 16); spalte.spacing = 5f;   // Polster: Platz für den Holzrahmen
            spalte.childControlWidth = true; spalte.childControlHeight = true; spalte.childForceExpandWidth = true; spalte.childForceExpandHeight = false;
            var fit = fenster.gameObject.AddComponent<ContentSizeFitter>(); fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var rahmen = SpielstatusBauer.Bild(fenster.transform, "Rahmen", Gestaltung.Holz);
            var bildrahmen = rahmen.gameObject.AddComponent<LayoutElement>(); bildrahmen.preferredHeight = 225f;
            var portraet = new GameObject("Portraet", typeof(RectTransform)).AddComponent<RawImage>(); portraet.transform.SetParent(rahmen.transform, false); portraet.raycastTarget = false;
            var prt = portraet.rectTransform; prt.anchorMin = Vector2.zero; prt.anchorMax = Vector2.one; prt.offsetMin = new Vector2(3f, 3f); prt.offsetMax = new Vector2(-3f, -3f);

            // Kopfzeile: „Monika (29)“ und das Geschlechtszeichen
            var kopf = new GameObject("Kopf", typeof(RectTransform)); kopf.transform.SetParent(fenster.transform, false);
            var kl = kopf.AddComponent<HorizontalLayoutGroup>(); kl.spacing = 6f; kl.childAlignment = TextAnchor.MiddleLeft;
            kl.childControlWidth = true; kl.childControlHeight = true; kl.childForceExpandWidth = false; kl.childForceExpandHeight = false;
            var name = SpielstatusBauer.Schrift(kopf.transform, "Name", font, Color.white, FontStyle.Bold);
            var geschlecht = SpielstatusBauer.Bild(kopf.transform, "Geschlecht", Color.white); geschlecht.preserveAspect = true;
            var gle = geschlecht.gameObject.AddComponent<LayoutElement>(); gle.preferredWidth = 16f; gle.preferredHeight = 16f;
            var alter = SpielstatusBauer.Schrift(fenster.transform, "25 Jahre", font, new Color(0.9f, 0.86f, 0.78f), FontStyle.Normal);
            var gruppe = SpielstatusBauer.Schrift(fenster.transform, "Erwachsen", font, new Color(0.7f, 0.68f, 0.62f), FontStyle.Normal);
            var tempo = Balkenzeile(fenster.transform, font, "Tempo", new Color(0.45f, 0.72f, 0.95f));
            var kraft = Balkenzeile(fenster.transform, font, "Kraft", new Color(0.9f, 0.6f, 0.3f));
            var energie = Balkenzeile(fenster.transform, font, "Energie", new Color(0.45f, 0.8f, 0.35f));
            var muede = Balkenzeile(fenster.transform, font, "Müdigkeit", new Color(0.62f, 0.45f, 0.9f));
            var koerper = SpielstatusBauer.Schrift(fenster.transform, "Energie 1.690 / 1.690 kcal", font, new Color(0.82f, 0.8f, 0.74f), FontStyle.Normal);
            koerper.horizontalOverflow = HorizontalWrapMode.Wrap; koerper.verticalOverflow = VerticalWrapMode.Overflow; koerper.fontSize = Mathf.Max(9, koerper.fontSize - 2);
            var verf = SpielstatusBauer.Schrift(fenster.transform, "Verfassung: Gut", font, Color.white, FontStyle.Bold);
            var spur = SpielstatusBauer.Bild(fenster.transform, "VerfassungSpur", new Color(1f, 1f, 1f, 0.15f));
            spur.gameObject.AddComponent<LayoutElement>().preferredHeight = 6f;
            var fuellung = SpielstatusBauer.Bild(spur.transform, "Fuellung", new Color(0.45f, 0.78f, 0.35f));
            var frt2 = fuellung.rectTransform; frt2.anchorMin = Vector2.zero; frt2.anchorMax = Vector2.one; frt2.offsetMin = frt2.offsetMax = Vector2.zero;
            var speicher = new[] { Speicherzeile(fenster.transform, font, 0), Speicherzeile(fenster.transform, font, 1), Speicherzeile(fenster.transform, font, 2) };   // Vorrat eines Speichers (Trockengestell: Fleisch, Fisch, Fell)
            var tut = SpielstatusBauer.Schrift(fenster.transform, "Arbeitet", font, new Color(0.75f, 0.9f, 0.7f), FontStyle.Italic);
            var angebot = SpielstatusBauer.Schrift(fenster.transform, "Bietet: Holz", font, new Color(0.85f, 0.78f, 0.6f), FontStyle.Normal);
            angebot.horizontalOverflow = HorizontalWrapMode.Wrap; angebot.verticalOverflow = VerticalWrapMode.Overflow;
            var liste = SpielstatusBauer.Schrift(fenster.transform, "", font, new Color(0.85f, 0.85f, 0.8f), FontStyle.Normal); liste.supportRichText = true; liste.gameObject.SetActive(false);
            // Kacheln der Mehrfachauswahl: Raster 3 × n unter dem Hauptporträt
            var kachelnGo = new GameObject("Kacheln", typeof(RectTransform)); kachelnGo.transform.SetParent(fenster.transform, false);
            var raster = kachelnGo.AddComponent<GridLayoutGroup>(); raster.cellSize = new Vector2(56f, 66f); raster.spacing = new Vector2(4f, 4f);
            raster.constraint = GridLayoutGroup.Constraint.FixedColumnCount; raster.constraintCount = 3; raster.childAlignment = TextAnchor.UpperLeft;
            kachelnGo.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            kachelnGo.SetActive(false);

            // Auswahlrahmen: durchsichtige Fläche mit hellem Rand (Rand als vier dünne Bilder)
            var rahmenGo = SpielstatusBauer.Bild(leinwand, "Auswahlrahmen", new Color(1f, 1f, 1f, 0f)); rahmenGo.raycastTarget = false;   // keine Füllung, nur Rand
            foreach (var (n, amin, amax, omin, omax) in new[] {
                ("Oben", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -1.5f), new Vector2(0f, 0f)),
                ("Unten", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 1.5f)),
                ("Links", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(1.5f, 0f)),
                ("Rechts", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-1.5f, 0f), new Vector2(0f, 0f)) })
            {
                var k = SpielstatusBauer.Bild(rahmenGo.transform, n, new Color(1f, 1f, 1f, 0.85f)); k.raycastTarget = false;
                var krt = k.rectTransform; krt.anchorMin = amin; krt.anchorMax = amax; krt.offsetMin = omin; krt.offsetMax = omax;
            }
            rahmenGo.gameObject.SetActive(false);

            var kamGo = new GameObject("Portraet-Kamera"); var kam = kamGo.AddComponent<Camera>();
            kam.fieldOfView = 28f; kam.nearClipPlane = 0.05f; kam.farClipPlane = 60f; kam.depth = -9; kam.enabled = false;
            kam.clearFlags = CameraClearFlags.SolidColor; kam.backgroundColor = new Color(0.16f, 0.2f, 0.14f); kam.cullingMask = ~(1 << schildebene) & ~(1 << Partikel.Effektebene);
            // eigenes Licht der Porträtkamera: brennt nur, während sie rendert (nachts sonst schwarz)
            var lichtGo = new GameObject("Portraetlicht"); lichtGo.transform.SetParent(kamGo.transform, false); lichtGo.transform.localPosition = new Vector3(0.3f, 0.5f, 0f);
            var licht = lichtGo.AddComponent<Light>(); licht.type = LightType.Point; licht.range = 6f; licht.intensity = 0f; licht.color = new Color(1f, 0.92f, 0.82f); licht.shadows = LightShadows.None; licht.enabled = false;
            var zusatz = kamGo.AddComponent<UniversalAdditionalCameraData>(); zusatz.renderPostProcessing = false; zusatz.antialiasing = AntialiasingMode.None;
            var kachelKamGo = new GameObject("Kachel-Kamera"); var kachelKam = kachelKamGo.AddComponent<Camera>();
            kachelKam.fieldOfView = 28f; kachelKam.nearClipPlane = 0.05f; kachelKam.farClipPlane = 60f; kachelKam.depth = -9; kachelKam.enabled = false;
            kachelKam.clearFlags = CameraClearFlags.SolidColor; kachelKam.backgroundColor = new Color(0.16f, 0.2f, 0.14f); kachelKam.cullingMask = ~(1 << schildebene) & ~(1 << Partikel.Effektebene);
            var kz = kachelKamGo.AddComponent<UniversalAdditionalCameraData>(); kz.renderPostProcessing = false; kz.antialiasing = AntialiasingMode.None;

            var a = leinwand.gameObject.AddComponent<Auswahl>();
            // Holzrahmen (ElevenLabs, Tools/auswahlrahmen.py) über allem, Ecken fest, Seiten gekachelt, ragt mit den Feuersteinspitzen etwas hinaus
            var holz = HolzrahmenSprite();
            if (holz != null)
            {
                var hr = SpielstatusBauer.Bild(fenster.transform, "Holzrahmen", Color.white); hr.sprite = holz; hr.type = Image.Type.Tiled; hr.fillCenter = false; hr.pixelsPerUnitMultiplier = 1.7f; hr.raycastTarget = false;   // Seiten gekachelt, nicht gestreckt (sonst verzerrt das Muster)
                hr.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                var hrt = hr.rectTransform; hrt.anchorMin = Vector2.zero; hrt.anchorMax = Vector2.one; hrt.offsetMin = new Vector2(-6f, -6f); hrt.offsetMax = new Vector2(6f, 6f);
                hr.transform.SetAsLastSibling();
            }
            a.Portraetkamera = kam; a.Portraet = portraet; a.Fenster = frt; a.Bildrahmen = bildrahmen; a.NameText = name; a.AlterText = alter; a.GruppeText = gruppe;
            a.VerfassungText = verf; a.VerfassungBalken = fuellung; a.TaetigkeitText = tut; a.AngebotText = angebot; a.ListeText = liste; a.Rahmen = rahmenGo.rectTransform; a.Gesperrt = gesperrt;
            a.Kacheln = kachelnGo.GetComponent<RectTransform>(); a.Kachelkamera = kachelKam; a.Schrift = font;
            a.GeschlechtBild = geschlecht; a.ZeichenMaennlich = Maennlich(); a.ZeichenWeiblich = Weiblich();
            a.TempoBalken = tempo; a.KraftBalken = kraft; a.EnergieBalken = energie; a.MuedeBalken = muede; a.KoerperText = koerper; a.Portraetlicht = licht;
            a.SpeicherBalken = System.Array.ConvertAll(speicher, z => z.balken); a.SpeicherTitel = System.Array.ConvertAll(speicher, z => z.titel); a.SpeicherWert = System.Array.ConvertAll(speicher, z => z.wert);
            return a;
        }
    }
}
