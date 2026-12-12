using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Landschaft
{
    /// <summary>
    /// Freie Kamera für die Testszene: W A S D vor, zurück, seitwärts; Q und E (oder Strg und Leertaste)
    /// runter und rauf; Umschalt schneller; Mausrad ändert das Grundtempo. Umsehen mit gehaltener rechter
    /// Maustaste (Cursor wird dabei eingefangen). Bleibt immer <see cref="MinHoehe"/> über dem Gelände.
    /// Nutzt das neue Input System.
    /// </summary>
    public sealed class Flugkamera : MonoBehaviour
    {
        [Tooltip("Einheiten je Sekunde")] public float Tempo = 6f;
        public float Schnell = 3f;
        [Tooltip("Grad je Maus-Pixel")] public float Empfindlichkeit = 0.12f;
        public bool UmsehenNurMitRechterMaustaste = true;
        public float MinHoehe = 0.5f;

        float yaw, pitch;

        void Start()
        {
            var e = transform.eulerAngles;
            yaw = e.y; pitch = e.x > 180f ? e.x - 360f : e.x;
        }

        void OnDisable() { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }

        void Update()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current; var ms = Mouse.current;
            if (kb == null) return;
            var v = Vector3.zero;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v.z += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v.z -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) v.x += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) v.x -= 1f;
            if (kb.eKey.isPressed || kb.spaceKey.isPressed) v.y += 1f;
            if (kb.qKey.isPressed || kb.leftCtrlKey.isPressed) v.y -= 1f;

            bool umsehen = ms != null && (!UmsehenNurMitRechterMaustaste || ms.rightButton.isPressed);
            if (ms != null)
            {
                float rad = ms.scroll.ReadValue().y;
                if (Mathf.Abs(rad) > 0.01f) Tempo = Mathf.Clamp(Tempo * (rad > 0f ? 1.15f : 1f / 1.15f), 0.5f, 60f);
                if (umsehen)
                {
                    var d = ms.delta.ReadValue();
                    yaw += d.x * Empfindlichkeit; pitch = Mathf.Clamp(pitch - d.y * Empfindlichkeit, -89f, 89f);
                }
            }
            Cursor.lockState = umsehen ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !umsehen;
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);

            if (v.sqrMagnitude > 0f)
            {
                float t = Tempo * (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed ? Schnell : 1f);
                var bewegung = (transform.forward * v.z + transform.right * v.x + Vector3.up * v.y).normalized * t * Time.unscaledDeltaTime;
                var p = transform.position + bewegung;
                if (Gelaende.Aktiv != null) p.y = Mathf.Max(p.y, Mathf.Max(Gelaende.HoeheBei(p), Gelaende.Aktiv.Wasser) + MinHoehe);
                transform.position = p;
            }
#endif
        }
    }
}
