using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Tag und Nacht: die Sonne wandert in einem geneigten Bogen über den Himmel, nachts übernimmt der Mond
    /// gegenüber. Das Richtungslicht folgt dem Gestirn über dem Horizont; Sonnen- und Mondscheibe sitzen an
    /// der Himmelskuppel; die Kuppelbänder, das Umgebungslicht und die Hintergrundfarbe wechseln mit der
    /// Tageszeit (Morgen- und Abendrot am Horizont, nachts dunkelblau mit Sternen).
    /// </summary>
    [ExecuteAlways]
    public sealed class Tagesverlauf : MonoBehaviour
    {
        [Tooltip("Dauer eines Tages in Sekunden")] public float TagDauer = 120f;
        [Range(0f, 1f), Tooltip("0 = Mitternacht, 0,25 = Sonnenaufgang, 0,5 = Mittag, 0,75 = Sonnenuntergang")] public float Zeit = 0.4f;
        public bool Laufen = true;
        [Tooltip("Neigung der Sonnenbahn gegen die Senkrechte in Grad")] public float Bahnneigung = 25f;

        public Light Licht;
        public Transform SonneScheibe, MondScheibe;
        public MeshRenderer Himmel, Sterne;
        public Camera Kamera;
        public int Baender = 9;
        public Color Zenit = new Color(0.30f, 0.52f, 0.88f), Horizont = new Color(0.80f, 0.87f, 0.95f);
        public Color NachtZenit = new Color(0.03f, 0.04f, 0.10f), NachtHorizont = new Color(0.10f, 0.13f, 0.24f);
        public Color SonneHoch = new Color(1f, 0.96f, 0.88f), SonneTief = new Color(1f, 0.62f, 0.35f), Mondlicht = new Color(0.55f, 0.65f, 0.90f);

        MaterialPropertyBlock block;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), ColorId = Shader.PropertyToID("_Color");

        /// <summary>Richtung zur Sonne (Einheitsvektor) bei Tageszeit t.</summary>
        public Vector3 Sonnenrichtung(float t)
        {
            float th = (t - 0.25f) * Mathf.PI * 2f, n = Bahnneigung * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(th), Mathf.Sin(th) * Mathf.Cos(n), -Mathf.Sin(th) * Mathf.Sin(n)).normalized;
        }

        void Update()
        {
            if (Application.isPlaying && Laufen && TagDauer > 0f) Zeit = Mathf.Repeat(Zeit + Time.deltaTime / TagDauer, 1f);
            Anwenden();
        }

        public void Anwenden()
        {
            var sonne = Sonnenrichtung(Zeit); var mond = -sonne;
            float tag = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.12f, 0.25f, sonne.y));            // 0 Nacht … 1 Tag
            float rot = Mathf.Exp(-Mathf.Abs(sonne.y) / 0.14f);                                         // Dämmerungsglut
            var glut = new Color(0.55f, 0.22f, 0.02f) * rot;

            if (Licht != null)
            {
                bool sonneOben = sonne.y > -0.04f;
                var richtung = sonneOben ? sonne : mond;
                Licht.transform.rotation = Quaternion.LookRotation(-richtung, Vector3.up);
                if (sonneOben)
                {
                    float hoch = Mathf.Clamp01(sonne.y / 0.5f);
                    Licht.color = Color.Lerp(SonneTief, SonneHoch, hoch);
                    Licht.intensity = Mathf.Lerp(0.15f, 1.4f, Mathf.Clamp01(Mathf.InverseLerp(-0.04f, 0.3f, sonne.y)));
                }
                else { Licht.color = Mondlicht; Licht.intensity = 0.22f * Mathf.Clamp01(mond.y / 0.3f + 0.2f); }
            }
            if (SonneScheibe != null) { SonneScheibe.localPosition = sonne * 205f; SonneScheibe.rotation = Quaternion.LookRotation(sonne); SonneScheibe.gameObject.SetActive(sonne.y > -0.1f); }
            if (MondScheibe != null) { MondScheibe.localPosition = mond * 205f; MondScheibe.rotation = Quaternion.LookRotation(mond); MondScheibe.gameObject.SetActive(mond.y > -0.1f); }
            if (Sterne != null) Sterne.enabled = tag < 0.35f;

            var zenit = Color.Lerp(NachtZenit, Zenit, tag); var horizont = Color.Lerp(NachtHorizont, Horizont, tag) + glut * 0.8f;
            if (Himmel != null)
            {
                if (block == null) block = new MaterialPropertyBlock();
                int n = Mathf.Min(Himmel.sharedMaterials.Length, Baender * 2);
                for (int i = 0; i < n; i++)
                {
                    int b = i / 2, s = i % 2;
                    float t = Mathf.Pow(b / (float)Mathf.Max(1, Baender - 1), 0.8f);
                    var c = Color.Lerp(horizont, zenit, t) + glut * (1f - t) * 0.6f;
                    c *= s == 0 ? 1f : 0.96f; c.a = 1f;
                    block.Clear(); block.SetColor(BaseColor, c); block.SetColor(ColorId, c);
                    Himmel.SetPropertyBlock(block, i);
                }
            }
            RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.08f, 0.10f, 0.18f), new Color(0.55f, 0.70f, 0.90f), tag);
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.10f, 0.11f, 0.15f), new Color(0.55f, 0.58f, 0.50f), tag) + glut * 0.3f;
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.05f, 0.06f, 0.07f), new Color(0.30f, 0.35f, 0.22f), tag);
            if (Kamera != null) Kamera.backgroundColor = horizont;
        }
    }
}
