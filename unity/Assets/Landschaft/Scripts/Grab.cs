using System.Collections.Generic;
using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Grabhügel eines Verstorbenen: flache Erdkuppel, darauf und am Rand Steine und Kiesel aus dem Modellkatalog (ohne
    /// Katalog graue Brocken), am Kopfende ein aufrechter Stein. Liegt als „Grab_&lt;Name&gt;“ in der Welt und ist anklickbar.
    /// </summary>
    public static class Grab
    {
        static readonly Dictionary<string, string> texte = new Dictionary<string, string>();
        public static readonly List<GameObject> Alle = new List<GameObject>();

        /// <summary>„Grab von Wilhelm (29), verhungert am Tag 3“.</summary>
        public static string Text(string objektName) => texte.TryGetValue(objektName, out var t) ? t : "Grab";

        public static GameObject Errichte(Vector3 ort, Quaternion richtung, string wer, string grund, int tag)
        {
            string name = "Grab_" + wer.Split(' ')[0];
            var go = new GameObject(name);
            var aw = Object.FindFirstObjectByType<Auswahl>();
            if (aw != null && aw.Welt != null) go.transform.SetParent(aw.Welt, true);
            go.transform.SetPositionAndRotation(Gelaende.AufBoden(ort), Quaternion.Euler(0f, richtung.eulerAngles.y, 0f));
            texte[name] = "Grab von " + wer + ", " + grund + " am Tag " + (tag + 1);
            var katalog = LandschaftModelle.Laden();
            int jz = Jahresverlauf.Aktiv != null ? Jahresverlauf.Aktiv.Jahreszeit : 1;
            var rng = new System.Random(name.GetHashCode());
            Huegel(go.transform, katalog, jz);
            int n = 7 + rng.Next(2);
            for (int i = 0; i < n; i++)
            {   // Oval 1,3 × 0,6 m, außen kleinere Steine
                float w = i / (float)n * Mathf.PI * 2f + (float)rng.NextDouble() * 0.4f;
                var lokal = new Vector3(Mathf.Cos(w) * 0.42f, 0f, Mathf.Sin(w) * 0.74f);
                Stein(go.transform, katalog, jz, i % 3 == 0 ? "Kiesel_01" : i % 2 == 0 ? "Stein_01" : "Stein_02", lokal, 0.55f + 0.3f * (float)rng.NextDouble(), rng);
            }
            Stein(go.transform, katalog, jz, "Stein_01", new Vector3(0f, 0f, 0.05f), 0.9f, rng);
            Stein(go.transform, katalog, jz, "Stein_03", new Vector3(0f, 0f, -0.75f), 0.75f, rng);   // aufrechter Stein am Kopfende
            Alle.Add(go);
            return go;
        }

        /// <summary>Aufgeschüttete Erde: flache achteckige Kuppel (0,9 × 0,22 × 1,5 m) mit harten Kanten wie das Gelände,
        /// Material des Steinmodells in Erdbraun (ohne Katalog ein einfaches Lit-Material).</summary>
        static void Huegel(Transform eltern, LandschaftModelle katalog, int jz)
        {
            const int seg = 8;
            var ringe = new[] { (r: 1f, h: 0f), (r: 0.72f, h: 0.65f), (r: 0f, h: 1f) };
            var ecken = new List<Vector3>(); var dreiecke = new List<int>();
            Vector3 P(int ring, int i) { float w = (i + (ring == 1 ? 0.5f : 0f)) / seg * Mathf.PI * 2f; return new Vector3(Mathf.Cos(w) * ringe[ring].r, ringe[ring].h, Mathf.Sin(w) * ringe[ring].r); }
            void Dreieck(Vector3 a, Vector3 b, Vector3 c) { int k = ecken.Count; ecken.Add(a); ecken.Add(b); ecken.Add(c); dreiecke.Add(k); dreiecke.Add(k + 1); dreiecke.Add(k + 2); }
            for (int i = 0; i < seg; i++)
            {
                int j = (i + 1) % seg;
                Dreieck(P(0, i), P(1, i), P(0, j)); Dreieck(P(0, j), P(1, i), P(1, j));   // Flanke (versetzter Ring: Dreiecksband)
                Dreieck(P(1, i), Vector3.up, P(1, j));                                     // Kuppe
            }
            var netz = new Mesh { name = "Grabhuegel" }; netz.SetVertices(ecken); netz.SetTriangles(dreiecke, 0); netz.RecalculateNormals(); netz.RecalculateBounds();
            var go = new GameObject("Huegel"); go.transform.SetParent(eltern, false);
            go.transform.localScale = new Vector3(0.45f, 0.2f, 0.78f); go.transform.localPosition = Vector3.zero;
            go.transform.position = Gelaende.AufBoden(go.transform.position) - Vector3.up * 0.04f;
            go.AddComponent<MeshFilter>().sharedMesh = netz;
            var mr = go.AddComponent<MeshRenderer>();
            var vorlage = katalog != null ? katalog.Get("Stein_01", jz) : null;
            var quelle = vorlage != null ? vorlage.GetComponentInChildren<Renderer>()?.sharedMaterial : null;
            var mat = quelle != null ? new Material(quelle) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            var erde = new Color(0.42f, 0.31f, 0.2f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", erde); if (mat.HasProperty("_Color")) mat.SetColor("_Color", erde);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", null);
            mr.sharedMaterial = mat;
        }

        static void Stein(Transform eltern, LandschaftModelle katalog, int jz, string modell, Vector3 lokal, float groesse, System.Random rng)
        {
            var vorlage = katalog != null ? katalog.Get(modell, jz) : null;
            GameObject s;
            if (vorlage != null) s = Object.Instantiate(vorlage);
            else
            {
                s = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.Destroy(s.GetComponent<Collider>());
                s.transform.localScale = new Vector3(0.22f, 0.12f, 0.18f);
                var r = s.GetComponent<Renderer>(); r.material.color = new Color(0.52f, 0.5f, 0.47f);
            }
            s.name = modell; s.isStatic = false;
            s.transform.SetParent(eltern, false);
            s.transform.localPosition = lokal; s.transform.localRotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
            s.transform.localScale *= groesse;
            // auf den Hügel legen: Höhe der Kuppel an dieser Stelle (Ellipse 0,45 × 0,78, Scheitel 0,2 m)
            float e = Mathf.Sqrt(lokal.x * lokal.x / (0.45f * 0.45f) + lokal.z * lokal.z / (0.78f * 0.78f));
            float auf = e < 1f ? 0.2f * (e < 0.72f ? 1f - 0.35f * e / 0.72f : 0.65f * (1f - e) / 0.28f) - 0.04f : 0f;
            var welt = s.transform.position; s.transform.position = Gelaende.AufBoden(welt) + Vector3.up * (auf - 0.02f);
        }
    }
}
