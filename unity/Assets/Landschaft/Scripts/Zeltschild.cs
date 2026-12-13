using System.Collections.Generic;
using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Schild über einem Zelt: die Namen aller, die gerade darin liegen (Person.ImZelt und dieses Zelt als Sammler- oder
    /// Begleiterzelt), einer je Zeile. Die Namensschilder der Personen sind im Zelt aus, damit sie nicht übereinander liegen;
    /// dieses Schild zeigt stattdessen, wer drin ist. Zur Kamera gedreht, wächst mit der Entfernung, ab 45 m aus.
    /// </summary>
    public sealed class Zeltschild : MonoBehaviour
    {
        public float Sichtweite = 45f;
        public Color Farbe = new Color(1f, 0.88f, 0.62f);
        /// <summary>Der angezeigte Text (für Tests): Namen, je Zeile einer; leer, wenn niemand drin ist.</summary>
        public string Text { get; private set; } = "";
        Transform schildT; TextMesh schild, schatten; float takt;
        readonly List<string> namen = new List<string>();

        void Start()
        {
            float top = 0f; foreach (var r in GetComponentsInChildren<Renderer>()) top = Mathf.Max(top, r.bounds.max.y - transform.position.y);
            var go = new GameObject("Zeltschild"); go.layer = Person.Schildebene;
            schildT = go.transform; schildT.SetParent(transform, false); schildT.position = transform.position + Vector3.up * (Mathf.Max(top, 1f) + 0.25f);
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            schild = Text3D(go, font, Farbe);
            var sg = new GameObject("Schatten"); sg.layer = Person.Schildebene; sg.transform.SetParent(schildT, false); sg.transform.localPosition = new Vector3(0.02f, -0.02f, 0.01f);
            schatten = Text3D(sg, font, new Color(0f, 0f, 0f, 0.85f));
            go.SetActive(false);
        }

        static TextMesh Text3D(GameObject go, Font font, Color farbe)
        {
            var t = go.AddComponent<TextMesh>();
            t.fontSize = 56; t.characterSize = 0.014f; t.anchor = TextAnchor.LowerCenter; t.alignment = TextAlignment.Center; t.lineSpacing = 0.9f;
            t.color = farbe; t.font = font; t.fontStyle = FontStyle.Bold;
            var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = font.material; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            return t;
        }

        /// <summary>Wer liegt in diesem Zelt? Namen alphabetisch.</summary>
        public List<string> Bewohner()
        {
            namen.Clear();
            foreach (var p in Person.Alle)
            {
                if (p == null || !p.ImZelt) continue;
                var s = p.GetComponent<Sammler>(); var b = p.GetComponent<Begleiter>();
                var zelt = b != null && b.Zelt != null ? b.Zelt : s != null ? s.Zelt : null;   // Kinder: das Zelt des Begleiters
                if (zelt == transform) namen.Add(p.Name);
            }
            namen.Sort(string.CompareOrdinal);
            return namen;
        }

        void LateUpdate()
        {
            if (schildT == null) return;
            if ((takt -= Time.deltaTime) <= 0f)
            {
                takt = 0.5f;
                Text = string.Join("\n", Bewohner());
                if (schild.text != Text) { schild.text = Text; schatten.text = Text; }
            }
            var cam = Camera.main; if (cam == null) return;
            float d = Vector3.Distance(cam.transform.position, schildT.position);
            bool sichtbar = Text.Length > 0 && d < Sichtweite;
            if (schildT.gameObject.activeSelf != sichtbar) schildT.gameObject.SetActive(sichtbar);
            if (!sichtbar) return;
            schildT.rotation = Quaternion.LookRotation(schildT.position - cam.transform.position, Vector3.up);
            schildT.localScale = Vector3.one * Mathf.Clamp(d / 10f, 1f, 4f) / Mathf.Max(0.01f, transform.lossyScale.y);   // fern größer; Zeltmaßstab ausgleichen
        }
    }
}
