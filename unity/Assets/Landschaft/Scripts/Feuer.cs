using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Lagerfeuer: züngelnde Flammen (weiche Flammenzungen von Weißgelb über Orange nach Rot), glühende Funken, Glut, Rauch
    /// und ein flackerndes Punktlicht, das nachts das Lager erhellt. Die Flammenmeshes der Modelle pulsieren
    /// dazu leicht in der Größe.
    /// </summary>
    public sealed class Feuer : MonoBehaviour
    {
        [Tooltip("1 = Lagerfeuer, 0,3 = Fackel")] public float Staerke = 1f;
        public Transform Flammenmesh;
        public Color Lichtfarbe = new Color(1f, 0.62f, 0.25f);
        [Tooltip("Lagerfeuer: erhellt deutlich mehr Raum als eine Fackel (Fackel: 5 m · √0,35 ≈ 3 m, Helligkeit 1,6)")] public float Reichweite = 12f, Helligkeit = 3.5f;
        [Range(0f, 1f), Tooltip("1 = Holz da, 0 = ausgegangen; das Feuer sinkt dann langsam zu Glut zusammen")] public float Brennstoff = 1f;

        /// <summary>Alle aktiven Feuer der Szene (Lagerfeuer und Fackeln), für Tiere, die das Feuer scheuen.</summary>
        public static readonly System.Collections.Generic.List<Feuer> Alle = new System.Collections.Generic.List<Feuer>();
        /// <summary>Brennt sichtbar (nicht zu Glut zusammengesunken).</summary>
        public bool Brennt => glut > 0.3f;
        /// <summary>Sofort aus (Lager eingepackt): keine Glut, kein Brennstoff.</summary>
        public void Loesche() { glut = 0f; Brennstoff = 0f; }

        void OnEnable() { Alle.Add(this); }
        void OnDisable() { Alle.Remove(this); }

        Light licht; ParticleSystem flammen, funken, rauch; Vector3 meshGrund;
        float phase, glut = 1f, flammenRate, rauchRate;

        void Start()
        {
            phase = Random.value * 10f;
            if (Flammenmesh != null)
            {   // Der feste Flammenkegel des Modells stört neben den Partikelflammen (nachts ein dunkler Kegel): aus
                meshGrund = Flammenmesh.localScale;
                foreach (var r in Flammenmesh.GetComponentsInChildren<Renderer>()) r.enabled = false;
            }
            var lgo = new GameObject("Feuerlicht"); lgo.transform.SetParent(transform, false); lgo.transform.localPosition = Vector3.up * 0.5f;
            licht = lgo.AddComponent<Light>(); licht.type = LightType.Point; licht.color = Lichtfarbe; licht.range = Reichweite * Mathf.Sqrt(Staerke);
            licht.shadows = LightShadows.None;
            flammen = Flammensystem(); funken = Funkensystem(); Glutsystem();
            rauch = Partikel.Rauch(transform, Vector3.up * (0.45f * Mathf.Sqrt(Staerke)), Staerke);
            flammenRate = flammen.emission.rateOverTime.constant; rauchRate = rauch.emission.rateOverTime.constant;
        }

        void Update()
        {
            float t = Time.time + phase;
            float flacker = 0.82f + 0.12f * Mathf.Sin(t * 11f) + 0.06f * Mathf.Sin(t * 27f + 1f) + 0.08f * Mathf.PerlinNoise(t * 4f, 0.3f);
            // Nachts wirkt das Feuer heller, tags geht es im Sonnenlicht fast unter
            float nacht = 1f;
            var tag = Tagesverlauf.Aktiv; if (tag != null) nacht = Mathf.Lerp(0.35f, 1f, 1f - tag.Tageslicht);
            // Ohne Holz sinkt das Feuer über eine halbe Minute zu Glut zusammen, mit Holz flammt es wieder auf
            glut = Mathf.MoveTowards(glut, Brennstoff, Time.deltaTime / (Brennstoff > glut ? 8f : 30f));
            if (licht != null) licht.intensity = Helligkeit * Staerke * flacker * nacht * 1.6f * Mathf.Lerp(0.12f, 1f, glut);
            if (flammen != null)
            {
                var fe = flammen.emission; fe.rateOverTime = flammenRate * Mathf.Lerp(0.04f, 1f, glut);
                var re = rauch.emission; re.rateOverTime = rauchRate * Mathf.Lerp(0.35f, 1f, glut);
                var ke = funken.emission; ke.enabled = glut > 0.3f;
            }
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
            var go = new GameObject("Flammen"); go.transform.SetParent(transform, false); go.transform.localPosition = Vector3.up * 0.08f;
            var ps = go.AddComponent<ParticleSystem>(); var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard; r.material = Partikel.Durchsichtig(Partikel.Flammentextur(), Color.white, false, false);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.sortingFudge = -5f;
            float k = Mathf.Sqrt(Staerke);
            var main = ps.main; main.simulationSpace = ParticleSystemSimulationSpace.World;
            float l = Mathf.Lerp(0.45f, 1f, k);                                       // kleine Feuer: kurze Flammen, die nicht davonschweben
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f * l, 0.8f * l); main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f * k, 1.0f * k);
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(0.16f * k, 0.26f * k); main.startSizeY = new ParticleSystem.MinMaxCurve(0.3f * k, 0.5f * k); main.startSizeZ = new ParticleSystem.MinMaxCurve(1f, 1f);
            main.startRotation = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
            main.maxParticles = 160;
            // Farbverlauf des Lebens: weißgelb → gelb → orange → rot, am Ende durchsichtig
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.7f, 0.95f), new Color(1f, 0.8f, 0.35f, 0.95f));
            var em = ps.emission; em.rateOverTime = 34f * Staerke;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 8f; shape.radius = 0.14f * k;
            var sol = ps.sizeOverLifetime; sol.enabled = true; sol.separateAxes = true;
            sol.x = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0.15f)));
            sol.y = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.35f)));
            sol.z = new ParticleSystem.MinMaxCurve(1f, 1f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, 1f, 0.85f), 0f), new GradientColorKey(new Color(1f, 0.85f, 0.25f), 0.3f), new GradientColorKey(new Color(1f, 0.45f, 0.05f), 0.65f), new GradientColorKey(new Color(0.75f, 0.1f, 0.02f), 1f) },
                      new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0.7f, 0.75f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = Zwei(0f, 0.05f); vel.y = Zwei(1.0f * k, 0.25f * k); vel.z = Zwei(0f, 0.05f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.18f; noise.frequency = 1.6f; noise.scrollSpeed = 1.5f; noise.positionAmount = 1f;
            return ps;
        }

        ParticleSystem Funkensystem()
        {
            var go = new GameObject("Funken"); go.transform.SetParent(transform, false); go.transform.localPosition = Vector3.up * 0.25f;
            var ps = go.AddComponent<ParticleSystem>(); var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch; r.lengthScale = 1.6f; r.velocityScale = 0.03f;
            r.material = Partikel.Durchsichtig(Partikel.WeicheScheibe(), Color.white, false, true);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.sortingFudge = -6f;
            var main = ps.main; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 2.2f); main.startSpeed = new ParticleSystem.MinMaxCurve(1.0f, 2.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.018f, 0.035f); main.maxParticles = 120; main.gravityModifier = 0.12f;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.6f) * 1.8f, new Color(1f, 0.7f, 0.25f) * 1.8f);   // > 1: Glühen im Bloom
            var em = ps.emission; em.rateOverTime = 9f * Staerke;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 2, 5, -1, 1.1f) });                                     // ab und zu ein Funkenschwarm
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 22f; shape.radius = 0.08f;
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = Zwei(0f, 0.2f); vel.y = Zwei(0.9f, 0.5f); vel.z = Zwei(0f, 0.2f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.7f; noise.frequency = 2.2f; noise.scrollSpeed = 2f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.95f, 0.65f), 0f), new GradientColorKey(new Color(1f, 0.6f, 0.15f), 0.45f), new GradientColorKey(new Color(0.85f, 0.2f, 0.03f), 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var sol = ps.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));
            return ps;
        }

        /// <summary>Glut am Boden: große, schwache, langsam pulsierende Lichtflecken in Orange.</summary>
        ParticleSystem Glutsystem()
        {
            var go = new GameObject("Glut"); go.transform.SetParent(transform, false); go.transform.localPosition = Vector3.up * 0.06f;
            var ps = go.AddComponent<ParticleSystem>(); var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.HorizontalBillboard; r.material = Partikel.Durchsichtig(Partikel.WeicheScheibe(), Color.white, false, true);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.sortingFudge = -4f;
            float k = Mathf.Sqrt(Staerke);
            var main = ps.main; main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 3f); main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.25f * k, 0.45f * k); main.maxParticles = 12;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.45f, 0.1f, 0.35f), new Color(1f, 0.25f, 0.04f, 0.3f));
            var em = ps.emission; em.rateOverTime = 3f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = 0.12f * k;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.4f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            return ps;
        }
    }
}
