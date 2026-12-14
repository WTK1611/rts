using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;

namespace Landschaft
{
    /// <summary>
    /// Die Erde vor 21 000 Jahren als Low-Poly-Kugel (Wiki: Erdball). Daten aus <c>Tools/Erde/erde_eiszeit.py</c>:
    /// Höhen aus ETOPO5 bei 120 m tieferem Meer, Eisschilde, Klimazonen, Meereis; dazu Flüsse und Seen aus Natural Earth.
    /// Gebaut wird zur Laufzeit (auch im Editor) aus den TextAssets: Würfelkugel mit <see cref="Aufloesung"/>² Vierecken je Seite,
    /// Höhen überhöht, jede Zelle in der Farbe ihrer Bodenplatte (Dunkel/Mittel/Hell) und Jahreszeit. Die Jahreszeit kommt
    /// vom <see cref="Jahresverlauf"/> (Nordhalbkugel); der Süden hat die Gegenjahreszeit, die Tropen und warme Zonen
    /// bleiben im Sommerkleid, Schnee nur in kalten Gegenden. Das Meereis wächst im Winter der jeweiligen Halbkugel.
    /// </summary>
    [ExecuteAlways]
    public sealed partial class Erdball : MonoBehaviour
    {
        public const int W = 1440, H = 720, Zonen = 14;
        public const float Meeresspiegel = -120f;
        public const int MEER = 0, SEE = 1, EIS = 2, KIES = 3, TUNDRA = 4, STEPPE = 5, TAIGA = 6, WALD = 7, SAVANNE = 8, HALB = 9, WUESTE = 10,
            REGEN = 11, GEBIRGE = 12, TROCKEN = 13;
        public static readonly string[] ZonenNamen = { "Meer", "See", "Eis", "Polarwüste", "Tundra", "Mammutsteppe", "Taiga", "Wald", "Savanne",
            "Halbwüste", "Wüste", "Regenwald", "Gebirge", "Trockenwald" };

        public static Erdball Aktiv;

        [Header("Daten")] public TextAsset Daten;
        public TextAsset Fluesse, Seen, Namen;
        [Header("Form")] public float Radius = 64f;
        [Tooltip("Überhöhung an Land (der Mount Everest wird so gut 2 Einheiten hoch)")] public float UeberhoehungLand = 25f;
        public float UeberhoehungMeer = 8f;
        [Range(16, 384), Tooltip("Vierecke je Würfelseite und Kante")] public int Aufloesung = 256;
        [Header("Aussehen")] public Material Boden;
        public Material Meer, Lufthuelle, Markierung;
        [Tooltip("Steinmal der jüngeren Steinzeit")] public Material Stein;
        [Tooltip("Farben je Zone, Jahreszeit (Frühling, Sommer, Herbst, Winter) und Stufe (Dunkel, Mittel, Hell): [Zone·12 + Jahreszeit·3 + Stufe]")]
        public Color[] Farben = new Color[Zonen * 12];
        public Jahresverlauf Jahr;
        [Range(0, 3), Tooltip("Jahreszeit der Nordhalbkugel, wenn kein Jahresverlauf da ist")] public int Jahreszeit = 1;
        public bool Beschriftung = true;
        [Tooltip("Zweite Ebene: Orte der jüngeren Steinzeit (Göbekli Tepe … Stonehenge) statt der Fundorte um 21 000 Jahre, Taste J")] public bool Jungsteinzeit;

        // Daten
        short[] hoehe; byte[] zone, meereis;
        public bool Geladen => hoehe != null;
        public int AnzahlFluesse { get; private set; }
        public int AnzahlSeen { get; private set; }
        public readonly List<Ort> Orte = new List<Ort>();

        [Serializable] public class Ort { public string art, name, fund; public float laenge, breite; public int alter; [NonSerialized] public Transform Schild;
            /// <summary>Fein: Fundort der Wanderkarte (nur nah zu sehen). ImFlicken: Ort des Erdballs, der im Flicken liegt.</summary>
            [NonSerialized] public bool Fein, ImFlicken; }
        [Serializable] class FlussListe { public Fluss[] fluesse; }
        [Serializable] class Fluss { public int rang, schelf; public float[] p; }
        [Serializable] class SeeListe { public See[] seen; }
        [Serializable] class See { public string name; public float spiegel; public bool pluvial; public float[] d; }
        [Serializable] class NamenListe { public Ort[] namen; public Ort[] menschen; public Ort[] spaeter; }

        // Gebautes
        class Teil { public Mesh Mesh; public Color32[] Farbe; public byte[] Zone, Stufe, Klima; }
        readonly List<Teil> teile = new List<Teil>();
        Transform gebaut; GameObject eisNord, eisSued, eisImmer;
        int angewandt = -1;

