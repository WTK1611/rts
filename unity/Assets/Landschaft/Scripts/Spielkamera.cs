using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Landschaft
{
    /// <summary>
    /// Spielkamera wie in einem Strategiespiel: blickt von oben schräg auf einen Zielpunkt am Boden.
    /// W A S D (oder Pfeile) schieben den Zielpunkt über die Karte, in Blickrichtung der Kamera; Umschalt schneller.
    /// Steht die Maus am Bildschirmrand (<see cref="Randbreite"/> Pixel) oder darüber hinaus, schiebt sie die Karte genauso (Randscrollen).
    /// Q und E drehen in 90°-Schritten um den Zielpunkt (weich animiert). Das Mausrad ändert die Entfernung
    /// zum Boden (<see cref="MinAbstand"/> … <see cref="MaxAbstand"/>); die Neigung bleibt dabei gleich.
    /// Mit gedrückter rechter Maustaste ändert die Maus (hoch/runter) die Neigung von Hand, (links/rechts) die Drehung.
    /// Der Zielpunkt bleibt in <see cref="Grenze"/> um <see cref="Mitte"/> und folgt der Geländehöhe.
    /// Nutzt das neue Input System.
    /// </summary>
    public sealed class Spielkamera : MonoBehaviour
    {
        [Tooltip("Punkt am Boden, auf den die Kamera blickt")] public Vector3 Ziel;
        [Tooltip("Mitte und halbe Kantenlänge des erlaubten Bereichs für den Zielpunkt")] public Vector3 Mitte;
        public float Grenze = 40f;
        [Tooltip("Einheiten je Sekunde beim größten Abstand; nah entsprechend langsamer")] public float Tempo = 18f;
        public float Schnell = 2.5f;
        public float Abstand = 28f, MinAbstand = 6f, MaxAbstand = 90f;
        [Tooltip("Blickwinkel nach unten; ändert sich beim Zoomen nicht, nur mit der rechten Maustaste")] public float Neigung = 50f;
        [Tooltip("Blickrichtung um die Hochachse; Q/E drehen um 90°")] public float Drehung = 0f;
        public float Drehtempo = 4f, Zoomtempo = 6f;
        [Tooltip("Grad je Maus-Pixel bei gedrückter rechter Maustaste")] public float Empfindlichkeit = 0.15f;
        public float MinNeigung = 15f, MaxNeigung = 85f;
        [Tooltip("Mindesthöhe der Kamera über Gelände und Wasser (Szenenbauer: höchster Baum + 20 %)")] public float MinHoehe = 7f;
        [Tooltip("Maus am Bildschirmrand schiebt die Karte wie W A S D")] public bool Randscrollen = true;
        [Tooltip("Breite des Randstreifens in Bildschirmpixeln")] public float Randbreite = 8f;

        /// <summary>Boden für Szenen ohne <see cref="Gelaende"/> (Wanderkarte): liefert Gelände- oder Wasserhöhe unter einem Punkt.</summary>
        public static System.Func<Vector3, float> Bodenhoehe;

        float sollDrehung, sollAbstand;
        float neigungVersatz;   // Abweichung von der Neigung, die der Abstand vorgibt (rechte Maustaste)

        void Start() { sollDrehung = Drehung; sollAbstand = Abstand; Lege(); }

        void Update()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current; var ms = Mouse.current;
            if (kb == null) return;
            if (kb.qKey.wasPressedThisFrame) sollDrehung -= 90f;
            if (kb.eKey.wasPressedThisFrame) sollDrehung += 90f;
            if (ms != null)
            {
                float rad = ms.scroll.ReadValue().y;
                if (Mathf.Abs(rad) > 0.01f) sollAbstand = Mathf.Clamp(sollAbstand * (rad > 0f ? 1f / 1.2f : 1.2f), MinAbstand, MaxAbstand);
                if (ms.rightButton.isPressed)
                {   // rechte Maustaste: Neigung (hoch/runter) und Drehung (links/rechts) von Hand
                    var d = ms.delta.ReadValue();
                    neigungVersatz = Mathf.Clamp(neigungVersatz - d.y * Empfindlichkeit, MinNeigung - Neigung, MaxNeigung - Neigung);
                    sollDrehung += d.x * Empfindlichkeit; Drehung = sollDrehung;
                }
                else if (ms.rightButton.wasReleasedThisFrame) sollDrehung = Mathf.Round(sollDrehung / 90f) * 90f;   // auf 90° einrasten
            }
            var v = Vector2.zero;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v.y += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v.y -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) v.x += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) v.x -= 1f;
            if (ms != null) v += Rand(ms.position.ReadValue(), ms.leftButton.isPressed || ms.rightButton.isPressed);
            v = new Vector2(Mathf.Clamp(v.x, -1f, 1f), Mathf.Clamp(v.y, -1f, 1f));   // Taste und Rand zugleich: nicht doppelt so schnell
            if (v.sqrMagnitude > 0f)
            {
                var vorn = Quaternion.Euler(0f, Drehung, 0f) * Vector3.forward; var rechts = Vector3.Cross(Vector3.up, vorn);
                float t = Tempo * Mathf.Lerp(0.25f, 1f, Mathf.InverseLerp(MinAbstand, MaxAbstand, Abstand)) * (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed ? Schnell : 1f);
                Ziel += (vorn * v.y + rechts * v.x).normalized * t * Time.unscaledDeltaTime;
                Ziel.x = Mathf.Clamp(Ziel.x, Mitte.x - Grenze, Mitte.x + Grenze);
                Ziel.z = Mathf.Clamp(Ziel.z, Mitte.z - Grenze, Mitte.z + Grenze);
            }
