using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Landschaft
{
    /// <summary>
    /// Runde Minikarte unten rechts: eine eigene Kamera schaut senkrecht von oben auf die Welt und rendert sie alle
    /// paar Sekunden in eine Textur (Norden oben). Darüber liegt die Nebeltextur des <see cref="Sichtfeld"/>s
    /// (dieselbe wie der Schleier in der Szene): Unbekanntes schwarz, Entdecktes halbdunkel, Sichtbares klar.
    /// Ein heller Keil zeigt Zielpunkt und Blickrichtung der Spielkamera, kleine Punkte die Menschen, ein oranger
    /// Punkt das Lagerfeuer.
    /// </summary>
    public sealed class Minikarte : MonoBehaviour
    {
        [Tooltip("Senkrecht nach unten gerichtete, orthografische Kamera; wird nur alle paar Sekunden für einen Frame eingeschaltet")]
        public Camera Kartenkamera;
        public RawImage Karte, Nebel;
        public RectTransform Keil, Lagerpunkt, Punkte;
        public Sprite Punktbild;
        public Spielkamera Spiel;
        [Tooltip("Halbe Kantenlänge des Weltausschnitts in Metern (Kreis der Karte); gleich dem Sichtfeld-Radius")] public float Radius = 34f;
        public Vector3 Lager = Vector3.zero;
        [Tooltip("Sekunden zwischen zwei Kartenrenderings (Jahreszeiten, Schnee, Eis)")] public float Kartentakt = 6f;

        RenderTexture rt; float kartenTimer; bool rendert;
        readonly List<Image> menschenPunkte = new List<Image>();

        void Start()
        {
            rt = new RenderTexture(512, 512, 16) { name = "Minikarte" };
            Kartenkamera.targetTexture = rt; Kartenkamera.enabled = false; Karte.texture = rt;
            kartenTimer = 0f;
            RenderPipelineManager.beginCameraRendering += VorKamera; RenderPipelineManager.endCameraRendering += NachKamera;
        }

        void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= VorKamera; RenderPipelineManager.endCameraRendering -= NachKamera;
            if (rt != null) rt.Release();
        }

        bool nebelWar;
        void VorKamera(ScriptableRenderContext c, Camera cam) { if (cam == Kartenkamera) { nebelWar = RenderSettings.fog; RenderSettings.fog = false; } }
        void NachKamera(ScriptableRenderContext c, Camera cam) { if (cam == Kartenkamera) RenderSettings.fog = nebelWar; }

        void Update()
        {
            // Karte: Kamera für genau einen Frame einschalten
            if (rendert) { Kartenkamera.enabled = false; rendert = false; }
            kartenTimer -= Time.deltaTime;
            if (kartenTimer <= 0f) { kartenTimer = Kartentakt; Kartenkamera.enabled = true; rendert = true; }

            var personen = Person.Alle;
            if (Nebel.texture == null && Sichtfeld.Aktiv != null && Sichtfeld.Aktiv.Textur != null) Nebel.texture = Sichtfeld.Aktiv.Textur;
            if (Nebel.enabled != (Nebel.texture != null)) Nebel.enabled = Nebel.texture != null;   // ohne Textur zeichnet RawImage weiß
            // Punkte der Menschen
            float halb = Karte.rectTransform.rect.width * 0.5f;
            while (menschenPunkte.Count < personen.Count)
            {
                var go = new GameObject("Punkt", typeof(RectTransform)); go.transform.SetParent(Punkte, false);
                var im = go.AddComponent<Image>(); im.sprite = Punktbild; im.color = Color.white; im.raycastTarget = false;
                im.rectTransform.sizeDelta = new Vector2(4f, 4f); menschenPunkte.Add(im);
            }
            for (int i = 0; i < menschenPunkte.Count; i++)
            {
                bool an = i < personen.Count && personen[i] != null;
                menschenPunkte[i].gameObject.SetActive(an);
                if (an) menschenPunkte[i].rectTransform.anchoredPosition = Auf(personen[i].transform.position, halb);
            }
            if (Lagerpunkt != null) Lagerpunkt.anchoredPosition = Auf(Lager, halb);
            if (Keil != null && Spiel != null)
            {
                Keil.anchoredPosition = Auf(Spiel.Ziel, halb);
                Keil.localRotation = Quaternion.Euler(0f, 0f, -Spiel.Drehung);   // Blickrichtung: +z = Norden = oben
                float groesse = Mathf.Lerp(14f, 40f, Mathf.InverseLerp(Spiel.MinAbstand, Spiel.MaxAbstand, Spiel.Abstand));
                Keil.sizeDelta = new Vector2(groesse, groesse);
            }
        }

        Vector2 Auf(Vector3 welt, float halb) => new Vector2(Mathf.Clamp(welt.x / Radius, -1f, 1f) * halb, Mathf.Clamp(welt.z / Radius, -1f, 1f) * halb);

    }
}