        // Klima je Ecke: 0 immer Sommer (Tropen, warme Zonen, Meeresgrund), 1/2 Nord mild/kalt, 3/4 Süd mild/kalt
        const byte TROPEN = 0, NORD_MILD = 1, NORD_KALT = 2, SUED_MILD = 3, SUED_KALT = 4;

        public int JahreszeitNord => Jahr != null ? Jahr.Jahreszeit : Jahreszeit;
        public int JahreszeitSued => (JahreszeitNord + 2) % 4;

        void OnEnable() { Aktiv = this; Baue(); }
        void OnDisable() { if (Aktiv == this) Aktiv = null; Abreissen(); }

        void Update()
        {
            if (gebaut == null) Baue();
            if (JahreszeitNord != angewandt) Faerbe();
        }

        // ================================================================== Daten lesen
        public void Lade()
        {
            if (Daten == null) return;
            using (var gz = new GZipStream(new MemoryStream(Daten.bytes), CompressionMode.Decompress))
            using (var ms = new MemoryStream()) { gz.CopyTo(ms); Lese(ms.ToArray()); }
        }

        void Lese(byte[] b)
        {
            int n = W * H;
            hoehe = new short[n]; zone = new byte[n]; meereis = new byte[n];
            Buffer.BlockCopy(b, 0, hoehe, 0, n * 2);
            if (!BitConverter.IsLittleEndian) for (int i = 0; i < n; i++) hoehe[i] = (short)((hoehe[i] << 8) | ((hoehe[i] >> 8) & 0xff));
            Buffer.BlockCopy(b, n * 2, zone, 0, n);
            Buffer.BlockCopy(b, n * 3, meereis, 0, n);
        }

        static int Zeile(float breite) => Mathf.Clamp((int)((90f - breite) / 0.25f), 0, H - 1);
        static int Spalte(float laenge) { int j = (int)Mathf.Floor((laenge + 180f) / 0.25f) % W; return j < 0 ? j + W : j; }

        /// <summary>Höhe in m über dem heutigen Meer (mit Eis), bilinear.</summary>
        public float HoeheBei(float breite, float laenge)
        {
            if (hoehe == null) return 0f;
            float y = (90f - breite) / 0.25f - 0.5f, x = (laenge + 180f) / 0.25f - 0.5f;
            int i0 = Mathf.Clamp(Mathf.FloorToInt(y), 0, H - 1), i1 = Mathf.Min(i0 + 1, H - 1); float fy = Mathf.Clamp01(y - i0);
            int j0 = Mathf.FloorToInt(x); float fx = x - j0; j0 = ((j0 % W) + W) % W; int j1 = (j0 + 1) % W;
            float a = Mathf.Lerp(hoehe[i0 * W + j0], hoehe[i0 * W + j1], fx), c = Mathf.Lerp(hoehe[i1 * W + j0], hoehe[i1 * W + j1], fx);
            return Mathf.Lerp(a, c, fy);
        }
        public int ZoneBei(float breite, float laenge) => zone == null ? 0 : zone[Zeile(breite) * W + Spalte(laenge)];
        public int MeereisBei(float breite, float laenge) => meereis == null ? 0 : meereis[Zeile(breite) * W + Spalte(laenge)];
        public bool IstLand(float breite, float laenge) => ZoneBei(breite, laenge) != MEER;

        /// <summary>Richtung (Einheitsvektor, lokal) zu Breite/Länge: y = Nordpol, Länge 0 bei +x, Osten gegen den Uhrzeigersinn von oben.</summary>
        public static Vector3 Richtung(float breite, float laenge)
        {
            float b = breite * Mathf.Deg2Rad, l = laenge * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(b) * Mathf.Cos(l), Mathf.Sin(b), Mathf.Cos(b) * Mathf.Sin(l));
        }
        public static void BreiteLaenge(Vector3 d, out float breite, out float laenge)
        {
            d.Normalize(); breite = Mathf.Asin(Mathf.Clamp(d.y, -1f, 1f)) * Mathf.Rad2Deg; laenge = Mathf.Atan2(d.z, d.x) * Mathf.Rad2Deg;
        }
        /// <summary>Abstand vom Mittelpunkt für eine Höhe in m (überhöht, über dem eiszeitlichen Meeresspiegel).</summary>
        public float Abstand(float hoeheM)
        {
            float h = hoeheM - Meeresspiegel;
            return Radius + (h >= 0f ? h * UeberhoehungLand : h * UeberhoehungMeer) / 1000f * (Radius / 6371f);
        }
        /// <summary>Punkt auf der Oberfläche (lokal), <paramref name="ueber"/> Einheiten darüber.</summary>
        public Vector3 Punkt(float breite, float laenge, float ueber = 0f)
        {
            if (FlickenFeld(breite, laenge, out float fx, out float fz)) return Richtung(breite, laenge) * (FeinRadius(fx, fz) + ueber);
            float h = HoeheBei(breite, laenge);
            int z = ZoneBei(breite, laenge);
            float r = z == MEER ? Mathf.Max(Radius, Abstand(h)) : Mathf.Max(Abstand(h), Radius + 0.04f);
            return Richtung(breite, laenge) * (r + ueber);
        }

