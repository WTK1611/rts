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
        [Tooltip("Einheiten je Sekunde")] public float Tempo = 0.5f;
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

        enum Zustand { Hin, Arbeiten, Zurueck, Abladen, Warten, ZumSchlafplatz, Schlafen, Erholen, Gehen, Steht }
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
                var eigene = Befehle.ZieleIn(Befehle.FindeWahl(Aufgabe), Welt, Zielmarken, zentrum, radius, transform.position);
                if (eigene.Length > 0) { Ziele = eigene; return true; }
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
            if (Wirtschaft.Nacht) { ZumSchlafplatz(); return; }
            if (person == null) person = GetComponent<Person>();
            if (person != null && person.Schwerverletzt) { Erholen(); return; }
            if (!string.IsNullOrEmpty(Braucht) && (Stamm.Aktiv == null || Stamm.Aktiv.Wert(Braucht) < 1))
            {   // kein Werkzeug: am Lager warten und es alle paar Sekunden wieder versuchen
                zustand = Zustand.Warten; rest = 3f; clips?.Spiele("Stehen"); return;
            }
            zielObjekt = Ziele[rng.Next(Ziele.Length)];
            if (zielObjekt == null) { zustand = Zustand.Warten; rest = 3f; return; }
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

        /// <summary>Schwer verletzt: Arbeit liegen lassen, ans Feuer gehen und heilen, bis die Verletzung unter 0,2 liegt.</summary>
        void Erholen()
        {
            zustand = Zustand.Erholen; rest = 2f; erholtAngekommen = false;
            if (person != null && Stamm.Aktiv != null && Stamm.Aktiv.Nimm("Kraeuter", 1)) person.Verletzung = Mathf.Max(0f, person.Verletzung - 0.2f);   // Heilkraft der Kräuter
            var weg = transform.position - Lager; weg.y = 0f; if (weg.sqrMagnitude < 0.01f) weg = transform.forward;
            ziel = Lager + weg.normalized * 1.6f; ziel.y = transform.position.y;
            ziel = Hindernisse.Schiebe(ziel, Koerper + 0.2f);
            Neu(); clips?.Spiele("Laufen");
        }

        void Update()
        {
            if (person == null) person = GetComponent<Person>();
            if (person != null && person.Schwerverletzt && zustand != Zustand.Erholen && zustand != Zustand.Schlafen && zustand != Zustand.ZumSchlafplatz) Erholen();
            switch (zustand)
            {
                case Zustand.Hin:
                    if (Geh(ziel))
                    {
                        zustand = Zustand.Arbeiten; rest = SammelDauer;
                        Schau(zielObjekt != null ? zielObjekt.position : ziel);
                        clips?.Spiele(Arbeiten);
                    }
                    break;
                case Zustand.Arbeiten:
                    rest -= Time.deltaTime;
                    if (rest <= 0f)
                    {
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
                case Zustand.Erholen:
                    if (!erholtAngekommen)
                    {
                        if (Geh(ziel)) { erholtAngekommen = true; Schau(Lager); clips?.Spiele(clips != null && clips.Hat("Sitzen") ? "Sitzen" : "Stehen"); }
                        break;
                    }
                    rest -= Time.deltaTime;
                    if (rest <= 0f) { rest = 2f; if (person == null || person.Verletzung < 0.2f || Wirtschaft.Nacht) Los(); }
                    break;
                case Zustand.Schlafen:
                    if (!Wirtschaft.Nacht) { if (Zelt != null) InsZelt(false); zustand = Zustand.Warten; rest = 1f + 2f * (float)rng.NextDouble(); clips?.Spiele("Stehen"); }
                    break;
                case Zustand.Gehen:
                    if (Wirtschaft.Nacht) { ZumSchlafplatz(); break; }
                    if (Geh(ziel)) { zustand = Zustand.Steht; rest = Wartezeit; clips?.Spiele("Stehen"); }
                    break;
                case Zustand.Steht:
                    if (Wirtschaft.Nacht) { ZumSchlafplatz(); break; }
                    rest -= Time.deltaTime;
                    if (rest <= 0f && Selbststaendig) { Befohlen = false; Los(); }   // ohne Auftrag wieder selbstständig
                    break;
            }
        }

        void Abliefern()
        {
            var s = Stamm.Aktiv; if (s == null) return;
            foreach (var e in Ertraege)
                if (e.Menge > 0 && rng.NextDouble() < e.Chance) s.Fuege(e.Schluessel, e.Menge);
            if (!string.IsNullOrEmpty(Braucht) && Verschleiss > 0f && rng.NextDouble() < Verschleiss) s.Nimm(Braucht, 1);   // Speer zerbrochen
        }

        void Schau(Vector3 p)
        {
            var d = p - transform.position; d.y = 0f;
            if (d.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
        }

        void Neu() { seite = 0; bestAbstand = float.MaxValue; stockt = 0f; }

        /// <summary>Dreht sich zum Ziel und geht hin, um Hindernisse herum; true, sobald es erreicht ist
        /// (oder der Weg seit Sekunden nicht kürzer wird, damit niemand ewig vor einem Felsen tritt).</summary>
        bool Geh(Vector3 z)
        {
            var p = transform.position;
            var d = z - p; d.y = 0f;
            float abstand = d.magnitude;
            if (abstand < 0.05f) return true;
            if (abstand < bestAbstand - 0.02f) { bestAbstand = abstand; stockt = 0f; }
            else if ((stockt += Time.deltaTime) > 5f) return true;
            var richtung = Hindernisse.Lenke(p, z, Koerper, ref seite, true);
            if (richtung.sqrMagnitude < 1e-6f) richtung = d.normalized;
            var soll = Quaternion.LookRotation(richtung, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, soll, Drehen * Time.deltaTime);
            if (Quaternion.Angle(transform.rotation, soll) < 50f)
                transform.position = Gelaende.AufBoden(Hindernisse.Schiebe(p + richtung * Mathf.Min(Tempo * Time.deltaTime, abstand), Koerper));
            return false;
        }

        void LateUpdate()
        {
            if (Getragen != null) Getragen.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        }
    }
}
