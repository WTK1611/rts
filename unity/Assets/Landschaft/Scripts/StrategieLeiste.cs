using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Landschaft
{
    /// <summary>
    /// Knopfleiste der Stammesstrategien unten links (<see cref="Strategie"/>): ein Knopf je Strategie mit Bild, Taste und
    /// Fortschrittsbalken der laufenden; links daneben die Meldungszeile und für „Alle sammeln“ das Auswahlfeld der Sachen.
    /// Tasten nach dem Zeichen auf der Tastatur (<c>FindKeyOnCurrentKeyboardLayout</c>), damit „Z“ auch auf QWERTZ das Z ist.
    /// Klicks prüft die Leiste selbst (die Leinwand hat keinen GraphicRaycaster), wie die Porträtkacheln der Auswahl.
    /// </summary>
    public sealed class StrategieLeiste : MonoBehaviour
    {
        public RectTransform[] Knoepfe;
        public Image[] Rahmen;
        public Image[] Balken;
        public RectTransform Auswahlfeld;
        public RectTransform[] Eintraege;
        public Text[] EintragTexte;
        public Text MeldungText;
        public Color RahmenAus = new Color(0.25f, 0.2f, 0.15f, 0.9f), RahmenAn = new Color(0.96f, 0.82f, 0.48f, 1f);
        [Tooltip("Sekunden, die das Auswahlfeld nach dem letzten Druck offen bleibt")] public float FeldOffen = 6f;
        float feld; Canvas leinwand; int ueber = -1;

        public bool FeldSichtbar => feld > 0f;

        [Tooltip("Die ganze Spalte; wird zwischen Kopfleiste (Oben) und Minikarte (Unten) eingepasst und mit der Bildhöhe skaliert")]
        public RectTransform Leiste, Oben, Unten;
        [Tooltip("Abstand zur Kopfleiste und zur Minikarte in Pixeln (bei 900 px Bildhöhe)")] public float Luft = 12f;
        /// <summary>Aktueller Skalierungsfaktor der Spalte (für Tests).</summary>
        public float Skala { get; private set; } = 1f;
        float randX; readonly Vector3[] ecken = new Vector3[4];

        void Start()
        {
            leinwand = GetComponentInParent<Canvas>(); if (Auswahlfeld != null) Auswahlfeld.gameObject.SetActive(false);
            if (Leiste != null) randX = Leiste.anchoredPosition.x;
            if (Oben == null) { var st = FindAnyObjectByType<Spielstatus>(); if (st != null) Oben = st.Leiste; }
            if (Unten == null) { var mk = FindAnyObjectByType<Minikarte>(); if (mk != null && mk.Maske != null) Unten = mk.Maske.parent as RectTransform; }
        }

        /// <summary>Spalte mit der Bildhöhe skalieren, höchstens so groß, dass sie zwischen Kopfleiste und Minikarte passt, und dort mittig setzen.</summary>
        void Einpassen()
        {
            if (Leiste == null || leinwand == null) return;
            var wurzel = leinwand.rootCanvas; float sf = Mathf.Max(0.01f, wurzel.scaleFactor), hoehe = wurzel.pixelRect.height;
            float h = Hoehenskala.Fuer(hoehe);
            float oben = hoehe - 60f * h, unten = 280f * h;                     // Annahme, falls Kopfleiste oder Minikarte fehlen
            if (Oben != null && Oben.gameObject.activeInHierarchy) { Oben.GetWorldCorners(ecken); oben = Mathf.Min(ecken[0].y, ecken[3].y); }
            if (Unten != null && Unten.gameObject.activeInHierarchy) { Unten.GetWorldCorners(ecken); unten = Mathf.Max(ecken[1].y, ecken[2].y); }
            float frei = oben - unten - 2f * Luft * h, natur = Leiste.sizeDelta.y * sf;
            Skala = Mathf.Max(0.25f, Mathf.Min(h, frei / Mathf.Max(1f, natur)));
            float lokal = Skala / sf;
            Leiste.localScale = new Vector3(lokal, lokal, 1f);
            Leiste.anchoredPosition = new Vector2(randX * h / sf, ((oben + unten) * 0.5f - hoehe * 0.5f) / sf);
            FeldAnpassen();
        }

        /// <summary>Auswahlfeld aus der Schrift bemessen: Zeilenhöhe 2 × Schrift, Symbol 1,6 × Schrift, Breite nach dem längsten Eintrag.
        /// Die Schriftgröße setzt <see cref="Schriftmass"/> (ein Bild vorher), daher passt das Feld auf jedem Bildschirm.</summary>
        void FeldAnpassen()
        {
            if (Auswahlfeld == null || Eintraege == null || EintragTexte == null || EintragTexte.Length == 0 || EintragTexte[0] == null) return;
            float f = EintragTexte[0].fontSize, zeile = 2f * f, symbol = 1.6f * f, rand = 0.5f * f, breit = 0f;
            for (int i = 0; i < EintragTexte.Length; i++) if (EintragTexte[i] != null) breit = Mathf.Max(breit, EintragTexte[i].preferredWidth);
            var groesse = new Vector2(Mathf.Ceil(symbol + rand + breit + 3f * rand), Mathf.Ceil(Eintraege.Length * zeile + 2f * rand));
            if ((Auswahlfeld.sizeDelta - groesse).sqrMagnitude < 0.25f) return;
            Auswahlfeld.sizeDelta = groesse;
            for (int i = 0; i < Eintraege.Length; i++)
            {
                var e = Eintraege[i]; if (e == null) continue;
                e.offsetMin = new Vector2(rand, -(rand + (i + 1) * zeile)); e.offsetMax = new Vector2(-rand, -(rand + i * zeile));
                var sym = e.Find("Symbol") as RectTransform; if (sym != null) sym.sizeDelta = new Vector2(symbol, symbol);
                if (EintragTexte[i] != null) EintragTexte[i].rectTransform.offsetMin = new Vector2(symbol + rand, 0f);
            }
        }

        void LateUpdate() => Einpassen();

        /// <summary>Knopf i gedrückt (Taste oder Klick). „Alle sammeln“: der erste Druck heißt „Alles sammeln“ und öffnet das Feld,
        /// jeder weitere bei offenem Feld wählt die nächste Sache.</summary>
        public void Druecke(int i)
        {
            if (i < 0 || i >= Strategie.Knoepfe.Length) return;
            var a = Strategie.Knoepfe[i].Art;
            if (a == Strategie.Art.Sammeln)
            {
                if (Strategie.Laufend == Strategie.Art.Sammeln && FeldSichtbar) Strategie.NaechsteRessource(); else Strategie.Setze(Strategie.Art.Sammeln, Strategie.Alles);
                feld = FeldOffen;
            }
            else { Strategie.Setze(a); feld = 0f; }
        }

        /// <summary>Taste (Zeichen, z. B. "H"): drückt den passenden Knopf; false, wenn keiner passt. Auch für Tests ohne Fokus.</summary>
        public bool Taste(string zeichen)
        {
            for (int i = 0; i < Strategie.Knoepfe.Length; i++) if (string.Equals(Strategie.Knoepfe[i].Taste, zeichen, System.StringComparison.OrdinalIgnoreCase)) { Druecke(i); return true; }
            if (zeichen == "Escape" && FeldSichtbar) { feld = 0f; return true; }
            return false;
        }

        /// <summary>Eintrag i des Auswahlfelds gewählt.</summary>
        public void WaehleEintrag(int i)
        {
            if (i < 0 || i >= Strategie.Ressourcen.Length) return;
            Strategie.Setze(Strategie.Art.Sammeln, Strategie.Ressourcen[i]); feld = 0f;
        }

        Camera Kamera => leinwand != null && leinwand.renderMode != RenderMode.ScreenSpaceOverlay ? leinwand.worldCamera : null;
        int Treffer(RectTransform[] rects, Vector2 schirm)
        {
            if (rects == null) return -1;
            for (int i = 0; i < rects.Length; i++) if (rects[i] != null && rects[i].gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(rects[i], schirm, Kamera)) return i;
            return -1;
        }
        public int KnopfBei(Vector2 schirm) => Treffer(Knoepfe, schirm);
        public int EintragBei(Vector2 schirm) => FeldSichtbar ? Treffer(Eintraege, schirm) : -1;

        /// <summary>Linksklick an dieser Stelle: true, wenn er die Leiste oder das Feld getroffen hat.</summary>
        public bool Klick(Vector2 schirm)
        {
            int e = EintragBei(schirm); if (e >= 0) { WaehleEintrag(e); return true; }
            int k = KnopfBei(schirm); if (k >= 0) { Druecke(k); return true; }
            return false;
        }

        void Update()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                for (int i = 0; i < Strategie.Knoepfe.Length; i++)
                {
                    var key = kb.FindKeyOnCurrentKeyboardLayout(Strategie.Knoepfe[i].Taste);
                    if (key != null && key.wasPressedThisFrame) Druecke(i);
                }
                if (kb.escapeKey.wasPressedThisFrame) feld = 0f;
            }
            var maus = Mouse.current;
            if (maus != null)
            {
                var pos = maus.position.ReadValue();
                ueber = KnopfBei(pos);
                if (maus.leftButton.wasPressedThisFrame) Klick(pos);
            }
#endif
            if (feld > 0f) feld -= Time.unscaledDeltaTime;
            Zeige();
        }

        void Zeige()
        {
            for (int i = 0; i < Strategie.Knoepfe.Length; i++)
            {
                bool an = Strategie.Knoepfe[i].Art == Strategie.Laufend;
                if (Rahmen != null && i < Rahmen.Length && Rahmen[i] != null) Rahmen[i].color = an ? RahmenAn : RahmenAus;
                if (Balken != null && i < Balken.Length && Balken[i] != null)
                {
                    bool zeigen = an && Strategie.Laufend != Strategie.Art.Selbst;
                    if (Balken[i].transform.parent.gameObject.activeSelf != zeigen) Balken[i].transform.parent.gameObject.SetActive(zeigen);
                    var rt = Balken[i].rectTransform; rt.anchorMax = new Vector2(Mathf.Clamp01(Strategie.Fortschritt), 1f);
                }
            }
            if (MeldungText != null)
            {
                if (ueber >= 0) { var k = Strategie.Knoepfe[ueber]; MeldungText.text = k.Titel + " (" + k.Taste + "): " + k.Hinweis; }
                else MeldungText.text = Strategie.Meldung;
                if (FeldSichtbar) MeldungText.text = "";   // das offene Auswahlfeld steht an derselben Stelle: keine Schrift dahinter
                // neben den Knopf unter der Maus, sonst neben die laufende Strategie
                int bei = ueber >= 0 ? ueber : System.Array.FindIndex(Strategie.Knoepfe, x => x.Art == Strategie.Laufend);
                if (bei >= 0 && bei < Knoepfe.Length && Knoepfe[bei] != null)
                {
                    var mrt = MeldungText.rectTransform;
                    mrt.anchoredPosition = new Vector2(mrt.anchoredPosition.x, Knoepfe[bei].anchoredPosition.y - Knoepfe[bei].sizeDelta.y * 0.5f);
                }
            }
            if (Auswahlfeld != null)
            {
                if (Auswahlfeld.gameObject.activeSelf != FeldSichtbar) Auswahlfeld.gameObject.SetActive(FeldSichtbar);
                if (FeldSichtbar && EintragTexte != null)
                    for (int i = 0; i < EintragTexte.Length && i < Strategie.Ressourcen.Length; i++)
                    {
                        bool gewaehlt = Strategie.Ressourcen[i] == Strategie.Ressource;
                        EintragTexte[i].text = (gewaehlt ? "• " : "   ") + Strategie.Ressourcen[i];
                        EintragTexte[i].color = gewaehlt ? RahmenAn : new Color(0.9f, 0.86f, 0.78f);
                    }
            }
        }
    }
}
