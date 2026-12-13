using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Landschaft.Tests
{
    /// <summary>
    /// Simulierte Maus und Tastatur für die Tests: eigene Geräte im Input System, deren Zustände in die Ereigniswarteschlange
    /// gestellt werden. Die Spielskripte lesen Mouse.current und Keyboard.current und merken keinen Unterschied zum echten Gerät.
    /// </summary>
    public sealed class Eingabe : IDisposable
    {
        public readonly Mouse Maus; public readonly Keyboard Tastatur;
        readonly InputSettings.EditorInputBehaviorInPlayMode altVerhalten; readonly InputSettings.BackgroundBehavior altHintergrund;
        readonly InputSettings.UpdateMode altModus;
        Vector2 pos;
        readonly System.Collections.Generic.List<InputDevice> abgeschaltet = new System.Collections.Generic.List<InputDevice>();
        /// <summary>Während eine Eingabe aktiv ist, verarbeitet der Test das Input System selbst (ein Update je Bild), unabhängig vom Fensterfokus.</summary>
        public static bool Aktiv => aktuell != null;
        static Eingabe aktuell;
        /// <summary>Echte Geräteeingabe nur mit Fensterfokus: ohne Fokus leitet der Editor Tastendrücke nicht zuverlässig als
        /// „gedrückt in diesem Bild“ ins Spiel. Dann rufen Klick, Rahmen und Gruppentasten dieselben Spielmethoden direkt auf.</summary>
        public static bool Echt => UnityEditorInternal.InternalEditorUtility.isApplicationActive;   // Application.isFocused meldet im Play-Modus auch ohne Vordergrund true


        public Eingabe()
        {
            altVerhalten = InputSystem.settings.editorInputBehaviorInPlayMode; altHintergrund = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;   // auch ohne Fokus
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            altModus = InputSystem.settings.updateMode;
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;   // der Bildschritt ruft InputSystem.Update() vor jedem Bild (TestHilfen.EinBild)
            aktuell = this;
            Maus = InputSystem.AddDevice<Mouse>("Testmaus"); Tastatur = InputSystem.AddDevice<Keyboard>("Testtastatur");
            foreach (var d in InputSystem.devices)   // echte Maus und Tastatur ruhen lassen: eine Bewegung über dem Editor machte sie sonst wieder zu Mouse.current
                if (d != Maus && d != Tastatur && (d is Pointer || d is Keyboard) && d.enabled) { InputSystem.DisableDevice(d); abgeschaltet.Add(d); }
            Maus.MakeCurrent(); Tastatur.MakeCurrent();
        }

        public void Dispose()
        {
            if (Maus != null && Maus.added) InputSystem.RemoveDevice(Maus);
            if (Tastatur != null && Tastatur.added) InputSystem.RemoveDevice(Tastatur);
            foreach (var d in abgeschaltet) if (d != null && d.added) InputSystem.EnableDevice(d);
            InputSystem.settings.editorInputBehaviorInPlayMode = altVerhalten; InputSystem.settings.backgroundBehavior = altHintergrund;
            InputSystem.settings.updateMode = altModus; if (aktuell == this) aktuell = null;
        }

        void Maus_(Vector2 p, bool links, bool rechts, float rad = 0f)
        {
            pos = p; Maus.MakeCurrent(); var s = new MouseState { position = p, scroll = new Vector2(0f, rad) };
            if (links) s = s.WithButton(MouseButton.Left); if (rechts) s = s.WithButton(MouseButton.Right);
            InputSystem.QueueStateEvent(Maus, s);
        }

        /// <summary>Was ein Linksklick (Auswahl, Leiste) oder Rechtsklick (Befehle) im Spiel auslöst, mit denselben Methoden.</summary>
        static void OhneFokusKlick(Vector2 p, bool rechts)
        {
            var aw = UnityEngine.Object.FindFirstObjectByType<Auswahl>();
            if (rechts) { if (!aw.UeberHud(p)) Befehle.Aktiv.Befehl(p); return; }
            var sl = UnityEngine.Object.FindFirstObjectByType<StrategieLeiste>(); if (sl != null && sl.Klick(p)) return;   // Strategieknopf oder Sammelauswahl
            var st = UnityEngine.Object.FindFirstObjectByType<Spielstatus>();
            if (st != null && st.Einstellungen != null && st.Einstellungen.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(st.Einstellungen, p, null))
            { Einstellungsfenster.Aktiv?.Umschalten(); return; }   // Einstellungsknopf
            if (st != null) foreach (var e in st.Eintraege)
                if (e.Feld != null && RectTransformUtility.RectangleContainsScreenPoint(e.Feld, p, null))
                { int g = e.Schluessel == "Maenner" ? 2 : e.Schluessel == "Frauen" ? 3 : e.Schluessel == "Kinder" ? 4 : 0; if (g > 0) aw.WaehleGruppe(g); return; }
            int k = aw.KachelBei(p); if (k >= 0) { aw.NachVorn(k); return; }
            if (aw.UeberHud(p)) return;
            var z = aw.Naechste(p);
            aw.WaehleAlle(z != null ? (System.Collections.Generic.List<Auswahl.Ziel>)TestHilfen.Rufe(aw, "MitBewohnern", z) : new System.Collections.Generic.List<Auswahl.Ziel>());
        }

        static bool OhneFokusTaste(Key k)
        {
            var aw = UnityEngine.Object.FindFirstObjectByType<Auswahl>();
            switch (k)
            {
                case Key.Digit1: aw.WaehleGruppe(1); return true;
                case Key.Digit2: aw.WaehleGruppe(2); return true;
                case Key.Digit3: aw.WaehleGruppe(3); return true;
                case Key.Digit4: aw.WaehleGruppe(4); return true;
                case Key.Escape: { var sl = UnityEngine.Object.FindFirstObjectByType<StrategieLeiste>(); if (sl != null) sl.Taste("Escape"); aw.Waehle(null); return true; }
                default:
                {   // Buchstaben: Strategietasten (H, V, G, J, R, Z, T)
                    var sl = UnityEngine.Object.FindFirstObjectByType<StrategieLeiste>();
                    return sl != null && k >= Key.A && k <= Key.Z && sl.Taste(k.ToString());
                }
            }
        }

        static IEnumerator Bild(int n = 1) { for (int i = 0; i < n; i++) yield return TestHilfen.EinBild(); }

        /// <summary>Spiel um Sekunden vorantreiben, Bild für Bild (gehaltene Tasten bleiben gedrückt).</summary>
        static IEnumerator Bilder(float sekunden) { float ende = Time.time + sekunden; int n = 5000; while (Time.time < ende && n-- > 0) yield return TestHilfen.EinBild(); }

        public IEnumerator Bewege(Vector2 p) { Maus_(p, false, false); yield return Bild(2); }

        public IEnumerator Klick(Vector2 p, bool rechts = false)
        {
            if (!Echt) { OhneFokusKlick(p, rechts); yield return Bild(2); yield break; }
            Maus_(p, false, false); yield return Bild(2);
            Maus_(p, !rechts, rechts); yield return Bild(2);
            Maus_(p, false, false); yield return Bild(3);
        }

        /// <summary>Rahmen aufziehen: linke Taste bei a drücken, in Schritten nach b ziehen, loslassen.</summary>
        public IEnumerator Ziehe(Vector2 a, Vector2 b)
        {
            if (!Echt) { var aw = UnityEngine.Object.FindFirstObjectByType<Auswahl>(); aw.WaehleAlle((System.Collections.Generic.List<Auswahl.Ziel>)TestHilfen.Rufe(aw, "ImRahmen", a, b)); yield return Bild(2); yield break; }
            Maus_(a, false, false); yield return Bild(2);
            Maus_(a, true, false); yield return Bild(2);
            for (int i = 1; i <= 6; i++) { Maus_(Vector2.Lerp(a, b, i / 6f), true, false); yield return Bild(1); }
            Maus_(b, false, false); yield return Bild(3);
        }

        public IEnumerator Taste(Key k)
        {
            if (!Echt && OhneFokusTaste(k)) { yield return Bild(2); yield break; }
            InputSystem.QueueStateEvent(Tastatur, new KeyboardState(k)); yield return Bild(2);
            InputSystem.QueueStateEvent(Tastatur, new KeyboardState()); yield return Bild(2);
        }

        /// <summary>Taste gedrückt halten, während das Spiel so viele Sekunden weiterläuft.</summary>
        public IEnumerator Halte(Key k, float sekunden)
        {
            InputSystem.QueueStateEvent(Tastatur, new KeyboardState(k)); yield return Bild(1);
            yield return Bilder(sekunden);
            InputSystem.QueueStateEvent(Tastatur, new KeyboardState()); yield return Bild(2);
        }

        public IEnumerator Rad(float wert, int schritte = 5)
        {
            for (int i = 0; i < schritte; i++) { Maus_(pos, false, false, wert); yield return Bild(1); }
            Maus_(pos, false, false, 0f); yield return Bild(1);
        }
    }
}
