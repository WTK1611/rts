using System.Collections.Generic;
using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Stammesstrategie: ein Befehl für den ganzen Stamm, der gilt, bis eine andere gewählt wird (Tasten H, V, G, J, R, Z, F, T
    /// oder die Knöpfe der <see cref="StrategieLeiste"/>). Rangfolge: Notfall (Nacht, schwer verletzt) vor Strategie vor
    /// Einzelbefehl vor Selbstwahl. Ein Einzelbefehl an markierte Personen nimmt nur diese heraus, bis die Strategie wechselt.
    /// Die Sammler lesen den Zustand selbst (<see cref="Sammler"/>); dieses Objekt rechnet nur Fortschritt und Meldung und
    /// lässt erlegte Tiere nach <see cref="Nachwuchs"/> Sekunden in ihr Revier zurückkehren.
    /// </summary>
    public sealed class Strategie : MonoBehaviour
    {
        public enum Art { Selbst, Lager, Verteidigen, Sammeln, Jagen, Erholen, Zelte, Feiern, Umzug }
        public struct Knopf { public Art Art; public string Taste, Titel, Hinweis, Bild; }

        /// <summary>Die Knöpfe in Leistenreihenfolge, mit Taste (Zeichen auf der Tastatur, nicht Position), Titel und Hinweis.</summary>
        public static readonly Knopf[] Knoepfe =
        {
            new Knopf { Art = Art.Lager,       Taste = "H", Titel = "Alle zum Lager",     Bild = "Lager",       Hinweis = "Alle gehen ans Lagerfeuer und warten dort." },
            new Knopf { Art = Art.Verteidigen, Taste = "V", Titel = "Verteidigen",        Bild = "Verteidigen", Hinweis = "Wer 16 bis 54 Jahre alt ist, läuft mit dem Speer zum Raubtier am Lager. Ab zwei Verteidigern in 3 m zieht es sich zurück (Höhlenbär: drei). Kinder und Alte gehen ans Feuer." },
            new Knopf { Art = Art.Sammeln,     Taste = "G", Titel = "Alle sammeln",       Bild = "Sammeln",     Hinweis = "Alle sammeln, jeder das, was am knappsten ist. Noch einmal G oder ein Klick im Feld wählt eine bestimmte Sache." },
            new Knopf { Art = Art.Jagen,       Taste = "J", Titel = "Alle jagen",         Bild = "Jagen",       Hinweis = "Wer 16 bis 54 ist, pirscht sich mit dem Speer an die nächste Beute heran und wirft aus 6 m. Braucht Speere." },
            new Knopf { Art = Art.Erholen,     Taste = "R", Titel = "Alle erholen",       Bild = "Erholen",     Hinweis = "Alle ruhen am Feuer; dort heilen Verletzungen fünfmal so schnell." },
            new Knopf { Art = Art.Zelte,       Taste = "Z", Titel = "In die Zelte",       Bild = "Zelte",       Hinweis = "Alle suchen Schutz in ihren Zelten; dort sind sie sicher vor Raubtieren. Wer kein Zelt hat, geht ans Feuer." },
            new Knopf { Art = Art.Umzug,       Taste = "U", Titel = "Lager abbauen",      Bild = "Abbauen",     Hinweis = "Wer 12 oder älter ist, packt Fackeln, Speicher, Zelte, Totem und zuletzt das Feuer ein; die Vorräte gehen mit. Danach führt ein Rechtsklick auf den Boden den ganzen Stamm, und derselbe Knopf heißt „Lager aufbauen“." },
            new Knopf { Art = Art.Feiern,      Taste = "F", Titel = "Feiern",             Bild = "Feiern",      Hinweis = "Alle treffen sich am Totempfahl (ohne Totem am Lagerfeuer), tanzen im Reigen, singen und beten. Erholt schnell und stärkt den Zusammenhalt, kostet aber reichlich Essen: Festmahl und Opfergabe." },
            new Knopf { Art = Art.Selbst,      Taste = "T", Titel = "Jeder seine Arbeit", Bild = "Selbst",      Hinweis = "Jeder wählt seine Arbeit wieder selbst (Grundeinstellung)." },
        };

        /// <summary>„Alle sammeln“ ohne bestimmte Sache: jeder holt, was am knappsten ist (G oder Klick auf den Knopf).</summary>
        public const string Alles = "Alles sammeln";
        /// <summary>Was „Alle sammeln“ holen kann, in der Reihenfolge des Auswahlfelds; zuerst „Alles sammeln“.</summary>
        public static readonly string[] Ressourcen = { Alles, "Beeren sammeln", "Pilze sammeln", "Kräuter sammeln", "Nüsse sammeln", "Holz sammeln", "Feuerstein suchen", "Wasser holen", "Fische fangen" };
        /// <summary>Lagerschlüssel zu Ressourcen[i] (für das Symbol im Auswahlfeld, dasselbe wie in der Statusleiste).</summary>
        public static readonly string[] RessourcenSchluessel = { "Alles", "Beeren", "Pilze", "Kraeuter", "Nuesse", "Holz", "Feuerstein", "Wasser", "Fisch" };

        public static Art Laufend { get; private set; }
        public static string Ressource = Alles;
        /// <summary>Gehört diese Aufgabe zu „Alle sammeln“ mit der gewählten Sache? Bei „Alles sammeln“ jede Sache der Liste.</summary>
        public static bool SammeltGewaehltes(string aufgabe) =>
            !string.IsNullOrEmpty(aufgabe) && (Ressource == Alles ? aufgabe != Alles && System.Array.IndexOf(Ressourcen, aufgabe) >= 0 : aufgabe == Ressource);
        /// <summary>Zählt jeden Wechsel; ein Sammler, der einen neuen Stand sieht, richtet sich neu aus.</summary>
        public static int Stand { get; private set; }
        /// <summary>Anteil der Beteiligten, die die Strategie schon ausführen (0 … 1), und eine Zeile dazu.</summary>
        public static float Fortschritt { get; private set; } = 1f;
        public static string Meldung { get; private set; } = "";
        [Tooltip("Sekunden, bis ein erlegtes Tier in sein Revier zurückkehrt (Nachwuchs der Herde)")] public float Nachwuchs = 300f;
        /// <summary>Wurfweite des Speers bei der Jagd (m).</summary>
        public const float Wurfweite = 6f;

        // ---------------------------------------------------------------- Feiern
        /// <summary>Ein Festtakt in Spielsekunden: 14 s Tanzen im Reigen, 8 s Singen, 8 s Beten, dann von vorn.</summary>
        public const float FestTakt = 30f, TanzDauer = 14f, SingDauer = 8f;
        /// <summary>Drehung des Reigens beim Tanzen (rad/s): bei 2,3 m Halbmesser knapp 0,4 m/s.</summary>
        public const float Reigen = 0.16f;
        public static float FestBeginn { get; private set; }
        static float FestZeit => Mathf.Max(0f, Time.time - FestBeginn);
        /// <summary>Was das Fest gerade tut: „Tanzen“, „Singen“ oder „Beten“ (alle zugleich, im selben Takt).</summary>
        public static string FestPhase { get { float t = Mathf.Repeat(FestZeit, FestTakt); return t < TanzDauer ? "Tanzen" : t < TanzDauer + SingDauer ? "Singen" : "Beten"; } }
        /// <summary>Wie lange seit Festbeginn getanzt wurde: so weit hat sich der Reigen gedreht (beim Singen und Beten steht er).</summary>
        public static float Tanzzeit { get { float t = FestZeit; int k = Mathf.FloorToInt(t / FestTakt); return k * TanzDauer + Mathf.Min(t - k * FestTakt, TanzDauer); } }
        static Transform totem; static int totemStand = -1;
        /// <summary>Der Totempfahl des Lagers (nächstes „Totem…“ in der Welt im Tagesradius ums Lagerfeuer), sonst null.</summary>
        public static Transform Totem
        {
            get
            {
                if (totemStand == Stand) return totem;   // je Strategiewechsel einmal suchen
                totemStand = Stand; totem = null;
                var aw = Object.FindFirstObjectByType<Auswahl>(); if (aw == null || aw.Welt == null) return null;
                var lager = Lager; float radius = Stamm.Aktiv != null ? Stamm.Aktiv.Tagesradius : 22f, bester = radius * radius;
                foreach (var t in aw.Welt.GetComponentsInChildren<Transform>())
                {
                    if (!t.name.StartsWith("Totem")) continue;
                    var d = t.position - lager; d.y = 0f; if (d.sqrMagnitude < bester) { bester = d.sqrMagnitude; totem = t; }
                }
                return totem;
            }
        }
        /// <summary>Mitte des Festes: der Totempfahl, sonst das Lagerfeuer.</summary>
        public static Vector3 Festplatz => Totem != null ? Totem.position : Lager;
        /// <summary>Halbmesser des Reigens: 2,3 m um den Totempfahl, 2,7 m ums Feuer (Abstand zur Glut).</summary>
        public static float FestRadius => Totem != null ? 2.3f : 2.7f;
        public static string FestOrt => Totem != null ? "am Totempfahl" : "am Lagerfeuer";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zuruecksetzen() { Laufend = Art.Selbst; Ressource = Alles; Stand = 0; Fortschritt = 1f; Meldung = ""; totem = null; totemStand = -1; FestBeginn = 0f; }

        /// <summary>Strategie wählen (für Ressource: was gesammelt wird). Jeder Aufruf zählt als Wechsel, auch dieselbe Strategie.</summary>
        public static void Setze(Art a, string ressource = null)
        {
            if (!string.IsNullOrEmpty(ressource)) Ressource = ressource;
            if (a == Art.Feiern && Laufend != Art.Feiern) FestBeginn = Time.time;   // das Fest beginnt mit dem ersten Tanz
            Laufend = a; Stand++; Rechne();
        }

        /// <summary>„Alle sammeln“ mit der nächsten Sache der Liste.</summary>
        public static void NaechsteRessource()
        {
            int i = System.Array.IndexOf(Ressourcen, Ressource);
            Setze(Art.Sammeln, Ressourcen[(i + 1 + Ressourcen.Length) % Ressourcen.Length]);
        }

        public static Knopf KnopfVon(Art a) { foreach (var k in Knoepfe) if (k.Art == a) return k; return Knoepfe[Knoepfe.Length - 1]; }

        /// <summary>Titel, Hinweis und Bild eines Knopfs; der Umzugsknopf wechselt unterwegs zu „Lager aufbauen“.</summary>
        public static string TitelVon(Knopf k) => k.Art == Art.Umzug && Lagerumzug.Aufbauen ? "Lager aufbauen" : k.Titel;
        public static string HinweisVon(Knopf k) => k.Art == Art.Umzug && Lagerumzug.Aufbauen
            ? "Das Lager wird um den Zugpunkt neu aufgestellt, das Feuer zuerst; passt es nicht zwischen Bäume, Felsen und Wasser, wird es gedreht. Vorher führt ein Rechtsklick auf den Boden den Stamm an einen besseren Platz."
            : k.Hinweis;
        public static string BildVon(Knopf k) => k.Art == Art.Umzug && Lagerumzug.Aufbauen ? "Aufbauen" : k.Bild;

        static Vector3 Lager => Wirtschaft.Aktiv != null && Wirtschaft.Aktiv.Lagerfeuer != null ? Wirtschaft.Aktiv.Lagerfeuer.transform.position : Vector3.zero;

        /// <summary>Das gefährlichste Raubtier: eines, das jagt oder angreift (im Stammesradius ums Lager), sonst das nächste im Wachkreis
        /// (60 % des Stammesradius ums Lager); Tiere auf dem Rückzug zählen nicht.</summary>
        public static Streuner Gefahr()
        {
            var lager = Lager; float radius = Stamm.Aktiv != null ? Stamm.Aktiv.Tagesradius : 22f;
            Streuner best = null; float bester = float.MaxValue;
            foreach (var s in Streuner.Alle)
            {
                if (s == null || s.Art != Streuner.Wesen.Raubtier || !s.isActiveAndEnabled || s.Tut == "Rueckzug") continue;
                var d = s.transform.position - lager; d.y = 0f; float m = d.magnitude;
                bool jagt = s.Jagt && m < radius;
                if (!jagt && m >= radius * 0.6f) continue;
                float wert = jagt ? m * 0.25f : m;
                if (wert < bester) { bester = wert; best = s; }
            }
            return best;
        }

        /// <summary>Wie viele Verteidiger stehen näher als weite an p?</summary>
        public static int Verteidiger(Vector3 p, float weite)
        {
            int n = 0;
            foreach (var s in Sammler.Alle) if (s != null && s.Verteidigt) { var d = s.transform.position - p; d.y = 0f; if (d.magnitude < weite) n++; }
            return n;
        }

        /// <summary>Nächste Beute an Land im 1,5-fachen Stammesradius ums Lager; jedes Tier, das schon zwei Jäger hat, gilt 8 m ferner je Jäger.</summary>
        public static Streuner NaechsteBeute(Vector3 von, Sammler jaeger)
        {
            var lager = Lager; float radius = (Stamm.Aktiv != null ? Stamm.Aktiv.Tagesradius : 22f) * 1.5f;
            Streuner best = null; float bester = float.MaxValue;
            foreach (var s in Streuner.Alle)
            {
                if (s == null || s.Art != Streuner.Wesen.Beute || !s.isActiveAndEnabled || s.Hoehe > 0f || s.Lebensraum != Streuner.Raum.Land) continue;
                var zuLager = s.transform.position - lager; zuLager.y = 0f; if (zuLager.magnitude > radius) continue;
                int schon = 0; foreach (var j in Sammler.Alle) if (j != null && j != jaeger && j.Beute == s) schon++;
                var d = s.transform.position - von; d.y = 0f; float wert = d.magnitude + Mathf.Max(0, schon - 1) * 8f;
                if (wert < bester) { bester = wert; best = s; }
            }
            return best;
        }

        /// <summary>Trefferchance eines Speerwurfs: 0,3 + 0,3 × Kraft, je weiterem Jäger am selben Tier +0,1 (bis +0,3),
        /// mal Größe (Mammut 0,35, Mammutkalb 0,6, Hase und Gans 0,6, sonst 1).</summary>
        public static float Trefferchance(Streuner tier, float kraft, int helfer)
        {
            float c = 0.3f + 0.3f * kraft + 0.1f * Mathf.Clamp(helfer, 0, 3);
            string n = tier != null ? tier.name : "";
            float groesse = n.StartsWith("Mammut_Kalb") || n.Contains("Kalb") ? 0.6f : n.StartsWith("Mammut") ? 0.35f : n.StartsWith("Hase") || n.StartsWith("Gans") ? 0.6f : 1f;
            return Mathf.Clamp01(c * groesse);
        }

        /// <summary>Ertrag eines erlegten Tiers nach Größe.</summary>
        public static Sammler.Ertrag[] Beuteertrag(string name)
        {
            int fleisch, fell, knochen;
            if (name.Contains("Kalb")) { fleisch = 4; fell = 1; knochen = 2; }
            else if (name.StartsWith("Mammut")) { fleisch = 6; fell = 2; knochen = 3; }
            else if (name.StartsWith("Hase") || name.StartsWith("Gans")) { fleisch = 1; fell = name.StartsWith("Hase") ? 1 : 0; knochen = 0; }
            else { fleisch = 3; fell = 1; knochen = 1; }   // Hirsch, Rentier, Wildpferd, Wildschwein
            var l = new List<Sammler.Ertrag> { new Sammler.Ertrag { Schluessel = "Fleisch", Menge = fleisch, Chance = 1f } };
            if (fell > 0) l.Add(new Sammler.Ertrag { Schluessel = "Fell", Menge = fell, Chance = 1f });
            if (knochen > 0) l.Add(new Sammler.Ertrag { Schluessel = "Knochen", Menge = knochen, Chance = 1f });
            return l.ToArray();
        }

        void Awake() { Aktiv = this; }
        public static Strategie Aktiv;
        float takt;

        void Update()
        {
            if ((takt -= Time.deltaTime) <= 0f) { takt = 0.5f; Rechne(); }
            // Zusammenhalt: das Fest stärkt ihn (je mehr mitfeiern, desto schneller), sonst schwindet er langsam
            var st = Stamm.Aktiv;
            if (st != null)
            {
                float tag = Ernaehrung.TagDauer, stunde = tag / 24f;
                if (Laufend == Art.Feiern && !Wirtschaft.Nacht) st.Zusammenhalt = Mathf.Min(1f, st.Zusammenhalt + Fortschritt * Ernaehrung.ZusammenhaltFest / stunde * Time.deltaTime);
                else st.Zusammenhalt = Mathf.Max(0f, st.Zusammenhalt - Ernaehrung.ZusammenhaltSchwund / tag * Time.deltaTime);
            }
            // erlegte Tiere kehren nach dem Nachwuchs zurück, wenn kein Mensch nahe am Revier ist
            for (int i = Streuner.Erlegte.Count - 1; i >= 0; i--)
            {
                var (s, zeit) = Streuner.Erlegte[i];
                if (s == null) { Streuner.Erlegte.RemoveAt(i); continue; }
                if (Time.time - zeit < Nachwuchs) continue;
                bool nah = false; foreach (var p in Person.Alle) if (p != null && (p.transform.position - s.Mitte).sqrMagnitude < 100f) { nah = true; break; }
                if (!nah) { Streuner.Erlegte.RemoveAt(i); s.Wiederkehr(); }
            }
        }

        /// <summary>Fortschritt und Meldung der laufenden Strategie neu rechnen.</summary>
        public static void Rechne()
        {
            var lager = Lager; int alle = 0, fertig = 0; string einheit = "";
            var gefahr = Laufend == Art.Verteidigen ? Gefahr() : null;
            foreach (var s in Sammler.Alle)
            {
                if (s == null || !s.isActiveAndEnabled) continue;
                var p = s.GetComponent<Person>(); if (p == null) continue;
                var d = s.transform.position - lager; d.y = 0f; bool amFeuer = d.magnitude < 4.5f;
                switch (Laufend)
                {
                    case Art.Lager: case Art.Erholen: alle++; if (amFeuer) fertig++; einheit = "am Feuer"; break;
                    case Art.Zelte: alle++; if (p.ImZelt || (s.Zelt == null && amFeuer)) fertig++; einheit = "in Sicherheit"; break;
                    case Art.Sammeln: if (p.Alter < 12) break; alle++; if (SammeltGewaehltes(s.Aufgabe)) fertig++; einheit = "dabei"; break;
                    case Art.Jagen: if (p.Alter < 16 || p.Alter >= 55) break; alle++; if (s.Aufgabe == "Tiere jagen") fertig++; einheit = "auf der Jagd"; break;
                    case Art.Feiern: alle++; if (s.AmFest) fertig++; einheit = "feiern"; break;
                    case Art.Umzug: alle++; if (amFeuer) fertig++; einheit = "beim Zug"; break;
                    case Art.Verteidigen:
                        if (p.Alter < 16 || p.Alter >= 55) break; alle++;
                        if (gefahr != null) { var g = s.transform.position - gefahr.transform.position; g.y = 0f; if (g.magnitude < 4f) fertig++; }
                        else if (s.Verteidigt) fertig++;
                        einheit = gefahr != null ? "am Raubtier" : "bereit"; break;
                }
            }
            var k = KnopfVon(Laufend);
            var lu = Lagerumzug.Aktiv;
            if (Laufend == Art.Umzug && lu != null && (Lagerumzug.Stand == Lagerumzug.Phase.Abbau || Lagerumzug.Stand == Lagerumzug.Phase.Aufbau))
            {   // Ab- und Aufbau: Fortschritt in Teilen
                string was = lu.Fortschrittstext(out int f, out int a);
                Fortschritt = a > 0 ? (float)f / a : 1f; Meldung = TitelVon(k) + "  ·  " + f + " von " + a + " " + was; return;
            }
            if (Laufend == Art.Umzug && Lagerumzug.Stand == Lagerumzug.Phase.Unterwegs)
            {
                Fortschritt = alle > 0 ? (float)fertig / alle : 1f;
                Meldung = "Unterwegs  ·  " + fertig + " von " + alle + " beim Zug  ·  Rechtsklick führt, U baut auf"; return;
            }
            if (Laufend == Art.Selbst) { Fortschritt = 1f; Meldung = k.Titel; return; }
            Fortschritt = alle > 0 ? (float)fertig / alle : 1f;
            string titel = Laufend == Art.Sammeln ? (Ressource == Alles ? "Alle sammeln alles" : "Alle: " + Ressource) : k.Titel;
            if (Laufend == Art.Verteidigen) titel += gefahr != null ? " gegen " + gefahr.Anzeigename : " (keine Gefahr)";
            if (Laufend == Art.Feiern) titel = "Feiern " + FestOrt + (Wirtschaft.Nacht ? " (Nachtruhe)" : ": " + (FestPhase == "Tanzen" ? "Tanz" : FestPhase == "Singen" ? "Gesang" : "Gebet"));
            Meldung = titel + "  ·  " + fertig + " von " + alle + " " + einheit;
            if (Laufend == Art.Feiern && Stamm.Aktiv != null) Meldung += "  ·  Zusammenhalt " + Mathf.RoundToInt(Stamm.Aktiv.Zusammenhalt * 100f) + " %";
        }
    }
}
