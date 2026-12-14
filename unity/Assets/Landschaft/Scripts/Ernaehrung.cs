using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Rechenkern des Ernährungsmodells, ohne Zustand und damit testbar: Körpergröße und Gewicht nach Alter und
    /// Geschlecht, Grundumsatz nach Schofield (WHO/FAO), Tagesbedarf, Tätigkeitsfaktoren (Vielfache des Grundumsatzes),
    /// Kältezuschlag, Brennwert der Lebensmittel und die Verfassung als Mix aus Kraft, Energie und Müdigkeit.
    /// Ein Spieltag ist <see cref="TagDauer"/> Sekunden lang; alle Raten je Tag werden darauf umgerechnet.
    /// Der Zustand je Person liegt in <see cref="Koerper"/>.
    /// </summary>
    public static class Ernaehrung
    {
        /// <summary>Länge eines Spieltags in Sekunden (Tagesverlauf, sonst 480 s).</summary>
        public static float TagDauer => Tagesverlauf.Aktiv != null && Tagesverlauf.Aktiv.TagDauer > 0f ? Tagesverlauf.Aktiv.TagDauer : 480f;

        // ---------------------------------------------------------------- Körper
        static readonly (float alter, float m, float w)[] wachstum =
        {
            (0f, 0.62f, 0.61f), (1f, 0.75f, 0.74f), (3f, 0.95f, 0.94f), (8f, 1.25f, 1.24f), (15f, 1.60f, 1.54f),
            (20f, 1.66f, 1.56f), (55f, 1.66f, 1.56f), (70f, 1.62f, 1.52f),
        };

        /// <summary>Körpergröße in m nach Alter und Geschlecht (Wachstumstabelle, linear dazwischen).</summary>
        public static float Groesse(float alter, bool maennlich)
        {
            if (alter <= wachstum[0].alter) return maennlich ? wachstum[0].m : wachstum[0].w;
            for (int i = 1; i < wachstum.Length; i++)
                if (alter <= wachstum[i].alter)
                {
                    var a = wachstum[i - 1]; var b = wachstum[i]; float t = (alter - a.alter) / (b.alter - a.alter);
                    return Mathf.Lerp(maennlich ? a.m : a.w, maennlich ? b.m : b.w, t);
                }
            var l = wachstum[wachstum.Length - 1]; return maennlich ? l.m : l.w;
        }

        /// <summary>Body-Mass-Index des Normalgewichts (steinzeitlich schlank): Kinder 16, Jugendliche 19,5, Männer 21, Frauen 20,5, Alte 20.</summary>
        public static float BMI(float alter, bool maennlich) => alter < 12f ? 16f : alter < 18f ? 19.5f : alter < 55f ? (maennlich ? 21f : 20.5f) : 20f;
        /// <summary>BMI bei leerer Reserve (ausgezehrt).</summary>
        public const float BMIAusgezehrt = 13f;

        /// <summary>Normalgewicht in kg = BMI · Größe².</summary>
        public static float Gewicht(float alter, bool maennlich, float groesse) => BMI(alter, maennlich) * groesse * groesse;

        /// <summary>Feste Streuung je Person aus dem Namen: 0,96 … 1,04 (±4 % Körpergröße).</summary>
        public static float Streuung(string name)
        {
            unchecked { int h = 17; foreach (char c in name ?? "") h = h * 31 + c; return 1f + ((Mathf.Abs(h) % 81) - 40) / 1000f; }
        }

        /// <summary>Grundumsatz in kcal/Tag nach Schofield (WHO/FAO 1985), Gewicht in kg.</summary>
        public static float Grundumsatz(float gewicht, float alter, bool maennlich)
        {
            float w = gewicht;
            if (alter < 3f) return maennlich ? 59.5f * w - 30f : 58.3f * w - 31f;
            if (alter < 10f) return maennlich ? 22.7f * w + 495f : 22.5f * w + 499f;
            if (alter < 18f) return maennlich ? 17.5f * w + 651f : 12.2f * w + 746f;
            if (alter < 30f) return maennlich ? 15.3f * w + 679f : 14.7f * w + 496f;
            if (alter < 60f) return maennlich ? 11.6f * w + 879f : 8.7f * w + 829f;
            return maennlich ? 13.5f * w + 487f : 10.5f * w + 596f;
        }

        /// <summary>Üblicher Aktivitätsgrad (PAL) eines Tages bei Jägern und Sammlern: Kleinkind 1,4, Kind 1,6, Männer 1,8, Frauen 1,7, Alte 1,6.</summary>
        public static float PAL(float alter, bool maennlich) => alter < 5f ? 1.4f : alter < 12f ? 1.6f : alter < 55f ? (maennlich ? 1.8f : 1.7f) : 1.6f;

        /// <summary>Tagesbedarf in kcal = Grundumsatz · PAL (Bezugsgröße für Speicher und Anzeige).</summary>
        public static float Tagesbedarf(float grundumsatz, float alter, bool maennlich) => grundumsatz * PAL(alter, maennlich);

        // ---------------------------------------------------------------- Lebensmittel
        public struct Lebensmittel { public string Schluessel, Name, Portion; public float Kcal100, Kcal; }
        /// <summary>Brennwert je Lagereinheit: echte kcal/100 g mal eine feste Portion. Kräuter sind Heilmittel (0 kcal).</summary>
        public static readonly Lebensmittel[] Speisen =
        {
            new Lebensmittel { Schluessel = "Fleisch", Name = "Fleisch (Wild)", Portion = "1 kg",            Kcal100 = 150f, Kcal = 1500f },
            new Lebensmittel { Schluessel = "Fisch",   Name = "Fisch",          Portion = "0,8 kg essbar",   Kcal100 = 110f, Kcal = 880f },
            new Lebensmittel { Schluessel = "Nuesse",  Name = "Nüsse (Hasel)",  Portion = "0,2 kg",          Kcal100 = 630f, Kcal = 1260f },
            new Lebensmittel { Schluessel = "Honig",   Name = "Honig",          Portion = "0,25 kg",         Kcal100 = 300f, Kcal = 750f },
            new Lebensmittel { Schluessel = "Beeren",  Name = "Beeren",         Portion = "0,5 kg",          Kcal100 = 50f,  Kcal = 250f },
            new Lebensmittel { Schluessel = "Pilze",   Name = "Pilze",          Portion = "0,5 kg",          Kcal100 = 25f,  Kcal = 125f },
        };
        /// <summary>Reihenfolge beim Essen: Verderbliches zuerst.</summary>
        public static readonly string[] Speisefolge = { "Beeren", "Pilze", "Fisch", "Fleisch", "Nuesse", "Honig" };
        /// <summary>kcal einer Lagereinheit (0 für alles, was kein Essen ist).</summary>
        public static float Kcal(string schluessel) { foreach (var s in Speisen) if (s.Schluessel == schluessel) return s.Kcal; return 0f; }
        /// <summary>Wasserbedarf: 1 ml je verbrauchter kcal; 1 Einheit Wasser = 1 l.</summary>
        public const float MlJeKcal = 1f, MlJeEinheit = 1000f;

        // ---------------------------------------------------------------- Tätigkeit
        /// <summary>Tätigkeitsfaktor (Vielfaches des Grundumsatzes) aus dem Sammler-Zustand und der Aufgabe.</summary>
        public static float Faktor(string tut, string aufgabe, bool eilt = false, bool kaempft = false)
        {
            if (eilt) return 8f;
            switch (tut)
            {
                case "Schlafen": return 0.9f;
                case "Liegen": return 1.0f;
                case "Erholen": return 1.2f;
                case "Warten": case "Steht": case "Wache": return 1.4f;
                case "Abladen": return 2f;
                case "Hin": case "Gehen": case "ZumSchlafplatz": case "ZurWache": case "Folgen": case "Spielen": return 3f;
                case "Tanzen": return 4.5f;   // Reigen mit Sprüngen
                case "Singen": return 1.8f;
                case "Beten": return 1.3f;    // kniend
                case "Zurueck": return 4.5f;
                case "Pirsch": return 4f;
                case "Wurf": return 6f;
                case "Verteidigt": return kaempft ? 6.5f : 1.4f;
                case "Arbeiten": return Arbeit(aufgabe);
            }
            return 1.4f;
        }

        // ---------------------------------------------------------------- Feiern und Zusammenhalt
        /// <summary>Beim Feiern sinkt die Müdigkeit um 1/10 je Spielstunde, auch beim Tanzen (Schlaf: 1/7, Erholen am Feuer: 1/30).</summary>
        public const float FestErholung = 1f / 10f;
        /// <summary>Festmahl: wer feiert, isst schon, wenn seine Energie unter 60 % fällt (sonst 15 %).</summary>
        public const float FestImbiss = 0.6f;
        /// <summary>Opfergabe und Reste des Festmahls: zu allem, was beim Fest gegessen wird, gehen 25 % mehr aus dem Lager.</summary>
        public const float Opfergabe = 0.25f;
        /// <summary>Zusammenhalt: + 1/4 je Spielstunde Fest (bei allen am Festplatz), − 1/6 je Spieltag ohne Fest.</summary>
        public const float ZusammenhaltFest = 1f / 4f, ZusammenhaltSchwund = 1f / 6f;
        /// <summary>Leistungsfaktor aus dem Zusammenhalt: 0,94 bei 0, 1 bei 0,5, 1,06 bei 1 (die Leistung bleibt höchstens 1:
        /// ein starker Stamm trägt Müde und Hungrige mit, ein zerstrittener bremst alle).</summary>
        public static float ZusammenhaltLeistung(float z) => 0.94f + 0.12f * Mathf.Clamp01(z);
        /// <summary>Wie schnell man wach ermüdet: ×1,15 bei Zusammenhalt 0, ×1 bei 0,5, ×0,85 bei 1.</summary>
        public static float ZusammenhaltMuede(float z) => 1.15f - 0.3f * Mathf.Clamp01(z);
        public static float Zusammenhalt => Stamm.Aktiv != null ? Stamm.Aktiv.Zusammenhalt : 0.5f;

        /// <summary>Anteil der Mehrarbeit, der im Spiel zählt: die Figuren arbeiten den ganzen hellen Tag ohne Pause, echte Jäger und
        /// Sammler 4–7 Stunden. Wirksamer Faktor = 1 + (MET − 1) · 0,55; so ergibt ein voller Arbeitstag einen PAL von etwa 1,8–1,9.</summary>
        public const float Arbeitsanteil = 0.55f;
        /// <summary>Wirksamer Tätigkeitsfaktor aus dem MET-Wert (Schlafen und Liegen bleiben, wie sie sind).</summary>
        public static float Wirksam(float met) => met <= 1f ? met : 1f + (met - 1f) * Arbeitsanteil;

        /// <summary>Anzeigename einer Tätigkeit für das Profil („Zurueck“ → „Heimtragen“).</summary>
        public static string Anzeige(string tut)
        {
            switch (tut)
            {
                case "Hin": case "Gehen": return "Gehen"; case "Zurueck": return "Heimtragen"; case "ZumSchlafplatz": return "Zum Schlafplatz"; case "ZurWache": return "Zur Wache";
                case "Steht": case "Warten": return "Warten"; case "Verteidigt": return "Verteidigen"; case "Wurf": return "Speerwurf";
                case "Tanzen": return "Tanzen"; case "Singen": return "Singen"; case "Beten": return "Beten";
            }
            return tut;
        }

        /// <summary>Faktor der Arbeit am Ziel je Aufgabe.</summary>
        public static float Arbeit(string aufgabe)
        {
            switch (aufgabe)
            {
                case "Beeren sammeln": case "Pilze sammeln": case "Kräuter sammeln": case "Nüsse sammeln": case "Fische fangen": return 2.5f;
                case "Wasser holen": return 3f;
                case "Feuerstein suchen": return 3.5f;
                case "Holz sammeln": return 4f;
                case "Baum fällen": return 6f;
                case "Tiere jagen": return 4f;
            }
            return 2.5f;
        }

        /// <summary>Faktor des Handwerkers je Rezept (leer: wartet bzw. schläft).</summary>
        public static float Handwerk(string rezept)
        {
            switch (rezept)
            {
                case "Klinge": case "Faustkeil": return 3f;
                case "Speer": return 2.5f;
                case "Korb": return 2f;
                case "Zelt": return 3.5f;
            }
            return 1.4f;
        }

        /// <summary>Leichte Arbeit, die Kraftlose noch tun: Beeren, Pilze, Kräuter, Nüsse, Wasser, Fischen.</summary>
        public static bool Leicht(string aufgabe) => aufgabe == "Beeren sammeln" || aufgabe == "Pilze sammeln" || aufgabe == "Kräuter sammeln"
            || aufgabe == "Nüsse sammeln" || aufgabe == "Wasser holen" || aufgabe == "Fische fangen";

        /// <summary>Kältezuschlag: unter 15 °C +1 % je Grad, höchstens +25 %; am brennenden Feuer und im Zelt keiner.</summary>
        public static float Kaelte(float temperatur, bool geschuetzt) => geschuetzt ? 1f : 1f + Mathf.Clamp(15f - temperatur, 0f, 25f) / 100f;

        // ---------------------------------------------------------------- Verfassung
        /// <summary>Verfassung 0 … 1 = (0,35 · Kraft + 0,35 · Energie + 0,30 · Wachheit) · Lebensfaktor. Energie ist zu 60 % der
        /// Kurzzeitspeicher (voll ab der Hälfte) und zu 40 % die Reserve: mit leerem Magen, aber guter Reserve ist man nur angeschlagen.</summary>
        public static float Verfassung(float kraftRel, float energieS, float reserveAnteil, float muedigkeit, float lebensfaktor)
            => Mathf.Clamp01((0.35f * Mathf.Clamp01(kraftRel) + 0.35f * (0.6f * Mathf.Clamp01(energieS) + 0.4f * Mathf.Clamp01(reserveAnteil)) + 0.30f * (1f - Mathf.Clamp01(muedigkeit))) * Mathf.Clamp01(lebensfaktor));

        /// <summary>Ernährungszustand: 1 bei Reserve über 70 %, linear auf 0 bei leerer Reserve.</summary>
        public static float Ernaehrungszustand(float reserveAnteil) => Mathf.Clamp01(reserveAnteil / 0.7f);

        /// <summary>Lebensfaktor aus Reserve, Austrocknung und Verletzung; geht gegen 0, wenn eines davon aufgebraucht ist.</summary>
        public static float Lebensfaktor(float reserveAnteil, float austrocknung, float verletzung)
            => Mathf.Clamp01(reserveAnteil / 0.3f) * Mathf.Clamp01((1f - austrocknung) / 0.8f) * Mathf.Clamp01((1.05f - verletzung) / 0.2f);

        /// <summary>Todesgrund: der kleinste Teil des Lebensfaktors.</summary>
        public static string Todesgrund(float reserveAnteil, float austrocknung, float verletzung)
        {
            float r = Mathf.Clamp01(reserveAnteil / 0.3f), a = Mathf.Clamp01((1f - austrocknung) / 0.8f), v = Mathf.Clamp01((1.05f - verletzung) / 0.2f);
            return a <= r && a <= v ? "verdurstet" : v < r ? "den Wunden erlegen" : "verhungert";
        }

        public const float Gut = 0.8f, Angeschlagen = 0.5f, Kraftlos = 0.25f, AmEnde = 0.05f;
        /// <summary>Stufe der Verfassung: Gut, Angeschlagen, Kraftlos, Am Ende (darunter Tod).</summary>
        public static string Stufe(float v) => v >= Gut ? "Gut" : v >= Angeschlagen ? "Angeschlagen" : v >= Kraftlos ? "Kraftlos" : v >= AmEnde ? "Am Ende" : "Tot";

        /// <summary>Leistung aus der Verfassungsstufe: Gut 1, Angeschlagen 1 → 0,85, Kraftlos 0,85 → 0,5, Am Ende 0.</summary>
        public static float Zustandsfaktor(float v)
        {
            if (v >= Gut) return 1f;
            if (v >= Angeschlagen) return Mathf.Lerp(0.85f, 1f, (v - Angeschlagen) / (Gut - Angeschlagen));
            if (v >= Kraftlos) return Mathf.Lerp(0.5f, 0.85f, (v - Kraftlos) / (Angeschlagen - Kraftlos));
            return 0f;
        }
        /// <summary>Leistung aus der Energie: 1 über 25 %, darunter 0,7 + 1,2 · Anteil.</summary>
        public static float Energiefaktor(float anteil) => anteil >= 0.25f ? 1f : 0.7f + 1.2f * Mathf.Max(0f, anteil);
        /// <summary>Leistung aus der Müdigkeit: 1 bis 0,6, dann linear auf 0,76 bei 1.</summary>
        public static float Muedefaktor(float m) => m <= 0.6f ? 1f : Mathf.Lerp(1f, 0.76f, (m - 0.6f) / 0.4f);
    }
}
