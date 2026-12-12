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

        public static Auswahl Baue(Transform leinwand, Font font, RectTransform[] gesperrt)
        {
            int schildebene = Schildebene();
            var fenster = SpielstatusBauer.Bild(leinwand, "Auswahlfenster", new Color(0.06f, 0.07f, 0.06f, 0.9f));
            var frt = fenster.rectTransform; frt.anchorMin = frt.anchorMax = new Vector2(0f, 0.5f); frt.pivot = new Vector2(0f, 0.5f);
            frt.anchoredPosition = new Vector2(14f, 0f); frt.sizeDelta = new Vector2(200f, 0f);
            var spalte = fenster.gameObject.AddComponent<VerticalLayoutGroup>(); spalte.padding = new RectOffset(10, 10, 10, 12); spalte.spacing = 5f;
            spalte.childControlWidth = true; spalte.childControlHeight = true; spalte.childForceExpandWidth = true; spalte.childForceExpandHeight = false;
            var fit = fenster.gameObject.AddComponent<ContentSizeFitter>(); fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var rahmen = SpielstatusBauer.Bild(fenster.transform, "Rahmen", new Color(0.62f, 0.45f, 0.24f));
            rahmen.gameObject.AddComponent<LayoutElement>().preferredHeight = 225f;
            var portraet = new GameObject("Portraet", typeof(RectTransform)).AddComponent<RawImage>(); portraet.transform.SetParent(rahmen.transform, false); portraet.raycastTarget = false;
            var prt = portraet.rectTransform; prt.anchorMin = Vector2.zero; prt.anchorMax = Vector2.one; prt.offsetMin = new Vector2(3f, 3f); prt.offsetMax = new Vector2(-3f, -3f);

            var name = SpielstatusBauer.Schrift(fenster.transform, "Name", font, 18, Color.white, FontStyle.Bold);
            var alter = SpielstatusBauer.Schrift(fenster.transform, "25 Jahre", font, 13, new Color(0.9f, 0.86f, 0.78f), FontStyle.Normal);
            var gruppe = SpielstatusBauer.Schrift(fenster.transform, "Erwachsen, männlich", font, 12, new Color(0.7f, 0.68f, 0.62f), FontStyle.Normal);
            var verf = SpielstatusBauer.Schrift(fenster.transform, "Verfassung: Gut", font, 13, Color.white, FontStyle.Bold);
            var spur = SpielstatusBauer.Bild(fenster.transform, "VerfassungSpur", new Color(1f, 1f, 1f, 0.15f));
            spur.gameObject.AddComponent<LayoutElement>().preferredHeight = 6f;
            var fuellung = SpielstatusBauer.Bild(spur.transform, "Fuellung", new Color(0.45f, 0.78f, 0.35f));
            var frt2 = fuellung.rectTransform; frt2.anchorMin = Vector2.zero; frt2.anchorMax = Vector2.one; frt2.offsetMin = frt2.offsetMax = Vector2.zero;
            var tut = SpielstatusBauer.Schrift(fenster.transform, "Arbeitet", font, 12, new Color(0.75f, 0.9f, 0.7f), FontStyle.Italic);
            var angebot = SpielstatusBauer.Schrift(fenster.transform, "Bietet: Holz", font, 10, new Color(0.85f, 0.78f, 0.6f), FontStyle.Normal);
            angebot.horizontalOverflow = HorizontalWrapMode.Wrap; angebot.verticalOverflow = VerticalWrapMode.Overflow;
            var liste = SpielstatusBauer.Schrift(fenster.transform, "", font, 11, new Color(0.85f, 0.85f, 0.8f), FontStyle.Normal); liste.supportRichText = true; liste.gameObject.SetActive(false);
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
            var zusatz = kamGo.AddComponent<UniversalAdditionalCameraData>(); zusatz.renderPostProcessing = false; zusatz.antialiasing = AntialiasingMode.None;
            var kachelKamGo = new GameObject("Kachel-Kamera"); var kachelKam = kachelKamGo.AddComponent<Camera>();
            kachelKam.fieldOfView = 28f; kachelKam.nearClipPlane = 0.05f; kachelKam.farClipPlane = 60f; kachelKam.depth = -9; kachelKam.enabled = false;
            kachelKam.clearFlags = CameraClearFlags.SolidColor; kachelKam.backgroundColor = new Color(0.16f, 0.2f, 0.14f); kachelKam.cullingMask = ~(1 << schildebene) & ~(1 << Partikel.Effektebene);
            var kz = kachelKamGo.AddComponent<UniversalAdditionalCameraData>(); kz.renderPostProcessing = false; kz.antialiasing = AntialiasingMode.None;

            var a = leinwand.gameObject.AddComponent<Auswahl>();
            a.Portraetkamera = kam; a.Portraet = portraet; a.Fenster = frt; a.NameText = name; a.AlterText = alter; a.GruppeText = gruppe;
            a.VerfassungText = verf; a.VerfassungBalken = fuellung; a.TaetigkeitText = tut; a.AngebotText = angebot; a.ListeText = liste; a.Rahmen = rahmenGo.rectTransform; a.Gesperrt = gesperrt;
            a.Kacheln = kachelnGo.GetComponent<RectTransform>(); a.Kachelkamera = kachelKam; a.Schrift = font;
            return a;
        }
    }
}
