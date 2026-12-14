using System.Collections.Generic;
using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Wolken und Wetter auf dem Erdball (Wiki: Erdball). Die Wolken (Klumpen wie in der Sammel-Testszene) entstehen dort,
    /// wo es das Klima will: in der innertropischen Konvergenzzone (wandert mit der Sonne), an den Sturmbahnen der mittleren
    /// Breiten (in der Eiszeit weiter zum Äquator gerückt) und über den Polen; über den Wüsten der Wendekreise kaum.
    /// Sie ziehen mit den Windgürteln: Passat nach Westen, Westwind nach Osten, polare Ostwinde. Jede Wolke hat ein Wetter
    /// aus <see cref="Wetter.Art"/>: Wolkig, Regen (über kaltem Land Schnee), Gewitter mit Blitzen, Sturm (Wirbelsturm
    /// über warmem Meer im Sommer der Halbkugel). Lebenszeit begrenzt; dann entsteht anderswo eine neue.
    /// </summary>
    public sealed class ErdballWetter : MonoBehaviour
    {
        public Erdball Erde;
        public ErdballHimmel Himmel;
        public Mesh[] Formen;
        public Mesh Regen, Schnee, Blitz;
        public Material Hell, Dunkel, RegenMat, SchneeMat, BlitzMat;
        [Range(20, 600)] public int Anzahl = 260;
        [Tooltip("Grad Länge je Sekunde bei vollem Wind")] public float Tempo = 1.6f;
        public float Hoehe = 2.6f;
        public int Seed = 7;
        public Light Blitzlicht;

        public sealed class Wolke
        {
            public Transform T; public float Breite, Laenge, Alter, Leben, Groesse, Drall, Gier; public Wetter.Art Art; public bool Schnee;
            public GameObject Niederschlag, Blitz; public float BlitzZeit;
        }
        public readonly List<Wolke> Wolken = new List<Wolke>();
        System.Random rng;
        float Z() => (float)rng.NextDouble();

        /// <summary>Breite der innertropischen Konvergenzzone (folgt der Sonne mit etwas Verzögerung und halbem Ausschlag).</summary>
        public float Itcz => Himmel != null ? Himmel.Deklination * 0.45f + 2f : 2f;

        /// <summary>Windgürtel: Grad Länge je Sekunde (negativ = nach Westen).</summary>
        public float Wind(float breite)
        {
            float a = Mathf.Abs(breite - Itcz * 0.5f);
            if (a < 28f) return -0.6f * Mathf.Sin(Mathf.Clamp01(a / 28f) * Mathf.PI) - 0.15f;    // Passat (Ostwind)
            if (a < 62f) return 1.1f * Mathf.Sin((a - 28f) / 34f * Mathf.PI) + 0.1f;              // Westwinddrift
            return -0.35f;                                                                         // polare Ostwinde
        }

        float Dichte(float breite)
        {
            float itcz = Mathf.Exp(-Mathf.Pow((breite - Itcz) / 7f, 2f));
            float nord = Mathf.Exp(-Mathf.Pow((breite - 44f) / 9f, 2f)), sued = Mathf.Exp(-Mathf.Pow((breite + 48f) / 9f, 2f));
            float pol = Mathf.Abs(breite) > 65f ? 0.35f : 0f;
            float wueste = Mathf.Exp(-Mathf.Pow((Mathf.Abs(breite) - 24f) / 6f, 2f));
            return Mathf.Clamp01(0.08f + itcz + 0.8f * (nord + sued) + pol - 0.25f * wueste);
        }

        void Start()
        {
            rng = new System.Random(Seed);
            for (int i = 0; i < Anzahl; i++) { var w = Neu(); w.Alter = Z() * w.Leben; Wolken.Add(w); }
        }

        Wolke Neu()
        {
            var go = new GameObject("Wolke"); go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>(); var mr = go.AddComponent<MeshRenderer>(); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var w = new Wolke { T = go.transform };
            if (Regen != null)
            {
                w.Niederschlag = new GameObject("Niederschlag"); w.Niederschlag.transform.SetParent(go.transform, false);
                w.Niederschlag.AddComponent<MeshFilter>(); w.Niederschlag.AddComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if (Blitz != null)
            {
                w.Blitz = new GameObject("Blitz"); w.Blitz.transform.SetParent(go.transform, false);
                w.Blitz.AddComponent<MeshFilter>().sharedMesh = Blitz; var br = w.Blitz.AddComponent<MeshRenderer>(); br.sharedMaterial = BlitzMat;
                br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; w.Blitz.SetActive(false);
            }
            Wuerfle(w);
            return w;
        }

        void Wuerfle(Wolke w)
        {
            float b = 0f;
            for (int k = 0; k < 40; k++) { b = Mathf.Asin(Z() * 2f - 1f) * Mathf.Rad2Deg; if (Z() < Dichte(b)) break; }
            w.Breite = b; w.Laenge = Z() * 360f - 180f; w.Alter = 0f; w.Leben = 25f + 50f * Z(); w.Drall = 0f;
            bool land = Erde != null && Erde.IstLand(b, w.Laenge);
            int zone = Erde != null ? Erde.ZoneBei(b, w.Laenge) : 0;
            bool trocken = zone == Erdball.WUESTE || zone == Erdball.HALB;
            float itcz = Mathf.Exp(-Mathf.Pow((b - Itcz) / 7f, 2f));
            bool sommerHalbkugel = Himmel == null || Mathf.Sign(Himmel.Deklination) == Mathf.Sign(b);
            float r = Z();
            if (!land && Mathf.Abs(b) > 9f && Mathf.Abs(b) < 25f && sommerHalbkugel && r < 0.05f) { w.Art = Wetter.Art.Sturm; w.Drall = b > 0f ? 40f : -40f; }
            else if (trocken) w.Art = r < 0.85f ? Wetter.Art.Wolkig : Wetter.Art.Wind;
            else if (itcz > 0.5f) w.Art = r < 0.35f ? Wetter.Art.Gewitter : r < 0.75f ? Wetter.Art.Regen : Wetter.Art.Wolkig;
            else if (Mathf.Abs(b) > 35f) w.Art = r < 0.5f ? Wetter.Art.Regen : r < 0.6f ? Wetter.Art.Sturm : r < 0.7f ? Wetter.Art.Wind : Wetter.Art.Wolkig;
            else w.Art = r < 0.25f ? Wetter.Art.Regen : r < 0.32f ? Wetter.Art.Gewitter : Wetter.Art.Wolkig;
            w.Groesse = (w.Art == Wetter.Art.Sturm ? 1.5f : 0.55f) + 0.6f * Z();
            w.Schnee = SchneeBei(b, w.Laenge);
            var mf = w.T.GetComponent<MeshFilter>(); if (Formen != null && Formen.Length > 0) mf.sharedMesh = Formen[rng.Next(Formen.Length)];
            bool dunkel = w.Art == Wetter.Art.Regen || w.Art == Wetter.Art.Gewitter || w.Art == Wetter.Art.Sturm;
            w.T.GetComponent<MeshRenderer>().sharedMaterial = dunkel ? Dunkel : Hell;
            if (w.Niederschlag != null)
            {
                bool nass = dunkel;
                w.Niederschlag.SetActive(nass);
                if (nass)
                {
                    w.Niederschlag.GetComponent<MeshFilter>().sharedMesh = w.Schnee ? Schnee : Regen;
                    w.Niederschlag.GetComponent<MeshRenderer>().sharedMaterial = w.Schnee ? SchneeMat : RegenMat;
                }
            }
            w.T.localRotation = Quaternion.identity; w.Gier = Z() * 360f;
        }

        bool SchneeBei(float b, float l)
        {
            if (Erde == null) return Mathf.Abs(b) > 55f;
            int z = Erde.ZoneBei(b, l);
            if (z == Erdball.EIS || z == Erdball.KIES) return true;
            int s = b >= 0f ? Erde.JahreszeitNord : Erde.JahreszeitSued;
            float a = Mathf.Abs(b);
            return a > 62f || (a > 38f && (s == 3 || s == 0) && Erde.IstLand(b, l)) || Erde.HoeheBei(b, l) > 3200f;
        }

        void Update()
        {
            if (rng == null) Start();
            float dt = Time.deltaTime;
            foreach (var w in Wolken)
            {
                w.Alter += dt;
                if (w.Alter > w.Leben) Wuerfle(w);
                w.Laenge += Wind(w.Breite) * Tempo * dt / Mathf.Max(0.25f, Mathf.Cos(w.Breite * Mathf.Deg2Rad));
                if (w.Art == Wetter.Art.Sturm) w.Breite += Mathf.Sign(w.Breite) * 0.08f * dt;    // Wirbelstürme ziehen polwärts
                if (w.Laenge > 180f) w.Laenge -= 360f; else if (w.Laenge < -180f) w.Laenge += 360f;
                w.Gier += w.Drall * dt;
                float auf = Mathf.Clamp01(w.Alter / 4f) * Mathf.Clamp01((w.Leben - w.Alter) / 4f);
                var d = Erdball.Richtung(w.Breite, w.Laenge);
                float r = Erde != null ? Mathf.Max(Erde.Abstand(Erde.HoeheBei(w.Breite, w.Laenge)) + 0.9f, Erde.Radius + Hoehe) : 66f;
                w.T.localPosition = d * r;
                w.T.localRotation = Quaternion.FromToRotation(Vector3.up, d) * Quaternion.Euler(0f, w.Gier, 0f);
                w.T.localScale = Vector3.one * (w.Groesse * Mathf.Max(0.01f, auf)) * (Erde != null ? Erde.Radius / 64f : 1f);
                if (w.Niederschlag != null && w.Niederschlag.activeSelf)
                    w.Niederschlag.transform.localScale = new Vector3(1f, (r - (Erde != null ? Erde.Abstand(Erde.HoeheBei(w.Breite, w.Laenge)) : 64f)) / Mathf.Max(0.05f, w.T.localScale.y), 1f);
                if (w.Blitz != null)
                {
                    if (w.BlitzZeit > 0f) { w.BlitzZeit -= dt; if (w.BlitzZeit <= 0f) w.Blitz.SetActive(false); }
                    else if (w.Art == Wetter.Art.Gewitter && auf > 0.9f && Z() < dt * 0.35f)
                    {
                        w.BlitzZeit = 0.12f + 0.1f * Z(); w.Blitz.SetActive(true);
                        w.Blitz.transform.localRotation = Quaternion.Euler(0f, Z() * 360f, 0f);
                        w.Blitz.transform.localScale = w.Niederschlag != null ? w.Niederschlag.transform.localScale : Vector3.one;
                        if (Blitzlicht != null) { Blitzlicht.transform.position = w.T.position; Blitzlicht.intensity = 6f; }
                    }
                }
            }
            if (Blitzlicht != null && Blitzlicht.intensity > 0f) Blitzlicht.intensity = Mathf.Max(0f, Blitzlicht.intensity - dt * 40f);
        }

        public int Zaehle(Wetter.Art art) { int n = 0; foreach (var w in Wolken) if (w.Art == art) n++; return n; }
    }
}