#endif
            Drehung = Mathf.Lerp(Drehung, sollDrehung, 1f - Mathf.Exp(-Drehtempo * Time.unscaledDeltaTime));
            Abstand = Mathf.Lerp(Abstand, sollAbstand, 1f - Mathf.Exp(-Zoomtempo * Time.unscaledDeltaTime));
            Lege();
        }

        /// <summary>Randscrollen: Richtung (je −1/0/1), wenn die Maus im Randstreifen des Fensters oder darüber hinaus steht.
        /// Nur mit Fensterfokus und nicht beim Ziehen (Auswahlrahmen, Drehen mit rechter Maustaste).</summary>
        public Vector2 Rand(Vector2 maus, bool gedrueckt)
        {
            var v = Vector2.zero;
            if (!Randscrollen || gedrueckt || !Application.isFocused) return v;
            return Randrichtung(maus, Screen.width, Screen.height, Randbreite);
        }

        /// <summary>Richtung für eine Mausposition in einem Fenster w × h mit Randstreifen b; auch jenseits des Rands
        /// (Maus über den Fensterrand hinaus geschoben) wird in diese Richtung geschoben.</summary>
        public static Vector2 Randrichtung(Vector2 maus, float w, float h, float b)
        {
            var v = Vector2.zero; b = Mathf.Max(1f, b);
            if (maus.x <= b) v.x -= 1f; else if (maus.x >= w - b) v.x += 1f;
            if (maus.y <= b) v.y -= 1f; else if (maus.y >= h - b) v.y += 1f;
            return v;
        }

        void Lege()
        {
            if (Gelaende.Aktiv != null) Ziel.y = Mathf.Max(Gelaende.HoeheBei(Ziel), Gelaende.Aktiv.Wasser);
            else if (Bodenhoehe != null) Ziel.y = Bodenhoehe(Ziel);
            float neigung = Mathf.Clamp(Neigung + neigungVersatz, MinNeigung, MaxNeigung);
            var rot = Quaternion.Euler(neigung, Drehung, 0f);
            var p = Ziel - rot * Vector3.forward * Abstand;
            // nie tiefer als der höchste Baum: hochschieben und weiter auf den Zielpunkt blicken
            float boden = Gelaende.Aktiv != null ? Mathf.Max(Gelaende.HoeheBei(p), Gelaende.Aktiv.Wasser) : Bodenhoehe != null ? Bodenhoehe(p) : 0f;
            if (p.y < boden + MinHoehe) { p.y = boden + MinHoehe; transform.position = p; transform.LookAt(Ziel, Vector3.up); }
            else { transform.rotation = rot; transform.position = p; }
        }
    }
}
