using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Mensch, der am Lager Gegenstände herstellt: sucht unter den Rezepten das, dessen Ergebnis am knappsten ist
    /// (Bestand gegen Sollmenge) und dessen Zutaten vorhanden sind, nimmt die Zutaten aus dem Vorrat, arbeitet die
    /// Dauer lang (Clip Knien) und legt das Ergebnis hinein. Fehlen Zutaten, wartet er stehend; nachts schläft er.
    /// </summary>
    public sealed class Handwerker : MonoBehaviour
    {
        public string Arbeiten = "Knien", Warten = "Stehen", Schlafen = "Schlafen";
        [Tooltip("Pause zwischen zwei Stücken")] public float Pause = 2f;
        public int Seed;

        /// <summary>Name des Rezepts, an dem gerade gearbeitet wird (leer = wartet).</summary>
        public string Aktuell { get; private set; } = "";
        /// <summary>Schläft nachts (ohne laufendes Stück).</summary>
        public bool Schlaeft => schlaeft;
        /// <summary>Beim Fest: nimmt kein neues Stück und singt an seinem Platz mit.</summary>
        public bool Feiert { get; private set; }

        /// <summary>Sein Platz im Lager; beim Umzug geht er dem Zug nach (<see cref="Lagerumzug"/> verlegt den Platz).</summary>
        public Vector3 Werkplatz { get; set; }
        /// <summary>Unterwegs zum Werkplatz (Umzug).</summary>
        public bool Geht { get; private set; }
        ClipSpieler clips; Rezept rezept; float rest; bool schlaeft; System.Random rng; Quaternion arbeitsBlick;

        void Start()
        {
            clips = GetComponent<ClipSpieler>();
            rng = new System.Random(Seed * 131 + 7);
            transform.position = Gelaende.AufBoden(transform.position);
            rest = Pause * (float)rng.NextDouble();
            Werkplatz = transform.position; arbeitsBlick = transform.rotation;
        }

        void Update()
        {
            var s = Stamm.Aktiv; if (s == null) return;
            if (Wirtschaft.Nacht)
            {
                if (rezept == null && !schlaeft) { schlaeft = true; clips?.Spiele(Schlafen); Aktuell = ""; }
                if (rezept == null) return;
            }
            else if (schlaeft) { schlaeft = false; clips?.Spiele(Warten); rest = Pause; }
            if (Lagerumzug.Stand != Lagerumzug.Phase.Steht || Geht)
            {   // Umzug: zum (verlegten) Werkplatz gehen; ohne Werkplatz wird nichts hergestellt
                var d = Werkplatz - transform.position; d.y = 0f;
                if (d.magnitude > 0.3f)
                {
                    if (!Geht) { Geht = true; clips?.Spiele("Laufen"); Aktuell = ""; }
                    var p = transform.position + Vector3.ClampMagnitude(d, 0.9f * Time.deltaTime);
                    transform.position = Gelaende.AufBoden(Hindernisse.Schiebe(p, 0.25f)); transform.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
                    return;
                }
                if (Geht) { Geht = false; transform.rotation = Quaternion.Euler(0f, (Lagerumzug.Aktiv != null ? Lagerumzug.Aktiv.Drehung : 0f), 0f) * arbeitsBlick; clips?.Spiele(Warten); rest = Pause; }
                if (Lagerumzug.Stand != Lagerumzug.Phase.Steht) return;
            }
            Feiert = Strategie.Laufend == Strategie.Art.Feiern && !Wirtschaft.Nacht;
            if (Feiert && rezept == null) { Aktuell = ""; return; }   // Fest: das laufende Stück wird fertig, dann singt er an seinem Platz mit

            rest -= Time.deltaTime;
            if (rest > 0f) return;
            if (rezept != null)
            {   // fertig: Ergebnis einlegen
                s.Fuege(rezept.Ergebnis, rezept.Menge);
                rezept = null; Aktuell = ""; rest = Pause; clips?.Spiele(Warten);
                return;
            }
            // nächstes Stück: knappstes machbares Rezept
            Rezept bestes = null; float bestNot = 0f;
            foreach (var r in Rezepte.Alle)
            {
                if (!r.Machbar(s)) continue;
                float not = 1f - Mathf.Clamp01(s.Wert(r.Ergebnis) / (float)Mathf.Max(1, r.Soll));   // 1 = nichts da, 0 = Soll erreicht
                if (not <= 0f) continue;
                if (bestes == null || not > bestNot) { bestes = r; bestNot = not; }
            }
            if (bestes == null) { rest = 3f; return; }
            foreach (var z in bestes.Zutaten) s.Nimm(z.schluessel, z.menge);
            rezept = bestes; Aktuell = bestes.Name; rest = bestes.Dauer * (0.85f + 0.3f * (float)rng.NextDouble());
            clips?.Spiele(Arbeiten);
        }
    }
}
