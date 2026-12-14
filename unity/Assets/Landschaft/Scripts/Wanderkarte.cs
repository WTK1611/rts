using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;

namespace Landschaft
{
    /// <summary>
    /// Wanderkarte Frankreich vor 21 000 Jahren: eine Einheit = 2,5 km = eine Bodenplatte, 640 × 700 Felder (1600 × 1750 km, Atlantik hinter der Schelfkante, Biskaya und Keltische Ebene bis Alpen, Pyrenäen bis Schottland und Jütland).
    /// Daten aus Tools/Erde/wanderkarte.py (ETOPO 2022, Meer 120 m tiefer, Gletscher, Zonen, Flüsse, Fundorte).
    /// Baut beim Laden Gelände (Vierecke mit den Farben der Bodenplatten je Zone, Jahreszeit und Stufe), Meer, Flüsse,
    /// Bäume (Low-Poly-Modelle der Jahreszeit, zu Blöcken zusammengefasst), Namen und Fundorte. Gebautes wird nicht gespeichert.
    /// Lokale Koordinaten: x nach Osten, z nach Norden, (0, 0) ist die Südwestecke; der heutige Meeresspiegel −120 m liegt bei y = 0.
    /// Das Objekt bleibt im Ursprung und ungedreht.
    /// </summary>
    [ExecuteAlways]
    public sealed class Wanderkarte : MonoBehaviour
    {
        public const float MEER = -120f;
        public const int MEERZ = 0, SEE = 1, EIS = 2, KIES = 3, TUNDRA = 4, STEPPE = 5, TAIGA = 6, WALD = 7, GEBIRGE = 12;
        public static readonly string[] ZonenNamen = { "Meer", "See", "Gletscher", "Schotterebene vor dem Eis", "Tundra", "Mammutsteppe",
            "Kiefern und Birken", "Wald", "Savanne", "Halbwüste", "Wüste", "Regenwald", "Fels und Gebirge", "Trockenwald" };

        [Tooltip("Wanderkarte_Frankreich.bytes")] public TextAsset Daten;
        [Tooltip("Wanderkarte_Frankreich.json")] public TextAsset Info;
        [Tooltip("km je Einheit (eine Bodenplatte)")] public float Km = 2.5f;
        [Tooltip("Höhen überhöht, damit Gebirge und Täler zu sehen sind")] public float Ueberhoehung = 5f;
        public Material Boden, Meer, Fluss, Markierung, Stein;
        [Tooltip("Heutige Küste als feine helle Linie (Taste K); leer = keine")] public Material KuestenLinie;
        [Tooltip("Heutige Küste zeigen (Taste K)")] public bool HeutigeKueste = true;
        [Tooltip("Farben je Zone, Jahreszeit und Stufe wie beim Erdball: [Zone·12 + Jahreszeit·3 + Stufe]")] public Color[] Farben;
        [Tooltip("Nadelbaum je Jahreszeit (Frühling, Sommer, Herbst, Winter)")] public GameObject[] Nadelbaum = new GameObject[4];
        [Tooltip("Laubbaum (Birke) je Jahreszeit")] public GameObject[] Laubbaum = new GameObject[4];
        [Tooltip("Höhe eines Baums auf der Karte in Einheiten (Sinnbild, nicht maßstäblich)")] public float Baumhoehe = 0.9f;
        public bool Beschriftung = true;
        [Tooltip("Zweite Ebene: Orte der jüngeren Steinzeit statt der Fundorte der Eiszeit")] public bool Jungsteinzeit;

        public static Wanderkarte Aktiv;

        [Serializable] public class Ort { public string art, name, fund; public float x, z; public int alter; [NonSerialized] public Transform Schild; }
        [Serializable] class Lauf { public float breite; public float[] p; }
        [Serializable] public class Startpunkt { public string name; public float x, z; }
        [Serializable] class Inhalt { public int breite, hoehe; public float km, lon0, lat0, meer; public Startpunkt start; public Lauf[] fluesse, kueste; public Ort[] namen; public Ort[] orte; }

