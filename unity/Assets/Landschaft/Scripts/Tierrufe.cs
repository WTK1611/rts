using System.Collections.Generic;
using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Rufe wilder Tiere, tags und nachts (ElevenLabs, Audio/Tiere/Ruf_*.ogg): Wolf heult, Rudel, Höhlenbär brüllt, Mammut
    /// trompetet, Hirsch röhrt, Rentier, Pferd, Wildschwein, Hund, Adler, Gänse, Enten, Biber, Otter. Jeder Ruf kommt aus
    /// einem lebenden Tier seiner Art (3D: links, rechts, nah, fern); wie oft er kommt, hängt von Tageszeit und Jahreszeit
    /// ab (<see cref="Gewicht"/>). Rufe mit <c>Fern</c> klingen auch ohne Tier in der Nähe leise von weit her (2D).
    /// Greift ein Raubtier an, brüllt bzw. knurrt es sofort, und der Hund bellt.
    /// Lautstärke: <see cref="Lautstaerke"/> × <see cref="Geraeusche.Gesamt"/> (Einstellungen).
    /// </summary>
    public sealed class Tierrufe : MonoBehaviour
    {
        public static Tierrufe Aktiv;

        /// <summary>Ein Ruf: Arten (Namensanfang der Tiere), Gewicht am Tag und in der Nacht, Faktor je Jahreszeit
        /// (Frühling, Sommer, Herbst, Winter), mittlerer Abstand in Sekunden bei Gewicht 1, Fern: auch ohne Tier hörbar.</summary>
        public readonly struct Ruf
        {
            public readonly string Name; public readonly string[] Arten; public readonly float Tag, Nacht; public readonly float[] Jahreszeit;
            public readonly float Abstand; public readonly bool Fern;
            public Ruf(string name, string[] arten, float tag, float nacht, float[] jz, float abstand, bool fern)
            { Name = name; Arten = arten; Tag = tag; Nacht = nacht; Jahreszeit = jz; Abstand = abstand; Fern = fern; }
        }

        static readonly float[] Gleich = { 1f, 1f, 1f, 1f };
        public static readonly Ruf[] Tabelle =
        {
            new Ruf("Wolf_heult",  new[] { "Wolf" },                    0.15f, 1f,   new[] { 1f, 1f, 1f, 1.3f },   70f, true),
            new Ruf("Wolfsrudel",  new[] { "Wolf" },                    0.05f, 0.6f, new[] { 0.8f, 0.6f, 1f, 1.5f }, 150f, true),
            new Ruf("Baer",        new[] { "Hoehlenbaer", "Baer" },     0.6f, 0.5f,  new[] { 1f, 1f, 1f, 0.1f },  120f, true),   // Winterruhe
            new Ruf("Mammut",      new[] { "Mammut" },                  1f, 0.4f,    Gleich,                      110f, true),
            new Ruf("Hirsch",      new[] { "Hirsch", "Riesenhirsch" },  0.5f, 1f,    new[] { 0.2f, 0.3f, 1.5f, 0.2f }, 100f, true),   // Brunft im Herbst
            new Ruf("Rentier",     new[] { "Rentier" },                 1f, 0.3f,    Gleich,                       90f, false),
            new Ruf("Pferd",       new[] { "Wildpferd" },               1f, 0.3f,    Gleich,                       90f, false),
            new Ruf("Wildschwein", new[] { "Wildschwein" },             0.5f, 1f,    Gleich,                       80f, false),
            new Ruf("Hund",        new[] { "Hund" },                    0.6f, 0.4f,  Gleich,                      120f, false),
            new Ruf("Adler",       new[] { "Steinadler" },              1f, 0f,      new[] { 1f, 1f, 1f, 0.6f },   90f, true),
            new Ruf("Gaense",      new[] { "Gans" },                    1f, 0.3f,    new[] { 1.5f, 0.3f, 1.5f, 0f }, 120f, true),   // Zug im Frühling und Herbst
            new Ruf("Enten",       new[] { "Ente" },                    1f, 0.3f,    new[] { 1f, 1f, 1f, 0.3f },   80f, false),
            new Ruf("Biber",       new[] { "Biber" },                   0.4f, 1f,    new[] { 1f, 1f, 1f, 0.2f },  120f, false),
            new Ruf("Otter",       new[] { "Otter" },                   0.8f, 0.6f,  new[] { 1f, 1f, 1f, 0.5f },  120f, false),
        };

        [Tooltip("Clips je Ruf (Name wie in der Tabelle)")] public List<Geraeusche.Klang> Rufe = new List<Geraeusche.Klang>();
        [Range(0f, 1f)] public float Lautstaerke = Gestaltung.TonTiere;
        [Tooltip("Mindestabstand zwischen zwei Rufen in Sekunden")] public float Pause = 6f;
        [Tooltip("Rufe aus der Ferne (ohne Tier) leiser")] public float FernLaut = 0.35f;
        [Tooltip("3D: volle Lautstärke bis, unhörbar ab (Einheiten)")] public float Nah = 18f, Weit = 260f;
        [Tooltip("Rufe abschalten (Tests)")] public bool Stumm;

        /// <summary>Für Tests: zuletzt gespielter Ruf, sein Tier (null = aus der Ferne) und Anzahl.</summary>
        public string Letzter { get; private set; } = "";
        public Transform LetzteQuelle { get; private set; }
        public int Gespielt { get; private set; }

        readonly List<(AudioSource quelle, Transform tier)> quellen = new List<(AudioSource, Transform)>();
        AudioSource fern;
        float[] naechster; float uhr, ruhe;
        readonly HashSet<Streuner> jagten = new HashSet<Streuner>();
        float hundBellt = -1f; Transform hundGrund;
        System.Random zufall = new System.Random(11);

        void OnEnable() { Aktiv = this; }
        void OnDisable() { if (Aktiv == this) Aktiv = null; }

        void Start()
        {
            for (int i = 0; i < 6; i++)
            {
                var go = new GameObject("Ruf_" + i); go.transform.SetParent(transform, false);
                var q = go.AddComponent<AudioSource>(); q.playOnAwake = false; q.spatialBlend = 1f; q.dopplerLevel = 0f;
                q.rolloffMode = AudioRolloffMode.Logarithmic; q.minDistance = Nah; q.maxDistance = Weit;
                quellen.Add((q, null));
            }
            fern = gameObject.AddComponent<AudioSource>(); fern.playOnAwake = false; fern.spatialBlend = 0f;
            foreach (var k in Rufe) if (k.Clips != null) foreach (var c in k.Clips) if (c != null && c.loadState == AudioDataLoadState.Unloaded) c.LoadAudioData();
            naechster = new float[Tabelle.Length];
            for (int i = 0; i < naechster.Length; i++) naechster[i] = Ziehe(Tabelle[i].Abstand) * 0.5f;
        }

        /// <summary>Wie oft ein Ruf kommt (1 = im mittleren Abstand, 0 = nie): Tageslicht 0–1 mischt Tag- und Nachtgewicht,
        /// dazu der Faktor der Jahreszeit 0–3.</summary>
        public static float Gewicht(Ruf r, float tageslicht, int jahreszeit)
        {
            float t = Mathf.Clamp01(tageslicht);
            return (r.Tag * t + r.Nacht * (1f - t)) * r.Jahreszeit[Mathf.Clamp(jahreszeit, 0, 3)];
        }
        public static float Gewicht(string ruf, float tageslicht, int jahreszeit)
        {
            foreach (var r in Tabelle) if (r.Name == ruf) return Gewicht(r, tageslicht, jahreszeit);
            return 0f;
        }

        float Ziehe(float mittel) => -mittel * Mathf.Log(Mathf.Max(1e-4f, (float)zufall.NextDouble()));   // Exponentialverteilung

        void Update()
        {
            float gesamt = Geraeusche.Aktiv != null ? Geraeusche.Aktiv.Gesamt : 1f;
            for (int i = 0; i < quellen.Count; i++)
            {   // die Quelle folgt ihrem Tier, solange der Ruf klingt
                var (q, tier) = quellen[i];
                if (q.isPlaying && tier != null) q.transform.position = tier.position + Vector3.up * 0.3f;
            }
            if (Stumm || naechster == null) return;
            float dt = Time.deltaTime; uhr += dt; ruhe -= dt;
            Alarm();
            var jahr = Jahresverlauf.Aktiv; var tag = Tagesverlauf.Aktiv;
            int jz = jahr != null ? jahr.Jahreszeit : 1; float licht = tag != null ? tag.Tageslicht : 1f;
            for (int i = 0; i < Tabelle.Length; i++)
            {
                if (uhr < naechster[i]) continue;
                var r = Tabelle[i]; float w = Gewicht(r, licht, jz);
                naechster[i] = uhr + (w > 0.01f ? Ziehe(r.Abstand / w) : r.Abstand);
                if (w <= 0.01f || ruhe > 0f) continue;
                var tier = Tier(r.Arten);
                if (tier != null || r.Fern) { Spiele(r.Name, tier, gesamt); ruhe = Pause; }
            }
        }

        /// <summary>Ein Raubtier beginnt eine Jagd: es ruft sofort (Wolf heult, Bär brüllt), ein Hund bellt kurz darauf.</summary>
        void Alarm()
        {
            float gesamt = Geraeusche.Aktiv != null ? Geraeusche.Aktiv.Gesamt : 1f;
            foreach (var s in Streuner.Alle)
            {
                if (s == null || s.Art != Streuner.Wesen.Raubtier) continue;
                if (s.Jagt) { if (jagten.Add(s)) { Spiele(s.name.StartsWith("Wolf") ? "Wolf_heult" : "Baer", s.transform, gesamt); hundBellt = uhr + 0.7f; ruhe = Pause; } }
                else jagten.Remove(s);
            }
            if (hundBellt > 0f && uhr >= hundBellt) { hundBellt = -1f; var h = Tier(new[] { "Hund" }); if (h != null) Spiele("Hund", h, gesamt); }
        }

        /// <summary>Ein zufälliges lebendes, sichtbares Tier einer der Arten; null, wenn keins da ist.</summary>
        Transform Tier(string[] arten)
        {
            var passend = new List<Transform>();
            foreach (var s in Streuner.Alle)
            {
                if (s == null || !s.isActiveAndEnabled) continue;
                foreach (var a in arten) if (s.name.StartsWith(a) && !s.name.Contains("Kalb") && !s.name.Contains("Jung")) { passend.Add(s.transform); break; }
            }
            return passend.Count == 0 ? null : passend[zufall.Next(passend.Count)];
        }

        /// <summary>Spielt einen Ruf (nächste Fassung) aus dem Tier oder, ohne Tier, leise aus der Ferne.</summary>
        public void Spiele(string name, Transform tier, float gesamt = -1f)
        {
            if (gesamt < 0f) gesamt = Geraeusche.Aktiv != null ? Geraeusche.Aktiv.Gesamt : 1f;
            var k = Rufe.Find(x => x.Name == name);
            if (k == null || k.Clips == null || k.Clips.Length == 0) return;
            var clip = k.Clips[zufall.Next(k.Clips.Length)];
            if (tier != null)
            {
                int frei = quellen.FindIndex(x => !x.quelle.isPlaying); if (frei < 0) frei = Gespielt % quellen.Count;
                var q = quellen[frei].quelle; quellen[frei] = (q, tier);
                q.transform.position = tier.position + Vector3.up * 0.3f; q.clip = clip; q.volume = Lautstaerke * gesamt;
                q.pitch = 0.94f + 0.12f * (float)zufall.NextDouble(); q.Play();
                klingtBis = Mathf.Max(klingtBis, Time.time + clip.length / q.pitch);
            }
            else if (fern != null) { fern.PlayOneShot(clip, Lautstaerke * gesamt * FernLaut); klingtBis = Mathf.Max(klingtBis, Time.time + clip.length); }
            Letzter = name; LetzteQuelle = tier; Gespielt++;
        }

        /// <summary>Für Tests: einen Ruf sofort auslösen wie im Spiel (Tier seiner Art, sonst aus der Ferne, wenn erlaubt).</summary>
        public bool Loese(string name)
        {
            foreach (var r in Tabelle) if (r.Name == name) { var t = Tier(r.Arten); if (t == null && !r.Fern) return false; Spiele(name, t); return true; }
            return false;
        }

        /// <summary>Spielt gerade ein Ruf (3D oder aus der Ferne)?</summary>
        /// <remarks>Nach Spielzeit gerechnet, nicht nach <c>AudioSource.isPlaying</c>: Unity hält Quellen im angehaltenen Editor an
        /// (Tests schalten ohne Fokus bildweise weiter), dann meldet isPlaying false, obwohl der Ruf läuft.</remarks>
        public bool Klingt => Time.time < klingtBis;
        float klingtBis = -1f;
    }
}
