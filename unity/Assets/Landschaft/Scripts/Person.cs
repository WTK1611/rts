using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Ein Stammesmitglied: Name aus den Pools des Webspiels (<see cref="Namen"/>), Geschlecht und Gruppe (Männer,
    /// Frauen, Kinder). Zeigt den Namen als Schild über dem Kopf, das sich immer zur Kamera dreht und mit der
    /// Entfernung mitwächst, damit es lesbar bleibt; ab <see cref="Sichtweite"/> wird es ausgeblendet.
    /// </summary>
    public sealed class Person : MonoBehaviour
    {
        public string Name = "Unbekannt";
        public bool Maennlich = true;
        [Tooltip("Maenner, Frauen oder Kinder: so zählt der Stamm")] public string Gruppe = "Maenner";
        public float Hoehe = 0.85f;
        [Tooltip("Alter in Jahren")] public int Alter = 25;
        [Tooltip("Modellname, z. B. Frau_01, Kind_M")] public string Modell = "";
        public float Sichtweite = 45f;
        public Color Farbe = Color.white;

        TextMesh schild; Transform schildT;
        public static readonly System.Collections.Generic.List<Person> Alle = new System.Collections.Generic.List<Person>();
        void OnEnable() { Alle.Add(this); }
        void OnDisable() { Alle.Remove(this); }

        /// <summary>Verfassung 0 … 1 aus Hunger, Durst und Alter des Stammes-Zustands.</summary>
        public float Verfassung()
        {
            float v = 1f; var st = Stamm.Aktiv;
            if (st != null) { if (st.Hunger) v -= 0.4f; if (st.Durst) v -= 0.3f; }
            if (Alter >= 55) v -= 0.1f; else if (Alter <= 4) v -= 0.05f;
            return Mathf.Clamp01(v);
        }
        public string VerfassungText() { float v = Verfassung(); return v >= 0.8f ? "Gut" : v >= 0.5f ? "Angeschlagen" : "Schlecht"; }
        public string Altersklasse => Alter <= 4 ? "Kleinkind" : Alter <= 11 ? "Kind" : Alter <= 17 ? "Jugendlich" : Alter < 55 ? "Erwachsen" : "Alt";
        /// <summary>Was die Person gerade tut (Sammler-Zustand oder Handwerker-Rezept).</summary>
        public string Taetigkeit()
        {
            var h = GetComponent<Handwerker>(); if (h != null && !string.IsNullOrEmpty(h.Aktuell)) return "Stellt her: " + h.Aktuell;
            var s = GetComponent<Sammler>();
            if (s != null)
                switch (s.Tut)
                {
                    case "Hin": return "Unterwegs zur Arbeit"; case "Arbeiten": return "Arbeitet"; case "Zurueck": return "Bringt die Beute heim";
                    case "Abladen": return "Lädt ab"; case "Warten": return "Rastet"; case "ZumSchlafplatz": return "Geht schlafen"; case "Schlafen": return "Schläft";
                }
            return "Hält sich im Lager auf";
        }
        /// <summary>Ebene der Namensschilder: Porträt- und Minikartenkameras lassen sie weg. Ebene „Namensschilder“, sonst „Ignore Raycast“.</summary>
        public static int Schildebene { get { int e = LayerMask.NameToLayer("Namensschilder"); return e >= 0 ? e : 2; } }
        public static string NameVon(Component c) { var p = c != null ? c.GetComponent<Person>() : null; return p != null ? p.Name : c != null ? c.name : "?"; }

        void Start()
        {
            // Höhe aus den Renderern (Kopfoberkante) plus Abstand
            float top = 0f; foreach (var r in GetComponentsInChildren<Renderer>()) top = Mathf.Max(top, r.bounds.max.y - transform.position.y);
            if (top > 0f) Hoehe = top + 0.12f;
            var go = new GameObject("Namensschild");
            go.layer = Schildebene;
            schildT = go.transform; schildT.SetParent(transform, false); schildT.localPosition = new Vector3(0f, Hoehe, 0f);
            schild = go.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            schild.text = Name; schild.fontSize = 64; schild.characterSize = 0.016f; schild.anchor = TextAnchor.LowerCenter; schild.alignment = TextAlignment.Center;
            schild.color = Farbe; schild.font = font; schild.fontStyle = FontStyle.Bold;
            var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = font.material; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            // dunkler Schatten dahinter, damit der Name auch vor hellem Gras lesbar bleibt
            var sg = new GameObject("Schatten"); sg.layer = Schildebene; sg.transform.SetParent(schildT, false); sg.transform.localPosition = new Vector3(0.02f, -0.02f, 0.01f);
            var sch = sg.AddComponent<TextMesh>(); sch.text = Name; sch.fontSize = 64; sch.characterSize = 0.016f; sch.anchor = TextAnchor.LowerCenter; sch.alignment = TextAlignment.Center;
            sch.color = new Color(0f, 0f, 0f, 0.85f); sch.font = font; sch.fontStyle = FontStyle.Bold;
            var smr = sg.GetComponent<MeshRenderer>(); smr.sharedMaterial = font.material; smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; smr.receiveShadows = false;
        }

        void LateUpdate()
        {
            if (schildT == null) return;
            var cam = Camera.main; if (cam == null) return;
            float d = Vector3.Distance(cam.transform.position, schildT.position);
            bool sichtbar = d < Sichtweite;
            if (schild.gameObject.activeSelf != sichtbar) schild.gameObject.SetActive(sichtbar);
            if (!sichtbar) return;
            schildT.rotation = Quaternion.LookRotation(schildT.position - cam.transform.position, Vector3.up);   // zur Kamera
            schildT.localScale = Vector3.one * Mathf.Clamp(d / 10f, 1f, 4f);                                    // fern größer, bleibt lesbar
        }
    }
}
