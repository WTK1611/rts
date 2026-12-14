using System;
using System.Collections.Generic;
using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Tier oder Mensch, der in einem Kreis um <see cref="Mitte"/> umherstreift: ruht (zufälliger Ruheclip,
    /// z. B. Stehen oder Fressen), sucht sich dann ein Ziel im Kreis und läuft hin (Gehclip), um Hindernisse
    /// herum (<see cref="Hindernisse"/>). Radius 0: bleibt stehen und spielt nur die Ruheclips.
    /// Höhe > 0: fliegt (Vögel) und ruht nie. <see cref="Lebensraum"/>: Land (meidet Wasser), Wasser
    /// (Fische, Enten: bleibt im Wasser, schwimmt in <see cref="Tauchen"/> unter der Oberfläche) oder Beides
    /// (Biber, Otter: an Land auf dem Boden, im Wasser an der Oberfläche).
    /// </summary>
    public sealed class Streuner : MonoBehaviour
    {
        public enum Raum { Land, Wasser, Beides }

        public Vector3 Mitte;
        public float Radius = 4f;
        [Tooltip("Einheiten je Sekunde")] public float Tempo = 0.6f;
        public string[] Ruhe = { "Stehen" };
        public string Gehen = "Laufen";
        public float RuheMin = 2f, RuheMax = 6f;
        [Tooltip("Flughöhe; 0 = am Boden")] public float Hoehe = 0f;
        public Raum Lebensraum = Raum.Land;
        [Tooltip("Wassertiere: Tiefe unter der Oberfläche (negativ), Mindesttiefe des Ziels")] public float Tauchen = 0f, Tiefe = 0.1f;
        [Tooltip("Halbbreite für das Ausweichen")] public float Koerper = 0.25f;
        [Tooltip("Drehgeschwindigkeit in Grad je Sekunde")] public float Drehen = 240f;
        public int Seed;

        public enum Wesen { Gleichgueltig, Beute, Raubtier }
        [Tooltip("Beute flieht vor Menschen; Raubtiere greifen Menschen an, außer in der Nähe von Feuer")] public Wesen Art = Wesen.Gleichgueltig;
        [Tooltip("Beute: Abstand, ab dem ein Mensch das Tier aufscheucht")] public float Scheu = 4f;
        [Tooltip("Raubtier: Abstand, in dem Menschen gejagt werden")] public float Jagdweite = 9f;
        [Tooltip("Abstand zu brennendem Feuer oder Fackel, in dem Menschen sicher sind")] public float Feuerschutz = 4.5f;
        [Tooltip("Ein Hund näher als das bricht Jagd und Angriff eines Raubtiers ab (außer Höhlenbär)")] public float Hundschreck = 2.5f;
        [Tooltip("Elternobjekt der Menschen (vom Szenenbauer gesetzt)")] public Transform Menschen;
        public string Rennen = "Rennen", Angriff = "Angriff";
        [Tooltip("Leittier der Gruppe; Mitläufer halten sich im Folgeabstand um es und ziehen mit ihm")] public Transform Leittier;
        public float Folgeabstand = 2.5f;
        [Tooltip("Alle Tiere der Gruppe (gemeinsame Liste): flieht oder jagt eines, tun es alle")] public List<Streuner> Gruppe;
        [Tooltip("Pause nach einem Angriff in Sekunden")] public float Angriffspause = 15f;
        [Tooltip("Raubtier: Verletzung (0 … 1), die ein Biss dem Menschen zufügt")] public float Schaden = 0.25f;
        [Tooltip("Raubtier: Tempofaktor bei der Jagd (Wolf 2, Bär 1,4)")] public float Jagdtempo = 2f;
        [Tooltip("Raubtier: Sekunden, die eine Jagd höchstens dauert")] public float Jagddauer = 12f;
        public string Anzeigename => Tierart(name);
        public static string Tierart(string n) { int i = n.IndexOf('_'); var a = i > 0 ? n.Substring(0, i) : n; if (n.Contains("Kalb")) a += "kalb"; return a.Replace("Hoehlenbaer", "Höhlenbär").Replace("Hoehlenloewe", "Höhlenlöwe").Replace("Saebelzahnkatze", "Säbelzahnkatze"); }
        bool gebissen;

        ClipSpieler clips;
        System.Random rng;
        Vector3 ziel;
        float warte, bestAbstand, stockt;
        bool unterwegs;
        int seite;
        public static readonly List<Streuner> Alle = new List<Streuner>();
        /// <summary>Erlegte Tiere mit der Zeit des Todes; <see cref="Strategie"/> lässt sie nach dem Nachwuchs zurückkehren.</summary>
        public static readonly List<(Streuner tier, float zeit)> Erlegte = new List<(Streuner, float)>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Leeren() { Erlegte.Clear(); }

        /// <summary>Von einem Speer getroffen: das Tier verschwindet (Nachfolger übernehmen die Führung der Gruppe) und gibt den Ertrag nach Größe.</summary>
        public Sammler.Ertrag[] Erlege()
        {
            if (Gruppe != null && Leittier == null)
            {   // war Leittier: das nächste lebende Tier führt
                Streuner neu = null;
                foreach (var g in Gruppe) if (g != null && g != this && g.isActiveAndEnabled) { neu = g; break; }
                if (neu != null) { neu.Leittier = null; foreach (var g in Gruppe) if (g != null && g != neu && g != this) g.Leittier = neu.transform; }
            }
            alarm = Alarm.Keiner; opfer = null;
            Erlegte.Add((this, Time.time));
            gameObject.SetActive(false);
            return Strategie.Beuteertrag(name);
        }

        /// <summary>Ein Speer hat verfehlt: Beute flieht vor dem Werfer (und mit ihr die Gruppe).</summary>
        public void Scheuche(Transform von)
        {
            if (Art != Wesen.Beute || !isActiveAndEnabled) return;
            opfer = von; alarm = Alarm.Flucht; alarmRest = 2.5f; seite = 0; clips?.Spiele(Rennen); unterwegs = false;
        }

        /// <summary>Nachwuchs: das Tier erscheint wieder in seinem Revier und schließt sich der Gruppe an.</summary>
        public void Wiederkehr()
        {
            Streuner fuehrer = null;
            if (Gruppe != null) foreach (var g in Gruppe) if (g != null && g != this && g.isActiveAndEnabled && g.Leittier == null) { fuehrer = g; break; }
            Leittier = fuehrer != null ? fuehrer.transform : null;
            transform.position = AufHoehe(Mitte + new Vector3(UnityEngine.Random.Range(-1f, 1f), 0f, UnityEngine.Random.Range(-1f, 1f)) * Radius * 0.5f);
            gameObject.SetActive(true); alarm = Alarm.Keiner; opfer = null;
            if (rng != null) Ruhen();
        }
        enum Alarm { Keiner, Flucht, Jagd, Angriff, Rueckzug }
        void OnEnable() { Alle.Add(this); }
        void OnDisable() { Alle.Remove(this); }
        Alarm alarm; Transform opfer; float alarmRest, pause;
        /// <summary>Für Anzeigen: ruhig, flieht, jagt, greift an, zieht sich zurück.</summary>
        public string Tut => alarm.ToString();
        public bool Flieht => alarm == Alarm.Flucht;
        public bool Jagt => alarm == Alarm.Jagd || alarm == Alarm.Angriff;
        /// <summary>Der Mensch, vor dem geflohen oder der gejagt wird.</summary>
        public Transform Bedrohung => opfer;

        void Start()
        {
            clips = GetComponent<ClipSpieler>();
            rng = new System.Random(Seed * 7919 + Mathf.Abs(name.GetHashCode()) % 100000);
            if (Mitte == Vector3.zero) Mitte = transform.position;
            if (Hoehe > 0f) { RuheMin = RuheMax = 0f; if (Gehen == "Laufen" && clips != null && clips.Hat("Fliegen")) Gehen = "Fliegen"; }
            if (Hoehe <= 0f) transform.position = AufHoehe(transform.position);
            Ruhen();
        }

        /// <summary>Höhe je Lebensraum: Boden, Wasseroberfläche (+Tauchen) oder das Höhere von beiden.</summary>
        Vector3 AufHoehe(Vector3 p)
        {
            var g = Gelaende.Aktiv; if (g == null) return p;
            float boden = g.Hoehe(p.x, p.z);
            switch (Lebensraum)
            {
                case Raum.Wasser: p.y = g.Wasser + Tauchen; break;
                case Raum.Beides: p.y = Mathf.Max(boden, g.Wasser - 0.08f); break;
                default: p.y = boden; break;
            }
            return p;
        }

        bool ZielErlaubt(Vector3 z)
        {
            var g = Gelaende.Aktiv; if (g == null || Hoehe > 0f) return true;
            float boden = g.Hoehe(z.x, z.z);
            switch (Lebensraum)
            {
                case Raum.Land: return boden > g.Wasser + 0.1f;
                case Raum.Wasser: return boden < g.Wasser - Tiefe;
                default: return true;
            }
        }

        void Ruhen()
        {
            unterwegs = false;
            warte = Mathf.Lerp(RuheMin, RuheMax, (float)rng.NextDouble());
            if (clips != null && Ruhe != null && Ruhe.Length > 0 && warte > 0f) clips.Spiele(Ruhe[rng.Next(Ruhe.Length)]);
        }

        void NeuesZiel()
        {
            // Mitläufer suchen ihr Ziel um das Leittier, das Leittier um die feste Mitte der Herde
            var mitte = Leittier != null ? Leittier.position : Mitte; float radius = Leittier != null ? Folgeabstand : Radius;
            for (int k = 0; k < 12; k++)
            {
                double a = rng.NextDouble() * Math.PI * 2.0;
                float r = radius * (float)Math.Sqrt(rng.NextDouble());
                if (Hoehe > 0f) r = Radius * (0.6f + 0.4f * (float)rng.NextDouble());   // Vögel kreisen weit außen
                ziel = mitte + new Vector3((float)Math.Cos(a) * r, Hoehe, (float)Math.Sin(a) * r);
                if (ZielErlaubt(ziel) && !(Wild && AmFeuer(ziel))) break;
            }
            unterwegs = true; seite = 0; bestAbstand = float.MaxValue; stockt = 0f;
            clips?.Spiele(Gehen);
        }

        /// <summary>Nächster Mensch (an Land) im Umkreis, oder null.</summary>
        Transform NaechsterMensch(float weite)
        {
            if (Menschen == null) return null;
            Transform best = null; float bestD = weite * weite; var p = transform.position;
            foreach (Transform m in Menschen)
            {
                var person = m.GetComponent<Person>(); if (person != null && person.ImZelt) continue;   // im Zelt in Sicherheit
                var d = m.position - p; d.y = 0f; float q = d.sqrMagnitude;
                if (q < bestD) { bestD = q; best = m; }
            }
            return best;
        }

        /// <summary>Brennt ein Feuer oder eine Fackel nahe genug an p, um Raubtiere fernzuhalten?</summary>
        /// <summary>Wildtier (alles außer dem Hund, am Boden): meidet das sichere Lager, die Zone um brennende Feuer und Fackeln.</summary>
        bool Wild => Hoehe <= 0f && !name.StartsWith("Hund") && !IstMensch();   // streifende Kinder nutzen die Tierlogik, sind aber keine Wildtiere
        bool istMensch, mensch;
        bool IstMensch() { if (!mensch) { istMensch = GetComponent<Person>() != null; mensch = true; } return istMensch; }
        /// <summary>Betritt der Schritt von p nach n die Schutzzone? (Wer schon drin ist, darf hinaus.)</summary>
        bool BetrittLager(Vector3 p, Vector3 n) => Wild && AmFeuer(n) && !AmFeuer(p);

        bool AmFeuer(Vector3 p)
        {
            foreach (var f in Feuer.Alle)
                if (f != null && f.Brennt && (f.transform.position - p).sqrMagnitude < Feuerschutz * Feuerschutz) return true;
            return false;
        }

        /// <summary>Läuft mit Tempo faktor in Richtung r (am Boden, um Hindernisse, nicht ins Wasser); false, wenn es nicht weitergeht.</summary>
        bool Renne(Vector3 r, float faktor)
        {
            r.y = 0f; if (r.sqrMagnitude < 1e-6f) return false;
            var p = transform.position; var z = p + r.normalized * 3f;
            var richtung = Hindernisse.Lenke(p, z, Koerper, ref seite, true);
            if (richtung.sqrMagnitude < 1e-6f) richtung = r.normalized;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(richtung, Vector3.up), Drehen * 1.5f * Time.deltaTime);
            var n = Hindernisse.Schiebe(p + richtung * Tempo * faktor * Time.deltaTime, Koerper);
            if (Gelaende.Aktiv != null && Gelaende.HoeheBei(n) < Gelaende.Aktiv.Wasser + 0.05f) return false;
            if (BetrittLager(p, n)) return false;                            // Fackelring: Grenze des sicheren Lagers
            transform.position = AufHoehe(n);
            return true;
        }

        /// <summary>Beute und Raubtier: Reaktion auf Menschen. true = hat diesen Frame übernommen.</summary>
        bool Reagiere()
        {
            if (Art == Wesen.Gleichgueltig || Hoehe > 0f || Lebensraum != Raum.Land) return false;
            if (pause > 0f) pause -= Time.deltaTime;
            var p = transform.position;
            switch (alarm)
            {
                case Alarm.Keiner:
                    // Gruppe: flieht oder jagt ein anderes Tier der Gruppe, schließt sich dieses an
                    if (Gruppe != null)
                        foreach (var g in Gruppe)
                        {
                            if (g == null || g == this || g.Bedrohung == null) continue;
                            if (g.Flieht && Art == Wesen.Beute) { opfer = g.Bedrohung; alarm = Alarm.Flucht; alarmRest = 2.5f; seite = 0; clips?.Spiele(Rennen); unterwegs = false; return true; }
                            if (g.Jagt && Art == Wesen.Raubtier && pause <= 0f) { opfer = g.Bedrohung; alarm = Alarm.Jagd; alarmRest = Jagddauer; seite = 0; clips?.Spiele(Rennen); unterwegs = false; return true; }
                        }
                    if (Art == Wesen.Beute)
                    {
                        opfer = NaechsterMensch(Scheu);
                        if (opfer == null) { var hund = Hund.Nah(p, Scheu); if (hund != null) opfer = hund.transform; }   // Beute flieht auch vor dem Hund
                        if (opfer == null) return false;
                        alarm = Alarm.Flucht; alarmRest = 2.5f; seite = 0; clips?.Spiele(Rennen); unterwegs = false;
                        return true;
                    }
                    if (Hund.Nah(p, Hundschreck) != null && !name.StartsWith("Hoehlenbaer")) { Rueckzug(); return true; }   // vom Hund gestellt, auch ohne zu jagen
                    if (pause > 0f) return false;
                    if (Gestellt(p)) { Rueckzug(); return true; }   // Verteidiger am Lager: abziehen
                    opfer = NaechsterMensch(Jagdweite);
                    if (opfer == null || AmFeuer(opfer.position)) return false;
                    alarm = Alarm.Jagd; alarmRest = Jagddauer; seite = 0; clips?.Spiele(Rennen); unterwegs = false;
                    return true;
                case Alarm.Flucht:
                {   // weg vom Menschen, bis er weit genug entfernt ist
                    var naechster = NaechsterMensch(Scheu * 2.2f);
                    if (naechster != null) opfer = naechster;
                    var weg = p - (opfer != null ? opfer.position : p); weg.y = 0f;
                    bool fern = opfer == null || weg.sqrMagnitude > Scheu * Scheu * 4f;
                    if (!fern && weg.sqrMagnitude < 0.01f) weg = Mitte - p;
                    if (fern || !Renne(weg + (Mitte - p).normalized * 0.4f, 2.2f) || (alarmRest -= Time.deltaTime) < -6f) { alarm = Alarm.Keiner; Ruhen(); }
                    return true;
                }
                case Alarm.Jagd:
                {
                    if (opfer == null || AmFeuer(opfer.position) || (alarmRest -= Time.deltaTime) <= 0f) { Rueckzug(); return true; }
                    if (Hund.Nah(p, Hundschreck) != null && !name.StartsWith("Hoehlenbaer")) { Rueckzug(); return true; }   // vom Hund gestellt (nur der Bär lässt sich nicht beeindrucken)
                    if (Gestellt(p)) { Rueckzug(); return true; }
                    var d = opfer.position - p; d.y = 0f;
                    if (d.magnitude < 0.9f)
                    {   // erreicht: Angriff
                        alarm = Alarm.Angriff; alarmRest = 2.6f; gebissen = false;
                        transform.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
                        clips?.Spiele(clips != null && clips.Hat(Angriff) ? Angriff : Rennen);
                        return true;
                    }
                    if (!Renne(d, Jagdtempo)) Rueckzug();
                    return true;
                }
                case Alarm.Angriff:
                    if (Hund.Nah(p, Hundschreck) != null && !name.StartsWith("Hoehlenbaer")) { Rueckzug(); return true; }
                    if (Gestellt(p)) { Rueckzug(); return true; }
                    if (opfer != null) { var d = opfer.position - p; d.y = 0f; if (d.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d.normalized, Vector3.up), Drehen * Time.deltaTime); }
                    alarmRest -= Time.deltaTime;
                    if (!gebissen && alarmRest <= 1.6f && opfer != null)
                    {   // Biss nach einer Sekunde Anlauf: trifft, wenn das Opfer noch in Reichweite ist
                        gebissen = true;
                        var d = opfer.position - p; d.y = 0f;
                        if (d.magnitude < 1.3f) { var person = opfer.GetComponent<Person>(); if (person != null) person.Verletze(Schaden, Anzeigename); }
                    }
                    if (alarmRest <= 0f) Rueckzug();
                    return true;
                case Alarm.Rueckzug:
                {   // zurück ins eigene Revier
                    var d = Mitte - p; d.y = 0f;
                    if (d.magnitude < Radius * 0.6f || !Renne(d, 1.4f) || (alarmRest -= Time.deltaTime) <= 0f) { alarm = Alarm.Keiner; Ruhen(); }
                    return true;
                }
            }
            return false;
        }

        /// <summary>Von Verteidigern gestellt: mindestens zwei (Höhlenbär: drei) Menschen mit Strategie „Verteidigen“ näher als 3 m.</summary>
        bool Gestellt(Vector3 p) => Art == Wesen.Raubtier && Strategie.Verteidiger(p, 3f) >= (name.StartsWith("Hoehlenbaer") ? 3 : 2);

        void Rueckzug() { alarm = Alarm.Rueckzug; alarmRest = 10f; pause = Angriffspause; seite = 0; clips?.Spiele(Gehen); }

        void Update()
        {
            if (Reagiere()) return;
            if (!unterwegs)
            {
                warte -= Time.deltaTime;
                // Mitläufer: zieht das Leittier davon, nicht länger ruhen, sondern hinterher
                bool abgehaengt = Leittier != null && Hoehe <= 0f && (Leittier.position - transform.position).sqrMagnitude > Folgeabstand * Folgeabstand * 2.5f;
                if ((warte > 0f && !abgehaengt) || Radius <= 0f || Tempo <= 0f) return;
                NeuesZiel();
            }
            else if (Leittier != null && Hoehe <= 0f && (Leittier.position - ziel).sqrMagnitude > Folgeabstand * Folgeabstand * 4f)
                NeuesZiel();   // das Ziel liegt weit vom weitergezogenen Leittier: neu ausrichten
            var p = transform.position;
            var d = ziel - p; if (Hoehe <= 0f) d.y = 0f;
            float abstand = d.magnitude;
            if (abstand < 0.06f) { if (Hoehe > 0f) NeuesZiel(); else Ruhen(); return; }
            // Kommt nicht voran (eingekeilt)? Dann neues Ziel.
            if (abstand < bestAbstand - 0.02f) { bestAbstand = abstand; stockt = 0f; }
            else if ((stockt += Time.deltaTime) > 4f) { if (Hoehe > 0f) NeuesZiel(); else Ruhen(); return; }

            var richtung = Hoehe > 0f ? d.normalized : Hindernisse.Lenke(p, ziel, Koerper, ref seite, Lebensraum == Raum.Land);
            if (richtung.sqrMagnitude < 1e-6f) richtung = d.normalized;
            var soll = Quaternion.LookRotation(richtung, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, soll, Drehen * Time.deltaTime);
            // Erst drehen, dann losgehen (Tiere schwenken nicht seitwärts)
            float winkel = Quaternion.Angle(transform.rotation, soll);
            if (winkel < 40f)
            {
                float schritt = Mathf.Min(Tempo * Time.deltaTime, abstand);
                var n = p + richtung * schritt;
                if (Hoehe <= 0f)
                {
                    n = Hindernisse.Schiebe(n, Koerper);
                    // Landtier vor dem Wasser: nicht hinein, lieber umkehren und ein neues Ziel suchen
                    if (Lebensraum == Raum.Land && Gelaende.Aktiv != null && Gelaende.HoeheBei(n) < Gelaende.Aktiv.Wasser + 0.05f) { Ruhen(); return; }
                    if (BetrittLager(p, n)) { Ruhen(); return; }             // vor dem Fackelring umkehren
                    n = AufHoehe(n);
                }
                transform.position = n;
            }
        }
    }
}
