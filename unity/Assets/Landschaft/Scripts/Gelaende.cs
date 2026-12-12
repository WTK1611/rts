using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Höhenfeld der Testwelt: ein Raster aus N × N Knoten mit Zellweite <see cref="Zelle"/>, dessen
    /// Dreiecke genau so geteilt sind wie das Geländemesh (<see cref="Diagonale"/>). <see cref="Hoehe"/>
    /// liefert die Bodenhöhe an jeder Stelle, damit Figuren beim Laufen Hügel und Senken folgen.
    /// Das Editor-Skript füllt die Knoten und baut daraus das Mesh.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Gelaende : MonoBehaviour
    {
        public static Gelaende Aktiv { get; private set; }

        [Tooltip("Knoten je Achse")] public int N = 2;
        public float Zelle = 1f;
        [Tooltip("x und z des ersten Knotens")] public float Ursprung = 0f;
        [Tooltip("Wasserspiegel")] public float Wasser = -0.45f;
        [HideInInspector] public float[] Hoehen = new float[4];   // Index j * N + i

        void OnEnable() { Aktiv = this; }
        void OnDisable() { if (Aktiv == this) Aktiv = null; }

        /// <summary>true: Zelle (i,j) ist entlang a–d geteilt (links unten nach rechts oben), sonst b–c.</summary>
        public static bool Diagonale(int i, int j) => (((i * 73856093) ^ (j * 19349663)) & 1) == 0;

        public float Knoten(int i, int j)
        {
            i = Mathf.Clamp(i, 0, N - 1); j = Mathf.Clamp(j, 0, N - 1);
            return Hoehen[j * N + i];
        }

        public float Hoehe(float x, float z)
        {
            float fx = (x - Ursprung) / Zelle, fz = (z - Ursprung) / Zelle;
            int i = Mathf.Clamp(Mathf.FloorToInt(fx), 0, N - 2), j = Mathf.Clamp(Mathf.FloorToInt(fz), 0, N - 2);
            float u = Mathf.Clamp01(fx - i), v = Mathf.Clamp01(fz - j);
            float ha = Knoten(i, j), hb = Knoten(i + 1, j), hc = Knoten(i, j + 1), hd = Knoten(i + 1, j + 1);
            if (Diagonale(i, j))
                return u > v ? ha + (hb - ha) * u + (hd - hb) * v : ha + (hc - ha) * v + (hd - hc) * u;
            return u + v < 1f ? ha + (hb - ha) * u + (hc - ha) * v : hd + (hb - hd) * (1f - v) + (hc - hd) * (1f - u);
        }

        public static float HoeheBei(Vector3 p) => Aktiv != null ? Aktiv.Hoehe(p.x, p.z) : p.y;

        /// <summary>Punkt auf die Bodenhöhe setzen (ohne Gelände unverändert).</summary>
        public static Vector3 AufBoden(Vector3 p) { p.y = HoeheBei(p); return p; }
    }
}
