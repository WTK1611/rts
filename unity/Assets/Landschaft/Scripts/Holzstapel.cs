using UnityEngine;

namespace Landschaft
{
    // Eigene Datei: Unity speichert MonoBehaviours nur, wenn Datei- und Klassenname übereinstimmen (sonst „Missing Script“ nach dem Laden).
    /// <summary>Holzstapel im Lager: wächst mit dem Holzvorrat des Stammes (leer klein, an der Obergrenze groß).</summary>
    public sealed class Holzstapel : MonoBehaviour
    {
        public string Schluessel = "Holz";
        Vector3 basis; float takt;
        void Start() { basis = transform.localScale; Passe(); }
        void Update() { if ((takt += Time.deltaTime) > 0.5f) { takt = 0f; Passe(); } }
        void Passe()
        {
            var s = Stamm.Aktiv; if (s == null) return;
            int max = Mathf.Max(1, s.Obergrenze(Schluessel)); float f = Mathf.Clamp01((float)s.Wert(Schluessel) / max);
            float k = 0.35f + 0.95f * f;                                   // 0,35 (leer) bis 1,3 (voll)
            transform.localScale = new Vector3(basis.x * Mathf.Lerp(0.7f, 1.15f, f), basis.y * k, basis.z * Mathf.Lerp(0.7f, 1.15f, f));
        }
    }
}
