using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Ein gefällter Baum: kippt um den Fuß in Fallrichtung, liegt kurz, sinkt ein und verschwindet. An seiner
    /// Stelle entsteht ein Baumstumpf (vier Jahreszeiten-Varianten), der als "Holz sammeln"-Ziel dient. Das
    /// Hindernis des Baums wird entfernt, der Stumpf als kleineres eingetragen.
    /// </summary>
    public sealed class Faellung : MonoBehaviour
    {
        public Vector3 Richtung = Vector3.forward;
        public GameObject[] Stumpf;   // Prefabs je Jahreszeit (aus Befehle)
        public float Kippdauer = 1.8f, Liegedauer = 0.8f, Sinkdauer = 0.6f;
        float t; Quaternion start; Vector3 fuss, skala; int wetterIndex = -1; bool stumpfGesetzt;

        /// <summary>Fällung eines Weltobjekts beginnen; von wo aus gefällt wird, bestimmt die Fallrichtung.</summary>
        public static void Faelle(Transform baum, Vector3 von, GameObject[] stumpf)
        {
            if (baum == null || baum.GetComponent<Faellung>() != null) return;
            var f = baum.gameObject.AddComponent<Faellung>();
            var d = baum.position - von; d.y = 0f; f.Richtung = d.sqrMagnitude > 1e-4f ? d.normalized : baum.forward; f.Stumpf = stumpf;
        }

        void Start()
        {
            start = transform.rotation; fuss = transform.position; skala = transform.localScale;
            name = "Gefaellt_" + name;                                   // kein Ziel mehr für andere Sammler
            if (Hindernisse.Aktiv != null) Hindernisse.Entferne(fuss, 1.5f);
            var w = Wetter.Aktiv; if (w != null) { wetterIndex = w.Baeume.IndexOf(transform); if (wetterIndex >= 0) w.Baeume[wetterIndex] = null; }   // Wind lässt los
            foreach (var tr in GetComponentsInChildren<Transform>(true)) tr.gameObject.isStatic = false;
        }

        void Update()
        {
            t += Time.deltaTime;
            if (t < Kippdauer)
            {   // beschleunigt kippen (quadratisch) bis 88°
                float a = 88f * Mathf.Pow(Mathf.Clamp01(t / Kippdauer), 2f);
                var achse = Vector3.Cross(Vector3.up, Richtung);
                transform.rotation = Quaternion.AngleAxis(a, achse) * start; transform.position = fuss;
            }
            else if (t < Kippdauer + Liegedauer) { if (!stumpfGesetzt) SetzeStumpf(); }
            else if (t < Kippdauer + Liegedauer + Sinkdauer)
            {
                float f = (t - Kippdauer - Liegedauer) / Sinkdauer;
                transform.localScale = skala * (1f - f); transform.position = fuss + Vector3.down * 0.3f * f;
            }
            else Destroy(gameObject);
        }

        void SetzeStumpf()
        {
            stumpfGesetzt = true;
            if (Stumpf == null || Stumpf.Length == 0) return;
            var halter = new GameObject("Baumstumpf_01"); halter.transform.SetParent(transform.parent, false);
            halter.transform.position = fuss; halter.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            var jahr = Jahresverlauf.Aktiv; var satz = new Jahresverlauf.Satz();
            for (int s = 0; s < 4; s++)
            {
                var src = Stumpf[Mathf.Min(s, Stumpf.Length - 1)] ?? Stumpf[0]; if (src == null) continue;
                var inst = Instantiate(src, halter.transform); inst.name = Jahresverlauf.Namen[s];
                inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity;
                inst.SetActive(jahr == null ? s == 1 : s == jahr.Jahreszeit); satz.Varianten[s] = inst;
            }
            if (jahr != null) jahr.Objekte.Add(satz);
            if (Hindernisse.Aktiv != null) Hindernisse.Aktiv.Fuege(fuss, 0.3f);
        }
    }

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
