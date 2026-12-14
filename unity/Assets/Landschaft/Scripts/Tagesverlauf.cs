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
        [Tooltip("Dauer eines Tages in Sekunden")] public float TagDauer = 480f;
        [Range(0f, 1f), Tooltip("0 = Mitternacht, 0,25 = Sonnenaufgang, 0,5 = Mittag, 0,75 = Sonnenuntergang")] public float Zeit = 0.4f;
        public bool Laufen = true;
        [Tooltip("Neigung der Sonnenbahn gegen die Senkrechte in Grad")] public float Bahnneigung = 25f;

        public Light Licht;
        public Transform SonneScheibe, MondScheibe;
        [Tooltip("Dunkle Scheibe vor dem Mond, seitlich versetzt: ergibt Sichel und Dreiviertelmond")] public Transform MondSchatten;
        public MeshRenderer MondSchattenRenderer;
        public float MondRadius = 7f;
        [Range(0f, 1f), Tooltip("0 Neumond, 0,25 zunehmender Halbmond, 0,5 Vollmond, 0,75 abnehmend")] public float Mondphase = 0.3f;
        [Tooltip("Tage je Mondumlauf")] public float Mondmonat = 29.5f;
        public MeshRenderer Himmel, Sterne;
        public Camera Kamera;
        public int Baender = 9;
        public Color Zenit = new Color(0.24f, 0.48f, 0.88f), Horizont = new Color(0.70f, 0.84f, 0.96f);
        public Color NachtZenit = new Color(0.03f, 0.04f, 0.10f), NachtHorizont = new Color(0.10f, 0.13f, 0.24f);
        public Color SonneHoch = new Color(1f, 0.95f, 0.84f), SonneTief = new Color(1f, 0.62f, 0.35f), Mondlicht = new Color(0.55f, 0.65f, 0.90f);
        [Header("Vom Wetter gesetzt")]
        [Tooltip("Sonnenlicht am Mittag (verspielte Palette: kräftig, mit klaren Facettenschatten)")] public float Sonnenstaerke = 1.9f;
        [Tooltip("Umgebungslicht am Tag: Himmel, Horizont, Boden. Bewusst gedämpft, damit die Facetten Schattierung zeigen")]
        public Color AmbientHimmel = new Color(0.46f, 0.60f, 0.80f), AmbientAequator = new Color(0.48f, 0.50f, 0.42f), AmbientBoden = new Color(0.24f, 0.28f, 0.17f);
        [Tooltip("Dunst bei klarem Himmel: Beginn und Ende in Metern")] public float NebelNah = 70f, NebelFern = 420f;
        [Range(0f, 1f), Tooltip("Bewölkung: Himmel grau, Licht gedämpft, Nebel")] public float Truebung = 0f;
        [Range(0f, 1f), Tooltip("Blitz: kurzes Aufhellen")] public float Blitz = 0f;

        public static Tagesverlauf Aktiv;
        /// <summary>Gezählte Spieltage seit dem Start (für Gräber und Meldungen).</summary>
        public int Tag;
        /// <summary>0 Nacht … 1 Tag (für Feuer, Leuchten).</summary>
        public float Tageslicht { get; private set; } = 1f;
        MaterialPropertyBlock block;
        void OnEnable() { Aktiv = this; }
        void OnDisable() { if (Aktiv == this) Aktiv = null; }
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), ColorId = Shader.PropertyToID("_Color");

        [Tooltip("Geografische Breite des Lagers in Grad; bestimmt Sonnenhöhe und Tageslänge je Jahreszeit")] public float Breitengrad = 48f;
        [Tooltip("Neigung der Erdachse in Grad (Deklination der Sonne im Hochsommer)")] public float Erdachse = 23.44f;

        /// <summary>Deklination der Sonne in Grad nach dem Jahresverlauf: 0 zum Frühlingsanfang, +23,4 im Hochsommer, −23,4 im Hochwinter.</summary>
        public float Deklination
        {
            get
            {
                var j = Jahresverlauf.Aktiv; float jahr = j != null ? (j.Jahreszeit + j.Fortschritt) / 4f : 0.25f;
                return Erdachse * Mathf.Sin(jahr * Mathf.PI * 2f);
            }
        }

        /// <summary>Richtung zur Sonne (Einheitsvektor) bei Tageszeit t, wie am Himmel über dem Breitengrad: Osten +x, Norden +z.
        /// Stundenwinkel H = (t − 0,5) · 2π, Deklination δ, Breite φ: Höhe sin e = sin φ sin δ + cos φ cos δ cos H.
        /// Im Winter bleibt die Sonne flach im Süden und der Tag kurz, im Sommer steht sie hoch und der Tag ist lang.</summary>
        public Vector3 Sonnenrichtung(float t)
        {
            float H = (t - 0.5f) * Mathf.PI * 2f, d = Deklination * Mathf.Deg2Rad, f = Breitengrad * Mathf.Deg2Rad;
            float ost = -Mathf.Cos(d) * Mathf.Sin(H);
            float nord = Mathf.Sin(d) * Mathf.Cos(f) - Mathf.Cos(d) * Mathf.Cos(H) * Mathf.Sin(f);
            float hoch = Mathf.Sin(d) * Mathf.Sin(f) + Mathf.Cos(d) * Mathf.Cos(H) * Mathf.Cos(f);
            return new Vector3(ost, hoch, nord).normalized;
        }

        /// <summary>Tageslänge in Stunden bei der aktuellen Deklination (Sonne über dem Horizont).</summary>
        public float Tageslaenge
        {
            get { float d = Deklination * Mathf.Deg2Rad, f = Breitengrad * Mathf.Deg2Rad; float c = Mathf.Clamp(-Mathf.Tan(f) * Mathf.Tan(d), -1f, 1f); return 24f * Mathf.Acos(c) / Mathf.PI; }
        }

        void Update()
        {
            if (Application.isPlaying && Laufen && TagDauer > 0f)
            {
                float neu = Zeit + Time.deltaTime / TagDauer;
                if (neu >= 1f) { neu -= 1f; Tag++; Mondphase = Mathf.Repeat(Mondphase + 1f / Mathf.Max(1f, Mondmonat), 1f); }   // Mondphase rückt je Tag weiter
                Zeit = neu;
            }
            Anwenden();
        }

        public void Anwenden()
        {
            var sonne = Sonnenrichtung(Zeit); var mond = -sonne;
            float tag = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.12f, 0.25f, sonne.y));            // 0 Nacht … 1 Tag
            Tageslicht = tag;
            float rot = Mathf.Exp(-Mathf.Abs(sonne.y) / 0.14f) * (1f - 0.8f * Truebung);                 // Dämmerungsglut (bei Wolken kaum)
            var glut = new Color(0.55f, 0.22f, 0.02f) * rot;
            float daempf = 1f - 0.65f * Truebung;

            if (Licht != null)
            {
                bool sonneOben = sonne.y > -0.04f;
                var richtung = sonneOben ? sonne : mond;
                Licht.transform.rotation = Quaternion.LookRotation(-richtung, Vector3.up);
                if (sonneOben)
                {
                    float hoch = Mathf.Clamp01(sonne.y / 0.5f);
                    Licht.color = Color.Lerp(SonneTief, SonneHoch, hoch);
                    Licht.intensity = Mathf.Lerp(0.15f, Sonnenstaerke, Mathf.Clamp01(Mathf.InverseLerp(-0.04f, 0.3f, sonne.y))) * daempf;
                }
                else
                {   // Mondlicht: schwach, mit der Phase (Vollmond am hellsten, Neumond fast nichts); bei Bewölkung weiter gedämpft
                    float voll = (1f - Mathf.Cos(Mondphase * Mathf.PI * 2f)) * 0.5f;
                    Licht.color = Mondlicht; Licht.intensity = Mathf.Lerp(0.004f, 0.035f, voll) * Mathf.Clamp01(mond.y / 0.3f + 0.2f) * daempf;
                }
                if (Blitz > 0f) { Licht.intensity += 3f * Blitz; Licht.color = Color.Lerp(Licht.color, new Color(0.85f, 0.9f, 1f), Blitz); }
            }
            if (SonneScheibe != null) { SonneScheibe.localPosition = sonne * 205f; SonneScheibe.rotation = Quaternion.LookRotation(sonne); SonneScheibe.gameObject.SetActive(sonne.y > -0.1f); }
            if (MondScheibe != null) { MondScheibe.localPosition = mond * 205f; MondScheibe.rotation = Quaternion.LookRotation(mond); MondScheibe.gameObject.SetActive(mond.y > -0.1f); }
            if (Sterne != null) Sterne.enabled = tag < 0.35f && Truebung < 0.5f;
            if (SonneScheibe != null && SonneScheibe.gameObject.activeSelf) SonneScheibe.gameObject.SetActive(Truebung < 0.7f);
            if (MondScheibe != null && MondScheibe.gameObject.activeSelf) MondScheibe.gameObject.SetActive(Truebung < 0.7f);

            Color[] bandFarben = null;
            var zenit = Color.Lerp(NachtZenit, Zenit, tag); var horizont = Color.Lerp(NachtHorizont, Horizont, tag) + glut * 0.8f;
            // Bewölkung: Himmel ins Graue, nachts ins Schwarzgraue
            var grauZ = Color.Lerp(new Color(0.07f, 0.08f, 0.10f), new Color(0.42f, 0.45f, 0.50f), tag);
            var grauH = Color.Lerp(new Color(0.12f, 0.13f, 0.15f), new Color(0.62f, 0.64f, 0.68f), tag);
            zenit = Color.Lerp(zenit, grauZ, Truebung); horizont = Color.Lerp(horizont, grauH, Truebung);
            if (Blitz > 0f) { zenit = Color.Lerp(zenit, Color.white, Blitz * 0.7f); horizont = Color.Lerp(horizont, Color.white, Blitz * 0.7f); }
            if (Himmel != null)
            {
                if (block == null) block = new MaterialPropertyBlock();
                int n = Mathf.Min(Himmel.sharedMaterials.Length, Baender * 2);
                bandFarben = new Color[Baender];
                for (int i = 0; i < n; i++)
                {
                    int b = i / 2, s = i % 2;
                    float t = Mathf.Pow(b / (float)Mathf.Max(1, Baender - 1), 0.8f);
                    var c = Color.Lerp(horizont, zenit, t) + glut * (1f - t) * 0.6f;
                    c *= s == 0 ? 1f : 0.96f; c.a = 1f;
                    if (s == 0) bandFarben[b] = c;
                    block.Clear(); block.SetColor(BaseColor, c); block.SetColor(ColorId, c);
                    Himmel.SetPropertyBlock(block, i);
                }
            }
            // Mondphase: dunkle Scheibe in Himmelsfarbe seitlich vor dem Mond; sichtbar bleibt eine Sichel oder ein Dreiviertelmond
            if (MondSchatten != null)
            {
                float f = (1f - Mathf.Cos(Mondphase * Mathf.PI * 2f)) * 0.5f;             // beleuchteter Anteil 0 … 1
                float seiteM = Mondphase < 0.5f ? -1f : 1f;                                   // zunehmend: rechts hell
                MondSchatten.localPosition = new Vector3(seiteM * 2f * MondRadius * f, 0f, -0.6f);
                MondSchatten.gameObject.SetActive(f < 0.985f);
                if (MondSchattenRenderer != null)
                {
                    Color c;
                    if (bandFarben != null) { float el = Mathf.Asin(Mathf.Clamp(mond.y, -1f, 1f)) * Mathf.Rad2Deg; int b = Mathf.Clamp(Mathf.FloorToInt((el + 12f) / (102f / Baender)), 0, Baender - 1); c = bandFarben[b]; }
                    else c = horizont;
                    if (block == null) block = new MaterialPropertyBlock();
                    block.Clear(); block.SetColor(BaseColor, c); block.SetColor(ColorId, c); MondSchattenRenderer.SetPropertyBlock(block);
                }
            }
            // Nachts ist es ohne eigenes Licht sehr dunkel: nur Mond und Sterne, bei Wolken noch weniger; das Lagerfeuer bleibt die einzige Lichtquelle
            float mondschein = (1f - Mathf.Cos(Mondphase * Mathf.PI * 2f)) * 0.5f * Mathf.Clamp01(mond.y / 0.3f + 0.2f);
            // sehr dunkel: nur Schemen der Umgebung, Vollmond hebt es auf knapp das Doppelte
            Color nachtZ = new Color(0.004f, 0.005f, 0.012f) * (0.5f + 0.9f * mondschein), nachtH = new Color(0.004f, 0.005f, 0.009f) * (0.5f + 0.9f * mondschein), nachtB = new Color(0.002f, 0.002f, 0.003f);
            float truebNacht = Truebung * Mathf.Lerp(0.3f, 1f, tag);                                   // Wolken hellen die Nacht nicht auf
            RenderSettings.ambientSkyColor = Color.Lerp(Color.Lerp(nachtZ, AmbientHimmel, tag), grauZ * 1.2f, truebNacht) * Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(tag + 1f - Truebung)) + Color.white * Blitz * 0.5f;
            RenderSettings.ambientEquatorColor = Color.Lerp(Color.Lerp(nachtH, AmbientAequator, tag) + glut * 0.3f, grauH * 0.9f, truebNacht) * Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(tag + 1f - Truebung));
            RenderSettings.ambientGroundColor = Color.Lerp(nachtB, AmbientBoden, tag) * (1f - 0.4f * Truebung);
            // Nebel bei Bewölkung und Regen: Ferne verschwimmt in der Horizontfarbe
            // immer ein leichter Dunst (Luftperspektive), bei Wolken und Regen dichter; die Kuppel bleibt dank eigenem Shader nebelfrei
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = horizont;
            // von hoch oben (Zoomkette, Mausrad weit heraus) bleibt der Boden unter der Kamera sichtbar: der Nebel rückt mit der Höhe hinaus
            float ueber = Kamera != null ? Mathf.Max(0f, Kamera.transform.position.y - 12f) : 0f;
            RenderSettings.fogStartDistance = Mathf.Lerp(NebelNah, 8f, Truebung) + ueber * 0.8f; RenderSettings.fogEndDistance = Mathf.Lerp(NebelFern, 60f, Truebung) + ueber * 1.4f;
            if (Kamera != null) Kamera.backgroundColor = horizont;
        }
    }
}
