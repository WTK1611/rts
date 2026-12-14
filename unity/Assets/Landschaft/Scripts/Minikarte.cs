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
        [Tooltip("Runde Maske mit Karte, Nebel und Punkten: dreht sich mit der Spielkamera (Q/E), Blickrichtung oben")] public RectTransform Maske;
        [Tooltip("Plaketten N, O, S, W am Ring: wandern mit der Drehung, Schrift bleibt aufrecht")] public RectTransform[] Plaketten;
        Vector2[] plakettenBasis;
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

            if (Spiel == null && Camera.main != null) Spiel = Camera.main.GetComponent<Spielkamera>();   // die Spielkamera entsteht im Szenenbau erst nach der Minikarte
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
                Keil.localRotation = Quaternion.Euler(0f, 0f, -Spiel.Drehung);   // Blickrichtung in Weltkoordinaten (+z = Norden)
                float groesse = Mathf.Lerp(14f, 40f, Mathf.InverseLerp(Spiel.MinAbstand, Spiel.MaxAbstand, Spiel.Abstand));
                Keil.sizeDelta = new Vector2(groesse, groesse);
            }
            // Karte dreht sich mit der Kamera: die Blickrichtung zeigt auf der Karte nach oben, die Himmelsrichtungen wandern mit
            float dreh = Spiel != null ? Spiel.Drehung : 0f;
            if (Maske != null) Maske.localRotation = Quaternion.Euler(0f, 0f, dreh);
            if (Plaketten != null)
            {
                if (plakettenBasis == null || plakettenBasis.Length != Plaketten.Length) { plakettenBasis = new Vector2[Plaketten.Length]; for (int i = 0; i < Plaketten.Length; i++) plakettenBasis[i] = Plaketten[i] != null ? Plaketten[i].anchoredPosition : Vector2.zero; }
                var q = Quaternion.Euler(0f, 0f, dreh);
                for (int i = 0; i < Plaketten.Length; i++) if (Plaketten[i] != null) Plaketten[i].anchoredPosition = (Vector2)(q * plakettenBasis[i]);
            }
        }

        Vector2 Auf(Vector3 welt, float halb) => new Vector2(Mathf.Clamp(welt.x / Radius, -1f, 1f) * halb, Mathf.Clamp(welt.z / Radius, -1f, 1f) * halb);

    }
}
