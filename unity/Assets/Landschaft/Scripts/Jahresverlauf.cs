using System;
using System.Collections.Generic;
using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Jahreszeiten: jedes Weltobjekt mit Jahreszeiten-Varianten hat vier Kinder (Frühling, Sommer, Herbst,
    /// Winter), von denen eines aktiv ist. Dazu wechseln die Farben des Geländes (Gras, Sand, Fels) und des
    /// Wassers (Eis im Winter). Läuft über <see cref="JahreszeitDauer"/> Sekunden je Jahreszeit.
    /// </summary>
    [ExecuteAlways]
    public sealed class Jahresverlauf : MonoBehaviour
    {
        [Serializable] public class Satz { public GameObject[] Varianten = new GameObject[4]; }

        public static readonly string[] Namen = { "Fruehling", "Sommer", "Herbst", "Winter" };

        [Tooltip("Dauer einer Jahreszeit in Sekunden")] public float JahreszeitDauer = 240f;
        [Range(0, 3)] public int Jahreszeit = 1;
        public bool Laufen = true;
        public List<Satz> Objekte = new List<Satz>();
        [Tooltip("Wasser: Submesh 0 See (friert im Winter zu), Submesh 1 Fluss (bleibt offen)")] public MeshRenderer Gelaende, Wasser, Meer;
        [Range(0f, 1f), Tooltip("Deckkraft des Wassers (Fische darunter bleiben sichtbar)")] public float WasserDeckkraft = 0.72f;

        // Materialreihenfolge des Geländes: Gras, Gras_Dunkel, Sand, Fels, Erde, Gras_Hell
        // Verspielte Palette (Dezember 2026): sattes Gelbgrün, kühler Fels, türkises Wasser
        public Color[] Gras = { new Color(0.56f, 0.74f, 0.30f), new Color(0.48f, 0.70f, 0.28f), new Color(0.68f, 0.60f, 0.24f), new Color(0.91f, 0.93f, 0.96f) };
        public Color[] GrasDunkel = { new Color(0.44f, 0.62f, 0.24f), new Color(0.37f, 0.58f, 0.22f), new Color(0.58f, 0.50f, 0.20f), new Color(0.86f, 0.89f, 0.93f) };
        public Color[] GrasHell = { new Color(0.65f, 0.82f, 0.35f), new Color(0.58f, 0.80f, 0.34f), new Color(0.76f, 0.66f, 0.27f), new Color(0.95f, 0.96f, 0.98f) };
        public Color[] Sand = { new Color(0.76f, 0.70f, 0.50f), new Color(0.78f, 0.72f, 0.52f), new Color(0.74f, 0.66f, 0.46f), new Color(0.84f, 0.84f, 0.82f) };
        public Color[] Fels = { new Color(0.52f, 0.54f, 0.58f), new Color(0.52f, 0.54f, 0.58f), new Color(0.54f, 0.53f, 0.54f), new Color(0.74f, 0.76f, 0.80f) };
        public Color[] WasserFarbe = { new Color(0.22f, 0.72f, 0.82f), new Color(0.20f, 0.74f, 0.84f), new Color(0.22f, 0.62f, 0.74f), new Color(0.80f, 0.90f, 0.97f) };
        public Color[] FlussFarbe = { new Color(0.22f, 0.70f, 0.82f), new Color(0.20f, 0.72f, 0.84f), new Color(0.22f, 0.60f, 0.72f), new Color(0.30f, 0.44f, 0.60f) };
        public Color[] MeerFarbe = { new Color(0.14f, 0.58f, 0.74f), new Color(0.12f, 0.58f, 0.74f), new Color(0.14f, 0.50f, 0.66f), new Color(0.26f, 0.36f, 0.50f) };

        public static Jahresverlauf Aktiv;
        void OnDisable() { if (Aktiv == this) Aktiv = null; }
        float zeit; int angewandt = -1;
        /// <summary>0 … 1 innerhalb der laufenden Jahreszeit.</summary>
        public float Fortschritt => JahreszeitDauer > 0f ? Mathf.Clamp01(zeit / JahreszeitDauer) : 0f;
        MaterialPropertyBlock block;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), ColorId = Shader.PropertyToID("_Color");

        void OnEnable() { Aktiv = this; angewandt = -1; }

        void Update()
        {
            if (Application.isPlaying && Laufen && JahreszeitDauer > 0f)
            {
                zeit += Time.deltaTime;
                if (zeit >= JahreszeitDauer) { zeit -= JahreszeitDauer; Jahreszeit = (Jahreszeit + 1) % 4; }
            }
            if (Jahreszeit != angewandt) Anwenden();
        }

        public void Setze(int jahreszeit) { Jahreszeit = Mathf.Clamp(jahreszeit, 0, 3); zeit = 0f; Anwenden(); }

        public void Anwenden()
        {
            angewandt = Jahreszeit;
            foreach (var s in Objekte)
            {
                if (s?.Varianten == null) continue;
                for (int i = 0; i < s.Varianten.Length; i++)
                    if (s.Varianten[i] != null && s.Varianten[i].activeSelf != (i == Jahreszeit)) s.Varianten[i].SetActive(i == Jahreszeit);
            }
            if (block == null) block = new MaterialPropertyBlock();
            if (Gelaende != null)
            {
                var farben = new[] { Gras, GrasDunkel, Sand, Fels, null, GrasHell };
                for (int i = 0; i < Mathf.Min(farben.Length, Gelaende.sharedMaterials.Length); i++)
                {
                    if (farben[i] == null) continue;
                    block.Clear(); block.SetColor(BaseColor, farben[i][Jahreszeit]); block.SetColor(ColorId, farben[i][Jahreszeit]);
                    Gelaende.SetPropertyBlock(block, i);
                }
            }
            if (Wasser != null)
            {
                var w = WasserFarbe[Jahreszeit]; w.a = Jahreszeit == 3 ? Mathf.Max(WasserDeckkraft, 0.94f) : WasserDeckkraft;   // Eis ist undurchsichtig
                block.Clear(); block.SetColor(BaseColor, w); block.SetColor(ColorId, w);
                Wasser.SetPropertyBlock(block, 0);
                if (Wasser.sharedMaterials.Length > 1)
                {
                    var f = FlussFarbe[Jahreszeit]; f.a = Jahreszeit == 3 ? 0.86f : WasserDeckkraft;     // der Fluss fließt auch im Winter (dunkel vor dem Schnee)
                    block.Clear(); block.SetColor(BaseColor, f); block.SetColor(ColorId, f);
                    Wasser.SetPropertyBlock(block, 1);
                }
            }
            if (Meer != null)
            {
                var m = MeerFarbe[Jahreszeit]; m.a = 0.92f;
                block.Clear(); block.SetColor(BaseColor, m); block.SetColor(ColorId, m);
                Meer.SetPropertyBlock(block);
            }
        }
    }
}
