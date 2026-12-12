using System;
using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Tier oder Mensch, der in einem Kreis um <see cref="Mitte"/> umherstreift: ruht (zufälliger Ruheclip,
    /// z. B. Stehen oder Fressen), sucht sich dann ein Ziel im Kreis und läuft hin (Gehclip). Radius 0:
    /// bleibt stehen und spielt nur die Ruheclips. Höhe > 0: fliegt (Vögel) und ruht nie.
    /// </summary>
    public sealed class Streuner : MonoBehaviour
    {
        public Vector3 Mitte;
        public float Radius = 4f;
        [Tooltip("Einheiten je Sekunde")] public float Tempo = 0.6f;
        public string[] Ruhe = { "Stehen" };
        public string Gehen = "Laufen";
        public float RuheMin = 2f, RuheMax = 6f;
        [Tooltip("Flughöhe; 0 = am Boden")] public float Hoehe = 0f;
        [Tooltip("Folgt dem Gelände (aus für Tiere auf dem Wasser)")] public bool AmBoden = true;
        [Tooltip("Drehgeschwindigkeit in Grad je Sekunde")] public float Drehen = 240f;
        public int Seed;

        ClipSpieler clips;
        System.Random rng;
        Vector3 ziel;
        float warte;
        bool unterwegs;

        void Start()
        {
            clips = GetComponent<ClipSpieler>();
            rng = new System.Random(Seed * 7919 + Mathf.Abs(name.GetHashCode()) % 100000);
            if (Mitte == Vector3.zero) Mitte = transform.position;
            if (Hoehe > 0f) { RuheMin = RuheMax = 0f; if (Gehen == "Laufen" && clips != null && clips.Hat("Fliegen")) Gehen = "Fliegen"; }
            if (Hoehe <= 0f && AmBoden) transform.position = Gelaende.AufBoden(transform.position);
            Ruhen();
        }

        void Ruhen()
        {
            unterwegs = false;
            warte = Mathf.Lerp(RuheMin, RuheMax, (float)rng.NextDouble());
            if (clips != null && Ruhe != null && Ruhe.Length > 0 && warte > 0f) clips.Spiele(Ruhe[rng.Next(Ruhe.Length)]);
        }

        void NeuesZiel()
        {
            for (int k = 0; k < 10; k++)
            {
                double a = rng.NextDouble() * Math.PI * 2.0;
                float r = Radius * (float)Math.Sqrt(rng.NextDouble());
                if (Hoehe > 0f) r = Radius * (0.6f + 0.4f * (float)rng.NextDouble());   // Vögel kreisen weit außen
                ziel = Mitte + new Vector3((float)Math.Cos(a) * r, Hoehe, (float)Math.Sin(a) * r);
                // Landtiere laufen nicht ins Wasser (See, Fluss)
                if (Hoehe > 0f || !AmBoden || Gelaende.Aktiv == null || Gelaende.HoeheBei(ziel) > Gelaende.Aktiv.Wasser + 0.1f) break;
            }
            unterwegs = true;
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
            if (d.magnitude < 0.06f) { if (Hoehe > 0f) NeuesZiel(); else Ruhen(); return; }
            var soll = Quaternion.LookRotation(d.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, soll, Drehen * Time.deltaTime);
            // Erst drehen, dann losgehen (Tiere schwenken nicht seitwärts)
            float winkel = Quaternion.Angle(transform.rotation, soll);
            if (winkel < 40f)
            {
                var n = Vector3.MoveTowards(p, ziel, Tempo * Time.deltaTime);
                if (Hoehe <= 0f && AmBoden) n.y = Gelaende.HoeheBei(n);
                transform.position = n;
            }
        }
    }
}
