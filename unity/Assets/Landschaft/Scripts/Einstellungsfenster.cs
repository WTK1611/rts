using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Landschaft
{
    /// <summary>
    /// Einstellungsfenster unter dem Steinknopf oben rechts (Spielstatus): oben der Modellstil (Knöpfe Low-Poly und Meshy,
    /// <see cref="Modellstil"/>), darunter sechs Regler für die Lautstärke – Gesamt, Umgebung,
    /// Wetter, Tierrufe, Donner und Auswahllaute. Ein Klick auf den Knopf öffnet und schließt es, Escape oder ein Klick daneben
    /// schließt es. Die Werte gelten sofort (Geraeusche, Tierrufe, Gewitter) und bleiben über PlayerPrefs „Staemme.Ton.&lt;Schlüssel&gt;“
    /// erhalten; „Standard“ setzt alle auf die Vorgaben aus <see cref="Gestaltung"/> zurück.
    /// </summary>
    public sealed class Einstellungsfenster : MonoBehaviour
    {
        public static Einstellungsfenster Aktiv;
        /// <summary>Das Fenster ist sichtbar (der Knopf bleibt dann gedrückt).</summary>
        public static bool Offen => Aktiv != null && Aktiv.Fenster != null && Aktiv.Fenster.gameObject.activeSelf;
        /// <summary>Werte in PlayerPrefs schreiben (Tests schalten es ab, damit die Einstellungen des Spielers bleiben).</summary>
        public static bool Merken = true;

        public static readonly string[] Schluessel = { "Gesamt", "Umgebung", "Wetter", "Tiere", "Donner", "Auswahl" };
        public static readonly string[] Titel = { "Gesamtlautstärke", "Umgebung (Natur, Tag und Nacht)", "Wetter (Wind, Regen, Schnee)", "Tierrufe", "Donner", "Auswahllaute" };

        [System.Serializable]
        public class Schieber
        {
            public string Schluessel; public RectTransform Feld, Spur, Griff; public Image Fuellung; public Text Wert;
        }

        public RectTransform Fenster, Schliessen, Standard;
        [Tooltip("Knöpfe des Modellstils")] public Image StilLowPoly, StilMeshy;
        public Spielstatus Status;
        public Schieber[] Regler = new Schieber[0];
        int ziehen = -1;

        void OnEnable() { Aktiv = this; Spielstatus.EinstellungenGeklickt += Umschalten; }
        void OnDisable() { Spielstatus.EinstellungenGeklickt -= Umschalten; if (Aktiv == this) Aktiv = null; }

        void Start()
        {
            foreach (var k in Schluessel) if (PlayerPrefs.HasKey(Prefs(k))) Anwenden(k, PlayerPrefs.GetFloat(Prefs(k)));   // gespeicherte Werte
            if (Fenster != null) Fenster.gameObject.SetActive(false);
        }

        public static string Prefs(string k) => "Staemme.Ton." + k;

        public static float Vorgabe(string k)
        {
            switch (k)
            {
                case "Gesamt": return Gestaltung.TonGesamt;
                case "Umgebung": return Gestaltung.TonUmgebung;
                case "Wetter": return Gestaltung.TonWetter;
                case "Tiere": return Gestaltung.TonTiere;
                case "Donner": return Gestaltung.TonDonner;
                case "Auswahl": return Gestaltung.TonAuswahl;
            }
            return 1f;
        }

        static Gewitter Donner() => Wetter.Aktiv != null ? Wetter.Aktiv.GetComponent<Gewitter>() : null;

        /// <summary>Wert, wie er gerade im Spiel gilt (sonst die Vorgabe).</summary>
        public static float Aktuell(string k)
        {
            var g = Geraeusche.Aktiv;
            switch (k)
            {
                case "Gesamt": if (g != null) return g.Gesamt; break;
                case "Umgebung": if (g != null) return g.Umgebung; break;
                case "Wetter": if (g != null) return g.WetterLaut; break;
                case "Auswahl": if (g != null) return g.Auswahl; break;
                case "Tiere": if (Tierrufe.Aktiv != null) return Tierrufe.Aktiv.Lautstaerke; break;
                case "Donner": var d = Donner(); if (d != null) return d.Lautstaerke; break;
            }
            return Vorgabe(k);
        }

        /// <summary>Setzt einen Wert im Spiel (0–1) ohne ihn zu speichern.</summary>
        public static void Anwenden(string k, float v)
        {
            v = Mathf.Clamp01(v); var g = Geraeusche.Aktiv;
            switch (k)
            {
                case "Gesamt": if (g != null) g.Gesamt = v; break;
                case "Umgebung": if (g != null) g.Umgebung = v; break;
                case "Wetter": if (g != null) g.WetterLaut = v; break;
                case "Auswahl": if (g != null) g.Auswahl = v; break;
                case "Tiere": if (Tierrufe.Aktiv != null) Tierrufe.Aktiv.Lautstaerke = v; break;
                case "Donner": var d = Donner(); if (d != null) d.Lautstaerke = v; break;
            }
        }

        /// <summary>Setzt und merkt einen Wert (Regler).</summary>
        public static void Setze(string k, float v)
        {
            v = Mathf.Clamp01(v); Anwenden(k, v);
            if (Merken) PlayerPrefs.SetFloat(Prefs(k), v);
        }

        /// <summary>Alle Werte zurück auf die Vorgaben; gespeicherte Werte werden gelöscht.</summary>
        public static void Zuruecksetzen()
        {
            foreach (var k in Schluessel) { Anwenden(k, Vorgabe(k)); if (Merken) PlayerPrefs.DeleteKey(Prefs(k)); }
        }

        /// <summary>Anteil 0–1 einer Bildschirmstelle auf einer Reglerspur (links 0, rechts 1).</summary>
        public static float Anteil(RectTransform spur, Vector2 bildschirm, Camera cam = null)
        {
            if (spur == null || spur.rect.width <= 0f) return 0f;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(spur, bildschirm, cam, out var lp);
            return Mathf.Clamp01((lp.x - spur.rect.xMin) / spur.rect.width);
        }

        public static string Prozent(float v) => Mathf.RoundToInt(Mathf.Clamp01(v) * 100f) + " %";

        public void Umschalten() { if (Offen) Schliesse(); else Oeffne(); }
        public void Oeffne() { if (Fenster == null) return; Fenster.gameObject.SetActive(true); Fenster.SetAsLastSibling(); Einpassen(); Zeige(); }
        public void Schliesse() { ziehen = -1; if (Fenster != null) Fenster.gameObject.SetActive(false); }

        static bool In(RectTransform rt, Vector2 p) => rt != null && rt.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(rt, p, null);

        void Update()
        {
            if (Fenster == null || !Fenster.gameObject.activeSelf) { ziehen = -1; return; }
            Einpassen();
            var kb = Keyboard.current; var maus = Mouse.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) { Schliesse(); return; }
            if (maus != null)
            {
                var pos = maus.position.ReadValue();
                if (maus.leftButton.wasPressedThisFrame)
                {
                    ziehen = -1;
                    for (int i = 0; i < Regler.Length && ziehen < 0; i++) if (In(Regler[i].Feld, pos)) ziehen = i;
                    if (ziehen < 0)
                    {
                        if (In(Schliessen, pos)) { Schliesse(); return; }
                        if (StilLowPoly != null && In(StilLowPoly.rectTransform, pos)) Modellstil.Setze(false);
                        else if (StilMeshy != null && In(StilMeshy.rectTransform, pos)) Modellstil.Setze(true);
                        else
                        if (In(Standard, pos)) Zuruecksetzen();
                        else if (!In(Fenster, pos) && !(Status != null && In(Status.Einstellungen, pos))) { Schliesse(); return; }   // Klick daneben
                    }
                }
                if (ziehen >= 0)
                {
                    if (!maus.leftButton.isPressed) ziehen = -1;
                    else Setze(Regler[ziehen].Schluessel, Anteil(Regler[ziehen].Spur, pos));
                }
            }
            Zeige();
        }

        /// <summary>Unter dem Knopf, rechtsbündig, so groß wie die Kopfleiste (Spielstatus.Skala).</summary>
        void Einpassen()
        {
            if (Status == null || Status.Einstellungen == null) return;
            float k = Status.Skala; Fenster.localScale = new Vector3(k, k, 1f);
            var ek = new Vector3[4]; Status.Einstellungen.GetWorldCorners(ek);
            float sf = Status.Leinwand != null ? Status.Leinwand.scaleFactor : 1f;
            Fenster.position = new Vector3(ek[3].x - 8f * sf, ek[3].y - 6f * sf, 0f);
        }

        /// <summary>Gewählter Stilknopf hell mit goldener Kante, der andere gedämpft.</summary>
        static void Stilknopf(Image k, bool an)
        {
            if (k == null) return;
            k.color = an ? new Color(0.62f, 0.5f, 0.3f, 1f) : new Color(0.3f, 0.26f, 0.22f, 1f);
            var kante = k.transform.Find("Kante"); if (kante != null) kante.GetComponent<Image>().color = an ? Gestaltung.Gold : new Color(1f, 1f, 1f, 0.35f);
            var t = k.GetComponentInChildren<Text>(); if (t != null) t.color = an ? Gestaltung.Text : Gestaltung.TextGedaempft;
        }

        /// <summary>Füllung, Griff und Prozentzahl jedes Reglers nach dem geltenden Wert.</summary>
        public void Zeige()
        {
            Stilknopf(StilMeshy, Modellstil.MeshyAn); Stilknopf(StilLowPoly, !Modellstil.MeshyAn);
            foreach (var r in Regler)
            {
                float v = Aktuell(r.Schluessel);
                if (r.Fuellung != null) { var rt = r.Fuellung.rectTransform; rt.anchorMin = Vector2.zero; rt.anchorMax = new Vector2(v, 1f); rt.offsetMin = rt.offsetMax = Vector2.zero; }
                if (r.Griff != null) { r.Griff.anchorMin = r.Griff.anchorMax = new Vector2(v, 0.5f); r.Griff.anchoredPosition = Vector2.zero; }
                if (r.Wert != null) r.Wert.text = Prozent(v);
            }
        }
    }
}
