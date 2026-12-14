using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Landschaft.Tests
{
    /// <summary>
    /// Gemeinsame Hilfen der automatischen Tests: Szene öffnen oder bauen, Simulation schrittweise vorantreiben
    /// (auch wenn das Editorfenster keinen Fokus hat), Kamerabilder rendern und auswerten, private Felder lesen.
    /// </summary>
    public static class TestHilfen
    {
        public const string Szene = "Assets/Landschaft/Szenen/Sammeltest_Gross.unity";
        /// <summary>Eine Schriftgröße: jeder sichtbare Text der Spielstatus-Leinwand (außer Schriftfest) erscheint so groß wie die Kopfleistenschrift.</summary>
        public static void PruefeSchrift(Spielstatus st)
        {
            var mass = st.GetComponent<Schriftmass>(); Assert.IsNotNull(mass, "Schriftmass fehlt an der Leinwand");
            mass.Anwenden(); int n = 0;
            foreach (var t in st.GetComponentsInChildren<UnityEngine.UI.Text>(false))
            {
                if (!t.enabled || t.GetComponent<Schriftfest>() != null) continue;
                float s = Mathf.Abs(t.transform.parent.lossyScale.y), ist = Schriftmass.Bildschirm(t);
                Assert.AreEqual(mass.Pixel, ist, Mathf.Max(1f, s * 0.5f + 0.01f), "Text „" + t.text + "“ (" + t.transform.parent.name + ") ist " + ist.ToString("0.0") + " px statt " + mass.Pixel.ToString("0.0"));
                n++;
            }
            Assert.Greater(n, 20, "zu wenige Texte geprüft");
        }

        public static string Bilderordner => Path.GetFullPath(Path.Combine(Application.dataPath, "../Captures/Tests"));

        // ---------------------------------------------------------------- Reflexion
        const BindingFlags Alle = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        /// <summary>Ruft eine (meist private) Methode ohne Argumente auf, z. B. OnEnable, das im Editor ohne Play-Modus nicht läuft.</summary>
        public static object Rufe(object o, string methode, params object[] args)
        {
            var t = o as Type ?? o.GetType();
            var m = t.GetMethods(Alle).FirstOrDefault(x => x.Name == methode && x.GetParameters().Length == args.Length);
            if (m == null) throw new MissingMethodException(t.Name, methode);
            return m.Invoke(o is Type ? null : o, args);
        }

        public static T Lies<T>(object o, string feld)
        {
            var t = o as Type ?? o.GetType();
            var f = t.GetField(feld, Alle); if (f != null) return (T)f.GetValue(o is Type ? null : o);
            var p = t.GetProperty(feld, Alle); if (p != null) return (T)p.GetValue(o is Type ? null : o);
            throw new MissingFieldException(t.Name, feld);
        }

        public static void Schreibe(object o, string feld, object wert)
        {
            var t = o as Type ?? o.GetType();
            var f = t.GetField(feld, Alle); if (f != null) { f.SetValue(o is Type ? null : o, wert); return; }
            var p = t.GetProperty(feld, Alle); if (p != null && p.CanWrite) { p.SetValue(o is Type ? null : o, wert); return; }
            var bf = t.GetField("<" + feld + ">k__BackingField", Alle); if (bf != null) { bf.SetValue(o is Type ? null : o, wert); return; }
            throw new MissingFieldException(t.Name, feld);
        }

        // ---------------------------------------------------------------- Szene
        /// <summary>Öffnet die Sammel-Testszene; baut sie, wenn sie fehlt oder neu gebaut werden soll.</summary>
        public static void OeffneSzene(bool neuBauen = false)
        {
            if (neuBauen || !File.Exists(Path.Combine(Application.dataPath, "../" + Szene))) { Landschaft.EditorTools.SammeltestSzene.Build(2f); return; }
            if (EditorSceneManager.GetActiveScene().path != Szene) EditorSceneManager.OpenScene(Szene, OpenSceneMode.Single);
        }

        public static Transform Wurzel => GameObject.Find("Sammeltest")?.transform;
        public static Transform Welt => Wurzel != null ? Wurzel.Find("Welt") : null;

        /// <summary>Alle Objekte der Szene, deren Name mit einem der Präfixe beginnt (auch inaktive).</summary>
        public static List<Transform> Finde(params string[] praefixe)
        {
            var w = Wurzel; var liste = new List<Transform>(); if (w == null) return liste;
            foreach (var t in w.GetComponentsInChildren<Transform>(true))
                foreach (var p in praefixe) if (t.name.StartsWith(p)) { liste.Add(t); break; }
            return liste;
        }

        /// <summary>Oberste Weltobjekte (direkte Kinder von Welt) mit Präfix.</summary>
        public static List<Transform> Weltobjekte(params string[] praefixe)
        {
            var liste = new List<Transform>(); var w = Welt; if (w == null) return liste;
            foreach (Transform t in w) foreach (var p in praefixe) if (t.name.StartsWith(p)) { liste.Add(t); break; }
            return liste;
        }

        /// <summary>Umriss eines Objekts aus seinen Netz-Renderern (Partikel zählen nicht).</summary>
        public static Bounds Umriss(Transform t)
        {
            var r = t.GetComponentsInChildren<Renderer>(true).Where(x => !(x is ParticleSystemRenderer) && x.enabled && x.gameObject.activeInHierarchy).ToArray();
            if (r.Length == 0) return new Bounds(t.position, Vector3.zero);
            var b = r[0].bounds; for (int i = 1; i < r.Length; i++) b.Encapsulate(r[i].bounds); return b;
        }

        public static float FlachAbstand(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

        // ---------------------------------------------------------------- Simulation
        /// <summary>Feste Schrittweite: jedes Bild rückt die Spielzeit um <paramref name="schritt"/> Sekunden vor.</summary>
        public static void FesteZeit(float schritt = 0.1f) { Time.captureDeltaTime = 0.05f; Time.timeScale = schritt / 0.05f; }
        public static void FreieZeit() { Time.captureDeltaTime = 0f; Time.timeScale = 1f; if (Application.isPlaying) EditorApplication.isPaused = false; }

        /// <summary>Treibt den Play-Modus um so viele Spielsekunden voran. Ohne Fensterfokus pausiert Unity den Player:
        /// dann wird Bild für Bild mit EditorApplication.Step() weitergeschaltet.</summary>
        public static IEnumerator Laufe(float sekunden, Func<bool> bisDann = null)
        {
            float ende = Time.time + sekunden; int sicherung = 20000;
            while (Time.time < ende && sicherung-- > 0)
            {
                if (bisDann != null && bisDann()) yield break;
                if (Eingabe.Aktiv) { yield return EinBild(); continue; }
                if (!Application.isFocused) { EditorApplication.isPaused = true; EditorApplication.Step(); }
                else if (EditorApplication.isPaused) EditorApplication.isPaused = false;
                yield return null;
            }
        }

        /// <summary>Genau ein Bild weiterschalten (ohne Fokus per Step).</summary>
        public static IEnumerator EinBild()
        {
            if (Eingabe.Aktiv)
            {   // genau ein Spielbild abwarten, damit jeder gesetzte Eingabezustand in genau einem Bild ankommt
                UnityEngine.InputSystem.InputSystem.Update();
                int bild = Time.frameCount; EditorApplication.isPaused = true; EditorApplication.Step();
                for (int i = 0; i < 200 && Time.frameCount == bild; i++) yield return null;
                yield break;
            }
            if (!Application.isFocused) { EditorApplication.isPaused = true; EditorApplication.Step(); }
            else if (EditorApplication.isPaused) EditorApplication.isPaused = false;
            yield return null;
        }

        // ---------------------------------------------------------------- Bilder
        /// <summary>Rendert eine Kamera in eine Textur (ohne Overlay-Oberfläche).</summary>
        public static Texture2D Rendere(Camera cam, int w = 640, int h = 360)
        {
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
            var altZiel = cam.targetTexture; bool an = cam.enabled;
            cam.targetTexture = rt; cam.Render(); cam.targetTexture = altZiel; cam.enabled = an;
            var vorher = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = vorher; RenderTexture.ReleaseTemporary(rt);
            return tex;
        }

        public static float Leuchtdichte(Color32 c) => (0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b) / 255f;

        /// <summary>Mittlere Helligkeit 0 … 1.</summary>
        public static float Helligkeit(Texture2D t) { var px = t.GetPixels32(); double s = 0; foreach (var c in px) s += Leuchtdichte(c); return (float)(s / px.Length); }

        /// <summary>Standardabweichung der Helligkeit: 0 = einfarbig, Bild ohne Inhalt.</summary>
        public static float Streuung(Texture2D t)
        {
            var px = t.GetPixels32(); double s = 0, q = 0;
            foreach (var c in px) { double l = Leuchtdichte(c); s += l; q += l * l; }
            double m = s / px.Length; return (float)Math.Sqrt(Math.Max(0, q / px.Length - m * m));
        }

        /// <summary>Anteil der Pixel, für die die Bedingung gilt.</summary>
        public static float Anteil(Texture2D t, Func<Color32, bool> bedingung) { var px = t.GetPixels32(); int n = 0; foreach (var c in px) if (bedingung(c)) n++; return (float)n / px.Length; }

        /// <summary>Anzahl verschiedener Farben (auf 4 Bit je Kanal gerundet): misst, ob ein Bild abwechslungsreich ist.</summary>
        public static int Farbvielfalt(Texture2D t) { var px = t.GetPixels32(); var set = new HashSet<int>(); foreach (var c in px) set.Add((c.r >> 4) << 8 | (c.g >> 4) << 4 | (c.b >> 4)); return set.Count; }

        public static string Speichere(Texture2D t, string name)
        {
            Directory.CreateDirectory(Bilderordner);
            var pfad = Path.Combine(Bilderordner, name + ".png"); File.WriteAllBytes(pfad, t.EncodeToPNG()); return pfad;
        }

        /// <summary>Bildschirmfoto mit Oberfläche (Statusleiste, Fenster, Minikarte); wartet, bis die Datei geschrieben ist.</summary>
        public static IEnumerator Bildschirmfoto(string name)
        {
            Directory.CreateDirectory(Bilderordner);
            var pfad = Path.Combine(Bilderordner, name + ".png"); if (File.Exists(pfad)) File.Delete(pfad);
            ScreenCapture.CaptureScreenshot(pfad, 1);
            for (int i = 0; i < 60 && !File.Exists(pfad); i++) yield return Laufe(0.05f);
        }

        public static void Zerstoere(Object o) { if (o != null) Object.DestroyImmediate(o); }
    }
}
