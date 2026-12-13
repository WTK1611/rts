using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Landschaft.EditorTools
{
    /// <summary>
    /// Baut die runde Minikarte unten rechts (nach dem ElevenLabs-Konzept in Docs/Modelle/Minikarte_konzept_elevenlabs.png):
    /// Kartenkamera von oben, runde Maske, schwarzer Nebel des Unbekannten, Holzring mit vier Plaketten N, O, S, W,
    /// Keil für die Spielkamera, oranger Lagerpunkt. Die Formen (Ring, Scheibe, Keil, Plakette) werden einmal als
    /// PNG-Sprites unter UI/Icons abgelegt.
    /// </summary>
    public static class MinikarteBauer
    {
        public static Minikarte Baue(Transform leinwand, Font font, float radius, float kameraHoehe, Spielkamera spiel, Vector3 lager)
        {
            const float groesse = 210f, rand = 14f;
            var halter = new GameObject("Minikarte", typeof(RectTransform)); halter.transform.SetParent(leinwand, false);
            var hrt = halter.GetComponent<RectTransform>();
            hrt.anchorMin = hrt.anchorMax = new Vector2(1f, 0f); hrt.pivot = new Vector2(1f, 0f);
            hrt.anchoredPosition = new Vector2(-16f, 14f); hrt.sizeDelta = new Vector2(groesse + 2f * rand, groesse + 2f * rand);
            halter.AddComponent<Hoehenskala>();   // wächst und schrumpft mit der Bildschirmhöhe (gebaute Größe bei 900 px)

            // runde Maske mit der Karte darin
            var maske = SpielstatusBauer.Bild(halter.transform, "Maske", Color.white); maske.sprite = Scheibe();
            var mrt = maske.rectTransform; mrt.anchorMin = mrt.anchorMax = new Vector2(0.5f, 0.5f); mrt.sizeDelta = new Vector2(groesse, groesse);
            maske.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var karte = Roh(maske.transform, "Karte"); karte.color = Color.white;
            var nebel = Roh(maske.transform, "Nebel"); nebel.color = Color.white;
            var punkte = new GameObject("Punkte", typeof(RectTransform)); punkte.transform.SetParent(maske.transform, false);
            var prt = punkte.GetComponent<RectTransform>(); prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f); prt.sizeDelta = Vector2.zero;
            var lager_ = SpielstatusBauer.Bild(maske.transform, "Lager", new Color(1f, 0.6f, 0.15f)); lager_.sprite = Scheibe();
            lager_.rectTransform.anchorMin = lager_.rectTransform.anchorMax = new Vector2(0.5f, 0.5f); lager_.rectTransform.sizeDelta = new Vector2(7f, 7f);
            var keil = SpielstatusBauer.Bild(maske.transform, "Keil", new Color(1f, 1f, 1f, 0.75f)); keil.sprite = Keil();
            keil.rectTransform.anchorMin = keil.rectTransform.anchorMax = new Vector2(0.5f, 0.5f); keil.rectTransform.pivot = new Vector2(0.5f, 0.15f); keil.rectTransform.sizeDelta = new Vector2(22f, 22f);

            // Holzring mit Seil und vier Plaketten
            var gemalt = Kompassring();   // ElevenLabs-Bild (Tools/kompassring.py); sonst der gezeichnete Ring, holzfarben getönt
            var ring = SpielstatusBauer.Bild(halter.transform, "Ring", gemalt != null ? Color.white : new Color(0.62f, 0.45f, 0.24f)); ring.sprite = gemalt != null ? gemalt : Ring();
            var rrt = ring.rectTransform; rrt.anchorMin = rrt.anchorMax = new Vector2(0.5f, 0.5f); rrt.sizeDelta = new Vector2(groesse + 2f * rand, groesse + 2f * rand);
            string[] namen = { "N", "O", "S", "W" }; Vector2[] richt = { Vector2.up, Vector2.right, Vector2.down, Vector2.left };
            var plaketten = new RectTransform[4];
            for (int i = 0; i < 4; i++)
            {
                var pl = SpielstatusBauer.Bild(halter.transform, "Plakette_" + namen[i], new Color(0.93f, 0.86f, 0.70f)); pl.sprite = Plakette();
                var plrt = pl.rectTransform; plrt.anchorMin = plrt.anchorMax = new Vector2(0.5f, 0.5f); plrt.sizeDelta = new Vector2(22f, 22f);
                plrt.anchoredPosition = richt[i] * (groesse * 0.5f + rand * 0.5f); plaketten[i] = plrt;
                var t = SpielstatusBauer.SchriftFest(pl.transform, namen[i], font, 13, new Color(0.25f, 0.16f, 0.08f), FontStyle.Bold);
                t.alignment = TextAnchor.MiddleCenter; var trt = t.rectTransform; trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = trt.offsetMax = Vector2.zero;
                Object.DestroyImmediate(t.GetComponent<Shadow>());
            }

            // Kartenkamera: senkrecht von oben, unter den Wolken, Norden (+z) oben
            var kamGo = new GameObject("Minikarten-Kamera"); kamGo.transform.position = new Vector3(0f, kameraHoehe, 0f);
            kamGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var kam = kamGo.AddComponent<Camera>();
            kam.orthographic = true; kam.cullingMask = ~(1 << AuswahlBauer.Schildebene()) & ~(1 << Partikel.Effektebene); kam.orthographicSize = radius; kam.nearClipPlane = 0.3f; kam.farClipPlane = kameraHoehe + 30f;
            kam.clearFlags = CameraClearFlags.SolidColor; kam.backgroundColor = new Color(0.2f, 0.42f, 0.68f); kam.depth = -10; kam.enabled = false;
            var zusatz = kamGo.AddComponent<UniversalAdditionalCameraData>(); zusatz.renderPostProcessing = false; zusatz.renderShadows = false; zusatz.antialiasing = AntialiasingMode.None;

            var mk = halter.AddComponent<Minikarte>();
            mk.Kartenkamera = kam; mk.Karte = karte; mk.Nebel = nebel; mk.Keil = keil.rectTransform; mk.Lagerpunkt = lager_.rectTransform; mk.Punkte = prt;
            mk.Punktbild = Scheibe(); mk.Spiel = spiel; mk.Radius = radius; mk.Lager = lager;
            mk.Maske = maske.rectTransform; mk.Plaketten = plaketten;   // dreht sich mit der Kamera (Q/E)
            return mk;
        }

        static RawImage Roh(Transform eltern, string name)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(eltern, false);
            var r = go.AddComponent<RawImage>(); r.raycastTarget = false;
            var rt = r.rectTransform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            return r;
        }

        static Sprite Scheibe() => SpielstatusBauer.Form("Scheibe", 128, (x, y, n) =>
        {
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
            return new Color(1f, 1f, 1f, Mathf.Clamp01(n / 2f - d));
        });

        public const string KompassringPfad = "Assets/Landschaft/UI/Minikarte/Kompassring.png";

        /// <summary>Gemalter Holzring mit Lederschnur (ElevenLabs, polar auf Karte 210 px und Rand 14 px gelegt mit
        /// unity/Tools/kompassring.py); null, wenn die Datei fehlt.</summary>
        static Sprite Kompassring()
        {
            var ti = UnityEditor.AssetImporter.GetAtPath(KompassringPfad) as UnityEditor.TextureImporter;
            if (ti == null) return null;
            if (ti.textureType != UnityEditor.TextureImporterType.Sprite || ti.alphaIsTransparency == false)
            { ti.textureType = UnityEditor.TextureImporterType.Sprite; ti.mipmapEnabled = true; ti.alphaIsTransparency = true; ti.SaveAndReimport(); }
            return UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(KompassringPfad);
        }

        /// <summary>Ring mit heller Holzmaserung und dunkler Seilkante innen und außen.</summary>
        static Sprite Ring() => SpielstatusBauer.Form("Ring", 256, (x, y, n) =>
        {
            var m = new Vector2(n / 2f, n / 2f); var p = new Vector2(x + 0.5f, y + 0.5f);
            float d = Vector2.Distance(p, m), aussen = n / 2f, innen = aussen - n * 0.058f;
            float a = Mathf.Clamp01(aussen - d) * Mathf.Clamp01(d - innen);
            float w = Mathf.Atan2(p.y - m.y, p.x - m.x);
            float maser = 0.85f + 0.15f * Mathf.PerlinNoise(Mathf.Cos(w) * 6f + 3f, Mathf.Sin(w) * 6f + 3f);
            bool kante = d > aussen - 2.2f || d < innen + 2.2f;
            float hell = kante ? 0.55f : maser;
            return new Color(hell, hell, hell, a);
        });

        static Sprite Keil() => SpielstatusBauer.Form("Keil", 64, (x, y, n) =>
        {   // Spitze unten in der Mitte (Zielpunkt), Öffnung nach oben: Sichtkegel der Kamera
            float px = (x + 0.5f) / n - 0.5f, py = (y + 0.5f) / n - 0.15f;
            if (py < 0f || py > 0.85f) return Color.clear;
            float halb = py * 0.55f;
            float a = Mathf.Clamp01((halb - Mathf.Abs(px)) * n) * Mathf.Clamp01((0.85f - py) * n) * Mathf.Lerp(1f, 0.25f, py / 0.85f);
            return new Color(1f, 1f, 1f, a);
        });

        static Sprite Plakette() => SpielstatusBauer.Form("Plakette", 64, (x, y, n) =>
        {
            float r = n * 0.18f; var p = new Vector2(x + 0.5f, y + 0.5f);
            var q = new Vector2(Mathf.Clamp(p.x, r, n - r), Mathf.Clamp(p.y, r, n - r));
            float d = Vector2.Distance(p, q) - r; float a = Mathf.Clamp01(-d + 0.5f);
            bool kante = d > -2.5f; float hell = kante ? 0.45f : 1f;
            return new Color(hell, hell, hell, a);
        });
    }
}
