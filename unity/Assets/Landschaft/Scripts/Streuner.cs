using System;
using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Tier oder Mensch, der in einem Kreis um <see cref="Mitte"/> umherstreift: ruht (zufälliger Ruheclip,
    /// z. B. Stehen oder Fressen), sucht sich dann ein Ziel im Kreis und läuft hin (Gehclip), um Hindernisse
    /// herum (<see cref="Hindernisse"/>). Radius 0: bleibt stehen und spielt nur die Ruheclips.
    /// Höhe > 0: fliegt (Vögel) und ruht nie. <see cref="Lebensraum"/>: Land (meidet Wasser), Wasser
    /// (Fische, Enten: bleibt im Wasser, schwimmt in <see cref="Tauchen"/> unter der Oberfläche) oder Beides
    /// (Biber, Otter: an Land auf dem Boden, im Wasser an der Oberfläche).
    /// </summary>
    public sealed class Streuner : MonoBehaviour
    {
        public enum Raum { Land, Wasser, Beides }

        public Vector3 Mitte;
        public float Radius = 4f;
        [Tooltip("Einheiten je Sekunde")] public float Tempo = 0.6f;
        public string[] Ruhe = { "Stehen" };
        public string Gehen = "Laufen";
        public float RuheMin = 2f, RuheMax = 6f;
        [Tooltip("Flughöhe; 0 = am Boden")] public float Hoehe = 0f;
        public Raum Lebensraum = Raum.Land;
        [Tooltip("Wassertiere: Tiefe unter der Oberfläche (negativ), Mindesttiefe des Ziels")] public float Tauchen = 0f, Tiefe = 0.1f;
        [Tooltip("Halbbreite für das Ausweichen")] public float Koerper = 0.25f;
        [Tooltip("Drehgeschwindigkeit in Grad je Sekunde")] public float Drehen = 240f;
        public int Seed;

        ClipSpieler clips;
        System.Random rng;
        Vector3 ziel;
        float warte, bestAbstand, stockt;
        bool unterwegs;
        int seite;

        void Start()
        {
            clips = GetComponent<ClipSpieler>();
            rng = new System.Random(Seed * 7919 + Mathf.Abs(name.GetHashCode()) % 100000);
            if (Mitte == Vector3.zero) Mitte = transform.position;
            if (Hoehe > 0f) { RuheMin = RuheMax = 0f; if (Gehen == "Laufen" && clips != null && clips.Hat("Fliegen")) Gehen = "Fliegen"; }
            if (Hoehe <= 0f) transform.position = AufHoehe(transform.position);
            Ruhen();
        }

        /// <summary>Höhe je Lebensraum: Boden, Wasseroberfläche (+Tauchen) oder das Höhere von beiden.</summary>
        Vector3 AufHoehe(Vector3 p)
        {
            var g = Gelaende.Aktiv; if (g == null) return p;
            float boden = g.Hoehe(p.x, p.z);
            switch (Lebensraum)
            {
                case Raum.Wasser: p.y = g.Wasser + Tauchen; break;
                case Raum.Beides: p.y = Mathf.Max(boden, g.Wasser - 0.08f); break;
                default: p.y = boden; break;
            }
            return p;
        }

        bool ZielErlaubt(Vector3 z)
        {
            var g = Gelaende.Aktiv; if (g == null || Hoehe > 0f) return true;
            float boden = g.Hoehe(z.x, z.z);
            switch (Lebensraum)
            {
                case Raum.Land: return boden > g.Wasser + 0.1f;
                case Raum.Wasser: return boden < g.Wasser - Tiefe;
                default: return true;
            }
        }

        void Ruhen()
        {
            unterwegs = false;
            warte = Mathf.Lerp(RuheMin, RuheMax, (float)rng.NextDouble());
            if (clips != null && Ruhe != null && Ruhe.Length > 0 && warte > 0f) clips.Spiele(Ruhe[rng.Next(Ruhe.Length)]);
        }

        void NeuesZiel()
        {
            for (int k = 0; k < 12; k++)
            {
                double a = rng.NextDouble() * Math.PI * 2.0;
                float r = Radius * (float)Math.Sqrt(rng.NextDouble());
                if (Hoehe > 0f) r = Radius * (0.6f + 0.4f * (float)rng.NextDouble());   // Vögel kreisen weit außen
                ziel = Mitte + new Vector3((float)Math.Cos(a) * r, Hoehe, (float)Math.Sin(a) * r);
                if (ZielErlaubt(ziel)) break;
            }
            unterwegs = true; seite = 0; bestAbstand = float.MaxValue; stockt = 0f;
            clips?.Spiele(Gehen);
        }

        void Update()
        {
            if (!unterwegs)
            {
                warte -= Time.deltaTime;
                if (warte > 0f || Radius <= 0f || Tempo <= 0f) return;
                NeuesZiel();
            }
            var p = transform.position;
            var d = ziel - p; if (Hoehe <= 0f) d.y = 0f;
            float abstand = d.magnitude;
            if (abstand < 0.06f) { if (Hoehe > 0f) NeuesZiel(); else Ruhen(); return; }
            // Kommt nicht voran (eingekeilt)? Dann neues Ziel.
            if (abstand < bestAbstand - 0.02f) { bestAbstand = abstand; stockt = 0f; }
            else if ((stockt += Time.deltaTime) > 4f) { if (Hoehe > 0f) NeuesZiel(); else Ruhen(); return; }

            var richtung = Hoehe > 0f ? d.normalized : Hindernisse.Lenke(p, ziel, Koerper, ref seite, Lebensraum == Raum.Land);
            if (richtung.sqrMagnitude < 1e-6f) richtung = d.normalized;
            var soll = Quaternion.LookRotation(richtung, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, soll, Drehen * Time.deltaTime);
            // Erst drehen, dann losgehen (Tiere schwenken nicht seitwärts)
            float winkel = Quaternion.Angle(transform.rotation, soll);
            if (winkel < 40f)
            {
                float schritt = Mathf.Min(Tempo * Time.deltaTime, abstand);
                var n = p + richtung * schritt;
                if (Hoehe <= 0f)
                {
                    n = Hindernisse.Schiebe(n, Koerper);
                    // Landtier vor dem Wasser: nicht hinein, lieber umkehren und ein neues Ziel suchen
                    if (Lebensraum == Raum.Land && Gelaende.Aktiv != null && Gelaende.HoeheBei(n) < Gelaende.Aktiv.Wasser + 0.05f) { Ruhen(); return; }
                    n = AufHoehe(n);
                }
                transform.position = n;
            }
        }
    }
}
