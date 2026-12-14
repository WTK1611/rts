using System.Collections.Generic;
using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Lager abbauen, wandern, Lager aufbauen (Strategie „Umzug“, Taste U; Wiki: Strategien, Lager).
    /// <list type="bullet">
    /// <item>Abbau: wer 12 Jahre oder älter ist, holt sich ein Lagerteil (Fackeln, Speicher, Zelte, Totem, zuletzt das Feuer),
    /// geht hin und packt es in <see cref="Arbeitszeit"/> Sekunden ein; das Teil schrumpft und verschwindet. Zelte brauchen länger
    /// (<see cref="Zeltbau.Bauzeit"/>) und bauen sich dabei sichtbar in Stufen ab: Hülle von oben nach unten, zuletzt das Gerüst.
    /// Vorräte bleiben im Stamm.</item>
    /// <item>Unterwegs: alle tragen Bündel und halten sich um den Zugpunkt (den unsichtbaren Feuerplatz). Ein Rechtsklick auf den Boden
    /// verlegt den Zugpunkt, der ganze Stamm geht mit. Nachts gibt es weder Zelte noch Feuerschutz.</item>
    /// <item>Aufbau: das Lager wird um den Zugpunkt neu gestellt, in der ersten von acht Drehungen (je 45°), in der kein Teil
    /// in Baum, Fels oder Wasser steht; die Bauleute stellen Teil für Teil auf, das Feuer zuerst.</item>
    /// </list>
    /// Alle lagerbezogenen Punkte (Ablage, Nachtplatz der Sammler, Platz des Handwerkers) wandern mit, gedreht wie das Lager.
    /// </summary>
    public sealed class Lagerumzug : MonoBehaviour
    {
        public enum Phase { Steht, Abbau, Unterwegs, Aufbau }

        public sealed class Teil
        {
            public Transform T; public Vector3 Versatz; public Quaternion Drehung; public float Radius; public bool Weg, Feuer;
            public Sammler Bauer; public Vector3 Masstab;
            public string Name => T != null ? T.name : "?";
        }

        public static Lagerumzug Aktiv;
        /// <summary>Wo der Umzug steht; ohne Komponente: das Lager steht.</summary>
        public static Phase Stand => Aktiv != null ? Aktiv.phase : Phase.Steht;
        /// <summary>Das Lager ist ganz oder teilweise eingepackt: keine Zelte, kein Feuerschutz.</summary>
        public static bool Gepackt => Aktiv != null && Aktiv.phase != Phase.Steht && Aktiv.FeuerWeg;

        [Tooltip("Sekunden, die ein Mensch an einem Teil arbeitet (Abbau wie Aufbau)")] public float Arbeitszeit = 3.5f;
        [Tooltip("Halbmesser um das Feuer, in dem Lagerteile gesucht werden (m)")] public float Halbmesser = 7.5f;
        [Tooltip("Namensanfänge der Lagerteile (oberste Ebene der Welt)")]
        public string[] Teilnamen = { "Lagerfeuer", "Flamme", "Zelt", "Fackel", "Holzstapel", "Trockengestell", "Vorratsgrube", "Totem", "Kraeutergestell", "Wasserschlaeuche", "Knochenhaufen", "Werkplatz", "Beerenkorb", "Pilzkorb", "Fellbuendel" };

        public readonly List<Teil> Teile = new List<Teil>();
        /// <summary>Drehung des Lagers gegenüber dem ersten Aufbau (Vielfache von 45°).</summary>
        public float Drehung { get; private set; }
        /// <summary>Letzte Meldung (für die Strategiezeile und Tests).</summary>
        public string Meldung { get; private set; } = "";

        Phase phase = Phase.Steht; Transform anker; Feuer feuer;
        readonly Dictionary<Sammler, (Vector3 lager, Vector3 nacht)> punkte = new Dictionary<Sammler, (Vector3, Vector3)>();
        readonly Dictionary<Handwerker, Vector3> werkplaetze = new Dictionary<Handwerker, Vector3>();
        readonly List<Behaviour> ankerTeile = new List<Behaviour>(); readonly List<Renderer> ankerRenderer = new List<Renderer>();
        readonly List<(Teil t, float zeit, bool rein)> wandel = new List<(Teil, float, bool)>();
        readonly List<GameObject> buendel = new List<GameObject>();

        public Vector3 Mitte => anker != null ? anker.position : Vector3.zero;
        public int Verpackt { get { int n = 0; foreach (var t in Teile) if (t.Weg) n++; return n; } }
        bool FeuerWeg { get { foreach (var t in Teile) if (t.Feuer && t.Weg) return true; return false; } }

        /// <summary>Wie viele Bündel unterwegs getragen werden (für Tests).</summary>
        public int Buendelzahl { get { int n = 0; foreach (var b in buendel) if (b != null) n++; return n; } }

        void OnEnable() { Aktiv = this; }
        void OnDisable() { if (Aktiv == this) Aktiv = null; }

        void Start() { Erfasse(); }

        /// <summary>Lagerteile, Sammlerpunkte und Werkplätze relativ zum Feuer merken (beim Start, solange das Lager steht).</summary>
        public void Erfasse()
        {
            Teile.Clear(); punkte.Clear(); werkplaetze.Clear();
            var w = Wirtschaft.Aktiv != null ? Wirtschaft.Aktiv : FindFirstObjectByType<Wirtschaft>();
            if (w == null || w.Lagerfeuer == null) return;
            feuer = w.Lagerfeuer; anker = feuer.transform;
            var welt = anker.parent; if (welt == null) return;
            var m = anker.position;
            foreach (Transform t in welt)
            {
                if (t == anker || t.GetComponent<Person>() != null) continue;
                var d = t.position - m; d.y = 0f; if (d.magnitude > Halbmesser) continue;
                bool passt = false; foreach (var n in Teilnamen) if (t.name.StartsWith(n)) { passt = true; break; }
                if (!passt) continue;
                Teile.Add(new Teil { T = t, Versatz = d, Drehung = t.rotation, Radius = Hindernisradius(t.position), Masstab = t.localScale,
                                     Feuer = t.name.StartsWith("Lagerfeuer") || t.name.StartsWith("Flamme") });
            }
            Teile.Add(new Teil { T = anker, Versatz = Vector3.zero, Drehung = anker.rotation, Radius = 0f, Masstab = anker.localScale, Feuer = true });
            foreach (var s in FindObjectsByType<Sammler>(FindObjectsSortMode.None)) punkte[s] = (s.Lager - m, s.Nachtplatz - m);
            foreach (var h in FindObjectsByType<Handwerker>(FindObjectsSortMode.None)) werkplaetze[h] = h.transform.position - m;
        }

        static float Hindernisradius(Vector3 p)
        {
            var h = Hindernisse.Aktiv; if (h == null) return 0f;
            float best = 0f, bestD = 0.25f;
            foreach (var k in h.Kreise) { float dx = k.x - p.x, dz = k.z - p.z, q = dx * dx + dz * dz; if (q < bestD) { bestD = q; best = k.r; } }
            return best;
        }

        // ---------------------------------------------------------------- Knopf
        /// <summary>Der eine Knopf: steht das Lager (oder wird es abgebaut), heißt er „Lager abbauen“, sonst „Lager aufbauen“.</summary>
        public static bool Aufbauen => Stand == Phase.Unterwegs || Stand == Phase.Aufbau;

        /// <summary>Knopf U gedrückt: Abbau beginnen bzw. fortsetzen, unterwegs den Aufbau am Zugpunkt beginnen.</summary>
        public void Druecke()
        {
            switch (phase)
            {
                case Phase.Steht: phase = Phase.Abbau; Meldung = "Das Lager wird abgebaut"; Meldungen.Melde("Der Stamm baut das Lager ab"); break;
                case Phase.Unterwegs: if (!BeginneAufbau()) { Meldungen.Melde(Meldung); Strategie.Setze(Strategie.Laufend); return; } break;
            }
            Strategie.Setze(Strategie.Art.Umzug);
        }

        // ---------------------------------------------------------------- Bauleute
        /// <summary>Nächstes freies Teil für diesen Menschen (nächstes zuerst), oder null. Beim Abbau kommt das Feuer zuletzt,
        /// beim Aufbau zuerst.</summary>
        public Teil Nimm(Sammler s)
        {
            if (phase != Phase.Abbau && phase != Phase.Aufbau) return null;
            bool ab = phase == Phase.Abbau;
            foreach (var t in Teile) if (t.Bauer == s && !Erledigt(t)) return t;   // eigenes Teil zuerst fertig machen
            bool feuerOffen = false; foreach (var t in Teile) if (t.Feuer && !Erledigt(t)) feuerOffen = true;
            Teil best = null; float bestD = float.MaxValue;
            foreach (var t in Teile)
            {
                if (Erledigt(t) || t == null || t.T == null) continue;
                if (t.Bauer != null && t.Bauer != s && t.Bauer.BauTeil == t && t.Bauer.isActiveAndEnabled) continue;   // schon vergeben
                if (t.T == anker) continue;                                          // der Anker selbst ist kein Arbeitsplatz
                if (ab && t.Feuer && AndereOffen()) continue;                        // Abbau: Feuer zuletzt
                if (!ab && !t.Feuer && feuerOffen && !FeuerVergeben()) continue;     // Aufbau: Feuer zuerst
                float d = (t.T.position - s.transform.position).sqrMagnitude;
                if (d < bestD) { bestD = d; best = t; }
            }
            if (best != null) best.Bauer = s;
            return best;
        }

        bool Erledigt(Teil t) => phase == Phase.Abbau ? t.Weg : !t.Weg;
        /// <summary>An diesem Teil gibt es gerade etwas zu tun (Ab- oder Aufbau läuft, Teil noch nicht fertig).</summary>
        public bool Offen(Teil t) => t != null && t.T != null && (phase == Phase.Abbau || phase == Phase.Aufbau) && !Erledigt(t);
        bool AndereOffen() { foreach (var t in Teile) if (!t.Feuer && !t.Weg) return true; return false; }
        bool FeuerVergeben() { foreach (var t in Teile) if (t.Feuer && t.T != anker && t.Bauer != null && t.Bauer.BauTeil == t) return true; return false; }

        /// <summary>Arbeitsplatz am Teil: vor ihm auf der Feuerseite, aus Hindernissen geschoben.</summary>
        public Vector3 Arbeitsplatz(Teil t, float koerper)
        {
            var p = t.T.position; var zu = Mitte - p; zu.y = 0f;
            var ziel = p + (zu.sqrMagnitude > 1e-3f ? zu.normalized : Vector3.forward) * (t.Radius + 0.45f);
            return Hindernisse.Schiebe(ziel, koerper + 0.15f);
        }

        /// <summary>Ein Mensch ist mit seinem Teil fertig: abbauen (schrumpfen, verschwinden) bzw. aufbauen (wachsen).</summary>
        public void Fertig(Teil t, Sammler s)
        {
            if (!Offen(t)) return;   // schon erledigt, oder der Abbau ist inzwischen fertig (zwei arbeiteten am Feuer)
            if (t.Bauer == s) t.Bauer = null;
            if (phase == Phase.Abbau) Packe(t, false); else Stelle(t, false);
            if (t.Feuer) foreach (var f in Teile) if (f.Feuer && !Erledigt(f)) { if (phase == Phase.Abbau) Packe(f, false); else Stelle(f, false); }   // Feuer, Flamme und Glut zusammen
            Pruefe();
        }

        void Pruefe()
        {
            bool alle = true; foreach (var t in Teile) if (!Erledigt(t)) { alle = false; break; }
            if (!alle) return;
            if (phase == Phase.Abbau)
            {
                phase = Phase.Unterwegs; Meldung = "Unterwegs: Rechtsklick auf den Boden führt den Stamm, U baut das Lager auf";
                Meldungen.Melde("Das Lager ist abgebaut. Rechtsklick auf den Boden führt den Stamm, „Lager aufbauen“ (U) stellt es neu auf");
                Buendel(true); Strategie.Setze(Strategie.Art.Umzug);
            }
            else
            {
                phase = Phase.Steht; Meldung = "Das Lager steht";
                Meldungen.Melde("Das Lager steht wieder"); Buendel(false); Strategie.Setze(Strategie.Art.Selbst);
            }
        }

        // ---------------------------------------------------------------- Teile packen und stellen
        /// <summary>Arbeitszeit an einem Teil: Zelte haben ihre eigene (<see cref="Zeltbau.Bauzeit"/>), alles andere <see cref="Arbeitszeit"/>.</summary>
        public float Dauer(Teil t) { var zb = Bau(t); return zb != null ? zb.Bauzeit : Arbeitszeit; }

        static Zeltbau Bau(Teil t) => t != null && t.T != null ? t.T.GetComponent<Zeltbau>() : null;

        /// <summary>Ein Mensch arbeitet am Teil (anteil 0–1 seiner Arbeitszeit): Zelte zeigen dabei ihre Baustufen,
        /// beim Abbau von fertig zum Gerüst, beim Aufbau vom Gerüst zum fertigen Zelt. Andere Teile ändern sich erst am Ende.</summary>
        public void Arbeite(Teil t, float anteil)
        {
            var zb = Bau(t); if (zb == null || !Offen(t)) return;
            if (phase == Phase.Abbau) zb.Fortschritt = Mathf.Min(zb.Fortschritt, 1f - anteil);
            else if (phase == Phase.Aufbau)
            {
                if (!t.T.gameObject.activeSelf) { zb.Fortschritt = 0f; t.T.localScale = t.Masstab; t.T.gameObject.SetActive(true); }
                zb.Fortschritt = Mathf.Max(zb.Fortschritt, Mathf.Min(anteil, 0.99f));
            }
        }

        /// <summary>Teil einpacken: Hindernis weg, schrumpfen, dann ausblenden. Den Anker (Feuer mit Licht und Partikeln) nur unsichtbar machen.
        /// Zelte bauen sich stufenweise ab (<see cref="Arbeite"/>) und verschwinden am Ende ohne Schrumpfen.</summary>
        public void Packe(Teil t, bool sofort)
        {
            var zb = Bau(t);
            if (t.Weg) { if (zb != null) { zb.Fortschritt = 0f; t.T.gameObject.SetActive(false); } return; }   // halb aufgebautes Zelt wieder weg
            t.Weg = true;
            if (t.Radius > 0f) Hindernisse.Entferne(t.T.position, 0.3f);
            if (t.T.name.StartsWith("Zelt")) foreach (var s in Sammler.Alle) if (s != null && s.Zelt == t.T) s.VerlasseZelt();
            if (t.T == anker)
            {
                ankerTeile.Clear(); ankerRenderer.Clear();
                foreach (var l in anker.GetComponentsInChildren<Light>()) if (l.enabled) { l.enabled = false; ankerTeile.Add(l); }
                foreach (var r in anker.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; ankerRenderer.Add(r); }
                foreach (var ps in anker.GetComponentsInChildren<ParticleSystem>()) ps.Clear();
                feuer.Loesche();
                return;
            }
            if (sofort || zb != null) { if (zb != null) zb.Fortschritt = 0f; t.T.gameObject.SetActive(false); return; }
            wandel.Add((t, 0f, false));
        }

        /// <summary>Teil aufstellen: einblenden, wachsen, Hindernis eintragen.</summary>
        public void Stelle(Teil t, bool sofort)
        {
            var zb = Bau(t);
            if (!t.Weg) { if (zb != null) zb.Fortschritt = 1f; return; }   // halb abgebautes Zelt steht wieder ganz
            t.Weg = false;
            if (t.Radius > 0f && Hindernisse.Aktiv != null) Hindernisse.Aktiv.Fuege(t.T.position, t.Radius);
            if (t.T == anker)
            {
                foreach (var l in ankerTeile) if (l != null) l.enabled = true;
                foreach (var r in ankerRenderer) if (r != null) r.enabled = true;
                feuer.Brennstoff = 1f; return;
            }
            t.T.gameObject.SetActive(true);
            if (zb != null) zb.Fortschritt = 1f;
            if (sofort || zb != null) { t.T.localScale = t.Masstab; return; }
            t.T.localScale = t.Masstab * 0.05f; wandel.Add((t, 0f, true));
        }

        void Update()
        {
            for (int i = wandel.Count - 1; i >= 0; i--)
            {
                var (t, zeit, rein) = wandel[i]; zeit += Time.deltaTime; float f = Mathf.Clamp01(zeit / 0.7f);
                if (t.T == null) { wandel.RemoveAt(i); continue; }
                float k = rein ? Mathf.SmoothStep(0.05f, 1f, f) : Mathf.SmoothStep(1f, 0.05f, f);
                t.T.localScale = t.Masstab * k;
                if (f >= 1f) { wandel.RemoveAt(i); if (!rein) { t.T.gameObject.SetActive(false); t.T.localScale = t.Masstab; } continue; }
                wandel[i] = (t, zeit, rein);
            }
        }

        // ---------------------------------------------------------------- Wandern
        /// <summary>Unterwegs: den Zugpunkt verlegen; alle gehen mit. false, wenn der Punkt im Wasser liegt.</summary>
        public bool Ziehe(Vector3 p)
        {
            if (phase != Phase.Unterwegs) return false;
            if (ImWasser(p)) { Meldung = "Dort ist Wasser"; Meldungen.Melde("Dorthin kann der Stamm nicht ziehen: Wasser"); return false; }
            Verlege(Gelaende.AufBoden(p), Drehung);
            Meldung = "Der Stamm zieht weiter"; Meldungen.Melde("Der Stamm zieht los");
            Strategie.Setze(Strategie.Art.Umzug);
            return true;
        }

        static bool ImWasser(Vector3 p) { var g = Gelaende.Aktiv; return g != null && Gelaende.HoeheBei(p) < g.Wasser + 0.15f; }

        /// <summary>Feuerplatz (Anker), alle Teile und alle lagerbezogenen Punkte an neue Mitte und Drehung setzen.</summary>
        void Verlege(Vector3 mitte, float drehung)
        {
            Drehung = drehung; var q = Quaternion.Euler(0f, drehung, 0f);
            foreach (var t in Teile)
            {
                if (t.T == null) continue;
                t.T.position = Gelaende.AufBoden(mitte + q * t.Versatz);
                t.T.rotation = q * t.Drehung;
            }
            foreach (var kv in punkte) if (kv.Key != null) { kv.Key.Lager = Gelaende.AufBoden(mitte + q * kv.Value.lager); kv.Key.Nachtplatz = Gelaende.AufBoden(mitte + q * kv.Value.nacht); }
            foreach (var kv in werkplaetze) if (kv.Key != null) kv.Key.Werkplatz = Gelaende.AufBoden(mitte + q * kv.Value);
            if (Stamm.Aktiv != null) Stamm.Aktiv.RechneZentrum();
        }

        /// <summary>Aufbau am Zugpunkt: die erste Drehung, in der kein Teil in Baum, Fels oder Wasser steht. false mit Meldung, wenn keine passt.</summary>
        public bool BeginneAufbau()
        {
            if (!Suche(Mitte, out var m, out float dreh)) { Meldung = "Hier ist kein Platz für das Lager: Bäume, Felsen oder Wasser im Weg"; return false; }
            Verlege(m, dreh); phase = Phase.Aufbau; Meldung = "Das Lager wird aufgebaut";
            Meldungen.Melde("Der Stamm baut das Lager auf"); return true;
        }

        /// <summary>Nächster Platz um den Zugpunkt (bis 6 m daneben, in Ringen), an dem das Lager in einer der acht Drehungen passt.</summary>
        public bool Suche(Vector3 um, out Vector3 m, out float drehung)
        {
            m = um; if (Passt(um, out drehung)) return true;
            for (float r = 1.5f; r <= 6.01f; r += 1.5f)
                for (int k = 0; k < 12; k++)
                {
                    var p = Gelaende.AufBoden(um + Quaternion.Euler(0f, k * 30f, 0f) * Vector3.forward * r);
                    if (Passt(p, out drehung)) { m = p; return true; }
                }
            return false;
        }

        /// <summary>Passt das Lager um m? Probiert acht Drehungen (ab der jetzigen, je 45°); kein Teil darf im Wasser
        /// oder in einem Hindernis stehen (die eigenen, eingepackten Teile zählen nicht).</summary>
        public bool Passt(Vector3 m, out float drehung)
        {
            drehung = Drehung;
            if (ImWasser(m)) return false;
            for (int k = 0; k < 8; k++)
            {
                float dreh = Drehung + k * 45f; var q = Quaternion.Euler(0f, dreh, 0f); bool frei = true;
                foreach (var t in Teile)
                {
                    var p = m + q * t.Versatz;
                    if (ImWasser(p) || (t.Radius > 0f && Hindernisse.Drin(p, t.Radius * 0.8f))) { frei = false; break; }
                }
                if (frei) { drehung = dreh % 360f; return true; }
            }
            return false;
        }

        /// <summary>Nur für Tests: das Lager steht wieder ungedreht um m, alle Teile sofort aufgestellt, alle Bündel weg.</summary>
        public void StelleZurueck(Vector3 m)
        {
            foreach (var t in Teile) if (!t.Weg) Packe(t, true);
            wandel.Clear(); Verlege(m, 0f);
            foreach (var t in Teile) { t.Bauer = null; Stelle(t, true); }
            phase = Phase.Steht; Meldung = ""; Buendel(false);
        }

        /// <summary>Unterwegs tragen Jugendliche und Erwachsene ein Fellbündel auf dem Rücken (Kopie des Fellbündels vom Lager).</summary>
        void Buendel(bool an)
        {
            foreach (var b in buendel) if (b != null) Destroy(b);
            buendel.Clear(); if (!an) return;
            Teil vorlage = Teile.Find(t => t.T != null && t.T.name.StartsWith("Fellbuendel")); if (vorlage == null) return;
            foreach (var s in Sammler.Alle)
            {
                if (s == null || !s.isActiveAndEnabled) continue; var p = s.GetComponent<Person>(); if (p == null || p.Alter < 12) continue;
                Transform brust = null; foreach (var t in s.GetComponentsInChildren<Transform>()) if (t.name == "Chest") { brust = t; break; }
                if (brust == null) continue;
                var b = Instantiate(vorlage.T.gameObject, brust, false); b.name = "Buendel"; b.SetActive(true);
                var ls = brust.lossyScale; b.transform.localScale = new Vector3(0.9f / Mathf.Max(1e-3f, ls.x), 0.9f / Mathf.Max(1e-3f, ls.y), 0.9f / Mathf.Max(1e-3f, ls.z));
                b.transform.position = brust.position - s.transform.forward * 0.17f + Vector3.up * 0.02f; b.transform.rotation = s.transform.rotation * Quaternion.Euler(0f, 90f, 0f);
                foreach (var c in b.GetComponentsInChildren<Collider>()) Destroy(c);
                buendel.Add(b);
            }
        }

        /// <summary>Nur für Tests: alles sofort abbauen bzw. am Zugpunkt sofort aufbauen.</summary>
        public void SofortAbbauen() { phase = Phase.Abbau; foreach (var t in Teile) Packe(t, true); wandel.Clear(); Pruefe(); }
        public bool SofortAufbauen() { if (phase == Phase.Unterwegs && !BeginneAufbau()) return false; foreach (var t in Teile) Stelle(t, true); wandel.Clear(); Pruefe(); return true; }

        public string Fortschrittstext(out int fertig, out int alle)
        {
            alle = Teile.Count; fertig = 0;
            foreach (var t in Teile) if (Erledigt(t)) fertig++;
            return phase == Phase.Abbau ? "Teile verpackt" : "Teile aufgestellt";
        }
    }
}