        // ================================================================== Bauen
        void Abreissen()
        {
            foreach (var t in teile) if (t.Mesh != null) DestroyImmediate(t.Mesh);
            teile.Clear();
            if (gebaut != null) DestroyImmediate(gebaut.gameObject);
            gebaut = null; angewandt = -1; Orte.Clear();
            RaeumePflanzen();
        }

        public void Baue()
        {
            Abreissen();
            for (int i = transform.childCount - 1; i >= 0; i--) if (transform.GetChild(i).name == "Gebaut") DestroyImmediate(transform.GetChild(i).gameObject);
            Lade();
            if (!Geladen) return;
            LadeFlicken();
            var go = new GameObject("Gebaut") { hideFlags = HideFlags.DontSave };
            gebaut = go.transform; gebaut.SetParent(transform, false);
            BaueOberflaeche();
            BaueFlicken();
            BaueMeer();
            BaueSeen();
            BaueFluesse();
            BaueFlickenFluesse();
            BaueFlickenKueste();
            BaueFlickenStamm();
            BaueFlickenPflanzen();
            BaueLufthuelle();
            BaueOrte();
            ZeigeEbenen();
            Faerbe();
        }

        static readonly Vector3[] SeiteN = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

        static Vector3 Wuerfelpunkt(int seite, float u, float v)
        {
            Vector3 n = SeiteN[seite], a = new Vector3(n.y, n.z, n.x), b = Vector3.Cross(n, a);
            Vector3 p = n + a * u + b * v;
            float x2 = p.x * p.x, y2 = p.y * p.y, z2 = p.z * p.z;   // gleichmäßige Würfelkugel
            return new Vector3(p.x * Mathf.Sqrt(1f - y2 / 2f - z2 / 2f + y2 * z2 / 3f), p.y * Mathf.Sqrt(1f - z2 / 2f - x2 / 2f + z2 * x2 / 3f),
                p.z * Mathf.Sqrt(1f - x2 / 2f - y2 / 2f + x2 * y2 / 3f));
        }

        Material Mat(Material m) => m != null ? m : (Boden != null ? Boden : new Material(Shader.Find("Universal Render Pipeline/Unlit")));

