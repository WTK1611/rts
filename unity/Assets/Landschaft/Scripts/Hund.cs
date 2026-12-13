using System.Collections.Generic;
using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Domestizierter Hund des Stammes (seit dem späten Jungpaläolithikum, Bonn-Oberkassel vor 14 200 Jahren).
    /// Drei Aufgaben: am Lager bleiben (umherstreifen, liegen), mit auf die Jagd gehen (folgt dem nächsten Jäger,
    /// der unterwegs ist; Beute flieht auch vor ihm, der Jäger bringt mit Hund öfter Fleisch) und das Lager gegen
    /// Wildtiere verteidigen (rennt einem Raubtier entgegen, das dem Lager zu nahe kommt, und stellt es; das Raubtier
    /// zieht sich zurück, sobald der Hund nah ist, siehe Streuner.HundNah).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Hund : MonoBehaviour
    {
        public static readonly List<Hund> Alle = new List<Hund>();
        public Vector3 Lager;
        [Tooltip("Umkreis ums Lager, in dem der Hund Raubtiere stellt")] public float Wachradius = 14f;
        [Tooltip("Abstand, auf den er an ein Raubtier herangeht")] public float Stellabstand = 1.4f;
        public float Tempo = 0.9f, Renntempo = 2.2f, Drehen = 360f, Koerper = 0.15f;
        [Tooltip("Abstand hinter dem Jäger")] public float Folgeabstand = 1.8f;
        [Tooltip("Ab dieser Entfernung vom Lager begleitet er keinen Jäger mehr (kehrt um)")] public float Jagdweite = 60f;
        public string Stehen = "Stehen", Liegen = "Liegen", Laufen = "Laufen", Rennen = "Rennen", Angriff = "Angriff";

        public enum Lage { Lager, Jagd, Verteidigung }
        public Lage Zustand { get; private set; }
        public Sammler Jaeger { get; private set; }
        public Streuner Gegner { get; private set; }
        public string Tut => Zustand == Lage.Jagd ? "Begleitet " + (Jaeger != null && Jaeger.GetComponent<Person>() != null ? Jaeger.GetComponent<Person>().Name : "den Jäger") + " auf der Jagd"
                           : Zustand == Lage.Verteidigung ? "Stellt " + (Gegner != null ? Gegner.Anzeigename : "ein Raubtier") : liegt ? "Liegt am Lager" : "Streift ums Lager";

        ClipSpieler clips; System.Random rng; int seite; Vector3 ziel; float ruhe; bool liegt; float bell;

        void OnEnable() { Alle.Add(this); }
        void OnDisable() { Alle.Remove(this); }

        void Start()
        {
            clips = GetComponent<ClipSpieler>(); rng = new System.Random(name.GetHashCode());
            var s = GetComponent<Streuner>(); if (s != null) s.enabled = false;   // eigenes Verhalten statt Umherziehen
            ziel = transform.position; ruhe = 2f;
        }

        void Update()
        {
            // 1. Verteidigung: nächstes Raubtier, das jagt, angreift oder dem Lager zu nahe kommt
            Gegner = Raubtier();
            if (Gegner != null) { Zustand = Lage.Verteidigung; Verteidige(); return; }
            // 2. Jagd: ein Jäger ist unterwegs (nicht zu weit)
            Jaeger = JaegerUnterwegs();
            if (Jaeger != null) { Zustand = Lage.Jagd; Begleite(); return; }
            // 3. Lager
            Zustand = Lage.Lager; AmLager();
        }

        Streuner Raubtier()
        {
            Streuner best = null; float bester = float.MaxValue; var lp = new Vector2(Lager.x, Lager.z);
            foreach (var s in Streuner.Alle)
            {
                if (s == null || s.Art != Streuner.Wesen.Raubtier || !s.enabled) continue;
                var p = s.transform.position; float dLager = Vector2.Distance(lp, new Vector2(p.x, p.z));
                bool gefaehrlich = s.Jagt || s.Tut == "Angriff";
                if (!(gefaehrlich || dLager < Wachradius)) continue;
                if (!gefaehrlich && dLager >= Wachradius) continue;
                float d = (p - transform.position).sqrMagnitude; if (gefaehrlich) d *= 0.25f;   // Jagende zuerst
                if (d < bester) { bester = d; best = s; }
            }
            return best;
        }

        Sammler JaegerUnterwegs()
        {
            Sammler best = null; float bester = float.MaxValue;
            foreach (var sm in FindObjectsByType<Sammler>(FindObjectsSortMode.None))
            {
                if (!sm.enabled || sm.Aufgabe != "Tiere jagen") continue;
                if (sm.Tut != "Hin" && sm.Tut != "Arbeiten" && sm.Tut != "Pirsch" && sm.Tut != "Wurf") continue;   // auch auf der Pirsch der Strategie „Alle jagen“
                var p = sm.transform.position; if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(Lager.x, Lager.z)) > Jagdweite) continue;
                float d = (p - transform.position).sqrMagnitude; if (d < bester) { bester = d; best = sm; }
            }
            return best;
        }

        void Verteidige()
        {
            var g = Gegner.transform.position; var d = g - transform.position; d.y = 0f; float abstand = d.magnitude;
            liegt = false;
            if (abstand > Stellabstand) { Renne(g, Renntempo); return; }
            // gestellt: bellen (Angriff-Clip), dem Raubtier zugewandt
            if (d.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d.normalized, Vector3.up), Drehen * Time.deltaTime);
            if ((bell -= Time.deltaTime) <= 0f) { bell = 1.2f; clips?.Spiele(clips != null && clips.Hat(Angriff) ? Angriff : Stehen); }
        }

        void Begleite()
        {
            var j = Jaeger.transform; var z = j.position - j.forward * Folgeabstand + j.right * 0.6f;
            var d = z - transform.position; d.y = 0f; float abstand = d.magnitude; liegt = false;
            if (abstand > 1.0f) { Renne(z, abstand > 6f ? Renntempo : Tempo * 1.4f); return; }
            var zu = j.position - transform.position; zu.y = 0f;
            if (zu.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(zu, Vector3.up), Drehen * 0.5f * Time.deltaTime);
            clips?.Spiele(Stehen);
        }

        void AmLager()
        {
            var d = ziel - transform.position; d.y = 0f;
            if (d.magnitude > 0.2f) { Renne(ziel, Tempo); liegt = false; return; }
            if ((ruhe -= Time.deltaTime) > 0f) return;
            if (rng.NextDouble() < 0.5)
            {   // neues Ziel in Lagernähe (zwischen Feuer und Fackelring)
                double a = rng.NextDouble() * Mathf.PI * 2.0; float r = 1.5f + 3.0f * (float)rng.NextDouble();
                ziel = Hindernisse.Schiebe(Lager + new Vector3(Mathf.Cos((float)a) * r, 0f, Mathf.Sin((float)a) * r), Koerper + 0.2f); ruhe = 0f;
            }
            else { liegt = !liegt; clips?.Spiele(liegt ? Liegen : Stehen); ruhe = 3f + 6f * (float)rng.NextDouble(); }
        }

        List<Vector3> weg; int wegIndex; Vector3 wegZiel; float wegAlter;

        /// <summary>Läuft zu z: mit A*-Weg (Wegsuche) um Zelte, Feuer und Felsen herum, neu gesucht, wenn das Ziel um
        /// mehr als 1,5 m wandert oder alle 3 Sekunden; ohne Weg direkt mit lokalem Ausweichen.</summary>
        void Renne(Vector3 z, float tempo)
        {
            var p = transform.position; var dz = z - p; dz.y = 0f; if (dz.magnitude < 1e-3f) return;
            wegAlter += Time.deltaTime;
            if (weg == null || (wegZiel - z).sqrMagnitude > 2.25f || wegAlter > 3f) { wegZiel = z; wegAlter = 0f; wegIndex = 0; weg = Wegsuche.Finde(p, z, Koerper); }
            var w = z;
            if (weg != null && weg.Count > 1)
            {
                while (wegIndex < weg.Count - 1) { var dw = weg[wegIndex] - p; dw.y = 0f; if (dw.magnitude < 0.3f) wegIndex++; else break; }
                if (wegIndex < weg.Count - 1) w = weg[wegIndex];
            }
            var d = w - p; d.y = 0f; float abstand = d.magnitude; if (abstand < 1e-3f) { w = z; d = dz; abstand = dz.magnitude; }
            var richtung = Hindernisse.Lenke(p, w, Koerper, ref seite, true); if (richtung.sqrMagnitude < 1e-6f) richtung = d.normalized;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(richtung, Vector3.up), Drehen * Time.deltaTime);
            var n = Hindernisse.Schiebe(p + richtung * Mathf.Min(tempo * Time.deltaTime, abstand), Koerper);
            if (Gelaende.Aktiv != null && Gelaende.HoeheBei(n) < Gelaende.Aktiv.Wasser + 0.05f) { ziel = p; return; }   // nicht ins Wasser
            transform.position = Gelaende.AufBoden(n);
            clips?.Spiele(tempo > Tempo * 1.5f ? Rennen : Laufen);
        }

        /// <summary>Ist ein Hund näher als weite an p? (Raubtiere weichen, Beute flieht.)</summary>
        public static Hund Nah(Vector3 p, float weite)
        {
            foreach (var h in Alle) if (h != null && (h.transform.position - p).sqrMagnitude < weite * weite) return h;
            return null;
        }
    }
}
