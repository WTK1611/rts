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
        [Range(0f, 1f), Tooltip("Verletzung 0 … 1 durch Raubtierangriffe; heilt mit der Zeit, am Feuer schneller")] public float Verletzung;
        [Tooltip("Heilung je Sekunde fern vom Feuer")] public float Heilung = 0.004f;
        [Tooltip("Heilung je Sekunde im Umkreis eines brennenden Feuers (Feuerschutz 4,5 m)")] public float HeilungAmFeuer = 0.02f;
        [Tooltip("Sekunden seit dem letzten Angriff; davor keine Heilung")] public float SeitAngriff = 999f;
        public static int Angriffe;   // Zähler aller Raubtierangriffe (Statusleiste, Wiki-Test)

        /// <summary>Ein Raubtier hat zugebissen: Verletzung steigt, Heilung setzt 10 s aus.</summary>
        public void Verletze(float schaden, string angreifer)
        {
            Verletzung = Mathf.Clamp01(Verletzung + schaden); SeitAngriff = 0f; Angriffe++;
            Stamm.Aktiv?.Melde(Name + " wurde von " + angreifer + " angegriffen");
        }
        public float Sichtweite = 45f;
        public Color Farbe = Color.white;

        TextMesh schild; Transform schildT;
        public static readonly System.Collections.Generic.List<Person> Alle = new System.Collections.Generic.List<Person>();
        void OnEnable() { if (!Tot && !Alle.Contains(this)) Alle.Add(this); }
        void OnDisable() { Alle.Remove(this); }

        /// <summary>Verstorben (Koerper.Stirb): liegt, bis der Grabhügel kommt.</summary>
        public bool Tot;
        Koerper koerper; bool koerperGesucht;
        /// <summary>Der Körper mit Energie, Reserve, Wasser und Müdigkeit (null bei Personen ohne Körper, z. B. in Logiktests).</summary>
        public Koerper Koerper { get { if (!koerperGesucht || koerper == null) { koerper = GetComponent<Koerper>(); koerperGesucht = true; } return koerper; } }

        /// <summary>Verfassung 0 … 1: Mix aus Kraft, Energie und Wachheit mal Lebensfaktor (<see cref="Ernaehrung.Verfassung"/>);
        /// ohne Körper nur aus der Verletzung.</summary>
        public float Verfassung()
        {
            var k = Koerper; if (k != null) return k.Verfassung;
            return Ernaehrung.Verfassung(1f - Verletzung, 1f, 1f, 0f, Ernaehrung.Lebensfaktor(1f, 0f, Verletzung));
        }
        /// <summary>Stufe und Gründe, z. B. „Angeschlagen, müde“ oder „Kraftlos, hungert, verletzt“.</summary>
        public string VerfassungText()
        {
            if (Tot) return "Tot";
            float v = Verfassung(); string t = Ernaehrung.Stufe(Mathf.Max(v, Ernaehrung.AmEnde));
            var k = Koerper;
            if (k != null)
            {
                if (k.Hungert) t += ", hungert"; else if (k.EnergieAnteil < 0.25f) t += ", hungrig";
                if (k.Austrocknung > 0f) t += ", verdurstet fast"; else if (k.Wasser <= 0f) t += ", durstig";
                if (k.Muedigkeit >= 0.6f) t += ", müde";
            }
            return t + (Verletzung >= 0.3f ? ", verletzt" : "");
        }
        /// <summary>Gehtempo wirklich: Alter mal Leistung (Hunger, Müdigkeit, Verfassung).</summary>
        public float Tempo => Tempofaktor * (Koerper != null ? Koerper.Leistung : 1f);
        /// <summary>Kraft wirklich: Alter mal Leistung.</summary>
        public float Kraft => Kraftfaktor * (Koerper != null ? Koerper.Leistung : 1f);

        /// <summary>Tot: Namensschild weg, aus der Liste aller Personen.</summary>
        public void Verfallen()
        {
            if (schildT != null) schildT.gameObject.SetActive(false);
            Alle.Remove(this);
        }
        /// <summary>Verletzt genug, um die Arbeit liegen zu lassen und sich am Feuer zu erholen.</summary>
        public bool Schwerverletzt => Verletzung >= 0.5f;
        /// <summary>Schläft im Zelt: für Raubtiere unerreichbar, heilt wie am Feuer.</summary>
        public bool ImZelt;
        /// <summary>Gehtempo nach Alter (1 = Erwachsener): Kleinkind 0,4, Kind 0,65, Jugendlich 0,9, 18–39 1,0, 40–54 0,92, ab 55 0,7.</summary>
        public float Tempofaktor => Alter <= 4 ? 0.4f : Alter <= 11 ? 0.65f : Alter <= 17 ? 0.9f : Alter < 40 ? 1f : Alter < 55 ? 0.92f : 0.7f;
        /// <summary>Kraft nach Alter (1 = Erwachsener): bestimmt Arbeitsdauer (Fällen, Sammeln, Jagen) und schwere Erträge (Holz, Fleisch, Fell).</summary>
        public float Kraftfaktor => Alter <= 4 ? 0.2f : Alter <= 11 ? 0.45f : Alter <= 17 ? 0.75f : Alter < 40 ? 1f : Alter < 55 ? 0.9f : 0.6f;
        public string Altersklasse => Alter <= 4 ? "Kleinkind" : Alter <= 11 ? "Kind" : Alter <= 17 ? "Jugendlich" : Alter < 55 ? "Erwachsen" : "Alt";
        /// <summary>Was die Person gerade tut (Sammler-Zustand oder Handwerker-Rezept).</summary>
        public string Taetigkeit()
        {
            var bg = GetComponent<Begleiter>(); if (bg != null && bg.enabled && bg.Text != null) return bg.Text;
            var h = GetComponent<Handwerker>(); if (h != null && !string.IsNullOrEmpty(h.Aktuell)) return "Stellt her: " + h.Aktuell;
            if (h != null && h.enabled && h.Feiert && !h.Schlaeft) return "Singt beim Fest mit";
            var s = GetComponent<Sammler>();
            if (s != null)
            {
                string aufgabe = string.IsNullOrEmpty(s.Aufgabe) ? "" : " – " + s.Aufgabe;
                switch (s.Tut)
                {
                    case "Hin": return "Unterwegs zur Arbeit" + aufgabe; case "Arbeiten": return "Arbeitet" + aufgabe; case "Zurueck": return "Bringt die Beute heim" + aufgabe;
                    case "Abladen": return "Lädt ab"; case "Warten": return "Rastet" + aufgabe; case "ZumSchlafplatz": return "Geht schlafen"; case "Schlafen": return "Schläft";
                    case "Erholen": return "Erholt sich am Feuer"; case "ZurWache": return "Geht zur Nachtwache"; case "Wache": return "Hält Wache am Lager"; case "Gehen": return s.Ausgenommen || Strategie.Laufend == Strategie.Art.Selbst ? "Geht zum befohlenen Ort" : "Geht zum Lagerfeuer"; case "Steht": return s.Ausgenommen || Strategie.Laufend == Strategie.Art.Selbst ? "Wartet auf Befehle" : "Wartet am Lagerfeuer";
                    case "Pirsch": return "Pirscht sich an" + (s.Beute != null ? " (" + s.Beute.Anzeigename + ")" : ""); case "Wurf": return "Wirft den Speer" + (s.Beute != null ? " (" + s.Beute.Anzeigename + ")" : "");
                    case "Verteidigt": return "Verteidigt das Lager";
                    case "Feiern":
                        if (!s.AmFest) return "Geht zum Fest " + Strategie.FestOrt;
                        switch (Strategie.FestPhase) { case "Tanzen": return "Tanzt im Reigen"; case "Singen": return "Singt"; default: return Strategie.Totem != null ? "Betet zum Totempfahl" : "Betet am Feuer"; }
                }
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
            SeitAngriff += Time.deltaTime;
            if (Verletzung > 0f && SeitAngriff > 10f)
            {
                bool amFeuer = false;
                foreach (var f in Feuer.Alle) if (f != null && f.Brennt && (f.transform.position - transform.position).sqrMagnitude < 4.5f * 4.5f) { amFeuer = true; break; }
                var fest = GetComponent<Sammler>(); bool feiert = fest != null && fest.AmFest;   // beim Fest heilt man wie am Feuer
                Verletzung = Mathf.Max(0f, Verletzung - (amFeuer || ImZelt || feiert ? HeilungAmFeuer : Heilung) * Time.deltaTime);
            }
            if (schildT == null) return;
            var cam = Camera.main; if (cam == null) return;
            float d = Vector3.Distance(cam.transform.position, schildT.position);
            bool sichtbar = d < Sichtweite && !ImZelt;   // im Zelt kein Namensschild (sie lägen übereinander)
            if (schild.gameObject.activeSelf != sichtbar) schild.gameObject.SetActive(sichtbar);
            if (!sichtbar) return;
            schildT.rotation = Quaternion.LookRotation(schildT.position - cam.transform.position, Vector3.up);   // zur Kamera
            schildT.localScale = Vector3.one * Mathf.Clamp(d / 10f, 1f, 4f);                                    // fern größer, bleibt lesbar
        }
    }
}
