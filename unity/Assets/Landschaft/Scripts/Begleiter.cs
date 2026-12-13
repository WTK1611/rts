using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Kind, das nie allein ist. Bis 7 Jahre folgt es tagsüber seiner Mutter (einer Frau des Stammes) in kurzem
    /// Abstand; ältere Kinder dürfen tagsüber spielen oder sammeln (eigene Komponente bleibt an). Von Sonnenuntergang
    /// bis Sonnenaufgang gehen alle Kinder ins Zelt (ihr zugeteiltes, sonst das der Mutter, sonst das nächste) und
    /// schlafen dort; ohne Zelt schlafen sie neben der Mutter.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Begleiter : MonoBehaviour
    {
        [Tooltip("Die Frau, bei der das Kind bleibt (Mutter); leer: nächste erwachsene Frau")] public Sammler Mutter;
        [Tooltip("Zelt für die Nacht; leer: Zelt der Mutter oder das nächste")] public Transform Zelt;
        [Tooltip("Tagsüber der Mutter folgen (Kinder bis 7); sonst eigenes Verhalten am Tag")] public bool Folgt = true;
        public float Tempo = 0.5f, Drehen = 300f, Koerper = 0.12f;
        [Tooltip("Ab diesem Abstand geht das Kind hinterher")] public float Folgeabstand = 1.6f;
        [Tooltip("So nah bleibt es stehen")] public float Nahabstand = 0.8f;
        [Tooltip("Ist die Mutter so nah am Lagerfeuer (m), spielt das Kind im Lager statt ihr nachzulaufen")] public float Lagerweite = 9f;
        [Tooltip("Spielplatz: Ring um das Feuer (m), innen bleibt Abstand zur Glut")] public float SpielInnen = 2.6f, SpielAussen = 4.6f;
        /// <summary>Spielt gerade im Lager (Mutter in der Nähe des Feuers).</summary>
        public bool Spielt => spielt;
        bool spielt; bool spielZielGesetzt; Vector3 spielZiel; float spielPause;
        public string Stehen = "Stehen", Laufen = "Laufen", Springen = "Springen", Schlafen = "Schlafen";

        ClipSpieler clips; Person person; Person mutterPerson; int seite; float ruhe, huepfRest; Vector3 versatz;
        enum Lage { Tag, ZumZelt, ImZelt, BeiMutter }
        Lage lage = Lage.Tag; Vector3 eingang; MonoBehaviour[] eigene;
        System.Collections.Generic.List<Vector3> weg; int wegIndex; float bestAbstand = float.MaxValue, stockt; int neuversuche;
        System.Random rng;

        public string Text
        {
            get
            {
                if (lage == Lage.ImZelt) return "Schläft im Zelt";
                if (lage == Lage.ZumZelt) return "Geht ins Zelt";
                if (lage == Lage.BeiMutter) return mutterPerson != null ? "Schläft bei " + mutterPerson.Name : "Schläft";
                if (!Folgt) return null;                                     // eigenes Verhalten beschreibt sich selbst
                if (spielt) return "Spielt im Lager";
                return mutterPerson != null ? "Bei " + mutterPerson.Name : "Sucht eine Frau";
            }
        }

        /// <summary>Sonnenuntergang bis Sonnenaufgang: Tageslicht unter 0,5 (Abenddämmerung bis Morgendämmerung).</summary>
        static bool Nachtzeit => Tagesverlauf.Aktiv != null && Tagesverlauf.Aktiv.Tageslicht < 0.5f;

        void Start()
        {
            clips = GetComponent<ClipSpieler>(); person = GetComponent<Person>();
            rng = new System.Random(name.GetHashCode());
            versatz = new Vector3(0.6f - 1.2f * (float)rng.NextDouble(), 0f, -0.7f);
            eigene = new MonoBehaviour[] { GetComponent<Sammler>(), GetComponent<Streuner>() };
            if (Folgt) Eigene(false);                                        // kein eigenes Umherziehen oder Sammeln
            if (Mutter == null) SucheMutter();
            if (Mutter != null) mutterPerson = Mutter.GetComponent<Person>();
            if (Zelt == null) Zelt = Mutter != null && Mutter.Zelt != null ? Mutter.Zelt : NaechstesZelt();
        }

        void Eigene(bool an) { foreach (var e in eigene) if (e != null) e.enabled = an; }

        Transform NaechstesZelt()
        {
            Transform best = null; float bester = float.MaxValue;
            foreach (var sm in FindObjectsByType<Sammler>(FindObjectsSortMode.None))
                if (sm.Zelt != null) { float d = (sm.Zelt.position - transform.position).sqrMagnitude; if (d < bester) { bester = d; best = sm.Zelt; } }
            return best;
        }

        /// <summary>Nächste erwachsene Frau, bevorzugt eine mit demselben Zelt.</summary>
        void SucheMutter()
        {
            var meinSammler = GetComponent<Sammler>(); var meinZelt = Zelt != null ? Zelt : meinSammler != null ? meinSammler.Zelt : null;
            Sammler beste = null; float bester = float.MaxValue;
            foreach (var sm in FindObjectsByType<Sammler>(FindObjectsSortMode.None))
            {
                var p = sm.GetComponent<Person>(); if (p == null || p.Tot || p.Maennlich || p.Alter < 18 || sm == meinSammler) continue;
                float d = (sm.transform.position - transform.position).sqrMagnitude - (meinZelt != null && sm.Zelt == meinZelt ? 1000f : 0f);
                if (d < bester) { bester = d; beste = sm; }
            }
            Mutter = beste;
        }

        void Update()
        {
            if (Mutter == null) { SucheMutter(); if (Mutter != null) mutterPerson = Mutter.GetComponent<Person>(); }
            if (Nachtzeit) { Nacht(); return; }
            if (lage != Lage.Tag) Aufstehen();
            if (!Folgt || Mutter == null) return;
            Folgen();
        }

        void Nacht()
        {
            if (lage == Lage.ImZelt || lage == Lage.BeiMutter) return;
            if (lage == Lage.Tag)
            {
                Eigene(false);
                if (Zelt == null) Zelt = Mutter != null && Mutter.Zelt != null ? Mutter.Zelt : NaechstesZelt();
                if (Zelt == null || !Zelt.gameObject.activeInHierarchy) { BeiMutterSchlafen(); return; }   // Umzug: Zelt eingepackt
                eingang = Zelt.position + Zelt.forward * 1.4f; eingang.y = transform.position.y;
                eingang = Hindernisse.Schiebe(eingang, Koerper + 0.2f);
                lage = Lage.ZumZelt; seite = 0; clips?.Spiele(Laufen); SucheWeg(); neuversuche = 0;
            }
            if (lage == Lage.ZumZelt && FolgeWeg())
            {   // hinein, versetzt zu den anderen; im Zelt unerreichbar für Raubtiere
                int platz = Mathf.Abs(name.GetHashCode()) % 4;
                var p = Zelt.position + Zelt.right * ((platz % 2) * 0.5f - 0.25f) + Zelt.forward * ((platz / 2) * 0.5f - 0.45f);
                transform.position = Gelaende.AufBoden(p); transform.LookAt(Zelt.position + Zelt.forward * 3f);
                if (person != null) person.ImZelt = true;
                lage = Lage.ImZelt; clips?.Spiele(Schlafen);
            }
        }

        void BeiMutterSchlafen()
        {
            if (Mutter == null) { lage = Lage.BeiMutter; clips?.Spiele(Schlafen); return; }
            var p = Mutter.transform.position + Mutter.transform.right * 0.35f;
            transform.position = Gelaende.AufBoden(p); transform.rotation = Mutter.transform.rotation;
            if (person != null && mutterPerson != null) person.ImZelt = mutterPerson.ImZelt;
            lage = Lage.BeiMutter; clips?.Spiele(Schlafen);
        }

        void Aufstehen()
        {
            if (lage == Lage.ImZelt && Zelt != null) transform.position = Gelaende.AufBoden(Zelt.position + Zelt.forward * 1.4f);
            if (person != null) person.ImZelt = false;
            lage = Lage.Tag; clips?.Spiele(Stehen); ruhe = 1f;
            if (!Folgt) Eigene(true);                                        // tagsüber wieder spielen oder sammeln
        }

        /// <summary>Weg zum Zelteingang über die Wegsuche (Hindernisse, Wasser); ohne Weg direkt.</summary>
        void SucheWeg()
        {
            weg = Wegsuche.Finde(transform.position, eingang, Koerper) ?? new System.Collections.Generic.List<Vector3> { eingang };
            wegIndex = 0; bestAbstand = float.MaxValue; stockt = 0f; seite = 0;
        }

        /// <summary>Wegpunkten folgen; true am Eingang. Bei Stocken neuer Weg, nach drei Versuchen direkt zum Eingang gesetzt.</summary>
        bool FolgeWeg()
        {
            if (weg == null || weg.Count == 0) SucheWeg();
            bool letzter = wegIndex >= weg.Count - 1; var w = weg[Mathf.Min(wegIndex, weg.Count - 1)];
            var d = w - transform.position; d.y = 0f; float abstand = d.magnitude;
            if (abstand < bestAbstand - 0.02f) { bestAbstand = abstand; stockt = 0f; }
            else if ((stockt += Time.deltaTime) > 3f)
            {
                if (++neuversuche > 3) { transform.position = Gelaende.AufBoden(eingang); return true; }   // festgelaufen: direkt an den Eingang
                SucheWeg(); return false;
            }
            if (Geh(w, letzter ? 0.15f : 0.3f))
            {
                if (letzter) return true;
                wegIndex++; bestAbstand = float.MaxValue; stockt = 0f; seite = 0;
            }
            return false;
        }

        /// <summary>Schritt auf ziel zu; true, wenn näher als toleranz.</summary>
        bool Geh(Vector3 ziel, float toleranz)
        {
            var d = ziel - transform.position; d.y = 0f; float abstand = d.magnitude;
            if (abstand < toleranz) return true;
            var richtung = Hindernisse.Lenke(transform.position, ziel, Koerper, ref seite, true);
            if (richtung.sqrMagnitude < 1e-6f) richtung = d.normalized;
            var soll = Quaternion.LookRotation(richtung, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, soll, Drehen * Time.deltaTime);
            transform.position = Gelaende.AufBoden(Hindernisse.Schiebe(transform.position + richtung * Mathf.Min(Tempo * Time.deltaTime, abstand), Koerper));
            return false;
        }

        void Folgen()
        {
            var lager = Mutter.Lager;
            var mm = Mutter.transform.position;
            if (Vector2.Distance(new Vector2(mm.x, mm.z), new Vector2(lager.x, lager.z)) < Lagerweite) { Spielen(lager); return; }
            if (spielt) { spielt = false; spielZielGesetzt = false; }
            var ziel = Mutter.transform.TransformPoint(versatz); ziel.y = transform.position.y;
            var d = ziel - transform.position; d.y = 0f; float abstand = d.magnitude;
            var m = Mutter.transform.position; float zurMutter = Vector2.Distance(new Vector2(m.x, m.z), new Vector2(transform.position.x, transform.position.z));
            bool gehen = zurMutter > Folgeabstand || (ruhe < 0f && abstand > Nahabstand);
            if (gehen)
            {
                var richtung = Hindernisse.Lenke(transform.position, ziel, Koerper, ref seite, true);
                if (richtung.sqrMagnitude < 1e-6f) richtung = d.normalized;
                var soll = Quaternion.LookRotation(richtung, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, soll, Drehen * Time.deltaTime);
                float tempo = zurMutter > Folgeabstand * 2f ? Tempo * 1.6f : Tempo;                      // nicht zurückbleiben
                transform.position = Gelaende.AufBoden(Hindernisse.Schiebe(transform.position + richtung * Mathf.Min(tempo * Time.deltaTime, abstand), Koerper));
                clips?.Spiele(Laufen); ruhe = 0.3f + (float)rng.NextDouble() * 0.6f; huepfRest = 0f;
            }
            else
            {   // nah bei ihr: stehen, zu ihr schauen, ab und zu hüpfen
                ruhe -= Time.deltaTime;
                var zu = m - transform.position; zu.y = 0f;
                if (zu.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(zu, Vector3.up), Drehen * 0.5f * Time.deltaTime);
                if (huepfRest > 0f) { huepfRest -= Time.deltaTime; if (huepfRest <= 0f) clips?.Spiele(Stehen); }
                else if (rng.NextDouble() < 0.15 * Time.deltaTime) { huepfRest = 1.2f; clips?.Spiele(Springen); }
                else if (ruhe < -3f) ruhe = 0f;
            }
        }

        /// <summary>Mutter im Lager: das Kind läuft zu zufälligen Plätzen im Ring um das Feuer (nie in die Glut),
        /// bleibt dort ein paar Sekunden, hüpft herum und sucht sich dann den nächsten Platz.</summary>
        void Spielen(Vector3 lager)
        {
            if (!spielt) { spielt = true; spielZielGesetzt = false; spielPause = 0f; }
            if (!spielZielGesetzt)
            {
                double a = rng.NextDouble() * Mathf.PI * 2.0; float r = SpielInnen + (float)rng.NextDouble() * (SpielAussen - SpielInnen);
                spielZiel = Hindernisse.Schiebe(lager + new Vector3(Mathf.Cos((float)a) * r, 0f, Mathf.Sin((float)a) * r), Koerper + 0.3f);
                spielZiel.y = transform.position.y; spielZielGesetzt = true; clips?.Spiele(Laufen); huepfRest = 0f;
            }
            if (spielPause <= 0f)
            {
                if (Geh(spielZiel, 0.25f)) { spielPause = 2f + 4f * (float)rng.NextDouble(); clips?.Spiele((float)rng.NextDouble() < 0.5f ? Springen : Stehen); }
                return;
            }
            spielPause -= Time.deltaTime;
            if (spielPause <= 0f) spielZielGesetzt = false;
        }
    }
}
