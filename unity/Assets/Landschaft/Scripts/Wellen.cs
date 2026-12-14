using UnityEngine;

namespace Landschaft
{
    /// <summary>Gezeiten: das Meer hebt und senkt sich langsam, am Strand wandert die Wasserlinie.</summary>
    public sealed class Wellen : MonoBehaviour
    {
        public float Hub = 0.06f, Periode = 9f;
        float grund;
        void Start() { grund = transform.position.y; }
        void Update()
        {
            var p = transform.position; var w = Wetter.Aktiv;
            float hub = Hub * (w != null ? 1f + 1.5f * w.Windstaerke : 1f);
            p.y = grund + Mathf.Sin(Time.time * Mathf.PI * 2f / Periode) * hub + Mathf.Sin(Time.time * 1.7f) * hub * 0.3f;
            transform.position = p;
        }
    }
}
