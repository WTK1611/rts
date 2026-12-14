using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Skaliert ein HUD-Element mit der Bildschirmhöhe: bei <see cref="ReferenzHoehe"/> Pixeln Höhe hat es seine gebaute
    /// Größe, darüber und darunter wächst bzw. schrumpft es mit (begrenzt auf <see cref="Min"/>–<see cref="Max"/>). Die
    /// Leinwand selbst darf anders skalieren (die Statusleiste folgt der Breite): das wird herausgerechnet. Der Abstand zum
    /// Bildrand (anchoredPosition) wächst mit. Genutzt für die Minikarte; die Strategieleiste rechnet mit <see cref="Fuer"/>.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class Hoehenskala : MonoBehaviour
    {
        [Tooltip("Bildschirmhöhe in Pixeln, bei der das Element seine gebaute Größe hat")] public float ReferenzHoehe = 900f;
        public float Min = 0.45f, Max = 1.6f;
        /// <summary>Wirksamer Faktor auf dem Bildschirm (1 = gebaute Größe bei ReferenzHoehe).</summary>
        public float Faktor { get; private set; } = 1f;

        RectTransform rt; Canvas leinwand; Vector2 basis; bool gemerkt;

        /// <summary>Faktor für eine Bildschirmhöhe in Pixeln.</summary>
        public static float Fuer(float pixelHoehe, float referenz = 900f, float min = 0.45f, float max = 1.6f) => Mathf.Clamp(pixelHoehe / Mathf.Max(1f, referenz), min, max);

        void LateUpdate()
        {
            if (rt == null) rt = (RectTransform)transform;
            if (!gemerkt) { basis = rt.anchoredPosition; gemerkt = true; }
            if (leinwand == null) { var c = GetComponentInParent<Canvas>(); leinwand = c != null ? c.rootCanvas : null; }
            float sf = leinwand != null ? Mathf.Max(0.01f, leinwand.scaleFactor) : 1f;
            float hoehe = leinwand != null ? leinwand.pixelRect.height : Screen.height;
            Faktor = Fuer(hoehe, ReferenzHoehe, Min, Max);
            float lokal = Faktor / sf;                       // in Einheiten der Leinwand
            if (Mathf.Abs(rt.localScale.x - lokal) > 0.0005f) rt.localScale = new Vector3(lokal, lokal, 1f);
            rt.anchoredPosition = basis * lokal;
        }
    }
}