        public int Breite { get; private set; }
        public int Tiefe { get; private set; }
        public float Lon0 { get; private set; }
        public float Lat0 { get; private set; }
        public Startpunkt Start { get; private set; }
        /// <summary>Namen (Gebirge, Land, Fluss, Meer, Eis) und Fundorte (Menschen, Jungsteinzeit).</summary>
        public readonly List<Ort> Orte = new List<Ort>();
        public int AnzahlFluesse => laeufe?.Length ?? 0;
        public int AnzahlBaeume { get; private set; }
        public bool Geladen => ecke != null;

        short[] ecke; byte[] zone, stufe;
        Lauf[] laeufe;
        Transform gebaut, baumTeil;
        class Teil { public Mesh Mesh; public Color32[] Farbe; public byte[] Zone, Stufe; }
        readonly List<Teil> teile = new List<Teil>();
        int angewandt = -1, baumJahreszeit = -1;

        void OnEnable() { Aktiv = this; Spielkamera.Bodenhoehe = OberflaecheBei; Baue(); }
        void OnDisable() { if (Aktiv == this) { Aktiv = null; Spielkamera.Bodenhoehe = null; } Abbauen(); }

        // ================================================================== Daten
        /// <summary>Liest Höhen, Zonen und die Liste der Flüsse, Namen und Fundorte (ohne etwas zu bauen).</summary>
        public void Lade(bool neu = false)
        {
            if (Daten == null || Info == null || (ecke != null && !neu)) return;
            LeseRaster(Daten.bytes, out int w, out int h, out ecke, out zone, out stufe);
            Breite = w; Tiefe = h;
            var inh = JsonUtility.FromJson<Inhalt>(Info.text);
            Lon0 = inh.lon0; Lat0 = inh.lat0; Km = inh.km > 0 ? inh.km : Km; Start = inh.start; laeufe = inh.fluesse; kuestenLaeufe = inh.kueste;
            Orte.Clear();
            if (inh.namen != null) Orte.AddRange(inh.namen);
            if (inh.orte != null) Orte.AddRange(inh.orte);
        }

        /// <summary>Liest Wanderkarte_*.bytes (gzip): Breite, Tiefe (int32), Eckhöhen in m (int16, (w+1)·(h+1)), Zone und Stufe je Feld.
        /// Auch der Erdball liest so die Wanderkarte als feinen Flicken.</summary>
        public static void LeseRaster(byte[] gzip, out int w, out int h, out short[] ecke, out byte[] zone, out byte[] stufe)
        {
            using (var ms = new MemoryStream(gzip))
            using (var gz = new GZipStream(ms, CompressionMode.Decompress))
            using (var aus = new MemoryStream())
            {
                gz.CopyTo(aus);
                var b = aus.ToArray();
                w = BitConverter.ToInt32(b, 0); h = BitConverter.ToInt32(b, 4); int o = 8;
                ecke = new short[(w + 1) * (h + 1)];
                Buffer.BlockCopy(b, o, ecke, 0, ecke.Length * 2); o += ecke.Length * 2;
                zone = new byte[w * h]; Buffer.BlockCopy(b, o, zone, 0, zone.Length); o += zone.Length;
                stufe = new byte[w * h]; Buffer.BlockCopy(b, o, stufe, 0, stufe.Length);
            }
        }

        /// <summary>Höhe in m über dem heutigen Meer (Gletscher: Eisoberfläche), genau wie das Gelände-Mesh zerlegt.</summary>
        public float HoeheM(float x, float z)
        {
            if (ecke == null) Lade();
            if (ecke == null) return 0f;
            x = Mathf.Clamp(x, 0f, Breite - 1e-3f); z = Mathf.Clamp(z, 0f, Tiefe - 1e-3f);
            int j = (int)x, i = (int)z; float u = x - j, v = z - i;
            int w = Breite + 1;
            float a = ecke[i * w + j], b = ecke[i * w + j + 1], c = ecke[(i + 1) * w + j + 1], d = ecke[(i + 1) * w + j];
            return v > u ? a + (c - d) * u + (d - a) * v : a + (b - a) * u + (c - b) * v;   // Dreiecke a-d-c und a-c-b
        }

