using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Landschaft
{
    /// <summary>
    /// Zoomkette (Wiki: Zoomkette): vom Erdball bis ins Lager des Stamms und zurück, wie ein durchgehender Zoom.
    /// Erdball → Wanderkarte → Lager: Wer am nächsten Abstand weiter hineinscrollt, fliegt weiter hinunter, das Bild blendet ab
    /// und die nächste Szene beginnt an derselben Stelle, von oben. Herauszoomen am größten Abstand führt eine Stufe zurück.
    /// Auf der Wanderkarte gleitet die Kamera vorher zum Stamm (Vézère-Tal), denn das Lager ist das Lager dieses Stamms.
    /// Erdball und Wanderkarte werden jedes Mal neu geladen. Das Lager bleibt geladen: Beim Herauszoomen wird es geparkt
    /// (alle Wurzelobjekte aus, die Zeit steht), beim Hineinzoomen läuft es genau dort weiter, wo es stand.
    /// </summary>
    public sealed class Zoomkette : MonoBehaviour
    {
        public enum Stufe { Keine = -1, Erdball = 0, Wanderkarte = 1, Lager = 2 }

        public const string Ordner = "Assets/Landschaft/Szenen/";
        public static readonly string[] Pfade = { Ordner + "Erdball_Eiszeit.unity", Ordner + "Wanderkarte_Frankreich.unity", Ordner + "Sammeltest_Gross.unity" };
        public static readonly string[] Namen = { "Erdball", "Wanderkarte", "Lager" };
        /// <summary>Der Stamm im Vézère-Tal bei Les Eyzies (Breite, Länge): Start der Wanderkarte, Stamm auf dem Erdball.</summary>
        public static readonly Vector2 StammOrt = new Vector2(44.94f, 1.01f);
        public const float Abblenden = 0.45f, Aufblenden = 0.5f;

        /// <summary>Wohin führt ein Zoom über die Grenze? +1 hinein, −1 hinaus; Keine: dort hört die Kette auf.</summary>
        public static Stufe Naechste(Stufe von, int richtung)
        {
            if (von == Stufe.Keine || richtung == 0) return Stufe.Keine;
            int n = (int)von + (richtung > 0 ? 1 : -1);
            return n < 0 || n > 2 ? Stufe.Keine : (Stufe)n;
        }

        /// <summary>Läuft gerade ein Wechsel? Dann nehmen die Kameras keine Eingaben an.</summary>
        public static bool Laeuft { get; private set; }
        /// <summary>Wie schwarz das Bild ist (0 … 1).</summary>
        public static float Deckung { get; private set; }
        /// <summary>Zuletzt gewechselt: von, nach (für Tests und die Anzeige).</summary>
        public static Stufe Von { get; private set; } = Stufe.Keine;
        public static Stufe Nach { get; private set; } = Stufe.Keine;
        static float breite, laenge;   // Stelle, an der es weitergeht (Erdball und Wanderkarte)
        static float hoeheKm;          // Abstand der Kamera am Ende des Flugs in km: die nächste Szene beginnt im selben Maßstab
        static string hinweis; static float hinweisBis;
        static Zoomkette instanz;
        static Scene lager;                    // geparktes Lager (bleibt geladen, solange man auf Karte oder Erdball ist)
        static List<GameObject> lagerAn;       // Wurzelobjekte, die beim Parken an waren
        static float lagerZeitraffer = 1f;

        /// <summary>Wartet ein geparktes Lager im Hintergrund?</summary>
        public static bool LagerGeparkt => lagerAn != null && lager.IsValid() && lager.isLoaded;

        /// <summary>Beim Start des Play-Modus alles zurücksetzen (ohne Domain-Reload bleiben statische Felder sonst stehen).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zuruecksetzen()
        {
            Laeuft = false; Deckung = 0f; Von = Nach = Stufe.Keine; hinweis = null; instanz = null;
            lager = default; lagerAn = null; lagerZeitraffer = 1f;
        }

        /// <summary>Lager parken: alle Wurzelobjekte aus (Menschen, Tiere, Zeit, Licht, Kamera, Oberfläche). Nichts läuft weiter.</summary>
        public static void ParkeLager(Scene s)
        {
            lager = s; lagerZeitraffer = Time.timeScale; lagerAn = new List<GameObject>();
            foreach (var go in s.GetRootGameObjects()) if (go.activeSelf) { lagerAn.Add(go); go.SetActive(false); }
        }

        /// <summary>Geparktes Lager wieder einschalten und zur aktiven Szene machen.</summary>
        public static void WeckeLager()
        {
            if (!LagerGeparkt) return;
            SceneManager.SetActiveScene(lager);
            foreach (var go in lagerAn) if (go != null) go.SetActive(true);
            lagerAn = null; Time.timeScale = lagerZeitraffer;
        }

        static Zoomkette Instanz
        {
            get
            {
                if (instanz == null)
                {
                    var go = new GameObject("Zoomkette") { hideFlags = HideFlags.DontSave };
                    DontDestroyOnLoad(go); instanz = go.AddComponent<Zoomkette>();
                }
                return instanz;
            }
        }

        /// <summary>Unten in der Mitte kurz anzeigen, wohin weiteres Scrollen führt (die Kameras rufen das am Rand des Zooms).</summary>
        public static void Hinweis(Stufe von, int richtung)
        {
            var z = Naechste(von, richtung);
            if (z == Stufe.Keine || !Application.isPlaying) return;
            hinweis = (richtung > 0 ? "Weiter hineinscrollen: " : "Weiter herausscrollen: ") + Namen[(int)z]
                + (z == Stufe.Lager ? " des Stamms" : z == Stufe.Wanderkarte && richtung > 0 ? " (2,5 km je Feld)" : "");
            hinweisBis = Time.unscaledTime + 0.25f;
            _ = Instanz;
        }

        // ================================================================== Auslösen (von den Kameras)
        /// <summary>Erdball: weiter hinein über dem Flicken → Wanderkarte an dieser Stelle.</summary>
        public static void VomErdball(ErdballKamera k)
        {
            if (Laeuft || !Application.isPlaying) return;
            breite = k.Breite; laenge = Mathf.Repeat(k.Laenge + 180f, 360f) - 180f;
            float r = k.Erde != null ? k.Erde.Radius : 64f, a = k.Abstand, b = r + (a - r) * 0.55f;   // 1 Einheit = 100 km
            hoeheKm = (b - r) * 100f;
            Instanz.StartCoroutine(Instanz.Wechsel(Stufe.Erdball, Stufe.Wanderkarte, t => k.Abstand = Mathf.Lerp(a, b, t)));
        }

        /// <summary>Spielkamera (Wanderkarte oder Lager) über den Rand des Zooms: +1 hinein, −1 hinaus.</summary>
        public static void VonSpielkamera(Spielkamera k, int richtung)
        {
            if (Laeuft || !Application.isPlaying) return;
            var ziel = Naechste(k.Zoomstufe, richtung);
            if (ziel == Stufe.Keine) return;
            System.Action<float> flug;
            if (richtung > 0)
            {
                Vector3 von = k.Ziel, nach = k.Ziel;
                var stamm = k.Zoomstufe == Stufe.Wanderkarte ? Object.FindFirstObjectByType<Wanderstamm>() : null;
                if (stamm != null) nach = stamm.transform.position;   // erst zum Stamm gleiten
                float a = k.Abstand;
                flug = t => { k.Ziel = Vector3.Lerp(von, nach, Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, t * 1.6f))); k.Abstand = Mathf.Lerp(a, k.MinHoehe * 1.05f, t * t); };
            }
            else
            {
                float a = k.Abstand;
                flug = t => k.Abstand = a * (1f + 1.2f * t * t);
                hoeheKm = a * 2.2f * (Wanderkarte.Aktiv != null ? Wanderkarte.Aktiv.Km : 2.5f);
            }
            if (k.Zoomstufe == Stufe.Wanderkarte && Wanderkarte.Aktiv != null)
            {   // Stelle merken: hinaus zum Erdball dort, wo die Kamera hinsieht
                var lb = Wanderkarte.Aktiv.LaengeBreite(k.Ziel.x, k.Ziel.z); laenge = lb.x; breite = lb.y;
            }
            Instanz.StartCoroutine(Instanz.Wechsel(k.Zoomstufe, ziel, flug));
        }

        // ================================================================== Ablauf
        IEnumerator Wechsel(Stufe von, Stufe nach, System.Action<float> flug)
        {
            Laeuft = true; Von = von; Nach = nach; hinweis = null;
            // 1) weiterfliegen und abblenden
            float dauer = von == Stufe.Wanderkarte && nach == Stufe.Lager ? Abblenden * 1.8f : Abblenden;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / dauer)
            {
                flug?.Invoke(t); Deckung = Mathf.SmoothStep(0f, 1f, t); yield return null;
            }
            Deckung = 1f; yield return null;
            // 2) nächste Szene: das Lager parken bzw. wecken, sonst laden (Zeitraffer der alten Szene nicht mitnehmen)
            var alt = SceneManager.GetActiveScene();
            if (von == Stufe.Lager) ParkeLager(alt);
            Time.timeScale = 1f;
            if (nach == Stufe.Lager && LagerGeparkt)
            {   // zurück ins Lager: Karte entladen, Lager läuft weiter, wo es stand
                var weg = SceneManager.UnloadSceneAsync(alt);
                while (weg != null && !weg.isDone) yield return null;
                WeckeLager();
            }
            else
            {
                bool behalten = LagerGeparkt;   // ein geparktes Lager darf nicht mit entladen werden
                var modus = new LoadSceneParameters(behalten ? LoadSceneMode.Additive : LoadSceneMode.Single);
                AsyncOperation lade;
#if UNITY_EDITOR
                lade = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(Pfade[(int)nach], modus);
#else
                lade = SceneManager.LoadSceneAsync(Pfade[(int)nach], modus);
#endif
                while (lade != null && !lade.isDone) yield return null;
                if (behalten)
                {
                    var neu = SceneManager.GetSceneByPath(Pfade[(int)nach]);
                    if (neu.IsValid()) SceneManager.SetActiveScene(neu);
                    if (von != Stufe.Lager && alt.IsValid() && alt.isLoaded && alt != lager)
                    {
                        var weg = SceneManager.UnloadSceneAsync(alt);
                        while (weg != null && !weg.isDone) yield return null;
                    }
                }
            }
            yield return null; yield return null;   // alle Start() der neuen Szene sind gelaufen
            // 3) ankommen: dieselbe Stelle, von oben bzw. von nah
            float sollAb = Ankommen(von, nach);
            // 4) aufblenden, die Bewegung geht weiter
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / Aufblenden) { Deckung = 1f - Mathf.SmoothStep(0f, 1f, t); yield return null; }
            Deckung = 0f; Laeuft = false;
        }

        /// <summary>Kamera der neuen Szene an die Stelle setzen. Hinein: vom größten Abstand aus weiter hinunter; hinaus: vom nächsten Abstand weiter hinauf.</summary>
        static float Ankommen(Stufe von, Stufe nach)
        {
            bool hinein = nach > von;
            if (nach == Stufe.Erdball)
            {
                var k = Object.FindFirstObjectByType<ErdballKamera>();
                if (k == null) return 0f;
                float r = k.Erde != null ? k.Erde.Radius : 64f, ab = Mathf.Max(k.NaechsterAbstandBei(breite, laenge), r + hoeheKm / 100f);
                k.Setze(breite, laenge, ab, ab * 1.08f);   // im selben Maßstab, dann noch ein Stück hinaus
                return 0f;
            }
            var s = Object.FindFirstObjectByType<Spielkamera>();
            if (s == null) return 0f;
            Vector3 ziel = s.Ziel;
            if (nach == Stufe.Wanderkarte)
            {
                var karte = Wanderkarte.Aktiv; var stamm = Object.FindFirstObjectByType<Wanderstamm>();
                if (hinein && karte != null) ziel = karte.Punkt(laenge, breite);
                else if (stamm != null) ziel = stamm.transform.position;
                if (stamm != null) stamm.Folgen = !hinein;   // von oben: die Kamera bleibt, wo sie war; aus dem Lager: beim Stamm
            }
            if (hinein && nach == Stufe.Wanderkarte && Wanderkarte.Aktiv != null)
            {   // vom Erdball: im selben Maßstab beginnen und weiter hinunter
                float ab = Mathf.Clamp(hoeheKm / Wanderkarte.Aktiv.Km, s.MinAbstand * 2f, s.MaxAbstand);
                s.Setze(ziel, ab, ab * 0.7f);
            }
            else if (hinein) s.Setze(ziel, s.MaxAbstand * 1.25f, s.MaxAbstand * 0.8f);
            else s.Setze(ziel, s.MinAbstand * 0.7f, s.MinAbstand * 2f);
            return 0f;
        }

        // ================================================================== Anzeige
        static Texture2D schwarz; GUIStyle stil;

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (Deckung > 0.001f)
            {
                if (schwarz == null) { schwarz = new Texture2D(1, 1); schwarz.SetPixel(0, 0, Color.black); schwarz.Apply(); }
                GUI.color = new Color(1f, 1f, 1f, Deckung); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), schwarz); GUI.color = Color.white;
            }
            string text = Laeuft && Deckung > 0.95f ? Namen[(int)Nach] + " …" : hinweis != null && Time.unscaledTime < hinweisBis ? hinweis : null;
            if (text == null) return;
            if (stil == null) { stil = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontSize = 15 }; stil.normal.textColor = new Color(0.96f, 0.94f, 0.86f); }
            var r = new Rect(Screen.width / 2f - 180f, Screen.height - 64f, 360f, 30f);
            GUI.Box(r, text, stil);
        }
    }
}