        GameObject Objekt(string name, Mesh mesh, Material mat, Transform eltern = null)
        {
            var go = new GameObject(name) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(eltern != null ? eltern : gebaut, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = Mat(mat);
            mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            return go;
        }

        static uint Streu(int a, int b) { unchecked { uint h = (uint)(a * 73856093) ^ (uint)(b * 19349663); h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15; return h; } }

        byte KlimaBei(int z, float breite, float hoeheM)
        {
            if (z == MEER) return TROPEN;
            bool warm = z == SAVANNE || z == HALB || z == WUESTE || z == REGEN || z == TROCKEN;
            float a = Mathf.Abs(breite);
            if (a < 23.5f && hoeheM < 3800f) return TROPEN;
            if (warm && hoeheM < 2500f) return TROPEN;
            bool kalt = z == EIS || z == TUNDRA || z == KIES || z == TAIGA || z == GEBIRGE || a > 42f || hoeheM > 1800f;
            return breite >= 0f ? (kalt ? NORD_KALT : NORD_MILD) : (kalt ? SUED_KALT : SUED_MILD);
        }

        int SaisonFuer(byte klima)
        {
            if (klima == TROPEN) return 1;
            int s = klima <= NORD_KALT ? JahreszeitNord : JahreszeitSued;
            bool kalt = klima == NORD_KALT || klima == SUED_KALT;
            return (s == 3 && !kalt) ? 2 : s;    // milder Winter: Herbstfarben statt Schnee
        }

        /// <summary>Farbe einer Zelle in der laufenden Jahreszeit (Bodenplatten-Farbe).</summary>
        public Color FarbeBei(float breite, float laenge, int stufe = 1)
        {
            int z = ZoneBei(breite, laenge);
            return Farben[z * 12 + SaisonFuer(KlimaBei(z, breite, HoeheBei(breite, laenge))) * 3 + stufe];
        }

        void BaueOberflaeche()
        {
            int N = Mathf.Max(16, Aufloesung), C = Mathf.Min(64, N);
            var halter = new GameObject("Oberflaeche") { hideFlags = HideFlags.DontSave }.transform; halter.SetParent(gebaut, false);
            var eisN = new Liste(); var eisS = new Liste(); var eisI = new Liste();
            for (int seite = 0; seite < 6; seite++)
                for (int cy = 0; cy < N; cy += C)
                    for (int cx = 0; cx < N; cx += C)
                    {
                        int nx = Mathf.Min(C, N - cx), ny = Mathf.Min(C, N - cy);
                        // Ecken mit Höhen
                        var ecke = new Vector3[(nx + 1) * (ny + 1)]; var drin = new bool[ecke.Length];
                        for (int y = 0; y <= ny; y++)
                            for (int x = 0; x <= nx; x++)
                            {
                                var d = Wuerfelpunkt(seite, (cx + x) * 2f / N - 1f, (cy + y) * 2f / N - 1f);
                                BreiteLaenge(d, out float b, out float l);
                                drin[y * (nx + 1) + x] = ImFlicken(b, l);
                                float h = HoeheBei(b, l);
                                int z = ZoneBei(b, l);
                                float r = Abstand(h);
                                r = z == MEER ? Mathf.Min(r, Radius - 0.05f) : Mathf.Max(r, Radius + 0.04f);
                                ecke[y * (nx + 1) + x] = d.normalized * r;
                            }
                        var L = new Liste();
                        for (int y = 0; y < ny; y++)
                            for (int x = 0; x < nx; x++)
                            {
                                Vector3 p00 = ecke[y * (nx + 1) + x], p10 = ecke[y * (nx + 1) + x + 1], p11 = ecke[(y + 1) * (nx + 1) + x + 1], p01 = ecke[(y + 1) * (nx + 1) + x];
                                var mitte = (p00 + p10 + p11 + p01) * 0.25f;
                                BreiteLaenge(mitte, out float b, out float l);
                                int z = ZoneBei(b, l); float h = HoeheBei(b, l);
                                byte stufe;
                                if (z == MEER) stufe = (byte)(h < -3000f ? 0 : h < -600f ? 1 : 2);
                                else
                                {   // Flecken aus Dunkel/Mittel/Hell wie auf den Bodenplatten: grobe Flecken plus etwas Streuung je Zelle
                                    int c = Spalte(l), rz = Zeile(b);
                                    uint s = (Streu(c / 5, rz / 5) % 100 * 6 + Streu(c / 2 + 7, rz / 2 + 3) % 100 * 3 + Streu(c, rz) % 100) / 10;
                                    stufe = (byte)(s < 33 ? 0 : s < 70 ? 1 : 2);
                                }
                                // ganz im Flicken: hier liegt die feine Wanderkarte, das grobe Viereck fällt weg
                                bool weg = drin[y * (nx + 1) + x] && drin[y * (nx + 1) + x + 1] && drin[(y + 1) * (nx + 1) + x + 1] && drin[(y + 1) * (nx + 1) + x];
                                if (weg) GrobAusgespart++; else L.Viereck(p00, p10, p11, p01, (byte)z, stufe, KlimaBei(z, b, h));
                                if (z == MEER)
                                {
                                    int e = MeereisBei(b, l);
                                    if (e > 0)
                                    {
                                        var ziel = e == 2 ? eisI : (b >= 0f ? eisN : eisS);
                                        float r = Radius + 0.06f;
                                        ziel.Viereck(p00.normalized * r, p10.normalized * r, p11.normalized * r, p01.normalized * r, EIS,
                                            (byte)(Streu(Spalte(l), Zeile(b)) % 3), TROPEN);
                                    }
                                }
                            }
                        Objekt("Teil_" + seite + "_" + cx + "_" + cy, L.Fertig(this, "Erdball_Teil"), Boden, halter);
                    }
            eisImmer = Objekt("Meereis_Ganzjaehrig", eisI.Fertig(this, "Meereis_Immer"), Boden);
            eisNord = Objekt("Meereis_Nord_Winter", eisN.Fertig(this, "Meereis_Nord"), Boden);
            eisSued = Objekt("Meereis_Sued_Winter", eisS.Fertig(this, "Meereis_Sued"), Boden);
        }

        /// <summary>Sammelt Vierecke und Dreiecke mit Farbschlüssel (Zone, Stufe, Klima) für ein Mesh.</summary>
        sealed class Liste
        {
            public readonly List<Vector3> V = new List<Vector3>(); public readonly List<Vector3> N = new List<Vector3>(); public readonly List<int> T = new List<int>();
            public readonly List<byte> Z = new List<byte>(), S = new List<byte>(), K = new List<byte>();
            void Schluessel(byte z, byte s, byte k, int n) { for (int i = 0; i < n; i++) { Z.Add(z); S.Add(s); K.Add(k); } }
            public void Viereck(Vector3 a, Vector3 b, Vector3 c, Vector3 d, byte z, byte s, byte k)
            {
                var n = Vector3.Cross(b - a, c - a) + Vector3.Cross(c - a, d - a);
                var m = (a + b + c + d) * 0.25f;
                if (Vector3.Dot(n, m) < 0f) { var t = b; b = d; d = t; n = -n; }
                n.Normalize(); int i = V.Count;
                V.Add(a); V.Add(b); V.Add(c); V.Add(d); N.Add(n); N.Add(n); N.Add(n); N.Add(n);
                T.Add(i); T.Add(i + 1); T.Add(i + 2); T.Add(i); T.Add(i + 2); T.Add(i + 3);
                Schluessel(z, s, k, 4);
            }
            public void Dreieck(Vector3 a, Vector3 b, Vector3 c, byte z, byte s, byte k)
            {
                var n = Vector3.Cross(b - a, c - a);
                if (Vector3.Dot(n, a + b + c) < 0f) { var t = b; b = c; c = t; n = -n; }
                n.Normalize(); int i = V.Count;
                V.Add(a); V.Add(b); V.Add(c); N.Add(n); N.Add(n); N.Add(n); T.Add(i); T.Add(i + 1); T.Add(i + 2);
                Schluessel(z, s, k, 3);
            }
            public Mesh Fertig(Erdball e, string name)
            {
                var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.DontSave };
                mesh.SetVertices(V); mesh.SetNormals(N); mesh.SetTriangles(T, 0); mesh.RecalculateBounds();
                e.teile.Add(new Teil { Mesh = mesh, Farbe = new Color32[V.Count], Zone = Z.ToArray(), Stufe = S.ToArray(), Klima = K.ToArray() });
                return mesh;
            }
        }

