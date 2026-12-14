using System.Collections.Generic;
using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Nebel des Krieges, gemeinsam für Szene und Minikarte. Zwei Schichten über einem Raster von
    /// <see cref="Aufloesung"/>² Zellen: <b>entdeckt</b> (war je ein Stammesmitglied in der Nähe; bleibt) und
    /// <b>sichtbar</b> (sieht gerade mindestens ein Mitglied; wird jeden Takt neu berechnet). Aus beiden entsteht
    /// eine Textur (Alpha 1 unbekannt, Dämmerung entdeckt ohne Sicht, 0 sichtbar). Auf der Minikarte liegt sie
    /// schwarz über der Karte; in der Szene verwischt der Vollbild-Pass Landschaft/NebelSchleier damit alles
    /// Unbekannte weich, bei gleichen Farben und gleicher Helligkeit.
    /// <para>Im Entdeckten ohne Sicht ist das Gelände bekannt, der Zustand aber nicht: Tiere sind dort aus (erst ab
    /// <see cref="Schwelle"/> Sicht zu sehen, mit Hysterese gegen Flackern), Vorkommen zeigen den zuletzt gesehenen Vorrat
    /// (<see cref="Vorkommen"/>), gewählte Tiere fallen aus der Auswahl und das Auswahlfenster nennt den Zustand unbekannt
    /// (<see cref="Auswahl"/>). Nur der eigene Hund bleibt immer sichtbar. Das Lager sieht nur, solange das Feuer steht,
    /// und dort, wo es gerade steht (<see cref="Lagerumzug"/>).</para>
    /// </summary>
    public sealed class Sichtfeld : MonoBehaviour
    {
        public static Sichtfeld Aktiv { get; private set; }

        [Tooltip("Halbe Kantenlänge des Rasters in Metern (gleich dem Minikartenradius)")] public float Radius = 34f;
        public int Aufloesung = 128;
        [Tooltip("Sichtweite eines Menschen in Metern")] public float Sichtweite = 12f;
        [Tooltip("Sichtweite des Lagers (Feuer) in Metern")] public float Lagerradius = 20f;
        public Vector3 Lager = Vector3.zero;
        [Tooltip("Sekunden zwischen zwei Aktualisierungen")] public float Takt = 0.4f;
        [Range(0f, 1f), Tooltip("Dunkelheit über Entdecktem, das gerade niemand sieht")] public float Daemmerung = 0.55f;
        [Tooltip("Verwischungsradius des Vollbild-Passes in Texeln bei völlig Unbekanntem")] public float Verwischung = 5f;
        [Tooltip("Wurzel der Tiere: nur im gerade Sichtbaren gezeigt")] public Transform Tiere;

        /// <summary>Ab diesem Sichtwert gilt ein Ort als „im Blick“: Tiere erscheinen, Vorräte werden aktuell. Darunter
        /// liegt der dunkle, verwischte Rand des Nebels.</summary>
        public const float Schwelle = 0.6f;
        const float TierAn = 0.7f, TierAus = 0.5f;

        /// <summary>Sieht der Stamm diesen Ort gerade deutlich? Ohne Sichtfeld (Editor, Tests ohne Nebel) immer ja.</summary>
        public static bool Gesehen(Vector3 welt) => Aktiv == null || Aktiv.entdeckt == null || Aktiv.Sichtbar(welt) >= Schwelle;

        /// <summary>Der Hund des Stammes gehört dazu und bleibt sichtbar; fremde Hunde sind Tiere.</summary>
        public static bool Eigener(Transform t) { var h = t != null ? t.GetComponent<Hund>() : null; return h != null && h.enabled; }

        public Texture2D Textur { get; private set; }
        float[] entdeckt, sichtbar; Color32[] px; float timer;
        readonly List<(Transform t, Renderer[] r, bool tier)> objekte = new List<(Transform, Renderer[], bool)>();
        readonly List<bool> gezeigt = new List<bool>();

        void OnEnable() { Aktiv = this; UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering += VorKamera; }
        void OnDisable() { if (Aktiv == this) Aktiv = null; Shader.SetGlobalVector("_NebelParam", Vector4.zero); UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= VorKamera; }

        /// <summary>Nur die Spielkamera bekommt den Nebelschleier; Porträt-, Kachel- und Minikartenkamera rendern scharf.</summary>
        void VorKamera(UnityEngine.Rendering.ScriptableRenderContext ctx, Camera cam)
        {
            bool haupt = cam == Camera.main;
            Shader.SetGlobalVector("_NebelParam", new Vector4(0f, Radius, 0f, haupt ? Verwischung : 0f));
        }

        void Start()
        {
            Textur = new Texture2D(Aufloesung, Aufloesung, TextureFormat.RGBA32, false) { name = "Nebel", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            entdeckt = new float[Aufloesung * Aufloesung]; sichtbar = new float[entdeckt.Length]; px = new Color32[entdeckt.Length];
            Shader.SetGlobalTexture("_Nebel", Textur);
            if (Tiere != null) foreach (Transform c in Tiere) { objekte.Add((c, c.GetComponentsInChildren<Renderer>(true), true)); gezeigt.Add(false); }
            Decke(Lager, Lagerradius); Rechne();
        }

        void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = Takt;
            Rechne();
        }

        void Rechne()
        {
            System.Array.Clear(sichtbar, 0, sichtbar.Length);
            var lu = Lagerumzug.Aktiv;
            if (lu != null && lu.isActiveAndEnabled) { if (!Lagerumzug.Gepackt) Sieht(lu.Mitte, Lagerradius); }   // das Lager sieht nur, wo sein Feuer steht
            else Sieht(Lager, Lagerradius);
            foreach (var p in Person.Alle) if (p != null) Sieht(p.transform.position, Sichtweite);
            for (int i = 0; i < entdeckt.Length; i++)
            {
                float e = entdeckt[i], s = sichtbar[i];
                float a = (1f - e) + e * (1f - s) * Daemmerung;       // unbekannt 1, entdeckt ohne Sicht = Dämmerung, sichtbar 0
                px[i] = new Color32(0, 0, 0, (byte)(255f * Mathf.Clamp01(a)));
            }
            Textur.SetPixels32(px); Textur.Apply(false);
            for (int i = 0; i < objekte.Count; i++)
            {
                var o = objekte[i]; if (o.t == null) continue;
                float s = Sichtbar(o.t.position);
                bool an = !o.tier || Eigener(o.t) || (gezeigt[i] ? s >= TierAus : s >= TierAn);   // Hysterese: am Rand kein Flackern
                gezeigt[i] = an;
                foreach (var r in o.r) if (r != null && r.enabled != an) r.enabled = an;
            }
        }

        /// <summary>Sicht und Entdeckung im Umkreis, weicher Rand.</summary>
        void Sieht(Vector3 welt, float radius)
        {
            Zeichne(sichtbar, welt, radius); Zeichne(entdeckt, welt, radius);
        }
        void Decke(Vector3 welt, float radius) => Zeichne(entdeckt, welt, radius);

        void Zeichne(float[] feld, Vector3 welt, float radius)
        {
            float zelle = 2f * Radius / Aufloesung;
            int cx = Mathf.RoundToInt((welt.x + Radius) / zelle), cz = Mathf.RoundToInt((welt.z + Radius) / zelle);
            int r = Mathf.CeilToInt(radius / zelle) + 1;
            for (int z = cz - r; z <= cz + r; z++)
            {
                if (z < 0 || z >= Aufloesung) continue;
                for (int x = cx - r; x <= cx + r; x++)
                {
                    if (x < 0 || x >= Aufloesung) continue;
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz)) * zelle;
                    float v = Mathf.Clamp01((radius - d) / (radius * 0.3f));
                    int i = z * Aufloesung + x; if (v > feld[i]) feld[i] = v;
                }
            }
        }

        float Lies(float[] feld, Vector3 welt)
        {
            if (feld == null) return 1f;
            float zelle = 2f * Radius / Aufloesung;
            int x = Mathf.Clamp(Mathf.RoundToInt((welt.x + Radius) / zelle), 0, Aufloesung - 1), z = Mathf.Clamp(Mathf.RoundToInt((welt.z + Radius) / zelle), 0, Aufloesung - 1);
            return feld[z * Aufloesung + x];
        }
        /// <summary>0 … 1: wurde dieser Ort schon entdeckt?</summary>
        public float Entdeckt(Vector3 welt) => Lies(entdeckt, welt);
        /// <summary>0 … 1: sieht gerade ein Stammesmitglied diesen Ort?</summary>
        public float Sichtbar(Vector3 welt) => Lies(sichtbar, welt);
    }
}
