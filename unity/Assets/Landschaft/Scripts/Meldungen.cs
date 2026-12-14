using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Landschaft
{
    /// <summary>
    /// Meldungen über der Statusleiste: eine Zeile je Ereignis (Abgeliefertes, Jagdbeute, Tagesbeginn …), die neueste
    /// unten; ältere rücken nach oben und verblassen dabei. Jede Zeile bleibt <see cref="Dauer"/> Sekunden, die letzten
    /// zwei davon blendet sie aus und steigt weiter. Höchstens <see cref="Hoechstens"/> Zeilen zugleich.
    /// Aufruf von überall: <c>Meldungen.Melde("…")</c>; ohne Meldungsleiste in der Szene wird nur der Verlauf geführt.
    /// </summary>
    public sealed class Meldungen : MonoBehaviour
    {
        public static Meldungen Aktiv { get; private set; }
        /// <summary>Die letzten Meldungen (für Tests und spätere Anzeigen), älteste zuerst.</summary>
        public static readonly List<string> Verlauf = new List<string>();
        public float Dauer = Gestaltung.Meldungsdauer, Zeile = Gestaltung.Zeile;
        public int Hoechstens = 6;
        public Font Schrift;
        public static readonly Color Farbe = new Color(0.96f, 0.91f, 0.8f), FarbeTag = new Color(1f, 0.85f, 0.45f);

        sealed class Eintrag { public Text Text; public float Alter; public float Y; public Color Farbe; }
        readonly List<Eintrag> eintraege = new List<Eintrag>();
        bool warNacht = true, erstesBild = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zuruecksetzen() { Verlauf.Clear(); Aktiv = null; }

        void OnEnable() { Aktiv = this; }
        void OnDisable() { if (Aktiv == this) Aktiv = null; }

        /// <summary>Meldungsleiste mittig unten über der Statusleiste anlegen (y = Abstand vom unteren Rand).</summary>
        public static Meldungen Baue(Transform leinwand, Font font, float y)
        {
            var go = new GameObject("Meldungen", typeof(RectTransform)); go.transform.SetParent(leinwand, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, y); rt.sizeDelta = new Vector2(760f, 0f);
            var m = go.AddComponent<Meldungen>(); m.Schrift = font; return m;
        }

        public static void Melde(string text) => Melde(text, Farbe);

        public static void Melde(string text, Color farbe)
        {
            if (string.IsNullOrEmpty(text)) return;
            Verlauf.Add(text); if (Verlauf.Count > 50) Verlauf.RemoveAt(0);
            if (Aktiv != null) Aktiv.Neu(text, farbe);
        }

        void Neu(string text, Color farbe)
        {
            var go = new GameObject("Meldung", typeof(RectTransform)); go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f); rt.sizeDelta = new Vector2(760f, Zeile);
            var t = go.AddComponent<Text>(); t.font = Schrift != null ? Schrift : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = Gestaltung.Schrift; t.fontStyle = FontStyle.Bold; t.alignment = TextAnchor.MiddleCenter; t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.raycastTarget = false; t.text = text; t.color = farbe;
            var sch = go.AddComponent<Shadow>(); sch.effectColor = new Color(0f, 0f, 0f, 0.85f); sch.effectDistance = new Vector2(1f, -1f);
            eintraege.Add(new Eintrag { Text = t, Alter = 0f, Y = -Zeile * 0.5f, Farbe = farbe });
            while (eintraege.Count > Hoechstens) { Destroy(eintraege[0].Text.gameObject); eintraege.RemoveAt(0); }
        }

        void Update()
        {
            Tagesbeginn();
            float dt = Time.unscaledDeltaTime;
            for (int i = eintraege.Count - 1; i >= 0; i--)
            {
                var e = eintraege[i];
                e.Alter += dt;
                if (e.Alter >= Dauer) { Destroy(e.Text.gameObject); eintraege.RemoveAt(i); continue; }
                int vonUnten = eintraege.Count - 1 - i;                       // Platz im Stapel, neueste unten
                float aus = Mathf.Clamp01((e.Alter - (Dauer - 2f)) / 2f);       // letzte zwei Sekunden: ausblenden
                float ziel = vonUnten * Zeile + aus * Zeile * 1.5f;             // und dabei weiter nach oben
                e.Y = Mathf.Lerp(e.Y, ziel, 1f - Mathf.Exp(-10f * dt));
                ((RectTransform)e.Text.transform).anchoredPosition = new Vector2(0f, e.Y);
                float ein = Mathf.Clamp01(e.Alter / 0.25f);
                var c = e.Farbe; c.a = ein * (1f - aus) * Mathf.Lerp(1f, 0.6f, Mathf.Clamp01(vonUnten / (float)Hoechstens)); e.Text.color = c;
            }
        }

        /// <summary>Wenn die Nacht endet: Tagesmeldung mit der Zusammensetzung des Stamms.</summary>
        void Tagesbeginn()
        {
            bool nacht = Wirtschaft.Nacht;
            if (erstesBild) { erstesBild = false; warNacht = nacht; return; }
            if (warNacht && !nacht) Melde(Tagestext(), FarbeTag);
            warNacht = nacht;
        }

        /// <summary>„Ein neuer Tag beginnt. Der Stamm besteht aus 3 Männern, 4 Frauen und 5 Kindern.“ (Kinder: unter 16)</summary>
        public static string Tagestext()
        {
            int m = 0, f = 0, k = 0;
            foreach (var p in Person.Alle)
            {
                if (p == null || !p.isActiveAndEnabled) continue;
                if (p.Alter < 16) k++; else if (p.Maennlich) m++; else f++;
            }
            return $"Ein neuer Tag beginnt. Der Stamm besteht aus {Zahl(m, "Mann", "Männern")}, {Zahl(f, "Frau", "Frauen")} und {Zahl(k, "Kind", "Kindern")}.";
        }

        static string Zahl(int n, string eins, string viele) => n == 1 ? (eins == "Frau" ? "einer " : "einem ") + eins : (n == 0 ? "keinen " : n + " ") + viele;

        /// <summary>„Beeren sammeln“ → „hat Beeren gesammelt“; unbekannte Verben: „hat gebracht“.</summary>
        public static string Getan(string aufgabe)
        {
            if (string.IsNullOrEmpty(aufgabe)) return "hat etwas gebracht";
            int leer = aufgabe.LastIndexOf(' ');
            string sache = leer > 0 ? aufgabe.Substring(0, leer) : "", verb = leer > 0 ? aufgabe.Substring(leer + 1) : aufgabe;
            string partizip = verb switch
            {
                "sammeln" => "gesammelt", "suchen" => "gesucht", "holen" => "geholt", "fangen" => "gefangen", "jagen" => "gejagt",
                "fällen" => "gefällt", "graben" => "gegraben", "pflücken" => "gepflückt", "schlagen" => "geschlagen", _ => null
            };
            return partizip == null ? "hat " + aufgabe + " erledigt" : "hat " + (sache.Length > 0 ? sache + " " : "") + partizip;
        }
    }
}
