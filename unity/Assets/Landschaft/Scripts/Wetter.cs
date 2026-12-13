using System.Collections.Generic;
using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Wettersystem: Klar, Wolkig, Regen (im Winter Schnee), Wind, Sturm und Gewitter wechseln sich ab, jeder Zustand
    /// hält <see cref="DauerMin"/>–<see cref="DauerMax"/> Sekunden und blendet in <see cref="Uebergang"/>
    /// Sekunden über. Wirkung: Niederschlag als Partikel um die Kamera (Regenstriche oder Schneeflocken, vom
    /// Wind verweht), Trübung von Himmel, Licht und Nebel über den <see cref="Tagesverlauf"/>, Wind, der
    /// Bäume und Gras wiegt und die Wolken treibt, im Sturm Böen und Wetterleuchten, im Gewitter Blitze bis zum
    /// Boden mit Donner (<see cref="Gewitter"/>). Die Wahrscheinlichkeiten hängen von der Jahreszeit ab (Herbst
    /// stürmisch, Sommer meist klar, aber mit Gewittern; im Winter keine Gewitter).
    /// </summary>
    public sealed class Wetter : MonoBehaviour
    {
        public enum Art { Klar, Wolkig, Regen, Wind, Sturm, Gewitter }

        public static Wetter Aktiv;

        public Art Zustand = Art.Klar;
        public bool Automatisch = true;
        [Tooltip("Dauer eines Wetters in Sekunden")] public float DauerMin = 90f, DauerMax = 240f;
        public float Uebergang = 15f;
        public Tagesverlauf Tag;
        public Jahresverlauf Jahr;
        public Transform Kamera;
        public List<Transform> Baeume = new List<Transform>();
        public List<Transform> Pflanzen = new List<Transform>();
        public int Seed = 1;

        [Header("Messwerte (werden berechnet)")]
        [Range(0f, 1f)] public float Windstaerke;
        public Vector3 Windrichtung = new Vector3(1f, 0f, 0.3f);
        [Range(0f, 1f)] public float Truebung;
        [Range(0f, 1f)] public float Niederschlag;
        public bool Schnee;
        [Tooltip("Lufttemperatur in °C: Jahreszeit, Tageszeit, Bewölkung, Niederschlag und Wind")] public float Temperatur = 12f;
        public string Temperaturwort => Temperatur < -5f ? "eisig" : Temperatur < 3f ? "frostig" : Temperatur < 10f ? "kalt" : Temperatur < 17f ? "mild" : Temperatur < 25f ? "warm" : "heiß";

        /// <summary>Temperatur berechnen: Jahresgang (Winter −6 … Sommer +21 °C, über die Jahreszeit interpoliert), Tagesgang ±4 °C
        /// (kältester Punkt kurz vor Sonnenaufgang, wärmster am Nachmittag), Wolken −3, Niederschlag −2, Wind −4 (Windkühle).</summary>
        void Temperaturen()
        {
            float[] mitte = { 7f, 21f, 9f, -6f };                                  // Frühling, Sommer, Herbst, Winter (Mitte der Jahreszeit)
            float jahr = 0.5f, f = 0.5f; int j = 1;
            if (Jahr != null) { j = Mathf.Clamp(Jahr.Jahreszeit, 0, 3); f = Jahr.Fortschritt; }
            // zwischen der Mitte dieser und der nächsten/vorigen Jahreszeit interpolieren
            float basis = f < 0.5f ? Mathf.Lerp(mitte[(j + 3) % 4], mitte[j], f + 0.5f) : Mathf.Lerp(mitte[j], mitte[(j + 1) % 4], f - 0.5f);
            float tagesgang = Tag != null ? 4f * Mathf.Cos((Tag.Zeit - 0.62f) * Mathf.PI * 2f) : 0f;   // Maximum gegen 15 Uhr, Minimum gegen 3 Uhr
            float sonne = Tag != null ? 2f * Tag.Tageslicht * (1f - Truebung) : 0f;
            Temperatur = basis + tagesgang + sonne - 3f * Truebung - 2f * Niederschlag - 4f * Windstaerke;
            jahr = basis;   // (nur zur Lesbarkeit)
        }

        // Zielwerte je Zustand: Wind, Trübung, Niederschlag
        static readonly Dictionary<Art, Vector3> Ziel = new Dictionary<Art, Vector3>
        {
            { Art.Klar, new Vector3(0.08f, 0f, 0f) }, { Art.Wolkig, new Vector3(0.2f, 0.45f, 0f) }, { Art.Regen, new Vector3(0.3f, 0.75f, 0.6f) },
            { Art.Wind, new Vector3(0.65f, 0.3f, 0f) }, { Art.Sturm, new Vector3(1f, 0.95f, 1f) }, { Art.Gewitter, new Vector3(0.5f, 1f, 0.95f) },
        };

        System.Random rng;
        float rest, blitzIn;
        Vector3 windDrehung;
        Quaternion[] baumBasis, pflanzeBasis;
        float[] baumPhase, pflanzePhase;
        ParticleSystem regen, schnee;
        /// <summary>Blitzstrahl und Donner (wird beim Start angelegt).</summary>
        public Gewitter Blitzer;

        /// <summary>Tempo-Faktor für die Wolken (1 = Windstille).</summary>
        public float WolkenTempo => 1f + 5f * Windstaerke;

        void OnEnable() { Aktiv = this; }
        void OnDisable() { if (Aktiv == this) Aktiv = null; }

        void Start()
        {
            rng = new System.Random(Seed);
            Basis(Baeume, out baumBasis, out baumPhase); Basis(Pflanzen, out pflanzeBasis, out pflanzePhase);
            windDrehung = Windrichtung.normalized;
            regen = Niederschlagssystem(false); schnee = Niederschlagssystem(true);
            Blitzer = GetComponent<Gewitter>() ?? gameObject.AddComponent<Gewitter>(); Blitzer.Wetter = this;
            rest = Dauer(); blitzIn = 5f;
            if (Automatisch) Zustand = Wuerfle();
            var z = Ziel[Zustand]; Windstaerke = z.x; Truebung = z.y; Niederschlag = z.z;   // ohne Einblenden starten
        }

        void Basis(List<Transform> liste, out Quaternion[] basis, out float[] phase)
        {
            basis = new Quaternion[liste.Count]; phase = new float[liste.Count];
            for (int i = 0; i < liste.Count; i++) { basis[i] = liste[i] != null ? liste[i].rotation : Quaternion.identity; phase[i] = (float)rng.NextDouble() * 6.283f; }
        }

        float Dauer() => Mathf.Lerp(DauerMin, DauerMax, (float)rng.NextDouble());

        Art Wuerfle()
        {
            int js = Jahr != null ? Jahr.Jahreszeit : 1;
            // Gewichte Klar, Wolkig, Regen, Wind, Sturm, Gewitter je Jahreszeit
            float[] g = js switch
            {
                0 => new[] { 3f, 3f, 3f, 2f, 0.7f, 0.6f },    // Frühling: wechselhaft
                1 => new[] { 6f, 2f, 1.2f, 1f, 0.4f, 1.2f },  // Sommer: meist klar, aber Gewitter
                2 => new[] { 2f, 3f, 2.5f, 3f, 1.5f, 0.4f },  // Herbst: Wind und Sturm
                _ => new[] { 2.5f, 3f, 3f, 1.5f, 1f, 0f },    // Winter: Schnee, keine Gewitter
            };
            float sum = 0f; foreach (var w in g) sum += w;
            float r = (float)rng.NextDouble() * sum;
            for (int i = 0; i < g.Length; i++) { r -= g[i]; if (r <= 0f) return (Art)i; }
            return Art.Klar;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (Automatisch && Application.isPlaying)
            {
                rest -= dt;
                if (rest <= 0f)
                {
                    Art neu; int n = 0; do { neu = Wuerfle(); } while (neu == Zustand && ++n < 4);
                    Zustand = neu; rest = Dauer();
                    windDrehung = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f) * Vector3.forward;
                }
            }
            var z = Ziel[Zustand];
            float k = Uebergang > 0f ? Mathf.Clamp01(dt / Uebergang * 3f) : 1f;
            Windstaerke = Mathf.Lerp(Windstaerke, z.x, k); Truebung = Mathf.Lerp(Truebung, z.y, k); Niederschlag = Mathf.Lerp(Niederschlag, z.z, k);
            Windrichtung = Vector3.Slerp(Windrichtung, windDrehung, k * 0.5f).normalized;
            Schnee = Jahr != null && Jahr.Jahreszeit == 3;
            Temperaturen();

            // Böen: Windstärke schwankt, im Sturm stark
            float t = Time.time;
            float boe = 0.75f + 0.25f * Mathf.Sin(t * 0.9f) * Mathf.Sin(t * 0.37f + 1f) + (Zustand == Art.Sturm ? 0.3f * Mathf.PerlinNoise(t * 0.8f, 0.5f) : 0f);
            float wind = Windstaerke * boe;

            // Bäume und Gras wiegen sich im Wind (Kippen vom Wind weg, Stammfuß ist der Drehpunkt)
            var achse = Vector3.Cross(Vector3.up, Windrichtung).normalized;
            Wiege(Baeume, baumBasis, baumPhase, achse, wind, 5f, 1.6f);
            Wiege(Pflanzen, pflanzeBasis, pflanzePhase, achse, wind, 16f, 2.6f);

            // Niederschlag
            Emittiere(regen, !Schnee ? Niederschlag : 0f, 420f);
            Emittiere(schnee, Schnee ? Niederschlag : 0f, 260f);
            if (Kamera != null) { var f = Kamera.position + Kamera.forward * 9f; f.y = 0f; regen.transform.position = f + Vector3.up * 12f; schnee.transform.position = f + Vector3.up * 8f; }
            var vr = regen.velocityOverLifetime; vr.x = Zwei(Windrichtung.x * wind * 7f, 0.3f); vr.z = Zwei(Windrichtung.z * wind * 7f, 0.3f);
            var vs = schnee.velocityOverLifetime; vs.x = Zwei(Windrichtung.x * wind * 4f, 0.4f); vs.z = Zwei(Windrichtung.z * wind * 4f, 0.4f);

            // Himmel, Licht, Nebel; Gewitter: alle 2,5–9 s ein Blitz bis zum Boden, Sturm: alle 4–18 s, meist Wetterleuchten
            if (Tag != null)
            {
                Tag.Truebung = Truebung;
                if (Tag.Blitz > 0f) Tag.Blitz = Mathf.Max(0f, Tag.Blitz - dt * 6f);
                bool gewitter = Zustand == Art.Gewitter;
                if ((gewitter || Zustand == Art.Sturm) && Niederschlag > 0.6f)
                {
                    blitzIn -= dt;
                    if (blitzIn <= 0f)
                    {
                        float w = (float)rng.NextDouble();
                        if (Blitzer != null) Blitzer.Schlag(gewitter ? w < 0.8f : w < 0.25f); else Tag.Blitz = 1f;
                        blitzIn = gewitter ? 2.5f + 6.5f * (float)rng.NextDouble() : 4f + 14f * (float)rng.NextDouble();
                    }
                }
            }
        }

        static ParticleSystem.MinMaxCurve Zwei(float mitte, float streu) => new ParticleSystem.MinMaxCurve(mitte - streu, mitte + streu);

        static void Wiege(List<Transform> liste, Quaternion[] basis, float[] phase, Vector3 achse, float wind, float grad, float tempo)
        {
            if (basis == null || liste.Count != basis.Length) return;
            float t = Time.time;
            for (int i = 0; i < liste.Count; i++)
            {
                var tr = liste[i]; if (tr == null) continue;
                float w = wind * grad * (0.55f + 0.45f * Mathf.Sin(t * tempo + phase[i]) ) + 0.4f * Mathf.Sin(t * 1.3f + phase[i] * 2f);
                tr.rotation = Quaternion.AngleAxis(w, achse) * basis[i];
            }
        }

        static void Emittiere(ParticleSystem ps, float staerke, float max)
        {
            var em = ps.emission; em.rateOverTime = staerke * max;
            if (staerke > 0.02f && !ps.isPlaying) ps.Play();
            else if (staerke <= 0.02f && ps.isPlaying) ps.Stop();
        }

        ParticleSystem Niederschlagssystem(bool schnee)
        {
            var go = new GameObject(schnee ? "Schnee" : "Regen"); go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>(); var r = go.GetComponent<ParticleSystemRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            var main = ps.main; main.simulationSpace = ParticleSystemSimulationSpace.World; main.playOnAwake = false;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box;
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 0f;
            if (schnee)
            {
                // sechsstrahlige Low-Poly-Flocken (Stern, Farn, Platte), zufällig gemischt, taumeln langsam und blitzen dabei auf
                r.renderMode = ParticleSystemRenderMode.Mesh; r.SetMeshes(Partikel.Schneeflocken());
                r.meshDistribution = ParticleSystemMeshDistribution.UniformRandom;
                r.material = Partikel.FlockenMaterial(); r.enableGPUInstancing = true;
                main.startLifetime = 7f; main.maxParticles = 2500; main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.16f);
                main.startRotation3D = true; main.startRotationX = new ParticleSystem.MinMaxCurve(0f, 6.28f);
                main.startRotationY = new ParticleSystem.MinMaxCurve(0f, 6.28f); main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, 6.28f);
                var rot = ps.rotationOverLifetime; rot.enabled = true; rot.separateAxes = true;
                rot.x = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f); rot.y = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f); rot.z = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f);
                shape.scale = new Vector3(44f, 0.5f, 44f);
                vel.x = Zwei(0f, 0.4f); vel.y = new ParticleSystem.MinMaxCurve(-1.6f, -1.1f); vel.z = Zwei(0f, 0.4f);
                var noise = ps.noise; noise.enabled = true; noise.strength = 0.5f; noise.frequency = 0.3f; noise.scrollSpeed = 0.3f;
            }
            else
            {
                r.renderMode = ParticleSystemRenderMode.Stretch; r.lengthScale = 7f; r.velocityScale = 0.03f;
                r.material = Partikel.Weich(new Color(0.78f, 0.85f, 0.95f, 0.55f), false);
                main.startLifetime = 1.45f; main.maxParticles = 3000; main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.05f);
                main.startColor = new Color(1f, 1f, 1f, 0.55f);
                shape.scale = new Vector3(40f, 0.5f, 40f);
                vel.x = Zwei(0f, 0.3f); vel.y = new ParticleSystem.MinMaxCurve(-10f, -8.5f); vel.z = Zwei(0f, 0.3f);
            }
            ps.Stop();
            return ps;
        }

    }
}
