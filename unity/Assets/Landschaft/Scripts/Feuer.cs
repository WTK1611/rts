using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Lagerfeuer: züngelnde Flammen (aufsteigende, schrumpfende Würfel von Gelb nach Rot), Funken, Rauch
    /// und ein flackerndes Punktlicht, das nachts das Lager erhellt. Die Flammenmeshes der Modelle pulsieren
    /// dazu leicht in der Größe.
    /// </summary>
    public sealed class Feuer : MonoBehaviour
    {
        [Tooltip("1 = Lagerfeuer, 0,3 = Fackel")] public float Staerke = 1f;
        public Transform Flammenmesh;
        public Color Lichtfarbe = new Color(1f, 0.62f, 0.25f);
        public float Reichweite = 7f, Helligkeit = 2.2f;

        Light licht; ParticleSystem flammen, funken, rauch; Vector3 meshGrund;
        float phase;

        void Start()
        {
            phase = Random.value * 10f;
            if (Flammenmesh != null) meshGrund = Flammenmesh.localScale;
            var lgo = new GameObject("Feuerlicht"); lgo.transform.SetParent(transform, false); lgo.transform.localPosition = Vector3.up * 0.5f;
            licht = lgo.AddComponent<Light>(); licht.type = LightType.Point; licht.color = Lichtfarbe; licht.range = Reichweite * Mathf.Sqrt(Staerke);
            licht.shadows = LightShadows.None;
            flammen = Flammensystem(); funken = Funkensystem();
            rauch = Partikel.Rauch(transform, Vector3.up * 0.45f, Staerke);
        }

        void Update()
        {
            float t = Time.time + phase;
            float flacker = 0.82f + 0.12f * Mathf.Sin(t * 11f) + 0.06f * Mathf.Sin(t * 27f + 1f) + 0.08f * Mathf.PerlinNoise(t * 4f, 0.3f);
            // Nachts wirkt das Feuer heller, tags geht es im Sonnenlicht fast unter
            float nacht = 1f;
            var tag = Tagesverlauf.Aktiv; if (tag != null) nacht = Mathf.Lerp(0.35f, 1f, 1f - tag.Tageslicht);
            if (licht != null) licht.intensity = Helligkeit * Staerke * flacker * nacht * 1.6f;
            if (Flammenmesh != null) Flammenmesh.localScale = new Vector3(meshGrund.x * (0.9f + 0.15f * flacker), meshGrund.y * (0.8f + 0.35f * flacker), meshGrund.z * (0.9f + 0.15f * flacker));
            var w = Wetter.Aktiv;
            if (w != null && flammen != null)
            {   // Wind legt die Flammen und Funken um
                var v = flammen.velocityOverLifetime; v.x = Zwei(w.Windrichtung.x * w.Windstaerke * 1.2f, 0.05f); v.z = Zwei(w.Windrichtung.z * w.Windstaerke * 1.2f, 0.05f);
                var f = funken.velocityOverLifetime; f.x = Zwei(w.Windrichtung.x * w.Windstaerke * 2.5f, 0.2f); f.z = Zwei(w.Windrichtung.z * w.Windstaerke * 2.5f, 0.2f);
                var rv = rauch.velocityOverLifetime; rv.x = Zwei(0.1f + w.Windrichtung.x * w.Windstaerke * 2.2f, 0.1f); rv.z = Zwei(w.Windrichtung.z * w.Windstaerke * 2.2f, 0.1f);
                rv.y = Zwei(Mathf.Lerp(0.5f, 0.25f, w.Windstaerke), 0.12f);
            }
        }

        /// <summary>Alle Geschwindigkeitskurven eines Systems müssen denselben Modus haben: hier immer „zwei Konstanten“.</summary>
        static ParticleSystem.MinMaxCurve Zwei(float mitte, float streu) => new ParticleSystem.MinMaxCurve(mitte - streu, mitte + streu);

        ParticleSystem Flammensystem()
        {
            var go = new GameObject("Flammen"); go.transform.SetParent(transform, false); go.transform.localPosition = Vector3.up * 0.12f;
            var ps = go.AddComponent<ParticleSystem>(); var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh; r.mesh = Partikel.Wuerfel(); r.material = Partikel.Material(new Color(1f, 0.85f, 0.35f));
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            var main = ps.main; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f); main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.13f); main.maxParticles = 200;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.9f, 0.4f), new Color(1f, 0.55f, 0.15f));
            main.startRotation3D = true; main.startRotationX = new ParticleSystem.MinMaxCurve(0f, 6.28f); main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            var em = ps.emission; em.rateOverTime = 70f * Staerke;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 12f; shape.radius = 0.16f * Mathf.Sqrt(Staerke);
            var sol = ps.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.1f));
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.95f, 0.6f), 0f), new GradientColorKey(new Color(1f, 0.5f, 0.1f), 0.5f), new GradientColorKey(new Color(0.6f, 0.12f, 0.02f), 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            col.color = g;
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World; vel.y = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.25f; noise.frequency = 1.5f; noise.scrollSpeed = 1.2f;
            return ps;
        }

        ParticleSystem Funkensystem()
        {
            var go = new GameObject("Funken"); go.transform.SetParent(transform, false); go.transform.localPosition = Vector3.up * 0.3f;
            var ps = go.AddComponent<ParticleSystem>(); var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh; r.mesh = Partikel.Wuerfel(); r.material = Partikel.Material(new Color(1f, 0.75f, 0.3f));
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            var main = ps.main; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.4f); main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.03f); main.maxParticles = 80;
            var em = ps.emission; em.rateOverTime = 7f * Staerke;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 18f; shape.radius = 0.1f;
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World; vel.y = new ParticleSystem.MinMaxCurve(0.5f, 1.5f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.6f; noise.frequency = 2f; noise.scrollSpeed = 2f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.85f, 0.4f), 0f), new GradientColorKey(new Color(0.9f, 0.3f, 0.05f), 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            return ps;
        }
    }
}
