using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Treibende Wolke: wandert mit <see cref="Tempo"/> in <see cref="Richtung"/> (bei aktivem
    /// <see cref="Wetter"/> in dessen Windrichtung und mit dem Wind schneller) und kommt, sobald sie
    /// das Wolkenfeld (Kreis um <see cref="Mitte"/> mit <see cref="Radius"/>) verlassen hat, auf der
    /// Gegenseite wieder herein.
    /// </summary>
    public sealed class Wolke : MonoBehaviour
    {
        public Vector3 Richtung = new Vector3(1f, 0f, 0.25f);
        [Tooltip("Einheiten je Sekunde bei Windstille")] public float Tempo = 0.2f;
        public Vector3 Mitte;
        public float Radius = 40f;

        void Update()
        {
            var w = Wetter.Aktiv;
            var dir = w != null ? w.Windrichtung : Richtung; dir.y = 0f;
            if (dir.sqrMagnitude < 1e-6f) return;
            dir.Normalize();
            float tempo = Tempo * (w != null ? w.WolkenTempo : 1f);
            var p = transform.position + dir * (tempo * Time.deltaTime);
            var d = p - Mitte; d.y = 0f;
            if (Vector3.Dot(d, dir) > Radius) p -= dir * (2f * Radius);
            transform.position = p;
        }
    }
}