        /// <summary>m über dem heutigen Meer → Einheiten über dem Meer der Eiszeit (überhöht).</summary>
        public float Y(float meter) => (meter - MEER) / (Km * 1000f) * Ueberhoehung;
        public float HoeheBei(float x, float z) => Y(HoeheM(x, z));
        /// <summary>Boden oder Wasserspiegel (für die Kamera).</summary>
        public float OberflaecheBei(Vector3 p) => Mathf.Max(HoeheBei(p.x, p.z), 0f);

        public int ZoneBei(float x, float z)
        {
            if (zone == null) Lade();
            int j = Mathf.Clamp((int)x, 0, Breite - 1), i = Mathf.Clamp((int)z, 0, Tiefe - 1);
            return zone[i * Breite + j];
        }
        public int ZoneFeld(int j, int i) => zone[i * Breite + j];
        public bool Begehbar(int j, int i) => j >= 0 && i >= 0 && j < Breite && i < Tiefe && zone[i * Breite + j] != MEERZ && zone[i * Breite + j] != EIS && zone[i * Breite + j] != SEE;
        public bool IstLand(float x, float z) => ZoneBei(x, z) != MEERZ;

        public float BreiteBei(float z) => Lat0 + z * Km / 110.6f;
        public Vector2 LaengeBreite(float x, float z) { float la = BreiteBei(z); return new Vector2(Lon0 + (x - Breite / 2f) * Km / (111.32f * Mathf.Cos(la * Mathf.Deg2Rad)), la); }
        /// <summary>Länge, Breite (Grad) → Punkt auf der Karte (y = Boden).</summary>
        public Vector3 Punkt(float laenge, float breite)
        {
            if (ecke == null) Lade();
            float x = Breite / 2f + (laenge - Lon0) * 111.32f * Mathf.Cos(breite * Mathf.Deg2Rad) / Km, z = (breite - Lat0) * 110.6f / Km;
            return new Vector3(x, HoeheBei(x, z), z);
        }
        public float AbstandKm(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z)) * Km;

        public static int JahreszeitJetzt()
        {
            var j = Jahresverlauf.Aktiv != null ? Jahresverlauf.Aktiv : FindFirstObjectByType<Jahresverlauf>();
            return j != null ? j.Jahreszeit : 1;
        }

        // ================================================================== Bauen
        void Abbauen()
        {
            foreach (var t in teile) if (t.Mesh != null) DestroyImmediate(t.Mesh);
            teile.Clear();
            if (gebaut != null) DestroyImmediate(gebaut.gameObject);
            var alt = transform.Find("Gebaut"); if (alt != null) DestroyImmediate(alt.gameObject);
            gebaut = null; baumTeil = null; angewandt = -1; baumJahreszeit = -1;
        }

        public void Baue()
        {
            Abbauen();
            Lade(true);
            if (ecke == null) return;
            gebaut = new GameObject("Gebaut") { hideFlags = HideFlags.DontSave }.transform;
            gebaut.SetParent(transform, false);
            BaueGelaende();
            BaueMeer();
            BaueFluesse();
            BaueKueste();
            BaueOrte();
            Faerbe();
            BaueBaeume(JahreszeitJetzt());
            ZeigeEbenen();
        }