        void BaueMeer()
        {
            // Meeresoberfläche: halbdurchsichtige Kugel auf dem eiszeitlichen Meeresspiegel, darunter der Meeresgrund
            var v = new List<Vector3>(); var t = new List<int>();
            Kugel(v, t, 5);
            var mesh = new Mesh { name = "Erdball_Meer", indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.DontSave };
            for (int i = 0; i < v.Count; i++) v[i] *= Radius;
            mesh.SetVertices(v); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            Objekt("Meeresoberflaeche", mesh, Meer);
        }

        void BaueLufthuelle()
        {
            if (Lufthuelle == null) return;
            var v = new List<Vector3>(); var t = new List<int>();
            Kugel(v, t, 4);
            var mesh = new Mesh { name = "Erdball_Lufthuelle", hideFlags = HideFlags.DontSave };
            for (int i = 0; i < v.Count; i++) v[i] *= Radius * 1.045f;
            mesh.SetVertices(v); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            Objekt("Lufthuelle", mesh, Lufthuelle);
        }

        /// <summary>Icosphere, Radius 1, <paramref name="stufen"/> Unterteilungen.</summary>
        public static void Kugel(List<Vector3> v, List<int> t, int stufen)
        {
            float ph = (1f + Mathf.Sqrt(5f)) / 2f;
            foreach (var p in new[] { new Vector3(-1, ph, 0), new Vector3(1, ph, 0), new Vector3(-1, -ph, 0), new Vector3(1, -ph, 0), new Vector3(0, -1, ph),
                new Vector3(0, 1, ph), new Vector3(0, -1, -ph), new Vector3(0, 1, -ph), new Vector3(ph, 0, -1), new Vector3(ph, 0, 1), new Vector3(-ph, 0, -1), new Vector3(-ph, 0, 1) })
                v.Add(p.normalized);
            t.AddRange(new[] { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 });
            for (int s = 0; s < stufen; s++)
            {
                var mitte = new Dictionary<long, int>(); var neu = new List<int>(t.Count * 4);
                int M(int a, int b)
                {
                    long k = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                    if (mitte.TryGetValue(k, out var i)) return i;
                    v.Add(((v[a] + v[b]) * 0.5f).normalized); mitte[k] = v.Count - 1; return v.Count - 1;
                }
                for (int i = 0; i < t.Count; i += 3)
                {
                    int a = t[i], b = t[i + 1], c = t[i + 2], ab = M(a, b), bc = M(b, c), ca = M(c, a);
                    neu.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                t.Clear(); t.AddRange(neu);
            }
            // Icosphere-Reihenfolge zeigt nach innen: umdrehen, damit die Außenseite sichtbar ist
            for (int i = 0; i < t.Count; i += 3) { int x = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = x; }
        }

        void BaueSeen()
        {
            if (Seen == null) return;
            var liste = JsonUtility.FromJson<SeeListe>(Seen.text);
            var L = new Liste(); int n = 0;
            foreach (var s in liste.seen)
            {
                if (s.d == null || s.d.Length < 6) continue;
                n++;
                float r = Mathf.Max(Abstand(s.spiegel), Radius + 0.04f) + 0.035f;
                for (int k = 0; k + 5 < s.d.Length; k += 6)
                {
                    float b = (s.d[k + 1] + s.d[k + 3] + s.d[k + 5]) / 3f;
                    if (ImFlicken(b, (s.d[k] + s.d[k + 2] + s.d[k + 4]) / 3f)) continue;   // im Flicken zeigt die Wanderkarte die Seen
                    var kl = KlimaBei(SEE, b, s.spiegel);
                    L.Dreieck(Richtung(s.d[k + 1], s.d[k]) * r, Richtung(s.d[k + 3], s.d[k + 2]) * r, Richtung(s.d[k + 5], s.d[k + 4]) * r, SEE, 1, kl);
                }
            }
            AnzahlSeen = n;
            Objekt("Seen", L.Fertig(this, "Erdball_Seen"), Boden);
        }

        void BaueFluesse()
        {
            if (Fluesse == null) return;
            var liste = JsonUtility.FromJson<FlussListe>(Fluesse.text);
            var L = new Liste();
            foreach (var f in liste.fluesse)
            {
                if (f.p == null || f.p.Length < 4) continue;
                float breite = Mathf.Lerp(0.16f, 0.05f, f.rang / 7f) * Radius / 64f;
                int n = f.p.Length / 2;
                var pkt = new Vector3[n];
                for (int i = 0; i < n; i++) pkt[i] = Punkt(f.p[i * 2 + 1], f.p[i * 2], 0.05f);
                for (int i = 0; i < n - 1; i++)
                {
                    Vector3 a = pkt[i], c = pkt[i + 1];
                    if (ImFlicken(f.p[i * 2 + 1], f.p[i * 2]) && ImFlicken(f.p[i * 2 + 3], f.p[i * 2 + 2])) continue;   // im Flicken: feine Flüsse
                    var seitA = Vector3.Cross(a.normalized, (c - a)).normalized * breite * 0.5f;
                    Vector3 rueck = i > 0 ? pkt[i - 1] : a, vor = i + 2 < n ? pkt[i + 2] : c;
                    var sa = Vector3.Cross(a.normalized, c - rueck).normalized * breite * 0.5f;
                    var sc = Vector3.Cross(c.normalized, vor - a).normalized * breite * 0.5f;
                    if (sa.sqrMagnitude < 1e-8f) sa = seitA; if (sc.sqrMagnitude < 1e-8f) sc = seitA;
                    // enge Kehren: Seitenvektoren nie gegeneinander drehen, sonst verdreht sich das Band zu Zacken
                    if (Vector3.Dot(sa, seitA) < 0f) sa = -sa; if (Vector3.Dot(sc, seitA) < 0f) sc = -sc;
                    if (Vector3.Dot(sa.normalized, seitA.normalized) < 0.5f) sa = seitA; if (Vector3.Dot(sc.normalized, seitA.normalized) < 0.5f) sc = seitA;
                    float b = f.p[i * 2 + 1];
                    L.Viereck(a - sa, a + sa, c + sc, c - sc, SEE, 2, KlimaBei(SEE, b, HoeheBei(b, f.p[i * 2])));
                }
            }
            AnzahlFluesse = liste.fluesse.Length;
            Objekt("Fluesse", L.Fertig(this, "Erdball_Fluesse"), Boden);
        }

        void BaueOrte()
        {
            if (Namen == null) return;
            var liste = JsonUtility.FromJson<NamenListe>(Namen.text);
            var halter = new GameObject("Beschriftung") { hideFlags = HideFlags.DontSave }.transform; halter.SetParent(gebaut, false);
            var schrift = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            void Schild(Ort o, string art)
            {
                bool mensch = art == "Menschen", spaet = art == "Jungsteinzeit", ort = mensch || spaet;
                var go = new GameObject(o.name) { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(halter, false);
                float kf = o.Fein ? 0.12f : 1f;   // Fundorte der Wanderkarte: klein, nur aus der Nähe
                o.ImFlicken = !o.Fein && ImFlicken(o.breite, o.laenge);
                go.transform.localPosition = Punkt(o.breite, o.laenge, (ort ? 0.55f : 0.9f) * kf);
                var tm = go.AddComponent<TextMesh>();
                tm.text = mensch ? "▲ " + o.name : spaet ? "■ " + o.name + " (vor " + o.alter.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("de-DE")) + " J.)" : o.name;
                tm.font = schrift; tm.fontSize = 48; tm.characterSize = (ort ? 0.2f : 0.34f) * Radius / 64f * (o.Fein ? 0.25f : 1f);
                tm.anchor = TextAnchor.LowerCenter; tm.alignment = TextAlignment.Center;
                tm.color = o.art == "Eis" ? new Color(0.75f, 0.9f, 1f) : o.art == "Meer" ? new Color(0.6f, 0.8f, 1f) : o.art == "Gebirge" ? new Color(0.92f, 0.9f, 0.86f)
                    : o.art == "See" ? new Color(0.65f, 0.88f, 1f) : mensch ? new Color(1f, 0.72f, 0.3f) : spaet ? new Color(0.85f, 0.8f, 1f) : new Color(1f, 0.95f, 0.75f);
                go.GetComponent<MeshRenderer>().sharedMaterial = schrift.material;
                o.Schild = go.transform; if (ort) o.art = art;
                Orte.Add(o);
                if (mensch && Markierung != null)
                {
                    // Lagerfeuer: kleine leuchtende Pyramide, nachts sichtbar
                    var p = Punkt(o.breite, o.laenge, 0f); var up = p.normalized; var s = 0.22f * Radius / 64f * kf;
                    var q = Quaternion.FromToRotation(Vector3.up, up);
                    var v = new List<Vector3> { Vector3.up * s * 1.6f, new Vector3(-s, 0, -s), new Vector3(s, 0, -s), new Vector3(s, 0, s), new Vector3(-s, 0, s) };
                    var mesh = new Mesh { name = "Feuer", hideFlags = HideFlags.DontSave };
                    mesh.SetVertices(v); mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2, 0, 4, 3, 0, 1, 4 }, 0); mesh.RecalculateNormals();
                    var f = Objekt("Feuer_" + o.name, mesh, Markierung, go.transform);
                    f.transform.position = transform.TransformPoint(p); f.transform.rotation = transform.rotation * q;
                    teile.Add(new Teil { Mesh = mesh, Farbe = null });
                }
                if (spaet && Stein != null)
                {
                    // Steinmal (Menhir): schmaler, hoher Quader; steht nur, wenn die Ebene an ist
                    var p = Punkt(o.breite, o.laenge, 0f); var s = 0.09f * Radius / 64f; float hh = s * 5f;
                    var v = new List<Vector3>(); var t = new List<int>();
                    Vector3[] ecken = { new Vector3(-s, 0, -s * 0.6f), new Vector3(s, 0, -s * 0.6f), new Vector3(s * 0.8f, hh, -s * 0.45f), new Vector3(-s * 0.8f, hh, -s * 0.45f),
                        new Vector3(-s, 0, s * 0.6f), new Vector3(s, 0, s * 0.6f), new Vector3(s * 0.8f, hh, s * 0.45f), new Vector3(-s * 0.8f, hh, s * 0.45f) };
                    int[][] seiten = { new[] { 0, 3, 2, 1 }, new[] { 4, 5, 6, 7 }, new[] { 0, 4, 7, 3 }, new[] { 1, 2, 6, 5 }, new[] { 3, 7, 6, 2 } };
                    foreach (var f4 in seiten) { int k = v.Count; foreach (var e in f4) v.Add(ecken[e]); t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 }); }
                    var mesh = new Mesh { name = "Steinmal", hideFlags = HideFlags.DontSave };
                    mesh.SetVertices(v); mesh.SetTriangles(t, 0); mesh.RecalculateNormals();
                    var st = Objekt("Steinmal_" + o.name, mesh, Stein, go.transform);
                    st.transform.position = transform.TransformPoint(p); st.transform.rotation = transform.rotation * Quaternion.FromToRotation(Vector3.up, p.normalized);
                    teile.Add(new Teil { Mesh = mesh, Farbe = null });
                }
            }
            if (liste.namen != null) foreach (var o in liste.namen) Schild(o, o.art);
            if (liste.menschen != null) foreach (var o in liste.menschen) Schild(o, "Menschen");
            if (liste.spaeter != null) foreach (var o in liste.spaeter) Schild(o, "Jungsteinzeit");
            foreach (var o in FlickenOrte()) Schild(o, o.art);
        }

        readonly List<Rect> belegt = new List<Rect>();

        void LateUpdate()
        {
            if (gebaut == null) return;
            ZeigeEbenen();
            var cam = Camera.main;
            if (cam == null) return;
            var cp = cam.transform.position; float abst = (cp - transform.position).magnitude;
            ZeigePflanzen(abst);
            belegt.Clear();
            foreach (var o in Orte)
            {
                if (o.Schild == null) continue;
                var p = o.Schild.position; var n = (p - transform.position).normalized;
                bool vorn = Vector3.Dot(n, (cp - p).normalized) > 0.2f;
                bool sichtbar = Beschriftung && vorn && (o.art == "Menschen" || o.art == "Jungsteinzeit" ? abst < Radius * 2.4f : o.art == "Meer" || o.art == "Eis" ? abst > Radius * 1.6f
                    : o.art == "Gebirge" ? abst < Radius * 2.8f : abst < Radius * 3.6f);
                // nah über dem Flicken: die feinen Fundorte der Wanderkarte statt der groben Sammelorte des Erdballs
                if (o.Fein) sichtbar = Beschriftung && vorn && abst < Radius * FlickenNah;
                else if (o.ImFlicken && o.art != "Jungsteinzeit")
                {   // grobe Namen und Sammelorte im Flicken weichen aus der Nähe den feinen der Wanderkarte
                    bool fern = abst >= Radius * FlickenNah; sichtbar &= fern;
                    if (o.art == "Menschen")
                        for (int c = 0; c < o.Schild.childCount; c++) { var ch = o.Schild.GetChild(c).gameObject; if (ch.activeSelf != fern) ch.SetActive(fern); }   // auch das große Feuer
                }
                if (o.Fein && sichtbar)
                {   // feine Namen, die einen schon gezeigten auf dem Bildschirm überdecken, bleiben verborgen
                    var sp = cam.WorldToScreenPoint(p); float px = o.art == "Menschen" ? 18f : 30f;
                    var r = new Rect(sp.x - o.name.Length * px * 0.28f, sp.y, (o.name.Length + 2) * px * 0.56f, px * 1.2f);
                    foreach (var b in belegt) if (b.Overlaps(r)) { sichtbar = false; break; }
                    if (sichtbar) belegt.Add(r);
                }
                var mr = o.Schild.GetComponent<MeshRenderer>();
                if (mr.enabled != sichtbar) mr.enabled = sichtbar;
                if (sichtbar) o.Schild.rotation = Quaternion.LookRotation(p - cp, cam.transform.up);
                float g = Mathf.Clamp(abst / (Radius * 2.2f), 0.45f, 1.6f);
                if (o.Fein) g = Vector3.Distance(cp, p) / (Radius * 0.3f);   // gleich groß auf dem Bildschirm (rund 18 Bildpunkte)
                o.Schild.localScale = Vector3.one * g;
            }
        }

        /// <summary>Ebene „Jungsteinzeit“ (Schilder und Steinmale) ein- oder ausblenden.</summary>
        public void ZeigeEbenen()
        {
            // J schaltet um: entweder die Fundorte um 21 000 Jahre oder die Orte der jüngeren Steinzeit (sonst überlagern sich die Namen)
            foreach (var o in Orte)
            {
                if (o.Schild == null) continue;
                bool an = o.art == "Jungsteinzeit" ? Jungsteinzeit : o.art == "Menschen" ? !Jungsteinzeit : true;
                if (o.Schild.gameObject.activeSelf != an) o.Schild.gameObject.SetActive(an);
            }
        }

        // ================================================================== Jahreszeiten
        public void Faerbe()
        {
            angewandt = JahreszeitNord;
            // Bodenplatten-Farben sind sRGB; Vertexfarben gehen unverändert in den Shader, also im linearen Farbraum umrechnen
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            var pal = new Color32[Farben.Length];
            for (int i = 0; i < pal.Length; i++) pal[i] = linear ? Farben[i].linear : Farben[i];
            foreach (var t in teile)
            {
                if (t.Farbe == null) continue;
                for (int i = 0; i < t.Farbe.Length; i++)
                    t.Farbe[i] = pal[t.Zone[i] * 12 + SaisonFuer(t.Klima[i]) * 3 + t.Stufe[i]];
                t.Mesh.SetColors(t.Farbe);
            }
            int n = JahreszeitNord, s = JahreszeitSued;
            if (eisNord != null) eisNord.SetActive(n == 3 || n == 0);   // Winter und Frühling: größte Ausdehnung
            if (eisSued != null) eisSued.SetActive(s == 3 || s == 0);
            FaerbePflanzen();
        }

        public bool MeereisNordSichtbar => eisNord != null && eisNord.activeSelf;
        public bool MeereisSuedSichtbar => eisSued != null && eisSued.activeSelf;
    }
}
