using System.Collections.Generic;
using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Wegsuche für Menschen: A* auf einem Raster von 0,5 m über dem Gelände. Gesperrt sind Zellen in Hindernissen
    /// (um die Körperbreite erweitert) und im Wasser. Das Ergebnis wird mit Sichtlinien geglättet (nur die
    /// Eckpunkte bleiben). Liegt Start oder Ziel in einem Hindernis (Strauch, an den man herantritt), gilt die
    /// nächste freie Zelle. Ein Raster je Körperklasse (0,25-m-Schritte) wird beim ersten Bedarf gebaut und
    /// nach jeder Hindernisänderung verworfen.
    /// </summary>
    public static class Wegsuche
    {
        public const float Zelle = 0.5f;
        const int MaxKnoten = 40000;
        /// <summary>Zellen um Start und Ziel, in denen der Weg zwischen Hindernissen durchschlüpfen darf (4 × 0,5 m).</summary>
        const int Durchschlupf = 4;
        /// <summary>Zähler für Tests: gefundene und gescheiterte Suchen.</summary>
        public static int Gefunden, Gescheitert;
        /// <summary>Die letzten gescheiterten Suchen (Start → Ziel, Körper, Grund) für Testmeldungen.</summary>
        public static readonly List<string> Fehlschlaege = new List<string>();
        static void Scheitert(Vector3 a, Vector3 b, float koerper, string grund)
        {
            Gescheitert++;
            Fehlschlaege.Add($"({a.x:0.0},{a.z:0.0})→({b.x:0.0},{b.z:0.0}) k{koerper:0.00} {grund}");
            if (Fehlschlaege.Count > 30) Fehlschlaege.RemoveAt(0);
        }

        sealed class Raster
        {
            public int Breite, Tiefe; public float X0, Z0; public bool[] Frei, Eng;
            /// <summary>Zu Fuß noch passierbar (Hindernis nur mit dem Schieberand von 0,6 · Körper, wie <c>Hindernisse.Schiebe</c>).</summary>
            public bool IstEng(int i, int j) => Innen(i, j) && Eng[j * Breite + i];
            public bool Innen(int i, int j) => i >= 0 && j >= 0 && i < Breite && j < Tiefe;
            public bool IstFrei(int i, int j) => Innen(i, j) && Frei[j * Breite + i];
            public Vector2Int Zelle(Vector3 p) => new Vector2Int(Mathf.RoundToInt((p.x - X0) / Wegsuche.Zelle), Mathf.RoundToInt((p.z - Z0) / Wegsuche.Zelle));
            public Vector3 Welt(int i, int j) => new Vector3(X0 + i * Wegsuche.Zelle, 0f, Z0 + j * Wegsuche.Zelle);
        }

        static readonly Dictionary<int, Raster> raster = new Dictionary<int, Raster>();
        static int version = -1;

        /// <summary>Alle Raster verwerfen (nach Änderungen an den Hindernissen).</summary>
        public static void Verwerfen() { raster.Clear(); }

        static Raster Hole(float koerper)
        {
            if (version != Hindernisse.Version) { raster.Clear(); version = Hindernisse.Version; }
            int klasse = Mathf.Max(0, Mathf.RoundToInt(koerper / 0.25f));
            if (raster.TryGetValue(klasse, out var r)) return r;
            var g = Gelaende.Aktiv; if (g == null) return null;
            float rand = klasse * 0.25f + 0.1f;
            float spanne = (g.N - 1) * g.Zelle;
            r = new Raster { X0 = g.Ursprung, Z0 = g.Ursprung, Breite = Mathf.CeilToInt(spanne / Zelle) + 1, Tiefe = Mathf.CeilToInt(spanne / Zelle) + 1 };
            r.Frei = new bool[r.Breite * r.Tiefe]; r.Eng = new bool[r.Breite * r.Tiefe];
            float eng = 0.6f * klasse * 0.25f + 0.05f;
            float wasser = g.Wasser + 0.08f;
            for (int j = 0; j < r.Tiefe; j++) for (int i = 0; i < r.Breite; i++)
            {
                var p = r.Welt(i, j);
                bool land = g.Hoehe(p.x, p.z) >= wasser;
                bool engFrei = land && !Hindernisse.Drin(p, eng);
                r.Eng[j * r.Breite + i] = engFrei; r.Frei[j * r.Breite + i] = engFrei && !Hindernisse.Drin(p, rand);
            }
            raster[klasse] = r;
            return r;
        }

        /// <summary>Nächste freie Zelle um (i, j), Suchradius in Zellen; null, wenn keine.</summary>
        static Vector2Int? FreieZelle(Raster r, Vector2Int c, int radius)
        {
            if (r.IstFrei(c.x, c.y)) return c;
            for (int d = 1; d <= radius; d++)
            {
                Vector2Int? beste = null; float bester = float.MaxValue;
                for (int dj = -d; dj <= d; dj++) for (int di = -d; di <= d; di++)
                {
                    if (Mathf.Max(Mathf.Abs(di), Mathf.Abs(dj)) != d) continue;
                    if (!r.IstFrei(c.x + di, c.y + dj)) continue;
                    float q = di * di + dj * dj; if (q < bester) { bester = q; beste = new Vector2Int(c.x + di, c.y + dj); }
                }
                if (beste != null) return beste;
            }
            return null;
        }

        /// <summary>Weg von start nach ziel als Wegpunkte (ohne start, mit ziel); null, wenn keiner gefunden wurde.</summary>
        public static List<Vector3> Finde(Vector3 start, Vector3 ziel, float koerper, bool durchschlupf = true)
        {
            // erst mit vollem Sicherheitsrand; nur wenn das scheitert, durch zu Fuß passierbare Lücken nahe Start und Ziel
            int vorher = Gescheitert;
            var weg = Suche(start, ziel, koerper, false);
            if (weg != null || !durchschlupf) return weg;
            if (Gescheitert > vorher && Fehlschlaege.Count > 0) { Gescheitert = vorher; Fehlschlaege.RemoveAt(Fehlschlaege.Count - 1); }
            return Suche(start, ziel, koerper, true);
        }

        static List<Vector3> Suche(Vector3 start, Vector3 ziel, float koerper, bool durchschlupf)
        {
            var r = Hole(koerper); if (r == null) return null;
            var a = FreieZelle(r, r.Zelle(start), 6); var b = FreieZelle(r, r.Zelle(ziel), 6);
            var sc = r.Zelle(start); var zc = r.Zelle(ziel);
            // Nahe Start und Ziel darf der Weg durch Lücken, die zu Fuß noch passierbar sind (Schieberand statt vollem
            // Sicherheitsrand): wer zum Pflücken in einen Ring aus Sträuchern gegangen ist, kommt so auch wieder heraus.
            bool Geht(int i, int j) => r.IstFrei(i, j) || (durchschlupf && r.IstEng(i, j) &&
                (Mathf.Max(Mathf.Abs(i - sc.x), Mathf.Abs(j - sc.y)) <= Durchschlupf || Mathf.Max(Mathf.Abs(i - zc.x), Mathf.Abs(j - zc.y)) <= Durchschlupf));
            if (a == null || b == null) { Scheitert(start, ziel, koerper, a == null ? "Start zu" : "Ziel zu"); return null; }
            var s = a.Value; var t = b.Value;
            int n = r.Breite * r.Tiefe;
            var g = new float[n]; var kam = new int[n]; var zu = new bool[n];
            for (int k = 0; k < n; k++) { g[k] = float.MaxValue; kam[k] = -1; }
            var heap = new Heap(); int si = s.y * r.Breite + s.x, ti = t.y * r.Breite + t.x;
            g[si] = 0f; heap.Push(si, Schaetz(s, t)); int besucht = 0; bool ok = false;
            while (heap.Count > 0)
            {
                int k = heap.Pop(); if (zu[k]) continue; zu[k] = true;
                if (k == ti) { ok = true; break; }
                if (++besucht > MaxKnoten) break;
                int i = k % r.Breite, j = k / r.Breite;
                for (int dj = -1; dj <= 1; dj++) for (int di = -1; di <= 1; di++)
                {
                    if (di == 0 && dj == 0) continue;
                    int ni = i + di, nj = j + dj;
                    if (!Geht(ni, nj)) continue;
                    if (di != 0 && dj != 0 && (!Geht(i + di, j) || !Geht(i, j + dj))) continue;   // keine Ecke schneiden
                    int nk = nj * r.Breite + ni; if (zu[nk]) continue;
                    float ng = g[k] + (di != 0 && dj != 0 ? 1.41421f : 1f);
                    if (ng < g[nk]) { g[nk] = ng; kam[nk] = k; heap.Push(nk, ng + Schaetz(new Vector2Int(ni, nj), t)); }
                }
            }
            if (!ok) { Scheitert(start, ziel, koerper, besucht > MaxKnoten ? "zu weit" : "kein Weg"); return null; }
            var zellen = new List<Vector2Int>();
            for (int k = ti; k != -1; k = kam[k]) zellen.Add(new Vector2Int(k % r.Breite, k / r.Breite));
            zellen.Reverse();
            // Glätten: von jedem Punkt so weit wie möglich geradeaus
            var weg = new List<Vector3>(); int von = 0;
            while (von < zellen.Count - 1)
            {
                int bis = zellen.Count - 1;
                while (bis > von + 1 && !Sicht(r, zellen[von], zellen[bis])) bis--;
                weg.Add(r.Welt(zellen[bis].x, zellen[bis].y)); von = bis;
            }
            if (weg.Count == 0) weg.Add(r.Welt(t.x, t.y));
            weg[weg.Count - 1] = new Vector3(ziel.x, 0f, ziel.z);   // das echte Ziel, auch in einem Hindernis (Strauch)
            Gefunden++;
            return weg;
        }

        static float Schaetz(Vector2Int a, Vector2Int b) { int dx = Mathf.Abs(a.x - b.x), dz = Mathf.Abs(a.y - b.y); return Mathf.Max(dx, dz) + 0.41421f * Mathf.Min(dx, dz); }

        /// <summary>Freie Sichtlinie zwischen zwei Zellen (Abtastung alle halbe Zelle).</summary>
        static bool Sicht(Raster r, Vector2Int a, Vector2Int b)
        {
            int n = Mathf.Max(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y)) * 2;
            for (int k = 1; k < n; k++)
            {
                float f = (float)k / n; float x = a.x + (b.x - a.x) * f, z = a.y + (b.y - a.y) * f;
                if (!r.IstFrei(Mathf.RoundToInt(x), Mathf.RoundToInt(z))) return false;
                if (!r.IstFrei(Mathf.FloorToInt(x), Mathf.FloorToInt(z)) || !r.IstFrei(Mathf.CeilToInt(x), Mathf.CeilToInt(z))) return false;
            }
            return true;
        }

        /// <summary>Ist das Ziel von start aus erreichbar (Weg vorhanden)?</summary>
        public static bool Erreichbar(Vector3 start, Vector3 ziel, float koerper) => Finde(start, ziel, koerper) != null;

        sealed class Heap
        {
            readonly List<(int k, float f)> h = new List<(int, float)>();
            public int Count => h.Count;
            public void Push(int k, float f) { h.Add((k, f)); int i = h.Count - 1; while (i > 0) { int p = (i - 1) / 2; if (h[p].f <= h[i].f) break; (h[p], h[i]) = (h[i], h[p]); i = p; } }
            public int Pop()
            {
                int k = h[0].k; var last = h[h.Count - 1]; h.RemoveAt(h.Count - 1);
                if (h.Count > 0) { h[0] = last; int i = 0; while (true) { int l = 2 * i + 1, rr = l + 1, m = i; if (l < h.Count && h[l].f < h[m].f) m = l; if (rr < h.Count && h[rr].f < h[m].f) m = rr; if (m == i) break; (h[m], h[i]) = (h[i], h[m]); i = m; } }
                return k;
            }
        }
    }
}
