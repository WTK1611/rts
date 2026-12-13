using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Landschaft.EditorTools
{
    /// <summary>Hängt <see cref="Geraeusche"/> an die Szene und weist die Clips aus Assets/Landschaft/Audio zu
    /// (erzeugt von Tools/geraeusche.py). Setzt auch die Donner-Aufnahmen am <see cref="Gewitter"/> des Wetters.</summary>
    public static class GeraeuscheBauer
    {
        public const string Ordner = "Assets/Landschaft/Audio";
        static readonly string[] Jahreszeiten = { "Fruehling", "Sommer", "Herbst", "Winter" };
        public static readonly string[] Auswahllaute = { "Mann", "Frau", "Kind", "Hund", "Wolf", "Hirsch", "Wildschwein", "Wildpferd", "Hoehlenbaer", "Mammut", "Hase", "Biber", "Ente", "Fische",
                                                         "Feuer", "Zelt", "Laubbaum", "Nadelbaum", "Strauch", "Fels", "Wasser", "Holz", "Vorratsgrube", "Heilig", "Sonst" };

        public static Geraeusche Baue(GameObject wurzel, Wetter wetter)
        {
            var g = new GameObject("Geraeusche").AddComponent<Geraeusche>(); g.transform.SetParent(wurzel.transform, false);
            for (int i = 0; i < 4; i++) { g.UmgebungTag[i] = Clip("Umgebung", Jahreszeiten[i] + "_Tag"); g.UmgebungNacht[i] = Clip("Umgebung", Jahreszeiten[i] + "_Nacht"); }
            g.Wind = Clip("Wetter", "Wind"); g.Sturm = Clip("Wetter", "Sturm"); g.Regen = Clip("Wetter", "Regen");
            g.Starkregen = Clip("Wetter", "Starkregen"); g.Schneetreiben = Clip("Wetter", "Schneetreiben");
            foreach (var n in Auswahllaute) g.Auswahllaute.Add(new Geraeusche.Klang { Name = n, Clips = Fassungen("Auswahl", n) });
            if (wetter != null)
            {
                var gw = wetter.GetComponent<Gewitter>() ?? wetter.gameObject.AddComponent<Gewitter>();
                gw.NahKlaenge = Fassungen("Donner", "Donner_nah"); gw.FernKlaenge = Fassungen("Donner", "Donner_fern");
            }
            var rufe = g.gameObject.AddComponent<Tierrufe>();   // Rufe wilder Tiere, tags und nachts (Audio/Tiere/Ruf_*)
            foreach (var r in Tierrufe.Tabelle) rufe.Rufe.Add(new Geraeusche.Klang { Name = r.Name, Clips = Fassungen("Tiere", "Ruf_" + r.Name) });
            int fehlt = g.UmgebungTag.Count(c => c == null) + g.UmgebungNacht.Count(c => c == null) + g.Auswahllaute.Count(k => k.Clips.Length == 0) + rufe.Rufe.Count(k => k.Clips.Length == 0);
            Debug.Log($"[Landschaft] Geräusche: {g.Auswahllaute.Sum(k => k.Clips.Length)} Auswahllaute, {8 - g.UmgebungTag.Count(c => c == null) - g.UmgebungNacht.Count(c => c == null)} Umgebungsschleifen, {rufe.Rufe.Sum(k => k.Clips.Length)} Tierrufe" + (fehlt > 0 ? $", {fehlt} fehlen" : ""));
            return g;
        }

        static AudioClip Clip(string gruppe, string name)
        {
            string pfad = $"{Ordner}/{gruppe}/{name}.ogg";
            var imp = AssetImporter.GetAtPath(pfad) as AudioImporter;
            if (imp != null)
            {   // Schleifen gestreamt, kurze Laute im Speicher
                var s = imp.defaultSampleSettings;
                var art = gruppe == "Umgebung" || gruppe == "Wetter" ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                if (s.loadType != art) { s.loadType = art; imp.defaultSampleSettings = s; imp.SaveAndReimport(); }
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(pfad);
        }

        static AudioClip[] Fassungen(string gruppe, string name)
        {
            var l = new List<AudioClip>();
            for (int i = 1; i <= 8; i++) { var c = Clip(gruppe, name + "_" + i); if (c != null) l.Add(c); }
            return l.ToArray();
        }
    }
}
