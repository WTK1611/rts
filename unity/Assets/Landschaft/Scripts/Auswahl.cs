using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Landschaft
{
    /// <summary>
    /// Auswahl eines Stammesmitglieds oder Tieres mit der linken Maustaste: der Klick trifft die Figur, deren Bild
    /// auf dem Schirm dem Mauszeiger am nächsten ist (ohne Collider; Figuren sind klein, deshalb ein großzügiger
    /// Radius). Tiere sind nur wählbar, wo der Stamm gerade hinsieht. Trifft der Klick keine Figur, wird das
    /// Weltobjekt gewählt, dessen Umriss unter dem Zeiger liegt (Strauch, Baum, Fels, Zelt …), sofern es entdeckt ist;
    /// das Fenster zeigt dann Art, Jahreszeit, Größe und was Sammler dort holen.
    /// Mit gedrückter linker Maustaste wird ein Rahmen aufgezogen, der alle Mitglieder darin auswählt.
    /// Links erscheint ein Fenster mit einem vergrößerten Porträt (eigene Kamera, die der Person folgt), Name,
    /// Alter, Altersklasse, Verfassung mit Balken und Tätigkeit; bei mehreren das Porträt der ersten und eine Liste
    /// aller Gewählten als kleine Porträtkacheln (eine zweite Kamera rendert reihum eine Kachel je Frame); ein Klick
    /// auf eine Kachel macht dieses Mitglied zum Hauptporträt. Ringe am Boden markieren die Personen. Klick ins Leere
    /// oder Escape hebt die Auswahl auf.
    /// </summary>
    public sealed class Auswahl : MonoBehaviour
    {
        public Camera Portraetkamera;
        public RawImage Portraet;
        public RectTransform Fenster;
        [Tooltip("Rahmen des Hauptporträts; seine Höhe gibt das Fenster frei, wenn es sonst zu hoch würde")] public LayoutElement Bildrahmen;
        [Tooltip("Das Auswahlfenster wird höchstens so hoch (Anteil der Bildhöhe)")] public float FensterHoeheMax = 0.6f;
        public float BildHoehe = 225f, BildMinimum = 0.3f;
        public Vector2 KachelGroesse = new Vector2(56f, 66f);
        /// <summary>Für Tests: aktueller Verkleinerungsfaktor der Bildteile (1 = volle Größe).</summary>
        public float FensterFaktor { get; private set; } = 1f;
        public Text NameText, AlterText, GruppeText, VerfassungText, TaetigkeitText, ListeText, AngebotText;
        public RectTransform Rahmen;   // Auswahlrahmen beim Aufziehen
        public RectTransform Kacheln;  // Raster der kleinen Porträts bei Mehrfachauswahl
        public Camera Kachelkamera;    // rendert reihum je Frame eine Kachel (manuell, Kamera aus)
        public Font Schrift;
        [Tooltip("Größe einer Porträtkachel in Pixeln")] public Vector2 Kachelgroesse = new Vector2(56f, 66f);
        readonly System.Collections.Generic.List<(GameObject go, RawImage bild, Text name, RenderTexture rt)> kacheln = new System.Collections.Generic.List<(GameObject, RawImage, Text, RenderTexture)>();
        public Image VerfassungBalken;
        [Tooltip("Balken für Tempo und Kraft: Alter mal Leistung (nur bei Menschen)")] public Image TempoBalken, KraftBalken;
        [Tooltip("Balken Energie (Hunger) und Müdigkeit, dazu die Zeile mit kcal und Bedarf")] public Image EnergieBalken, MuedeBalken;
        public Text KoerperText;
        [Tooltip("Bis zu drei Zeilen mit dem Vorrat eines gewählten Speichers: Name, Balken, Bestand / Obergrenze")] public Image[] SpeicherBalken = new Image[0];
        public Text[] SpeicherTitel = new Text[0], SpeicherWert = new Text[0];
        [Tooltip("Licht, das nur beim Rendern von Porträt und Kacheln brennt")] public Light Portraetlicht;
        public Color EnergieFarbe = new Color(0.45f, 0.8f, 0.35f);
        [Tooltip("Geschlechtszeichen hinter dem Namen (nur bei Menschen)")] public Image GeschlechtBild;
        public Sprite ZeichenMaennlich, ZeichenWeiblich;
        public RectTransform[] Gesperrt;   // HUD-Flächen, in denen ein Klick nichts auswählt (Leiste, Banner, Minikarte, Fenster)
        [Tooltip("Wurzel der Weltobjekte (Bäume, Sträucher, Felsen, Lager …), die per Klick wählbar sind")] public Transform Welt;
        [Tooltip("Trefferradius auf dem Schirm in Pixeln")] public float Trefferradius = 36f;
        public Color Gut = new Color(0.45f, 0.78f, 0.35f), Mittel = new Color(0.9f, 0.8f, 0.3f), Schlecht = new Color(0.9f, 0.3f, 0.25f);

        /// <summary>Wählbares Wesen: Person oder Tier (Streuner), mit einheitlichen Angaben fürs Fenster.</summary>
        public sealed class Ziel
        {
            public Transform T; public Person P; public Streuner S; public float Hoehe; public Bounds Umriss; public bool Objekt;
            public static Ziel VonObjekt(Transform t, Bounds b) { return new Ziel { T = t, Objekt = true, Umriss = b, Hoehe = Mathf.Max(0.3f, b.size.y) }; }
            /// <summary>Feuer zu einem Weltobjekt: eigene Komponente, sonst (Modell „Lagerfeuer_01“, die Flammen hängen am eigenen Objekt „Feuer“)
            /// das nächste Feuer innerhalb von 1,5 m. Funktioniert im Spiel und im Editor.</summary>
            public static Feuer FeuerVon(Transform t)
            {
                if (t == null) return null;
                var f = t.GetComponentInChildren<Feuer>(); if (f != null) return f;
                if (!t.name.StartsWith("Lagerfeuer") && !t.name.StartsWith("Fackel")) return null;
                System.Collections.Generic.IEnumerable<Feuer> kandidaten = Feuer.Alle.Count > 0 ? (System.Collections.Generic.IEnumerable<Feuer>)Feuer.Alle : FindObjectsByType<Feuer>(FindObjectsSortMode.None);
                Feuer best = null; float bd = 1.5f;
                foreach (var k in kandidaten)
                {
                    if (k == null) continue; var d = k.transform.position - t.position; d.y = 0f;
                    if (d.magnitude < bd) { bd = d.magnitude; best = k; }
                }
                return best;
            }
            public static Ziel Von(Person p) { return new Ziel { T = p.transform, P = p, Hoehe = p.Hoehe }; }
            public static Ziel Von(Streuner s)
            {
                float top = 0f; foreach (var r in s.GetComponentsInChildren<Renderer>()) top = Mathf.Max(top, r.bounds.max.y - s.transform.position.y);
                return new Ziel { T = s.transform, S = s, Hoehe = Mathf.Max(0.3f, top) };
            }
            public string Name { get { if (P != null) return P.Name; if (Objekt) { var sp = T != null ? T.GetComponent<Speicher>() : null; return sp != null && !string.IsNullOrEmpty(sp.Titel) ? sp.Titel : Art(T.name); } return Tierart(S.name); } }
            public string Alter => P != null ? P.Alter + " Jahre" : Objekt ? Jahreszeit(T.name) : "Tier";
            public string Gruppe => P != null ? P.Altersklasse : Objekt ? Umriss.size.y.ToString("F1") + " m hoch, " + Mathf.Max(Umriss.size.x, Umriss.size.z).ToString("F1") + " m breit" : S.Art == Streuner.Wesen.Raubtier ? "Raubtier" : S.Art == Streuner.Wesen.Beute ? "Beutetier" : "Tier";
            public float Verfassung => P != null ? P.Verfassung() : 1f;
            public string VerfassungText => P != null ? P.VerfassungText() : Objekt ? "Unversehrt" : "Gut";
            public string Taetigkeit
            {
                get
                {
                    if (P != null) return P.Taetigkeit();
                    { var hd = T != null ? T.GetComponent<Hund>() : null; if (hd != null && hd.enabled) return hd.Tut; }   // der Hund des Stammes, egal wie er gewählt wurde
                    if (Objekt && T != null && !Sichtfeld.Gesehen(Umriss.center)) return "Außer Sicht · Zustand unbekannt";
                    if (Objekt)
                    {   // was Sammler hier holen, und wie viele gerade unterwegs sind
                        string ertrag = null; int unterwegs = 0;
                        foreach (var sm in FindObjectsByType<Sammler>(FindObjectsSortMode.None))
                        {
                            if (sm.Ziele == null || System.Array.IndexOf(sm.Ziele, T) < 0) continue;
                            if (ertrag == null && sm.Ertraege != null && sm.Ertraege.Length > 0) ertrag = string.Join(", ", System.Array.ConvertAll(sm.Ertraege, e => e.Schluessel));
                            if (sm.ZielObjekt == T) unterwegs++;
                        }
                        if (ertrag != null) return "Sammelziel: " + ertrag + (unterwegs > 0 ? " (" + unterwegs + " dabei)" : "");
                        var f = FeuerVon(T); if (f != null) return f.Staerke > 0.5f ? "Brennt, wärmt und schützt" : "Fackel, brennt";
                        var sp = T.GetComponent<Speicher>();
                        if (sp != null)
                        {   // wer gerade hierher trägt
                            int bringen = 0; foreach (var sm in FindObjectsByType<Sammler>(FindObjectsSortMode.None)) if (sm.enabled && sm.Tut == "Zurueck" && sm.Abladeort == sp) bringen++;
                            return "Lager des Stammes" + (bringen > 0 ? " (" + bringen + " bringen gerade etwas)" : "");
                        }
                        return "Teil der Landschaft";
                    }
                    { var hund = S.GetComponent<Hund>(); if (hund != null && hund.enabled) return hund.Tut; }
                    switch (S.Tut) { case "Flucht": return "Flieht"; case "Jagd": return "Jagt"; case "Angriff": return "Greift an"; case "Rueckzug": return "Zieht sich zurück"; }
                    return S.Leittier != null ? "Folgt der Gruppe" : "Zieht umher";
                }
            }
            /// <summary>Was das Gewählte bietet, schützt oder speichert (Objekte und Tiere); bei Menschen die Rolle.</summary>
            public string Angebot
            {
                get
                {
                    if (P != null) { var sm = P.GetComponent<Sammler>(); var hw = P.GetComponent<Handwerker>(); return hw != null ? "Handwerker am Feuer" : sm != null ? Aufgabenzeile(sm) : ""; }
                    if (Objekt) { var sp = T != null ? T.GetComponent<Speicher>() : null; return sp != null ? Befehle.SpeicherText(sp) : Befehle.Beschreibung(T.name); }
                    return Befehle.Beschreibung(S);
                }
            }
            static string Tierart(string n) { int i = n.IndexOf('_'); var a = i > 0 ? n.Substring(0, i) : n; if (n.Contains("Kalb")) a += "kalb"; return a; }
            static string Art(string n) { int i = n.IndexOf('_'); var a = i > 0 ? n.Substring(0, i) : n; return a.Replace("Bodenplatte", "Boden"); }
            static string Jahreszeit(string n)
            {
                foreach (var j in new[] { "Fruehling", "Sommer", "Herbst", "Winter" }) if (n.Contains("_" + j)) return j.Replace("Fruehling", "Frühling") + "-Gestalt";
                return "Ganzjährig";
            }
        }

        public Ziel Gewaehlt => Gewaehlte.Count > 0 ? Gewaehlte[0] : null;
        public readonly System.Collections.Generic.List<Ziel> Gewaehlte = new System.Collections.Generic.List<Ziel>();
        RenderTexture rt; Canvas leinwand; Material ringMaterial; Mesh ringMesh;
        readonly System.Collections.Generic.List<GameObject> ringe = new System.Collections.Generic.List<GameObject>();
        bool zieht; Vector2 start;

        void Start()
        {
            leinwand = GetComponentInParent<Canvas>();
            rt = new RenderTexture(256, 320, 16) { name = "Portraet" };
            if (Portraetkamera != null) { Portraetkamera.targetTexture = rt; Portraetkamera.enabled = false; }
            if (Portraet != null) Portraet.texture = rt;
            if (Fenster != null) Fenster.gameObject.SetActive(false);
            var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            ringMaterial = new Material(sh) { color = new Color(1f, 0.9f, 0.3f, 1f) }; ringMaterial.SetColor("_BaseColor", new Color(1f, 0.9f, 0.3f, 1f));
            if (Rahmen != null) Rahmen.gameObject.SetActive(false);
            ringMesh = RingMesh(0.30f, 0.38f, 40);
        }

        readonly System.Collections.Generic.Dictionary<int, (Mesh netz, Transform fuer, float r)> objektringe = new System.Collections.Generic.Dictionary<int, (Mesh, Transform, float)>();

        /// <summary>Auswahlring für ein Objekt: innen r, 0,1 m breit, jeder Punkt 4 cm über dem Gelände (auf Hängen nicht eingegraben).
        /// Wird nur neu gebaut, wenn ein anderes Objekt gewählt ist oder sein Umriss sich ändert (wachsender Holzstapel).</summary>
        Mesh Objektring(int i, Transform fuer, Vector3 mitte, float r)
        {
            if (objektringe.TryGetValue(i, out var alt) && alt.fuer == fuer && Mathf.Abs(alt.r - r) < 0.02f) return alt.netz;
            var m = alt.netz != null ? alt.netz : new Mesh { name = "Objektring" + i };
            const int n = 48; float aussen = r + 0.1f;
            var v = new Vector3[n * 2]; var t = new int[n * 6];
            for (int k = 0; k < n; k++)
            {
                float w = k * Mathf.PI * 2f / n; var d = new Vector3(Mathf.Cos(w), 0f, Mathf.Sin(w));
                var pi = mitte + d * r; var pa = mitte + d * aussen;
                v[k * 2] = d * r + Vector3.up * (Gelaende.HoeheBei(pi) - mitte.y + 0.04f);
                v[k * 2 + 1] = d * aussen + Vector3.up * (Gelaende.HoeheBei(pa) - mitte.y + 0.04f);
                int a = k * 2, b = ((k + 1) % n) * 2;   // Umlaufsinn so, dass die Fläche nach oben zeigt
                t[k * 6] = a; t[k * 6 + 1] = b; t[k * 6 + 2] = a + 1; t[k * 6 + 3] = b; t[k * 6 + 4] = b + 1; t[k * 6 + 5] = a + 1;
            }
            m.Clear(); m.vertices = v; m.triangles = t; m.RecalculateNormals(); m.RecalculateBounds();
            objektringe[i] = (m, fuer, r);
            return m;
        }

        /// <summary>Flacher Ring (Kreisring) in der xz-Ebene.</summary>
        static Mesh RingMesh(float innen, float aussen, int n)
        {
            var v = new Vector3[n * 2]; var t = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                float w = i * Mathf.PI * 2f / n; var d = new Vector3(Mathf.Cos(w), 0f, Mathf.Sin(w));
                v[i * 2] = d * innen; v[i * 2 + 1] = d * aussen;
                int a = i * 2, b = ((i + 1) % n) * 2;
                t[i * 6] = a; t[i * 6 + 1] = b; t[i * 6 + 2] = a + 1; t[i * 6 + 3] = b; t[i * 6 + 4] = b + 1; t[i * 6 + 5] = a + 1;   // Fläche nach oben
            }
            var m = new Mesh { name = "Auswahlring" }; m.vertices = v; m.triangles = t; m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        void OnDestroy() { if (rt != null) rt.Release(); foreach (var k in kacheln) if (k.rt != null) k.rt.Release(); }

        public Mesh Ringnetz => ringMesh;
        public Material Ringmaterial => ringMaterial;

        /// <summary>Schnellauswahl: 1 ganzer Stamm, 2 Männer, 3 Frauen, 4 Kinder und Jugendliche.</summary>
        public void WaehleGruppe(int taste)
        {
            var liste = new System.Collections.Generic.List<Ziel>();
            foreach (var p in Person.Alle)
            {
                if (p == null) continue;
                bool passt = taste == 1 || (taste == 2 && p.Maennlich && p.Alter >= 18) || (taste == 3 && !p.Maennlich && p.Alter >= 18) || (taste == 4 && p.Alter < 18);
                if (passt) liste.Add(Ziel.Von(p));
            }
            WaehleAlle(liste);
        }

        /// <summary>Fenster höchstens <see cref="FensterHoeheMax"/> der Bildhöhe: Porträt und Kacheln schrumpfen, die Schrift bleibt
        /// in der einen Größe (Schriftmass). Rechnet vom Rest ohne Bildteile aus, damit es nicht schwingt.</summary>
        void LateUpdate()
        {
            if (Fenster == null || Bildrahmen == null || leinwand == null || !Fenster.gameObject.activeInHierarchy) return;
            var wurzel = leinwand.rootCanvas; float sf = Mathf.Max(0.01f, wurzel.scaleFactor);
            float erlaubt = FensterHoeheMax * wurzel.pixelRect.height / sf;
            var raster = Kacheln != null ? Kacheln.GetComponent<GridLayoutGroup>() : null;
            int zeilen = 0;
            if (raster != null && Kacheln.gameObject.activeSelf)
            {
                int n = 0; foreach (Transform kachel in Kacheln) if (kachel.gameObject.activeSelf) n++;
                zeilen = Mathf.CeilToInt(n / (float)Mathf.Max(1, raster.constraintCount));
            }
            float abstand = zeilen > 1 ? (zeilen - 1) * raster.spacing.y : 0f;
            float bilder = Bildrahmen.preferredHeight + (zeilen > 0 ? zeilen * raster.cellSize.y : 0f);    // jetzt
            float rest = LayoutUtility.GetPreferredHeight(Fenster) - bilder - abstand;                      // Text, Polster, Abstände
            float k = Mathf.Clamp((erlaubt - rest - abstand) / Mathf.Max(1f, BildHoehe + zeilen * KachelGroesse.y), BildMinimum, 1f);
            if (Mathf.Abs(k - FensterFaktor) < 0.005f && Mathf.Abs(Bildrahmen.preferredHeight - BildHoehe * k) < 0.5f) return;
            FensterFaktor = k;
            Bildrahmen.preferredHeight = Mathf.Round(BildHoehe * k);
            if (raster != null) raster.cellSize = new Vector2(Mathf.Round(KachelGroesse.x * Mathf.Max(k, 0.6f)), Mathf.Round(KachelGroesse.y * k));
        }

        void Update()
        {
#if ENABLE_INPUT_SYSTEM
            var maus = Mouse.current; var tastatur = Keyboard.current;
            if (tastatur != null && tastatur.escapeKey.wasPressedThisFrame) Waehle(null);
            if (tastatur != null)
            {
                if (tastatur.digit1Key.wasPressedThisFrame) WaehleGruppe(1);
                if (tastatur.digit2Key.wasPressedThisFrame) WaehleGruppe(2);
                if (tastatur.digit3Key.wasPressedThisFrame) WaehleGruppe(3);
                if (tastatur.digit4Key.wasPressedThisFrame) WaehleGruppe(4);
            }
            if (maus != null)
            {
                Vector2 pos = maus.position.ReadValue();
                if (maus.leftButton.wasPressedThisFrame) { int k = KachelBei(pos); if (k >= 0) NachVorn(k); }   // Porträtkachel: selbst geprüft, die Leinwand hat keinen GraphicRaycaster
                if (maus.leftButton.wasPressedThisFrame && !UeberHud(pos)) { zieht = true; start = pos; }
                if (zieht && maus.leftButton.isPressed)
                {   // Rahmen aufziehen, sobald sich die Maus merklich bewegt
                    bool rahmen = (pos - start).magnitude > 6f;
                    if (Rahmen != null)
                    {
                        Rahmen.gameObject.SetActive(rahmen);
                        if (rahmen) ZeigeRahmen(start, pos);
                    }
                }
                if (zieht && maus.leftButton.wasReleasedThisFrame)
                {
                    zieht = false;
                    if (Rahmen != null) Rahmen.gameObject.SetActive(false);
                    if ((pos - start).magnitude > 6f) WaehleAlle(ImRahmen(start, pos));
                    else { var z = Naechste(pos); WaehleAlle(z != null ? MitBewohnern(z) : new System.Collections.Generic.List<Ziel>()); }
                }
            }
#endif
            if (Gewaehlt != null) Folge();
        }

        /// <summary>Zeile „Aufgabe“: was die Person gerade wirklich tut, wenn das vor der Wahl geht (Nachtwache, Nachtruhe,
        /// Verteidigen, Jagd), sonst woher die Aufgabe kommt (Strategie, Befehl, eigene Wahl).</summary>
        public static string Aufgabenzeile(Sammler sm)
        {
            switch (sm.Tut)
            {
                case "Wache": case "ZurWache": return "Aufgabe: Hält Nachtwache";
                case "Schlafen": case "ZumSchlafplatz": if (Wirtschaft.Nacht) return "Aufgabe: Nachtruhe"; break;
                case "Verteidigt": return "Aufgabe: Verteidigt das Lager";
                case "Pirsch": case "Wurf": return "Aufgabe: Jagd" + (sm.Beute != null ? " auf " + sm.Beute.Anzeigename : "");
            }
            string herkunft = Strategie.Laufend != Strategie.Art.Selbst && !sm.Ausgenommen ? "Strategie „" + Strategie.KnopfVon(Strategie.Laufend).Titel + "“: "
                            : sm.Befohlen ? "Befohlen: " : "Selbstständig: ";
            return herkunft + (string.IsNullOrEmpty(sm.Aufgabe) ? "ohne Aufgabe" : sm.Aufgabe);
        }

        /// <summary>Zeile mit Balken zeigen (Wert 0 … 1 als Breite der Füllung) oder ausblenden.</summary>
        static readonly System.Globalization.CultureInfo deutsch = new System.Globalization.CultureInfo("de-DE");
        public static string Zahl(float f) => Mathf.RoundToInt(f).ToString("N0", deutsch);
        /// <summary>„Energie 1.120 / 1.690 kcal · Bedarf 2.800 kcal/Tag · jetzt: Holz sammeln ×4,0 · 1,66 m, 58 kg“.</summary>
        public static string Koerperzeile(Koerper k)
        {
            string jetzt = string.IsNullOrEmpty(k.Taetigkeit) ? "" : " · jetzt: " + Ernaehrung.Anzeige(k.Taetigkeit) + " ×" + (k.Faktor * k.Kaelte).ToString("0.0", deutsch) + (k.Met > 1f ? " (MET " + k.Met.ToString("0.0", deutsch) + ")" : "");
            string extra = k.Stillend ? " · stillt (+500)" : k.Zuschlag > 0f ? " · +" + Zahl(k.Zuschlag) : "";
            return "Energie " + Zahl(k.Energie) + " / " + Zahl(k.Kapazitaet) + " kcal · Bedarf " + Zahl(k.Tagesbedarf) + " kcal/Tag" + extra + jetzt
                + " · " + k.Groesse.ToString("0.00", deutsch) + " m, " + Zahl(k.Gewicht) + " kg";
        }

        void OnEnable() { UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering += VorKamera; UnityEngine.Rendering.RenderPipelineManager.endCameraRendering += NachKamera; }
        void OnDisable() { UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= VorKamera; UnityEngine.Rendering.RenderPipelineManager.endCameraRendering -= NachKamera; }
        void VorKamera(UnityEngine.Rendering.ScriptableRenderContext c, Camera cam)
        {
            if (Portraetlicht == null || (cam != Portraetkamera && cam != Kachelkamera)) return;
            float nacht = Tagesverlauf.Aktiv != null ? 1f - Tagesverlauf.Aktiv.Tageslicht : 0f;
            Portraetlicht.transform.position = cam.transform.position + cam.transform.up * 0.4f + cam.transform.right * 0.3f;
            Portraetlicht.intensity = 0.4f + 2.2f * nacht; Portraetlicht.enabled = true;
        }
        void NachKamera(UnityEngine.Rendering.ScriptableRenderContext c, Camera cam) { if (Portraetlicht != null && (cam == Portraetkamera || cam == Kachelkamera)) Portraetlicht.enabled = false; }

        /// <summary>Ein Ziel aus der Auswahl nehmen (Verstorbene, verschwundene Objekte).</summary>
        public void Vergiss(Transform t)
        {
            if (t == null || !Gewaehlte.Exists(z => z != null && z.T == t)) return;
            WaehleAlle(Gewaehlte.FindAll(z => z != null && z.T != t));
        }

        /// <summary>Anzeigename eines Schlüssels: Nüsse, Kräuter … (Umlaute statt ue/ae).</summary>
        public static string Speichername(string k) => k == "Nuesse" ? "Nüsse" : k == "Kraeuter" ? "Kräuter" : k == "Koerbe" ? "Körbe" : k;

        static void Balken(Image b, bool an, float wert)
        {
            if (b == null) return;
            var zeile = b.transform.parent.parent.gameObject; if (zeile.activeSelf != an) zeile.SetActive(an);
            var rt = b.rectTransform; rt.anchorMin = Vector2.zero; rt.anchorMax = new Vector2(Mathf.Clamp01(wert), 1f); rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        /// <summary>Index der Porträtkachel unter dem Bildschirmpunkt, sonst −1.</summary>
        public int KachelBei(Vector2 schirm)
        {
            if (Kacheln == null || !Kacheln.gameObject.activeInHierarchy) return -1;
            var cam = leinwand != null && leinwand.renderMode != RenderMode.ScreenSpaceOverlay ? leinwand.worldCamera : null;
            for (int i = 0; i < kacheln.Count && i < Gewaehlte.Count; i++)
            {
                var go = kacheln[i].go;
                if (go != null && go.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)go.transform, schirm, cam)) return i;
            }
            return -1;
        }

        /// <summary>Macht das Mitglied dieser Kachel zum Hauptporträt (erster Platz der Auswahl).</summary>
        public void NachVorn(int index)
        {
            if (index <= 0 || index >= Gewaehlte.Count) return;
            var z = Gewaehlte[index]; Gewaehlte.RemoveAt(index); Gewaehlte.Insert(0, z);
        }

        public bool UeberHud(Vector2 schirm)
        {
            if (Gesperrt == null) return false;
            var cam = leinwand != null && leinwand.renderMode != RenderMode.ScreenSpaceOverlay ? leinwand.worldCamera : null;
            foreach (var r in Gesperrt) if (r != null && r.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(r, schirm, cam)) return true;
            return false;
        }

        /// <summary>Alle wählbaren Wesen: Personen und gerade sichtbare Tiere.</summary>
        System.Collections.Generic.IEnumerable<Ziel> Kandidaten()
        {
            foreach (var p in Person.Alle) if (p != null) yield return Ziel.Von(p);
            foreach (var s in FindObjectsByType<Streuner>(FindObjectsSortMode.None))
                if (s != null && s.GetComponent<Person>() == null && (Sichtfeld.Eigener(s.transform) || Sichtfeld.Gesehen(s.transform.position))) yield return Ziel.Von(s);
        }

        static bool AusserSicht(Ziel z) => z != null && z.S != null && z.T != null && !Sichtfeld.Eigener(z.T) && !Sichtfeld.Gesehen(z.T.position);

        public Ziel Naechste(Vector2 schirm)
        {
            var cam = Camera.main; if (cam == null) return null;
            Ziel beste = null; float bester = Trefferradius * Trefferradius;
            foreach (var z in Kandidaten())
            {
                var s = cam.WorldToScreenPoint(z.T.position + Vector3.up * z.Hoehe * 0.5f);
                if (s.z <= 0f) continue;
                float d = ((Vector2)s - schirm).sqrMagnitude;
                if (d < bester) { bester = d; beste = z; }
            }
            return beste ?? ObjektUnter(schirm, cam);
        }

        /// <summary>Weltobjekt, dessen Schirm-Umriss den Zeiger enthält; bei mehreren das kleinste (das genaueste).</summary>
        Ziel ObjektUnter(Vector2 schirm, Camera cam)
        {
            if (Welt == null) return null;
            var sf = Sichtfeld.Aktiv; Ziel beste = null; float kleinste = float.MaxValue;
            var ecken = new Vector3[8];
            foreach (Transform t in Welt)
            {
                if (t.childCount == 0 && t.GetComponent<Renderer>() == null) continue;
                if (t.name == "Gelaende" || t.name == "Wasser" || t.name == "Meer" || t.name == "Zielmarken" || t.name == "Himmel" || t.name == "Wolken") continue;
                if (Schmuck(t.name)) continue;                                               // Gras, Kiesel, Schilf: nicht wählbar, ein Klick darauf ist ein Klick ins Leere
                var r = System.Array.FindAll(t.GetComponentsInChildren<Renderer>(), x => !(x is ParticleSystemRenderer)); if (r.Length == 0) continue;   // Rauch und Funken zählen nicht zum Umriss
                var b = r[0].bounds; for (int i = 1; i < r.Length; i++) b.Encapsulate(r[i].bounds);
                if (b.size.x > 40f || b.size.z > 40f) continue;                              // Himmel, Meer, Schleier
                if (sf != null && sf.Entdeckt(b.center) < 0.25f) continue;
                float lx = float.MaxValue, ly = float.MaxValue, hx = float.MinValue, hy = float.MinValue; bool hinten = false;
                for (int i = 0; i < 8; i++)
                {
                    var c = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                    var p = cam.WorldToScreenPoint(c); if (p.z <= 0f) { hinten = true; break; }
                    lx = Mathf.Min(lx, p.x); ly = Mathf.Min(ly, p.y); hx = Mathf.Max(hx, p.x); hy = Mathf.Max(hy, p.y);
                }
                if (hinten || schirm.x < lx - 4f || schirm.x > hx + 4f || schirm.y < ly - 4f || schirm.y > hy + 4f) continue;
                float ex = (schirm.x - 0.5f * (lx + hx)) / Mathf.Max(8f, 0.5f * (hx - lx) + 4f), ey = (schirm.y - 0.5f * (ly + hy)) / Mathf.Max(8f, 0.5f * (hy - ly) + 4f);
                if (ex * ex + ey * ey > 1.15f) continue;                                     // Ellipse statt Rechteck: die leeren Ecken zählen nicht
                float flaeche = (hx - lx) * (hy - ly);
                if (flaeche < kleinste) { kleinste = flaeche; beste = Ziel.VonObjekt(t, b); }
            }
            return beste;
        }

        static readonly string[] SchmuckNamen = { "Gras", "Trockengras", "Kiesel", "Schilf", "Seerosen", "Bodenplatte" };
        static bool Schmuck(string n) { foreach (var s in SchmuckNamen) if (n.StartsWith(s)) return true; return false; }

        /// <summary>Ein Weltobjekt wählen (z. B. den Speicher eines Rohstoffs nach Klick in der Statusleiste).</summary>
        public void WaehleObjekt(Transform t)
        {
            if (t == null) return;
            var r = System.Array.FindAll(t.GetComponentsInChildren<Renderer>(), x => !(x is ParticleSystemRenderer));
            var b = r.Length > 0 ? r[0].bounds : new Bounds(t.position, Vector3.one * 0.5f); for (int i = 1; i < r.Length; i++) b.Encapsulate(r[i].bounds);
            WaehleAlle(new System.Collections.Generic.List<Ziel> { Ziel.VonObjekt(t, b) });
        }

        public void Waehle(Person p) => WaehleAlle(p != null ? new System.Collections.Generic.List<Ziel> { Ziel.Von(p) } : new System.Collections.Generic.List<Ziel>());

        /// <summary>Ein Zelt bringt seine Schläfer mit: das Zelt als Hauptbild, die zugeteilten Mitglieder als Kacheln.</summary>
        System.Collections.Generic.List<Ziel> MitBewohnern(Ziel z)
        {
            var liste = new System.Collections.Generic.List<Ziel> { z };
            if (z.Objekt && z.T != null && z.T.name.StartsWith("Zelt"))
                foreach (var sm in FindObjectsByType<Sammler>(FindObjectsSortMode.None))
                    if (sm.Zelt == z.T) { var p = sm.GetComponent<Person>(); if (p != null) liste.Add(Ziel.Von(p)); }
            return liste;
        }

        public void WaehleAlle(System.Collections.Generic.List<Ziel> ziele)
        {
            Gewaehlte.Clear(); Gewaehlte.AddRange(ziele);
            bool an = Gewaehlte.Count > 0;
            if (Fenster != null) Fenster.gameObject.SetActive(an);
            if (Portraetkamera != null) Portraetkamera.enabled = an;
            while (ringe.Count < Gewaehlte.Count)
            {   // nur ein Ring am Boden, keine gefüllte Scheibe
                var ring = new GameObject("Auswahlring"); ring.AddComponent<MeshFilter>().sharedMesh = ringMesh;
                var mr = ring.AddComponent<MeshRenderer>(); mr.sharedMaterial = ringMaterial;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
                ringe.Add(ring);
            }
            for (int i = 0; i < ringe.Count; i++) ringe[i].SetActive(i < Gewaehlte.Count);
            if (an) Folge();
        }

        void NeueKachel()
        {
            int index = kacheln.Count;
            var go = new GameObject("Kachel" + index, typeof(RectTransform));
            go.transform.SetParent(Kacheln, false);
            var rahmen = go.AddComponent<Image>(); rahmen.color = Gestaltung.Holz; rahmen.raycastTarget = true;
            var rt = new RenderTexture(96, 112, 16) { name = "Kachel" + index };
            var bildGo = new GameObject("Bild", typeof(RectTransform)); bildGo.transform.SetParent(go.transform, false);
            var bild = bildGo.AddComponent<RawImage>(); bild.texture = rt; bild.raycastTarget = false;
            var brt = bild.rectTransform; brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one; brt.offsetMin = new Vector2(2f, Gestaltung.Schrift + 4f); brt.offsetMax = new Vector2(-2f, -2f);
            var nameGo = new GameObject("Name", typeof(RectTransform)); nameGo.transform.SetParent(go.transform, false);
            var name = nameGo.AddComponent<Text>(); name.font = Schrift; name.fontSize = Gestaltung.Schrift; name.color = Gestaltung.Text; name.alignment = TextAnchor.MiddleCenter;
            name.horizontalOverflow = HorizontalWrapMode.Overflow; name.raycastTarget = false;
            var nrt = name.rectTransform; nrt.anchorMin = Vector2.zero; nrt.anchorMax = new Vector2(1f, 0f); nrt.offsetMin = new Vector2(0f, 0f); nrt.offsetMax = new Vector2(0f, Gestaltung.Schrift + 4f);
            kacheln.Add((go, bild, name, rt));
        }

        void ZeigeRahmen(Vector2 a, Vector2 b)
        {
            float skala = leinwand != null ? leinwand.scaleFactor : 1f;
            var min = Vector2.Min(a, b) / skala; var max = Vector2.Max(a, b) / skala;
            Rahmen.anchorMin = Rahmen.anchorMax = Vector2.zero; Rahmen.pivot = Vector2.zero;
            Rahmen.anchoredPosition = min; Rahmen.sizeDelta = max - min;
        }

        System.Collections.Generic.List<Ziel> ImRahmen(Vector2 a, Vector2 b)
        {
            var liste = new System.Collections.Generic.List<Ziel>();
            var cam = Camera.main; if (cam == null) return liste;
            var min = Vector2.Min(a, b); var max = Vector2.Max(a, b);
            foreach (var z in Kandidaten())
            {
                var s = cam.WorldToScreenPoint(z.T.position + Vector3.up * z.Hoehe * 0.5f);
                if (s.z > 0f && s.x >= min.x && s.x <= max.x && s.y >= min.y && s.y <= max.y) liste.Add(z);
            }
            // Menschen vor Tieren: wer den Rahmen über eine gemischte Gruppe zieht, meint meist den Stamm
            if (liste.Exists(z => z.P != null)) liste.RemoveAll(z => z.P == null);
            return liste;
        }

        /// <summary>Stellt eine Kamera vor das Ziel: Menschen von schräg vorn auf Kopf und Oberkörper, Tiere von der Seite, Objekte ganz im Bild.</summary>
        static void Stelle(Camera cam, Ziel p)
        {
            var t = p.T; float h = p.Hoehe; bool tier = p.S != null;
            if (p.Objekt)
            {
                float groesse = Mathf.Max(p.Umriss.size.x, p.Umriss.size.y, p.Umriss.size.z);
                var blick = p.Umriss.center;
                cam.transform.position = blick + new Vector3(0.6f, 0.45f, -0.75f).normalized * (groesse * 1.7f + 0.6f); cam.transform.LookAt(blick);
            }
            else
            {
                var blick = t.position + Vector3.up * (h * (tier ? 0.5f : 0.62f));
                cam.transform.position = blick + (t.forward * 1.0f + t.right * (tier ? 0.9f : 0.35f)).normalized * (h * (tier ? 2.6f : 1.5f)) + Vector3.up * (h * 0.12f);
                cam.transform.LookAt(blick);
            }
        }

        void Folge()
        {
            if (Gewaehlte.Exists(AusserSicht)) { var rest = new System.Collections.Generic.List<Ziel>(Gewaehlte); rest.RemoveAll(AusserSicht); WaehleAlle(rest); return; }   // Tier im Nebel: Zustand unbekannt, aus der Auswahl
            var p = Gewaehlt; if (p == null || p.T == null) { WaehleAlle(new System.Collections.Generic.List<Ziel>()); return; }
            var t = p.T;
            if (Portraetkamera != null) Stelle(Portraetkamera, p);
            if (Gewaehlte.Count > 1 && Kachelkamera != null && kacheln.Count >= Gewaehlte.Count)
            {   // reihum eine Kachel je Frame rendern
                int i = Time.frameCount % Gewaehlte.Count; var z = Gewaehlte[i];
                if (z != null && z.T != null) { Stelle(Kachelkamera, z); Kachelkamera.targetTexture = kacheln[i].rt; Kachelkamera.Render(); }
            }
            for (int i = 0; i < Gewaehlte.Count && i < ringe.Count; i++)
                if (Gewaehlte[i] != null && Gewaehlte[i].T != null)
                {
                    var g = Gewaehlte[i]; var mf = ringe[i].GetComponent<MeshFilter>();
                    if (g.Objekt)
                    {   // Objekte: Ring außen um den Umriss (nicht unter dem Zelt versteckt), dem Gelände angeschmiegt
                        var mitte = new Vector3(g.Umriss.center.x, Gelaende.HoeheBei(g.Umriss.center), g.Umriss.center.z);
                        ringe[i].transform.position = mitte; ringe[i].transform.localScale = Vector3.one; ringe[i].transform.rotation = Quaternion.identity;
                        mf.sharedMesh = Objektring(i, g.T, mitte, Mathf.Clamp(0.5f * Mathf.Max(g.Umriss.size.x, g.Umriss.size.z) + 0.12f, 0.3f, 8f));
                    }
                    else
                    {
                        if (mf.sharedMesh != ringMesh) mf.sharedMesh = ringMesh;
                        ringe[i].transform.position = g.T.position + Vector3.up * 0.03f;
                        ringe[i].transform.localScale = Vector3.one * (g.S != null ? Mathf.Clamp(g.Hoehe * 1.4f, 0.8f, 4f) : 1f);
                    }
                }
            bool mensch = p.P != null;
            if (NameText != null) NameText.text = mensch ? p.Name + " (" + p.P.Alter + ")" : p.Name;
            if (GeschlechtBild != null)
            {
                if (GeschlechtBild.gameObject.activeSelf != mensch) GeschlechtBild.gameObject.SetActive(mensch);
                if (mensch) GeschlechtBild.sprite = p.P.Maennlich ? ZeichenMaennlich : ZeichenWeiblich;
            }
            if (AlterText != null) { if (AlterText.gameObject.activeSelf == mensch) AlterText.gameObject.SetActive(!mensch); AlterText.text = p.Alter; }   // Menschen: Alter steht hinter dem Namen
            if (GruppeText != null) GruppeText.text = p.Gruppe;
            var kp = mensch ? p.P.Koerper : null;
            Balken(TempoBalken, mensch, mensch ? p.P.Tempo : 0f);
            Balken(KraftBalken, mensch, mensch ? p.P.Kraft : 0f);
            Balken(EnergieBalken, kp != null, kp != null ? kp.EnergieAnteil : 0f);
            if (EnergieBalken != null && kp != null) EnergieBalken.color = kp.EnergieAnteil < 0.25f ? Schlecht : EnergieFarbe;
            Balken(MuedeBalken, kp != null, kp != null ? kp.Muedigkeit : 0f);
            if (KoerperText != null)
            {
                if (KoerperText.gameObject.activeSelf != (kp != null)) KoerperText.gameObject.SetActive(kp != null);
                if (kp != null) KoerperText.text = Koerperzeile(kp);
            }
            float v = p.Verfassung;
            string verfassung = "Verfassung: " + p.VerfassungText; bool feuerBalken = false;
            if (p.Objekt && p.T != null)
            {   // Lagerfeuer: Balken zeigt, ob das Holz bis Sonnenaufgang reicht
                var f = Ziel.FeuerVon(p.T); var w = Wirtschaft.Aktiv; var st = Stamm.Aktiv;
                if (f != null && f.Staerke > 0.5f && w != null && st != null)
                {
                    float noetig = w.HolzBisMorgen(); int holz = st.Wert("Holz");
                    v = noetig > 0f ? Mathf.Clamp01(holz / noetig) : 1f; feuerBalken = true;
                    verfassung = (holz >= noetig ? "Brennt die Nacht durch" : "Erlischt vor dem Morgen") + "  ·  Holz " + holz + " / " + Mathf.CeilToInt(noetig);
                }
            }
            var sp = p.Objekt && p.T != null ? p.T.GetComponent<Speicher>() : null;
            if (sp != null)
            {   // Speicher: statt „Verfassung“ der Vorrat, je Schlüssel eine Zeile mit Balken
                int summe = 0, grenzen = 0; foreach (var (_, b, g) in sp.Bestaende()) { summe += Mathf.Min(b, g); grenzen += g; }
                verfassung = "Vorrat: " + Mathf.RoundToInt(100f * summe / Mathf.Max(1, grenzen)) + " % voll";
            }
            for (int i = 0; i < SpeicherBalken.Length; i++)
            {
                var b = SpeicherBalken[i]; if (b == null) continue;
                bool an = sp != null && i < sp.Schluessel.Length;
                var zeile = b.transform.parent.parent.gameObject; if (zeile.activeSelf != an) zeile.SetActive(an);
                if (!an) continue;
                var st = Stamm.Aktiv; string k = sp.Schluessel[i]; int bestand = st != null ? st.Wert(k) : 0, grenze = st != null ? Mathf.Max(1, st.Obergrenze(k)) : 1;
                float f = Mathf.Clamp01((float)bestand / grenze);
                var rt3 = b.rectTransform; rt3.anchorMin = Vector2.zero; rt3.anchorMax = new Vector2(f, 1f); rt3.offsetMin = rt3.offsetMax = Vector2.zero;
                b.color = bestand <= 0 ? Schlecht : f < 0.25f ? Mittel : Gut;
                if (i < SpeicherTitel.Length && SpeicherTitel[i] != null) SpeicherTitel[i].text = Speichername(k);
                if (i < SpeicherWert.Length && SpeicherWert[i] != null) SpeicherWert[i].text = bestand + " / " + grenze;
            }
            if (VerfassungText != null) VerfassungText.text = verfassung;
            if (VerfassungBalken != null)
            {
                VerfassungBalken.transform.parent.gameObject.SetActive(!p.Objekt || feuerBalken);
                var rt2 = VerfassungBalken.rectTransform; rt2.anchorMin = Vector2.zero; rt2.anchorMax = new Vector2(v, 1f); rt2.offsetMin = rt2.offsetMax = Vector2.zero;
                VerfassungBalken.color = v >= 0.8f ? Gut : v >= 0.5f ? Mittel : Schlecht;
            }
            if (TaetigkeitText != null) TaetigkeitText.text = p.Taetigkeit; if (AngebotText != null) AngebotText.text = p.Angebot;
            if (ListeText != null)
            {
                if (Gewaehlte.Count > 1) { ListeText.text = "<b>" + Gewaehlte.Count + " gewählt</b>"; ListeText.gameObject.SetActive(true); }
                else ListeText.gameObject.SetActive(false);
            }
            if (Kacheln != null)
            {
                bool mehrere = Gewaehlte.Count > 1;
                if (Kacheln.gameObject.activeSelf != mehrere) Kacheln.gameObject.SetActive(mehrere);
                if (mehrere)
                {
                    while (kacheln.Count < Gewaehlte.Count) NeueKachel();
                    for (int i = 0; i < kacheln.Count; i++)
                    {
                        bool an = i < Gewaehlte.Count;
                        if (kacheln[i].go.activeSelf != an) kacheln[i].go.SetActive(an);
                        if (an) { var g = Gewaehlte[i]; kacheln[i].name.text = g != null && g.T != null ? g.Name : ""; kacheln[i].bild.color = i == 0 ? Color.white : new Color(0.85f, 0.85f, 0.85f); }
                    }
                }
            }
        }
    }
}
