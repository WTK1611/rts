using System.Collections.Generic;
using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Körper eines Menschen: Größe, Gewicht, Grundumsatz und Tagesbedarf (<see cref="Ernaehrung"/>), dazu der laufende
    /// Zustand: Energie (Kurzzeitspeicher, 0,6 Tagesbedarf), Reserve (Körperfett, gerafft auf 2,3 Tagesbedarfe), Wasser
    /// (0,5 Tagesbedarf in ml) und Austrocknung, Müdigkeit. Verbrauch je Sekunde = Grundumsatz / Tag · Tätigkeitsfaktor ·
    /// Kältezuschlag. Daraus folgen Verfassung, Leistung (Tempo und Kraft) und die Stufen Gut, Angeschlagen, Kraftlos,
    /// Am Ende und Tod. Gegessen und getrunken wird bei den Mahlzeiten der <see cref="Wirtschaft"/>.
    /// </summary>
    public sealed class Koerper : MonoBehaviour
    {
        [Header("Körper (beim Start aus Alter, Geschlecht und Name)")]
        public float Groesse, Normalgewicht, Grundumsatz, Tagesbedarf;
        [Header("Zustand")]
        public float Energie, Reserve;
        [Range(0f, 1f)] public float Wasser = 1f, Austrocknung, Muedigkeit;
        [Tooltip("Zuschlag in kcal je Tag (z. B. später eine Schwangerschaft: +300)")] public float Zuschlag;
        public bool Tot;
        public string Todesgrund = "";
        /// <summary>Für Tests: fester Tätigkeitsfaktor (negativ = aus) und ob dabei geschlafen wird.</summary>
        [System.NonSerialized] public float TestFaktor = -1f; [System.NonSerialized] public bool TestSchlaf;

        /// <summary>Speicher: Energie 0,6, Reserve 2,3 und Wasser 0,5 Tagesbedarfe (Wasser in ml, 1 ml je kcal).</summary>
        public const float EnergieTage = 0.6f, ReserveTage = 2.3f, WasserTage = 0.5f, AufbauJeTag = 0.5f;
        public float Kapazitaet => EnergieTage * Tagesbedarf;
        public float ReserveVoll => ReserveTage * Tagesbedarf;
        public float WasserMl => WasserTage * Tagesbedarf * Ernaehrung.MlJeKcal;
        public float EnergieAnteil => Kapazitaet > 0f ? Mathf.Clamp01(Energie / Kapazitaet) : 1f;
        public float ReserveAnteil => ReserveVoll > 0f ? Mathf.Clamp01(Reserve / ReserveVoll) : 1f;
        /// <summary>Angezeigtes Gewicht: volle Reserve = Normalgewicht, leere = BMI 13.</summary>
        public float Gewicht => Mathf.Lerp(Ernaehrung.BMIAusgezehrt * Groesse * Groesse, Normalgewicht, ReserveAnteil);
        /// <summary>Stillende Mutter: ein Baby folgt ihr (+500 kcal am Tag).</summary>
        public bool Stillend { get; private set; }

        [Header("Anzeige und Tests")]
        public string Taetigkeit = "";
        [Tooltip("Wirksamer Tätigkeitsfaktor (1 + (MET − 1) · 0,55) und der MET-Wert der Tätigkeit")] public float Faktor = 1f, Met = 1f, Kaelte = 1f;
        public float VerbrauchHeute, AufnahmeHeute, VerbrauchGestern, AufnahmeGestern, Tagessekunden;
        /// <summary>Wieviel die Reserve heute noch wachsen darf (höchstens 0,5 Tagesbedarf je Tag).</summary>
        public float AufbauRest;

        public float Verfassung { get; private set; } = 1f;
        public float Leistung { get; private set; } = 1f;
        public string Stufe => Ernaehrung.Stufe(Verfassung);
        public bool Kraftlos => Verfassung < Ernaehrung.Angeschlagen;
        public bool AmEnde => !Tot && Verfassung < Ernaehrung.Kraftlos;
        public bool Hungert => Energie <= 0f;
        public bool Schlaeft { get; private set; }
        /// <summary>Tanzt, singt oder betet beim Fest: Müdigkeit sinkt, Festmahl.</summary>
        public bool Feiert { get; private set; }

        public static readonly List<Koerper> Alle = new List<Koerper>();
        /// <summary>Verstorbene (Name, Alter, Grund, Tag) für Anzeige und Tests.</summary>
        public static readonly List<string> Tote = new List<string>();
        public static float GrabNach = 20f;

        Person person; Sammler sammler; Handwerker handwerker; Begleiter begleiter; ClipSpieler clips;
        int gemeldet; bool liegt; float stillPruefung;

        void Awake() { Richte(); }
        void OnEnable()
        {
            if (grab != null) { if (Application.isPlaying) StartCoroutine(ZumGrab(grab.Value.wer, grab.Value.grund, grab.Value.tag)); return; }   // Lager war geparkt: Begräbnis nachholen
            if (!Alle.Contains(this)) Alle.Add(this);
        }
        (string wer, string grund, int tag)? grab;   // gestorben, Grabhügel steht noch aus
        void OnDisable() { Alle.Remove(this); }

        /// <summary>Körpermaße aus Alter, Geschlecht und Name; füllt alle Speicher.</summary>
        public void Richte()
        {
            person = GetComponent<Person>(); if (person == null) return;
            Groesse = Ernaehrung.Groesse(person.Alter, person.Maennlich) * Ernaehrung.Streuung(person.Name);
            Normalgewicht = Ernaehrung.Gewicht(person.Alter, person.Maennlich, Groesse);
            Grundumsatz = Ernaehrung.Grundumsatz(Normalgewicht, person.Alter, person.Maennlich);
            Tagesbedarf = Ernaehrung.Tagesbedarf(Grundumsatz, person.Alter, person.Maennlich);
            Auffrischen();
        }

        /// <summary>Satt, ausgeruht, getränkt (Spielstart und Tests).</summary>
        public void Auffrischen()
        {
            Energie = Kapazitaet; Reserve = ReserveVoll; Wasser = 1f; Austrocknung = 0f; Muedigkeit = 0.1f; AufbauRest = AufbauJeTag * Tagesbedarf;
            Rechne();
        }
        public static void AlleAuffrischen() { foreach (var k in Alle) if (k != null && !k.Tot) k.Auffrischen(); }

        void Start() { sammler = GetComponent<Sammler>(); handwerker = GetComponent<Handwerker>(); begleiter = GetComponent<Begleiter>(); clips = GetComponent<ClipSpieler>(); if (Tagesbedarf <= 0f) Richte(); }

        void Update() { if (!Tot && Time.deltaTime > 0f) Schritt(Time.deltaTime); }

        /// <summary>Was die Person gerade tut und mit welchem Faktor sie verbraucht; schläft sie?</summary>
        void Bestimme(out string tut, out float faktor, out bool schlaeft)
        {
            if (sammler == null) { sammler = GetComponent<Sammler>(); handwerker = GetComponent<Handwerker>(); begleiter = GetComponent<Begleiter>(); }
            if (TestFaktor >= 0f) { tut = TestSchlaf ? "Schlafen" : "Test"; faktor = TestFaktor; Met = TestFaktor; schlaeft = TestSchlaf; return; }   // schon wirksam
            BestimmeMet(out tut, out faktor, out schlaeft); Met = faktor; faktor = Ernaehrung.Wirksam(faktor);
        }

        void BestimmeMet(out string tut, out float faktor, out bool schlaeft)
        {
            if (liegt) { tut = "Liegen"; faktor = Ernaehrung.Faktor("Liegen", ""); schlaeft = false; return; }
            if (begleiter != null && begleiter.enabled && begleiter.Text != null)
            {
                string t = begleiter.Text; schlaeft = t.StartsWith("Schläft");
                tut = schlaeft ? "Schlafen" : begleiter.Spielt ? "Spielen" : "Folgen"; faktor = Ernaehrung.Faktor(tut, ""); return;
            }
            if (handwerker != null && handwerker.enabled)
            {
                if (!handwerker.Schlaeft && handwerker.Feiert && string.IsNullOrEmpty(handwerker.Aktuell)) { tut = "Singen"; faktor = Ernaehrung.Faktor(tut, ""); schlaeft = false; return; }   // singt beim Fest mit
                schlaeft = handwerker.Schlaeft; tut = schlaeft ? "Schlafen" : string.IsNullOrEmpty(handwerker.Aktuell) ? "Warten" : handwerker.Aktuell;
                faktor = schlaeft ? Ernaehrung.Faktor("Schlafen", "") : Ernaehrung.Handwerk(handwerker.Aktuell); return;
            }
            if (sammler != null && sammler.enabled)
            {
                if (sammler.Feiert) { tut = sammler.FestTaetigkeit; faktor = Ernaehrung.Faktor(tut, ""); schlaeft = false; return; }
                tut = sammler.Tut == "Arbeiten" ? sammler.Aufgabe : sammler.Tut; schlaeft = sammler.Tut == "Schlafen";
                faktor = Ernaehrung.Faktor(sammler.Tut, sammler.Aufgabe, sammler.Eilt, sammler.Kaempft); return;
            }
            tut = "Warten"; faktor = 1.4f; schlaeft = false;
        }

        bool AmFeuer()
        {
            foreach (var f in Feuer.Alle) if (f != null && f.Brennt && (f.transform.position - transform.position).sqrMagnitude < 4.5f * 4.5f) return true;
            return false;
        }

        /// <summary>Ein Zeitschritt in Spielsekunden: Verbrauch, Wasser, Müdigkeit, Verfassung, Stufen und Tod.</summary>
        public void Schritt(float dt)
        {
            if (Tot) return;
            if (person == null) person = GetComponent<Person>();
            float tag = Ernaehrung.TagDauer, stunde = tag / 24f;
            Bestimme(out var tut, out var faktor, out var schlaeft);
            Taetigkeit = tut; Faktor = faktor; Schlaeft = schlaeft;
            Feiert = tut == "Tanzen" || tut == "Singen" || tut == "Beten";
            bool geschuetzt = (person != null && person.ImZelt) || AmFeuer();
            float temp = Wetter.Aktiv != null ? Wetter.Aktiv.Temperatur : 15f;
            Kaelte = Ernaehrung.Kaelte(temp, geschuetzt);
            if ((stillPruefung -= dt) <= 0f) { stillPruefung = 5f; Stillend = PruefeStillen(); }

            // Energie: erst der Kurzzeitspeicher, dann die Reserve
            float kcal = (Grundumsatz * faktor * Kaelte + Zuschlag + (Stillend ? 500f : 0f)) / tag * dt;
            Energie -= kcal;
            if (Energie < 0f) { Reserve = Mathf.Max(0f, Reserve + Energie); Energie = 0f; }
            VerbrauchHeute += kcal;

            // Wasser: 1 ml je kcal; ist der Speicher leer, steigt die Austrocknung in einem Tag auf 1
            float ml = kcal * Ernaehrung.MlJeKcal;
            Wasser -= ml / Mathf.Max(1f, WasserMl);
            if (Wasser < 0f) { Wasser = 0f; Austrocknung = Mathf.Min(1f, Austrocknung + dt / tag); }

            // Müdigkeit: wach steigt sie (stärker bei schwerer Arbeit), Schlaf und Liegen senken sie
            if (schlaeft || liegt)
            {
                float rate = 1f / 7f * (person != null && person.ImZelt ? 1.15f : !geschuetzt && temp < 5f ? 0.8f : 1f) * (liegt ? 0.6f : 1f);
                Muedigkeit = Mathf.Max(0f, Muedigkeit - rate * dt / stunde);
            }
            else if (Feiert) Muedigkeit = Mathf.Max(0f, Muedigkeit - Ernaehrung.FestErholung * dt / stunde);   // das Fest erholt, auch beim Tanzen
            else if (tut == "Erholen") Muedigkeit = Mathf.Max(0f, Muedigkeit - 1f / 30f * dt / stunde);
            else Muedigkeit = Mathf.Min(1f, Muedigkeit + 1f / 22f * (0.6f + 0.4f * Mathf.Min(Met, 6f) / 2.5f) * Ernaehrung.ZusammenhaltMuede(Ernaehrung.Zusammenhalt) * dt / stunde);

            Tagessekunden += dt;
            if (Tagessekunden >= tag)
            {
                Tagessekunden -= tag; VerbrauchGestern = VerbrauchHeute; AufnahmeGestern = AufnahmeHeute; VerbrauchHeute = AufnahmeHeute = 0f;
                AufbauRest = AufbauJeTag * Tagesbedarf;
            }
            Rechne();
            Folgen();
        }

        /// <summary>Verfassung und Leistung aus dem Zustand.</summary>
        public void Rechne()
        {
            float verl = person != null ? person.Verletzung : 0f;
            float kraft = (1f - verl) * Ernaehrung.Ernaehrungszustand(ReserveAnteil);
            float energieS = Kapazitaet > 0f ? Mathf.Clamp01(Energie / (0.5f * Kapazitaet)) : 1f;
            float leben = Ernaehrung.Lebensfaktor(ReserveAnteil, Austrocknung, verl);
            Verfassung = Ernaehrung.Verfassung(kraft, energieS, ReserveAnteil, Muedigkeit, leben);
            Leistung = Mathf.Min(Ernaehrung.Energiefaktor(EnergieAnteil), Ernaehrung.Muedefaktor(Muedigkeit), Ernaehrung.Zustandsfaktor(Verfassung));
            Leistung = Mathf.Min(1f, Leistung * Ernaehrung.ZusammenhaltLeistung(Ernaehrung.Zusammenhalt));   // der Stamm trägt mit oder bremst
            if (Verfassung < Ernaehrung.Kraftlos) Leistung = Mathf.Max(Leistung, 0.45f);   // wer liegt, kriecht noch ans Feuer
        }

        /// <summary>Stufenwechsel melden, Am Ende hinlegen, unter 0,05 sterben.</summary>
        void Folgen()
        {
            string wer = person != null ? person.Name + " (" + person.Alter + ")" : name;
            int stufe = Verfassung >= Ernaehrung.Angeschlagen ? 0 : Verfassung >= Ernaehrung.Kraftlos ? 1 : 2;
            if (stufe > gemeldet)
            {
                if (stufe == 1) Meldungen.Melde(wer + " ist kraftlos", new Color(1f, 0.62f, 0.25f));
                else Meldungen.Melde(wer + " ist am Ende " + (person != null && !person.Maennlich ? "ihrer" : "seiner") + " Kräfte", new Color(1f, 0.35f, 0.3f));
                gemeldet = stufe;
            }
            else if (stufe < gemeldet && Verfassung > (gemeldet == 2 ? Ernaehrung.Kraftlos : Ernaehrung.Angeschlagen) + 0.05f) gemeldet = stufe;

            if (Verfassung < Ernaehrung.AmEnde) { Stirb(Ernaehrung.Todesgrund(ReserveAnteil, Austrocknung, person != null ? person.Verletzung : 0f)); return; }
            // Handwerker und Kinder legen sich auf der Stelle hin; Sammler gehen erst ans Feuer (Sammler.Liegen)
            bool soll = AmEnde;
            if (soll && !liegt && (sammler == null || !sammler.enabled)) Hinlegen(true);
            else if (!soll && liegt) Hinlegen(false);
        }

        readonly List<Behaviour> ruhend = new List<Behaviour>();
        /// <summary>Hinlegen (Am Ende) oder wieder aufstehen; ein Sammler ruft das selbst, sobald er am Feuer ist.</summary>
        public void Hinlegen(bool an)
        {
            if (an == liegt) return;
            liegt = an;
            if (clips == null) clips = GetComponent<ClipSpieler>();
            if (an)
            {
                ruhend.Clear();
                foreach (Behaviour b in new Behaviour[] { handwerker, begleiter }) if (b != null && b.enabled) { b.enabled = false; ruhend.Add(b); }
                clips?.Spiele(clips.Hat("Liegen") ? "Liegen" : "Schlafen");
            }
            else
            {
                foreach (var b in ruhend) if (b != null) b.enabled = true;
                ruhend.Clear(); clips?.Spiele("Stehen");
            }
        }
        public bool Liegt => liegt;

        bool PruefeStillen()
        {
            if (person == null || person.Maennlich || person.Alter < 16 || sammler == null) return false;
            foreach (var b in FindObjectsByType<Begleiter>(FindObjectsSortMode.None))
            {
                var p = b.GetComponent<Person>();
                if (p != null && !p.Tot && p.Alter <= 1 && b.Mutter == sammler) return true;
            }
            return false;
        }

        /// <summary>Kcal, die die Person jetzt essen will: Energie auffüllen, dazu Reserve aufbauen (höchstens 0,5 Tagesbedarf am Tag).</summary>
        public float Hunger => Tot ? 0f : Mathf.Max(0f, Kapazitaet - Energie) + Mathf.Min(Mathf.Max(0f, ReserveVoll - Reserve), AufbauRest);
        /// <summary>ml, die die Person trinken will: Austrocknung ausgleichen und den Speicher füllen.</summary>
        public float Durst => Tot ? 0f : (Austrocknung + (1f - Wasser)) * WasserMl;

        /// <summary>Essen: füllt erst die Energie, dann die Reserve.</summary>
        public void Iss(float kcal)
        {
            if (kcal <= 0f || Tot) return;
            AufnahmeHeute += kcal;
            float inEnergie = Mathf.Min(kcal, Mathf.Max(0f, Kapazitaet - Energie)); Energie += inEnergie; kcal -= inEnergie;
            float inReserve = Mathf.Min(kcal, Mathf.Min(AufbauRest, Mathf.Max(0f, ReserveVoll - Reserve))); Reserve += inReserve; AufbauRest -= inReserve;
            Rechne();
        }

        /// <summary>Trinken: gleicht erst die Austrocknung aus, dann füllt es den Speicher.</summary>
        public void Trink(float ml)
        {
            if (ml <= 0f || Tot) return;
            float anteil = ml / Mathf.Max(1f, WasserMl);
            float aus = Mathf.Min(anteil, Austrocknung); Austrocknung -= aus; anteil -= aus;
            Wasser = Mathf.Min(1f, Wasser + anteil);
            Rechne();
        }

        /// <summary>Sterben: hinlegen, aus allen Listen, rote Meldung, nach <see cref="GrabNach"/> s ein Grabhügel an der Stelle.</summary>
        public void Stirb(string grund)
        {
            if (Tot) return;
            Tot = true; Todesgrund = grund; Verfassung = 0f; Leistung = 0f;
            if (person == null) person = GetComponent<Person>();
            string wer = person != null ? person.Name + " (" + person.Alter + ")" : name;
            int tagNr = Tagesverlauf.Aktiv != null ? Tagesverlauf.Aktiv.Tag : 0;
            Tote.Add(wer + ", " + grund + ", Tag " + tagNr);
            foreach (var b in GetComponents<Behaviour>()) if (b != this && !(b is ClipSpieler) && !(b is Animator)) b.enabled = false;
            if (person != null) { person.Tot = true; person.Verfallen(); }
            if (clips == null) clips = GetComponent<ClipSpieler>();
            clips?.Spiele(clips.Hat("Liegen") ? "Liegen" : "Schlafen");
            liegt = true;
            // Kinder, die dieser Frau folgten, suchen sich die nächste erwachsene Frau
            var meinSammler = GetComponent<Sammler>();
            foreach (var bg in FindObjectsByType<Begleiter>(FindObjectsSortMode.None)) if (bg.Mutter == meinSammler) bg.Mutter = null;
            var aw = FindFirstObjectByType<Auswahl>(); if (aw != null) aw.Vergiss(transform);
            Meldungen.Melde(wer + " ist " + grund, new Color(1f, 0.3f, 0.28f));
            Stamm.Aktiv?.Melde(wer + " ist " + grund);
            Stamm.Aktiv?.ZaehleMenschen();
            Alle.Remove(this);
            grab = (wer, grund, tagNr);
            if (Application.isPlaying) StartCoroutine(ZumGrab(wer, grund, tagNr));
        }

        /// <summary>Wo das Grab entsteht: an der Stelle des Toten; wer im Zelt starb, wird hinausgetragen und hinter dem Zelt
        /// begraben (2,2 m hinter der Mitte, auf der dem Eingang abgewandten Seite), sonst stünde der Grabhügel unsichtbar im Zelt.</summary>
        public Vector3 Grabplatz()
        {
            if (person == null || !person.ImZelt) return transform.position;
            Transform zelt = GetComponent<Sammler>()?.Zelt; if (zelt == null) zelt = GetComponent<Begleiter>()?.Zelt;
            if (zelt == null) return transform.position;
            return Gelaende.AufBoden(zelt.position - zelt.forward * 2.2f);
        }

        System.Collections.IEnumerator ZumGrab(string wer, string grund, int tagNr)
        {
            yield return new WaitForSeconds(GrabNach);
            Grab.Errichte(Grabplatz(), transform.rotation, wer, grund, tagNr);
            Destroy(gameObject);
        }
    }
}
