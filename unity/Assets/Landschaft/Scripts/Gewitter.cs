using System.Collections.Generic;
using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Blitz und Donner für <see cref="Wetter"/>: ein Schlag zeichnet einen gezackten Blitzstrahl (mit Seitenast) vom
    /// Himmel bis auf den Boden, irgendwo 40–220 m vor der Kamera, lässt ihn zweimal aufflackern und hellt Himmel und
    /// Licht auf (<see cref="Tagesverlauf.Blitz"/>). Der Donner kommt um Entfernung / <see cref="Schall"/> verzögert:
    /// nah ein scharfer Knall mit Grollen, fern nur dumpfes Rollen, leiser mit der Entfernung. Die Donnergeräusche
    /// sind Aufnahmen (<see cref="NahKlaenge"/>, <see cref="FernKlaenge"/>, ElevenLabs, Audio/Donner); fehlen sie, werden
    /// sie beim Start aus gefiltertem Rauschen erzeugt. Im Sturm blitzt es seltener und meist
    /// nur als Wetterleuchten ohne sichtbaren Strahl.
    /// </summary>
    public sealed class Gewitter : MonoBehaviour
    {
        public Wetter Wetter;
        [Tooltip("Schallgeschwindigkeit in m/s: der Donner kommt Entfernung / Schall Sekunden nach dem Blitz")] public float Schall = 343f;
        [Range(0f, 1f)] public float Lautstaerke = Gestaltung.TonDonner;
        [Tooltip("Aufgenommene Donner (Audio/Donner); leer = erzeugtes Grollen")] public AudioClip[] NahKlaenge = new AudioClip[0], FernKlaenge = new AudioClip[0];
        [Tooltip("Entfernung des Einschlags von der Kamera in m")] public float NahMin = 40f, FernMax = 220f;

        [Header("Zähler (für Tests und Anzeige)")]
        public int Blitze, Sichtbare, Donner;
        public float LetzteEntfernung;
        public Vector3 LetzterEinschlag;

        LineRenderer strahl, ast;
        AudioSource quelle;
        AudioClip[] nah, fern;
        readonly List<(float zeit, float entfernung)> warte = new List<(float, float)>();
        readonly System.Random rng = new System.Random(7);
        float seit = 99f; bool strahlAktiv;

        /// <summary>Ist der Blitzstrahl gerade zu sehen?</summary>
        public bool Sichtbar => strahlAktiv;

        void Start()
        {
            if (Wetter == null) Wetter = GetComponent<Wetter>();
            strahl = Linie("Blitzstrahl", 0.55f, 0.15f);
            ast = Linie("Blitzast", 0.25f, 0.05f);
            var ohr = Wetter != null && Wetter.Kamera != null ? Wetter.Kamera.gameObject : gameObject;
            if (FindAnyObjectByType<AudioListener>() == null) ohr.AddComponent<AudioListener>();
            quelle = gameObject.AddComponent<AudioSource>(); quelle.playOnAwake = false; quelle.spatialBlend = 0f;
            nah = new AudioClip[3]; fern = new AudioClip[3];
            for (int i = 0; i < 3; i++) { nah[i] = Donnerklang("Donner_nah_" + i, true, 100 + i); fern[i] = Donnerklang("Donner_fern_" + i, false, 200 + i); }
            if (NahKlaenge != null && NahKlaenge.Length > 0) nah = NahKlaenge;
            if (FernKlaenge != null && FernKlaenge.Length > 0) fern = FernKlaenge;
        }

        LineRenderer Linie(string name, float breite, float ende)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true; lr.numCapVertices = 2; lr.numCornerVertices = 2;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; lr.receiveShadows = false;
            lr.widthCurve = new AnimationCurve(new Keyframe(0f, breite), new Keyframe(1f, ende));
            lr.material = Partikel.Material(new Color(0.92f, 0.95f, 1f));
            lr.startColor = lr.endColor = Color.white;
            lr.enabled = false;
            return lr;
        }

        float Zufall => (float)rng.NextDouble();

        /// <summary>Ein Blitzschlag; sichtbar = mit Strahl bis zum Boden (sonst Wetterleuchten in den Wolken, Donner fern).</summary>
        public void Schlag(bool sichtbar)
        {
            if (strahl == null) return;   // vor Start
            var kam = Wetter != null && Wetter.Kamera != null ? Wetter.Kamera : transform;
            var vorn = kam.forward; vorn.y = 0f; if (vorn.sqrMagnitude < 0.01f) vorn = Vector3.forward; vorn.Normalize();
            float winkel = (Zufall * 2f - 1f) * 75f;
            float entfernung = sichtbar ? Mathf.Lerp(NahMin, FernMax, Zufall * Zufall) : Mathf.Lerp(FernMax * 0.8f, FernMax * 1.6f, Zufall);
            var boden = kam.position + Quaternion.Euler(0f, winkel, 0f) * vorn * entfernung; boden = Gelaende.AufBoden(boden);
            LetzterEinschlag = boden; LetzteEntfernung = Vector3.Distance(new Vector3(kam.position.x, boden.y, kam.position.z), boden);
            Blitze++; seit = 0f; Sichtbare += sichtbar ? 1 : 0;
            if (Wetter != null && Wetter.Tag != null) Wetter.Tag.Blitz = sichtbar ? 1f : 0.6f;
            if (sichtbar)
            {
                var oben = boden + new Vector3((Zufall - 0.5f) * 30f, 70f + Zufall * 20f, (Zufall - 0.5f) * 30f);
                var punkte = Zacken(oben, boden, 16, 4.5f);
                strahl.positionCount = punkte.Length; strahl.SetPositions(punkte); strahl.enabled = true;
                int abzweig = 4 + rng.Next(5);
                var astEnde = punkte[abzweig] + new Vector3((Zufall - 0.5f) * 30f, -18f - Zufall * 14f, (Zufall - 0.5f) * 30f);
                var ap = Zacken(punkte[abzweig], astEnde, 7, 2.5f);
                ast.positionCount = ap.Length; ast.SetPositions(ap); ast.enabled = true; strahlAktiv = true;
            }
            warte.Add((Time.time + LetzteEntfernung / Mathf.Max(1f, Schall), LetzteEntfernung));
        }

        Vector3[] Zacken(Vector3 a, Vector3 b, int n, float streu)
        {
            var p = new Vector3[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n; p[i] = Vector3.Lerp(a, b, t);
                if (i > 0 && i < n) p[i] += new Vector3((Zufall - 0.5f) * 2f, (Zufall - 0.5f) * 0.6f, (Zufall - 0.5f) * 2f) * streu * (1f - 0.5f * t);
            }
            return p;
        }

        void Update()
        {
            // Strahl: an 0–0,07 s, aus bis 0,1 s, wieder an bis 0,22 s (Doppelblitz), danach aus
            if (strahlAktiv)
            {
                seit += Time.deltaTime;
                bool an = seit < 0.07f || (seit > 0.1f && seit < 0.22f);
                strahl.enabled = an; ast.enabled = an && seit < 0.07f;
                if (seit > 0.1f && seit < 0.13f && Wetter != null && Wetter.Tag != null) Wetter.Tag.Blitz = Mathf.Max(Wetter.Tag.Blitz, 0.8f);
                if (seit >= 0.22f) { strahlAktiv = false; strahl.enabled = ast.enabled = false; }
            }

            // Donner nach der Laufzeit des Schalls
            for (int i = warte.Count - 1; i >= 0; i--)
            {
                if (Time.time < warte[i].zeit) continue;
                float d = warte[i].entfernung; warte.RemoveAt(i);
                var klang = d < 90f ? nah[rng.Next(nah.Length)] : fern[rng.Next(fern.Length)];
                if (quelle != null && klang != null) quelle.PlayOneShot(klang, Lautstaerke * (Geraeusche.Aktiv != null ? Geraeusche.Aktiv.Gesamt : 1f) * Mathf.Clamp(70f / Mathf.Max(1f, d), 0.2f, 1f));
                Donner++;
            }
        }

        /// <summary>Donnergeräusch: braunes Rauschen, tiefpassgefiltert; nah mit Knall am Anfang, dann Grollen in Wellen.</summary>
        static AudioClip Donnerklang(string name, bool nahe, int seed)
        {
            const int rate = 22050; float laenge = nahe ? 4.5f : 6f; int n = (int)(rate * laenge);
            var r = new System.Random(seed); var d = new float[n];
            float braun = 0f, tief = 0f, tiefer = 0f;
            // 3–5 Grollwellen zu zufälligen Zeiten
            int wellen = 3 + r.Next(3); var wz = new float[wellen]; var wh = new float[wellen];
            for (int w = 0; w < wellen; w++) { wz[w] = (nahe ? 0.15f : 0.3f) + (float)r.NextDouble() * laenge * 0.55f; wh[w] = 0.4f + 0.6f * (float)r.NextDouble(); }
            float k = nahe ? 0.12f : 0.035f, max = 1e-4f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate, weiss = (float)r.NextDouble() * 2f - 1f;
                braun = (braun + 0.02f * weiss) / 1.02f;
                tief += (braun - tief) * k; tiefer += (tief - tiefer) * k;
                float huelle = Mathf.Exp(-t / (nahe ? 1.4f : 2.2f)) * Mathf.Clamp01(t / (nahe ? 0.01f : 0.4f));
                float grollen = 0.35f;
                for (int w = 0; w < wellen; w++) { float x = t - wz[w]; if (x > 0f) grollen += wh[w] * Mathf.Exp(-x / 0.7f) * Mathf.Clamp01(x / 0.08f); }
                float s = tiefer * 14f * huelle * grollen;
                if (nahe && t < 0.25f) s += weiss * 0.9f * Mathf.Exp(-t / 0.05f) + tief * 6f * Mathf.Exp(-t / 0.12f);   // Knall
                d[i] = s; max = Mathf.Max(max, Mathf.Abs(s));
            }
            float norm = 0.9f / max; for (int i = 0; i < n; i++) d[i] *= norm;
            var clip = AudioClip.Create(name, n, 1, rate, false); clip.SetData(d, 0);
            return clip;
        }
    }
}
