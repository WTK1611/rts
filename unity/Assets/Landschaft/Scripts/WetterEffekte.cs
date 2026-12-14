using System;
using System.Collections.Generic;
using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Jahreszeiten-Partikel um den Kamerafokus (Plan Abschnitt 11): Blütenblätter im Frühling,
    /// fallendes Laub im Herbst, Schneeflocken im Winter. Keine Modelle, nur ein Partikelsystem
    /// mit kleinen Würfeln (im Winter sechsstrahlige Flocken aus <see cref="Partikel.Schneeflocken"/>), das der Kamera folgt. Eigenständig: Jahreszeit (0 Frühling, 1 Sommer,
    /// 2 Herbst, 3 Winter) und Kamerafokus kommen über zwei Funktionen herein.
    /// </summary>
    public sealed class WetterEffekte : MonoBehaviour
    {
        public Func<int> Jahreszeit;
        public Func<Vector3> Fokus;
        public float radius = 22f;

        ParticleSystem ps;
        ParticleSystemRenderer psr;
        int aktiv = -1;

        public static WetterEffekte Create(Transform parent, Func<int> jahreszeit, Func<Vector3> fokus)
        {
            var go = new GameObject("Wetter");
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<WetterEffekte>();
            w.Jahreszeit = jahreszeit; w.Fokus = fokus;
            return w;
        }

        void Awake()
        {
            ps = gameObject.AddComponent<ParticleSystem>();
            psr = GetComponent<ParticleSystemRenderer>();
            psr.renderMode = ParticleSystemRenderMode.Mesh;
            psr.mesh = Partikel.Wuerfel();
            psr.material = Partikel.Fest(Color.white, false);
            psr.enableGPUInstancing = true;
            psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            psr.receiveShadows = false;
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = 9f;
            main.maxParticles = 1500;
            main.startRotation3D = true;
            main.startRotationX = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startRotationY = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(radius * 2f, 0.5f, radius * 2f);
            var noise = ps.noise;
            noise.enabled = true; noise.strength = 0.6f; noise.frequency = 0.25f; noise.scrollSpeed = 0.3f;
            var rot = ps.rotationOverLifetime;
            rot.enabled = true; rot.separateAxes = true;
            rot.x = new ParticleSystem.MinMaxCurve(-2f, 2f); rot.y = new ParticleSystem.MinMaxCurve(-2f, 2f); rot.z = new ParticleSystem.MinMaxCurve(-2f, 2f);
            ps.Stop();
        }

        void Update()
        {
            if (Jahreszeit == null) return;
            if (Fokus != null) transform.position = Fokus() + Vector3.up * 14f;
            int s = Jahreszeit();
            if (aktiv == s) return;
            aktiv = s;
            var em = ps.emission; var main = ps.main; var vel = ps.velocityOverLifetime;
            vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            switch (s)
            {
                case 3:   // Schnee: langsam, dicht, sechsstrahlige Flocken
                    psr.SetMeshes(Partikel.Schneeflocken()); psr.meshDistribution = ParticleSystemMeshDistribution.UniformRandom;
                    psr.material = Partikel.FlockenMaterial();
                    em.rateOverTime = 260f; main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.15f);
                    main.startColor = new Color(0.96f, 0.98f, 1f);
                    vel.x = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f); vel.y = new ParticleSystem.MinMaxCurve(-1.6f, -1.0f); vel.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
                    ps.Play(); break;
                case 2:   // Laub: rot-gold, taumelnd
                    psr.SetMeshes(new[] { Partikel.Wuerfel() }); psr.material = Partikel.Fest(Color.white, false);
                    em.rateOverTime = 40f; main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.14f);
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.95f, 0.55f, 0.15f), new Color(0.80f, 0.22f, 0.12f));
                    vel.x = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f); vel.y = new ParticleSystem.MinMaxCurve(-1.4f, -0.8f); vel.z = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f);
                    ps.Play(); break;
                case 0:   // Blütenblätter: rosa-weiß, wenige
                    psr.SetMeshes(new[] { Partikel.Wuerfel() }); psr.material = Partikel.Fest(Color.white, false);
                    em.rateOverTime = 18f; main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.07f);
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.80f, 0.88f), new Color(1f, 0.95f, 0.97f));
                    vel.x = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f); vel.y = new ParticleSystem.MinMaxCurve(-0.9f, -0.5f); vel.z = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f);
                    ps.Play(); break;
                default:
                    ps.Stop(); break;
            }
        }
    }

    /// <summary>Gemeinsame Partikel-Hilfen: schlichte Farb-Materialien für Mesh-Partikel (URP oder Standard).</summary>
    public static class Partikel
    {
        static Mesh wuerfel;
        public static Mesh Wuerfel()
        {
            if (wuerfel != null) return wuerfel;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); wuerfel = go.GetComponent<MeshFilter>().sharedMesh; UnityEngine.Object.Destroy(go);
            return wuerfel;
        }

        /// <summary>Undurchsichtiges Partikelmaterial, das die Partikelfarbe (startColor) übernimmt; lit = schattiert nach Licht.</summary>
        public static Material Fest(Color c, bool lit)
        {
            var sh = lit ? Shader.Find("Universal Render Pipeline/Particles/Lit") : Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) return Material(c);
            var m = new Material(sh) { color = c, enableInstancing = true };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 0f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0f);
            return m;
        }

        static Material flockenMaterial;
        /// <summary>Material der Schneeflocken: weiß, schattiert und leicht glänzend, damit die Grate der Strahlen beim
        /// Taumeln aufblitzen; ein schwaches bläuliches Leuchten hält sie auch im Schatten und nachts sichtbar.</summary>
        public static Material FlockenMaterial()
        {
            if (flockenMaterial != null) return flockenMaterial;
            flockenMaterial = Fest(new Color(0.97f, 0.98f, 1f), true);
            if (flockenMaterial.HasProperty("_Smoothness")) flockenMaterial.SetFloat("_Smoothness", 0.55f);
            if (flockenMaterial.HasProperty("_EmissionColor"))
            {
                flockenMaterial.EnableKeyword("_EMISSION");
                flockenMaterial.SetColor("_EmissionColor", new Color(0.30f, 0.34f, 0.40f));
            }
            return flockenMaterial;
        }

        static Mesh[] flocken;
        /// <summary>Drei sechsstrahlige Low-Poly-Schneeflocken mit Durchmesser 1 in der XY-Ebene: Stern (schlanke Strahlen),
        /// Farn (Strahlen mit Seitenästen) und Platte (breite Strahlen auf einer Sechseckplatte). Jeder Strahl ist eine
        /// Raute mit erhöhtem Grat vorn und hinten (geschlossen, 8 Dreiecke), daher von beiden Seiten sichtbar und facettiert.</summary>
        public static Mesh[] Schneeflocken()
        {
            if (flocken != null && flocken[0] != null) return flocken;
            flocken = new[] { Flocke("Flocke_Stern", 0), Flocke("Flocke_Farn", 1), Flocke("Flocke_Platte", 2) };
            return flocken;
        }

        static Mesh Flocke(string name, int art)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            void Dreieck(Vector3 a, Vector3 b, Vector3 c) { int i = v.Count; v.Add(a); v.Add(b); v.Add(c); t.Add(i); t.Add(i + 1); t.Add(i + 2); }
            // Raute von p aus in Richtung winkel: breiteste Stelle bei a (halbe Breite w), Spitze bei laenge, Grat h hoch
            void Strahl(Vector2 p, float winkel, float laenge, float a, float w, float h)
            {
                var d = new Vector2(Mathf.Cos(winkel), Mathf.Sin(winkel)); var q = new Vector2(-d.y, d.x);
                Vector3 R = p, L = p + d * a + q * w, Q = p + d * a - q * w, T = p + d * laenge;
                Vector3 M = p + d * a;
                foreach (float z in new[] { -h, h })
                {
                    var m = M + Vector3.forward * z;
                    if (z < 0) { Dreieck(R, L, m); Dreieck(L, T, m); Dreieck(T, Q, m); Dreieck(Q, R, m); }
                    else { Dreieck(R, m, L); Dreieck(L, m, T); Dreieck(T, m, Q); Dreieck(Q, m, R); }
                }
            }
            void Sechseck(float r, float h, float drehung)
            {
                for (int k = 0; k < 6; k++)
                {
                    float w0 = drehung + k * Mathf.PI / 3f, w1 = w0 + Mathf.PI / 3f;
                    Vector3 a = new Vector2(Mathf.Cos(w0), Mathf.Sin(w0)) * r, b = new Vector2(Mathf.Cos(w1), Mathf.Sin(w1)) * r;
                    Dreieck(a, b, Vector3.back * h); Dreieck(b, a, Vector3.forward * h);
                }
            }
            for (int k = 0; k < 6; k++)
            {
                float w = k * Mathf.PI / 3f; var d = new Vector2(Mathf.Cos(w), Mathf.Sin(w));
                switch (art)
                {
                    case 0: Strahl(Vector2.zero, w, 0.5f, 0.2f, 0.065f, 0.035f); break;
                    case 1:
                        Strahl(Vector2.zero, w, 0.5f, 0.14f, 0.045f, 0.03f);
                        foreach (float s in new[] { -1f, 1f }) Strahl(d * 0.22f, w + s * Mathf.PI / 3f, 0.17f, 0.06f, 0.035f, 0.022f);
                        break;
                    default: Strahl(Vector2.zero, w, 0.5f, 0.3f, 0.12f, 0.03f); break;
                }
            }
            switch (art)
            {
                case 0: Sechseck(0.12f, 0.045f, Mathf.PI / 6f); break;
                case 1: Sechseck(0.09f, 0.04f, Mathf.PI / 6f); break;
                default: Sechseck(0.26f, 0.04f, 0f); break;
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v); mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        public static Material Material(Color c)
        {
            var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Universal Render Pipeline/Lit")
                     ?? Shader.Find("Unlit/Color") ?? Shader.Find("Standard");
            var m = new Material(sh) { color = c };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            return m;
        }

        static Texture2D scheibe;
        /// <summary>Weiche runde Scheibe (Alpha fällt nach außen ab) für Rauch, Regen und Nebelschwaden.</summary>
        public static Texture2D WeicheScheibe()
        {
            if (scheibe != null) return scheibe;
            const int n = 64; scheibe = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n - 0.5f, dy = (y + 0.5f) / n - 0.5f; float r = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
                float a = Mathf.Clamp01(1f - r); a = a * a * (3f - 2f * a);
                px[y * n + x] = new Color(1f, 1f, 1f, a);
            }
            scheibe.SetPixels(px); scheibe.Apply();
            return scheibe;
        }

        /// <summary>Halbdurchsichtiges Partikelmaterial mit weicher Scheibe; lit = reagiert auf Tageslicht (Rauch nachts dunkel).</summary>
        public static Material Weich(Color c, bool lit) => Durchsichtig(WeicheScheibe(), c, lit, false);

        /// <summary>Durchsichtiges Partikelmaterial mit beliebiger Textur; additiv = leuchtet (Feuer, Funken).</summary>
        public static Material Durchsichtig(Texture2D tex, Color c, bool lit, bool additiv)
        {
            var sh = (lit ? Shader.Find("Universal Render Pipeline/Particles/Lit") : Shader.Find("Universal Render Pipeline/Particles/Unlit"))
                     ?? (lit ? Shader.Find("Universal Render Pipeline/Lit") : Shader.Find("Universal Render Pipeline/Unlit")) ?? Shader.Find("Standard");
            var m = new Material(sh) { color = c };
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Surface"))
            {
                m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", additiv ? 2f : 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)(additiv ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
                m.SetInt("_ZWrite", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + (additiv ? 1 : 0);
            }
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0f);
            return m;
        }

        static Texture2D flamme;
        /// <summary>Flammenzunge: unten breit, oben spitz, weicher Rand; Farbe von Weißgelb im Kern zu Orange am Rand.</summary>
        public static Texture2D Flammentextur()
        {
            if (flamme != null) return flamme;
            const int w = 64, h = 96; flamme = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                float u = ((x + 0.5f) / w - 0.5f) * 2f, v = (y + 0.5f) / h;          // u -1..1, v 0 unten … 1 Spitze
                float breite = Mathf.Sin(Mathf.Pow(Mathf.Clamp01(1f - v), 0.55f) * Mathf.PI * 0.5f) * (0.35f + 0.65f * Mathf.Sin(Mathf.Clamp01(v / 0.35f) * Mathf.PI * 0.5f));
                float r = breite > 0.001f ? Mathf.Abs(u) / breite : 9f;
                float a = Mathf.Clamp01(1f - r); a = a * a * (3f - 2f * a);
                float kern = Mathf.Clamp01(1f - r * 1.3f) * (1f - v * 0.6f);
                var c = Color.Lerp(new Color(1f, 0.45f, 0.08f), new Color(1f, 0.95f, 0.6f), kern);
                px[y * w + x] = new Color(c.r, c.g, c.b, a);
            }
            flamme.SetPixels(px); flamme.Apply();
            return flamme;
        }

        /// <summary>Rauchsäule über einem Feuer: weiche graue Schwaden, die aufsteigen, größer werden, verwehen und verblassen.</summary>
        /// <summary>Ebene für großflächige Effekte (Rauch), die nur die Spielkamera zeichnet.</summary>
        public const int Effektebene = 29;

        public static ParticleSystem Rauch(Transform parent, Vector3 localPos, float staerke = 1f)
        {
            var go = new GameObject("Rauch");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.layer = Effektebene;                                           // Porträt-, Kachel- und Kartenkamera lassen den Rauch weg (dort erschien er als große Quadrate)
            var ps = go.AddComponent<ParticleSystem>();
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.material = Weich(new Color(0.62f, 0.62f, 0.64f, 1f), true);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            r.sortingFudge = -10f;
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.4f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.75f, 0.75f, 0.77f, 0.5f), new Color(0.55f, 0.55f, 0.58f, 0.5f));
            main.maxParticles = 120;
            var em = ps.emission; em.rateOverTime = 7f * staerke;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 6f; shape.radius = 0.06f;
            var sol = ps.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 3.2f));
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.55f, 0.15f), new GradientAlphaKey(0.3f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0.05f, 0.2f); vel.y = new ParticleSystem.MinMaxCurve(0.35f, 0.6f); vel.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.3f; noise.frequency = 0.35f; noise.scrollSpeed = 0.4f;
            return ps;
        }
    }
}
