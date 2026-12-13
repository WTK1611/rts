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
        /// <summary>Wirksames Gehtempo: Tempo × Tempofaktor des Alters.</summary>
        public float TempoWirksam => Tempo * (person != null ? person.Tempofaktor : 1f);
        /// <summary>Wirksame Arbeitsdauer: SammelDauer ÷ Kraftfaktor des Alters (Kinder und Alte brauchen länger).</summary>
        public float DauerWirksam => SammelDauer / Mathf.Max(0.1f, person != null ? person.Kraftfaktor : 1f);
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

        enum Zustand { Hin, Arbeiten, Zurueck, Abladen, Warten, ZumSchlafplatz, Schlafen, Erholen, Gehen, Steht, ZurWache, Wache }
        Zustand zustand;
        Vector3 ziel;
        Transform zielObjekt;
        float rest, bestAbstand, stockt;
        int seite;
        ClipSpieler clips;
        System.Random rng;

        /// <summary>Was gerade getan wird, für Anzeigen: Hin, Arbeiten, Zurueck, Abladen, Warten, Schlafen.</summary>
        public string Tut => zustand.ToString();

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
            ziel = punkt; ziel.y = transform.position.y; Befohlen = true;
            zustand = Zustand.Gehen; Neu(); clips?.Spiele("Laufen");
        }

        /// <summary>Befehl: neue Aufgabe mit diesen Zielen übernehmen und sofort losgehen (nachts erst am Morgen).</summary>
        public void Uebernimm(Befehle.Aufgabe a, Transform[] ziele)
        {
            if (clips == null) clips = GetComponent<ClipSpieler>();
            if (rng == null) rng = new System.Random(Seed * 7919 + Mathf.Abs(name.GetHashCode()) % 100000);
            Setze(a, ziele); Befohlen = true;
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
        bool WaehleSelbst()
        {
            var st = Stamm.Aktiv; if (st == null || (Welt == null && Zielmarken == null)) return false;
            if (person == null) person = GetComponent<Person>();
            bool kind = person != null && person.Alter < 12;
            var zentrum = st.Zentrum; float radius = st.Radius;
            var zaehler = new System.Collections.Generic.Dictionary<string, int>();
            foreach (var o in FindObjectsByType<Sammler>(FindObjectsSortMode.None)) if (o != this && o.enabled && !string.IsNullOrEmpty(o.Aufgabe)) zaehler[o.Aufgabe] = (zaehler.TryGetValue(o.Aufgabe, out var c) ? c : 0) + 1;
            Befehle.Aufgabe beste = null; Transform[] besteZiele = null; float bester = float.MaxValue, laufend = float.MaxValue;
            foreach (var w in Befehle.Selbstwahl)
            {
                if (kind && (!string.IsNullOrEmpty(w.aufgabe.Braucht) || w.aufgabe.Arbeiten == "Jagen")) continue;
                if (!string.IsNullOrEmpty(w.aufgabe.Braucht) && st.Wert(w.aufgabe.Braucht) < 1) continue;
                string key = w.aufgabe.Ertraege[0].Schluessel; int grenze = st.Obergrenze(key); if (grenze <= 0) continue;
                float fuell = (float)st.Wert(key) / grenze + 0.15f * (zaehler.TryGetValue(w.aufgabe.Name, out var n) ? n : 0);
                if (w.aufgabe.Name == Aufgabe) laufend = fuell;
                if (fuell >= bester) continue;
                var ziele = Befehle.ZieleIn(w, Welt, Zielmarken, zentrum, radius, transform.position);
                if (ziele.Length == 0) continue;
                bester = fuell; beste = w.aufgabe; besteZiele = ziele;
            }
            if (beste == null) return false;
            if (beste.Name == Aufgabe || laufend <= bester + 0.2f)
            {   // laufende Aufgabe behalten, aber Ziele auf die Reichweite beschränken
                var wahl = Befehle.FindeWahl(Aufgabe);
                var eigene = Befehle.ZieleIn(wahl, Welt, Zielmarken, zentrum, radius, transform.position);
                if (eigene.Length > 0) { Setze(wahl.aufgabe, eigene); return true; }   // ganz übernehmen: Ertrag und Werkzeug aus dem Szenenbau galten sonst weiter
            }
            Setze(beste, besteZiele); return true;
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
            if (Selbststaendig && !Befohlen) WaehleSelbst();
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

        void ZumSchlafplatz()
        {
            if (Zelt != null)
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
                transform.position = Gelaende.AufBoden(vorZelt == Vector3.zero ? Zelt.position + Zelt.forward * 1.4f : vorZelt);
                if (person != null) person.ImZelt = false;
            }
        }

        Person person; bool erholtAngekommen;

        /// <summary>Schwer verletzt: Arbeit liegen lassen, ans Lagerfeuer gehen und heilen, bis die Verletzung unter 0,2 liegt.</summary>
        void Erholen()
        {
            zustand = Zustand.Erholen; rest = 2f; erholtAngekommen = false;
            if (person != null && Stamm.Aktiv != null && Stamm.Aktiv.Nimm("Kraeuter", 1)) person.Verletzung = Mathf.Max(0f, person.Verletzung - 0.2f);   // Heilkraft der Kräuter
            var feuer = Feuerplatz;   // am Feuer, nicht am eigenen Ablageplatz (der Holzstapel liegt außerhalb der schnellen Heilung)
            var weg = transform.position - feuer; weg.y = 0f; if (weg.sqrMagnitude < 0.01f) weg = transform.forward;
            ziel = feuer + weg.normalized * 1.6f; ziel.y = transform.position.y;
            ziel = Hindernisse.Schiebe(ziel, Koerper + 0.2f);
            Neu(); clips?.Spiele("Laufen");
        }

        void Update()
        {
            if (person == null) person = GetComponent<Person>();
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
                        zustand = Zustand.Zurueck;
                        double a = rng.NextDouble() * Mathf.PI * 2.0; float r = 0.6f + (float)rng.NextDouble() * 0.6f;
                        ziel = Lager + new Vector3(Mathf.Cos((float)a) * r, 0f, Mathf.Sin((float)a) * r); ziel.y = transform.position.y;
                        ziel = Hindernisse.Schiebe(ziel, Koerper + 0.2f);                 // Ablageplatz nie im Feuer oder Zelt
                        Neu(); clips?.Spiele(Zurueck);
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
                    if (Geh(ziel)) { zustand = Zustand.Schlafen; if (Zelt != null) InsZelt(true); else Schau(Lager); clips?.Spiele("Schlafen"); }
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
                case Zustand.Erholen:
                    if (!erholtAngekommen)
                    {
                        if (Geh(ziel)) { erholtAngekommen = true; Schau(Feuerplatz); clips?.Spiele(clips != null && clips.Hat("Sitzen") ? "Sitzen" : "Stehen"); }
                        break;
                    }
                    rest -= Time.deltaTime;
                    if (rest <= 0f) { rest = 2f; if (person == null || person.Verletzung < 0.2f || Wirtschaft.Nacht) Los(); }
                    break;
                case Zustand.Schlafen:
                    if (Wirtschaft.Nacht && Waechter) { if (Zelt != null) InsZelt(false); ZurWache(); break; }   // eingeteilte Wache schläft nicht
                    if (!Wirtschaft.Nacht && !(Kind && Abend)) { if (Zelt != null) InsZelt(false); zustand = Zustand.Warten; rest = 1f + 2f * (float)rng.NextDouble(); clips?.Spiele("Stehen"); }
                    break;
                case Zustand.Gehen:
                    if (Wirtschaft.Nacht) { if (Waechter) ZurWache(); else ZumSchlafplatz(); break; }
                    if (Geh(ziel)) { zustand = Zustand.Steht; rest = Wartezeit; clips?.Spiele("Stehen"); }
                    break;
                case Zustand.Steht:
                    if (Wirtschaft.Nacht) { if (Waechter) ZurWache(); else ZumSchlafplatz(); break; }
                    rest -= Time.deltaTime;
                    if (rest <= 0f && Selbststaendig) { Befohlen = false; Los(); }   // ohne Auftrag wieder selbstständig
                    break;
            }
        }

        static bool Schwer(string schluessel) => schluessel == "Holz" || schluessel == "Fleisch" || schluessel == "Fell";
        bool mitHund;   // ein Hund war bei der Jagd dabei: ein Fleisch mehr

        void Abliefern()
        {
            var s = Stamm.Aktiv; if (s == null) return;
            foreach (var e in Ertraege)
            {
                if (vorkommen != null && e.Schluessel == vorkommen.Schluessel) { if (geerntet > 0) s.Fuege(e.Schluessel, geerntet); continue; }   // nur, was der Strauch hergab
                if (e.Menge > 0 && rng.NextDouble() < e.Chance) s.Fuege(e.Schluessel, Schwer(e.Schluessel) ? Mathf.Max(1, Mathf.RoundToInt(e.Menge * (person != null ? person.Kraftfaktor : 1f))) : e.Menge);   // schwere Lasten nach Kraft
            }
            if (mitHund) { s.Fuege("Fleisch", 1); mitHund = false; }   // der Hund hat die Beute gestellt
            vorkommen = null; geerntet = -1;
            if (!string.IsNullOrEmpty(Braucht) && Verschleiss > 0f && rng.NextDouble() < Verschleiss) s.Nimm(Braucht, 1);   // Speer zerbrochen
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
            foreach (var sm in FindObjectsByType<Sammler>(FindObjectsSortMode.None)) if (sm.Erwachsen) liste.Add(sm);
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
                if (++neuversuche > 3) { Aufgegeben++; return true; }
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
