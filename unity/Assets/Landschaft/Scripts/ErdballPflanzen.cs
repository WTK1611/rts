using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Landschaft
{
    /// <summary>
    /// Pflanzen im Flicken der Wanderkarte: je Feld (2,5 km) Sinnbilder nach der Zone, wie die Bäume der Wanderkarte.
    /// Mammutsteppe: Trockengras, Gras und Kräuter; Tundra: Zwergsträucher und Gras; Kiefern-Birken-Gebiete: Kiefern und Birken;
    /// Wald: Birken, Kiefern und Sträucher. Die Formen sind schlicht (Kegel, Krone, kleine Pyramiden) und liegen im Material
    /// des Bodens, so werden sie wie das Gelände beleuchtet. Ihre Farben wechseln mit der Jahreszeit (Herbstlaub, Schnee).
    /// Aus der Ferne (weiter als <see cref="FlickenNah"/> Erdradien) sind sie ausgeblendet, Taste V schaltet sie ab.
    /// </summary>
    public sealed partial class Erdball
    {
        [Header("Pflanzen im Flicken (Sinnbilder je Feld)")]
        [Tooltip("Pflanzen zeigen (Taste V)")] public bool Pflanzen = true;
        [Tooltip("Höhe eines Baums in Feldern (Sinnbild, nicht maßstäblich; ein Feld = 2,5 km)")] public float PflanzenGroesse = 1f;

        public const int KIEFER = 0, BIRKE = 1, BUSCH = 2, GRAS = 3, STEPPENGRAS = 4, KRAUT = 5, ARTEN = 6;
        public static readonly string[] PflanzenNamen = { "Kiefer", "Birke", "Zwergstrauch", "Gras", "Trockengras", "Kraut" };
        static readonly float[] artGroesse = { 1f, 0.9f, 0.45f, 0.35f, 0.4f, 0.3f };

        /// <summary>Farben je Art und Jahreszeit (Frühling, Sommer, Herbst, Winter), sRGB.</summary>
        static readonly Color[,] pflanzenFarbe =
        {
            { new Color(0.17f, 0.32f, 0.18f), new Color(0.15f, 0.30f, 0.16f), new Color(0.16f, 0.29f, 0.17f), new Color(0.52f, 0.60f, 0.58f) },   // Kiefer, im Winter verschneit
            { new Color(0.45f, 0.62f, 0.25f), new Color(0.32f, 0.50f, 0.19f), new Color(0.86f, 0.62f, 0.18f), new Color(0.56f, 0.52f, 0.47f) },   // Birke, im Winter kahl
            { new Color(0.40f, 0.47f, 0.24f), new Color(0.34f, 0.43f, 0.21f), new Color(0.68f, 0.30f, 0.14f), new Color(0.86f, 0.89f, 0.92f) },   // Zwergstrauch, Herbst rot
            { new Color(0.48f, 0.64f, 0.27f), new Color(0.52f, 0.60f, 0.28f), new Color(0.68f, 0.60f, 0.34f), new Color(0.88f, 0.90f, 0.93f) },   // Gras
            { new Color(0.64f, 0.64f, 0.36f), new Color(0.80f, 0.71f, 0.40f), new Color(0.74f, 0.61f, 0.38f), new Color(0.86f, 0.86f, 0.84f) },   // Trockengras
            { new Color(0.58f, 0.65f, 0.54f), new Color(0.62f, 0.68f, 0.55f), new Color(0.60f, 0.55f, 0.44f), new Color(0.87f, 0.89f, 0.91f) },   // Kraut (Beifuß, silbrig)
        };

        /// <summary>Erwartete Zahl je Art und Feld für eine Zone (Kiefer, Birke, Zwergstrauch, Gras, Trockengras, Kraut).</summary>
        public static float[] PflanzenDichte(int zone)
        {
            switch (zone)
            {
                case TUNDRA: return new[] { 0.01f, 0.03f, 0.6f, 0.5f, 0f, 0.1f };
                case STEPPE: return new[] { 0f, 0.01f, 0.05f, 0.4f, 0.8f, 0.25f };
                case TAIGA: return new[] { 1.0f, 0.5f, 0.2f, 0.25f, 0f, 0f };
                case WALD: return new[] { 0.7f, 1.2f, 0.4f, 0.15f, 0f, 0.1f };
                case KIES: return new[] { 0f, 0f, 0.04f, 0.03f, 0.12f, 0f };
                case GEBIRGE: return new[] { 0f, 0f, 0.08f, 0.1f, 0f, 0f };
                default: return null;   // Meer, See, Eis
            }
        }

        sealed class PflanzenTeil { public Mesh Mesh; public byte[] Art, Ton; public Color32[] Farbe; }
        readonly List<PflanzenTeil> pTeile = new List<PflanzenTeil>();
        readonly int[] pAnzahl = new int[ARTEN];
        GameObject pflanzenObjekt; int pJahreszeit = -1;

        public int PflanzenAnzahl { get; private set; }
        public int PflanzenDerArt(int art) => pAnzahl[art];
        public int PflanzenEcken { get; private set; }
        /// <summary>Sind die Pflanzen gerade zu sehen (nah genug und eingeschaltet)?</summary>
        public bool PflanzenSichtbar => pflanzenObjekt != null && pflanzenObjekt.activeSelf;

        /// <summary>Pflanzen auf die Felder setzen und je Block zu einem Mesh fassen (einmal beim Bauen, gleicher Zufall wie immer).</summary>
        void BaueFlickenPflanzen()
        {
            pTeile.Clear(); PflanzenAnzahl = 0; PflanzenEcken = 0; pJahreszeit = -1; pflanzenObjekt = null;
            for (int a = 0; a < ARTEN; a++) pAnzahl[a] = 0;
            if (fEcke == null) return;
            var halter = new GameObject("Flicken_Pflanzen") { hideFlags = HideFlags.DontSave };
            halter.transform.SetParent(gebaut, false); pflanzenObjekt = halter;
            const int BLOCK = 64;
            float feld = fKm / 6371f * Radius;
            var zufall = new System.Random(2112);
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>(); var art = new List<byte>(); var ton = new List<byte>();
            for (int bi = 0; bi < fh; bi += BLOCK)
                for (int bj = 0; bj < fw; bj += BLOCK)
                {
                    v.Clear(); n.Clear(); t.Clear(); art.Clear(); ton.Clear();
                    for (int i = bi; i < Mathf.Min(bi + BLOCK, fh); i++)
                        for (int j = bj; j < Mathf.Min(bj + BLOCK, fw); j++)
                        {
                            var d = PflanzenDichte(fZone[i * fw + j]);
                            if (d == null) continue;
                            for (int a = 0; a < ARTEN; a++)
                            {
                                int zahl = Mathf.FloorToInt(d[a]) + (zufall.NextDouble() < d[a] - Mathf.Floor(d[a]) ? 1 : 0);
                                for (int k = 0; k < zahl; k++)
                                {
                                    float x = j + 0.1f + 0.8f * (float)zufall.NextDouble(), z = i + 0.1f + 0.8f * (float)zufall.NextDouble();
                                    if (FlickenZone(x, z) == MEER) continue;
                                    FlickenGrad(x, z, out float b, out float l);
                                    var oben = Richtung(b, l);
                                    float h = PflanzenGroesse * artGroesse[a] * feld * (0.75f + 0.5f * (float)zufall.NextDouble());
                                    float w = (float)zufall.NextDouble() * Mathf.PI * 2f;
                                    byte schatten = (byte)(200 + zufall.Next(56));
                                    int vor = v.Count;
                                    Form(v, n, t, a, oben * (FeinRadius(x, z) - 0.05f * h), oben, w, h);
                                    for (int q = vor; q < v.Count; q++) { art.Add((byte)a); ton.Add(schatten); }
                                    pAnzahl[a]++; PflanzenAnzahl++;
                                }
                            }
                        }
                    if (v.Count == 0) continue;
                    var mesh = new Mesh { name = $"Erdball_Pflanzen_{bi}_{bj}", indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.DontSave };
                    mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetTriangles(t, 0); mesh.RecalculateBounds();
                    pTeile.Add(new PflanzenTeil { Mesh = mesh, Art = art.ToArray(), Ton = ton.ToArray(), Farbe = new Color32[v.Count] });
                    PflanzenEcken += v.Count;
                    Objekt(mesh.name, mesh, Boden, halter.transform);
                }
            FaerbePflanzen();
        }

        /// <summary>Sinnbild einer Pflanze: Kiefer Kegel (5 Seiten), Birke Krone (Doppelpyramide), sonst schmale oder breite dreiseitige Pyramiden.</summary>
        static void Form(List<Vector3> v, List<Vector3> n, List<int> t, int a, Vector3 fuss, Vector3 oben, float w, float h)
        {
            var e1 = Vector3.Cross(oben, Mathf.Abs(oben.y) < 0.9f ? Vector3.up : Vector3.right).normalized; var e2 = Vector3.Cross(oben, e1);
            System.Func<float, float, float, Vector3> P = (winkel, r, hoch) => fuss + oben * hoch + (e1 * Mathf.Cos(winkel + w) + e2 * Mathf.Sin(winkel + w)) * r;
            System.Action<Vector3, Vector3, Vector3> Drei = (p0, p1, p2) =>
            {
                var nn = Vector3.Cross(p1 - p0, p2 - p0);
                if (Vector3.Dot(nn, (p0 + p1 + p2) / 3f - (fuss + oben * h * 0.5f)) < 0f) { var tmp = p1; p1 = p2; p2 = tmp; nn = -nn; }
                nn = (nn.normalized + oben * 0.6f).normalized;   // etwas nach oben geneigt: Sinnbilder nicht zu dunkel
                int k = v.Count; v.Add(p0); v.Add(p1); v.Add(p2); n.Add(nn); n.Add(nn); n.Add(nn); t.Add(k); t.Add(k + 1); t.Add(k + 2);
            };
            if (a == KIEFER)
            {
                var spitze = fuss + oben * h;
                for (int s = 0; s < 5; s++) Drei(P(s * 1.2566f, 0.3f * h, 0.12f * h), P((s + 1) * 1.2566f, 0.3f * h, 0.12f * h), spitze);
            }
            else if (a == BIRKE)
            {
                Vector3 ob = fuss + oben * h, un = fuss + oben * 0.22f * h;
                for (int s = 0; s < 4; s++)
                {
                    Vector3 p0 = P(s * 1.5708f, 0.3f * h, 0.58f * h), p1 = P((s + 1) * 1.5708f, 0.3f * h, 0.58f * h);
                    Drei(p0, p1, ob); Drei(p1, p0, un);
                }
            }
            else
            {
                float r = a == BUSCH ? 0.55f : a == KRAUT ? 0.4f : 0.22f;   // Gräser schmal und hoch, Sträucher breit
                var spitze = fuss + oben * h;
                for (int s = 0; s < 3; s++) Drei(P(s * 2.0944f, r * h, 0f), P((s + 1) * 2.0944f, r * h, 0f), spitze);
            }
        }

        /// <summary>Farben der Jahreszeit setzen (läuft mit <see cref="Faerbe"/>).</summary>
        void FaerbePflanzen()
        {
            int jz = Mathf.Clamp(JahreszeitNord, 0, 3); pJahreszeit = jz;
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            var pal = new Color[ARTEN];
            for (int a = 0; a < ARTEN; a++) pal[a] = linear ? pflanzenFarbe[a, jz].linear : pflanzenFarbe[a, jz];
            foreach (var p in pTeile)
            {
                if (p.Mesh == null) continue;
                for (int i = 0; i < p.Farbe.Length; i++) p.Farbe[i] = pal[p.Art[i]] * (p.Ton[i] / 255f);
                p.Mesh.SetColors(p.Farbe);
            }
        }

        /// <summary>Aus der Nähe zeigen, aus der Ferne ausblenden; Farben bei neuer Jahreszeit.</summary>
        void ZeigePflanzen(float abstand)
        {
            if (pflanzenObjekt == null) return;
            bool an = Pflanzen && abstand < Radius * FlickenNah;
            if (pflanzenObjekt.activeSelf != an) pflanzenObjekt.SetActive(an);
            if (an && pJahreszeit != JahreszeitNord) FaerbePflanzen();
        }

        void RaeumePflanzen()
        {
            foreach (var p in pTeile) if (p.Mesh != null) DestroyImmediate(p.Mesh);
            pTeile.Clear(); pflanzenObjekt = null;
        }
    }
}