        GameObject Objekt(string name, Mesh mesh, Material mat, Transform eltern = null, bool schatten = false)
        {
            var go = new GameObject(name) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(eltern != null ? eltern : gebaut, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
            mr.shadowCastingMode = schatten ? ShadowCastingMode.On : ShadowCastingMode.Off; mr.receiveShadows = true;
            return go;
        }

        const int BLOCK = 64;
        void BaueGelaende()
        {
            var eltern = new GameObject("Gelaende") { hideFlags = HideFlags.DontSave }.transform; eltern.SetParent(gebaut, false);
            int w = Breite + 1;
            for (int bi = 0; bi < Tiefe; bi += BLOCK)
                for (int bj = 0; bj < Breite; bj += BLOCK)
                {
                    int ni = Mathf.Min(BLOCK, Tiefe - bi), nj = Mathf.Min(BLOCK, Breite - bj);
                    var v = new List<Vector3>(ni * nj * 4); var t = new List<int>(ni * nj * 6);
                    var zl = new List<byte>(ni * nj * 4); var sl = new List<byte>(ni * nj * 4);
                    for (int i = bi; i < bi + ni; i++)
                        for (int j = bj; j < bj + nj; j++)
                        {
                            int k = v.Count;
                            v.Add(new Vector3(j, Y(ecke[i * w + j]), i));
                            v.Add(new Vector3(j, Y(ecke[(i + 1) * w + j]), i + 1));
                            v.Add(new Vector3(j + 1, Y(ecke[(i + 1) * w + j + 1]), i + 1));
                            v.Add(new Vector3(j + 1, Y(ecke[i * w + j + 1]), i));
                            t.Add(k); t.Add(k + 1); t.Add(k + 2); t.Add(k); t.Add(k + 2); t.Add(k + 3);
                            byte zz = zone[i * Breite + j], ss = stufe[i * Breite + j];
                            for (int q = 0; q < 4; q++) { zl.Add(zz); sl.Add(ss); }
                        }
                    var mesh = new Mesh { name = $"Wanderkarte_{bi}_{bj}", hideFlags = HideFlags.DontSave };
                    mesh.SetVertices(v); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
                    teile.Add(new Teil { Mesh = mesh, Farbe = new Color32[v.Count], Zone = zl.ToArray(), Stufe = sl.ToArray() });
                    Objekt(mesh.name, mesh, Boden, eltern);
                }
        }

        void BaueMeer()
        {
            if (Meer == null) return;
            const float rand = 400f;
            var mesh = new Mesh { name = "Meer", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(new List<Vector3> { new Vector3(-rand, 0, -rand), new Vector3(-rand, 0, Tiefe + rand), new Vector3(Breite + rand, 0, Tiefe + rand), new Vector3(Breite + rand, 0, -rand) });
            mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            teile.Add(new Teil { Mesh = mesh });
            Objekt("Meer", mesh, Meer);
        }

        void BaueFluesse()
        {
            if (Fluss == null || laeufe == null) return;
            var v = new List<Vector3>(); var t = new List<int>();
            foreach (var l in laeufe)
            {
                var p = new List<Vector2>();
                for (int i = 0; i + 1 < l.p.Length; i += 2) p.Add(new Vector2(l.p[i], l.p[i + 1]));
                // gleichmäßig nachsetzen, damit das Band dem Gelände folgt
                var q = new List<Vector2> { p[0] };
                for (int i = 1; i < p.Count; i++)
                {
                    float d = Vector2.Distance(p[i - 1], p[i]); int n = Mathf.Max(1, Mathf.CeilToInt(d / 0.4f));
                    for (int s = 1; s <= n; s++) q.Add(Vector2.Lerp(p[i - 1], p[i], s / (float)n));
                }
                float halb = l.breite * 0.5f; int start = -1;
                for (int i = 0; i < q.Count; i++)
                {
                    var r = (i + 1 < q.Count ? q[i + 1] - q[i] : q[i] - q[i - 1]); if (i > 0 && i + 1 < q.Count) r = q[i + 1] - q[i - 1];
                    var n = new Vector2(-r.y, r.x).normalized * halb;
                    bool nass = ZoneBei(q[i].x, q[i].y) == MEERZ;
                    if (nass) { start = -1; continue; }
                    var a = q[i] + n; var b = q[i] - n;
                    float ya = Mathf.Max(HoeheBei(a.x, a.y), HoeheBei(q[i].x, q[i].y)) + 0.05f, yb = Mathf.Max(HoeheBei(b.x, b.y), HoeheBei(q[i].x, q[i].y)) + 0.05f;
                    int k = v.Count;
                    v.Add(new Vector3(a.x, ya, a.y)); v.Add(new Vector3(b.x, yb, b.y));
                    if (start >= 0) { t.Add(k - 2); t.Add(k); t.Add(k + 1); t.Add(k - 2); t.Add(k + 1); t.Add(k - 1); }
                    start = k;
                }
            }
            var mesh = new Mesh { name = "Fluesse", hideFlags = HideFlags.DontSave, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetTriangles(t, 0);
            var nor = new Vector3[v.Count]; for (int i = 0; i < nor.Length; i++) nor[i] = Vector3.up; mesh.normals = nor;
            mesh.RecalculateBounds();
            teile.Add(new Teil { Mesh = mesh });
            Objekt("Fluesse", mesh, Fluss);
        }

        GameObject kuesteObjekt; Lauf[] kuestenLaeufe;
        /// <summary>Linienzüge der heutigen Küste.</summary>
        public int Kuesten { get; private set; }

        /// <summary>Heutige Küste (0 m) als schmales helles Band zur Orientierung; über dem eiszeitlichen Meer knapp über dem Wasser.</summary>
        void BaueKueste()
        {
            Kuesten = 0; kuesteObjekt = null;
            if (KuestenLinie == null || kuestenLaeufe == null) return;
            var v = new List<Vector3>(); var t = new List<int>(); const float halb = 0.18f;
            foreach (var l in kuestenLaeufe)
            {
                if (l.p == null || l.p.Length < 4) continue;
                var q = new List<Vector2> { new Vector2(l.p[0], l.p[1]) };
                for (int i = 2; i + 1 < l.p.Length; i += 2)
                {
                    var a = q[q.Count - 1]; var c = new Vector2(l.p[i], l.p[i + 1]);
                    int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, c) / 0.4f));
                    for (int s = 1; s <= n; s++) q.Add(Vector2.Lerp(a, c, s / (float)n));
                }
                for (int i = 0; i < q.Count; i++)
                {
                    var r = i + 1 < q.Count ? q[i + 1] - q[Mathf.Max(0, i - 1)] : q[i] - q[i - 1];
                    var n = new Vector2(-r.y, r.x).normalized * halb; var a = q[i] + n; var b = q[i] - n;
                    float y = Mathf.Max(0.02f, Mathf.Max(HoeheBei(q[i].x, q[i].y), Mathf.Max(HoeheBei(a.x, a.y), HoeheBei(b.x, b.y)))) + 0.06f;
                    int k = v.Count; v.Add(new Vector3(a.x, y, a.y)); v.Add(new Vector3(b.x, y, b.y));
                    if (i > 0) { t.Add(k - 2); t.Add(k); t.Add(k + 1); t.Add(k - 2); t.Add(k + 1); t.Add(k - 1); }
                }
                Kuesten++;
            }
            var mesh = new Mesh { name = "Kueste", hideFlags = HideFlags.DontSave, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetTriangles(t, 0);
            var nor = new Vector3[v.Count]; for (int i = 0; i < nor.Length; i++) nor[i] = Vector3.up; mesh.normals = nor; mesh.RecalculateBounds();
            kuesteObjekt = Objekt("Kueste", mesh, KuestenLinie);
            kuesteObjekt.SetActive(HeutigeKueste);
        }

        /// <summary>Heutige Küste ein- oder ausschalten (Taste K).</summary>
        public void ZeigeKueste(bool an) { HeutigeKueste = an; if (kuesteObjekt != null) kuesteObjekt.SetActive(an); }

        // ------------------------------------------------------------------ Namen und Fundorte
        static Mesh pyramide, steinmal;
        static Mesh Pyramide(float r, float h, int seiten, string name)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int s = 0; s < seiten; s++)
            {
                float a0 = s * Mathf.PI * 2f / seiten, a1 = (s + 1) * Mathf.PI * 2f / seiten;
                int k = v.Count;
                v.Add(new Vector3(Mathf.Cos(a0) * r, 0, Mathf.Sin(a0) * r)); v.Add(new Vector3(0, h, 0)); v.Add(new Vector3(Mathf.Cos(a1) * r, 0, Mathf.Sin(a1) * r));
                t.Add(k); t.Add(k + 1); t.Add(k + 2);
            }
            var m = new Mesh { name = name, hideFlags = HideFlags.DontSave }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); return m;
        }
        static Mesh Quader(float bx, float h, float bz, float oben, string name)
        {
            Vector3[] e = { new Vector3(-bx, 0, -bz), new Vector3(bx, 0, -bz), new Vector3(bx * oben, h, -bz * oben), new Vector3(-bx * oben, h, -bz * oben),
                new Vector3(-bx, 0, bz), new Vector3(bx, 0, bz), new Vector3(bx * oben, h, bz * oben), new Vector3(-bx * oben, h, bz * oben) };
            int[][] f = { new[] { 0, 3, 2, 1 }, new[] { 4, 5, 6, 7 }, new[] { 0, 4, 7, 3 }, new[] { 1, 2, 6, 5 }, new[] { 3, 7, 6, 2 } };
            var v = new List<Vector3>(); var t = new List<int>();
            foreach (var q in f) { int k = v.Count; foreach (var i in q) v.Add(e[i]); t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 }); }
            var m = new Mesh { name = name, hideFlags = HideFlags.DontSave }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); return m;
        }

        void BaueOrte()
        {
            var eltern = new GameObject("Namen") { hideFlags = HideFlags.DontSave }.transform; eltern.SetParent(gebaut, false);
            var schrift = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (pyramide == null) pyramide = Pyramide(0.28f, 0.42f, 5, "Lagerfeuer");
            if (steinmal == null) steinmal = Quader(0.09f, 0.62f, 0.06f, 0.8f, "Steinmal");
            foreach (var o in Orte)
            {
                bool fund = o.art == "Menschen", spaet = o.art == "Jungsteinzeit";
                float boden = HoeheBei(o.x, o.z);
                var go = new GameObject("Ort_" + o.name) { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(eltern, false);
                go.transform.localPosition = new Vector3(o.x, Mathf.Max(boden, 0f), o.z);
                var schild = new GameObject("Schild") { hideFlags = HideFlags.DontSave };
                schild.transform.SetParent(go.transform, false);
                schild.transform.localPosition = new Vector3(0, fund || spaet ? 1.1f : o.art == "Fluss" ? 0.5f : 2.2f, 0);
                var tm = schild.AddComponent<TextMesh>();
                tm.text = fund ? "▲ " + o.name : spaet ? "■ " + o.name + " (vor " + o.alter.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("de-DE")) + " J.)" : o.name;
                tm.font = schrift; tm.fontSize = 48; tm.anchor = TextAnchor.LowerCenter; tm.alignment = TextAlignment.Center;
                tm.fontStyle = o.art == "Fluss" || o.art == "Meer" ? FontStyle.Italic : FontStyle.Bold;
                tm.color = o.art == "Fluss" || o.art == "Meer" ? new Color(0.55f, 0.82f, 1f) : o.art == "Eis" ? new Color(0.88f, 0.96f, 1f)
                    : fund ? new Color(1f, 0.74f, 0.32f) : spaet ? new Color(0.86f, 0.82f, 1f) : o.art == "Gebirge" ? new Color(0.95f, 0.92f, 0.85f) : new Color(1f, 0.96f, 0.78f);
                schild.GetComponent<MeshRenderer>().sharedMaterial = schrift.material;
                if (fund && Markierung != null) Objekt("Lagerfeuer", pyramide, Markierung, go.transform);
                if (spaet && Stein != null) Objekt("Steinmal", steinmal, Stein, go.transform, true);
                o.Schild = go.transform;
            }
        }

        /// <summary>Taste J: entweder die Fundorte der Eiszeit oder die Orte der jüngeren Steinzeit.</summary>
        public void ZeigeEbenen()
        {
            foreach (var o in Orte)
            {
                if (o.Schild == null) continue;
                bool an = o.art == "Jungsteinzeit" ? Jungsteinzeit : o.art == "Menschen" ? !Jungsteinzeit : true;
                if (o.Schild.gameObject.activeSelf != an) o.Schild.gameObject.SetActive(an);
            }
        }

        // ------------------------------------------------------------------ Bäume
        struct Stueck { public Mesh Mesh; public Material[] Mats; public Matrix4x4 Lokal; }
        static List<Stueck> Stuecke(GameObject modell, out float hoehe)
        {
            var aus = new List<Stueck>(); hoehe = 1f;
            if (modell == null) return aus;
            var b = new Bounds(); bool erst = true;
            foreach (var mf in modell.GetComponentsInChildren<MeshFilter>(true))
            {
                var mr = mf.GetComponent<MeshRenderer>(); if (mf.sharedMesh == null || mr == null) continue;
                var m = modell.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                aus.Add(new Stueck { Mesh = mf.sharedMesh, Mats = mr.sharedMaterials, Lokal = m });
                var mb = mf.sharedMesh.bounds;
                foreach (var ecke in new[] { mb.min, mb.max })
                {
                    var p = m.MultiplyPoint3x4(ecke);
                    if (erst) { b = new Bounds(p, Vector3.zero); erst = false; } else b.Encapsulate(p);
                }
            }
            hoehe = Mathf.Max(0.01f, b.max.y);
            return aus;
        }

        /// <summary>Bäume der Jahreszeit in Kiefern-Birken-Gebieten und Wäldern, je Block und Material zu einem Mesh zusammengefasst.</summary>
        public void BaueBaeume(int jahreszeit)
        {
            if (gebaut == null) return;
            if (baumTeil != null)
            {
                foreach (var mf in baumTeil.GetComponentsInChildren<MeshFilter>(true)) { teile.RemoveAll(t => t.Mesh == mf.sharedMesh); DestroyImmediate(mf.sharedMesh); }
                DestroyImmediate(baumTeil.gameObject);
            }
            baumTeil = new GameObject("Baeume") { hideFlags = HideFlags.DontSave }.transform; baumTeil.SetParent(gebaut, false);
            baumJahreszeit = jahreszeit; AnzahlBaeume = 0;
            var nadel = Stuecke(Nadelbaum != null && Nadelbaum.Length > jahreszeit ? Nadelbaum[jahreszeit] : null, out float hn);
            var laub = Stuecke(Laubbaum != null && Laubbaum.Length > jahreszeit ? Laubbaum[jahreszeit] : null, out float hl);
            if (nadel.Count == 0 && laub.Count == 0) return;
            var zufall = new System.Random(4711);
            for (int bi = 0; bi < Tiefe; bi += BLOCK)
                for (int bj = 0; bj < Breite; bj += BLOCK)
                {
                    var je = new Dictionary<Material, List<CombineInstance>>();
                    for (int i = bi; i < Mathf.Min(bi + BLOCK, Tiefe); i++)
                        for (int j = bj; j < Mathf.Min(bj + BLOCK, Breite); j++)
                        {
                            int z = zone[i * Breite + j];
                            double r = zufall.NextDouble(), dichte = z == WALD ? 0.7 : z == TAIGA ? 0.4 : z == TUNDRA ? 0.01 : 0.0;
                            if (r >= dichte) continue;
                            int anzahl = z == WALD ? 1 + zufall.Next(2) : 1;
                            for (int a = 0; a < anzahl; a++)
                            {
                                bool istLaub = laub.Count > 0 && (nadel.Count == 0 || (z == WALD ? zufall.NextDouble() < 0.5 : zufall.NextDouble() < 0.2));
                                var st = istLaub ? laub : nadel; float mh = istLaub ? hl : hn;
                                float x = j + 0.5f + (float)(zufall.NextDouble() - 0.5) * 0.8f, zz = i + 0.5f + (float)(zufall.NextDouble() - 0.5) * 0.8f;
                                float s = Baumhoehe * (0.75f + 0.5f * (float)zufall.NextDouble()) / mh;
                                var m = Matrix4x4.TRS(new Vector3(x, HoeheBei(x, zz) - 0.02f, zz), Quaternion.Euler(0, (float)zufall.NextDouble() * 360f, 0), Vector3.one * s);
                                foreach (var p in st)
                                    for (int sub = 0; sub < p.Mesh.subMeshCount && sub < p.Mats.Length; sub++)
                                    {
                                        if (!je.TryGetValue(p.Mats[sub], out var liste)) je[p.Mats[sub]] = liste = new List<CombineInstance>();
                                        liste.Add(new CombineInstance { mesh = p.Mesh, subMeshIndex = sub, transform = m * p.Lokal });
                                    }
                                AnzahlBaeume++;
                            }
                        }
                    foreach (var kv in je)
                    {
                        var mesh = new Mesh { name = $"Baeume_{bi}_{bj}_{kv.Key.name}", hideFlags = HideFlags.DontSave, indexFormat = IndexFormat.UInt32 };
                        mesh.CombineMeshes(kv.Value.ToArray(), true, true);
                        teile.Add(new Teil { Mesh = mesh });
                        Objekt(mesh.name, mesh, kv.Key, baumTeil, true);
                    }
                }
        }

        // ================================================================== Jahreszeiten
        public void Faerbe()
        {
            int jz = JahreszeitJetzt(); angewandt = jz;
            if (Farben == null || Farben.Length < 14 * 12) return;
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            var pal = new Color32[Farben.Length];
            for (int i = 0; i < pal.Length; i++) pal[i] = linear ? Farben[i].linear : Farben[i];
            foreach (var t in teile)
            {
                if (t.Zone == null) continue;
                for (int i = 0; i < t.Farbe.Length; i++) t.Farbe[i] = pal[t.Zone[i] * 12 + jz * 3 + t.Stufe[i]];
                t.Mesh.colors32 = t.Farbe;
            }
        }

        void Update()
        {
            if (gebaut == null) return;
            int jz = JahreszeitJetzt();
            if (jz != angewandt) Faerbe();
            if (jz != baumJahreszeit) BaueBaeume(jz);
        }

        static int Rang(string art) => art == "Gebirge" || art == "Meer" ? 0 : art == "Land" || art == "Eis" ? 1 : art == "Fluss" ? 2 : 3;
        static float Pixel(string art) => art == "Gebirge" ? 22f : art == "Meer" ? 20f : art == "Land" || art == "Eis" ? 18f : 15f;
        readonly List<Rect> belegt = new List<Rect>();

        void LateUpdate()
        {
            if (gebaut == null) return;
            ZeigeEbenen();
            var cam = Camera.main; if (cam == null) return;
            var cp = cam.transform.position;
            float hoehe = Mathf.Max(5f, cp.y), tan = 2f * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            belegt.Clear();
            // wichtige Namen zuerst; was einen schon gezeigten Namen auf dem Bildschirm überdeckt, bleibt verborgen
            for (int rang = 0; rang <= 3; rang++)
                foreach (var o in Orte)
                {
                    if (Rang(o.art) != rang || o.Schild == null || !o.Schild.gameObject.activeSelf) continue;
                    var schild = o.Schild.GetChild(0);
                    var mr = schild.GetComponent<MeshRenderer>(); var tm = schild.GetComponent<TextMesh>();
                    float d = Vector3.Distance(cp, schild.position);
                    bool ort = rang == 3;
                    bool sichtbar = Beschriftung && (ort ? hoehe < 90f && d < 120f : o.art == "Fluss" ? hoehe < 70f && d < 110f : hoehe > 18f || d < 60f);
                    Rect r = default;
                    if (sichtbar)
                    {
                        var sp = cam.WorldToScreenPoint(schild.position);
                        float px = Pixel(o.art);
                        r = new Rect(sp.x - tm.text.Length * px * 0.28f, sp.y, tm.text.Length * px * 0.56f, px * 1.1f);
                        sichtbar = sp.z > 0f;
                        foreach (var b in belegt) if (b.Overlaps(r)) { sichtbar = false; break; }
                        if (sichtbar)
                        {
                            belegt.Add(r);
                            schild.rotation = cam.transform.rotation;
                            // gleich groß auf dem Bildschirm: px Bildpunkte hoch (TextMesh: Zeilenhöhe ≈ characterSize · fontSize / 10)
                            tm.characterSize = 10f * px * tan * d / (Mathf.Max(1, cam.pixelHeight) * tm.fontSize);
                        }
                    }
                    if (mr.enabled != sichtbar) mr.enabled = sichtbar;
                }
        }
    }
}
