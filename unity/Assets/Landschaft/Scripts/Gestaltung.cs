using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Design-System „Stämme – Gestaltung“: die eine Quelle für Farben, Schrift, Abstände, Radien, Bewegung und
    /// Lautstärken der Oberfläche. Builder und Laufzeitskripte holen ihre Werte hier, statt sie selbst zu setzen.
    /// Stil: Höhlenmalerei, Ocker und Kreide auf dunklem Stein, Rahmen aus Holz und Leder.
    /// Wiki: Gestaltung.md; als Artifact „Stämme – Gestaltung“.
    /// </summary>
    public static class Gestaltung
    {
        // ── Schrift ─────────────────────────────────────────────────────────────────────────────────────────
        /// <summary>Die eine Schriftgröße, in Einheiten der 1600er Kopfleiste. Auf dem Bildschirm: Schrift · scaleFactor · Spielstatus.Skala
        /// (siehe <see cref="Schriftmass"/>). Hervorhebung nur über Fettdruck und Farbe, nie über die Größe.</summary>
        public const int Schrift = 12;
        public const string Schriftart = "LegacyRuntime.ttf";
        public static readonly Vector2 SchattenVersatz = new Vector2(1f, -1f);
        public static readonly Color Schatten = new Color(0f, 0f, 0f, 0.8f);

        // ── Farben ──────────────────────────────────────────────────────────────────────────────────────────
        /// <summary>Grund der Kopfleiste und des Einstellungsknopfs: dunkler Stein, durchscheinend.</summary>
        public static readonly Color Grund = new Color(0.09f, 0.07f, 0.05f, 0.66f);
        /// <summary>Grund für Hinweisfeld (fast deckend).</summary>
        public static readonly Color Hinweisgrund = new Color(0.07f, 0.06f, 0.05f, 0.94f);
        /// <summary>Grund für Fenster, Banner, Auswahlfelder (grünlich dunkel).</summary>
        public static readonly Color Fenstergrund = new Color(0.06f, 0.07f, 0.06f, 0.9f);
        public static readonly Color Stein = Hex(0x3a3029), Steinrand = Hex(0x6b5844), Ocker = Hex(0xe0a04a), Kreide = Hex(0xf2e6d0), Roetel = Hex(0xc9553b);
        /// <summary>Holzrahmen (Auswahlfenster, Kacheln, Kompassring ohne Bild).</summary>
        public static readonly Color Holz = new Color(0.62f, 0.45f, 0.24f);
        public static readonly Color Text = new Color(0.95f, 0.93f, 0.88f), TextGedaempft = new Color(0.65f, 0.63f, 0.58f), Titel = new Color(0.86f, 0.78f, 0.6f);
        public static readonly Color Plus = new Color(0.55f, 0.9f, 0.45f), Minus = new Color(1f, 0.5f, 0.4f), Warnung = new Color(1f, 0.35f, 0.3f);
        public static readonly Color BalkenGruen = new Color(0.45f, 0.78f, 0.35f), BalkenGelb = new Color(0.9f, 0.8f, 0.3f), BalkenOrange = new Color(0.95f, 0.6f, 0.25f), BalkenRot = new Color(0.9f, 0.3f, 0.25f);
        /// <summary>Gewählt (Strategieknopf, Zeile der Sammelauswahl): warmes Gold.</summary>
        public static readonly Color Gold = new Color(0.96f, 0.82f, 0.48f);

        // ── Maße ────────────────────────────────────────────────────────────────────────────────────────────
        public const float AbstandXS = 3f, AbstandS = 6f, AbstandM = 8f, AbstandL = 12f, AbstandXL = 16f;
        /// <summary>Eckenradius der Bildkacheln, Anteil der Kantenlänge.</summary>
        public const float KachelRadius = 0.16f;
        /// <summary>Höhe der Kopfleiste in Leisteneinheiten; Zeilenhöhe für Listen aus der Schrift.</summary>
        public const float Leistenhoehe = 60f;
        public static float Zeile => Schrift * 2f;

        // ── Bewegung ────────────────────────────────────────────────────────────────────────────────────────
        public const float Puls = 0.7f, PulsGroesse = 2.2f, Meldungsdauer = 6f, Ueberblenden = 0.5f;

        // ── Ton (Grundlautstärken der Geräuschgruppen, 0–1) ────────────────────────────────────────────────
        public const float TonGesamt = 1f, TonUmgebung = 0.55f, TonWetter = 0.7f, TonAuswahl = 0.8f, TonDonner = 0.9f, TonTiere = 0.8f;

        public static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
    }
}
