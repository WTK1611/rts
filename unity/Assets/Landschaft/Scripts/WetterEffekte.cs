using System;
using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Jahreszeiten-Partikel um den Kamerafokus (Plan Abschnitt 11): Blütenblätter im Frühling,
    /// fallendes Laub im Herbst, Schneeflocken im Winter. Keine Modelle, nur ein Partikelsystem
    /// mit kleinen Würfeln, das der Kamera folgt. Eigenständig: Jahreszeit (0 Frühling, 1 Sommer,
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
            psr.mesh = Wuerfel();
            psr.material = Partikel.Material(Color.white);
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
                case 3:   // Schnee: langsam, dicht
                    em.rateOverTime = 260f; main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.06f);
                    main.startColor = new Color(0.96f, 0.98f, 1f);
                    vel.x = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f); vel.y = new ParticleSystem.MinMaxCurve(-1.6f, -1.0f); vel.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
                    ps.Play(); break;
                case 2:   // Laub: rot-gold, taumelnd
                    em.rateOverTime = 40f; main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.14f);
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.95f, 0.55f, 0.15f), new Color(0.80f, 0.22f, 0.12f));
                    vel.x = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f); vel.y = new ParticleSystem.MinMaxCurve(-1.4f, -0.8f); vel.z = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f);
                    ps.Play(); break;
                case 0:   // Blütenblätter: rosa-weiß, wenige
                    em.rateOverTime = 18f; main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.07f);
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.80f, 0.88f), new Color(1f, 0.95f, 0.97f));
                    vel.x = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f); vel.y = new ParticleSystem.MinMaxCurve(-0.9f, -0.5f); vel.z = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f);
                    ps.Play(); break;
                default:
                    ps.Stop(); break;
            }
        }

        static Mesh wuerfel;
        static Mesh Wuerfel()
        {
            if (wuerfel != null) return wuerfel;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wuerfel = go.GetComponent<MeshFilter>().sharedMesh;
            Destroy(go);
            return wuerfel;
        }
    }

    /// <summary>Gemeinsame Partikel-Hilfen: schlichte Farb-Materialien für Mesh-Partikel (URP oder Standard).</summary>
    public static class Partikel
    {
        public static Material Material(Color c)
        {
            var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Universal Render Pipeline/Lit")
                     ?? Shader.Find("Unlit/Color") ?? Shader.Find("Standard");
            var m = new Material(sh) { color = c };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            return m;
        }

        /// <summary>Rauchsäule über einem Feuer: aufsteigende, größer werdende, verblassende Würfel.</summary>
        public static ParticleSystem Rauch(Transform parent, Vector3 localPos, float staerke = 1f)
        {
            var go = new GameObject("Rauch");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var ps = go.AddComponent<ParticleSystem>();
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube); r.mesh = cube.GetComponent<MeshFilter>().sharedMesh; UnityEngine.Object.Destroy(cube);
            r.material = Material(new Color(0.55f, 0.55f, 0.58f));
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.14f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.6f, 0.6f, 0.62f, 0.8f), new Color(0.4f, 0.4f, 0.42f, 0.8f));
            main.maxParticles = 60;
            var em = ps.emission; em.rateOverTime = 9f * staerke;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 8f; shape.radius = 0.08f;
            var sol = ps.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.6f));
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.5f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0.1f, 0.3f); vel.y = new ParticleSystem.MinMaxCurve(0.4f, 0.7f); vel.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.25f; noise.frequency = 0.4f;
            return ps;
        }
    }
}
