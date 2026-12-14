using System.Collections.Generic;
using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Spielgeräusche (ElevenLabs, aufbereitet mit Tools/geraeusche.py, Clips unter Audio/):
    /// <list type="bullet">
    /// <item>Umgebung: je Jahreszeit eine Tag- und eine Nachtschleife; Lautstärke folgt dem Tageslicht, Regen dämpft sie.</item>
    /// <item>Wetter: Wind, Sturm, Regen, Starkregen (nur bei Gewitter), Schneetreiben (Winter) aus <see cref="Wetter"/>.</item>
    /// <item>Auswahl: ein kurzer Laut für das erste gewählte Ziel (Mann, Frau, Kind, Tierart, Ding), Fassungen wechseln.</item>
    /// </list>
    /// Donner spielt <see cref="Gewitter"/> selbst (Clips über <see cref="Gewitter.NahKlaenge"/>). Alle Quellen sind 2D.
    /// Lautstärken aus <see cref="Gestaltung"/>; Überblendung weich, stumme Quellen pausieren.
    /// </summary>
    public sealed class Geraeusche : MonoBehaviour
    {
        public static Geraeusche Aktiv;

        [System.Serializable] public sealed class Klang { public string Name; public AudioClip[] Clips = new AudioClip[0]; }

        [Tooltip("Frühling, Sommer, Herbst, Winter: Tag")] public AudioClip[] UmgebungTag = new AudioClip[4];
        [Tooltip("Frühling, Sommer, Herbst, Winter: Nacht")] public AudioClip[] UmgebungNacht = new AudioClip[4];
        public AudioClip Wind, Sturm, Regen, Starkregen, Schneetreiben;
        [Tooltip("Auswahllaute nach Name (Mann, Frau, Kind, Hund, Wolf, …, Feuer, Zelt, …, Sonst)")] public List<Klang> Auswahllaute = new List<Klang>();

        [Range(0f, 1f)] public float Gesamt = Gestaltung.TonGesamt, Umgebung = Gestaltung.TonUmgebung, WetterLaut = Gestaltung.TonWetter, Auswahl = Gestaltung.TonAuswahl;
        [Tooltip("Lautstärkeänderung je Sekunde beim Überblenden")] public float Blende = 0.5f;

        /// <summary>Für Tests: zuletzt gespielter Auswahllaut und Anzahl.</summary>
        public string Letzter { get; private set; } = "";
        public int Gespielt { get; private set; }

        readonly AudioSource[] tag = new AudioSource[4], nacht = new AudioSource[4];
        AudioSource wind, sturm, regen, starkregen, schnee, laut;
        Landschaft.Auswahl auswahl; Transform letztesZiel;
        readonly Dictionary<string, int> naechste = new Dictionary<string, int>();

        void OnEnable() { Aktiv = this; }
        void OnDisable() { if (Aktiv == this) Aktiv = null; }

        void Start()
        {
            if (FindAnyObjectByType<AudioListener>() == null)
            {
                var ohr = Camera.main != null ? Camera.main.gameObject : gameObject;
                ohr.AddComponent<AudioListener>();
            }
            for (int i = 0; i < 4; i++) { tag[i] = Schleife("Umgebung_Tag_" + i, UmgebungTag.Length > i ? UmgebungTag[i] : null); nacht[i] = Schleife("Umgebung_Nacht_" + i, UmgebungNacht.Length > i ? UmgebungNacht[i] : null); }
            wind = Schleife("Wind", Wind); sturm = Schleife("Sturm", Sturm); regen = Schleife("Regen", Regen);
            starkregen = Schleife("Starkregen", Starkregen); schnee = Schleife("Schneetreiben", Schneetreiben);
            laut = gameObject.AddComponent<AudioSource>(); laut.playOnAwake = false; laut.spatialBlend = 0f;
            auswahl = FindAnyObjectByType<Landschaft.Auswahl>();
        }

        AudioSource Schleife(string name, AudioClip clip)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var q = go.AddComponent<AudioSource>(); q.clip = clip; q.loop = true; q.playOnAwake = false; q.spatialBlend = 0f; q.volume = 0f;
            if (clip != null) q.time = Random.value * clip.length * 0.9f;   // nicht alle Schleifen gleichphasig
            return q;
        }

        /// <summary>Ziel-Lautstärken (ohne Gesamt) für Jahreszeit 0–3, Tageslicht 0–1 und das Wetter. Reihenfolge der Rückgabe:
        /// 0–3 Tag je Jahreszeit, 4–7 Nacht je Jahreszeit, 8 Wind, 9 Sturm, 10 Regen, 11 Starkregen, 12 Schneetreiben.</summary>
        public static float[] Ziele(int jahreszeit, float tageslicht, float wind, float niederschlag, bool schnee, bool gewitter, float umgebung, float wetter)
        {
            var z = new float[13];
            float daempfung = 1f - 0.6f * Mathf.Clamp01(niederschlag);
            for (int i = 0; i < 4; i++)
            {
                if (i != jahreszeit) continue;
                z[i] = Mathf.Clamp01(tageslicht) * umgebung * daempfung;
                z[4 + i] = (1f - Mathf.Clamp01(tageslicht)) * umgebung * daempfung;
            }
            float sturm = Mathf.Clamp01((wind - 0.7f) / 0.3f);
            z[8] = Mathf.Clamp01((wind - 0.15f) / 0.5f) * (1f - sturm) * wetter;
            z[9] = sturm * wetter;
            float n = Mathf.Clamp01(niederschlag);
            z[10] = !schnee && !gewitter ? n * wetter : !schnee ? n * 0.4f * wetter : 0f;
            z[11] = !schnee && gewitter ? n * wetter : 0f;
            z[12] = schnee ? n * wetter : 0f;
            return z;
        }

        void Update()
        {
            var jahr = Jahresverlauf.Aktiv; var t = Tagesverlauf.Aktiv; var w = Wetter.Aktiv;
            var z = Ziele(jahr != null ? jahr.Jahreszeit : 1, t != null ? t.Tageslicht : 1f, w != null ? w.Windstaerke : 0f, w != null ? w.Niederschlag : 0f,
                          w != null && w.Schnee, w != null && w.Zustand == Wetter.Art.Gewitter, Umgebung, WetterLaut);
            for (int i = 0; i < 4; i++) { Blenden(tag[i], z[i]); Blenden(nacht[i], z[4 + i]); }
            Blenden(wind, z[8]); Blenden(sturm, z[9]); Blenden(regen, z[10]); Blenden(starkregen, z[11]); Blenden(schnee, z[12]);

            // Auswahllaut, wenn sich das erste gewählte Ziel ändert
            if (auswahl == null) auswahl = FindAnyObjectByType<Landschaft.Auswahl>();
            var g = auswahl != null ? auswahl.Gewaehlt : null;
            var tr = g == null ? null : g.P != null ? g.P.transform : g.S != null ? g.S.transform : g.T;
            if (tr != letztesZiel) { letztesZiel = tr; if (g != null) Spiele(KlangFuer(g)); }
        }

        void Blenden(AudioSource q, float ziel)
        {
            if (q == null || q.clip == null) return;
            ziel *= Gesamt;
            q.volume = Mathf.MoveTowards(q.volume, ziel, Blende * Time.unscaledDeltaTime);
            if (q.volume > 0.001f) { if (!q.isPlaying) q.Play(); }
            else if (q.isPlaying && ziel <= 0f) q.Pause();
        }

        /// <summary>Lautstärke einer Quelle nach Name (für Tests): Umgebung_Tag_0 … Umgebung_Nacht_3, Wind, Sturm, Regen, Starkregen, Schneetreiben.</summary>
        public float Lautstaerke(string quelle)
        {
            var t = transform.Find(quelle); var q = t != null ? t.GetComponent<AudioSource>() : null;
            return q != null && q.isPlaying ? q.volume : 0f;
        }

        /// <summary>Spielt einen Auswahllaut (nächste Fassung); unbekannte Namen fallen auf „Sonst“ zurück.</summary>
        public void Spiele(string name)
        {
            var k = Auswahllaute.Find(x => x.Name == name) ?? Auswahllaute.Find(x => x.Name == "Sonst");
            if (k == null || k.Clips == null || k.Clips.Length == 0) return;
            naechste.TryGetValue(k.Name, out int i);
            var clip = k.Clips[i % k.Clips.Length]; naechste[k.Name] = i + 1;
            if (laut != null && clip != null) { laut.Stop(); laut.PlayOneShot(clip, Auswahl * Gesamt); }
            Letzter = k.Name; Gespielt++;
        }

        static readonly string[] Tiere = { "Hund", "Wolf", "Hirsch", "Wildschwein", "Wildpferd", "Hoehlenbaer", "Mammut", "Hase", "Biber", "Ente", "Fische" };

        /// <summary>Auswahllaut zu einem Ziel: Menschen nach Geschlecht und Alter (bis 11 Kind), Tiere nach Art,
        /// Dinge nach Namensanfang (dieselben Gruppen wie <see cref="Befehle.Beschreibung(string)"/>).</summary>
        public static string KlangFuer(Landschaft.Auswahl.Ziel z)
        {
            if (z == null) return "Sonst";
            if (z.P != null) return KlangFuerPerson(z.P.Maennlich, z.P.Alter);
            if (z.S != null) return KlangFuerTier(z.S.name);
            return z.T != null ? KlangFuerDing(z.T.name) : "Sonst";
        }
        public static string KlangFuerPerson(bool maennlich, int alter) => alter <= 11 ? "Kind" : maennlich ? "Mann" : "Frau";
        public static string KlangFuerTier(string name)
        {
            foreach (var t in Tiere) if (name.StartsWith(t)) return t;
            if (name.StartsWith("Fisch")) return "Fische";
            if (name.StartsWith("Otter")) return "Biber";
            if (name.StartsWith("Reh") || name.StartsWith("Elch") || name.StartsWith("Ren") || name.StartsWith("Wisent") || name.StartsWith("Auerochse")) return "Hirsch";
            if (name.StartsWith("Hoehlenloewe") || name.StartsWith("Saebelzahn") || name.StartsWith("Luchs") || name.StartsWith("Baer")) return "Hoehlenbaer";
            return "Sonst";
        }
        public static string KlangFuerDing(string n)
        {
            bool Ist(params string[] p) { foreach (var x in p) if (n.StartsWith(x)) return true; return false; }
            if (Ist("Totem", "Steinkreis", "Opferstein", "Monolith", "Hoehlenmalerei")) return "Heilig";
            if (Ist("Feuerstein", "Fels", "Stein", "Kiesel")) return "Fels";   // vor „Feuer“: Feuerstein ist ein Stein
            if (Ist("Lagerfeuer", "Feuer", "Fackel")) return "Feuer";
            if (Ist("Zelt")) return "Zelt";
            if (Ist("Laubbaum")) return "Laubbaum";
            if (Ist("Nadelbaum", "Mammutbaum", "Totbaum")) return "Nadelbaum";
            if (Ist("Beerenstrauch", "Strauch", "Busch", "Kraut", "Farn", "Pilze", "Schilf", "Seerosen", "Gras")) return "Strauch";
            if (Ist("Wasserstelle", "Fischplatz", "Einbaum")) return "Wasser";
            if (Ist("Holzstapel", "Totholz", "Baumstumpf", "Trockengestell")) return "Holz";
            if (Ist("Vorratsgrube")) return "Vorratsgrube";
            return "Sonst";
        }
    }
}
