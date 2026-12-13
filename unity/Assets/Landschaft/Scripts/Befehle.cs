using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Landschaft
{
    /// <summary>
    /// Befehle an die gewählten Stammesmitglieder mit der rechten Maustaste: Klick auf den Boden heißt „geh dorthin“,
    /// Klick auf ein Arbeitsobjekt vergibt die passende Aufgabe (Beerenstrauch → Beeren sammeln, Baum → Holz,
    /// Fels → Feuerstein, Kraut → Kräuter, See oder Fluss → Wasser holen, Meer oder Fisch → fischen, Beutetier → jagen,
    /// Lager → heimkehren). Nur Menschen mit <see cref="Sammler"/> nehmen Befehle an; Handwerker bleiben am Feuer.
    /// Eine kurze Ringmarke zeigt den Zielpunkt. Ein Rechtsklick mit Mausbewegung ist ein Kameraschwenk, kein Befehl.
    /// </summary>
    public sealed class Befehle : MonoBehaviour
    {
        public Auswahl Auswahl;
        [Tooltip("Wurzel der Weltobjekte")] public Transform Welt;
        [Tooltip("Elternobjekt für Zielmarken, die zur Laufzeit entstehen (Wasserstelle, Jagdplatz)")] public Transform Zielmarken;
        [Tooltip("Lagerfeuer")] public Vector3 Lager;
        [Tooltip("Höhe, unter der das Gelände Meer ist (sonst See oder Fluss)")] public float Meeresspiegel = -0.9f;
        [Tooltip("Baumstumpf-Prefabs je Jahreszeit für gefällte Bäume")] public GameObject[] Stumpf = new GameObject[4];

        /// <summary>Baum fällen: er kippt, verschwindet und hinterlässt einen Stumpf (siehe Faellung).</summary>
        public static Befehle Aktiv;
        void OnEnable() { Aktiv = this; }
        void OnDisable() { if (Aktiv == this) Aktiv = null; }
        public static void Faelle(Transform baum, Vector3 von) { Faellung.Faelle(baum, von, Aktiv != null ? Aktiv.Stumpf : null); }
        [Tooltip("Umkreis, in dem gleichartige Ziele mit aufgenommen werden (Sträucher, Bäume, Felsen)")] public float Umkreis = 10f;
        [Tooltip("Bewegung in Pixeln, ab der ein Rechtsklick als Kameraschwenk gilt")] public float Schwenkgrenze = 6f;

        /// <summary>Eine zuweisbare Aufgabe: Clip, Dauer, Ertrag, Werkzeugbedarf und Steckteil in der Hand.</summary>
        public sealed class Aufgabe
        {
            public string Name, Arbeiten = "Sammeln", Braucht = "", Steckteil = "";
            public float Dauer = 4f, Abstand = 0.5f, Verschleiss = 0f;
            public Sammler.Ertrag[] Ertraege;
        }

        static Sammler.Ertrag E(string s, int m, float c) => new Sammler.Ertrag { Schluessel = s, Menge = m, Chance = c };

        /// <summary>Aufgaben je Objektart (Anfang des Objektnamens).</summary>
        public static readonly (string[] praefixe, Aufgabe aufgabe)[] Aufgaben =
        {
            (new[] { "Beerenstrauch" }, new Aufgabe { Name = "Beeren sammeln", Dauer = 4f, Steckteil = "Korb", Ertraege = new[] { E("Beeren", 3, 1f) } }),
            (new[] { "Pilze" },         new Aufgabe { Name = "Pilze sammeln", Dauer = 5f, Steckteil = "Korb", Ertraege = new[] { E("Pilze", 1, 1f) } }),
            (new[] { "Kraut", "Farn" }, new Aufgabe { Name = "Kräuter sammeln", Dauer = 4f, Steckteil = "Korb", Ertraege = new[] { E("Kraeuter", 1, 1f) } }),
            (new[] { "Laubbaum", "Nadelbaum", "Mammutbaum", "Totbaum" },
                                        new Aufgabe { Name = "Baum fällen", Dauer = 6f, Braucht = "Faustkeile", Verschleiss = 0.1f, Abstand = 0.7f, Ertraege = new[] { E("Holz", 3, 1f) } }),
            (new[] { "Totholz", "Baumstumpf" }, new Aufgabe { Name = "Holz sammeln", Dauer = 4f, Ertraege = new[] { E("Holz", 2, 1f) } }),
            (new[] { "Fels", "Stein", "Feuerstein", "Kiesel" },
                                        new Aufgabe { Name = "Feuerstein suchen", Dauer = 6f, Abstand = 0.6f, Ertraege = new[] { E("Feuerstein", 1, 0.7f), E("Ocker", 1, 0.2f) } }),
        };
        public static readonly Aufgabe WasserHolen = new Aufgabe { Name = "Wasser holen", Arbeiten = "Knien", Dauer = 3f, Abstand = 0.7f, Ertraege = new[] { E("Wasser", 6, 1f) } };
        public static readonly Aufgabe Fischen = new Aufgabe { Name = "Fische fangen", Arbeiten = "Stehen", Dauer = 9f, Abstand = 0.6f, Steckteil = "Harpune", Ertraege = new[] { E("Fisch", 2, 0.8f) } };
        public static readonly Aufgabe Jagen = new Aufgabe { Name = "Tiere jagen", Arbeiten = "Jagen", Dauer = 7f, Braucht = "Speere", Verschleiss = 0.25f, Steckteil = "Speer", Ertraege = new[] { E("Fleisch", 3, 1f), E("Fell", 1, 0.5f), E("Knochen", 1, 0.6f) } };
        public static readonly Aufgabe NuesseSammeln = new Aufgabe { Name = "Nüsse sammeln", Dauer = 4f, Steckteil = "Korb", Ertraege = new[] { E("Nuesse", 2, 1f) } };

        /// <summary>Was Selbstständige von sich aus tun (Kräuter nur auf Befehl): Aufgabe, Objektpräfixe in der Welt und Zielmarken.</summary>
        public struct Wahl { public Aufgabe aufgabe; public string[] praefixe; public string marke; }
        public static readonly Wahl[] Selbstwahl =
        {
            new Wahl { aufgabe = Aufgaben[0].aufgabe, praefixe = Aufgaben[0].praefixe },                            // Beeren
            new Wahl { aufgabe = Aufgaben[1].aufgabe, praefixe = Aufgaben[1].praefixe },                            // Pilze
            new Wahl { aufgabe = NuesseSammeln, praefixe = new[] { "Laubbaum" } },
            new Wahl { aufgabe = Aufgaben[4].aufgabe, praefixe = Aufgaben[4].praefixe },                            // Holz sammeln (Totholz)
            new Wahl { aufgabe = Aufgaben[3].aufgabe, praefixe = Aufgaben[3].praefixe },                            // Baum fällen (Faustkeil)
            new Wahl { aufgabe = Aufgaben[5].aufgabe, praefixe = Aufgaben[5].praefixe },                            // Feuerstein
            new Wahl { aufgabe = WasserHolen, marke = "Wasserstelle" },
            new Wahl { aufgabe = Fischen, marke = "Fischplatz" },
            new Wahl { aufgabe = Jagen, marke = "Jagdplatz" },
        };
        public static Wahl FindeWahl(string name) { foreach (var w in Selbstwahl) if (w.aufgabe != null && w.aufgabe.Name == name) return w; return default; }
        /// <summary>Wie <see cref="FindeWahl"/>, kennt aber auch Aufgaben außerhalb der Selbstwahl (Kräuter sammeln): für „Alle sammeln“.</summary>
        public static Wahl WahlFuer(string name)
        {
            var w = FindeWahl(name); if (w.aufgabe != null) return w;
            foreach (var (praefixe, a) in Aufgaben) if (a.Name == name) return new Wahl { aufgabe = a, praefixe = praefixe };
            return default;
        }

        /// <summary>Ziele einer Wahl im Umkreis des Zentrums, nächste zum Menschen zuerst, höchstens sechs.</summary>
        public static Transform[] ZieleIn(Wahl w, Transform welt, Transform marken, Vector3 zentrum, float radius, Vector3 von)
        {
            var liste = new List<Transform>(); if (w.aufgabe == null) return liste.ToArray();
            float r2 = radius * radius;
            if (w.praefixe != null && welt != null)
                foreach (Transform o in welt)
                {
                    var d = o.position - zentrum; d.y = 0f; if (d.sqrMagnitude > r2) continue;
                    foreach (var p in w.praefixe) if (o.name.StartsWith(p)) { liste.Add(o); break; }
                }
            if (w.marke != null && marken != null)
                foreach (Transform o in marken) { var d = o.position - zentrum; d.y = 0f; if (d.sqrMagnitude <= r2 && o.name.StartsWith(w.marke)) liste.Add(o); }
            liste.Sort((a, b) => (a.position - von).sqrMagnitude.CompareTo((b.position - von).sqrMagnitude));
            if (liste.Count > 6) liste.RemoveRange(6, liste.Count - 6);
            return liste.ToArray();
        }

        static readonly string[] LagerObjekte = { "Zelt", "Feuer", "Lagerfeuer", "Holzstapel", "Trockengestell", "Vorratsgrube", "Totem", "Fackel" };

        /// <summary>Holzvorrat, Verbrauch und Reichweite für das Lagerfeuer.</summary>
        static string Holzlage()
        {
            var st = Stamm.Aktiv; var w = Wirtschaft.Aktiv; if (st == null || w == null) return "\nVerbraucht: 8 Holz je Tag";
            int holz = st.Wert("Holz"); float jeTag = w.HolzJeTag, bisMorgen = w.HolzBisMorgen();
            float tage = jeTag > 0f ? holz / jeTag : 99f;
            string reichweite = tage >= 2f ? Mathf.FloorToInt(tage) + " Tage" : tage >= 1f ? "gut 1 Tag" : Mathf.RoundToInt(tage * 24f) + " Stunden";
            string nacht = holz >= bisMorgen ? "brennt bis Sonnenaufgang durch" : "erlischt vor Sonnenaufgang, es fehlen " + Mathf.CeilToInt(bisMorgen - holz) + " Holz";
            return "\nHolz: " + holz + " im Lager (" + st.Obergrenze("Holz") + " passen), Verbrauch " + Mathf.RoundToInt(w.FeuerHolzJeTag) + " je Tag + " + w.Fackeln.Length + " Fackeln je 1 je Nacht = " + Mathf.RoundToInt(jeTag) + " je Tag, reicht " + reichweite + "\nNacht: " + nacht + " (" + Mathf.CeilToInt(bisMorgen) + " Holz nötig)";
        }

        /// <summary>Zeile "Schläft hier: …" für ein Zelt (nach Objektnamen; bei mehreren Zelten das nächste Gewählte).</summary>
        static string Bewohner(string objektName)
        {
            var aw = Aktiv != null ? Aktiv.Auswahl : null; var ziel = aw != null && aw.Gewaehlt != null ? aw.Gewaehlt.T : null;
            if (ziel == null || !ziel.name.StartsWith("Zelt")) return "";
            var namen = new List<string>(); int drin = 0;
            foreach (var sm in FindObjectsByType<Sammler>(FindObjectsSortMode.None))
                if (sm.Zelt == ziel) { var p = sm.GetComponent<Person>(); if (p != null) { namen.Add(p.Name); if (p.ImZelt) drin++; } }
            foreach (var b in FindObjectsByType<Begleiter>(FindObjectsSortMode.None))   // Kinder ohne Sammler bekommen ihr Zelt über den Begleiter
                if (b.Zelt == ziel && b.GetComponent<Sammler>() == null) { var p = b.GetComponent<Person>(); if (p != null && !namen.Contains(p.Name)) { namen.Add(p.Name); if (p.ImZelt) drin++; } }
            if (namen.Count == 0) return "\nSchläft hier: niemand zugeteilt";
            return "\nSchläft hier: " + string.Join(", ", namen) + " (" + namen.Count + "/4" + (drin > 0 ? ", " + drin + " gerade drin" : "") + ")";
        }

        /// <summary>Was ein Weltobjekt bietet, schützt oder speichert, für das Auswahlfenster.</summary>
        /// <summary>Text im Auswahlfenster für einen Speicher: was er hält und wer hier ablädt (aus den Aufgaben).</summary>
        public static string SpeicherText(Speicher sp)
        {
            var namen = new List<string>(); foreach (var k in sp.Schluessel) namen.Add(Auswahl.Speichername(k));
            var wer = new List<string>();
            foreach (var (_, a) in Aufgaben)
                if (a.Ertraege != null && a.Ertraege.Length > 0 && System.Array.IndexOf(sp.Schluessel, a.Ertraege[0].Schluessel) >= 0 && !wer.Contains(a.Name)) wer.Add(a.Name);
            return "Speichert: " + string.Join(", ", namen) + (wer.Count > 0 ? "\nHier laden ab: " + string.Join(", ", wer) : "");
        }

        public static string Beschreibung(string objektName)
        {
            string n = objektName;
            bool Ist(params string[] p) { foreach (var x in p) if (n.StartsWith(x)) return true; return false; }
            if (Ist("Grab_")) return Grab.Text(n);
            if (Ist("Beerenstrauch")) return "Bietet: Beeren (2 je Gang)";
            if (Ist("Pilze")) return "Bietet: Pilze (1 je Gang)";
            if (Ist("Kraut", "Farn")) return "Bietet: Kräuter (1 je Gang)\nHeilkraft: 1 Kraut heilt 0,2 Verletzung bei der Erholung am Feuer";
            if (Ist("Laubbaum")) return "Bietet: Holz (3 je Gang, mit Faustkeil), Nüsse (2 je Gang)";
            if (Ist("Nadelbaum", "Mammutbaum", "Totbaum")) return "Bietet: Holz (3 je Gang, mit Faustkeil)";
            if (Ist("Totholz", "Baumstumpf")) return "Bietet: Holz (2 je Gang, ohne Werkzeug)";
            if (Ist("Fels", "Stein", "Feuerstein", "Kiesel")) return "Bietet: Feuerstein (1 je Gang, 70 %), Ocker (1 je Gang, 20 %)";
            if (Ist("Lagerfeuer", "Feuer")) return "Schutz: hält Raubtiere im Umkreis von 4,5 m fern, solange es brennt\nHeilung: Verletzte erholen sich hier 5-mal schneller" + Holzlage();
            if (Ist("Fackel")) return "Schutz: hält Raubtiere im Umkreis von 4,5 m fern, Licht am Abend\nVerbraucht: 1 Holz je Nacht";
            if (Ist("Zelt")) return "Schutz: Schlafplatz für 4, nachts sicher vor Raubtieren\nErholung: Verletzte heilen im Schlaf wie am Feuer" + Bewohner(objektName);
            if (Ist("Holzstapel")) return "Speichert: Holz";
            if (Ist("Trockengestell")) return "Speichert: Fleisch, Fisch und Felle";
            if (Ist("Vorratsgrube")) return "Speichert: Nüsse und Honig";
            if (Ist("Kraeutergestell")) return "Speichert: Kräuter";
            if (Ist("Beerenkorb")) return "Speichert: Beeren";
            if (Ist("Pilzkorb")) return "Speichert: Pilze";
            if (Ist("Wasserschlaeuche")) return "Speichert: Wasser";
            if (Ist("Knochenhaufen")) return "Speichert: Knochen";
            if (Ist("Werkplatz")) return "Speichert: Feuerstein und Ocker";
            if (Ist("Totem")) return "Heiliger Ort: Festplatz, beim Feiern (F) tanzt der Stamm hier im Reigen";
            if (Ist("Steinkreis", "Opferstein", "Monolith", "Hoehlenmalerei")) return "Heiliger Ort: Versammlungsplatz, ohne Wirkung";
            if (Ist("Einbaum")) return "Boot am Ufer, noch ohne Verwendung";
            if (Ist("Schilf", "Seerosen")) return "Uferpflanze, ohne Ertrag";
            if (Ist("Wasserstelle")) return "Bietet: Wasser (4 je Gang)";
            if (Ist("Fischplatz")) return "Bietet: Fisch (1 je Gang, 80 %, mit Harpune)";
            if (Ist("Jagdplatz")) return "Bietet: Fleisch, Fell, Knochen (mit Speer)";
            return "Ohne Ertrag";
        }

        /// <summary>Was ein Tier bietet oder droht.</summary>
        public static string Beschreibung(Streuner s)
        {
            if (s == null) return "";
            if (s.Lebensraum == Streuner.Raum.Wasser) return s.name.StartsWith("Fische") ? "Bietet: Fisch (1 je Gang, 80 %, mit Harpune)" : "Wassertier, ohne Ertrag";
            if (s.Art == Streuner.Wesen.Raubtier) return "Gefahr: jagt Menschen in " + s.Jagdweite.ToString("F0") + " m, ein Biss verletzt " + s.Schaden.ToString("F2") + "\nMeidet brennendes Feuer (4,5 m)";
            if (s.Art == Streuner.Wesen.Beute) return "Bietet: Fleisch (2), Fell (1, 50 %), Knochen (1, 60 %) je Jagd, mit Speer\nScheut Menschen";
            return "Zahm, ohne Ertrag";
        }

        /// <summary>Letzter Befehl, für Anzeigen und Tests.</summary>
        public string Letzter { get; private set; } = "";

        Vector2 start; bool haelt; GameObject marke; float markeZeit;

        void Update()
        {
#if ENABLE_INPUT_SYSTEM
            var maus = Mouse.current;
            if (maus != null)
            {
                Vector2 pos = maus.position.ReadValue();
                if (maus.rightButton.wasPressedThisFrame) { haelt = true; start = pos; }
                if (haelt && maus.rightButton.wasReleasedThisFrame)
                {
                    haelt = false;
                    if ((pos - start).magnitude <= Schwenkgrenze && Auswahl != null && !Auswahl.UeberHud(pos)) Befehl(pos);
                }
            }
#endif
            if (marke != null)
            {   // Zielmarke: Ring schrumpft in 0,8 s und verschwindet
                markeZeit += Time.deltaTime; float f = 1f - markeZeit / 0.8f;
                if (f <= 0f) marke.SetActive(false); else marke.transform.localScale = Vector3.one * (0.6f + 1.4f * f);
            }
        }

        /// <summary>Befehl an alle gewählten Sammler für den Punkt unter dem Zeiger.</summary>
        public void Befehl(Vector2 schirm)
        {
            var cam = Camera.main; if (cam == null || Auswahl == null) return;
            var ziel = Auswahl.Naechste(schirm);
            Vector3? punkt = Bodenpunkt(cam.ScreenPointToRay(schirm));
            if (Lagerumzug.Stand == Lagerumzug.Phase.Unterwegs && ziel == null && punkt != null)
            {   // Umzug: ein Rechtsklick auf den Boden führt den ganzen Stamm
                if (Lagerumzug.Aktiv.Ziehe(punkt.Value)) { ZeigeMarke(Gelaende.AufBoden(punkt.Value)); Letzter = "Der Stamm zieht"; } else Letzter = Lagerumzug.Aktiv.Meldung;
                return;
            }
            if (ziel != null) punkt = ziel.T.position;
            if (punkt == null) return;
            Fuehre(punkt.Value, ziel);
        }

        /// <summary>Befehl für einen Weltpunkt, wahlweise mit getroffenem Ziel; auch für Tests ohne Maus.</summary>
        public void Fuehre(Vector3 punkt, Auswahl.Ziel ziel)
        {
            var leute = new List<Sammler>();
            foreach (var z in Auswahl.Gewaehlte) { var s = z.P != null ? z.P.GetComponent<Sammler>() : null; if (s != null && s.enabled) leute.Add(s); }
            if (leute.Count == 0) { Letzter = "niemand gewählt"; return; }

            Aufgabe aufgabe = null; Transform[] ziele = null; string was = "";
            if (ziel != null && ziel.S != null && ziel.P == null)
            {   // Tier: Beute wird gejagt, Fische gefischt, Raubtiere nur angelaufen
                if (ziel.S.Lebensraum == Streuner.Raum.Wasser) { aufgabe = Fischen; ziele = new[] { Uferstelle(punkt, leute[0].transform.position, "Fischplatz") }; }
                else if (ziel.S.Art == Streuner.Wesen.Beute) { aufgabe = Jagen; ziele = new[] { Marke("Jagdplatz", Gelaende.AufBoden(punkt)) }; }
            }
            else if (ziel != null && ziel.Objekt)
            {
                string n = ziel.T.name;
                foreach (var (praefixe, a) in Aufgaben) foreach (var p in praefixe) if (n.StartsWith(p)) { aufgabe = a; break; }
                if (aufgabe != null) ziele = Gleichartige(ziel.T);
                else foreach (var l in LagerObjekte) if (n.StartsWith(l)) { was = "heimkehren"; punkt = Lager; break; }
            }
            else if (ziel == null)
            {
                float h = Gelaende.HoeheBei(punkt); var g = Gelaende.Aktiv;
                if (h < Meeresspiegel) { aufgabe = Fischen; ziele = new[] { Uferstelle(punkt, leute[0].transform.position, "Fischplatz") }; }
                else if (g != null && h < g.Wasser) { aufgabe = WasserHolen; ziele = new[] { Uferstelle(punkt, leute[0].transform.position, "Wasserstelle") }; }
            }

            if (aufgabe != null)
            {
                foreach (var s in leute) s.Uebernimm(aufgabe, ziele);
                Letzter = aufgabe.Name + " (" + leute.Count + ")";
            }
            else
            {   // laufen: mehrere verteilen sich um den Punkt
                var mitte = Gelaende.AufBoden(punkt);
                for (int i = 0; i < leute.Count; i++)
                {
                    var p = mitte;
                    if (leute.Count > 1) { float a = i * Mathf.PI * 2f / leute.Count, r = 0.5f + 0.25f * (leute.Count / 4); p += new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r); }
                    leute[i].Gehe(Hindernisse.Schiebe(p, leute[i].Koerper + 0.1f));
                }
                Letzter = (was == "" ? "gehen" : was) + " (" + leute.Count + ")";
            }
            ZeigeMarke(Gelaende.AufBoden(punkt));
        }

        /// <summary>Das Objekt selbst und gleichartige Objekte im Umkreis, nächste zuerst.</summary>
        Transform[] Gleichartige(Transform t)
        {
            string basis = Basis(t.name); var liste = new List<Transform> { t };
            if (Welt != null) foreach (Transform o in Welt)
                if (o != t && Basis(o.name) == basis && Vector3.Distance(o.position, t.position) <= Umkreis) liste.Add(o);
            liste.Sort((a, b) => Vector3.Distance(a.position, t.position).CompareTo(Vector3.Distance(b.position, t.position)));
            if (liste.Count > 6) liste.RemoveRange(6, liste.Count - 6);
            return liste.ToArray();
        }
        static string Basis(string n) { int i = n.IndexOf('_'); return i > 0 ? n.Substring(0, i) : n; }

        /// <summary>Marke am Ufer: vom Menschen aus Richtung Wasserpunkt bis zum letzten Landpunkt.</summary>
        Transform Uferstelle(Vector3 wasser, Vector3 von, string name)
        {
            var g = Gelaende.Aktiv; float spiegel = g != null ? g.Wasser : -0.45f;
            var d = wasser - von; d.y = 0f; float len = d.magnitude; if (len < 0.1f) return Marke(name, Gelaende.AufBoden(wasser));
            d /= len; var land = von;
            for (float t = 0f; t <= len; t += 0.25f) { var p = von + d * t; if (Gelaende.HoeheBei(p) < spiegel + 0.05f) break; land = p; }
            return Marke(name, Gelaende.AufBoden(land + d * 0.1f));
        }

        Transform Marke(string name, Vector3 p)
        {
            var go = new GameObject(name); go.transform.position = p;
            if (Zielmarken != null) go.transform.SetParent(Zielmarken);
            return go.transform;
        }

        void ZeigeMarke(Vector3 p)
        {
            if (marke == null)
            {
                marke = new GameObject("Befehlsmarke"); marke.AddComponent<MeshFilter>().sharedMesh = Auswahl.Ringnetz;
                var mr = marke.AddComponent<MeshRenderer>(); mr.sharedMaterial = Auswahl.Ringmaterial;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            }
            marke.SetActive(true); marke.transform.position = p + Vector3.up * 0.04f; markeZeit = 0f;
        }

        /// <summary>Schnittpunkt eines Strahls mit dem Gelände (Schrittsuche, dann Halbierung); null, wenn er ins Leere geht.</summary>
        public static Vector3? Bodenpunkt(Ray ray)
        {
            float a = 0f; Vector3 pa = ray.origin;
            if (pa.y < Gelaende.HoeheBei(pa)) return null;
            for (float t = 1f; t <= 600f; t += 1f)
            {
                var p = ray.GetPoint(t);
                if (p.y < Gelaende.HoeheBei(p))
                {
                    float lo = a, hi = t;
                    for (int i = 0; i < 12; i++) { float m = 0.5f * (lo + hi); var q = ray.GetPoint(m); if (q.y < Gelaende.HoeheBei(q)) hi = m; else lo = m; }
                    return Gelaende.AufBoden(ray.GetPoint(hi));
                }
                a = t; pa = p;
                if (p.y < -5f) return null;
            }
            return null;
        }
    }
}
