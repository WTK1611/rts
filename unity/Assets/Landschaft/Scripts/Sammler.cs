using System;
using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Mensch, der etwas holt: läuft zu einem der Ziele (Clip Laufen), arbeitet dort (Sammeln, Knien, Jagen …),
    /// trägt den Ertrag zum Lager (Tragen), lädt ab (Stehen) und beginnt von vorn. Dasselbe Verhalten dient
    /// Beeren-, Pilz- und Nusssammlern, Holzsammlern, Wasserträgern, Fischern und Jägern; sie unterscheiden sich
    /// in Zielen, Ertrag, Arbeitsclip und dem getragenen Steckteil (Korb, Harpune, Speer), das in LateUpdate
    /// aufrecht gehalten wird. Braucht die Arbeit ein Werkzeug (Jäger: Speer), wartet der Mensch ohne es am Lager;
    /// Werkzeuge gehen mit einer Wahrscheinlichkeit je Gang kaputt. Nachts schläft er am Nachtplatz.
    /// </summary>
    public sealed class Sammler : MonoBehaviour
    {
        [Serializable] public struct Ertrag { public string Schluessel; public int Menge; [Range(0f, 1f)] public float Chance; }

        [Tooltip("Sträucher, Bäume, Uferpunkte, Herdenplätze …")] public Transform[] Ziele;
        /// <summary>Das Ziel des laufenden Gangs (für die Auswahl).</summary>
        public Transform ZielObjekt => zielObjekt;
        public Vector3 Lager;
        [Tooltip("Schlafplatz am Feuer, wenn kein Zelt zugeteilt ist")] public Vector3 Nachtplatz;
        [Tooltip("Zelt zum Schlafen: sicher vor Raubtieren, heilt wie am Feuer (bis 4 je Zelt)")] public Transform Zelt;
        Vector3 vorZelt;   // Platz vor dem Eingang, von dem aus ins Zelt gegangen wird
        [Tooltip("Einheiten je Sekunde (Erwachsener); Alter skaliert über Person.Tempofaktor)")] public float Tempo = 0.5f;
        /// <summary>Wirksames Gehtempo: Tempo × Alter × Leistung (Hunger, Müdigkeit, Verfassung), Verteidiger rennen.</summary>
        public float TempoWirksam => Tempo * (person != null ? person.Tempo : 1f) * (eilt ? 1.6f : 1f);
        bool eilt;   // Verteidiger rennen zum Raubtier
        /// <summary>Rennt gerade (Verteidiger zum Raubtier): Tätigkeitsfaktor 8.</summary>
        public bool Eilt => eilt;
        /// <summary>Kämpft am Raubtier (Tätigkeitsfaktor 6,5).</summary>
        public bool Kaempft => zustand == Zustand.Verteidigt && gegner != null && !eilt;
        /// <summary>Feiert mit (auch auf dem Weg zum Festplatz).</summary>
        public bool Feiert => zustand == Zustand.Feiern;
        /// <summary>Ist am Festplatz angekommen und tanzt, singt oder betet.</summary>
        public bool AmFest => zustand == Zustand.Feiern && festDa;
        /// <summary>„Tanzen“, „Singen“, „Beten“ am Festplatz, „Gehen“ auf dem Weg dorthin.</summary>
        public string FestTaetigkeit => festDa ? Strategie.FestPhase : "Gehen";
        bool festDa; float festWinkel;
        /// <summary>Wirksame Arbeitsdauer: SammelDauer ÷ Kraft (Alter × Leistung: Kinder, Alte, Hungrige und Müde brauchen länger).</summary>
        public float DauerWirksam => SammelDauer / Mathf.Max(0.1f, person != null ? person.Kraft : 1f);
        public float SammelDauer = 4f;
        public float Pause = 1.5f;
        public float Drehen = 300f;
        [Tooltip("Clip bei der Arbeit am Ziel")] public string Arbeiten = "Sammeln";
        [Tooltip("Clip auf dem Rückweg")] public string Zurueck = "Tragen";
        [Tooltip("Was ein Gang einbringt; jeder Posten mit eigener Wahrscheinlichkeit")] public Ertrag[] Ertraege = { new Ertrag { Schluessel = "Beeren", Menge = 2, Chance = 1f } };
        [Tooltip("Werkzeug, ohne das nicht gearbeitet wird (leer = keins)")] public string Braucht = "";
        [Tooltip("Wahrscheinlichkeit je Gang, dass das Werkzeug kaputtgeht")] public float Verschleiss = 0f;
        [Tooltip("Abstand vor dem Ziel, in dem gearbeitet wird")] public float Abstand = 0.5f;
        [Tooltip("Steckteil in der Hand, wird aufrecht gehalten")] public Transform Getragen;
        [Tooltip("Halbbreite für das Ausweichen")] public float Koerper = 0.2f;
        public int Seed;
        [Tooltip("Name der Aufgabe für Anzeigen (Beeren sammeln, Holz sammeln …)")] public string Aufgabe = "";
        [Tooltip("Steckteile in den Händen (Korb, Harpune, Speer), nur das der Aufgabe ist sichtbar")] public Transform[] Steckteile;
        [Tooltip("Aufgabe per Befehl vergeben: wird nicht selbstständig gewechselt")] public bool Befohlen;
        [Tooltip("Selbstständig: vor jedem Gang die Aufgabe nach dem knappsten Vorrat in Reichweite wählen")] public bool Selbststaendig = true;
        [Tooltip("Wurzel der Weltobjekte für die eigene Suche nach Zielen")] public Transform Welt;
        [Tooltip("Elternobjekt der Zielmarken (Wasserstelle, Fischplatz, Jagdplatz)")] public Transform Zielmarken;
        [Tooltip("Sekunden, die ein Befohlener nach dem Ankommen wartet, bevor er wieder selbstständig handelt")] public float Wartezeit = 15f;

        enum Zustand { Hin, Arbeiten, Zurueck, Abladen, Warten, ZumSchlafplatz, Schlafen, Erholen, Gehen, Steht, ZurWache, Wache, Pirsch, Wurf, Verteidigt, Liegen, Feiern, Bauen }
        Zustand zustand;
        Vector3 ziel;
        Transform zielObjekt;
        float rest, bestAbstand, stockt;
        int seite;
        ClipSpieler clips;
        System.Random rng;

        /// <summary>Was gerade getan wird, für Anzeigen: Hin, Arbeiten, Zurueck, Abladen, Warten, Schlafen.</summary>
        public string Tut => zustand.ToString();
        /// <summary>Lagerteil, das dieser Mensch gerade ab- oder aufbaut (<see cref="Lagerumzug"/>), sonst null.</summary>
        public Lagerumzug.Teil BauTeil { get; private set; }
        bool bauDa; float bauDauer = 1f;
        /// <summary>Das eigene Zelt, wenn es steht (beim Umzug ist es eingepackt: dann schläft man im Freien).</summary>
        Transform ZeltDa => Zelt != null && Zelt.gameObject.activeInHierarchy ? Zelt : null;

        /// <summary>Alle aktiven Sammler (für Strategie und Raubtiere, ohne Suche je Frame).</summary>
        public static readonly System.Collections.Generic.List<Sammler> Alle = new System.Collections.Generic.List<Sammler>();
        void OnEnable() { if (!Alle.Contains(this)) Alle.Add(this); }
        void OnDisable() { Alle.Remove(this); }
        /// <summary>Steht für die Strategie „Verteidigen“ bereit oder am Raubtier.</summary>
        public bool Verteidigt => zustand == Zustand.Verteidigt;
        /// <summary>Das Tier, an das sich der Jäger gerade heranpirscht (Strategie „Alle jagen“).</summary>
        public Streuner Beute => zustand == Zustand.Pirsch || zustand == Zustand.Wurf ? beute : null;
        /// <summary>Durch einen Einzelbefehl aus der laufenden Strategie genommen (bis zum nächsten Wechsel oder bis der Befehl endet).</summary>
        public bool Ausgenommen => ausgenommen;
        bool ausgenommen; int gesehen; Streuner beute; Streuner gegner; Vector3 jagdZiel; float pirschZeit; string clipJetzt;

        void Start()
        {
            clips = GetComponent<ClipSpieler>();
            rng = new System.Random(Seed * 7919 + Mathf.Abs(name.GetHashCode()) % 100000);
            transform.position = Gelaende.AufBoden(transform.position);
            if (Nachtplatz == Vector3.zero) Nachtplatz = Lager;
            Los();
        }

        /// <summary>Befehl: zum Punkt gehen und dort stehen bleiben, bis ein neuer Befehl kommt (nachts: schlafen).</summary>
        public void Gehe(Vector3 punkt)
        {
            if (clips == null) clips = GetComponent<ClipSpieler>();
            ziel = punkt; ziel.y = transform.position.y; Befohlen = true; ausgenommen = true; eilt = false;
            zustand = Zustand.Gehen; Neu(); clips?.Spiele("Laufen");
        }

        /// <summary>Befehl: neue Aufgabe mit diesen Zielen übernehmen und sofort losgehen (nachts erst am Morgen).</summary>
        public void Uebernimm(Befehle.Aufgabe a, Transform[] ziele)
        {
            if (clips == null) clips = GetComponent<ClipSpieler>();
            if (rng == null) rng = new System.Random(Seed * 7919 + Mathf.Abs(name.GetHashCode()) % 100000);
            Setze(a, ziele); Befohlen = true; ausgenommen = true; eilt = false;
            if (zustand == Zustand.Schlafen || zustand == Zustand.ZumSchlafplatz || zustand == Zustand.Erholen) return;
            Los();
        }

        void Setze(Befehle.Aufgabe a, Transform[] ziele)
        {
            Ziele = ziele; Arbeiten = a.Arbeiten; SammelDauer = a.Dauer; Ertraege = a.Ertraege; Braucht = a.Braucht;
            Verschleiss = a.Verschleiss; Abstand = a.Abstand; Aufgabe = a.Name;
            ZeigeSteckteil(a.Steckteil);
        }

        /// <summary>Selbstständige Wahl: der Posten mit dem niedrigsten Füllstand (plus 0,15 je Mitglied, das ihn schon holt),
        /// für den es in Reichweite des Stammeszentrums Ziele gibt und dessen Werkzeug da ist. Kinder sammeln nur.
        /// Bleibt die laufende Aufgabe knapp genug (Füllstand unter dem besten + 0,2), wird nicht gewechselt.</summary>
        bool WaehleSelbst() => WaehleSelbst(Befehle.Selbstwahl, Stamm.Aktiv != null ? Stamm.Aktiv.Radius : 0f);

        /// <summary>„Alles sammeln“: dieselbe Wahl wie <see cref="WaehleSelbst()"/>, aber nur unter den Sachen von „Alle sammeln“
        /// (mit Kräutern, ohne Jagd und Baumfällen) und im 1,5-fachen Tagesradius wie die übrigen Strategien.</summary>
        bool WaehleSammelsache()
        {
            var st = Stamm.Aktiv; if (st == null) return false;
            var wahl = new System.Collections.Generic.List<Befehle.Wahl>();
            foreach (var r in Strategie.Ressourcen) { var w = Befehle.WahlFuer(r); if (w.aufgabe != null) wahl.Add(w); }
            return WaehleSelbst(wahl, st.Tagesradius * 1.5f);
        }

        bool WaehleSelbst(System.Collections.Generic.IEnumerable<Befehle.Wahl> kandidaten, float radius)
        {
            var st = Stamm.Aktiv; if (st == null || (Welt == null && Zielmarken == null)) return false;
            if (person == null) person = GetComponent<Person>();
            bool kind = person != null && person.Alter < 12;
            var zentrum = st.Zentrum;
            Befehle.Wahl laufendeWahl = default;
            var zaehler = new System.Collections.Generic.Dictionary<string, int>();
            foreach (var o in FindObjectsByType<Sammler>(FindObjectsSortMode.None)) if (o != this && o.enabled && !string.IsNullOrEmpty(o.Aufgabe)) zaehler[o.Aufgabe] = (zaehler.TryGetValue(o.Aufgabe, out var c) ? c : 0) + 1;
            Befehle.Aufgabe beste = null; Transform[] besteZiele = null; float bester = float.MaxValue, laufend = float.MaxValue;
            // Dringlichkeit: reicht Wasser weniger als einen Tag bzw. Essen weniger als anderthalb Tage, gehen mehr Menschen dafür los (bis −0,35 bzw. −0,25 auf den Füllstand)
            float bedarf = Wirtschaft.BedarfStamm(), wasserBedarf = bedarf * Ernaehrung.MlJeKcal / Ernaehrung.MlJeEinheit;
            float dringWasser = wasserBedarf > 0f ? 0.35f * Mathf.Clamp01(1f - st.Wert("Wasser") / wasserBedarf) : 0f;
            float dringEssen = bedarf > 0f ? 0.25f * Mathf.Clamp01(1f - st.VorratKcal() / (1.5f * bedarf)) : 0f;
            foreach (var w in kandidaten)
            {
                if (kind && (!string.IsNullOrEmpty(w.aufgabe.Braucht) || w.aufgabe.Arbeiten == "Jagen")) continue;
                if (Kraftlos && !Ernaehrung.Leicht(w.aufgabe.Name)) continue;   // Kraftlose: keine Jagd, kein Fällen, kein Holz
                if (!string.IsNullOrEmpty(w.aufgabe.Braucht) && st.Wert(w.aufgabe.Braucht) < 1) continue;
                string key = w.aufgabe.Ertraege[0].Schluessel; int grenze = st.Obergrenze(key); if (grenze <= 0) continue;
                float fuell = (float)st.Wert(key) / grenze + 0.15f * (zaehler.TryGetValue(w.aufgabe.Name, out var n) ? n : 0) + Neigung(person, w.aufgabe.Name)
                    - (key == "Wasser" ? dringWasser : Ernaehrung.Kcal(key) > 0f ? dringEssen : 0f);
                if (w.aufgabe.Name == Aufgabe) { laufend = fuell; laufendeWahl = w; }
                if (fuell >= bester) continue;
                var ziele = Befehle.ZieleIn(w, Welt, Zielmarken, zentrum, radius, transform.position);
                if (ziele.Length == 0) continue;
                bester = fuell; beste = w.aufgabe; besteZiele = ziele;
            }
            if (beste == null) return false;
            if (beste.Name == Aufgabe || laufend <= bester + 0.2f)
            {   // laufende Aufgabe behalten, aber Ziele auf die Reichweite beschränken
                var wahl = laufendeWahl;
                var eigene = Befehle.ZieleIn(wahl, Welt, Zielmarken, zentrum, radius, transform.position);
                if (eigene.Length > 0) { Setze(wahl.aufgabe, eigene); return true; }   // ganz übernehmen: Ertrag und Werkzeug aus dem Szenenbau galten sonst weiter
            }
            Setze(beste, besteZiele); return true;
        }

        /// <summary>Neigung statt fester Rollen: ab 16 Jahren wählen Männer Jagen und Fischen, Frauen Beeren, Pilze und Nüsse etwas lieber
        /// (−0,15 auf den Füllstand). Fehlt etwas deutlich, gewinnt trotzdem der knappste Vorrat.</summary>
        public static float Neigung(Person p, string aufgabe)
        {
            if (p == null || p.Alter < 16) return 0f;
            bool maenner = aufgabe == "Tiere jagen" || aufgabe == "Fische fangen";
            bool frauen = aufgabe == "Beeren sammeln" || aufgabe == "Pilze sammeln" || aufgabe == "Nüsse sammeln";
            return (p.Maennlich ? maenner : frauen) ? -0.15f : 0f;
        }

        /// <summary>Nur das Steckteil mit diesem Namen in der Hand zeigen (leer: keins).</summary>
        public void ZeigeSteckteil(string teil)
        {
            if (Steckteile == null) return;
            Getragen = null;
            foreach (var t in Steckteile)
            {
                if (t == null) continue;
                bool an = !string.IsNullOrEmpty(teil) && t.name.StartsWith(teil);
                t.gameObject.SetActive(an); if (an) Getragen = t;
            }
        }

        void Los()
        {
            if (person == null) person = GetComponent<Person>();
            eilt = false; beute = null; gegner = null; BauTeil = null;
            var kp = person != null ? person.Koerper : null;
            if (kp != null && kp.Muedigkeit >= 0.85f && !Wirtschaft.Nacht && Strategie.Laufend != Strategie.Art.Verteidigen && Strategie.Laufend != Strategie.Art.Lager)
            { tagschlaf = true; ZumSchlafplatz(); return; }                   // übermüdet (z. B. nach der Nachtwache): erst schlafen
            int strategie = FolgeStrategie();
            if (strategie == 1) return;
            if (strategie == 0 && Selbststaendig && (!Befohlen || (Kraftlos && !Ernaehrung.Leicht(Aufgabe)))) WaehleSelbst();
            if (Kraftlos && !Ernaehrung.Leicht(Aufgabe)) { zustand = Zustand.Steht; rest = Wartezeit; clips?.Spiele("Stehen"); return; }   // nichts Leichtes in Reichweite
            if (Ziele == null || Ziele.Length == 0) { zustand = Zustand.Steht; rest = Wartezeit; clips?.Spiele("Stehen"); return; }
            if (Wirtschaft.Nacht) { if (Waechter) ZurWache(); else ZumSchlafplatz(); return; }
            if (Kind && Abend) { ZumSchlafplatz(); return; }                   // Kinder schon in der Abenddämmerung
            if (Erwachsen && Abend && !Befohlen) { ZurWache(); return; }       // Erwachsene halten abends Wache am Lager
            if (person == null) person = GetComponent<Person>();
            if (person != null && person.Schwerverletzt) { Erholen(); return; }
            if (!string.IsNullOrEmpty(Braucht) && (Stamm.Aktiv == null || Stamm.Aktiv.Wert(Braucht) < 1))
            {   // kein Werkzeug: am Lager warten und es alle paar Sekunden wieder versuchen
                zustand = Zustand.Warten; rest = 3f; clips?.Spiele("Stehen"); return;
            }
            zielObjekt = null;
            for (int versuch = 0; versuch < 3 && zielObjekt == null; versuch++)
            {   // nur erreichbare Ziele (Wegsuche); nach drei Fehlschlägen warten
                var kandidat = Ziele[rng.Next(Ziele.Length)];
                if (kandidat == null) continue;
                var v = kandidat.GetComponent<Vorkommen>(); if (v != null && v.Leer) continue;   // abgeerntet
                if (kandidat.GetComponent<Faellung>() != null) continue;                           // fällt gerade
                if (Wegsuche.Erreichbar(transform.position, kandidat.position, Koerper)) zielObjekt = kandidat;
            }
            if (zielObjekt == null) { zustand = Zustand.Warten; rest = 3f; clips?.Spiele("Stehen"); return; }
            var zumLager = Lager - zielObjekt.position; zumLager.y = 0f; zumLager.Normalize();
            var seit = Vector3.Cross(Vector3.up, zumLager);
            ziel = zielObjekt.position + zumLager * Abstand + seit * ((float)rng.NextDouble() - 0.5f) * 0.4f;
            ziel.y = transform.position.y;
            zustand = Zustand.Hin; Neu();
            clips?.Spiele("Laufen");
        }

        // ---------------------------------------------------------------- Stammesstrategie
        bool Folgt(Strategie.Art a) => Strategie.Laufend == a && !ausgenommen;
        bool Kampffaehig => person != null && person.Alter >= 16 && person.Alter < 55 && !Kraftlos;
        /// <summary>Kraftlos (Verfassung unter 0,5): nur noch leichte Arbeit.</summary>
        bool Kraftlos => person != null && person.Koerper != null && person.Koerper.Kraftlos;

        /// <summary>Die laufende Strategie anwenden: 0 = gilt nicht (Selbstwahl, Notfall, ausgenommen), 1 = hat übernommen,
        /// 2 = Aufgabe gesetzt, weiter wie ein Gang.</summary>
        int FolgeStrategie()
        {
            var a = Strategie.Laufend;
            if (a == Strategie.Art.Selbst || ausgenommen || person == null) return 0;
            if (Wirtschaft.Nacht) return 0;                                                  // Notfall: Nachtregeln
            if (person.Schwerverletzt && a != Strategie.Art.Erholen) return 0;               // Notfall: erst heilen
            switch (a)
            {
                case Strategie.Art.Lager: ZumFeuer(); return 1;
                case Strategie.Art.Erholen: Erholen(false); return 1;
                case Strategie.Art.Zelte: if (Zelt != null) ZumSchlafplatz(); else ZumFeuer(); return 1;
                case Strategie.Art.Feiern: ZumFest(); return 1;
                case Strategie.Art.Umzug:
                {   // ab 12 Jahren hilft jeder beim Ab- und Aufbau, sonst (und unterwegs) halten sich alle am Zugpunkt
                    var lu = Lagerumzug.Aktiv;
                    if (lu != null && person.Alter >= 12) { var t = lu.Nimm(this); if (t != null) { Baue(lu, t); return 1; } }
                    ZumFeuer(); return 1;
                }
                case Strategie.Art.Verteidigen:
                    if (!Kampffaehig) { ZumFeuer(); return 1; }
                    zustand = Zustand.Verteidigt; rest = 0f; ZeigeSteckteil("Speer"); Neu(); clipJetzt = null; return 1;
                case Strategie.Art.Sammeln:
                {
                    if (Abend) return 0;
                    if (Strategie.Ressource == Strategie.Alles) return WaehleSammelsache() ? 2 : 0;
                    var w = Befehle.WahlFuer(Strategie.Ressource); if (w.aufgabe == null) return 0;
                    if (Kraftlos && !Ernaehrung.Leicht(w.aufgabe.Name)) return 0;
                    if (Kind && (!string.IsNullOrEmpty(w.aufgabe.Braucht) || w.aufgabe.Arbeiten == "Jagen")) return 0;
                    var st = Stamm.Aktiv; if (st == null) return 0;
                    var ziele = Befehle.ZieleIn(w, Welt, Zielmarken, st.Zentrum, st.Tagesradius * 1.5f, transform.position);
                    if (ziele.Length == 0) return 0;
                    Setze(w.aufgabe, ziele); return 2;
                }
                case Strategie.Art.Jagen:
                {
                    if (Abend || !Kampffaehig) return 0;
                    if (Stamm.Aktiv == null || Stamm.Aktiv.Wert("Speere") < 1) return 0;
                    var tier = Strategie.NaechsteBeute(transform.position, this); if (tier == null) return 0;
                    Setze(Befehle.Jagen, new[] { tier.transform });
                    beute = tier; jagdZiel = tier.transform.position; pirschZeit = 90f;
                    zustand = Zustand.Pirsch; Neu(); clips?.Spiele("Laufen"); return 1;
                }
            }
            return 0;
        }

        /// <summary>Zu einem Lagerteil gehen, um es ab- oder aufzubauen.</summary>
        void Baue(Lagerumzug lu, Lagerumzug.Teil t)
        {
            BauTeil = t; bauDa = false; ZeigeSteckteil(null); zustand = Zustand.Bauen;
            ziel = lu.Arbeitsplatz(t, Koerper); ziel.y = transform.position.y; Neu(); clipJetzt = null; clips?.Spiele("Laufen");
        }

        /// <summary>Wird das eigene Zelt eingepackt, während man drin liegt: vor den Eingang treten.</summary>
        public void VerlasseZelt() { if (person != null && person.ImZelt && Zelt != null) InsZelt(false); }

        /// <summary>Zum Fest: jeder bekommt einen Platz im Reigen (gleichmäßig verteilt in der Reihenfolge der Sammler) und geht hin.</summary>
        void ZumFest()
        {
            int i = 0, n = 0;
            foreach (var s in Alle) { if (s == null || !s.isActiveAndEnabled) continue; if (s == this) i = n; n++; }
            festWinkel = n > 0 ? i * Mathf.PI * 2f / n : 0f;
            ZeigeSteckteil(null); festDa = false; zustand = Zustand.Feiern;
            ziel = Festpunkt(); Neu(); clipJetzt = null; clips?.Spiele("Laufen");
        }

        /// <summary>Der eigene Platz im Reigen: Kreis um den Festplatz, um die bisherige Tanzzeit weitergedreht.</summary>
        Vector3 Festpunkt()
        {
            float w = festWinkel + Strategie.Reigen * Strategie.Tanzzeit;
            var m = Strategie.Festplatz; float r = Strategie.FestRadius;
            var p = Hindernisse.Schiebe(m + new Vector3(Mathf.Cos(w) * r, 0f, Mathf.Sin(w) * r), Koerper + 0.1f); p.y = transform.position.y;
            return p;
        }

        /// <summary>Am Festplatz, im Takt aller: tanzen (dem wandernden Reigenplatz folgen, Clip Springen, Blick in Laufrichtung),
        /// singen (stehen, zur Mitte schauen), beten (knien, zur Mitte schauen).</summary>
        void Feiere()
        {
            var m = Strategie.Festplatz;
            switch (Strategie.FestPhase)
            {
                case "Tanzen":
                {
                    var p = Festpunkt(); var d = p - transform.position; d.y = 0f;
                    if (d.magnitude > 0.02f) transform.position = Gelaende.AufBoden(transform.position + Vector3.ClampMagnitude(d, TempoWirksam * Time.deltaTime));
                    var r = transform.position - m; r.y = 0f;
                    Schau(transform.position + Vector3.Cross(r, Vector3.up));   // tangential, in Drehrichtung
                    Spiele(clips != null && clips.Hat("Springen") ? "Springen" : "Laufen");
                    break;
                }
                case "Singen": Schau(m); Spiele("Stehen"); break;
                default: Schau(m); Spiele(clips != null && clips.Hat("Knien") ? "Knien" : "Stehen"); break;
            }
        }

        /// <summary>Ans Lagerfeuer: jeder auf seinem Platz im Ring 2–3 m ums Feuer (Platz nach Namen), dann stehen.</summary>
        void ZumFeuer()
        {
            float w = (Mathf.Abs(name.GetHashCode()) % 360) * Mathf.Deg2Rad, r = 2f + (Mathf.Abs(name.GetHashCode() / 360) % 10) * 0.1f;
            var platz = Hindernisse.Schiebe(Feuerplatz + new Vector3(Mathf.Cos(w) * r, 0f, Mathf.Sin(w) * r), Koerper + 0.2f); platz.y = transform.position.y;
            ZeigeSteckteil(null);
            var d = platz - transform.position; d.y = 0f;
            if (d.magnitude < 0.3f) { zustand = Zustand.Steht; rest = 5f; Schau(Feuerplatz); clips?.Spiele("Stehen"); return; }
            ziel = platz; zustand = Zustand.Gehen; Neu(); clips?.Spiele("Laufen");
        }

        /// <summary>Strategie gewechselt: wer gerade nichts Dringendes tut, richtet sich neu aus. Wer Last trägt oder arbeitet,
        /// bringt den Gang zu Ende, außer bei Lager, Verteidigen, Zelte und Erholen.</summary>
        void Wechsel()
        {
            ausgenommen = false;
            var a = Strategie.Laufend;
            bool dringend = a == Strategie.Art.Lager || a == Strategie.Art.Verteidigen || a == Strategie.Art.Zelte || a == Strategie.Art.Erholen;
            if (a == Strategie.Art.Zelte && (zustand == Zustand.Schlafen || zustand == Zustand.ZumSchlafplatz)) return;   // liegt schon im Zelt oder ist auf dem Weg
            switch (zustand)
            {
                case Zustand.Liegen: return;
                case Zustand.Bauen: if (a == Strategie.Art.Umzug && Lagerumzug.Aktiv != null && Lagerumzug.Aktiv.Offen(BauTeil)) return; break;   // weiterarbeiten
                case Zustand.Schlafen: if (Wirtschaft.Nacht || (Kind && Abend) || tagschlaf) return; if (Zelt != null && person != null && person.ImZelt) InsZelt(false); break;
                case Zustand.ZumSchlafplatz: if (Wirtschaft.Nacht || (Kind && Abend)) return; break;
                case Zustand.Erholen: if (person != null && person.Schwerverletzt) return; break;
                case Zustand.ZurWache: case Zustand.Wache: if (Abend) return; break;
                case Zustand.Arbeiten: case Zustand.Zurueck: case Zustand.Abladen: if (!dringend) return; break;
            }
            Befohlen = false; ZeigeSteckteil(null); Los();
        }

        void Spiele(string clip) { if (clipJetzt == clip) return; clipJetzt = clip; clips?.Spiele(clip); }

        /// <summary>Pirsch: dem Tier folgen (Ziel wird neu gesetzt, wenn es sich mehr als 1,5 m bewegt hat), aus Wurfweite werfen.</summary>
        void Pirschen()
        {
            if (beute == null || !beute.isActiveAndEnabled || (pirschZeit -= Time.deltaTime) <= 0f || Abend || !Folgt(Strategie.Art.Jagen)) { beute = null; Los(); return; }
            var bp = beute.transform.position; var d = bp - transform.position; d.y = 0f;
            if (d.magnitude <= Strategie.Wurfweite)
            {
                zustand = Zustand.Wurf; rest = 1.2f; Schau(bp); clips?.Spiele(clips != null && clips.Hat("Jagen") ? "Jagen" : "Stehen"); return;
            }
            if ((bp - jagdZiel).sqrMagnitude > 2.25f) jagdZiel = bp;
            if (Geh(jagdZiel)) { jagdZiel = bp; Neu(); }
        }

        void Werfen()
        {
            if ((rest -= Time.deltaTime) > 0f) return;
            if (beute != null && beute.isActiveAndEnabled)
            {
                var d = beute.transform.position - transform.position; d.y = 0f;
                if (d.magnitude <= Strategie.Wurfweite + 1.5f)
                {
                    int helfer = 0; foreach (var j in Alle) if (j != null && j != this && j.Beute == beute && (j.transform.position - beute.transform.position).sqrMagnitude < 100f) helfer++;
                    float chance = Strategie.Trefferchance(beute, person != null ? person.Kraft : 1f, helfer);
                    Wuerfe++;
                    if (rng.NextDouble() < chance)
                    {   // getroffen: Beute tragen
                        Treffer++;
                        mitHund = Hund.Nah(transform.position, 6f) != null;
                        erlegt = beute.Anzeigename; Ertraege = beute.Erlege(); vorkommen = null; geerntet = -1; beute = null;
                        HeimTragen(); return;
                    }
                    beute.Scheuche(transform);
                }
            }
            zustand = Zustand.Pirsch; Neu(); clips?.Spiele("Laufen");
        }
        /// <summary>Zähler für Tests: Speerwürfe und Treffer.</summary>
        public static int Wuerfe, Treffer;

        /// <summary>Verteidigen: zum gefährlichsten Raubtier rennen und es mit dem Speer stellen; ohne Gefahr im Ring ums Feuer nach außen schauen.</summary>
        void Verteidigen()
        {
            if (!Folgt(Strategie.Art.Verteidigen) || Wirtschaft.Nacht) { eilt = false; Los(); return; }
            if ((rest -= Time.deltaTime) <= 0f) { rest = 0.5f; gegner = Strategie.Gefahr(); }
            if (gegner == null || !gegner.isActiveAndEnabled)
            {
                eilt = false;
                float w = (Mathf.Abs(name.GetHashCode()) % 360) * Mathf.Deg2Rad;
                var platz = Hindernisse.Schiebe(Feuerplatz + new Vector3(Mathf.Cos(w), 0f, Mathf.Sin(w)) * 3f, Koerper + 0.2f); platz.y = transform.position.y;
                var d = platz - transform.position; d.y = 0f;
                if (d.magnitude > 0.3f) { if (Geh(platz)) Neu(); Spiele("Laufen"); }
                else { Schau(transform.position + (transform.position - Feuerplatz)); Spiele("Stehen"); }
                return;
            }
            var gp = gegner.transform.position; var zu = gp - transform.position; zu.y = 0f;
            if (zu.magnitude > 1.8f)
            {
                eilt = true;
                if ((gp - jagdZiel).sqrMagnitude > 1f) jagdZiel = gp;
                if (Geh(jagdZiel)) { jagdZiel = gp; Neu(); }
                Spiele(clips != null && clips.Hat("Rennen") ? "Rennen" : "Laufen");
            }
            else { eilt = false; Schau(gp); Spiele(clips != null && clips.Hat("Jagen") ? "Jagen" : "Stehen"); }
        }

        /// <summary>Was dieser Gang hauptsächlich bringt: der erste Ertrag mit Menge (Jäger: Fleisch, Holzsammler: Holz).</summary>
        public string Hauptertrag { get { if (Ertraege != null) foreach (var e in Ertraege) if (e.Menge > 0) return e.Schluessel; return null; } }
        /// <summary>Der Speicher, an dem dieser Gang abgeladen wird (Beerenkorb, Trockengestell …), sonst null.</summary>
        public Speicher Abladeort => Hauptertrag != null ? Speicher.Fuer(Hauptertrag, Lager) : null;

        void HeimTragen()
        {
            zustand = Zustand.Zurueck;
            var sp = Abladeort;
            if (sp != null) ziel = sp.Ablageplatz(rng);   // zum Speicher dieses Rohstoffs
            else
            {
                double a = rng.NextDouble() * Mathf.PI * 2.0; float r = 0.6f + (float)rng.NextDouble() * 0.6f;
                ziel = Lager + new Vector3(Mathf.Cos((float)a) * r, 0f, Mathf.Sin((float)a) * r);
            }
            ziel.y = transform.position.y;
            ziel = Hindernisse.Schiebe(ziel, Koerper + 0.2f);                 // Ablageplatz nie im Feuer oder Zelt
            Neu(); clips?.Spiele(Zurueck);
        }

        void ZumSchlafplatz()
        {
            if (ZeltDa != null)
            {   // zum Eingang (Zeltvorderseite zeigt zum Feuer), dann hinein
                var ein = Zelt.position + Zelt.forward * 1.4f; ein.y = transform.position.y;
                vorZelt = ein; ziel = Hindernisse.Schiebe(ein, Koerper + 0.2f);
                zustand = Zustand.ZumSchlafplatz; Neu(); clips?.Spiele("Laufen"); return;
            }
            double a = rng.NextDouble() * Mathf.PI * 2.0; float r = 0.2f + (float)rng.NextDouble() * 0.5f;
            ziel = Nachtplatz + new Vector3(Mathf.Cos((float)a) * r, 0f, Mathf.Sin((float)a) * r); ziel.y = transform.position.y;
            ziel = Hindernisse.Schiebe(ziel, Koerper + 0.3f);
            zustand = Zustand.ZumSchlafplatz; Neu(); clips?.Spiele("Laufen");
        }

        /// <summary>Ins Zelt legen (versetzt, damit mehrere Platz haben) bzw. morgens vor den Eingang treten.</summary>
        void InsZelt(bool hinein)
        {
            if (person == null) person = GetComponent<Person>();
            if (hinein)
            {
                int platz = Mathf.Abs(name.GetHashCode()) % 4;
                var p = Zelt.position + Zelt.right * ((platz % 2) * 0.5f - 0.25f) + Zelt.forward * ((platz / 2) * 0.5f - 0.45f);
                transform.position = Gelaende.AufBoden(p); Schau(Zelt.position + Zelt.forward * 3f);
                if (person != null) person.ImZelt = true;
            }
            else
            {
                if (person != null && !person.ImZelt) return;   // lag gar nicht im Zelt (z. B. beim Umzug im Freien geschlafen)
                transform.position = Gelaende.AufBoden(vorZelt == Vector3.zero ? Zelt.position + Zelt.forward * 1.4f : vorZelt);
                if (person != null) person.ImZelt = false;
            }
        }

        Person person; bool erholtAngekommen, liegtAngekommen, tagschlaf;

        /// <summary>Am Ende seiner Kräfte: ins Zelt (falls zugeteilt) bzw. ans Feuer gehen, dort hinlegen (Clip Liegen).</summary>
        void ZumLiegen()
        {
            ZeigeSteckteil(null); eilt = false; zustand = Zustand.Liegen; liegtAngekommen = false;
            var feuer = Feuerplatz; var weg = transform.position - feuer; weg.y = 0f; if (weg.sqrMagnitude < 0.01f) weg = transform.forward;
            ziel = ZeltDa != null ? Zelt.position + Zelt.forward * 1.4f : feuer + weg.normalized * 1.8f; ziel.y = transform.position.y;
            ziel = Hindernisse.Schiebe(ziel, Koerper + 0.2f);
            Neu(); clips?.Spiele("Laufen");
        }
        void LiegenSchritt(Koerper k)
        {
            if (liegtAngekommen) return;
            if (Geh(ziel)) { liegtAngekommen = true; if (ZeltDa != null) { vorZelt = ziel; InsZelt(true); } else Schau(Feuerplatz); k.Hinlegen(true); }
        }

        /// <summary>Schwer verletzt: Arbeit liegen lassen, ans Lagerfeuer gehen und heilen, bis die Verletzung unter 0,2 liegt.</summary>
        void Erholen(bool kraut = true)
        {
            zustand = Zustand.Erholen; rest = 2f; erholtAngekommen = false;
            if (kraut && person != null && Stamm.Aktiv != null && Stamm.Aktiv.Nimm("Kraeuter", 1)) person.Verletzung = Mathf.Max(0f, person.Verletzung - 0.2f);   // Heilkraft der Kräuter
            var feuer = Feuerplatz;   // am Feuer, nicht am eigenen Ablageplatz (der Holzstapel liegt außerhalb der schnellen Heilung)
            var weg = transform.position - feuer; weg.y = 0f; if (weg.sqrMagnitude < 0.01f) weg = transform.forward;
            ziel = feuer + weg.normalized * 1.6f; ziel.y = transform.position.y;
            ziel = Hindernisse.Schiebe(ziel, Koerper + 0.2f);
            Neu(); clips?.Spiele("Laufen");
        }

        void Update()
        {
            if (person == null) person = GetComponent<Person>();
            var koerper = person != null ? person.Koerper : null;
            if (koerper != null && koerper.AmEnde) { if (zustand != Zustand.Liegen) ZumLiegen(); LiegenSchritt(koerper); return; }   // am Ende seiner Kräfte: ans Feuer und hinlegen
            if (koerper != null && koerper.Muedigkeit >= 0.85f && !Wirtschaft.Nacht && !Befohlen && (zustand == Zustand.Hin || zustand == Zustand.Warten || zustand == Zustand.Steht)
                && Strategie.Laufend != Strategie.Art.Verteidigen && Strategie.Laufend != Strategie.Art.Lager)
            { ZeigeSteckteil(null); tagschlaf = true; ZumSchlafplatz(); return; }                                                    // übermüdet: unterwegs umkehren und schlafen
            if (Kraftlos && !Ernaehrung.Leicht(Aufgabe) && (zustand == Zustand.Hin || zustand == Zustand.Arbeiten || zustand == Zustand.Pirsch || zustand == Zustand.Verteidigt))
            { Befohlen = false; ZeigeSteckteil(null); Los(); return; }                                                                // kraftlos: schwere Arbeit liegen lassen
            if (zustand == Zustand.Liegen) { koerper?.Hinlegen(false); if (Zelt != null && person != null && person.ImZelt) InsZelt(false); Los(); return; }                                              // wieder bei Kräften
            if (gesehen != Strategie.Stand) { gesehen = Strategie.Stand; if (rng != null) Wechsel(); }
            if (person != null && person.Schwerverletzt && zustand != Zustand.Erholen && zustand != Zustand.Schlafen && zustand != Zustand.ZumSchlafplatz
                && zustand != Zustand.ZurWache && zustand != Zustand.Wache) Erholen();   // Wachen stehen am Feuer und heilen dort
            if (Kind && Abend && zustand != Zustand.Schlafen && zustand != Zustand.ZumSchlafplatz && zustand != Zustand.Erholen && zustand != Zustand.Zurueck && zustand != Zustand.Abladen)
            { Befohlen = false; ZumSchlafplatz(); return; }   // Regel: Kinder abends immer ins Lager, am besten ins Zelt
            Wachen();
            if (Erwachsen && Abend && !Befohlen && !Wirtschaft.Nacht && (zustand == Zustand.Warten || zustand == Zustand.Steht || zustand == Zustand.Gehen))
            { ZurWache(); return; }
            if (Wirtschaft.Nacht && !Befohlen && zustand == Zustand.Hin)
            { if (Waechter) ZurWache(); else ZumSchlafplatz(); return; }   // Regel: nachts geht niemand mehr hinaus; wer auf dem Hinweg ist, kehrt um (Heimkehrer mit Last kommen heim)   // Regel: Erwachsene halten abends Nachtwache am Lager, am Feuer
            switch (zustand)
            {
                case Zustand.Hin:
                    if (Geh(ziel))
                    {
                        zustand = Zustand.Arbeiten; rest = DauerWirksam;
                        vorkommen = zielObjekt != null ? zielObjekt.GetComponent<Vorkommen>() : null; geerntet = -1;
                        mitHund = Aufgabe == "Tiere jagen" && Hund.Nah(transform.position, 6f) != null;
                        if (vorkommen != null)
                        {   // vom Strauch nehmen: die Beeren verschwinden dort
                            int will = 0; foreach (var e in Ertraege) if (e.Schluessel == vorkommen.Schluessel) will = Mathf.Max(will, e.Menge);
                            geerntet = vorkommen.Nimm(will);
                        }
                        Schau(zielObjekt != null ? zielObjekt.position : ziel);
                        clips?.Spiele(Arbeiten);
                    }
                    break;
                case Zustand.Arbeiten:
                    rest -= Time.deltaTime;
                    if (rest <= 0f)
                    {
                        if (Aufgabe == "Baum fällen" && zielObjekt != null && zielObjekt.GetComponent<Faellung>() == null) Befehle.Faelle(zielObjekt, transform.position);   // Baum verschwindet, Stumpf bleibt
                        HeimTragen();
                    }
                    break;
                case Zustand.Zurueck:
                    if (Geh(ziel))
                    {
                        zustand = Zustand.Abladen; rest = Pause;
                        Abliefern();
                        Schau(Lager);
                        clips?.Spiele("Stehen");
                    }
                    break;
                case Zustand.Abladen:
                case Zustand.Warten:
                    rest -= Time.deltaTime;
                    if (rest <= 0f) Los();
                    break;
                case Zustand.ZumSchlafplatz:
                    if (Geh(ziel)) { zustand = Zustand.Schlafen; if (ZeltDa != null) InsZelt(true); else Schau(Lager); clips?.Spiele("Schlafen"); }
                    break;
                case Zustand.ZurWache:
                    if (Geh(ziel)) { zustand = Zustand.Wache; Schau(transform.position + (transform.position - Feuerplatz)); ZeigeSteckteil("Speer"); clips?.Spiele("Stehen"); }
                    break;
                case Zustand.Wache:
                    if (!Abend) { ZeigeSteckteil(null); zustand = Zustand.Warten; rest = 1f + 2f * (float)rng.NextDouble(); break; }   // Morgen: Arbeit
                    if (Wirtschaft.Nacht && !Waechter) { ZeigeSteckteil(null); ZumSchlafplatz(); break; }                                // Nacht: nur Wächter bleiben
                    {   // Wachplatz nicht erreicht (Weg aufgegeben): neuen Platz im Feuerschutz suchen, höchstens alle 3 s
                        var amFeuer = transform.position - Feuerplatz; amFeuer.y = 0f;
                        if (amFeuer.magnitude > 3.5f && (rest -= Time.deltaTime) <= 0f) { rest = 3f; ZurWache(); }
                    }
                    break;
                case Zustand.Pirsch: Pirschen(); break;
                case Zustand.Wurf: Werfen(); break;
                case Zustand.Verteidigt: Verteidigen(); break;
                case Zustand.Erholen:
                    if (!erholtAngekommen)
                    {
                        if (Geh(ziel)) { erholtAngekommen = true; Schau(Feuerplatz); clips?.Spiele(clips != null && clips.Hat("Sitzen") ? "Sitzen" : "Stehen"); }
                        break;
                    }
                    rest -= Time.deltaTime;
                    if (rest <= 0f) { rest = 2f; if (((person == null || person.Verletzung < 0.2f) && !Folgt(Strategie.Art.Erholen)) || Wirtschaft.Nacht) Los(); }
                    break;
                case Zustand.Schlafen:
                    if (Wirtschaft.Nacht && Waechter) { if (Zelt != null) InsZelt(false); ZurWache(); break; }   // eingeteilte Wache schläft nicht
                    if (tagschlaf) { var kpz = person != null ? person.Koerper : null; if (kpz != null && kpz.Muedigkeit >= 0.35f && !Wirtschaft.Nacht) break; tagschlaf = false; }
                    if (!Wirtschaft.Nacht && !(Kind && Abend) && !Folgt(Strategie.Art.Zelte)) { if (Zelt != null) InsZelt(false); zustand = Zustand.Warten; rest = 1f + 2f * (float)rng.NextDouble(); clips?.Spiele("Stehen"); }
                    break;
                case Zustand.Feiern:
                    if (Wirtschaft.Nacht) { festDa = false; if (Waechter) ZurWache(); else ZumSchlafplatz(); break; }   // Nachtruhe; morgens geht das Fest weiter
                    if (!Folgt(Strategie.Art.Feiern)) { festDa = false; Los(); break; }
                    if (!festDa) { if (Geh(ziel)) festDa = true; break; }
                    Feiere();
                    break;
                case Zustand.Gehen:
                    if (Wirtschaft.Nacht) { if (Waechter) ZurWache(); else ZumSchlafplatz(); break; }
                    if (Geh(ziel)) { zustand = Zustand.Steht; rest = Wartezeit; clips?.Spiele("Stehen"); }
                    break;
                case Zustand.Bauen:
                {
                    var lu = Lagerumzug.Aktiv;
                    if (Wirtschaft.Nacht || lu == null || !lu.Offen(BauTeil)) { BauTeil = null; Los(); break; }   // erledigt (z. B. von einem anderen) oder Phase vorbei
                    if (!bauDa)
                    {
                        if (Geh(ziel)) { bauDa = true; rest = bauDauer = lu.Dauer(BauTeil); Schau(BauTeil.T.position); clips?.Spiele("Sammeln"); }
                        break;
                    }
                    rest -= Time.deltaTime;
                    lu.Arbeite(BauTeil, 1f - Mathf.Max(0f, rest) / Mathf.Max(0.01f, bauDauer));   // Zelte zeigen dabei ihre Baustufen
                    if (rest <= 0f) { var t = BauTeil; BauTeil = null; lu.Fertig(t, this); Los(); }
                    break;
                }
                case Zustand.Steht:
                    if (Wirtschaft.Nacht) { if (Waechter) ZurWache(); else ZumSchlafplatz(); break; }
                    rest -= Time.deltaTime;
                    if (rest <= 0f && Selbststaendig) { Befohlen = false; ausgenommen = false; Los(); }   // ohne Auftrag wieder selbstständig (bzw. zurück in die Strategie)
                    break;
            }
        }

        static bool Schwer(string schluessel) => schluessel == "Holz" || schluessel == "Fleisch" || schluessel == "Fell";
        bool mitHund;   // ein Hund war bei der Jagd dabei: ein Fleisch mehr
        string erlegt;  // Tierart der Speerbeute, für die Meldung beim Abliefern
        readonly System.Collections.Generic.List<(string, int)> gebracht = new System.Collections.Generic.List<(string, int)>();

        void Abliefern()
        {
            var s = Stamm.Aktiv; if (s == null) return;
            gebracht.Clear();
            void Gib(string k, int n) { s.Fuege(k, n); int i = gebracht.FindIndex(x => x.Item1 == k); if (i >= 0) gebracht[i] = (k, gebracht[i].Item2 + n); else gebracht.Add((k, n)); }
            foreach (var e in Ertraege)
            {
                if (vorkommen != null && e.Schluessel == vorkommen.Schluessel) { if (geerntet > 0) Gib(e.Schluessel, geerntet); continue; }   // nur, was der Strauch hergab
                if (e.Menge > 0 && rng.NextDouble() < e.Chance) Gib(e.Schluessel, Schwer(e.Schluessel) ? Mathf.Max(1, Mathf.RoundToInt(e.Menge * (person != null ? person.Kraft : 1f))) : e.Menge);   // schwere Lasten nach Kraft
            }
            if (mitHund) { Gib("Fleisch", 1); mitHund = false; }   // der Hund hat die Beute gestellt
            if (gebracht.Count > 0)
            {   // Meldung über der Statusleiste: „Monika hat Beeren gesammelt (+3 Beeren)“
                var teile = new System.Collections.Generic.List<string>(); foreach (var (k, n) in gebracht) teile.Add("+" + n + " " + k);
                string wer = person != null ? person.Name : name;
                var sp = Abladeort; string wohin = sp != null && !string.IsNullOrEmpty(sp.Titel) ? ", " + Speicherort(sp.Titel) : "";
                Meldungen.Melde(wer + " " + (erlegt != null ? "hat " + erlegt + " gejagt" : Meldungen.Getan(Aufgabe)) + " (" + string.Join(", ", teile) + wohin + ")");
            }
            erlegt = null;
            vorkommen = null; geerntet = -1;
            if (!string.IsNullOrEmpty(Braucht) && Verschleiss > 0f && rng.NextDouble() < Verschleiss) s.Nimm(Braucht, 1);   // Speer zerbrochen
        }

        /// <summary>„in den Beerenkorb“, „ans Trockengestell“, „in die Vorratsgrube“ … für die Meldung beim Abliefern.</summary>
        public static string Speicherort(string titel)
        {
            switch (titel)
            {
                case "Beerenkorb": case "Pilzkorb": return "in den " + titel;
                case "Vorratsgrube": return "in die Vorratsgrube";
                case "Wasserschläuche": return "in die Wasserschläuche";
                case "Knochenhaufen": case "Holzstapel": return "auf den " + titel;
                case "Werkplatz": return "zum Werkplatz";
                default: return "ans " + titel;   // Trockengestell, Kräutergestell
            }
        }

        void Schau(Vector3 p)
        {
            var d = p - transform.position; d.y = 0f;
            if (d.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
        }

        System.Collections.Generic.List<Vector3> weg; int wegIndex; Vector3 wegZiel; int neuversuche;
        Vorkommen vorkommen; int geerntet = -1;   // Vorrat am Ziel und was dieser Gang davon genommen hat
        /// <summary>Kinder (unter 12) gehen in der Abenddämmerung ins Lager bzw. Zelt und bleiben bis zum Morgen.</summary>
        bool Kind => person != null && person.Alter < 12;
        static bool Abend => Tagesverlauf.Aktiv != null && Tagesverlauf.Aktiv.Tageslicht < 0.5f;
        bool Erwachsen => person != null && person.Alter >= 18;

        /// <summary>Nachtwache: so viele Erwachsene (Männer zuerst, dann nach Namen) bleiben die ganze Nacht am Feuer.</summary>
        public static int Nachtwachen = 2;
        static readonly System.Collections.Generic.HashSet<Sammler> wachen = new System.Collections.Generic.HashSet<Sammler>();
        static bool wachenGesetzt;
        public bool Waechter => wachen.Contains(this);
        static void Wachen()
        {
            if (!Abend) { wachenGesetzt = false; wachen.Clear(); return; }
            if (wachenGesetzt) return;
            wachenGesetzt = true; wachen.Clear();
            var liste = new System.Collections.Generic.List<Sammler>();
            foreach (var sm in FindObjectsByType<Sammler>(FindObjectsSortMode.None)) if (sm.enabled && sm.Erwachsen && !sm.person.Tot && !sm.Kraftlos) liste.Add(sm);
            liste.Sort((a, b) => { int ma = a.person.Maennlich ? 0 : 1, mb = b.person.Maennlich ? 0 : 1; return ma != mb ? ma.CompareTo(mb) : string.CompareOrdinal(a.name, b.name); });
            for (int i = 0; i < liste.Count && i < Nachtwachen; i++) wachen.Add(liste[i]);
        }

        /// <summary>Zum Wachplatz am Lager (Feuer) gehen: Erwachsene abends, die Wächter die ganze Nacht.</summary>
        /// <summary>Wachplatz ist immer das Lagerfeuer, nicht der eigene Ablageplatz (Holzsammler: Holzstapel 4,2 m vom Feuer, außerhalb des Schutzes).</summary>
        Vector3 Feuerplatz => Wirtschaft.Aktiv != null && Wirtschaft.Aktiv.Lagerfeuer != null ? Wirtschaft.Aktiv.Lagerfeuer.transform.position : Lager;

        void ZurWache()
        {
            double a = rng.NextDouble() * Mathf.PI * 2.0; float r = 1.4f + (float)rng.NextDouble() * 0.6f;
            ziel = Feuerplatz + new Vector3(Mathf.Cos((float)a) * r, 0f, Mathf.Sin((float)a) * r); ziel.y = transform.position.y;
            ziel = Hindernisse.Schiebe(ziel, Koerper + 0.2f);
            zustand = Zustand.ZurWache; Neu(); clips?.Spiele("Laufen");
        }
        /// <summary>Zähler für Tests: angekommene Gänge und aufgegebene (kein Fortschritt).</summary>
        public static int Angekommen, Aufgegeben;
        /// <summary>Die letzten aufgegebenen Gänge (wer, wo, wohin) für Testmeldungen.</summary>
        public static readonly System.Collections.Generic.List<string> Aufgaben = new System.Collections.Generic.List<string>();

        void Neu() { seite = 0; bestAbstand = float.MaxValue; stockt = 0f; weg = null; neuversuche = 0; }

        /// <summary>Weg zum Ziel suchen; ohne Weg wird direkt gelaufen (Lenke weicht lokal aus).</summary>
        void SucheWeg(Vector3 z)
        {
            wegZiel = z; wegIndex = 0; bestAbstand = float.MaxValue; stockt = 0f;
            weg = Wegsuche.Finde(transform.position, z, Koerper);
            if (weg == null) { weg = new System.Collections.Generic.List<Vector3> { new Vector3(z.x, 0f, z.z) }; }
        }

        /// <summary>Dreht sich zum Ziel und geht hin, um Hindernisse herum; true, sobald es erreicht ist
        /// (oder der Weg seit Sekunden nicht kürzer wird, damit niemand ewig vor einem Felsen tritt).</summary>
        bool Geh(Vector3 z)
        {
            var p = transform.position;
            var dz = z - p; dz.y = 0f;
            if (dz.magnitude < 0.05f) { Angekommen++; return true; }
            if (weg == null || (wegZiel - z).sqrMagnitude > 0.01f) SucheWeg(z);
            // nächster Wegpunkt; erreicht, wenn näher als 0,3 m (letzter: 0,05 m)
            var w = weg[wegIndex]; bool letzter = wegIndex == weg.Count - 1;
            var d = w - p; d.y = 0f; float abstand = d.magnitude;
            if (abstand < (letzter ? 0.05f : 0.3f))
            {
                if (letzter) { Angekommen++; return true; }
                wegIndex++; bestAbstand = float.MaxValue; stockt = 0f; seite = 0; return false;
            }
            if (abstand < bestAbstand - 0.02f) { bestAbstand = abstand; stockt = 0f; }
            else if ((stockt += Time.deltaTime) > 2.5f)
            {   // kein Fortschritt: Weg neu suchen, nach dem dritten Mal aufgeben
                if (++neuversuche > 3)
                {
                    Aufgegeben++; Aufgaben.Add($"{name} ({p.x:0.0},{p.z:0.0})→({z.x:0.0},{z.z:0.0})"); if (Aufgaben.Count > 20) Aufgaben.RemoveAt(0);
                    return true;
                }
                SucheWeg(z); return false;
            }
            var richtung = Hindernisse.Lenke(p, w, Koerper, ref seite, true);
            if (richtung.sqrMagnitude < 1e-6f) richtung = d.normalized;
            var soll = Quaternion.LookRotation(richtung, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, soll, Drehen * Time.deltaTime);
            if (Quaternion.Angle(transform.rotation, soll) < 50f)
                transform.position = Gelaende.AufBoden(Hindernisse.Schiebe(p + richtung * Mathf.Min(TempoWirksam * Time.deltaTime, abstand), Koerper));
            return false;
        }

        void LateUpdate()
        {
            if (Getragen != null) Getragen.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        }
    }
}
