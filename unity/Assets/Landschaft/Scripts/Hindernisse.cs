using System;
using System.Collections.Generic;
using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Register der festen Hindernisse (Bäume, Felsen, Zelte, Sträucher) als Kreise in der Ebene, mit einem
    /// Raster für schnelle Nachbarschaftsabfragen. <see cref="Lenke"/> liefert Menschen und Tieren eine
    /// Laufrichtung, die um das nächste Hindernis herumführt (Tangente an den erweiterten Kreis) statt
    /// hindurch; <see cref="Schiebe"/> drückt eine Position aus einem Kreis heraus, falls sie doch hineingerät.
    /// Für Landtiere zählt auch Wasser als Hindernis.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Hindernisse : MonoBehaviour
    {
        [Serializable] public struct Kreis { public float x, z, r; }

        public static Hindernisse Aktiv;
        /// <summary>Zählt bei jeder Änderung hoch; die Wegsuche verwirft dann ihre Raster.</summary>
        public static int Version;
        public List<Kreis> Kreise = new List<Kreis>();
        const float Zelle = 2f;
        Dictionary<long, List<int>> raster;
        float maxR;

        void OnEnable() { Aktiv = this; Baue(); Version++; }
        void OnDisable() { if (Aktiv == this) Aktiv = null; }

        public void Fuege(Vector3 p, float r) { Kreise.Add(new Kreis { x = p.x, z = p.z, r = r }); raster = null; Version++; }

        /// <summary>Entfernt den Kreis, dessen Mitte p am nächsten liegt (innerhalb von weite); z. B. ein gefällter Baum.</summary>
        public static void Entferne(Vector3 p, float weite)
        {
            var h = Aktiv; if (h == null) return;
            int best = -1; float bestD = weite * weite;
            for (int k = 0; k < h.Kreise.Count; k++) { var c = h.Kreise[k]; float dx = c.x - p.x, dz = c.z - p.z, q = dx * dx + dz * dz; if (q < bestD) { bestD = q; best = k; } }
            if (best < 0) return;
            h.Kreise.RemoveAt(best); h.raster = null; Version++;
        }

        /// <summary>Liegt p in einem Hindernis (um rand erweitert)?</summary>
        public static bool Drin(Vector3 p, float rand)
        {
            var h = Aktiv; if (h == null) return false;
            foreach (var k in h.Nahe(p, h.maxR + rand))
            {
                var c = h.Kreise[k]; float R = c.r + rand; float dx = p.x - c.x, dz = p.z - c.z;
                if (dx * dx + dz * dz < R * R) return true;
            }
            return false;
        }

        static long Schluessel(int i, int j) => ((long)i << 32) ^ (uint)j;

        void Baue()
        {
            raster = new Dictionary<long, List<int>>(); maxR = 0f;
            for (int k = 0; k < Kreise.Count; k++)
            {
                var c = Kreise[k]; maxR = Mathf.Max(maxR, c.r);
                int i0 = Mathf.FloorToInt((c.x - c.r) / Zelle), i1 = Mathf.FloorToInt((c.x + c.r) / Zelle);
                int j0 = Mathf.FloorToInt((c.z - c.r) / Zelle), j1 = Mathf.FloorToInt((c.z + c.r) / Zelle);
                for (int i = i0; i <= i1; i++) for (int j = j0; j <= j1; j++)
                {
                    var s = Schluessel(i, j);
                    if (!raster.TryGetValue(s, out var l)) raster[s] = l = new List<int>();
                    l.Add(k);
                }
            }
        }

        static readonly List<int> puffer = new List<int>();

        /// <summary>Indizes aller Kreise, die den Kasten um p (Halbbreite w) berühren könnten.</summary>
        List<int> Nahe(Vector3 p, float w)
        {
            puffer.Clear();
            if (raster == null) Baue();
            int i0 = Mathf.FloorToInt((p.x - w) / Zelle), i1 = Mathf.FloorToInt((p.x + w) / Zelle);
            int j0 = Mathf.FloorToInt((p.z - w) / Zelle), j1 = Mathf.FloorToInt((p.z + w) / Zelle);
            for (int i = i0; i <= i1; i++) for (int j = j0; j <= j1; j++)
                if (raster.TryGetValue(Schluessel(i, j), out var l)) foreach (var k in l) if (!puffer.Contains(k)) puffer.Add(k);
            return puffer;
        }

        /// <summary>
        /// Laufrichtung (Einheitsvektor in der Ebene) von p nach ziel, die dem nächsten Hindernis im Weg ausweicht.
        /// koerper: Halbbreite des Läufers; seite merkt sich, auf welcher Seite zuletzt ausgewichen wurde (gegen Flattern).
        /// land: Wasser zählt als Hindernis.
        /// </summary>
        public static Vector3 Lenke(Vector3 p, Vector3 ziel, float koerper, ref int seite, bool land)
        {
            var d = ziel - p; d.y = 0f;
            float dist = d.magnitude;
            if (dist < 1e-4f) return Vector3.zero;
            d /= dist;
            float sicht = Mathf.Min(1.6f, dist);
            bool gefunden = false; float bestT = float.MaxValue; Vector2 bestC = default; float bestR = 0f;
            var h = Aktiv;
            if (h != null)
            {
                foreach (var k in h.Nahe(p, sicht + h.maxR + koerper))
                {
                    var c = h.Kreise[k]; float R = c.r + koerper;
                    float cx = c.x - p.x, cz = c.z - p.z;
                    // Hindernis, in dem das Ziel selbst liegt (Strauch, an den man herantritt), wird nicht umgangen
                    if ((new Vector2(ziel.x - c.x, ziel.z - c.z)).magnitude < R) continue;
                    float t = cx * d.x + cz * d.z;                    // Abstand entlang der Blickrichtung
                    if (t < -koerper || t > sicht + R) continue;
                    float quer = Mathf.Abs(cx * d.z - cz * d.x);        // seitlicher Abstand von der Laufgeraden
                    if (quer >= R) continue;
                    if (t < bestT) { bestT = t; bestC = new Vector2(c.x, c.z); bestR = R; gefunden = true; }
                }
            }
            if (!gefunden && land && Gelaende.Aktiv != null)
            {
                // Wasser voraus? Dann wie ein Hindernis am Probepunkt behandeln
                var probe = p + d * 0.9f;
                if (Gelaende.HoeheBei(probe) < Gelaende.Aktiv.Wasser + 0.08f) { bestC = new Vector2(probe.x, probe.z); bestR = 0.7f + koerper; bestT = 0.9f; gefunden = true; }
            }
            if (!gefunden) return d;
            var zuC = new Vector2(bestC.x - p.x, bestC.y - p.z); float D = zuC.magnitude;
            if (D < bestR + 0.02f)
            {   // schon im Kreis: seitlich hinaus, nicht zurück
                var raus = D > 1e-3f ? zuC / D : new Vector2(-d.z, d.x);
                var weg = new Vector2(-raus.y, raus.x) * (seite == 0 ? 1 : seite) - raus * 0.3f;
                if (seite == 0) seite = 1;
                return new Vector3(weg.x, 0f, weg.y).normalized;
            }
            // Seite wählen: wo das Ziel liegt; bei fast mittigem Hindernis die gemerkte Seite behalten
            float kreuz = zuC.x * d.z - zuC.y * d.x;    // > 0: Hindernis links der Blickrichtung
            int s = Mathf.Abs(kreuz) < 0.15f * D && seite != 0 ? seite : (kreuz > 0f ? -1 : 1);
            seite = s;
            float theta = Mathf.Asin(Mathf.Clamp01(bestR / D)) + 0.12f;      // Tangente plus etwas Spiel
            float a = Mathf.Atan2(zuC.y, zuC.x) + s * theta;
            return new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
        }

        /// <summary>Drückt p aus jedem Hindernis heraus, in dem es (um koerper verkleinert) steckt.</summary>
        public static Vector3 Schiebe(Vector3 p, float koerper)
        {
            var h = Aktiv; if (h == null) return p;
            foreach (var k in h.Nahe(p, h.maxR + koerper))
            {
                var c = h.Kreise[k]; float R = c.r + koerper * 0.6f;
                float dx = p.x - c.x, dz = p.z - c.z; float D = Mathf.Sqrt(dx * dx + dz * dz);
                if (D >= R || D < 1e-4f) continue;
                p.x = c.x + dx / D * R; p.z = c.z + dz / D * R;
            }
            return p;
        }
    }
}
