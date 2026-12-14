using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Landschaft
{
    /// <summary>
    /// Der Stamm auf der Wanderkarte: eine Gruppe vergrößerter Figuren (Sinnbild, in echter Größe wären sie unsichtbar).
    /// Linksklick auf die Karte: der Stamm sucht einen Weg (A* über die Felder, nicht über Meer und Gletscher; Gebirge,
    /// Steigungen und Wald kosten mehr) und wandert los. Ein Tag dauert <see cref="TagDauer"/> Sekunden, an einem Tag schafft
    /// der Stamm <see cref="KmJeTag"/> km in der Steppe. Rastet er, brennt ein Lagerfeuer.
    /// Tasten: Bild↑/Bild↓ eine Bildschirmseite nach Norden/Süden, F dem Stamm folgen, Pos1 zum Stamm, M nächster Fundort,
    /// J Ebene jüngere Steinzeit, N Namen, 1–4 Jahreszeit, Leertaste Pause, H Hilfe. Die Kamera (W A S D, Rand, Mausrad, Q/E)
    /// ist die <see cref="Spielkamera"/> der Sammel-Testszene.
    /// </summary>
    public sealed class Wanderstamm : MonoBehaviour
    {
        public Wanderkarte Karte;
        public Spielkamera Kamera;
        public Jahresverlauf Jahr;
        [Tooltip("Sekunden je Tag")] public float TagDauer = 2.5f;
        [Tooltip("Tagesstrecke in der Steppe (Jäger und Sammler: 20–30 km)")] public float KmJeTag = 25f;
        public bool Folgen = true, Pause, Hilfe = true;
        public int Tag = 1;
        public float GewandertKm;
        [Tooltip("Strecke Nord–Süd, für die die Kamera eingestellt ist (Dünkirchen bis Pyrenäen)")] public float NordSuedKm = 945f;
        [Tooltip("So viele Bildschirmseiten von Dünkirchen bis zu den Pyrenäen in der Startansicht (seit der Karte mit 500 m je Feld 50 statt 10)")] public float Seiten = 50f;

        readonly List<Vector3> weg = new List<Vector3>();
        int wegIndex;
        float tagZeit, meldungBis;
        string meldung;
        int fundort = -1;
        Transform[] figuren; Vector3[] versatz; Transform feuer;

        public bool Wandert => wegIndex < weg.Count;
        public int WegLaenge => weg.Count;
        public Vector3 Position => transform.position;

        /// <summary>Wie viele Einheiten Gelände (Nord–Süd) eine Bildschirmseite zeigt: senkrechte Bildmitte, Kamera schräg von oben.</summary>
        public static float Seitentiefe(float abstand, float neigung, float fov)
        {
            float h = abstand * Mathf.Sin(neigung * Mathf.Deg2Rad);
            float fern = Mathf.Max(1f, neigung - fov / 2f), nah = Mathf.Min(89.9f, neigung + fov / 2f);
            return h * (1f / Mathf.Tan(fern * Mathf.Deg2Rad) - 1f / Mathf.Tan(nah * Mathf.Deg2Rad));
        }
        /// <summary>Kameraabstand, bei dem eine Seite die gewünschte Tiefe zeigt.</summary>
        public static float AbstandFuerSeite(float tiefe, float neigung, float fov) => tiefe / Seitentiefe(1f, neigung, fov);

        void Awake()
        {
            var liste = new List<Transform>();
            foreach (Transform k in transform) if (k.name.StartsWith("Figur")) liste.Add(k);
            figuren = liste.ToArray(); versatz = new Vector3[figuren.Length];
            for (int i = 0; i < figuren.Length; i++) versatz[i] = figuren[i].localPosition;
            feuer = transform.Find("Lagerfeuer");
        }

        void Start()
        {
            if (Karte == null) Karte = Wanderkarte.Aktiv;
            if (Karte != null && !Karte.Geladen) Karte.Lade();
            Stelle(transform.position);
            if (Kamera != null) { Kamera.Ziel = transform.position; }
            if (Jahr != null) Jahr.JahreszeitDauer = 91f * TagDauer;
        }

        void Stelle(Vector3 p)
        {
            if (Karte != null) p.y = Karte.OberflaecheBei(p);
            transform.position = p;
        }

        // ================================================================== Wegsuche
        float Kosten(int j, int i)
        {
            int z = Karte.ZoneFeld(j, i);
            return z == Wanderkarte.GEBIRGE ? 3f : z == Wanderkarte.WALD ? 1.4f : z == Wanderkarte.TAIGA ? 1.2f : z == Wanderkarte.KIES ? 1.3f : z == Wanderkarte.TUNDRA ? 1.1f : 1f;
        }

        /// <summary>Felder je Block der Wegsuche: gesucht wird auf Blöcken zu etwa 2,5 km (bei 500 m je Feld 5 × 5 Felder), sonst wären es 11 Mio. Knoten.</summary>
        public int Raster => Karte == null ? 1 : Mathf.Max(1, Mathf.RoundToInt(2.5f / Karte.Km));

        /// <summary>A* über Blöcke von <see cref="Raster"/> × <see cref="Raster"/> Feldern (8 Nachbarn; ein Block ist begehbar, wenn sein mittleres Feld es ist).
        /// Liefert Felder vom Start über die Blockmitten bis zum Ziel oder null.</summary>
        public List<Vector2Int> SucheWeg(Vector2Int von, Vector2Int nach)
        {
            if (Karte == null || !Karte.Begehbar(nach.x, nach.y) || !Karte.Begehbar(von.x, von.y)) return null;
            int r = Raster, w = (Karte.Breite + r - 1) / r, h = (Karte.Tiefe + r - 1) / r, n = w * h;
            System.Func<int, int, Vector2Int> Mitte = (bj, bi) => new Vector2Int(Mathf.Min(bj * r + r / 2, Karte.Breite - 1), Mathf.Min(bi * r + r / 2, Karte.Tiefe - 1));
            var vb = new Vector2Int(von.x / r, von.y / r); var nb = new Vector2Int(nach.x / r, nach.y / r);
            System.Func<int, int, bool> Frei = (bj, bi) =>
            {
                if (bj < 0 || bi < 0 || bj >= w || bi >= h) return false;
                if ((bj == vb.x && bi == vb.y) || (bj == nb.x && bi == nb.y)) return true;
                var m = Mitte(bj, bi); return Karte.Begehbar(m.x, m.y);
            };
            var g = new float[n]; var vor = new int[n]; var zu = new bool[n];
            for (int k = 0; k < n; k++) { g[k] = float.MaxValue; vor[k] = -1; }
            var heap = new Haufen();
            int s = vb.y * w + vb.x, ziel = nb.y * w + nb.x;
            g[s] = 0f; heap.Rein(s, H(vb, nb));
            int[] dj = { 1, -1, 0, 0, 1, 1, -1, -1 }, di = { 0, 0, 1, -1, 1, -1, 1, -1 };
            while (heap.Anzahl > 0)
            {
                int k = heap.Raus();
                if (zu[k]) continue;
                if (k == ziel) break;
                zu[k] = true;
                int i = k / w, j = k % w;
                var mk = Mitte(j, i); float hk = Karte.HoeheM(mk.x + 0.5f, mk.y + 0.5f);
                for (int q = 0; q < 8; q++)
                {
                    int jj = j + dj[q], ii = i + di[q];
                    if (!Frei(jj, ii)) continue;
                    int kk = ii * w + jj; if (zu[kk]) continue;
                    // diagonal nur, wenn keine Ecke abgeschnitten wird
                    if (q >= 4 && (!Frei(jj, i) || !Frei(j, ii))) continue;
                    var mm = Mitte(jj, ii);
                    float d = q < 4 ? 1f : 1.4142f;
                    float steig = Mathf.Abs(Karte.HoeheM(mm.x + 0.5f, mm.y + 0.5f) - hk) / (150f * r * Karte.Km / 2.5f);   // je 2,5 km wie früher je Feld
                    float ng = g[k] + d * Kosten(mm.x, mm.y) * (1f + steig);
                    if (ng < g[kk]) { g[kk] = ng; vor[kk] = k; heap.Rein(kk, ng + H(new Vector2Int(jj, ii), nb)); }
                }
            }
            if (vor[ziel] < 0 && ziel != s) return null;
            var bloecke = new List<int>();
            for (int k = ziel; k >= 0; k = vor[k]) { bloecke.Add(k); if (k == s) break; }
            bloecke.Reverse();
            var aus = new List<Vector2Int> { von };
            for (int b = 1; b + 1 < bloecke.Count; b++) aus.Add(Mitte(bloecke[b] % w, bloecke[b] / w));
            if (nach != von) aus.Add(nach);
            return aus;
        }
        static float H(Vector2Int a, Vector2Int b) => Vector2Int.Distance(a, b);

        sealed class Haufen
        {
            readonly List<int> k = new List<int>(); readonly List<float> p = new List<float>();
            public int Anzahl => k.Count;
            public void Rein(int key, float prio)
            {
                k.Add(key); p.Add(prio); int i = k.Count - 1;
                while (i > 0) { int e = (i - 1) / 2; if (p[e] <= p[i]) break; Tausch(i, e); i = e; }
            }
            public int Raus()
            {
                int r = k[0]; int l = k.Count - 1; k[0] = k[l]; p[0] = p[l]; k.RemoveAt(l); p.RemoveAt(l);
                int i = 0;
                while (true)
                {
                    int a = 2 * i + 1, b = a + 1, m = i;
                    if (a < k.Count && p[a] < p[m]) m = a; if (b < k.Count && p[b] < p[m]) m = b;
                    if (m == i) break; Tausch(i, m); i = m;
                }
                return r;
            }
            void Tausch(int a, int b) { (k[a], k[b]) = (k[b], k[a]); (p[a], p[b]) = (p[b], p[a]); }
        }

        /// <summary>Wanderziel setzen. Liegt es auf Meer oder Eis, nimmt der Stamm das nächste begehbare Feld.</summary>
        public bool Ziel(Vector3 p)
        {
            if (Karte == null) return false;
            var nach = new Vector2Int(Mathf.Clamp((int)p.x, 0, Karte.Breite - 1), Mathf.Clamp((int)p.z, 0, Karte.Tiefe - 1));
            if (!Karte.Begehbar(nach.x, nach.y))
            {
                bool gefunden = false;
                for (int r = 1; r <= 8 && !gefunden; r++)
                    for (int a = -r; a <= r && !gefunden; a++)
                        for (int b = -r; b <= r && !gefunden; b++)
                            if (Karte.Begehbar(nach.x + a, nach.y + b)) { nach = new Vector2Int(nach.x + a, nach.y + b); gefunden = true; }
                if (!gefunden) { Melde("Dorthin kommt der Stamm nicht: Meer oder Gletscher."); return false; }
            }
            var pos = transform.position;
            var von = new Vector2Int(Mathf.Clamp((int)pos.x, 0, Karte.Breite - 1), Mathf.Clamp((int)pos.z, 0, Karte.Tiefe - 1));
            var felder = SucheWeg(von, nach);
            if (felder == null) { Melde("Kein Weg dorthin: Meer oder Gletscher versperren ihn."); return false; }
            weg.Clear(); wegIndex = 0;
            for (int i = 1; i < felder.Count; i++) weg.Add(new Vector3(felder[i].x + 0.5f, 0, felder[i].y + 0.5f));
            bool imZielfeld = p.x >= nach.x && p.x < nach.x + 1 && p.z >= nach.y && p.z < nach.y + 1;
            if (imZielfeld) weg.Add(new Vector3(p.x, 0, p.z));   // genau an den geklickten Punkt
            float km = 0f; var a0 = pos; foreach (var q in weg) { km += Karte.AbstandKm(a0, q); a0 = q; }
            Melde($"Der Stamm bricht auf: {km:N0} km, etwa {Mathf.CeilToInt(km / KmJeTag)} Tage.");
            return true;
        }

        void Melde(string s) { meldung = s; meldungBis = Time.unscaledTime + 4f; }

        // ================================================================== Ablauf
        /// <summary>Einen Schritt der Wanderung rechnen (dt in Sekunden Spielzeit).</summary>
        public void Schritt(float dt)
        {
            if (Karte == null || dt <= 0f) return;
            tagZeit += dt;
            while (tagZeit >= TagDauer) { tagZeit -= TagDauer; Tag++; }
            if (Wandert)
            {
                var p = transform.position; var ziel = weg[wegIndex];
                int z = Karte.ZoneBei(p.x, p.z);
                float kosten = z == Wanderkarte.GEBIRGE ? 3f : z == Wanderkarte.WALD ? 1.4f : z == Wanderkarte.TAIGA ? 1.2f : z == Wanderkarte.KIES ? 1.3f : z == Wanderkarte.TUNDRA ? 1.1f : 1f;
                float tempo = KmJeTag / Karte.Km / TagDauer / kosten;          // Einheiten je Sekunde
                var flach = new Vector3(ziel.x - p.x, 0, ziel.z - p.z);
                float schritt = tempo * dt;
                if (flach.magnitude <= schritt) { GewandertKm += flach.magnitude * Karte.Km; p.x = ziel.x; p.z = ziel.z; wegIndex++; }
                else { var d = flach.normalized * schritt; p += d; GewandertKm += schritt * Karte.Km; }
                if (flach.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flach), 1f - Mathf.Exp(-8f * dt));
                Stelle(p);
                if (!Wandert) Melde($"Der Stamm schlägt sein Lager auf. Tag {Tag}.");
            }
            Figuren(dt);
        }

        float gang;
        void Figuren(float dt)
        {
            if (figuren == null) return;
            if (feuer != null && feuer.gameObject.activeSelf == Wandert) feuer.gameObject.SetActive(!Wandert);
            gang += dt * (Wandert ? 9f : 0f);
            for (int i = 0; i < figuren.Length; i++)
            {
                if (figuren[i] == null) continue;
                var v = versatz[i];
                var welt = transform.TransformPoint(new Vector3(v.x, 0, v.z));
                float boden = Karte != null ? Karte.OberflaecheBei(welt) : transform.position.y;
                float hub = Wandert ? Mathf.Abs(Mathf.Sin(gang + i * 1.7f)) * 0.08f : 0f;
                figuren[i].position = new Vector3(welt.x, boden + hub, welt.z);
                // rastend: zum Feuer blicken
                figuren[i].rotation = Wandert ? transform.rotation : Quaternion.LookRotation(new Vector3(-v.x, 0, -v.z).sqrMagnitude > 1e-4f ? transform.rotation * new Vector3(-v.x, 0, -v.z) : transform.forward);
            }
            if (feuer != null) feuer.position = new Vector3(transform.position.x, Karte != null ? Karte.OberflaecheBei(transform.position) : transform.position.y, transform.position.z);
        }

        void Update()
        {
            if (Karte == null) return;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current; var ms = Mouse.current;
            if (kb != null)
            {
                if (kb.spaceKey.wasPressedThisFrame) Pause = !Pause;
                if (kb.fKey.wasPressedThisFrame) Folgen = !Folgen;
                if (kb.homeKey.wasPressedThisFrame && Kamera != null) { Kamera.Ziel = transform.position; Folgen = true; }
                if (kb.hKey.wasPressedThisFrame) Hilfe = !Hilfe;
                if (kb.nKey.wasPressedThisFrame) Karte.Beschriftung = !Karte.Beschriftung;
                if (kb.jKey.wasPressedThisFrame) { Karte.Jungsteinzeit = !Karte.Jungsteinzeit; fundort = -1; }
                if (kb.mKey.wasPressedThisFrame) NaechsterFundort();
                if (kb.kKey.wasPressedThisFrame) Karte.ZeigeKueste(!Karte.HeutigeKueste);
                if (kb.pageUpKey.wasPressedThisFrame) Blaettern(1);
                if (kb.pageDownKey.wasPressedThisFrame) Blaettern(-1);
                if (Jahr != null)
                {
                    if (kb.digit1Key.wasPressedThisFrame) Jahr.Setze(0); if (kb.digit2Key.wasPressedThisFrame) Jahr.Setze(1);
                    if (kb.digit3Key.wasPressedThisFrame) Jahr.Setze(2); if (kb.digit4Key.wasPressedThisFrame) Jahr.Setze(3);
                }
                if (kb.wKey.isPressed || kb.aKey.isPressed || kb.sKey.isPressed || kb.dKey.isPressed || kb.upArrowKey.isPressed || kb.downArrowKey.isPressed || kb.leftArrowKey.isPressed || kb.rightArrowKey.isPressed) Folgen = false;
            }
            if (ms != null && ms.leftButton.wasPressedThisFrame && !UeberHilfe(ms.position.ReadValue()))
            {
                var cam = Kamera != null ? Kamera.GetComponent<Camera>() : Camera.main;
                if (cam != null && Treffer(cam.ScreenPointToRay(ms.position.ReadValue()), out var p)) { if (Ziel(p)) Folgen = true; }
            }
#endif
            if (Jahr != null) Jahr.Laufen = !Pause;
            Schritt(Pause ? 0f : Time.deltaTime);
            if (Folgen && Kamera != null)
                Kamera.Ziel = Vector3.Lerp(Kamera.Ziel, transform.position, 1f - Mathf.Exp(-4f * Time.unscaledDeltaTime));
        }

        /// <summary>Strahl gegen das Gelände (Schritte, dann Halbieren).</summary>
        public bool Treffer(Ray ray, out Vector3 punkt)
        {
            punkt = default;
            float t = 0f, schritt = 0.5f, vorher = 0f;
            for (int i = 0; i < 6000; i++)
            {
                var p = ray.GetPoint(t);
                if (p.y <= Karte.OberflaecheBei(p))
                {
                    float a = vorher, b = t;
                    for (int k = 0; k < 20; k++) { float m = (a + b) * 0.5f; var q = ray.GetPoint(m); if (q.y <= Karte.OberflaecheBei(q)) b = m; else a = m; }
                    punkt = ray.GetPoint(b); return punkt.x >= 0 && punkt.z >= 0 && punkt.x < Karte.Breite && punkt.z < Karte.Tiefe;
                }
                vorher = t; t += schritt; schritt = Mathf.Min(4f, schritt * 1.01f);
            }
            return false;
        }

        /// <summary>Eine Bildschirmseite nach Norden (+1) oder Süden (−1) blättern.</summary>
        public void Blaettern(int richtung)
        {
            if (Kamera == null) return;
            var cam = Kamera.GetComponent<Camera>();
            float tiefe = Seitentiefe(Kamera.Abstand, Kamera.Neigung, cam != null ? cam.fieldOfView : 40f);
            var vorn = Quaternion.Euler(0, Kamera.Drehung, 0) * Vector3.forward;
            Kamera.Ziel += vorn * tiefe * richtung; Folgen = false;
        }

        List<Wanderkarte.Ort> Fundorte() => Karte.Orte.FindAll(o => o.art == (Karte.Jungsteinzeit ? "Jungsteinzeit" : "Menschen"));
        void NaechsterFundort()
        {
            var l = Fundorte(); if (l.Count == 0 || Kamera == null) return;
            fundort = (fundort + 1) % l.Count; var o = l[fundort];
            Kamera.Ziel = new Vector3(o.x, Karte.OberflaecheBei(new Vector3(o.x, 0, o.z)), o.z); Folgen = false;
            Melde($"{o.name}, vor {o.alter:N0} Jahren: {o.fund}");
        }

        /// <summary>Nächster Fundort der gezeigten Ebene und Abstand in km.</summary>
        public Wanderkarte.Ort NaechsterOrt(Vector3 p, out float km)
        {
            km = float.MaxValue; Wanderkarte.Ort best = null;
            foreach (var o in Fundorte()) { float d = Karte.AbstandKm(p, new Vector3(o.x, 0, o.z)); if (d < km) { km = d; best = o; } }
            return best;
        }

        // ================================================================== Anzeige
        Rect Kasten => new Rect(10, 10, 560, Hilfe ? 196 : 112);
        bool UeberHilfe(Vector2 maus) => Kasten.Contains(new Vector2(maus.x, Screen.height - maus.y));

        void OnGUI()
        {
            if (Karte == null) return;
            var p = transform.position;
            var ll = Karte.LaengeBreite(p.x, p.z);
            int z = Karte.ZoneBei(p.x, p.z);
            float hm = Karte.HoeheM(p.x, p.z);
            var o = NaechsterOrt(p, out float km);
            string jz = Jahr != null ? new[] { "Frühling", "Sommer", "Herbst", "Winter" }[Jahr.Jahreszeit] : "";
            var t = $"<b>Wanderkarte Frankreich, vor 21 000 Jahren</b>   1 Feld = {Karte.Km:0.#} km\n" +
                    $"Tag {Tag} · {jz} · {GewandertKm:N0} km gewandert{(Wandert ? " · unterwegs" : " · rastet")}{(Pause ? " · <b>Pause</b>" : "")}\n" +
                    $"Hier: {Wanderkarte.ZonenNamen[z]}, {hm:N0} m über dem heutigen Meer · {ll.y:0.00}° N, {Mathf.Abs(ll.x):0.00}° {(ll.x >= 0 ? "O" : "W")}\n" +
                    (o != null ? $"Nächster {(Karte.Jungsteinzeit ? "Ort der Jungsteinzeit" : "Fundort")}: {o.name}, {km:N0} km" : "");
            if (Hilfe)
                t += "\n<size=11>Linksklick: hinwandern · W A S D / Rand: Karte schieben · Mausrad: Zoom · Q/E drehen\n" +
                     "Bild↑/Bild↓: eine Bildschirmseite · F folgen · Pos1 zum Stamm · M Fundorte · J Jungsteinzeit · N Namen\n" +
                     "1–4 Jahreszeit · Leertaste Pause · H Hilfe</size>";
            if (meldung != null && Time.unscaledTime < meldungBis) t += $"\n<color=#ffd27a>{meldung}</color>";
            var stil = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, richText = true, fontSize = 13, wordWrap = true };
            GUI.Box(Kasten, t, stil);
        }
    }
}
