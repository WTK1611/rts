using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Landschaft
{
    /// <summary>
    /// Kamera um den Erdball (Wiki: Erdball): linke Maustaste ziehen dreht, Mausrad zoomt (bis knapp über die Berge),
    /// Pfeiltasten drehen auch. Über Frankreich (Flicken der Wanderkarte) geht es näher heran; so nah bleibt die Kamera über Frankreich. Tasten: 1–4 Jahreszeit der Nordhalbkugel (Frühling … Winter), Leertaste Zeit anhalten,
    /// + und − Zeitraffer, N Namen ein/aus, M Fundorte der Menschen ansteuern, S mit der Sonne mitdrehen. Oben links
    /// eine Anzeige mit Zeit, Jahreszeiten und Wetter. Am nächsten Abstand über Frankreich führt weiteres Hineinscrollen auf die
    /// Wanderkarte (<see cref="Zoomkette"/>).
    /// </summary>
    public sealed class ErdballKamera : MonoBehaviour
    {
        public Erdball Erde;
        public ErdballHimmel Himmel;
        public ErdballWetter Wetter;
        public Jahresverlauf Jahr;
        public float Abstand = 190f, MinAbstand = 70f, MaxAbstand = 520f;
        public float Breite = 30f, Laenge = 10f;      // Blick auf diese Stelle (auf der Erde, dreht mit)
        public float Empfindlichkeit = 0.25f;
        public bool MitSonne;
        public bool Anzeige = true;
        [Range(0f, 16f)] public float Zeitraffer = 1f;
        int fundort = -1;
        float zielAbstand, flickenBreite, flickenLaenge;

        void Start() { zielAbstand = Abstand; flickenBreite = Breite; flickenLaenge = Laenge; Time.timeScale = Zeitraffer; }

        /// <summary>Kamera setzen (Zoomkette): Blick auf Breite/Länge, Abstand jetzt und Abstand, zu dem sie weitergleitet.</summary>
        public void Setze(float breite, float laenge, float abstand, float ziel)
        {
            Breite = breite; Laenge = laenge; flickenBreite = breite; flickenLaenge = laenge; Abstand = abstand; zielAbstand = Mathf.Clamp(ziel, NaechsterAbstand, MaxAbstand); Stelle();
        }

        /// <summary>Ganz nah über Frankreich angekommen: weiteres Hineinscrollen führt auf die Wanderkarte.</summary>
        public bool AmFlickenRand => Erde != null && Erde.HatFlicken && Erde.ImFlicken(Breite, Laenge) && zielAbstand <= NaechsterAbstand * 1.001f && Abstand < NaechsterAbstand * 1.01f;

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            if (Zoomkette.Laeuft) { Stelle(); return; }
            bool amRand = AmFlickenRand;
            if (amRand) Zoomkette.Hinweis(Zoomkette.Stufe.Erdball, 1);
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current; var ms = Mouse.current;
            if (ms != null)
            {
                if (ms.leftButton.isPressed)
                {
                    var d = ms.delta.ReadValue(); float f = Empfindlichkeit * Mathf.Clamp(Abstand / 200f, 0.15f, 1.5f);
                    Laenge -= d.x * f; Breite = Mathf.Clamp(Breite - d.y * f, -85f, 85f);
                }
                float rad = ms.scroll.ReadValue().y;
                if (rad > 0.01f && amRand) { Zoomkette.VomErdball(this); return; }
                if (Mathf.Abs(rad) > 0.01f) zielAbstand = Mathf.Clamp(zielAbstand * Mathf.Pow(0.9f, Mathf.Sign(rad)), NaechsterAbstand, MaxAbstand);
            }
            if (kb != null)
            {
                float t = 60f * dt * Mathf.Clamp(Abstand / 200f, 0.15f, 1.5f);
                if (kb.leftArrowKey.isPressed) Laenge -= t; if (kb.rightArrowKey.isPressed) Laenge += t;
                if (kb.upArrowKey.isPressed) Breite = Mathf.Min(85f, Breite + t); if (kb.downArrowKey.isPressed) Breite = Mathf.Max(-85f, Breite - t);
                if (kb.pageUpKey.isPressed) zielAbstand = Mathf.Max(NaechsterAbstand, zielAbstand * (1f - dt)); if (kb.pageDownKey.isPressed) zielAbstand = Mathf.Min(MaxAbstand, zielAbstand * (1f + dt));
                if (Jahr != null)
                {
                    if (kb.digit1Key.wasPressedThisFrame) Jahr.Setze(0); if (kb.digit2Key.wasPressedThisFrame) Jahr.Setze(1);
                    if (kb.digit3Key.wasPressedThisFrame) Jahr.Setze(2); if (kb.digit4Key.wasPressedThisFrame) Jahr.Setze(3);
                }
                if (kb.spaceKey.wasPressedThisFrame) Zeitraffer = Zeitraffer > 0f ? 0f : 1f;
                if (kb.equalsKey.wasPressedThisFrame || kb.numpadPlusKey.wasPressedThisFrame) Zeitraffer = Mathf.Min(16f, Mathf.Max(0.25f, Zeitraffer * 2f));
                if (kb.minusKey.wasPressedThisFrame || kb.numpadMinusKey.wasPressedThisFrame) Zeitraffer = Mathf.Max(0.25f, Zeitraffer / 2f);
                if (kb.nKey.wasPressedThisFrame && Erde != null) Erde.Beschriftung = !Erde.Beschriftung;
                if (kb.sKey.wasPressedThisFrame) MitSonne = !MitSonne;
                if (kb.hKey.wasPressedThisFrame) Anzeige = !Anzeige;
                if (kb.mKey.wasPressedThisFrame) NaechsterFundort();
                if (kb.jKey.wasPressedThisFrame && Erde != null) { Erde.Jungsteinzeit = !Erde.Jungsteinzeit; fundort = -1; }
                if (kb.kKey.wasPressedThisFrame && Erde != null) Erde.ZeigeKueste(!Erde.HeutigeKueste);
                if (kb.vKey.wasPressedThisFrame && Erde != null) Erde.Pflanzen = !Erde.Pflanzen;
            }
#endif
            BleibUeberFlicken();
            zielAbstand = Mathf.Max(zielAbstand, NaechsterAbstand);
            if (Application.isPlaying) Time.timeScale = Zeitraffer;
            Abstand = Mathf.Lerp(Abstand, zielAbstand, 1f - Mathf.Exp(-8f * dt));
            Stelle();
        }

        /// <summary>Über dem Flicken (Wanderkarte, 2,5 km) darf die Kamera bis 2 Einheiten (200 km) an den Boden heran, sonst bis <see cref="MinAbstand"/>.</summary>
        public float NaechsterAbstand => NaechsterAbstandBei(Breite, Laenge);
        public float NaechsterAbstandBei(float breite, float laenge) => Erde != null && Erde.ImFlicken(breite, laenge) ? Mathf.Min(MinAbstand, Erde.Radius * 1.035f) : MinAbstand;

        /// <summary>Nah über dem Flicken (näher als <see cref="MinAbstand"/>) bleibt die Kamera über Frankreich: Drehen über den Rand
        /// des Flickens hinaus wird zurückgenommen. Erst wer herauszoomt, kann wieder über die ganze Erde drehen.</summary>
        public void BleibUeberFlicken()
        {
            if (Erde == null || !Erde.HatFlicken) return;
            bool nah = (zielAbstand > 0f ? Mathf.Min(zielAbstand, Abstand) : Abstand) < MinAbstand - 0.01f;
            if (Erde.ImFlicken(Breite, Laenge)) { flickenBreite = Breite; flickenLaenge = Laenge; }
            else if (nah && Erde.ImFlicken(flickenBreite, flickenLaenge)) { Breite = flickenBreite; Laenge = flickenLaenge; }
        }

        public void NaechsterFundort()
        {
            if (Erde == null) return;
            var liste = Fundorte();
            if (liste.Count == 0) return;
            fundort = (fundort + 1) % liste.Count;
            Breite = liste[fundort].breite; Laenge = liste[fundort].laenge; zielAbstand = Mathf.Min(zielAbstand, 110f);
        }

        /// <summary>Ziele für Taste M: die Fundorte um 21 000 Jahre, mit Ebene J die Orte der jüngeren Steinzeit.</summary>
        System.Collections.Generic.List<Erdball.Ort> Fundorte() => Erde.Orte.FindAll(o => !o.Fein && o.art == (Erde.Jungsteinzeit ? "Jungsteinzeit" : "Menschen"));

        public string Fundort
        {
            get
            {
                if (Erde == null || fundort < 0) return null;
                var l = Fundorte(); if (fundort >= l.Count) return null;
                var o = l[fundort];
                return $"{o.name}, vor {o.alter:N0} Jahren: {o.fund}";
            }
        }

        public void Stelle()
        {
            var mitte = Erde != null ? Erde.transform.position : Vector3.zero;
            Vector3 d;
            d = Erdball.Richtung(Breite, Laenge);
            // mit der Sonne: die Kamera bleibt zur Sonne gleich stehen (Länge 0 = Mittag), sonst dreht sie mit der Erde
            if (MitSonne && Himmel != null) d = Quaternion.Euler(0f, -Himmel.SonnenAzimut, 0f) * d;
            else if (Erde != null) d = Erde.transform.rotation * d;
            transform.position = mitte + d.normalized * Abstand;
            transform.rotation = Quaternion.LookRotation(mitte - transform.position, Vector3.up);
        }

        static readonly string[] Jz = { "Frühling", "Sommer", "Herbst", "Winter" };
        GUIStyle stil;

        void OnGUI()
        {
            if (!Anzeige) return;
            if (stil == null) { stil = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 13, richText = true, wordWrap = true }; stil.normal.textColor = new Color(0.95f, 0.93f, 0.86f); }
            string zeit = Himmel != null ? string.Format("Tag {0:0} · {1:00}:{2:00} Uhr in Greenwich · Sonne über {3:0.0}° {4}", Himmel.Tag + 1, Mathf.Floor(Himmel.Tageszeit * 24f),
                Mathf.Floor(Himmel.Tageszeit * 1440f) % 60, Mathf.Abs(Himmel.Deklination), Himmel.Deklination >= 0 ? "N" : "S") : "";
            string jahr = Erde != null ? $"Nordhalbkugel: <b>{Jz[Erde.JahreszeitNord]}</b> · Südhalbkugel: <b>{Jz[Erde.JahreszeitSued]}</b>" : "";
            string wetter = Wetter != null ? $"Wolken {Wetter.Wolken.Count}: Regen {Wetter.Zaehle(Landschaft.Wetter.Art.Regen)}, Gewitter {Wetter.Zaehle(Landschaft.Wetter.Art.Gewitter)}, Sturm {Wetter.Zaehle(Landschaft.Wetter.Art.Sturm)}" : "";
            string blick = "";
            if (Erde != null && Erde.Geladen)
            {
                float l = Mathf.Repeat(Laenge + 180f, 360f) - 180f;
                int z = Erde.ZoneBei(Breite, l);
                blick = $"Blick auf {Mathf.Abs(Breite):0}° {(Breite >= 0 ? "N" : "S")}, {Mathf.Abs(l):0}° {(l >= 0 ? "O" : "W")}: {Erdball.ZonenNamen[z]}, {Erde.HoeheBei(Breite, l):0} m";
            }
            string fund = Fundort != null ? $"\n<b>{Fundort}</b>" : "";
            if (Erde != null && Erde.Jungsteinzeit) fund += "\n<size=11>Ebene Jungsteinzeit: diese Orte entstanden erst nach der Eiszeit</size>";
            GUI.Box(new Rect(10, 10, 520, 168), $"<b>Die Erde vor 21 000 Jahren</b> (Meer 120 m tiefer)\n{zeit}\n{jahr}\n{wetter}\n{blick}{fund}\n" +
                $"<size=11>Ziehen drehen · Rad zoomen · 1–4 Jahreszeit · Leertaste Pause · +/− Zeitraffer ×{Zeitraffer:0.##} · N Namen · M Fundorte · J Jungsteinzeit · S Sonne · H Anzeige</size>", stil);
        }
    }
}
